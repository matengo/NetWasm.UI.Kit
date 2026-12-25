using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>The overlays in a real browser: focus, keys, placement and what CSS adds on top of the primitives.</summary>
public sealed class OverlayTests(ShowcaseFixture app) : PageTest(app)
{
    [Fact]
    public async Task Dialog_keeps_focus_inside_locks_scroll_and_gives_focus_back()
    {
        await OpenAsync("/dialog");
        var trigger = Page.Locator("[data-slot=dialog-trigger]").First;
        var dialog = Page.Locator("dialog[open]");

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(Page.Locator("#dialog-name")).ToBeFocusedAsync();
        Assert.Equal("hidden", await Page.EvaluateAsync<string>("getComputedStyle(document.documentElement).overflow"));

        // Off the last button, focus goes round to the first field, or to the browser's own chrome, but never to the page.
        for (var i = 0; i < 6; i++)
        {
            await Page.Keyboard.PressAsync("Tab");
            Assert.True(await Page.EvaluateAsync<bool>("document.activeElement === document.body || !!document.activeElement.closest('dialog')"));
        }

        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        Assert.NotEqual("hidden", await Page.EvaluateAsync<string>("getComputedStyle(document.documentElement).overflow"));
    }

    [Fact]
    public async Task Dialog_is_centred_and_closes_on_a_click_outside()
    {
        await OpenAsync("/dialog");
        await Page.Locator("[data-slot=dialog-trigger]").First.ClickAsync();
        var dialog = Page.Locator("dialog[open]");
        await Expect(dialog).ToHaveCSSAsync("opacity", "1");
        await Expect(dialog).ToHaveCSSAsync("scale", "1");

        var box = (await dialog.BoundingBoxAsync())!;
        var view = Page.ViewportSize!;
        Assert.InRange(box.X + box.Width / 2 - view.Width / 2.0, -10, 10);
        Assert.InRange(box.Y + box.Height / 2 - view.Height / 2.0, -10, 10);

        await Page.Mouse.ClickAsync(5, 5);
        await Expect(dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Alert_dialog_starts_on_cancel_and_stays_open_on_a_click_outside()
    {
        await OpenAsync("/alertdialog");
        await Page.Locator("[data-slot=alert-dialog-trigger]").First.ClickAsync();
        var dialog = Page.Locator("dialog[open]");
        await Expect(Page.Locator("[data-slot=alert-dialog-cancel]")).ToBeFocusedAsync();

        await Page.Mouse.ClickAsync(5, 5);
        await Expect(dialog).ToBeVisibleAsync();

        await Page.Locator("[data-slot=alert-dialog-action]").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Page.Locator("[data-testid=alert-dialog-state]")).ToHaveTextAsync("Account deleted.");
    }

    [Theory]
    [InlineData("ltr", true)]
    [InlineData("rtl", false)]
    public async Task Sheet_comes_from_the_end_edge(string dir, bool right)
    {
        await OpenAsync("/sheet");
        await SetDirectionAsync(dir);
        await Page.Locator("[data-slot=sheet-trigger]").First.ClickAsync();
        var sheet = Page.Locator("dialog[open]");
        await Expect(sheet).ToHaveCSSAsync("translate", "0px");

        var box = (await sheet.BoundingBoxAsync())!;
        var width = await Page.EvaluateAsync<int>("document.documentElement.clientWidth");
        Assert.Equal(right ? width : 0, right ? box.X + box.Width : box.X, tolerance: 1.0);
        Assert.Equal(Page.ViewportSize!.Height, box.Height, tolerance: 1.0);
    }

    [Theory]
    [InlineData("ltr")]
    [InlineData("rtl")]
    public async Task Menu_lines_up_with_the_start_of_its_trigger(string dir)
    {
        await OpenAsync("/dropdownmenu");
        await SetDirectionAsync(dir);
        var trigger = Page.Locator("[data-slot=dropdown-menu-trigger]").First;
        await trigger.ClickAsync();
        var menu = Page.Locator("[role=menu]").First;
        await Expect(menu).ToHaveCSSAsync("opacity", "1");

        var anchor = (await trigger.BoundingBoxAsync())!;
        var panel = (await menu.BoundingBoxAsync())!;
        if (dir == "ltr")
        {
            Assert.Equal(anchor.X, panel.X, tolerance: 1.0);
        }
        else
        {
            Assert.Equal(anchor.X + anchor.Width, panel.X + panel.Width, tolerance: 1.0);
        }
    }

    [Fact]
    public async Task Menu_moves_with_arrow_keys_and_typeahead()
    {
        await OpenAsync("/dropdownmenu");
        var trigger = Page.Locator("[data-slot=dropdown-menu-trigger]").First;
        var items = Page.Locator("[role=menu]").First.Locator("[role=menuitem]");

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(items.Nth(0)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("s");
        await Expect(items.Nth(1)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page.Locator("[role=menu]").First).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-testid=menu-state]")).ToHaveTextAsync("Last picked: Settings");
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Menu_checkbox_item_shows_its_state()
    {
        await OpenAsync("/dropdownmenu");
        var trigger = Page.Locator("[data-slot=dropdown-menu-trigger]").Nth(1);
        var item = Page.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Activity bar" });

        await trigger.ClickAsync();
        await Expect(item).ToHaveAttributeAsync("aria-checked", "false");
        await Expect(item.Locator("svg")).ToBeHiddenAsync();
        await item.ClickAsync();

        await trigger.ClickAsync();
        await Expect(item).ToHaveAttributeAsync("aria-checked", "true");
        await Expect(item.Locator("svg")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Popover_focuses_its_first_field_and_escape_gives_focus_back()
    {
        await OpenAsync("/popover");
        var trigger = Page.Locator("[data-slot=popover-trigger]").First;

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.Locator("#popover-width")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator("[data-slot=popover-content]").First).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Select_picks_with_the_keyboard_and_is_as_wide_as_its_trigger()
    {
        await OpenAsync("/select");
        var trigger = Page.Locator("main [data-slot=select-trigger]").First;
        var list = Page.Locator("main [role=listbox]").First;

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(list).ToHaveCSSAsync("opacity", "1");
        var anchor = (await trigger.BoundingBoxAsync())!;
        var panel = (await list.BoundingBoxAsync())!;
        Assert.True(panel.Width >= anchor.Width - 1, $"list {panel.Width}, trigger {anchor.Width}");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(list).ToBeHiddenAsync();
        await Expect(trigger).ToHaveTextAsync("Banana");
        await Expect(Page.Locator("[data-testid=select-state]")).ToHaveTextAsync("Picked: banana");
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Tooltip_opens_on_focus_and_closes_on_escape()
    {
        await OpenAsync("/tooltip");
        var tooltip = Page.Locator("[role=tooltip]").First;

        await Page.Keyboard.PressAsync("Tab");
        await Page.Locator("[data-slot=tooltip-trigger]").First.FocusAsync();
        await Expect(tooltip).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(tooltip).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Accordion_moves_with_arrow_keys_and_hides_closed_content()
    {
        await OpenAsync("/accordion");
        var accordion = Page.Locator("[data-slot=accordion]").First;
        var triggers = accordion.Locator("[data-slot=accordion-trigger]");
        var contents = accordion.Locator("[data-slot=accordion-content]");
        await Expect(contents.Nth(0)).ToBeVisibleAsync();

        await triggers.Nth(0).FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(triggers.Nth(1)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(contents.Nth(1)).ToBeVisibleAsync();
        await Expect(contents.Nth(0)).ToHaveCSSAsync("display", "none");
    }

    [Fact]
    public async Task Radio_group_moves_with_arrow_keys()
    {
        await OpenAsync("/radiogroup");
        await Page.Locator("#density-comfortable").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");

        await Expect(Page.Locator("#density-compact")).ToBeCheckedAsync();
        await Expect(Page.Locator("[data-testid=radio-state]")).ToHaveTextAsync("Picked: compact");
    }

    private async Task SetDirectionAsync(string dir)
    {
        if (dir == "rtl")
        {
            await Page.ClickAsync("[data-testid=dir-toggle]");
            await Expect(Page.Locator("#app > div").First).ToHaveAttributeAsync("dir", "rtl");
        }
    }
}