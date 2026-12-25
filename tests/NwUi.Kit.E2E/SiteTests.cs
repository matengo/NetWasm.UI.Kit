using System.Text.Json;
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
    public async Task Docs_page_links_to_the_themes_page()
    {
        await OpenAsync("/docs");
        await Page.GetByRole(AriaRole.Link, new() { Name = "the themes page" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Themes", Level = 1 })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Themes_page_changes_the_whole_site_and_says_how_to_use_the_theme()
    {
        await OpenAsync("/themes");
        var primary = Page.GetByRole(AriaRole.Button, new() { Name = "Send", Exact = true });
        var before = await primary.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor");
        async Task PickAsync(string choice, string option) => await Page.GetByRole(AriaRole.Group, new() { Name = choice })
            .GetByRole(AriaRole.Button, new() { Name = option, Exact = true }).ClickAsync();

        await PickAsync("Accent colour", "violet");
        await PickAsync("Font", "serif");
        await Page.GetByLabel("Radius").FillAsync("0");

        var command = Page.GetByLabel("Apply the theme");
        await Expect(command).ToHaveTextAsync("dotnet nwui apply violet-r0-serif");
        await Expect(Page.GetByLabel("Theme CSS")).ToContainTextAsync("--radius: 0rem;");
        await Expect(primary).ToHaveCSSAsync("border-top-left-radius", "0px");
        await Expect(primary).ToHaveCSSAsync("font-family", new Regex("Georgia"));
        await Expect(primary).Not.ToHaveCSSAsync("background-color", before);

        await Page.GetByLabel("Own colour: hue").FillAsync("120");
        await Expect(command).ToHaveTextAsync("dotnet nwui apply h120c14-r0-serif");

        // It lasts on other pages and after a reload.
        await OpenAsync("/button");
        await Expect(Page.Locator("main [data-slot=button]").First).ToHaveCSSAsync("font-family", new Regex("Georgia"));

        await OpenAsync("/themes");
        await Expect(Page.GetByLabel("Own colour: hue")).ToHaveValueAsync("120");
        await Page.GetByTestId("theme-reset").ClickAsync();
        await Expect(command).ToHaveTextAsync("dotnet nwui apply neutral");
        await Expect(primary).ToHaveCSSAsync("background-color", before);
        await Expect(Page.GetByLabel("Radius")).ToHaveValueAsync("10");
    }

    [Theory]
    [InlineData("Docs", "/docs", "Getting started")]
    [InlineData("Components", "/components", "Components")]
    [InlineData("Examples", "/examples", "Examples")]
    [InlineData("Themes", "/themes", "Themes")]
    [InlineData("Charts", "/charts", "Charts")]
    public async Task Top_menu_leads_to_the_page_and_marks_it(string link, string path, string heading)
    {
        await OpenAsync("/");
        var menu = Page.GetByRole(AriaRole.Navigation, new() { Name = "Main" }).GetByRole(AriaRole.Link, new() { Name = link });
        await menu.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(path + "$"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = heading, Level = 1 })).ToBeVisibleAsync();
        await Expect(menu).ToHaveAttributeAsync("aria-current", "page");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/docs/agents")]
    [InlineData("/components")]
    [InlineData("/examples")]
    [InlineData("/themes")]
    [InlineData("/charts")]
    public async Task Pages_fit_a_phone(string path)
    {
        await Page.SetViewportSizeAsync(375, 740);
        await OpenAsync(path);
        var overflow = await Page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The page is {overflow}px wider than the screen");
    }

    [Fact]
    public async Task Theme_list_changes_the_site_on_any_page_and_is_remembered()
    {
        await OpenAsync("/button");
        var picker = Page.GetByTestId("theme-picker");
        var button = Page.Locator("main [data-slot=button]").First;
        await picker.ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Newsprint" }).ClickAsync();
        await Expect(picker).ToContainTextAsync("Newsprint");
        await Expect(button).ToHaveCSSAsync("font-family", new Regex("Georgia"));

        await OpenAsync("/themes");
        await Expect(picker).ToContainTextAsync("Newsprint");
        await Expect(Page.GetByLabel("Apply the theme")).ToHaveTextAsync("dotnet nwui apply newsprint");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Use Default" }).ClickAsync();
        await Expect(picker).ToContainTextAsync("Default");
        await Expect(Page.GetByLabel("Apply the theme")).ToHaveTextAsync("dotnet nwui apply neutral");
    }

    [Fact]
    public async Task Own_theme_is_shared_as_a_file_in_a_pull_request()
    {
        await OpenAsync("/themes");
        var name = Page.GetByLabel("Theme name");
        var link = Page.GetByRole(AriaRole.Link, new() { Name = "Share it as a pull request" });
        await Expect(name).ToBeHiddenAsync();
        await Page.GetByRole(AriaRole.Group, new() { Name = "Accent colour" }).GetByRole(AriaRole.Button, new() { Name = "violet" }).ClickAsync();
        await Expect(Page.GetByTestId("theme-picker")).ToContainTextAsync("Your own");

        await name.FillAsync("Ocean");
        await Page.GetByLabel("Your GitHub user name").FillAsync("ada");
        await Page.GetByLabel("One sentence about it").FillAsync("Grapes \"& cream\", 100% round.");
        await Expect(Page.GetByText("There is already something called ocean.")).ToBeVisibleAsync();
        await Expect(link).ToBeHiddenAsync();

        await name.FillAsync("My Grape!");
        await Expect(link).ToBeVisibleAsync();
        var address = (await link.GetAttributeAsync("href"))!;
        Assert.StartsWith("https://github.com/matengo/NetWasm.UI.Kit/new/main/themes?filename=my-grape.json&value=", address);
        var file = JsonDocument.Parse(Uri.UnescapeDataString(address[(address.IndexOf("&value=") + 7)..])).RootElement;
        Assert.Equal("my-grape", file.GetProperty("name").GetString());
        Assert.Equal("My Grape!", file.GetProperty("title").GetString());
        Assert.Equal("ada", file.GetProperty("author").GetString());
        Assert.Equal("Grapes & cream, 100% round.", file.GetProperty("description").GetString());
        Assert.Equal("violet", file.GetProperty("theme").GetString());
    }

    [Fact]
    public async Task Front_page_cards_are_live()
    {
        await OpenAsync("/");
        var price = Page.GetByTestId("plan-price");
        await Expect(price).ToContainTextAsync("120");
        await Page.GetByRole(AriaRole.Radio, new() { Name = "Starter" }).CheckAsync();
        await Expect(price).ToContainTextAsync("64");

        await Page.GetByPlaceholder("Write a message").FillAsync("Done.");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.GetByText("Done.", new() { Exact = true })).ToBeVisibleAsync();

        var add = Page.GetByRole(AriaRole.Button, new() { Name = "Add the card" });
        await add.ClickAsync();
        await Expect(Page.GetByLabel("Name on the card")).ToHaveAttributeAsync("aria-invalid", "true");
        await Page.GetByLabel("Name on the card").FillAsync("Ada Lovelace");
        await Page.GetByLabel("Card number").FillAsync("1234 5678 9012 3456");
        await add.ClickAsync();
        await Expect(Page.Locator("[data-slot=toast]")).ToContainTextAsync("Card added");
    }

    [Fact]
    public async Task Components_page_finds_components()
    {
        await OpenAsync("/components");
        await Page.GetByRole(AriaRole.Searchbox).FillAsync("sonner");
        await Expect(Page.Locator("main").GetByRole(AriaRole.Link)).ToHaveCountAsync(1);
        await Page.Locator("main").GetByRole(AriaRole.Link, new() { Name = "Toast" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Toast", Level = 1 })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("/llms.txt", "/dialog.md)")]
    [InlineData("/llms-full.txt", "dotnet nwui add dialog")]
    [InlineData("/dialog.md", "# Dialog")]
    public async Task Site_is_published_as_text_for_agents(string path, string content)
    {
        var response = await Page.APIRequest.GetAsync(path);
        Assert.True(response.Ok);
        Assert.Contains(content, await response.TextAsync());
    }

    [Fact]
    public async Task Icons_page_finds_icons_by_name_and_subject_and_copies_the_tag()
    {
        await Page.AddInitScriptAsync("Object.defineProperty(navigator, 'clipboard', { value: { writeText: t => { window.copied = t; return Promise.resolve(); } } });");
        await OpenAsync("/icons");
        var count = Page.GetByTestId("icon-count");
        await Expect(count).ToContainTextAsync("The first 96 of");

        var search = Page.GetByRole(AriaRole.Searchbox);
        await search.FillAsync("rubbish");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Trash", Exact = true }).ClickAsync();
        await Expect(Page.Locator("[data-slot=toast]")).ToContainTextAsync("Copied Trash");
        Assert.Equal("<Icon Of=\"@Lucide.Trash\" />", await Page.EvaluateAsync<string>("window.copied"));

        await search.FillAsync("no such icon");
        await Expect(count).ToHaveTextAsync("No icon matches.");
    }

    [Theory]
    [InlineData("login", "form")]
    [InlineData("dashboard", "dropdownmenu")]
    [InlineData("settings", "alertdialog")]
    [InlineData("tasks", "checkbox")]
    public async Task Example_pages_show_their_command_and_source_and_fit_a_phone(string name, string component)
    {
        await OpenAsync("/examples/" + name);

        await Expect(Page.GetByLabel("Command")).ToContainTextAsync(component);
        var source = Page.GetByRole(AriaRole.Region, new() { Name = "Source", Exact = true });
        await Expect(source).ToContainTextAsync("@using MyApp.Components.UI");
        await Expect(source).Not.ToContainTextAsync("data-testid");
        await Page.SetViewportSizeAsync(375, 740);
        var overflow = await Page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The page is {overflow}px wider than the screen");
    }

    [Fact]
    public async Task Sign_in_example_validates_and_shows_the_servers_answer()
    {
        await OpenAsync("/examples/login");
        var example = Page.GetByTestId("example");
        var submit = example.GetByRole(AriaRole.Button, new() { Name = "Sign in" });
        await submit.ClickAsync();
        await Expect(example.GetByText("Enter your email.")).ToBeVisibleAsync();

        await example.GetByRole(AriaRole.Textbox, new() { Name = "Email" }).FillAsync("ada@example.com");
        await example.GetByLabel("Password", new() { Exact = true }).FillAsync("wrong");
        await submit.ClickAsync();
        await Expect(example.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Could not sign in" })).ToBeVisibleAsync();

        await example.GetByLabel("Password", new() { Exact = true }).FillAsync("lovelace");
        await submit.ClickAsync();
        await Expect(Page.Locator("[data-slot=toast]")).ToContainTextAsync("ada@example.com");
    }

    [Fact]
    public async Task Dashboard_example_changes_period_and_orders()
    {
        await OpenAsync("/examples/dashboard");
        var example = Page.GetByTestId("example");
        await example.GetByRole(AriaRole.Combobox, new() { Name = "Period" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "This month" }).ClickAsync();
        await Expect(example.Locator("[data-slot=card-title]", new() { HasText = "Orders per week" })).ToBeVisibleAsync();
        await Expect(example.Locator("svg text", new() { HasText = "Week 4" })).ToBeVisibleAsync();

        await example.GetByRole(AriaRole.Button, new() { Name = "Actions for Grace Hopper" }).ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Cancel the order" }).ClickAsync();
        await Expect(example.GetByRole(AriaRole.Region, new() { Name = "Latest orders" }).GetByRole(AriaRole.Row)).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task Tasks_example_adds_filters_and_restores()
    {
        await OpenAsync("/examples/tasks");
        var example = Page.GetByTestId("example");
        var boxes = example.GetByRole(AriaRole.Checkbox);
        await example.GetByLabel("New task").FillAsync("Buy milk");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(boxes).ToHaveCountAsync(4);
        await Expect(example.GetByLabel("New task")).ToHaveValueAsync("");

        await example.GetByRole(AriaRole.Button, new() { Name = "Open", Exact = true }).ClickAsync();
        await example.GetByRole(AriaRole.Checkbox, new() { Name = "Buy milk" }).ClickAsync();
        await Expect(boxes).ToHaveCountAsync(2);
        await Expect(Page.GetByTestId("tasks-left")).ToHaveTextAsync("2 tasks left.");

        await example.GetByRole(AriaRole.Button, new() { Name = "Remove Reply to Grace" }).ClickAsync();
        await Expect(boxes).ToHaveCountAsync(1);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        await Expect(boxes).ToHaveCountAsync(2);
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