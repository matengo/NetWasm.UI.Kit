using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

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

    [JSImport("kitTheme", Module)]
    public static extern string KitTheme();

    [JSImport("saveKitTheme", Module)]
    public static extern void SaveKitTheme(string code);

    [JSImport("minutesFromUtc", Module)]
    public static extern int MinutesFromUtc();

    [JSImport("loadText", Module)]
    public static extern Task<string> LoadText(string url);
}