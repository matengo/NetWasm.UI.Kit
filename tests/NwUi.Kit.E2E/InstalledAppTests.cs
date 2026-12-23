using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>
/// Checks an app that got its components from the packed CLI. tests/smoke-test.ps1 creates the app, points
/// <c>KIT_E2E_APP</c> at it and runs only these tests.
/// </summary>
public sealed class InstalledAppTests(ShowcaseFixture app) : PageTest(app)
{
    public static string? AppDirectory => Environment.GetEnvironmentVariable("KIT_E2E_APP") is { Length: > 0 } app ? app : null;

    [InstalledAppFact]
    public async Task Dialog_opens_styled_and_closes_with_Escape()
    {
        await Page.GotoAsync("/");
        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = "Open" });
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Installed" });

        // The Kit's primary colour: Tailwind saw the components, and the template's own CSS does not win.
        await Expect(trigger).ToHaveCSSAsync("background-color", "oklch(0.205 0 0)");
        await Expect(dialog).ToBeHiddenAsync();

        await trigger.ClickAsync();
        await Expect(dialog).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
    }

    private sealed class InstalledAppFactAttribute : FactAttribute
    {
        public InstalledAppFactAttribute() => Skip = AppDirectory is null ? "Runs from tests/smoke-test.ps1." : null;
    }
}
