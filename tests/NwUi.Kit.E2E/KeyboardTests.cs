using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>
/// Keyboard smoke tests for the interactive components. Left-to-right only for arrow keys: horizontal arrow keys do
/// not follow <c>dir</c> yet (matengo/NetWasm.UI#70).
/// </summary>
public sealed class KeyboardTests(ShowcaseFixture app) : PageTest(app)
{
    [Fact]
    public async Task Tabs_move_with_arrow_keys_home_and_end()
    {
        await OpenAsync("/tabs");
        var tabs = Page.Locator("[role=tablist]").First.Locator("[role=tab]");
        var account = tabs.Nth(0);
        var password = tabs.Nth(1);

        await account.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(password).ToBeFocusedAsync();
        await Expect(password).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(Page.GetByLabel("Current password")).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(account).ToBeFocusedAsync();
        await Expect(account).ToHaveAttributeAsync("aria-selected", "true");

        await Page.Keyboard.PressAsync("End");
        await Expect(password).ToHaveAttributeAsync("aria-selected", "true");
        await Page.Keyboard.PressAsync("Home");
        await Expect(account).ToHaveAttributeAsync("aria-selected", "true");
    }

    [Fact]
    public async Task Vertical_tabs_move_with_up_and_down()
    {
        await OpenAsync("/tabs");
        var tabs = Page.Locator("[role=tablist]").Nth(1).Locator("[role=tab]");

        await tabs.Nth(0).FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(tabs.Nth(0)).ToHaveAttributeAsync("aria-selected", "true");
    }

    [Fact]
    public async Task Space_toggles_the_checkbox()
    {
        await OpenAsync("/checkbox");
        var terms = Page.Locator("#terms");
        var state = Page.Locator("[data-testid=terms-state]");
        var before = await state.TextContentAsync();

        await terms.FocusAsync();
        await Page.Keyboard.PressAsync("Space");
        await Expect(terms).ToBeCheckedAsync();
        await Expect(state).Not.ToHaveTextAsync(before ?? string.Empty);

        await Page.Keyboard.PressAsync("Space");
        await Expect(terms).Not.ToBeCheckedAsync();
        await Expect(state).ToHaveTextAsync(before ?? string.Empty);
    }

    [Fact]
    public async Task Space_toggles_the_switch()
    {
        await OpenAsync("/switch");
        var airplane = Page.Locator("#airplane");
        var badge = Page.Locator("[data-slot=badge]").First;

        await airplane.FocusAsync();
        await Page.Keyboard.PressAsync("Space");
        await Expect(airplane).ToBeCheckedAsync();
        await Expect(airplane).ToHaveAttributeAsync("data-state", "checked");
        await Expect(badge).ToHaveTextAsync("On");

        await Page.Keyboard.PressAsync("Space");
        await Expect(airplane).Not.ToBeCheckedAsync();
        await Expect(badge).ToHaveTextAsync("Off");
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData("Space")]
    public async Task Key_toggles_the_collapsible(string key)
    {
        await OpenAsync("/collapsible");
        var trigger = Page.Locator("[data-slot=collapsible] > button").First;
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync(key);
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Page.GetByText("matengo/NetWasm.UI.Kit")).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync(key);
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }
}
