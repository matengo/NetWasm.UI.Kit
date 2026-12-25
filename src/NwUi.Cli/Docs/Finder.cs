namespace NwUi.Cli;

/// <param name="Kind"><c>component</c>, <c>example</c> (a whole page) or <c>theme</c>.</param>
/// <param name="Command">What adds it, or shows it.</param>
internal sealed record SearchResult(string Kind, string Name, string Description, string Command);

/// <summary>Finds what the Kit has by the words people and agents use for it, best match first.</summary>
internal static class Finder
{
    private static readonly HashSet<string> Noise = ["the", "and", "for", "with", "that", "can", "from", "into", "to", "of", "in", "an", "or"];

    public static IReadOnlyList<SearchResult> Find(Registry registry, IReadOnlyList<string> query)
    {
        var words = query
            .SelectMany(q => q.ToLowerInvariant().Split([' ', ',', '/', '_'], StringSplitOptions.RemoveEmptyEntries))
            .Select(w => Singular(w.Replace("-", "")))
            .Where(w => w.Length > 1 && !Noise.Contains(w))
            .ToList();
        IEnumerable<(SearchResult Result, string[] Keywords)> all =
        [
            .. registry.Items.Select(i => (new SearchResult("component", i.Manifest.Name, i.Manifest.Description, "dotnet nwui add " + i.Manifest.Name), i.Manifest.Keywords ?? [])),
            .. FullExample.All.Select(e => (new SearchResult("example", e.Name, e.Description, "dotnet nwui view " + e.Name), Array.Empty<string>())),
            .. ThemeGallery.All.Select(t => (new SearchResult("theme", t.Theme.Code, t.Description, "dotnet nwui apply " + t.Theme.Code), Array.Empty<string>())),
        ];
        return query.Count == 0
            ? [.. all.Select(f => f.Result)]
            : [.. all
                .Select(f => (f.Result, Score: words.Sum(w => Score(f.Result, f.Keywords, w))))
                .Where(f => f.Score > 0)
                .OrderByDescending(f => f.Score)
                .Select(f => f.Result)];
    }

    private static int Score(SearchResult item, string[] keywords, string word) =>
        item.Name == word || item.Kind == word ? 10
        : keywords.Any(k => k.Replace("-", "") == word) ? 8
        : item.Name.Contains(word, StringComparison.Ordinal) || (item.Name.Length > 3 && word.Contains(item.Name, StringComparison.Ordinal)) ? 5
        : word.Length > 2 && item.Description.Split([' ', ',', '.', ':', '(', ')', '/', '-']).Any(d => d.StartsWith(word, StringComparison.OrdinalIgnoreCase)) ? 2
        : 0;

    private static string Singular(string word) =>
        word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word;
}
