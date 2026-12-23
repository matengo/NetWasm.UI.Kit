using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>Tests what the showcase adds around the components: source code, theme, navigation and the registry.</summary>
public sealed class SiteTests(ShowcaseFixture app) : PageTest(app)
{
    private static readonly Regex Dark = new(@"(^|\s)dark(\s|$)");

    [Fact]
    public async Task Component_page_shows_command_source_and_parameters()
    {
        await OpenAsync("/collapsible");

        await Expect(Page).ToHaveTitleAsync("Collapsible - NetWasm.UI Kit");
        await Expect(Page.GetByLabel("Command")).ToHaveTextAsync("dotnet nwui add collapsible");
        var source = Page.GetByLabel("Collapsible source");
        await Expect(source).ToContainTextAsync("<Collapsible @bind-Open=\"open\"");
        await Expect(source).ToContainTextAsync("Signal<bool> open = new(false);");
        await Expect(Page.GetByRole(AriaRole.Region, new() { Name = "Collapsible parameters" })).ToContainTextAsync("DefaultOpen");
    }

    [Fact]
    public async Task Copy_button_copies_the_source()
    {
        // Only Chromium lets a test read the clipboard, so the page's own writeText is observed instead.
        await Page.AddInitScriptAsync("Object.defineProperty(navigator, 'clipboard', { value: { writeText: t => { window.copied = t; return Promise.resolve(); } } });");
        await OpenAsync("/button");

        var copy = Page.GetByRole(AriaRole.Button, new() { Name = "Copy", Exact = true }).First;
        await copy.ClickAsync();

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Copied" })).ToBeVisibleAsync();
        Assert.Equal("dotnet nwui add button", await Page.EvaluateAsync<string>("window.copied"));
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Copied" })).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Theme_follows_the_system_until_the_user_picks_one()
    {
        var root = Page.Locator("#app > div").First;
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await OpenAsync("/");
        await Expect(root).ToHaveClassAsync(Dark);

        await Page.ClickAsync("[data-testid=theme-toggle]");
        await Expect(root).Not.ToHaveClassAsync(Dark);

        await OpenAsync("/button");
        await Expect(root).Not.ToHaveClassAsync(Dark);
    }

    [Fact]
    public async Task Narrow_screen_navigates_through_the_menu()
    {
        await Page.SetViewportSizeAsync(375, 740);
        await Page.GotoAsync("/");
        await Page.ClickAsync("[data-testid=mobile-nav]");
        var nav = Page.GetByRole(AriaRole.Navigation, new() { Name = "Pages" });
        await nav.GetByRole(AriaRole.Link, new() { Name = "Tabs" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/tabs$"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Tabs", Level = 1 })).ToBeVisibleAsync();
        await Expect(nav).ToBeHiddenAsync();
        var overflow = await Page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The page is {overflow}px wider than the screen");
    }

    [Fact]
    public async Task Registry_is_published_as_json()
    {
        var index = await (await Page.APIRequest.GetAsync("/r/index.json")).JsonAsync();
        var items = index!.Value.GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);

        var first = await (await Page.APIRequest.GetAsync("/r/" + items[0].GetProperty("url").GetString())).JsonAsync();
        Assert.Contains("namespace", first!.Value.GetProperty("files")[0].GetProperty("content").GetString());
    }
}