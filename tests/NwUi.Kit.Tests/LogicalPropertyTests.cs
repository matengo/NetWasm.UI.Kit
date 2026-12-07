using System.Text.RegularExpressions;

namespace NwUi.Kit.Tests;

/// <summary>
/// Components must work right-to-left, so they use logical utilities (ms-, pe-, start-, text-start, rounded-s, border-e…)
/// instead of physical left/right ones. Horizontal translates have no logical form and need an rtl: counterpart.
/// </summary>
public class LogicalPropertyTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    private static readonly Regex Physical = new(
        @"^-?(?:(?:scroll-)?[mp][lr]-|(?:left|right)-(?:[0-9]|px|full|auto|\[)|text-(?:left|right)$|rounded-(?:[lr]|[tb][lr])(?:-|$)|border-[lr](?:-|$)|(?:float|clear)-(?:left|right)$)",
        RegexOptions.CultureInvariant);

    private static readonly Regex TranslateX = new(@"^-?translate-x-", RegexOptions.CultureInvariant);

    public static TheoryData<string> SourceFiles()
    {
        var data = new TheoryData<string>();
        foreach (var dir in new[] { Path.Combine("src", "NwUi.Kit"), Path.Combine("showcase", "NwUi.Kit.Showcase") })
        {
            foreach (var file in Directory.GetFiles(Path.Combine(RepoRoot, dir), "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".nwui") || f.EndsWith(".cs") || f.EndsWith(".css"))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                .OrderBy(f => f, StringComparer.Ordinal))
            {
                data.Add(Path.GetRelativePath(RepoRoot, file).Replace('\\', '/'));
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SourceFiles))]
    public void Uses_logical_instead_of_physical_utilities(string file)
    {
        var tokens = Tokens(File.ReadAllText(Path.Combine(RepoRoot, file))).ToList();

        var physical = tokens.Where(t => Physical.IsMatch(t.Utility)).Select(t => t.Raw).Distinct().ToList();
        Assert.True(physical.Count == 0, $"{file} uses physical left/right utilities: {string.Join(", ", physical)}. Use ms-/me-, ps-/pe-, start-/end-, text-start/end, rounded-s/e, border-s/e.");

        var translates = tokens.Where(t => TranslateX.IsMatch(t.Utility)).ToList();
        if (translates.Count > 0)
        {
            Assert.True(
                translates.Any(t => t.Variants.Contains("rtl:", StringComparison.Ordinal)),
                $"{file} translates horizontally ({translates[0].Raw}) without an rtl: counterpart");
        }
    }

    [Theory]
    [InlineData("ml-2")]
    [InlineData("-mr-1")]
    [InlineData("hover:pl-4")]
    [InlineData("[&>button]:text-left")]
    [InlineData("rounded-tl-md")]
    [InlineData("border-r")]
    [InlineData("left-0")]
    [InlineData("right-[3px]")]
    public void Flags_physical_utilities(string token) => Assert.Matches(Physical, Tokens(token).Single().Utility);

    [Theory]
    [InlineData("ms-2")]
    [InlineData("ps-5")]
    [InlineData("text-start")]
    [InlineData("rounded-md")]
    [InlineData("border")]
    [InlineData("start-0")]
    [InlineData("left-to-right")]
    [InlineData("px-3")]
    public void Allows_logical_utilities(string token) => Assert.DoesNotMatch(Physical, Tokens(token).Single().Utility);

    // Splits text into class-like tokens and separates the variant prefix (hover:, [&>button]:) from the utility.
    private static IEnumerable<(string Raw, string Variants, string Utility)> Tokens(string text)
    {
        foreach (var raw in text.Split([' ', '\t', '\r', '\n', '"', '\'', '`', '(', ')', ',', ';', '{', '}'], StringSplitOptions.RemoveEmptyEntries))
        {
            var depth = 0;
            var split = -1;
            for (var i = 0; i < raw.Length; i++)
            {
                switch (raw[i])
                {
                    case '[': depth++; break;
                    case ']': depth--; break;
                    case ':' when depth == 0: split = i; break;
                }
            }

            yield return (raw, raw[..(split + 1)], raw[(split + 1)..].TrimStart('!'));
        }
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "NetWasm.UI.Kit.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find NetWasm.UI.Kit.slnx above " + AppContext.BaseDirectory);
    }
}
