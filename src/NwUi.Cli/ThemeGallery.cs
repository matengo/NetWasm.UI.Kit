using System.Text.RegularExpressions;
using NwUi.Themes;

namespace NwUi.Cli;

/// <summary>A theme's file (schemas/theme.schema.json).</summary>
internal sealed record ThemeFile(
    string Name,
    string Title,
    string Author,
    string Description,
    string Theme,
    Dictionary<string, string>? Light,
    Dictionary<string, string>? Dark);

/// <summary>A ready-made theme and where it comes from.</summary>
internal sealed record NamedTheme(string Title, string Author, string Description, Theme Theme);

/// <summary>The ready-made themes, embedded from the repository's themes folder.</summary>
internal static partial class ThemeGallery
{
    private const string Prefix = "registry/themes/";

    public static IReadOnlyList<NamedTheme> All { get; } =
    [
        .. typeof(ThemeGallery).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(n => Read("themes/" + n[Prefix.Length..], Registry.Read(n))),
    ];

    /// <summary>
    /// Finds the theme that <c>nwui apply</c> is given: a ready-made one's name, a file of your own, or choices.
    /// </summary>
    /// <param name="directory">What a file's path is relative to.</param>
    public static Theme Find(string text, string directory)
    {
        if (!text.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            return All.FirstOrDefault(t => string.Equals(t.Theme.Name, text, StringComparison.OrdinalIgnoreCase))?.Theme
                ?? Theme.Parse(text, out var error)
                ?? throw new CliException($"{error} Or a ready-made theme: {string.Join(", ", All.Select(t => t.Theme.Name))}.");
        }

        var path = Path.Combine(directory, text);
        return File.Exists(path)
            ? Read(text, File.ReadAllText(path)).Theme
            : throw new CliException($"There is no {path}.");
    }

    /// <summary>Reads a theme's file and checks it, since its values end up in a stylesheet.</summary>
    public static NamedTheme Read(string source, string json)
    {
        var file = Registry.ReadJson<ThemeFile>(source, json);
        if (file is not { Name: not null, Title.Length: > 0, Author.Length: > 0, Description.Length: > 0, Theme: not null })
        {
            throw new CliException($"{source} needs name, title, author, description and theme.");
        }

        if (!NameFormat().IsMatch(file.Name) || Path.GetFileNameWithoutExtension(source) != file.Name)
        {
            throw new CliException($"{source}: the name must be the file's name, in lower case letters, digits and dashes.");
        }

        if (Theme.Parse(file.Name, out _) is not null)
        {
            throw new CliException($"{source}: '{file.Name}' already means something as a theme code. Choose another name.");
        }

        var theme = Theme.Parse(file.Theme, out var error) ?? throw new CliException($"{source}: {error}");
        var tokens = theme.Colors(dark: false).Select(c => c.Name).ToHashSet();
        return new(file.Title, file.Author, file.Description, new()
        {
            Name = file.Name,
            Base = theme.Base,
            Accent = theme.Accent,
            Radius = theme.Radius,
            Shadow = theme.Shadow,
            Density = theme.Density,
            Font = theme.Font,
            Light = Colors(file.Light),
            Dark = Colors(file.Dark),
        });

        (string, string)[] Colors(Dictionary<string, string>? colors) => [.. (colors ?? []).Select(c =>
            !tokens.Contains(c.Key) ? throw new CliException($"{source}: {c.Key} is not a colour of kit.css. They are {string.Join(", ", tokens)}.")
            : !ColorFormat().IsMatch(c.Value) ? throw new CliException($"{source}: {c.Key} must be a colour such as oklch(0.62 0.19 260).")
            : (c.Key, c.Value))];
    }

    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*\z")]
    private static partial Regex NameFormat();

    [GeneratedRegex(@"^oklch\((0(\.[0-9]{1,4})?|1) 0(\.[0-9]{1,4})? [0-9]{1,3}(\.[0-9]{1,3})?( / [0-9]{1,3}%)?\)\z")]
    private static partial Regex ColorFormat();
}
