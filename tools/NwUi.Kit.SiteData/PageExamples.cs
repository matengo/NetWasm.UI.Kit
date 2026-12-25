using System.Text.RegularExpressions;

namespace NwUi.Kit.SiteData;

/// <summary>Reads the source of each <c>&lt;Example Title="…"&gt;</c> in a showcase page.</summary>
internal static partial class PageExamples
{
    public static IReadOnlyList<(string Title, string Source)> Read(string page)
    {
        page = page.Replace("\r\n", "\n");
        var members = Members(page);
        var result = new List<(string, string)>();
        foreach (Match match in Example().Matches(page))
        {
            var title = match.Groups["title"].Value;
            if (result.Any(r => r.Item1 == title))
            {
                throw new InvalidDataException($"Two examples are called \"{title}\".");
            }

            var source = TestId().Replace(Dedent(match.Groups["body"].Value), "");
            var used = members.Where(m => Regex.IsMatch(source, $@"\b{m.Name}\b")).Select(m => m.Source).ToList();
            if (used.Count > 0)
            {
                source += "\n\n@code {\n" + string.Join("\n\n", used) + "\n}";
            }

            result.Add((title, source));
        }

        return result;
    }

    /// <summary>The members of the page's <c>@code</c> block, which are separated by blank lines.</summary>
    private static List<(string Name, string Source)> Members(string page)
    {
        var code = Code().Match(page);
        return !code.Success
            ? []
            : [.. code.Groups["body"].Value.Trim('\n').Split("\n\n").Select(m => (MemberName().Match(m).Groups["name"].Value, m.TrimEnd()))];
    }

    private static string Dedent(string text)
    {
        var lines = text.Trim('\n').TrimEnd().Split('\n');
        var indent = lines.Where(l => l.Trim().Length > 0).Min(l => l.Length - l.TrimStart().Length);
        return string.Join('\n', lines.Select(l => l.Length >= indent ? l[indent..] : ""));
    }

    [GeneratedRegex("""<Example Title="(?<title>[^"]+)"[^>]*>\n(?<body>.*?)\n[ ]*</Example>""", RegexOptions.Singleline)]
    private static partial Regex Example();

    [GeneratedRegex("""\n@code \{\n(?<body>.*)\n\}""", RegexOptions.Singleline)]
    private static partial Regex Code();

    [GeneratedRegex("""(?<name>\w+)(\(.*?\))? =|(?<name>\w+)\(.*?\)\n""")]
    private static partial Regex MemberName();

    [GeneratedRegex("""\sdata-testid="[^"]*"(?=[\s>/])""")]
    private static partial Regex TestId();
}