using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace Methi.E2E.Tests;

/// <summary>
/// A visitor browsing without signing in. Needs the local stack with its sample data
/// (docker compose up), whose gateway also serves the app. See <see cref="LocalStack"/>.
/// </summary>
public class BrowseRestaurantsTests : IAsyncLifetime
{
    private const string BaseUrl = LocalStack.Gateway;

    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;

    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
        GC.SuppressFinalize(this);
    }

    // SC-003. The sample data has 50 active restaurants, and no city has more than one page of them.
    [Fact]
    public async Task The_cities_together_show_every_restaurant_once()
    {
        var page = await OpenRestaurantsAsync();
        await Expect(page.GetByText("Choose a city to see its restaurants.")).ToBeVisibleAsync();

        var links = new List<string>();
        foreach (var city in await ReadCitiesAsync(page))
        {
            await ChooseAsync(page, city);
            links.AddRange(await ReadLinksAsync(page));
        }

        Assert.Equal(50, links.Count);
        Assert.Equal(50, links.Distinct().Count());
    }

    [Fact]
    public async Task The_city_is_kept_for_a_new_tab_and_all_restaurants_but_not_for_another_browser()
    {
        // Two tabs share what the browser remembers only when they share a context.
        await using var browser = await _browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        var page = await browser.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/");
        await ChooseAsync(page, "Pune");
        var address = page.Url;

        var tab = await browser.NewPageAsync();
        await tab.GotoAsync($"{BaseUrl}/");
        await ExpectCityAsync(tab, "Pune");
        await tab.GetByRole(AriaRole.Navigation, new() { Name = "Restaurants" })
            .GetByRole(AriaRole.Link).First.ClickAsync();
        await tab.GetByRole(AriaRole.Link, new() { Name = "All restaurants" }).ClickAsync();
        await ExpectCityAsync(tab, "Pune");

        var elsewhere = await OpenRestaurantsAsync();
        await Expect(elsewhere.GetByText("Choose a city to see its restaurants.")).ToBeVisibleAsync();
        await elsewhere.GotoAsync(address);
        await ExpectCityAsync(elsewhere, "Pune");
    }

    [Fact]
    public async Task Back_returns_to_the_city_before()
    {
        var page = await OpenRestaurantsAsync();
        await ChooseAsync(page, "Pune");
        await ChooseAsync(page, "Chennai");

        await page.GoBackAsync();

        await ExpectCityAsync(page, "Pune");
        await Expect(CityBox(page)).ToHaveValueAsync("Pune");
    }

    // Spec 011, SC-003: for every sample city and cuisine, all matching restaurants and no others.
    [Fact]
    public async Task Every_cuisine_of_every_city_shows_its_own_restaurants()
    {
        var page = await OpenRestaurantsAsync();
        foreach (var city in await ReadCitiesAsync(page))
        {
            await ChooseAsync(page, city);
            var cards = await ReadCardsAsync(page);
            foreach (var cuisine in cards.Select(card => card.Cuisine).Distinct())
            {
                var picture = page.GetByRole(AriaRole.List, new() { Name = "Cuisines" })
                    .GetByRole(AriaRole.Button, new() { Name = cuisine, Exact = true });
                await picture.ClickAsync();
                await Expect(picture).ToHaveAttributeAsync("aria-pressed", "true");
                await Expect(page.Locator("app-restaurant-card"))
                    .ToHaveCountAsync(cards.Count(card => card.Cuisine == cuisine));
                Assert.Equal(cards.Where(card => card.Cuisine == cuisine), await ReadCardsAsync(page));
            }

            await page.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true }).ClickAsync();
            await Expect(page.Locator("app-restaurant-card")).ToHaveCountAsync(cards.Count);
        }
    }

    [Fact]
    public async Task Back_from_a_restaurant_restores_the_search_and_filters_and_leaves_coming_soon()
    {
        var page = await OpenRestaurantsAsync();
        await ChooseAsync(page, "Mumbai");
        await page.GetByRole(AriaRole.Searchbox).PressSequentiallyAsync("noo");
        await Expect(page.Locator("app-restaurant-card .name")).ToHaveTextAsync(["Night Owl Noodles"]);
        var address = page.Url;
        Assert.EndsWith("&q=noo", address);

        await page.GetByRole(AriaRole.Tab, new() { Name = "Nightlife" }).ClickAsync();
        await Expect(page.GetByText("Nightlife is coming soon.")).ToBeVisibleAsync();
        await page.GoBackAsync();
        await page.Locator("app-restaurant-card a").ClickAsync();
        await ExpectRestaurantAsync(page, "Night Owl Noodles");
        await page.GoBackAsync();

        await Expect(page).ToHaveURLAsync(address);
        await Expect(page.GetByRole(AriaRole.Searchbox)).ToHaveValueAsync("noo");
        await Expect(page.Locator("app-restaurant-card .name")).ToHaveTextAsync(["Night Owl Noodles"]);
    }

    // Spec 011, SC-004: 95% of filters change the list within half a second.
    [Fact]
    public async Task A_filter_changes_the_list_within_half_a_second()
    {
        var page = await OpenRestaurantsAsync();
        await ChooseAsync(page, "Mumbai");
        var cards = await ReadCardsAsync(page);
        var cuisine = cards[0].Cuisine;
        var count = cards.Count(card => card.Cuisine == cuisine);
        Assert.NotEqual(cards.Count, count);
        var picture = page.GetByRole(AriaRole.List, new() { Name = "Cuisines" })
            .GetByRole(AriaRole.Button, new() { Name = cuisine, Exact = true });

        var times = new List<long>();
        for (var change = 0; change < 20; change++)
        {
            var clock = Stopwatch.StartNew();
            await picture.ClickAsync();
            await page.WaitForFunctionAsync(
                "count => document.querySelectorAll('app-restaurant-card').length === count",
                change % 2 == 0 ? count : cards.Count);
            times.Add(clock.ElapsedMilliseconds);
        }

        ExpectFast(times, "choosing a cuisine", 500);
    }

    // SC-005: 95% of city changes show the new restaurants within 1 second.
    [Fact]
    public async Task Another_city_shows_within_a_second()
    {
        var page = await OpenRestaurantsAsync();
        var times = new List<long>();
        for (var change = 0; change < 20; change++)
        {
            var clock = Stopwatch.StartNew();
            await ChooseAsync(page, change % 2 == 0 ? "Pune" : "Chennai");
            times.Add(clock.ElapsedMilliseconds);
        }

        ExpectFast(times, "changing the city");
    }

    [Fact]
    public async Task A_visitor_can_open_a_restaurant_and_reload_its_address()
    {
        var page = await OpenRestaurantsAsync();
        await ChooseAsync(page, "Pune");
        var link = page.GetByRole(AriaRole.Navigation, new() { Name = "Restaurants" })
            .GetByRole(AriaRole.Link).First;
        var address = await link.GetAttributeAsync("href");
        var name = await link.Locator(".name").InnerTextAsync();

        // One selection reaches the menu. Spec 011, SC-001 allows three, for a cuisine and "Open now" first.
        await link.ClickAsync();
        await ExpectRestaurantAsync(page, name);
        await Expect(page).ToHaveURLAsync($"{BaseUrl}{address}");

        await page.ReloadAsync();
        await ExpectRestaurantAsync(page, name);
    }

    // SC-002: 95% of list and menu pages show their content within 1 second.
    [Fact]
    public async Task Pages_show_their_content_within_a_second()
    {
        var page = await OpenRestaurantsAsync();
        await ChooseAsync(page, "Pune");
        var city = page.Url;
        var link = page.GetByRole(AriaRole.Navigation, new() { Name = "Restaurants" })
            .GetByRole(AriaRole.Link).First;
        var address = await link.GetAttributeAsync("href");

        await ExpectFastLoadsAsync(page, city, Count(page, "Pune"));
        await ExpectFastLoadsAsync(page, $"{BaseUrl}{address}",
            page.GetByRole(AriaRole.Heading, new() { Name = "Menu" }));
    }

    // Loads the address 20 times, so one slow load is allowed.
    private static async Task ExpectFastLoadsAsync(IPage page, string url, ILocator content)
    {
        var times = new List<long>();
        for (var load = 0; load < 20; load++)
        {
            var clock = Stopwatch.StartNew();
            await page.GotoAsync(url);
            await content.WaitForAsync();
            times.Add(clock.ElapsedMilliseconds);
        }

        ExpectFast(times, url);
    }

    private static void ExpectFast(List<long> times, string what, int limit = 1000)
    {
        var all = string.Join(", ", times);
        TestContext.Current.TestOutputHelper?.WriteLine($"{what}: {all} ms");
        Assert.True(times.Count(time => time <= limit) >= 19, $"Too slow: {what} took {all} ms.");
    }

    private static async Task ExpectRestaurantAsync(IPage page, string name)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = name, Level = 2, Exact = true })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Menu" })).ToBeVisibleAsync();
    }

    private async Task<IPage> OpenRestaurantsAsync()
    {
        var page = await LocalStack.OpenPageAsync(_browser);
        await page.GotoAsync($"{BaseUrl}/");
        return page;
    }

    // The page offers every city until one is chosen.
    private static async Task<IReadOnlyList<string>> ReadCitiesAsync(IPage page) =>
        await page.GetByRole(AriaRole.Group, new() { Name = "Cities" }).GetByRole(AriaRole.Button).AllInnerTextsAsync();

    private static ILocator CityBox(IPage page) =>
        page.GetByRole(AriaRole.Combobox, new() { Name = "City" });

    private static async Task ChooseAsync(IPage page, string city)
    {
        await CityBox(page).ClickAsync();
        await page.Keyboard.TypeAsync(city);
        // Enter takes the active option, which follows a moment after the last letter.
        await Expect(page.GetByRole(AriaRole.Option)).ToHaveTextAsync([city]);
        await Expect(CityBox(page)).ToHaveAttributeAsync("aria-activedescendant", new Regex(".+"));
        await page.Keyboard.PressAsync("Enter");
        await ExpectCityAsync(page, city);
    }

    // The count comes with the restaurants, so they are there too.
    private static Task ExpectCityAsync(IPage page, string city) =>
        Expect(Count(page, city)).ToBeVisibleAsync();

    private static ILocator Count(IPage page, string city) =>
        page.GetByRole(AriaRole.Status).Filter(new() { HasTextRegex = new Regex($"^\\d+ restaurants?( match(es)?)? in {city}$") });

    private record Card(string Name, string Cuisine);

    private static async Task<List<Card>> ReadCardsAsync(IPage page)
    {
        var names = await page.Locator("app-restaurant-card .name").AllInnerTextsAsync();
        var cuisines = await page.Locator("app-restaurant-card .muted").AllInnerTextsAsync();
        return [.. names.Zip(cuisines, (name, cuisine) => new Card(name, cuisine))];
    }

    private static Task<string[]> ReadLinksAsync(IPage page) =>
        page.GetByRole(AriaRole.Navigation, new() { Name = "Restaurants" })
            .GetByRole(AriaRole.Link)
            .EvaluateAllAsync<string[]>("links => links.map(link => link.getAttribute('href'))");
}
