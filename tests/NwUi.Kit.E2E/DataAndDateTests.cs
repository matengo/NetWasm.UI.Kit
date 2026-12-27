using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>Tests the calendar, the date pickers, the data table and the sidebar in a browser.</summary>
public sealed class DataAndDateTests(ShowcaseFixture app) : PageTest(app)
{
    [Fact]
    public async Task Calendar_keys_move_the_focus_and_enter_picks()
    {
        await OpenAsync("/calendar");
        // May 17, 1990 is picked in this one. The arrow keys must not scroll the page or leave the calendar.
        var calendar = Page.Locator("[data-slot=calendar]", new() { HasText = "1990" }).First;
        await calendar.Locator("[data-slot=calendar-day][tabindex='0']").FocusAsync();

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(calendar.Locator("[data-slot=calendar-day]:focus")).ToHaveTextAsync("24");
        await Page.Keyboard.PressAsync("PageDown");
        await Expect(calendar.Locator("[data-slot=calendar-day]:focus")).ToHaveAccessibleNameAsync(new Regex("June 24, 1990"));
        await Page.Keyboard.PressAsync("Shift+PageUp");
        await Expect(calendar.Locator("[data-slot=calendar-day]:focus")).ToHaveAccessibleNameAsync(new Regex("June 24, 1989"));

        await Page.Keyboard.PressAsync("Enter");
        await Expect(calendar.Locator("[data-slot=calendar-day]:focus")).ToHaveAccessibleNameAsync(new Regex("June 24, 1989"));
        await Expect(calendar.Locator("[aria-selected=true]")).ToHaveTextAsync("24");
    }

    /// <summary>The app itself has no time zone. At any time of day, one of these has another date than UTC.</summary>
    [Theory]
    [InlineData("Pacific/Kiritimati", 14)]
    [InlineData("Pacific/Midway", -11)]
    public async Task Today_is_the_date_where_the_user_is(string timeZone, int hours)
    {
        await using var context = await App.Browser.NewContextAsync(new() { BaseURL = App.BaseUrl, TimezoneId = timeZone });
        var page = await context.NewPageAsync();
        string Today() => DateTime.UtcNow.AddHours(hours).ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        var before = Today();
        await page.GotoAsync("/calendar");

        var name = await page.Locator("[data-slot=calendar-day][aria-current=date]").First.GetAttributeAsync("aria-label");

        // Twice, for when midnight passes in between.
        Assert.True(name!.Contains(before, StringComparison.Ordinal) || name.Contains(Today(), StringComparison.Ordinal), $"{name} is not {before}");
    }

    [Fact]
    public async Task Date_picker_picks_a_day_and_gives_the_focus_back()
    {
        await OpenAsync("/datepicker");
        var button = Page.GetByLabel("Due date");
        var panel = Page.Locator("[data-slot=popover-content]:popover-open");
        await button.FocusAsync();

        await Page.Keyboard.PressAsync("Enter");
        await Expect(panel.Locator("[data-slot=calendar-day]:focus")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(button).ToBeFocusedAsync();
        await Expect(Page.GetByTestId("date-state")).ToHaveTextAsync("Nothing picked.");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(panel.Locator("[data-slot=calendar-day]:focus")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(button).ToBeFocusedAsync();
        await Expect(Page.GetByTestId("date-state")).ToHaveTextAsync(new Regex(@"^Picked: \d{4}-\d\d-\d\d$"));
    }

    [Fact]
    public async Task Date_picker_in_a_form_shows_its_error_and_takes_the_focus()
    {
        await OpenAsync("/datepicker");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Order", Exact = true }).ClickAsync();

        await Expect(Page.GetByText("Pick a day.", new() { Exact = true })).ToBeVisibleAsync();
        var button = Page.GetByLabel("Delivery");
        await Expect(button).ToBeFocusedAsync();
        await Expect(button).ToHaveAttributeAsync("aria-invalid", "true");
    }

    [Fact]
    public async Task Data_table_sorts_searches_and_removes()
    {
        await OpenAsync("/datatable");
        var table = Page.Locator("[data-slot=data-table]").First;
        var names = table.Locator("tbody tr td:nth-child(2)");
        await Expect(names).ToHaveCountAsync(5);

        await table.GetByRole(AriaRole.Button, new() { Name = "Diameter" }).ClickAsync();
        await Expect(names).ToHaveTextAsync(["Mercury", "Mars", "Venus", "Earth", "Neptune"]);
        await table.GetByRole(AriaRole.Button, new() { Name = "Page 2" }).ClickAsync();
        await Expect(names).ToHaveTextAsync(["Uranus", "Saturn", "Jupiter"]);

        await table.GetByLabel("Search planets").FillAsync("ice");
        await Expect(names).ToHaveTextAsync(["Neptune", "Uranus"]);

        await table.GetByRole(AriaRole.Button, new() { Name = "Actions for Neptune" }).ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Remove" }).ClickAsync();
        await Expect(names).ToHaveTextAsync(["Uranus"]);
    }

    [Fact]
    public async Task Sidebar_collapses_to_icons()
    {
        await OpenAsync("/sidebar");
        var layout = Page.Locator("[data-slot=sidebar-layout]").First;
        var sidebar = layout.Locator("[data-slot=sidebar]");
        await Expect(sidebar).ToHaveCSSAsync("width", "224px");

        await layout.Locator("[data-slot=sidebar-trigger]").ClickAsync();

        await Expect(sidebar).ToHaveCSSAsync("width", "52px");
        // The text is out of sight, but still the link's name.
        await Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Calendar" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Sidebar_is_a_sheet_on_a_narrow_screen_and_a_link_closes_it()
    {
        await Page.SetViewportSizeAsync(390, 800);
        await OpenAsync("/examples/customers");
        await Page.Locator("[data-slot=sidebar-trigger]").ClickAsync();
        var sheet = Page.Locator("dialog[open]");
        await Expect(sheet).ToBeVisibleAsync();

        await sheet.GetByRole(AriaRole.Link, new() { Name = "Tasks" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/examples/tasks$"));
        await Expect(sheet).ToHaveCountAsync(0);
    }
}