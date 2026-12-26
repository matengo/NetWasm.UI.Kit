using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>Reads the source of each <c>&lt;Example Title="…"&gt;</c> in a showcase page.</summary>
internal static partial class PageExamples
{
    private const string Prefix = "registry/pages/";
    private const string Suffix = "Page.nwui";

    /// <summary>The examples of every page, by its <c>DocPage</c>'s name, or its file's in lower case.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<DocExample>> All { get; } = typeof(PageExamples).Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .Select(n => (File: n[Prefix.Length..^Suffix.Length], Source: Registry.Read(n)))
        .ToDictionary(p => DocPageName().Match(p.Source) is { Success: true } match ? match.Groups[1].Value : p.File.ToLowerInvariant(), p => Read(p.Source));

    public static IReadOnlyList<DocExample> Read(string page)
    {
        page = page.Replace("\r\n", "\n");
        var members = Members(page);
        var result = new List<DocExample>();
        foreach (Match match in Example().Matches(page))
        {
            var title = match.Groups["title"].Value;
            if (result.Any(r => r.Title == title))
            {
                throw new InvalidDataException($"Two examples are called \"{title}\".");
            }

            var source = TestId().Replace(Dedent(match.Groups["body"].Value), "");
            var used = Used(members, source);
            if (used.Count > 0)
            {
                source += "\n\n@code {\n" + string.Join("\n\n", used.Select(m => m.Source)) + "\n}";
            }

            result.Add(new(title, source));
        }

        return result;
    }

    /// <summary>The members that the source mentions, and the ones that those mention.</summary>
    private static List<(string Name, string Source)> Used(List<(string Name, string Source)> members, string source)
    {
        while (true)
        {
            var used = members.Where(m => Regex.IsMatch(source, $@"\b{m.Name}\b")).ToList();
            var more = source + string.Join('\n', used.Select(m => m.Source));
            if (used.TrueForAll(m => source.Contains(m.Source)))
            {
                return used;
            }

            source = more;
        }
    }

    /// <summary>The members of the page's <c>@code</c> block, which are separated by blank lines.</summary>
    private static List<(string Name, string Source)> Members(string page)
    {
        var code = Code().Match(page);
        return !code.Success
            ? []
            : [.. Between().Split(code.Groups["body"].Value.Trim('\n')).Select(m => (Name(m), m.TrimEnd()))];

        static string Name(string member) => MemberName().Match(member) is { Success: true } match
            ? match.Groups["name"].Value
            : throw new InvalidDataException("This member of a page has no name to find it by: " + member);
    }

    private static string Dedent(string text)
    {
        var lines = text.Trim('\n').TrimEnd().Split('\n');
        var indent = lines.Where(l => l.Trim().Length > 0).Min(l => l.Length - l.TrimStart().Length);
        return string.Join('\n', lines.Select(l => l.Length >= indent ? l[indent..] : ""));
    }

    [GeneratedRegex("""<DocPage Name="([a-z]+)[^a-z]""")]
    private static partial Regex DocPageName();

    [GeneratedRegex("""<Example Title="(?<title>[^"]+)"[^>]*>\n(?<body>.*?)\n[ ]*</Example>""", RegexOptions.Singleline)]
    private static partial Regex Example();

    [GeneratedRegex("""\n@code \{\n(?<body>.*)\n\}""", RegexOptions.Singleline)]
    private static partial Regex Code();

    // A blank line within a member is followed by a line with more indentation.
    [GeneratedRegex("""\n\n(?=    \S)""")]
    private static partial Regex Between();

    [GeneratedRegex("""\b(class|record|enum) (?<name>\w+)|(?<name>\w+)(\(.*?\))? =|(?<name>\w+)\(.*?\)(\n|;)|(?<name>\w+);""")]
    private static partial Regex MemberName();

    [GeneratedRegex("""\sdata-testid="[^"]*"(?=[\s>/])""")]
    private static partial Regex TestId();
}