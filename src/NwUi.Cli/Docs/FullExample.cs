using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>A whole page from the showcase's Examples folder, as it would look in an app.</summary>
/// <param name="Description">The comment that the file starts with.</param>
/// <param name="Command">What adds the components it uses.</param>
internal sealed partial record FullExample(string Name, string Description, string Source, string Command)
{
    private const string Prefix = "registry/examples/";

    public static IReadOnlyList<FullExample> All { get; } =
    [
        .. typeof(FullExample).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(n => Read(n[Prefix.Length..], Registry.Read(n))),
    ];

    public string Markdown() =>
        $"# {char.ToUpperInvariant(Name[0]) + Name[1..]}\n\n{Description}\n\n```sh\n{Command}\n```\n\n```razor\n{Source}\n```\n";

    private static FullExample Read(string file, string source)
    {
        var comment = Comment().Match(source);
        if (!comment.Success)
        {
            throw new InvalidDataException($"{file} must start with a comment that says what it is: @* … *@");
        }

        source = source[comment.Length..].Trim();
        var tags = Tag().Matches(source).Select(m => m.Groups["name"].Value).ToHashSet();
        var used = Registry.Instance.Items
            .Where(i => ComponentApi.Read(i).Any(p => tags.Contains(p.Name)) || (i.Manifest.Name == "toast" && source.Contains("Toasts.Default")))
            .Select(i => i.Manifest.Name);
        var command = "dotnet nwui add " + string.Join(' ', used);
        if (tags.Contains("Icon"))
        {
            command += "\ndotnet add package NwUi.Icons";
        }

        // In the showcase the components are in a namespace around the page's; in an app they are not.
        return new(
            Path.GetFileNameWithoutExtension(file)[..^"Example".Length].ToLowerInvariant(),
            comment.Groups["text"].Value,
            "@using MyApp.Components.UI\n" + TestId().Replace(source, ""),
            command);
    }

    [GeneratedRegex(@"\A@\*\s*(?<text>[^\n]*?)\s*\*@")]
    private static partial Regex Comment();

    [GeneratedRegex(@"<(?<name>[A-Z]\w*)")]
    private static partial Regex Tag();

    [GeneratedRegex("""\sdata-testid="[^"]*"(?=[\s>/])""")]
    private static partial Regex TestId();
}
