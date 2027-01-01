using System.Text;
using System.Text.RegularExpressions;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace NwUi.Kit.E2E;

/// <summary>
/// Runs axe-core on every showcase page in light and dark, left-to-right and right-to-left, and fails on any violation.
/// </summary>
public sealed class AccessibilityTests(ShowcaseFixture app) : PageTest(app)
{
    private static readonly string[] Pages =
    [
        "/", "/docs", "/docs/agents", "/components", "/examples", "/accordion", "/alert", "/alertdialog", "/badge", "/button", "/card", "/chart", "/charts", "/checkbox", "/collapsible",
        "/combobox", "/command", "/dialog", "/direction", "/dropdownmenu", "/dropzone", "/form", "/input", "/label", "/popover", "/radiogroup", "/select", "/separator",
        "/sheet", "/skeleton", "/switch", "/tabs", "/textarea", "/toast", "/tooltip",
        "/avatar", "/breadcrumb", "/calendar", "/datatable", "/datepicker", "/empty", "/kbd", "/pagination", "/progress", "/sidebar", "/spinner", "/table", "/toggle", "/togglegroup",
        "/feed", "/messagelist", "/virtualtable", "/themes", "/icons", "/examples/login", "/examples/customers", "/examples/dashboard", "/examples/settings", "/examples/tasks",
    ];

    // ToHaveClassAsync with a string compares the whole class attribute; this matches the token only.
    private static readonly Regex DarkClass = new(@"(^|\s)dark(\s|$)");

    public static TheoryData<string, string, string> Cases()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var page in Pages)
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                foreach (var dir in new[] { "ltr", "rtl" })
                {
                    data.Add(page, theme, dir);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Page_has_no_axe_violations(string path, string theme, string dir)
    {
        await OpenAsync(path);

        // Colour transitions would let axe measure contrast halfway through a theme switch.
        await Page.AddStyleTagAsync(new() { Content = "*, *::before, *::after { transition: none !important; }" });

        var root = Page.Locator("#app > div").First;
        if (theme == "dark")
        {
            await Page.ClickAsync("[data-testid=theme-toggle]");
            await Assertions.Expect(root).ToHaveClassAsync(DarkClass);
        }

        if (dir == "rtl")
        {
            await Page.ClickAsync("[data-testid=dir-toggle]");
            await Assertions.Expect(root).ToHaveAttributeAsync("dir", "rtl");
        }

        var result = await Page.RunAxe();

        Assert.True(result.Violations.Length == 0, Describe(path, theme, dir, result.Violations));
    }

    [Theory]
    [InlineData("/alertdialog", "[data-slot=alert-dialog-trigger]", "[role=alertdialog]")]
    [InlineData("/combobox", "[data-slot=combobox-input]", "main [role=listbox]")]
    [InlineData("/combobox", "[data-slot=multi-combobox-input]", "[data-slot=multi-combobox-content]")]
    [InlineData("/command", "[data-testid=open-palette]", "dialog[open]")]
    [InlineData("/datepicker", "[data-slot=date-picker]", "[data-slot=popover-content]")]
    [InlineData("/dialog", "[data-slot=dialog-trigger]", "dialog[open]")]
    [InlineData("/dropdownmenu", "[data-slot=dropdown-menu-trigger]", "[role=menu]")]
    [InlineData("/popover", "[data-slot=popover-trigger]", "[data-slot=popover-content]")]
    [InlineData("/select", "main [data-slot=select-trigger]", "main [role=listbox]")]
    [InlineData("/sheet", "[data-slot=sheet-trigger]", "dialog[open]")]
    [InlineData("/toast", "main button:has-text('Message')", "[data-slot=toast]")]
    [InlineData("/tooltip", "[data-slot=tooltip-trigger]", "[role=tooltip]")]
    public async Task Open_overlay_has_no_axe_violations(string path, string trigger, string panel)
    {
        foreach (var theme in new[] { "light", "dark" })
        {
            await OpenAsync(path);
            await Page.AddStyleTagAsync(new() { Content = "*, *::before, *::after, *::backdrop { transition: none !important; }" });
            if (theme == "dark")
            {
                await Page.ClickAsync("[data-testid=theme-toggle]");
                await Assertions.Expect(Page.Locator("#app > div").First).ToHaveClassAsync(DarkClass);
            }

            var first = Page.Locator(trigger).First;
            await first.FocusAsync();
            if (path != "/tooltip")
            {
                await Page.Keyboard.PressAsync(path == "/combobox" ? "ArrowDown" : "Enter");
            }

            await Assertions.Expect(Page.Locator(panel).First).ToBeVisibleAsync();

            var result = await Page.RunAxe();

            Assert.True(result.Violations.Length == 0, Describe(path + " (open)", theme, "ltr", result.Violations));
        }
    }

    private static string Describe(string path, string theme, string dir, AxeResultItem[] violations)
    {
        var text = new StringBuilder($"axe found {violations.Length} violation(s) on {path} ({theme}, {dir}):");
        foreach (var v in violations)
        {
            text.AppendLine().Append($"- {v.Id} ({v.Impact}): {v.Help} {v.HelpUrl}");
            foreach (var node in v.Nodes)
            {
                var checks = node.Any.Concat(node.All).Concat(node.None).Select(c => c.Message);
                text.AppendLine().Append($"    {node.Target}: {string.Join("; ", checks)}");
            }
        }

        return text.ToString();
    }
}
