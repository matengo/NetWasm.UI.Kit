using System.Text;

namespace NwUi.Cli;

internal sealed record DocExample(string Title, string Source);

/// <summary>Everything there is to say about a component, for <c>nwui view</c>, the MCP server and the site's Markdown.</summary>
/// <param name="Uses">The components that come along when it is added.</param>
internal sealed record ComponentDoc(
    string Name,
    string Title,
    string Description,
    string Command,
    IReadOnlyList<string> Uses,
    IReadOnlyList<string> Packages,
    IReadOnlyList<DocExample> Examples,
    IReadOnlyList<ApiPart> Parts)
{
    public static ComponentDoc Of(RegistryItem item) => new(
        item.Manifest.Name,
        item.Manifest.Title,
        item.Manifest.Description,
        "dotnet nwui add " + item.Manifest.Name,
        item.Manifest.RegistryDependencies,
        item.Manifest.Dependencies.Nuget,
        PageExamples.All.GetValueOrDefault(item.Manifest.Name)
            ?? throw new InvalidDataException($"{item.Manifest.Title} has no page. Add {item.Manifest.Title}Page.nwui to the showcase's Pages."),
        ComponentApi.Read(item));

    /// <summary>A component from another registry. It has no page with examples.</summary>
    public static ComponentDoc Of(Component component)
    {
        var title = component.Folder[(component.Folder.LastIndexOf('/') + 1)..];
        return new(
            component.Name,
            title,
            "",
            "dotnet nwui add " + component.Name,
            [.. component.Dependencies],
            [.. component.Packages.Keys],
            [],
            ComponentApi.Read(title, component.Files));
    }

    public string Markdown()
    {
        var md = new StringBuilder($"# {Title}\n\n");
        if (Description.Length > 0)
        {
            md.Append(Description).Append("\n\n");
        }

        md.Append($"```sh\n{Command}\n```\n");
        if (Uses.Count > 0)
        {
            md.Append($"\nComes with {string.Join(", ", Uses)}.\n");
        }

        if (Examples.Count > 0)
        {
            md.Append("\n## Examples\n");
            foreach (var example in Examples)
            {
                md.Append($"\n### {example.Title}\n\n```razor\n{example.Source}\n```\n");
            }
        }

        md.Append("\n## Parts\n");
        foreach (var part in Parts)
        {
            md.Append($"\n### {part.Name}\n");
            if (part.Summary.Length > 0)
            {
                md.Append($"\n{part.Summary}\n");
            }

            if (part.Parameters.Count > 0)
            {
                md.Append("\n| Parameter | Type | Default | |\n|---|---|---|---|\n");
                foreach (var p in part.Parameters)
                {
                    md.Append($"| {p.Name} | {Code(p.Type)} | {Code(p.Default)} | {Cell(p.Summary)} |\n");
                }
            }
        }

        return md.ToString();

        static string Code(string text) => text.Length == 0 ? "" : "`" + Cell(text) + "`";

        static string Cell(string text) => text.Replace("|", "\\|");
    }
}
