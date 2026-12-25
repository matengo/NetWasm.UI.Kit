using System;
using System.Collections.Generic;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>A small chart without axes, for the trend next to a number.</summary>
public sealed class Sparkline : Component
{
    private const double Width = 100;

    private const double Height = 32;

    /// <summary>What it shows, for screen readers. Without one it is decoration, and the number next to it has to say enough.</summary>
    public string? Label { get; set; }

    /// <summary>The values, from first to last.</summary>
    public Prop<double[]> Values { get; set; } = Array.Empty<double>();

    /// <summary>How the values are drawn.</summary>
    public Prop<ChartType> Type { get; set; } = ChartType.Area;

    /// <summary>How the line goes from one value to the next.</summary>
    public Prop<ChartCurve> Curve { get; set; } = ChartCurve.Smooth;

    /// <summary>A CSS colour such as <c>var(--primary)</c>. Null takes the theme's first chart colour.</summary>
    public Prop<string?> Color { get; set; } = default(string);

    protected override Node Build()
    {
        Func<string> color = () => ChartMath.Color(Color.Value, 0);
        var paths = new Computed<(string? Fill, string? Line)>(() => Draw(Values.Value, Type.Value, Curve.Value));
        return SvgEl(
            "svg",
            Attr("data-slot", "sparkline"),
            Label is null ? Attr("aria-hidden", "true") : Attr("role", "img"),
            Label is null ? Spread() : Attr("aria-label", Label),
            Attr("viewBox", "0 0 100 32"),
            Attr("preserveAspectRatio", "none"),
            Splat(Attributes, "h-8 w-full rtl:-scale-x-100"),
            SvgEl(
                "path",
                Attr("d", () => paths.Value.Fill),
                Attr("fill", color),
                Attr("fill-opacity", () => Type.Value == ChartType.Bar ? "1" : "0.2")),
            SvgEl(
                "path",
                Attr("d", () => paths.Value.Line),
                Attr("stroke", color),
                Attr("vector-effect", "non-scaling-stroke"),
                Class("fill-none stroke-2 [stroke-linejoin:round] [stroke-linecap:round]")));
    }

    private static (string? Fill, string? Line) Draw(double[] values, ChartType type, ChartCurve curve)
    {
        if (values.Length == 0)
        {
            return (null, null);
        }

        double low = type == ChartType.Bar ? 0 : values[0], high = type == ChartType.Bar ? 0 : values[0];
        foreach (var value in values)
        {
            low = Math.Min(low, value);
            high = Math.Max(high, value);
        }

        // Inside the edges, so that the line's width fits.
        var tall = high > low ? high - low : 1;
        Func<double, double> up = value => 2 + (Height - 4) * (1 - (value - low) / tall);
        var path = new StringBuilder();
        if (type == ChartType.Bar)
        {
            var band = Width / values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                double left = (i + 0.15) * band, right = (i + 0.85) * band;
                path.Move(left, up(0)).Line(left, up(values[i])).Line(right, up(values[i])).Line(right, up(0)).Append('Z');
            }

            return (path.ToString(), null);
        }

        var points = new List<(double X, double Y)>();
        for (var i = 0; i < values.Length; i++)
        {
            points.Add((values.Length == 1 ? Width / 2 : i * Width / (values.Length - 1), up(values[i])));
        }

        path.Move(points[0].X, points[0].Y).Through(points, curve);
        var line = path.ToString();
        return type == ChartType.Line
            ? (null, line)
            : (path.Line(points[points.Count - 1].X, Height).Line(points[0].X, Height).Append('Z').ToString(), line);
    }
}
