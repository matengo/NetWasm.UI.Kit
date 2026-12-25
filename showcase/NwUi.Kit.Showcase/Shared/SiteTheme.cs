using System.Text;
using NetWasm.UI.Reactive;
using NwUi.Themes;

namespace NwUi.Kit.Showcase.Shared;

/// <summary>The theme the site shows itself in, edited on /themes. The code of nwui apply generates it.</summary>
internal static class SiteTheme
{
    public static Signal<bool> Dark { get; } = new(SiteJs.IsDark());

    /// <summary>Where the toasts are, for the toast page to change.</summary>
    public static Signal<string?> ToastPosition { get; } = new("bottom-end");

    public static Signal<Theme> Current { get; } = new(Theme.Parse(SiteJs.KitTheme(), out _) ?? new Theme());

    public static void Use(Theme theme)
    {
        Current.Value = theme;
        SiteJs.SaveKitTheme(theme.Code);
    }

    /// <summary>The theme's variables as a style attribute, or null when kit.css already has them.</summary>
    public static string? Style()
    {
        var theme = Current.Value;
        if (theme.Code == "neutral")
        {
            return null;
        }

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
