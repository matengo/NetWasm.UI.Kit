using System;
using System.Collections.Generic;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>Shows how two numbers go together, with a dot for every pair of them. A dot's size can say a third one.</summary>
public sealed class ScatterChart : Component
{
    /// <summary>What the chart shows, for screen readers: "Price and rating".</summary>
    public string? Label { get; set; }

    /// <summary>The points, in one or more groups.</summary>
    public Prop<ChartPoints[]> Points { get; set; } = Array.Empty<ChartPoints>();

    /// <summary>What the numbers across are: "Price".</summary>
    public string XLabel { get; set; } = "X";

    /// <summary>What the numbers on the side are: "Rating".</summary>
    public string YLabel { get; set; } = "Y";

    /// <summary>The names of the groups, to click to hide them. Only shown when there are several.</summary>
    public Prop<bool> ShowLegend { get; set; } = true;

    /// <summary>How the numbers across are written. Up to two decimals without it.</summary>
    public Func<double, string>? FormatX { get; set; }

    /// <summary>How the numbers on the side are written. Up to two decimals without it.</summary>
    public Func<double, string>? FormatY { get; set; }

    /// <summary>The reading direction, when it is not the page's: <c>ltr</c> or <c>rtl</c>. Right to left mirrors the chart.</summary>
    public Prop<string?> Dir { get; set; } = default(string);

    protected override Node Build()
    {
        var dir = Direction.Resolve(Dir);
        var formatX = FormatX ?? ChartMath.Number;
        var formatY = FormatY ?? ChartMath.Number;
        var size = new Signal<ChartSize>(new ChartSize(640, 360));
        var active = new Signal<int>(-1);
        var hidden = new ChartHidden();
        var plan = new Computed<ScatterPlan>(() => new ScatterPlan(Points.Value, size.Value, dir.Value == "rtl", hidden, formatX, formatY));

        return new ChartFrame
        {
            Kind = "scatter-chart",
            Label = Label,
            Size = size,
            Active = active,
            Hidden = hidden,
            Count = () => plan.Value.Dots.Count,
            Hit = (x, y) => plan.Value.Hit(x, y),
            Place = i => i < plan.Value.Dots.Count ? (plan.Value.Dots[i].X, plan.Value.Dots[i].Y) : (0, 0),
            Heading = i => i < plan.Value.Dots.Count ? plan.Value.Dots[i].Point.Name ?? Points.Value[plan.Value.Dots[i].Group].Name : null,
            Values = i =>
            {
                if (i >= plan.Value.Dots.Count)
                {
                    return Array.Empty<ChartValue>();
                }

                var dot = plan.Value.Dots[i];
                var color = ChartMath.Color(Points.Value[dot.Group].Color, dot.Group);
                return new[] { new ChartValue(XLabel, formatX(dot.Point.X), color), new ChartValue(YLabel, formatY(dot.Point.Y), color) };
            },
            Mirrored = () => dir.Value == "rtl",
            Legend = () =>
            {
                var groups = Points.Value;
                var names = new ChartValue[ShowLegend.Value && groups.Length > 1 ? groups.Length : 0];
                for (var i = 0; i < names.Length; i++)
                {
                    names[i] = new ChartValue(groups[i].Name, string.Empty, ChartMath.Color(groups[i].Color, i));
                }

                return names;
            },
            Table = () =>
            {
                var rows = new List<string[]> { new[] { string.Empty, XLabel, YLabel } };
                foreach (var group in Points.Value)
                {
                    foreach (var point in group.Points)
                    {
                        rows.Add(new[] { point.Name ?? group.Name, formatX(point.X), formatY(point.Y) });
                    }
                }

                return rows;
            },
            Attributes = Attributes,
            Drawing =
            [
                SvgEl(
                    "path",
                    Attr("data-slot", "chart-grid"),
                    Attr("d", () => plan.Value.Grid),
                    Class("fill-none stroke-border [stroke-dasharray:3_3]")),
                Each(() => ChartMath.Upto(Points.Value.Length), i => i, i => SvgEl(
                    "path",
                    Attr("data-slot", "chart-series"),
                    Attr("d", () => plan.Value.Draw(i)),
                    Attr("fill", () => i < Points.Value.Length ? ChartMath.Color(Points.Value[i].Color, i) : "none"),
                    Attr("fill-opacity", "0.75"),
                    Class("transition-opacity duration-500 starting:opacity-0 motion-reduce:transition-none"))),
                SvgEl(
                    "path",
                    Attr("data-slot", "chart-dot"),
                    Attr("d", () => plan.Value.Ring(active.Value)),
                    Class("fill-none stroke-foreground stroke-2")),
                Each(() => plan.Value.Captions, c => c, c => SvgEl(
                    "text",
                    Attr("x", ChartMath.Number(c.X)),
                    Attr("y", ChartMath.Number(c.Y)),
                    Attr("text-anchor", c.Anchor),
                    Attr("dominant-baseline", "central"),
                    Class("fill-muted-foreground text-xs tabular-nums"),
                    Text(c.Text))),
            ],
        }.Render();
    }
}

internal sealed class ScatterDot(ChartPoint point, int group, double x, double y)
{
    public ChartPoint Point => point;

    public int Group => group;

    public double X => x;

    public double Y => y;
}

/// <summary>Where everything in a <see cref="ScatterChart"/> goes.</summary>
internal sealed class ScatterPlan
{
    private const double Gap = 8;

    public ScatterPlan(ChartPoints[] groups, ChartSize size, bool mirrored, ChartHidden hidden, Func<double, string> formatX, Func<double, string> formatY)
    {
        double lowX = double.PositiveInfinity, lowY = lowX, highX = double.NegativeInfinity, highY = highX;
        for (var g = 0; g < groups.Length; g++)
        {
            if (hidden.Has(g))
            {
                continue;
            }

            foreach (var point in groups[g].Points)
            {
                lowX = Math.Min(lowX, point.X);
                lowY = Math.Min(lowY, point.Y);
                highX = Math.Max(highX, point.X);
                highY = Math.Max(highY, point.Y);
            }
        }

        if (highX < lowX)
        {
            (lowX, lowY, highX, highY) = (0, 0, 1, 1);
        }

        var across = ChartScale.Of(lowX, highX, (int)Math.Clamp(size.Width / 90.0, 2, 8), whole: false);
        var up = ChartScale.Of(lowY, highY, (int)Math.Clamp(size.Height / 56.0, 2, 6), whole: false);
        double wide = 0;
        foreach (var tick in up.Ticks)
        {
            wide = Math.Max(wide, ChartMath.TextWidth(formatY(tick)));
        }

        const double top = Gap;
        var start = wide + Gap;
        var end = size.Width - Gap * 2;
        var bottom = size.Height - 24.0;
        Func<double, double> flip = x => mirrored ? size.Width - x : x;
        var grid = new StringBuilder();
        foreach (var tick in across.Ticks)
        {
            var x = flip(start + (end - start) * across.At(tick));
            grid.Move(x, top).Line(x, bottom);
            Captions.Add(new ChartCaption(x, bottom + 16, "middle", formatX(tick)));
        }

        foreach (var tick in up.Ticks)
        {
            var y = bottom + (top - bottom) * up.At(tick);
            grid.Move(flip(start), y).Line(flip(end), y);
            Captions.Add(new ChartCaption(flip(start - Gap), y, mirrored ? "start" : "end", formatY(tick)));
        }

        Grid = grid.ToString();
        for (var g = 0; g < groups.Length; g++)
        {
            if (hidden.Has(g))
            {
                continue;
            }

            foreach (var point in groups[g].Points)
            {
                Dots.Add(new ScatterDot(point, g, flip(start + (end - start) * across.At(point.X)), bottom + (top - bottom) * up.At(point.Y)));
            }
        }

        // The arrow keys go from the lowest X to the highest.
        Dots.Sort((a, b) => a.Point.X.CompareTo(b.Point.X));
    }

    public string Grid { get; }

    public List<ChartCaption> Captions { get; } = new();

    public List<ScatterDot> Dots { get; } = new();

    public int Hit(double x, double y)
    {
        var best = -1;
        double nearest = 28 * 28;
        for (var i = 0; i < Dots.Count; i++)
        {
            double dx = Dots[i].X - x, dy = Dots[i].Y - y;
            var away = dx * dx + dy * dy;
            if (away < nearest)
            {
                nearest = away;
                best = i;
            }
        }

        return best;
    }

    public string? Draw(int group)
    {
        var path = new StringBuilder();
        foreach (var dot in Dots)
        {
            if (dot.Group == group)
            {
                path.Circle(dot.X, dot.Y, dot.Point.Size);
            }
        }

        return path.Length == 0 ? null : path.ToString();
    }

    public string? Ring(int index)
    {
        if (index < 0 || index >= Dots.Count)
        {
            return null;
        }

        var path = new StringBuilder();
        path.Circle(Dots[index].X, Dots[index].Y, Dots[index].Point.Size + 2);
        return path.ToString();
    }
}
