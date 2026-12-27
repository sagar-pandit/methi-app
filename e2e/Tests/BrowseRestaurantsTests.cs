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
        await page.GotoAsync($"{BaseUrl}/restaurants");
        await ChooseAsync(page, "Pune");
        var address = page.Url;

        var tab = await browser.NewPageAsync();
        await tab.GotoAsync($"{BaseUrl}/restaurants");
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
        await Expect(page.GetByLabel("City").Locator("option:checked")).ToHaveTextAsync("Pune");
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
        var name = await link.Locator("[matListItemTitle]").InnerTextAsync();

        // One selection reaches the menu; SC-001 allows two.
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

    private static void ExpectFast(List<long> times, string what)
    {
        var all = string.Join(", ", times);
        TestContext.Current.TestOutputHelper?.WriteLine($"{what}: {all} ms");
        Assert.True(times.Count(time => time <= 1000) >= 19, $"Too slow: {what} took {all} ms.");
    }

    private static async Task ExpectRestaurantAsync(IPage page, string name)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 2 })).ToHaveTextAsync(name);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Menu" })).ToBeVisibleAsync();
    }

    private async Task<IPage> OpenRestaurantsAsync()
    {
        var page = await LocalStack.OpenPageAsync(_browser);
        await page.GotoAsync($"{BaseUrl}/restaurants");
        return page;
    }

    // The first option only asks for a choice.
    private static async Task<IReadOnlyList<string>> ReadCitiesAsync(IPage page) =>
        [.. (await page.GetByLabel("City").Locator("option").AllInnerTextsAsync()).Skip(1)];

    private static async Task ChooseAsync(IPage page, string city)
    {
        await page.GetByLabel("City").SelectOptionAsync(new SelectOptionValue { Label = city });
        await ExpectCityAsync(page, city);
    }

    // The count comes with the restaurants, so they are there too.
    private static Task ExpectCityAsync(IPage page, string city) =>
        Expect(Count(page, city)).ToBeVisibleAsync();

    private static ILocator Count(IPage page, string city) =>
        page.GetByRole(AriaRole.Status).Filter(new() { HasTextRegex = new Regex($"^\\d+ restaurants? in {city}$") });

    private static Task<string[]> ReadLinksAsync(IPage page) =>
        page.GetByRole(AriaRole.Navigation, new() { Name = "Restaurants" })
            .GetByRole(AriaRole.Link)
            .EvaluateAllAsync<string[]>("links => links.map(link => link.getAttribute('href'))");
}
