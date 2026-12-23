using System.Runtime.InteropServices.JavaScript;

namespace NwUi.Kit.Showcase.Shared;

/// <summary>The browser APIs the site needs, from site.interop.mjs.</summary>
internal static class SiteJs
{
    private const string Module = "kit.site";

    [JSImport("copyText", Module)]
    public static extern void CopyText(string text);

    [JSImport("isDark", Module)]
    public static extern bool IsDark();

    [JSImport("saveTheme", Module)]
    public static extern void SaveTheme(bool dark);
}