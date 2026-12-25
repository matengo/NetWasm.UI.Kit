using System.Text.RegularExpressions;
using NwUi.Cli;

namespace NwUi.Kit.SiteData;

/// <summary>A whole page from the showcase's Examples folder, as it would look in an app.</summary>
internal sealed partial record FullExample(string Name, string Source, string Command)
{
    public static FullExample Read(string file)
    {
        var source = File.ReadAllText(file).Replace("\r\n", "\n").Trim();
        var tags = Tag().Matches(source).Select(m => m.Groups["name"].Value).ToHashSet();
        var used = Registry.Instance.Items
            .Where(i => ComponentApi.Read(i).Any(p => tags.Contains(p.Name)) || (i.Manifest.Name == "toast" && source.Contains("Toasts.Default")))
            .Select(i => i.Manifest.Name);
        var command = "dotnet nwui add " + string.Join(' ', used);
        if (tags.Contains("Icon"))
        {
            command += "\ndotnet add package NwUi.Icons --prerelease";
        }

        // In the showcase the components are in a namespace around the page's; in an app they are not.
        return new(
            Path.GetFileNameWithoutExtension(file)[..^"Example".Length].ToLowerInvariant(),
            "@using MyApp.Components.UI\n" + TestId().Replace(source, ""),
            command);
    }

    [GeneratedRegex(@"<(?<name>[A-Z]\w*)")]
    private static partial Regex Tag();

    [GeneratedRegex("""\sdata-testid="[^"]*"(?=[\s>/])""")]
    private static partial Regex TestId();
}
