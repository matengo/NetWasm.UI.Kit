using System.Text;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using NwUi.Themes;

namespace NwUi.Kit.Showcase.Shared;

/// <summary>The theme the site shows itself in, edited on /themes. The code of nwui apply generates it.</summary>
internal static class SiteTheme
{
    public static Signal<bool> Dark { get; } = new(SiteJs.IsDark());

    /// <summary>Where the toasts are, for the toast page to change.</summary>
    public static Signal<string?> ToastPosition { get; } = new("bottom-end");

    /// <summary>What the list of themes has for the theme of kit.css, and for one that is put together on /themes.</summary>
    public const string Default = "neutral";

    public const string Own = "own";

    public static Theme Neutral { get; } = new();

    public static Signal<Theme> Current { get; } = new(Find(SiteJs.KitTheme()));

    /// <summary>The choice in the list of themes: the name of a ready-made one, <see cref="Default"/> or <see cref="Own"/>.</summary>
    public static Signal<string?> Picked { get; } = new(ChoiceOf(Current.Peek()));

    // The last theme that was put together, to come back to.
    private static Theme? own = Picked.Peek() == Own ? Current.Peek() : null;

    public static void Use(Theme theme)
    {
        Current.Value = theme;
        Picked.Value = ChoiceOf(theme);
        SiteJs.SaveKitTheme(theme.Code);
        if (Picked.Peek() == Own)
        {
            own = theme;
        }
    }

    /// <summary>Uses a choice from the list. "Your own" goes to the page where it is made.</summary>
    public static void Pick(string choice)
    {
        if (choice == Own)
        {
            Use(own ?? Current.Peek());
            Router.Current?.Navigate("/themes");
        }
        else
        {
            Use(Find(choice));
        }
    }

    /// <summary>Whether a new theme can not have the name: another has it, or it means something as choices.</summary>
    public static bool IsTaken(string name) => Theme.Parse(name, out _) is not null || Find(name).Name == name;

    private static Theme Find(string code)
    {
        foreach (var info in ShowcaseData.Themes)
        {
            if (info.Theme.Code == code)
            {
                return info.Theme;
            }
        }

        return Theme.Parse(code, out _) ?? Neutral;
    }

    private static string ChoiceOf(Theme theme) => theme.Name ?? (theme.Code == Default ? Default : Own);

    /// <summary>The site's theme as a style attribute, or null when kit.css already has it.</summary>
    public static string? Style() => Current.Value.Code == Default ? null : Style(Current.Value);

    /// <summary>A theme's variables as a style attribute, in the mode the site is in.</summary>
    public static string Style(Theme theme)
    {
        var style = new StringBuilder();
        foreach (var (name, value) in theme.Shape())
        {
            style.Append(name).Append(':').Append(value).Append(';');
        }

        foreach (var (name, value) in theme.Colors(Dark.Value))
        {
            style.Append(name).Append(':').Append(value).Append(';');
        }

        return style.ToString();
    }

    /// <summary>The same for a part of a page that shows another theme than the site's: with what that theme leaves at its default.</summary>
    public static string StyleOfPart(Theme theme) =>
        "--radius:0.625rem;--spacing:0.25rem;--font-sans:ui-sans-serif,system-ui,sans-serif;" + Style(theme);

    /// <summary>One variable of a theme, in the mode the site is in.</summary>
    public static string Color(Theme theme, string variable)
    {
        foreach (var (name, value) in theme.Colors(Dark.Value))
        {
            if (name == variable)
            {
                return value;
            }
        }

        return "";
    }
}
