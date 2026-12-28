using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace Methi.E2E.Tests;

/// <summary>The home page (spec 011): every state of it, on a desktop and on a narrow phone.</summary>
public partial class AccessibilityTests
{
    /// <summary>What the page shows (data-model.md of spec 011), on a desktop and a narrow phone.</summary>
    public static TheoryData<string, int, int, string, string, int> HomePageStates()
    {
        (string Path, int CitiesStatus, int Status, string Answer, string Expected)[] states =
        [
            ("", 200, 200, "", "Choose a city to see its restaurants."),
            ("?cityId=nonsense", 200, 200, "", "City not found. Choose another city."),
            (CityPath, 500, 200, "", "Something went wrong."),
            (CityPath, 200, 200, "", "2 restaurants in Pune"),
            ($"{CityPath}&open=1&cuisine=South+Indian", 200, 200, "", "1 restaurant matches in Pune"),
            ($"{CityPath}&q=zzz", 200, 200, "", "No restaurants match in Pune."),
            (CityPath, 200, 200, "none", "There are no restaurants in Pune yet. Choose another city."),
            (CityPath, 200, 200, "too many", "Only the first 1 of 51 restaurants are shown."),
            (CityPath, 200, 429, "", "Too many requests."),
            (CityPath, 200, 500, "", "Something went wrong."),
            ($"{CityPath}&mode=dining-out", 200, 200, "", "Dining Out is coming soon."),
            ($"{CityPath}&mode=nightlife", 200, 200, "", "Nightlife is coming soon."),
        ];
        var data = new TheoryData<string, int, int, string, string, int>();
        foreach (var (path, citiesStatus, status, answer, expected) in states)
        {
            data.Add(path, citiesStatus, status, answer, expected, 1280);
            data.Add(path, citiesStatus, status, answer, expected, 360);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(HomePageStates))]
    public async Task The_home_page_and_its_states_have_no_violations(
        string path, int citiesStatus, int status, string answer, string expected, int width)
    {
        var page = await OpenHomeAsync(path, width, citiesStatus, status, answer);
        await Expect(page.GetByText(expected).First).ToBeVisibleAsync();

        await ExpectNoViolationsAsync(page);
        await ExpectNoSidewaysScrollingAsync(page);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(360)]
    public async Task The_open_list_of_cities_has_no_violations(int width)
    {
        var page = await OpenHomeAsync(CityPath, width);
        await CityBox(page).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Option)).ToHaveTextAsync(["Chennai", "Pune"]);
        await ExpectNoViolationsAsync(page);

        await page.Keyboard.TypeAsync("zzz");
        await Expect(page.GetByRole(AriaRole.Option)).ToHaveTextAsync(["No city matches"]);
        await ExpectNoViolationsAsync(page);
        await ExpectNoSidewaysScrollingAsync(page);
    }

    [Fact]
    public async Task The_open_list_of_cuisines_has_no_violations()
    {
        var page = await OpenHomeAsync(CityPath);
        await page.GetByRole(AriaRole.Button, new() { Name = "Cuisines", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Menuitemradio)).ToHaveTextAsync(["All cuisines", "Chinese", "South Indian"]);

        await ExpectNoViolationsAsync(page);
    }

    [Fact]
    public async Task The_page_stays_light_on_a_device_set_to_dark()
    {
        var page = await OpenHomeAsync(CityPath);
        await Expect(page.GetByText("2 restaurants in Pune")).ToBeVisibleAsync();
        const string colors = "() => [...document.querySelectorAll('*')].map(element => getComputedStyle(element))"
            + ".map(style => [style.color, style.backgroundColor, style.borderColor, style.fill].join()).join('\\n')";
        var light = await page.EvaluateAsync<string>(colors);

        await page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });

        Assert.True(await page.EvaluateAsync<bool>("() => matchMedia('(prefers-color-scheme: dark)').matches"));
        Assert.Equal(light, await page.EvaluateAsync<string>(colors));
    }

    [Fact]
    public async Task All_three_modes_fit_on_a_narrow_phone()
    {
        var page = await OpenHomeAsync(CityPath, width: 360);

        foreach (var mode in new[] { "Dining Out", "Delivery", "Nightlife" })
        {
            await Expect(page.GetByRole(AriaRole.Tab, new() { Name = mode })).ToBeInViewportAsync(new() { Ratio = 1 });
        }
    }

    [Fact]
    public async Task Every_picture_of_a_cuisine_can_be_loaded()
    {
        var page = await OpenHomeAsync("");
        var pictures = page.GetByRole(AriaRole.List, new() { Name = "Cuisines" }).Locator("img");
        await Expect(pictures).ToHaveCountAsync(14);

        await page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('app-cuisine-row img')].every(image => image.naturalWidth === 480)");
        var general = await page.APIRequest.GetAsync($"{BaseUrl}/cuisines/general.webp");
        Assert.Equal("image/webp", general.Headers["content-type"]);
    }

    [Fact]
    public async Task Choosing_a_city_works_with_the_keyboard_and_is_announced()
    {
        var page = await OpenHomeAsync("?cityId=c1&open=1");
        await Expect(CityBox(page)).ToHaveValueAsync("Chennai");

        // The name is selected, so typing replaces it.
        await page.TypeWithKeyboardAsync("app-city-box input", "pu");
        // Enter takes the active option, which follows a moment after the last letter.
        await Expect(CityBox(page)).ToHaveAttributeAsync("aria-activedescendant", new Regex(".+"));
        await page.Keyboard.PressAsync("Enter");

        await Expect(Announced(page, "2 restaurants in Pune")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync($"{BaseUrl}/{CityPath}");
        await Expect(CityBox(page)).ToBeFocusedAsync();
        await Expect(CityBox(page)).ToHaveValueAsync("Pune");

        // The box is still in use, and typing replaces the name again. Half a name is not a choice.
        await page.Keyboard.TypeAsync("chen");
        await Expect(CityBox(page)).ToHaveValueAsync("chen");
        await Expect(page.GetByRole(AriaRole.Option)).ToHaveTextAsync(["Chennai"]);
        await Expect(CityBox(page)).ToHaveAttributeAsync("aria-activedescendant", new Regex(".+"));
        await page.Keyboard.PressAsync("Tab");
        await Expect(CityBox(page)).ToHaveValueAsync("Pune");
        await Expect(page.GetByRole(AriaRole.Searchbox)).ToBeFocusedAsync();
        await Expect(page).ToHaveURLAsync($"{BaseUrl}/{CityPath}");
    }

    [Fact]
    public async Task Search_and_filters_work_with_the_keyboard_and_are_announced()
    {
        var page = await OpenHomeAsync(CityPath);
        await Expect(Announced(page, "2 restaurants in Pune")).ToBeVisibleAsync();

        await page.TypeWithKeyboardAsync("input[type=search]", "night owl");
        await Expect(Announced(page, "1 restaurant matches in Pune")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Searchbox)).ToHaveValueAsync("night owl");

        await page.PressWithKeyboardAsync("South Indian");
        await Expect(Announced(page, "No restaurants match in Pune.")).ToBeVisibleAsync();

        await page.PressWithKeyboardAsync("Clear filters");
        await Expect(Announced(page, "2 restaurants in Pune")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Searchbox)).ToHaveValueAsync("");
        await ExpectFocusThenTabToTheListAsync(page, Heading(page, "Restaurants in Pune"));

        await page.ReloadAsync();
        await page.PressWithKeyboardAsync("Open now");
        await Expect(Announced(page, "1 restaurant matches in Pune")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_modes_work_with_the_keyboard_and_are_announced()
    {
        var page = await OpenHomeAsync(CityPath);
        var delivery = page.GetByRole(AriaRole.Tab, new() { Name = "Delivery" });
        await Expect(delivery).ToHaveAttributeAsync("aria-selected", "true");

        await page.TypeWithKeyboardAsync("[role=tab][aria-selected=true]", "");
        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Announced(page, "Nightlife is coming soon.")).ToBeVisibleAsync();

        await page.PressWithKeyboardAsync(AriaRole.Link, "Back to Delivery");
        await Expect(delivery).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(Heading(page, "Restaurants in Pune")).ToBeFocusedAsync();
    }

    private async Task<IPage> OpenHomeAsync(
        string path, int width = 1280, int citiesStatus = 200, int status = 200, string answer = "")
    {
        var page = await LocalStack.OpenPageAsync(_browser);
        await page.SetViewportSizeAsync(width, 800);
        await page.RouteAsync(Api, route => AnswerAsync(route, status, Restaurants(answer)));
        await FakeSessionAsync(page, signedIn: false);
        await FakeCitiesAsync(page, citiesStatus);
        await page.GotoAsync($"{BaseUrl}/{path}");
        return page;
    }

    private static object Restaurants(string answer) => answer switch
    {
        "none" => new { items = Array.Empty<object>(), page = 1, pageSize = 50, totalCount = 0 },
        "too many" => new
        {
            items = new[] { new { id = "a1", name = "Dosa Corner", cuisine = "South Indian", isOpen = true } },
            page = 1,
            pageSize = 50,
            totalCount = 51,
        },
        _ => Listing(),
    };

    private static ILocator CityBox(IPage page) =>
        page.GetByRole(AriaRole.Combobox, new() { Name = "City" });

    private static ILocator Heading(IPage page, string name) =>
        page.GetByRole(AriaRole.Heading, new() { Name = name });

    private static ILocator Announced(IPage page, string text) =>
        page.GetByRole(AriaRole.Status).Filter(new() { HasText = text });

    private static async Task ExpectNoSidewaysScrollingAsync(IPage page) =>
        Assert.True(await page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"));
}
