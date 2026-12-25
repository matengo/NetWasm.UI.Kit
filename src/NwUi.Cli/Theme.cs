using System;
using System.Collections.Generic;
using System.Text;

namespace NwUi.Themes;

/// <summary>
/// A theme as independent choices: base grey, accent colour, radius, shadows, density and font. It expands to the
/// variables of kit.css, and its <see cref="Code"/> is what <c>nwui apply</c> takes, such as
/// <c>slate-violet-r8-flat</c>. The site's theme composer compiles this file too, so it sticks to what works and
/// stays small in WebAssembly.
/// </summary>
internal sealed class Theme
{
    /// <summary>The primary button's lightness in light mode, in thousandths: white text on it meets AA in every hue.</summary>
    private const int LightPrimary = 470;

    /// <summary>The same in dark mode, where the text on it is dark.</summary>
    private const int DarkPrimary = 740;

    private const int DefaultRadius = 10;
    private const int MaxRadius = 32;
    private const int MaxChroma = 25;

    private const int DefaultChartHue = 260;
    private const int DefaultChartChroma = 180;

    // Offsets from the accent's hue, lightness in thousandths and percent of the accent's chroma. Every one is at
    // least 3:1 on a card, in every hue.
    private static readonly int[] ChartHues = [0, 280, 140, 50, 100];
    private static readonly int[] ChartLight = [540, 640, 600, 450, 580];
    private static readonly int[] ChartDark = [660, 780, 740, 600, 700];
    private static readonly int[] ChartChroma = [100, 65, 90, 100, 100];

    /// <summary>
    /// The base greys. They share kit.css's lightness and differ in tint: a hue, and the chroma of dark, middle and
    /// light tones in thousandths.
    /// </summary>
    private static readonly Grey[] Greys =
    [
        new("neutral", 0, 0, 0, 0),
        new("zinc", 286, 6, 16, 2),
        new("slate", 257, 35, 42, 7),
        new("stone", 60, 7, 13, 2),
    ];

    /// <summary>The named accents. "mono" is the base grey's darkest (in dark mode, lightest) tone.</summary>
    private static readonly AccentColor[] NamedAccents =
    [
        new("mono", 0, -1),
        new("blue", 260, 21),
        new("violet", 293, 24),
        new("green", 150, 15),
        new("orange", 45, 17),
        new("rose", 15, 21),
    ];

    private static readonly Option[] ShadowOptions =
    [
        new("soft"),
        new("flat",
            ("--elevation-xs", "0 0 #0000"),
            ("--elevation-sm", "0 0 #0000"),
            ("--elevation-md", "0 0 #0000"),
            ("--elevation-lg", "0 0 #0000")),
        new("raised",
            ("--elevation-xs", "0 1px 3px 0 rgb(0 0 0 / 0.1), 0 1px 2px -1px rgb(0 0 0 / 0.1)"),
            ("--elevation-sm", "0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1)"),
            ("--elevation-md", "0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1)"),
            ("--elevation-lg", "0 20px 25px -5px rgb(0 0 0 / 0.15), 0 8px 10px -6px rgb(0 0 0 / 0.15)")),
    ];

    private static readonly Option[] DensityOptions =
    [
        new("regular"),
        new("compact", ("--spacing", "0.225rem")),
        new("roomy", ("--spacing", "0.275rem")),
    ];

    // Fonts that come with the operating system, so a theme never downloads one.
    private static readonly Option[] FontOptions =
    [
        new("sans"),
        new("humanist", ("--font-sans", "Seravek, \"Gill Sans Nova\", Ubuntu, Calibri, \"DejaVu Sans\", sans-serif")),
        new("geometric", ("--font-sans", "Avenir, Montserrat, Corbel, \"URW Gothic\", sans-serif")),
        new("rounded", ("--font-sans", "ui-rounded, \"Hiragino Maru Gothic ProN\", Quicksand, Comfortaa, \"Arial Rounded MT Bold\", Calibri, sans-serif")),
        new("serif", ("--font-sans", "ui-serif, Georgia, Cambria, \"Times New Roman\", Times, serif")),
        new("code", ("--font-sans", "ui-monospace, SFMono-Regular, Menlo, Consolas, \"Liberation Mono\", monospace")),
    ];

    public static string[] Bases { get; } = Names(Greys);

    public static string[] Accents { get; } = Names(NamedAccents);

    public static string[] Shadows { get; } = Names(ShadowOptions);

    public static string[] Densities { get; } = Names(DensityOptions);

    public static string[] Fonts { get; } = Names(FontOptions);

    public string Base { get; init; } = "neutral";

    /// <summary>One of <see cref="Accents"/>, or a hue and chroma (in hundredths) of your own, such as <c>h210c14</c>.</summary>
    public string Accent { get; init; } = "mono";

    /// <summary>The corner radius in sixteenths of a rem: 10 is 0.625rem.</summary>
    public int Radius { get; init; } = DefaultRadius;

    public string Shadow { get; init; } = "soft";

    public string Density { get; init; } = "regular";

    public string Font { get; init; } = "sans";

    /// <summary>The name of a ready-made theme (themes/*.json); null for one that is only its choices.</summary>
    public string? Name { get; init; }

    /// <summary>Light mode's colours that a ready-made theme sets itself, instead of what the choices give.</summary>
    public (string Name, string Value)[] Light { get; init; } = [];

    /// <summary>The same for dark mode.</summary>
    public (string Name, string Value)[] Dark { get; init; } = [];

    /// <summary>A ready-made theme's name. Otherwise the choices that are not the default, joined with dashes, or "neutral" when all are.</summary>
    public string Code
    {
        get
        {
            if (Name is not null)
            {
                return Name;
            }

            var code = new StringBuilder();
            Append(Base, "neutral");
            Append(Accent, "mono");
            Append("r" + Radius.ToString(), "r" + DefaultRadius.ToString());
            Append(Shadow, "soft");
            Append(Density, "regular");
            Append(Font, "sans");
            return code.Length == 0 ? "neutral" : code.ToString();

            void Append(string word, string unless)
            {
                if (word != unless)
                {
                    code.Append(code.Length == 0 ? "" : "-").Append(word);
                }
            }
        }
    }

    /// <summary>Reads a code. The words can come in any order. Returns null and says why when it is not one.</summary>
    public static Theme? Parse(string code, out string error)
    {
        string? grey = null, accent = null, shadow = null, density = null, font = null;
        int? radius = null;
        error = "";
        var clash = "";
        foreach (var word in code.ToLowerInvariant().Split('-'))
        {
            var known = Set(Bases, ref grey) || Set(Accents, ref accent) || Set(Shadows, ref shadow)
                || Set(Densities, ref density) || Set(Fonts, ref font);
            if (clash.Length > 0)
            {
                error = clash;
                return null;
            }

            if (known)
            {
                continue;
            }

            if (word.Length > 1 && word[0] == 'r' && Number(word, 1, word.Length) is { } r and <= MaxRadius && radius is null)
            {
                radius = r;
            }
            else if (CustomAccent(word) is not null && accent is null)
            {
                accent = word;
            }
            else
            {
                error = "'" + word + "' is not a theme choice, or the second of its kind. Choose from " + string.Join(", ", Bases)
                    + "; " + string.Join(", ", Accents) + " or a colour such as h210c14 (hue 0-359, chroma 0-25); r0 to r32; "
                    + string.Join(", ", Shadows) + "; " + string.Join(", ", Densities) + "; " + string.Join(", ", Fonts) + ".";
                return null;
            }

            bool Set(string[] names, ref string? choice)
            {
                if (Array.IndexOf(names, word) < 0)
                {
                    return false;
                }

                if (choice is not null)
                {
                    clash = "The theme has both '" + choice + "' and '" + word + "'. Choose one.";
                }

                choice = word;
                return true;
            }
        }

        return new Theme
        {
            Base = grey ?? "neutral",
            Accent = accent ?? "mono",
            Radius = radius ?? DefaultRadius,
            Shadow = shadow ?? "soft",
            Density = density ?? "regular",
            Font = font ?? "sans",
        };
    }

    /// <summary>The accent word for a hue (degrees) and a chroma (hundredths).</summary>
    public static string AccentOf(int hue, int chroma) => "h" + hue.ToString() + "c" + chroma.ToString();

    /// <summary>The variables that depend on light or dark mode.</summary>
    public List<(string Name, string Value)> Colors(bool dark)
    {
        var grey = Array.Find(Greys, g => g.Name == Base)!;
        var accent = Array.Find(NamedAccents, a => a.Name == Accent) ?? CustomAccent(Accent)!;
        string Tone(int lightness) => Oklch(lightness, lightness < 300 ? grey.Dark : lightness < 800 ? grey.Middle : lightness < 985 ? grey.Light : 0, grey.Hue);
        string Primary(int lightness, int percent) => Oklch(lightness, accent.Chroma * 10 * percent / 100, accent.Hue);

        var background = dark ? Tone(145) : Tone(1000);
        var raised = dark ? Tone(205) : Tone(1000);
        var foreground = dark ? Tone(985) : Tone(145);
        var quiet = dark ? Tone(269) : Tone(970);
        var onQuiet = dark ? Tone(985) : Tone(205);
        var mono = accent.Chroma < 0;
        var primary = mono ? Tone(dark ? 922 : 205) : dark ? Primary(DarkPrimary, 75) : Primary(LightPrimary, 100);
        var onPrimary = dark ? Tone(205) : Tone(985);
        List<(string Name, string Value)> colors =
        [
            ("--background", background),
            ("--foreground", foreground),
            ("--card", raised),
            ("--card-foreground", foreground),
            ("--popover", raised),
            ("--popover-foreground", foreground),
            ("--primary", primary),
            ("--primary-foreground", onPrimary),
            ("--secondary", quiet),
            ("--secondary-foreground", onQuiet),
            ("--muted", quiet),
            ("--muted-foreground", Tone(dark ? 708 : 540)),
            ("--accent", quiet),
            ("--accent-foreground", onQuiet),
            ("--destructive", dark ? "oklch(0.704 0.191 22.216)" : "oklch(0.577 0.245 27.325)"),
            ("--border", dark ? "oklch(1 0 0 / 10%)" : Tone(922)),
            ("--input", dark ? "oklch(1 0 0 / 15%)" : Tone(922)),
            ("--ring", mono ? Tone(dark ? 556 : 708) : primary),
        ];

        // Five hues that start at the accent's, each with its own lightness so that they also differ without colour.
        for (var i = 0; i < ChartHues.Length; i++)
        {
            var chroma = mono ? DefaultChartChroma : Math.Clamp(accent.Chroma * 10, 40, 200);
            colors.Add(("--chart-" + (i + 1).ToString(), Oklch(
                (dark ? ChartDark : ChartLight)[i],
                chroma * ChartChroma[i] / 100,
                ((mono ? DefaultChartHue : accent.Hue) + ChartHues[i]) % 360)));
        }

        foreach (var (name, value) in dark ? Dark : Light)
        {
            var index = colors.FindIndex(c => c.Name == name);
            colors[index] = (name, value);
        }

        return colors;
    }

    /// <summary>The variables that are the same in both modes. Only the ones that differ from kit.css.</summary>
    public List<(string Name, string Value)> Shape()
    {
        var result = new List<(string, string)>();
        if (Radius != DefaultRadius)
        {
            result.Add(("--radius", Fraction(Radius * 625, 4) + "rem"));
        }

        result.AddRange(Array.Find(ShadowOptions, o => o.Name == Shadow)!.Variables);
        result.AddRange(Array.Find(DensityOptions, o => o.Name == Density)!.Variables);
        result.AddRange(Array.Find(FontOptions, o => o.Name == Font)!.Variables);
        return result;
    }

    /// <summary>The stylesheet to import after kit.css.</summary>
    public string Css()
    {
        var css = new StringBuilder();
        css.Append("/* The theme ").Append(Code).Append(", over kit.css. Another one: dotnet nwui apply <code> */\n\n:root {\n");
        Append(Shape());
        Append(Colors(dark: false));
        css.Append("}\n\n.dark {\n");
        Append(Colors(dark: true));
        css.Append("}\n");
        return css.ToString();

        void Append(List<(string Name, string Value)> variables)
        {
            foreach (var (name, value) in variables)
            {
                css.Append("  ").Append(name).Append(": ").Append(value).Append(";\n");
            }
        }
    }

    private static AccentColor? CustomAccent(string word)
    {
        var c = word.IndexOf('c');
        return c > 0 && word[0] == 'h'
            && Number(word, 1, c) is { } hue and < 360 && Number(word, c + 1, word.Length) is { } chroma and <= MaxChroma
                ? new(word, hue, chroma)
                : null;
    }

    /// <summary>Up to three digits, without leading zeros so that a theme has one code.</summary>
    private static int? Number(string text, int start, int end)
    {
        if (end <= start || end - start > 3 || (text[start] == '0' && end - start > 1))
        {
            return null;
        }

        var result = 0;
        for (var i = start; i < end; i++)
        {
            if (text[i] is < '0' or > '9')
            {
                return null;
            }

            result = (result * 10) + text[i] - '0';
        }

        return result;
    }

    private static string Oklch(int lightness, int chroma, int hue) =>
        "oklch(" + Fraction(lightness, 3) + " " + Fraction(chroma, 3) + " " + (chroma == 0 ? 0 : hue).ToString() + ")";

    /// <summary>A number given in units of 10^-digits as CSS, which always has a point: 970 with 3 digits is 0.97.</summary>
    private static string Fraction(int value, int digits)
    {
        var text = value.ToString().PadLeft(digits + 1, '0');
        var fraction = text[^digits..].TrimEnd('0');
        return text[..^digits] + (fraction.Length == 0 ? "" : "." + fraction);
    }

    private static string[] Names(Named[] options)
    {
        var names = new string[options.Length];
        for (var i = 0; i < names.Length; i++)
        {
            names[i] = options[i].Name;
        }

        return names;
    }

    private class Named(string name)
    {
        public string Name => name;
    }

    private sealed class Grey(string name, int hue, int dark, int middle, int light) : Named(name)
    {
        public int Hue => hue;

        public int Dark => dark;

        public int Middle => middle;

        public int Light => light;
    }

    private sealed class AccentColor(string name, int hue, int chroma) : Named(name)
    {
        public int Hue => hue;

        /// <summary>In hundredths; negative for none.</summary>
        public int Chroma => chroma;
    }

    private sealed class Option(string name, params (string Name, string Value)[] variables) : Named(name)
    {
        public (string Name, string Value)[] Variables => variables;
    }
}