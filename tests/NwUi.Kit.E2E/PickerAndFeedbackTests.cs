using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>Tests the comboboxes, the command palette, forms, toasts and the drop zone in a browser.</summary>
public sealed class PickerAndFeedbackTests(ShowcaseFixture app) : PageTest(app)
{
    [Fact]
    public async Task Combobox_filters_while_typing_and_enter_picks()
    {
        await OpenAsync("/combobox");
        var input = Page.GetByRole(AriaRole.Combobox, new() { Name = "Country", Exact = true });
        await input.FocusAsync();
        await Page.Keyboard.TypeAsync("nor");
        await Expect(Page.GetByRole(AriaRole.Option)).ToHaveTextAsync(["Norway"]);

        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page.GetByTestId("combobox-state")).ToHaveTextAsync("Picked: Norway");
        await Expect(input).ToHaveValueAsync("Norway");
        await Expect(input).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Page.GetByRole(AriaRole.Option)).ToHaveCountAsync(6);
    }

    [Fact]
    public async Task Multi_combobox_adds_chips_and_backspace_removes_them()
    {
        await OpenAsync("/combobox");
        var input = Page.GetByRole(AriaRole.Combobox, new() { Name = "Languages" });
        var chips = Page.Locator("[data-slot=multi-combobox-chip]");
        await Expect(chips).ToHaveCountAsync(1);

        await input.FocusAsync();
        await Page.Keyboard.TypeAsync("rust");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(chips).ToHaveCountAsync(2);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Remove C#" }).ClickAsync();
        await Expect(chips).ToHaveCountAsync(1);
        await Expect(chips.First).ToContainTextAsync("Rust");
    }

    [Fact]
    public async Task Command_palette_opens_with_the_shortcut_and_navigates()
    {
        await OpenAsync("/command");
        await Page.Keyboard.PressAsync("Control+k");
        var dialog = Page.Locator("dialog[open]");
        await Expect(dialog).ToBeVisibleAsync();

        await Page.Keyboard.TypeAsync("butt");
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page).ToHaveURLAsync(new Regex("/button$"));
        await Expect(dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Form_shows_errors_on_submit_and_focuses_the_first()
    {
        await OpenAsync("/form");
        var email = Page.GetByLabel("Email");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign up" }).ClickAsync();

        await Expect(Page.GetByText("Enter your email.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(email).ToBeFocusedAsync();
        await Expect(email).ToHaveAttributeAsync("aria-invalid", "true");

        await email.FillAsync("ada@example.com");
        await Page.GetByLabel("I accept the terms").CheckAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign up" }).ClickAsync();
        await Expect(Page.GetByTestId("form-state")).ToHaveTextAsync("Signed up as ada@example.com.");
    }

    [Fact]
    public async Task Toast_button_acts_and_closes_and_later_toasts_still_go_away()
    {
        await OpenAsync("/toast");
        var toasts = Page.Locator("[data-slot=toast]");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Archive" }).ClickAsync();
        await Expect(Page.GetByTestId("toast-state")).ToHaveTextAsync("Archived");
        await toasts.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        await Expect(Page.GetByTestId("toast-state")).ToHaveTextAsync("In the inbox");
        await Expect(toasts).ToHaveCountAsync(0);

        // The toast above was removed under the pointer. That must not leave later ones paused.
        await Page.GetByRole(AriaRole.Button, new() { Name = "Success" }).ClickAsync();
        await Expect(toasts).ToHaveCountAsync(1);
        await Expect(toasts).ToHaveCountAsync(0, new() { Timeout = 10_000 });
    }

    [Fact]
    public async Task Drop_zone_lists_files_and_says_what_is_wrong_with_them()
    {
        await OpenAsync("/dropzone");
        await Page.Locator("input[type=file]").First.SetInputFilesAsync(
        [
            new FilePayload { Name = "photo.png", MimeType = "image/png", Buffer = new byte[2048] },
            new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = new byte[10] },
        ]);

        var files = Page.GetByTestId("files").GetByRole(AriaRole.Listitem);
        await Expect(files).ToHaveCountAsync(2);
        await Expect(files.Nth(0)).ToContainTextAsync("2 KB");
        await Expect(files.Nth(1)).ToContainTextAsync("Not an image or PDF");
    }
}
