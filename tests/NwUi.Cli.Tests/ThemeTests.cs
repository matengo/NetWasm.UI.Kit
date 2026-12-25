using System.Globalization;
using System.Text.RegularExpressions;
using NwUi.Themes;
using Xunit;

namespace NwUi.Cli.Tests;

public sealed partial class ThemeTests
{
    /// <summary>Text and the background it is on, somewhere in the components.</summary>
    private static readonly (string Text, string Background)[] Pairs =
    [
        ("--foreground", "--background"),
        ("--card-foreground", "--card"),
        ("--popover-foreground", "--popover"),
        ("--primary-foreground", "--primary"),
        ("--primary", "--background"),
        ("--primary", "--card"),
        ("--secondary-foreground", "--secondary"),
        ("--muted-foreground", "--background"),
        ("--muted-foreground", "--card"),
        ("--muted-foreground", "--muted"),
        ("--accent-foreground", "--accent"),
        ("--destructive", "--background"),
        ("--destructive", "--card"),
    ];

    [Fact]
    public void Every_theme_meets_wcag_aa()
    {
        var accents = Theme.Accents.Concat(
            from hue in Enumerable.Range(0, 72)
            from chroma in new[] { 0, 5, 10, 15, 20, 25 }
            select Theme.AccentOf(hue * 5, chroma)).ToList();
        var failures = new List<string>();
        foreach (var theme in from b in Theme.Bases from a in accents select new Theme { Base = b, Accent = a })
        {
            foreach (var dark in new[] { false, true })
            {
                var colors = theme.Colors(dark).ToDictionary(v => v.Name, v => v.Value);
                foreach (var (text, background) in Pairs)
                {
                    var contrast = Contrast(colors[text], colors[background]);
                    if (contrast < 4.5)
                    {
                        failures.Add($"{theme.Code} {(dark ? "dark" : "light")}: {text} on {background} is {contrast:0.00}");
                    }
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void Kit_css_is_the_default_theme()
    {
        var css = Registry.Instance.KitCss;
        var rules = Rule().Matches(css).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

        Assert.All(new Theme().Colors(dark: false), v => Assert.Contains($"  {v.Name}: {v.Value};\n", rules[":root"]));
        Assert.All(new Theme().Colors(dark: true), v => Assert.Contains($"  {v.Name}: {v.Value};\n", rules[".dark"]));
        Assert.Empty(new Theme().Shape());

        // The other choices replace variables that are there.
        var shape = new Theme { Radius = 4, Shadow = "raised" }.Shape();
        Assert.Equal(5, shape.Count);
        Assert.All(shape, v => Assert.Contains($"  {v.Name}: ", rules[":root"]));
    }

    [Theory]
    [InlineData("neutral", "neutral")]
    [InlineData("mono", "neutral")]
    [InlineData("slate-violet-r8-flat-compact-serif", "slate-violet-r8-flat-compact-serif")]
    [InlineData("Serif-R8-violet", "violet-r8-serif")]
    [InlineData("h210c14-r10-stone", "stone-h210c14")]
    [InlineData("r0-h0c0", "h0c0-r0")]
    public void A_code_reads_back(string code, string canonical)
    {
        Assert.Equal(canonical, Theme.Parse(code, out _)?.Code);
        Assert.Equal(canonical, Theme.Parse(canonical, out _)?.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("slate-")]
    [InlineData("purple")]
    [InlineData("slate-zinc")]
    [InlineData("blue-h210c14")]
    [InlineData("h210c14-blue")]
    [InlineData("r8-r9")]
    [InlineData("r33")]
    [InlineData("r08")]
    [InlineData("r")]
    [InlineData("h360c10")]
    [InlineData("h10c26")]
    [InlineData("hc")]
    [InlineData("h10")]
    public void Anything_else_says_why_not(string code)
    {
        Assert.Null(Theme.Parse(code, out var error));
        Assert.NotEmpty(error);
    }

    private static double Contrast(string a, string b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    /// <summary>The relative luminance of an oklch() colour as an sRGB screen shows it: out-of-range channels are clipped.</summary>
    private static double Luminance(string oklch)
    {
        var n = Number().Matches(oklch).Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
        var (lightness, a, b) = (n[0], n[1] * Math.Cos(n[2] * Math.PI / 180), n[1] * Math.Sin(n[2] * Math.PI / 180));
        var l = Math.Pow(lightness + (0.3963377774 * a) + (0.2158037573 * b), 3);
        var m = Math.Pow(lightness - (0.1055613458 * a) - (0.0638541728 * b), 3);
        var s = Math.Pow(lightness - (0.0894841775 * a) - (1.2914855480 * b), 3);
        return (0.2126 * Math.Clamp((4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s), 0, 1))
            + (0.7152 * Math.Clamp((-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s), 0, 1))
            + (0.0722 * Math.Clamp((-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s), 0, 1));
    }

    [GeneratedRegex(@"^(:root|\.dark) \{\n(.*?)^\}", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Rule();

    [GeneratedRegex(@"\d+(\.\d+)?")]
    private static partial Regex Number();
}