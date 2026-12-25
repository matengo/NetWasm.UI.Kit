using System.Net;
using System.Text.RegularExpressions;

namespace NwUi.Cli;

internal sealed record ApiPart(string Name, string Summary, IReadOnlyList<ApiParameter> Parameters);

internal sealed record ApiParameter(string Name, string Type, string Default, string Summary);

/// <summary>Reads a component's public types and parameters from its source.</summary>
internal static partial class ComponentApi
{
    // Parameters that mean the same in every component, so their source has no comment.
    private static readonly Dictionary<string, string> Shared = new()
    {
        ["Open"] = "Controls whether it is open (@bind-Open).",
        ["DefaultOpen"] = "Whether it starts open, when Open is not set.",
        ["OnOpenChange"] = "Called when it opens or closes.",
        ["Checked"] = "Controls whether it is checked (@bind-Checked).",
        ["DefaultChecked"] = "Whether it starts checked, when Checked is not set.",
        ["OnCheckedChange"] = "Called when it is checked or unchecked.",
        ["Value"] = "Controls the value (@bind-Value).",
        ["DefaultValue"] = "The first value, when Value is not set.",
        ["OnValueChange"] = "Called when the value changes.",
        ["Field"] = "Binds to a form field, with its validation state.",
        ["Disabled"] = "Whether it is disabled.",
        ["Variant"] = "The look.",
        ["Size"] = "The size.",
        ["Name"] = "The name it is submitted under in a form.",
        ["Required"] = "Whether a value is required to submit the form.",
        ["Values"] = "With Multiple: the open items.",
        ["DefaultValues"] = "With Multiple: the items open at first, when Values is not set.",
        ["OnValuesChange"] = "With Multiple: called when an item opens or closes.",
        ["SideOffset"] = "The distance to the trigger, in pixels.",
        ["AlignOffset"] = "How far it is shifted along the trigger, in pixels.",
        ["TextValue"] = "The text that typing on the keyboard matches.",
        ["Trigger"] = "The content of the button that opens and closes it.",
        ["Placeholder"] = "Shown when no value is selected.",
        ["Orientation"] = "The direction of the line: horizontal or vertical.",
        ["Decorative"] = "Hides it from assistive technology. Set it to false when it separates content semantically.",
    };

    /// <summary>The parts of one of the Kit's components. Fails if one has no summary.</summary>
    public static IReadOnlyList<ApiPart> Read(RegistryItem item)
    {
        var parts = Read(item.Manifest.Title, item.Files);
        var missing = parts.Where(p => p.Summary.Length == 0).Select(p => p.Name)
            .Concat(parts.SelectMany(p => p.Parameters.Where(a => a.Summary.Length == 0).Select(a => p.Name + "." + a.Name)))
            .ToList();
        return missing.Count == 0
            ? parts
            : throw new InvalidDataException("No summary for " + string.Join(", ", missing) + ".");
    }

    /// <summary>The parts of any component, the one with the component's name first.</summary>
    public static IReadOnlyList<ApiPart> Read(string title, IReadOnlyList<RegistryFile> files) =>
    [
        .. files
            .SelectMany(f => f.Path.EndsWith(".nwui", StringComparison.Ordinal) ? [Template(f)] : CSharp(f.Content))
            .OrderBy(p => p.Name == title ? 0 : 1),
    ];

    private static ApiPart Template(RegistryFile file) => new(
        Path.GetFileNameWithoutExtension(file.Path),
        Whitespace().Replace(TemplateComment().Match(file.Content).Groups[1].Value, " ").Trim(),
        [.. TemplateParameter().Matches(file.Content).Select(m => Parameter(m, ""))]);

    private static IEnumerable<ApiPart> CSharp(string source)
    {
        string? type = null;
        var typeSummary = "";
        var comment = "";
        var parameters = new List<ApiParameter>();
        foreach (var line in source.Split('\n').Select(l => l.Trim()))
        {
            if (line.StartsWith("///", StringComparison.Ordinal))
            {
                comment += line[3..] + "\n";
                continue;
            }

            if (TypeDeclaration().Match(line) is { Success: true } declaration)
            {
                if (type is not null)
                {
                    yield return new(type, typeSummary, parameters);
                }

                var component = line.StartsWith("public ", StringComparison.Ordinal) && line.EndsWith(": Component", StringComparison.Ordinal);
                type = component ? declaration.Groups[1].Value : null;
                typeSummary = Summary(comment);
                parameters = [];
            }
            else if (type is not null && CSharpParameter().Match(line) is { Success: true } p && p.Groups["name"].Value != "ChildContent")
            {
                parameters.Add(Parameter(p, Summary(comment)));
            }

            comment = "";
        }

        if (type is not null)
        {
            yield return new(type, typeSummary, parameters);
        }
    }

    private static ApiParameter Parameter(Match match, string summary)
    {
        var name = match.Groups["name"].Value;
        var type = match.Groups["type"].Value.Replace("P.", "");
        var value = match.Groups["default"].Value;
        if (value.Length == 0)
        {
            value = type switch
            {
                "bool" => "false",
                "double" or "int" => "0",
                _ => "",
            };
        }

        if (summary.Length == 0)
        {
            summary = name == "Value" && type == "string" ? "The value it stands for." : Shared.GetValueOrDefault(name, "");
        }

        return new(name, type, value == "\"\"" ? "" : value, summary);
    }

    private static string Summary(string comment)
    {
        var text = SummaryElement().Match(comment).Groups[1].Value;
        text = SeeCref().Replace(text, m => m.Groups[1].Value.Split('.')[^1]);
        return WebUtility.HtmlDecode(Whitespace().Replace(Tag().Replace(text, ""), " ")).Trim();
    }

    [GeneratedRegex(@"@\*(.*?)\*@", RegexOptions.Singleline)]
    private static partial Regex TemplateComment();

    [GeneratedRegex(@"^@prop (?<type>\S+) (?<name>\w+)( = (?<default>.*?))?;", RegexOptions.Multiline)]
    private static partial Regex TemplateParameter();

    [GeneratedRegex(@"^(?:public|internal) (?:static |sealed |abstract )*class (\w+)")]
    private static partial Regex TypeDeclaration();

    [GeneratedRegex(@"^public (?<type>[^(]+?) (?<name>\w+) \{ get; set; \}( = (?<default>.*?);)?$")]
    private static partial Regex CSharpParameter();

    [GeneratedRegex("<summary>(.*?)</summary>", RegexOptions.Singleline)]
    private static partial Regex SummaryElement();

    [GeneratedRegex("""<(?:see|paramref) \w+="([^"]+)"\s*/>""")]
    private static partial Regex SeeCref();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}