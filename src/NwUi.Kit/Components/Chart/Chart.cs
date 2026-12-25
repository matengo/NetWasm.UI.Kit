using System;
using System.Collections.Generic;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A line, area or bar chart, or a mix of them. It fills its box, follows the theme's colours, and moves to new values.
/// </summary>
/// <remarks>
/// The pointer and the arrow keys show the values at a label, and the legend hides and shows series. Screen readers get
/// the same numbers as a table. Give it a height with a class such as <c>h-64</c>; it is 16:9 without one.
/// </remarks>
public sealed class Chart : Component
{
    /// <summary>What the chart shows, for screen readers: "Visitors per month".</summary>
    public string? Label { get; set; }

    /// <summary>The text under every group of values, such as the months.</summary>
    public Prop<string[]> Labels { get; set; } = Array.Empty<string>();

    /// <summary>The values: one or more series with a value for every label.</summary>
    public Prop<ChartSeries[]> Series { get; set; } = Array.Empty<ChartSeries>();

    /// <summary>How the series are drawn, unless they say otherwise themselves.</summary>
    public Prop<ChartType> Type { get; set; } = ChartType.Line;

    /// <summary>How lines go from one value to the next.</summary>
    public Prop<ChartCurve> Curve { get; set; } = ChartCurve.Smooth;

    /// <summary>Puts areas and bars on top of each other instead of behind or beside.</summary>
    public Prop<bool> Stacked { get; set; } = false;

    /// <summary>Draws bars from the side, with room for long labels. Every series is then drawn as bars.</summary>
    public Prop<bool> Horizontal { get; set; } = false;

    /// <summary>Marks every value of a line or area with a dot.</summary>
    public Prop<bool> ShowDots { get; set; } = false;

    /// <summary>Writes the values in the chart.</summary>
    public Prop<bool> ShowValues { get; set; } = false;

    /// <summary>Lines across the chart at the numbers of the value axis.</summary>
    public Prop<bool> ShowGrid { get; set; } = true;

    /// <summary>The numbers of the value axis.</summary>
    public Prop<bool> ShowAxis { get; set; } = true;

    /// <summary>The names of the series, to click to hide them. Only shown when there are several.</summary>
    public Prop<bool> ShowLegend { get; set; } = true;

    /// <summary>Where the value axis starts; rounded to an even number. Null starts at 0, or below the lowest negative value.</summary>
    public Prop<double?> Min { get; set; } = default(double?);

    /// <summary>Where the value axis ends; rounded to an even number. Null ends above the highest value.</summary>
    public Prop<double?> Max { get; set; } = default(double?);

    /// <summary>How values are written, for example <c>v => "€" + v</c>. Up to two decimals without it.</summary>
    public Func<double, string>? Format { get; set; }

    /// <summary>The reading direction, when it is not the page's: <c>ltr</c> or <c>rtl</c>. Right to left mirrors the chart.</summary>
    public Prop<string?> Dir { get; set; } = default(string);

    protected override Node Build()
    {
        var dir = Direction.Resolve(Dir);
        var format = Format ?? ChartMath.Number;
        var size = new Signal<ChartSize>(new ChartSize(640, 360));
        var active = new Signal<int>(-1);
        var hidden = new ChartHidden();
        var plan = new Computed<ChartPlan>(() => new ChartPlan(
            Labels.Value, Series.Value, Type.Value, Curve.Value, Stacked.Value, Horizontal.Value, ShowAxis.Value,
            Min.Value, Max.Value, format, dir.Value == "rtl", ShowValues.Value, size.Value, hidden));
        var fade = UseId("chart");

        return new ChartFrame
        {
            Kind = "chart",
            Label = Label,
            Size = size,
            Active = active,
            Hidden = hidden,
            Count = () => plan.Value.Count,
            Hit = (x, y) => plan.Value.Hit(x, y),
            Place = i => plan.Value.Place(i),
            Heading = i => i < Labels.Value.Length ? Labels.Value[i] : null,
            Values = i => Read(i, format, hidden),
            Mirrored = () => plan.Value.Mirrored && !plan.Value.Horizontal,
            Legend = () => ShowLegend.Value && Series.Value.Length > 1 ? Names() : Array.Empty<ChartValue>(),
            Table = () => Numbers(format),
            Attributes = Attributes,
            Drawing =
            [
                Grid(plan),
                Pointer(plan, active),
                Each(() => ChartMath.Upto(Series.Value.Length), i => i, i => Draw(plan, i, fade + "-" + i.ToString(), active)),
                Each(() => ShowValues.Value ? plan.Value.Values : new List<ChartCaption>(), v => v, v => Write(v.X, v.Y, v.Anchor, v.Text, "fill-foreground")),
                Each(() => plan.Value.Captions, c => c, c => Write(c.X, c.Y, c.Anchor, c.Text, "fill-muted-foreground")),
            ],
        }.Render();
    }

    private static Element Write(double x, double y, string anchor, string text, string color) => SvgEl(
        "text",
        Attr("x", ChartMath.Number(x)),
        Attr("y", ChartMath.Number(y)),
        Attr("text-anchor", anchor),
        Attr("dominant-baseline", "central"),
        Class(color + " text-xs tabular-nums"),
        Text(text));

    private Element Grid(Computed<ChartPlan> plan) => SvgEl(
        "path",
        Attr("data-slot", "chart-grid"),
        Attr("d", () => ShowGrid.Value ? plan.Value.Grid : null),
        Class("fill-none stroke-border [stroke-dasharray:3_3]"));

    private static Element Pointer(Computed<ChartPlan> plan, Signal<int> active) => SvgEl(
        "path",
        Attr("data-slot", "chart-cursor"),
        Attr("d", () => plan.Value.Cursor(active.Value)),
        Class(() => plan.Value.Banded ? "fill-muted stroke-none" : "fill-none stroke-muted-foreground/50"));

    private Element Draw(Computed<ChartPlan> plan, int index, string fade, Signal<int> active)
    {
        Func<string> color = () => index < Series.Value.Length ? ChartMath.Color(Series.Value[index].Color, index) : "none";
        Func<ChartDrawing> drawing = () => plan.Value.Drawing(index);
        return SvgEl(
            "g",
            Attr("data-slot", "chart-series"),
            Class("transition-opacity duration-500 starting:opacity-0 motion-reduce:transition-none"),
            SvgEl(
                "defs",
                SvgEl(
                    "linearGradient",
                    Attr("id", fade),
                    Attr("x1", "0"),
                    Attr("y1", "0"),
                    Attr("x2", "0"),
                    Attr("y2", "1"),
                    SvgEl("stop", Attr("offset", "5%"), Attr("stop-color", color), Attr("stop-opacity", "0.5")),
                    SvgEl("stop", Attr("offset", "95%"), Attr("stop-color", color), Attr("stop-opacity", "0.08")))),
            SvgEl(
                "path",
                Attr("d", () => drawing().Area),
                Attr("fill", "url(#" + fade + ")"),
                Class("group-data-[moves]/chart:transition-[d] group-data-[moves]/chart:duration-300 motion-reduce:transition-none")),
            SvgEl(
                "path",
                Attr("d", () => drawing().Bars),
                Attr("fill", color),
                Class("group-data-[moves]/chart:transition-[d] group-data-[moves]/chart:duration-300 motion-reduce:transition-none")),
            SvgEl(
                "path",
                Attr("d", () => drawing().Line),
                Attr("stroke", color),
                Class("fill-none stroke-2 [stroke-linejoin:round] [stroke-linecap:round] group-data-[moves]/chart:transition-[d] group-data-[moves]/chart:duration-300 motion-reduce:transition-none")),
            SvgEl(
                "path",
                Attr("d", () => ShowDots.Value ? drawing().Dots : null),
                Attr("fill", color),
                Class("group-data-[moves]/chart:transition-[d] group-data-[moves]/chart:duration-300 motion-reduce:transition-none")),
            SvgEl(
                "path",
                Attr("data-slot", "chart-dot"),
                Attr("d", () => drawing().Dot(active.Value)),
                Attr("fill", color),
                Class("stroke-background stroke-2")));
    }

    private ChartValue[] Names()
    {
        var series = Series.Value;
        var result = new ChartValue[series.Length];
        for (var i = 0; i < series.Length; i++)
        {
            result[i] = new ChartValue(series[i].Name, string.Empty, ChartMath.Color(series[i].Color, i));
        }

        return result;
    }

    private List<ChartValue> Read(int index, Func<double, string> format, ChartHidden hidden)
    {
        var series = Series.Value;
        var result = new List<ChartValue>();
        for (var i = 0; i < series.Length; i++)
        {
            var value = series[i].At(index);
            if (!hidden.Has(i) && !double.IsNaN(value))
            {
                result.Add(new ChartValue(series[i].Name, format(value), ChartMath.Color(series[i].Color, i)));
            }
        }

        return result;
    }

    private List<string[]> Numbers(Func<double, string> format) => Numbers(Labels.Value, Series.Value, format);

    internal static List<string[]> Numbers(string[] labels, ChartSeries[] series, Func<double, string> format)
    {
        var head = new string[series.Length + 1];
        head[0] = string.Empty;
        for (var s = 0; s < series.Length; s++)
        {
            head[s + 1] = series[s].Name;
        }

        var rows = new List<string[]> { head };
        for (var i = 0; i < labels.Length; i++)
        {
            var row = new string[series.Length + 1];
            row[0] = labels[i];
            for (var s = 0; s < series.Length; s++)
            {
                var value = series[s].At(i);
                row[s + 1] = double.IsNaN(value) ? "–" : format(value);
            }

            rows.Add(row);
        }

        return rows;
    }
}

/// <summary>A text and where it goes.</summary>
internal sealed class ChartCaption(double x, double y, string anchor, string text)
{
    public double X => x;

    public double Y => y;

    public string Anchor => anchor;

    public string Text => text;
}

/// <summary>The paths of a series.</summary>
internal sealed class ChartDrawing
{
    public static readonly ChartDrawing Empty = new();

    public string? Area { get; set; }

    public string? Line { get; set; }

    public string? Bars { get; set; }

    public string? Dots { get; set; }

    public (double X, double Y)[] Points { get; set; } = [];

    public string? Dot(int index)
    {
        if (index < 0 || index >= Points.Length || double.IsNaN(Points[index].Y))
        {
            return null;
        }

        var path = new StringBuilder();
        path.Circle(Points[index].X, Points[index].Y, 5);
        return path.ToString();
    }
}

/// <summary>
/// Where everything in a <see cref="Chart"/> goes. It works with "along", the way the labels run, and "up", the way the
/// values grow, so that horizontal bars and right-to-left charts only differ in <see cref="Put"/>.
/// </summary>
internal sealed class ChartPlan
{
    private const double Gap = 8;

    private const double LineHeight = 16;

    private readonly ChartSeries[] series;
    private readonly ChartType[] types;
    private readonly bool[] shown;
    private readonly double[][] from;
    private readonly double[][] to;
    private readonly ChartScale scale;
    private readonly ChartSize size;
    private readonly ChartDrawing[] drawings;

    // The drawing's box, along and up.
    private readonly double start;
    private readonly double end;
    private readonly double low;
    private readonly double high;

    // How far in a line starts, so that its first value does not cover the axis.
    private readonly double inset;

    // Where the labels go, under the values that are under the lowest bars.
    private readonly double foot;

    public ChartPlan(
        string[] labels, ChartSeries[] series, ChartType type, ChartCurve curve, bool stacked, bool horizontal, bool axis,
        double? min, double? max, Func<double, string> format, bool mirrored, bool values, ChartSize size, ChartHidden hidden)
    {
        this.series = series;
        this.size = size;
        Count = labels.Length;
        Horizontal = horizontal;
        Mirrored = mirrored;
        types = new ChartType[series.Length];
        shown = new bool[series.Length];
        for (var s = 0; s < series.Length; s++)
        {
            types[s] = horizontal ? ChartType.Bar : series[s].Type ?? type;
            shown[s] = !hidden.Has(s);
            Banded |= types[s] == ChartType.Bar;
        }

        from = new double[series.Length][];
        to = new double[series.Length][];
        Stack(stacked);

        double lowest = min ?? 0, highest = max ?? double.NegativeInfinity;
        var whole = true;
        for (var s = 0; s < series.Length; s++)
        {
            for (var i = 0; shown[s] && i < Count; i++)
            {
                if (!double.IsNaN(to[s][i]))
                {
                    lowest = min is null ? Math.Min(lowest, to[s][i]) : lowest;
                    highest = max is null ? Math.Max(highest, to[s][i]) : highest;
                    whole &= to[s][i] == Math.Floor(to[s][i]);
                }
            }
        }

        var length = horizontal ? size.Width / 90.0 : size.Height / 56.0;
        scale = ChartScale.Of(lowest, double.IsInfinity(highest) ? lowest : highest, (int)Math.Clamp(length, 2, 6), whole);

        // Room for the texts beside and under the drawing.
        var ticks = new string[scale.Ticks.Length];
        double tickWidth = 0, labelWidth = 0;
        for (var i = 0; i < ticks.Length; i++)
        {
            ticks[i] = format(scale.Ticks[i]);
            tickWidth = Math.Max(tickWidth, ChartMath.TextWidth(ticks[i]));
        }

        foreach (var label in labels)
        {
            labelWidth = Math.Max(labelWidth, ChartMath.TextWidth(label));
        }

        if (horizontal)
        {
            labelWidth = Math.Min(labelWidth, size.Width * 0.4);
            start = Gap / 2;
            end = size.Height - (axis ? LineHeight + Gap : Gap / 2);
            low = labelWidth + Gap;
            high = size.Width - Math.Max(Gap, tickWidth / 2);
        }
        else
        {
            start = axis ? tickWidth + Gap : Gap;
            end = size.Width - Gap;
            low = size.Height - LineHeight - Gap;
            high = Gap * 2;
        }

        inset = values && !Banded && Count > 1 ? Gap * 2 : 0;
        foot = low;
        if (values && !horizontal && lowest < 0)
        {
            low -= LineHeight - Gap / 2;
        }

        Grid = Lines();
        Captions = Caption(labels, ticks, axis, labelWidth);
        Values = [];
        drawings = new ChartDrawing[series.Length];
        for (var s = 0; s < series.Length; s++)
        {
            drawings[s] = !shown[s] ? ChartDrawing.Empty : types[s] == ChartType.Bar ? Bars(s, stacked, format) : Through(s, stacked, curve, format);
        }
    }

    public int Count { get; }

    public bool Horizontal { get; }

    public bool Mirrored { get; }

    /// <summary>Whether every label has a band of its own, for bars, rather than a point on a line.</summary>
    public bool Banded { get; }

    public string Grid { get; }

    public List<ChartCaption> Captions { get; }

    public List<ChartCaption> Values { get; }

    private double Band => (end - start) / Math.Max(1, Count);

    public ChartDrawing Drawing(int index) => index < drawings.Length ? drawings[index] : ChartDrawing.Empty;

    public int Hit(double x, double y)
    {
        if (Count == 0)
        {
            return -1;
        }

        var along = (Horizontal ? y : Mirrored ? size.Width - x : x) - start;
        var index = Banded ? Math.Floor(along / Band) : Count == 1 ? 0 : Math.Round((along - inset) / (end - start - inset * 2) * (Count - 1));
        return (int)Math.Clamp(index, 0, Count - 1);
    }

    public (double X, double Y) Place(int index)
    {
        // At the highest value, or the middle of the longest bar.
        var top = scale.Low;
        for (var s = 0; s < series.Length; s++)
        {
            if (shown[s] && index < to[s].Length && !double.IsNaN(to[s][index]))
            {
                top = Math.Max(top, to[s][index]);
            }
        }

        return Put(Center(index), Horizontal ? (low + Up(top)) / 2 : Up(top));
    }

    public string? Cursor(int index)
    {
        if (index < 0 || index >= Count)
        {
            return null;
        }

        var path = new StringBuilder();
        var center = Center(index);
        if (Banded)
        {
            Box(path, center - Band / 2, center + Band / 2, low, high, 0);
        }
        else
        {
            To(path, 'M', center, low);
            To(path, 'L', center, high);
        }

        return path.ToString();
    }

    private double Center(int index) =>
        Banded ? start + (index + 0.5) * Band : Count == 1 ? (start + end) / 2 : start + inset + index * (end - start - inset * 2) / (Count - 1);

    private double Up(double value) => low + (high - low) * scale.At(value);

    private (double X, double Y) Put(double along, double up)
    {
        var (x, y) = Horizontal ? (up, along) : (along, up);
        return (Mirrored ? size.Width - x : x, y);
    }

    private void To(StringBuilder path, char command, double along, double up)
    {
        var (x, y) = Put(along, up);
        path.Append(command).Pair(x, y);
    }

    private void Stack(bool stacked)
    {
        foreach (var bars in new[] { true, false })
        {
            var above = new double[Count];
            var below = new double[Count];
            for (var s = 0; s < series.Length; s++)
            {
                if (types[s] == ChartType.Bar != bars)
                {
                    continue;
                }

                from[s] = new double[Count];
                to[s] = new double[Count];
                for (var i = 0; i < Count; i++)
                {
                    var value = series[s].At(i);
                    if (!stacked || !shown[s] || types[s] == ChartType.Line)
                    {
                        to[s][i] = value;
                        continue;
                    }

                    // Negative bars go down from 0 on their own. Areas have to stay together.
                    var part = double.IsNaN(value) ? 0 : value;
                    var pile = bars && part < 0 ? below : above;
                    from[s][i] = pile[i];
                    pile[i] += part;
                    to[s][i] = pile[i];
                }
            }
        }
    }

    private string Lines()
    {
        var path = new StringBuilder();
        foreach (var tick in scale.Ticks)
        {
            To(path, 'M', start, Up(tick));
            To(path, 'L', end, Up(tick));
        }

        return path.ToString();
    }

    private List<ChartCaption> Caption(string[] labels, string[] ticks, bool axis, double labelWidth)
    {
        var result = new List<ChartCaption>();
        var beside = Mirrored ? "start" : "end";
        if (Horizontal)
        {
            var every = (int)Math.Ceiling(LineHeight / Math.Max(1, Band));
            for (var i = 0; i < labels.Length; i += every)
            {
                var (x, y) = Put(Center(i), low - Gap);
                result.Add(new ChartCaption(x, y, beside, ChartMath.Label(labels[i], labelWidth + 1)));
            }
        }
        else
        {
            var step = Banded ? Band : Count > 1 ? (end - start) / (Count - 1) : end - start;
            var every = (int)Math.Ceiling((labelWidth + Gap) / Math.Max(1, step));
            for (var i = 0; i < labels.Length; i += every)
            {
                // The first and last ones would stick out.
                var half = ChartMath.TextWidth(labels[i]) / 2;
                var along = Math.Clamp(Center(i), Math.Min(half, size.Width / 2.0), Math.Max(size.Width - half, size.Width / 2.0));
                var (x, y) = Put(along, foot + Gap + LineHeight / 2);
                result.Add(new ChartCaption(x, y, "middle", labels[i]));
            }
        }

        for (var i = 0; axis && i < ticks.Length; i++)
        {
            var up = Up(scale.Ticks[i]);
            var (x, y) = Horizontal ? Put(end + Gap + LineHeight / 2, up) : Put(start - Gap, up);
            result.Add(new ChartCaption(x, y, Horizontal ? "middle" : beside, ticks[i]));
        }

        return result;
    }

    private ChartDrawing Bars(int index, bool stacked, Func<double, string> format)
    {
        // Beside each other, every series with bars has a place in the band.
        int places = 0, place = 0;
        for (var s = 0; s < series.Length; s++)
        {
            if (types[s] == ChartType.Bar && shown[s])
            {
                place = s == index ? places : place;
                places++;
            }
        }

        if (stacked)
        {
            (place, places) = (0, 1);
        }

        const double between = 3;
        var width = Math.Max(1, Math.Min(56, (Band * 0.76 - between * (places - 1)) / places));
        var total = width * places + between * (places - 1);
        var path = new StringBuilder();
        for (var i = 0; i < Count; i++)
        {
            var value = to[index][i];
            if (double.IsNaN(value))
            {
                value = 0;
            }

            var side = Center(i) - total / 2 + place * (width + between);
            var last = !stacked || IsLast(index, i);
            Box(path, side, side + width, Up(from[index][i]), Up(value), last ? 4 : 0);
            Value(index, i, side + width / 2, stacked ? (Up(from[index][i]) + Up(value)) / 2 : Up(value), stacked, format);
        }

        return new ChartDrawing { Bars = path.ToString() };
    }

    private bool IsLast(int index, int at)
    {
        for (var s = index + 1; s < series.Length; s++)
        {
            var value = series[s].At(at);
            if (types[s] == ChartType.Bar && shown[s] && value != 0 && value < 0 == series[index].At(at) < 0)
            {
                return false;
            }
        }

        return true;
    }

    // Always the same commands, so that the browser can move from one box to another.
    private void Box(StringBuilder path, double left, double right, double bottom, double top, double radius)
    {
        var r = Math.Min(radius, Math.Min((right - left) / 2, Math.Abs(top - bottom)));
        var inside = top < bottom ? top + r : top - r;
        To(path, 'M', left, bottom);
        To(path, 'L', left, inside);
        To(path, 'Q', left, top);
        To(path, ' ', left + r, top);
        To(path, 'L', right - r, top);
        To(path, 'Q', right, top);
        To(path, ' ', right, inside);
        To(path, 'L', right, bottom);
        path.Append('Z');
    }

    private ChartDrawing Through(int index, bool stacked, ChartCurve curve, Func<double, string> format)
    {
        var points = new (double X, double Y)[Count];
        var under = new (double X, double Y)[Count];
        StringBuilder line = new(), area = new(), dots = new();
        for (var i = 0; i < Count; i++)
        {
            var value = to[index][i];
            points[i] = Put(Center(i), double.IsNaN(value) ? double.NaN : Up(value));
            under[i] = Put(Center(i), Up(from[index][i]));
            if (!double.IsNaN(value))
            {
                dots.Circle(points[i].X, points[i].Y, 3);
                Value(index, i, Center(i), Up(value), false, format);
            }
        }

        for (var i = 0; i < Count; i++)
        {
            if (double.IsNaN(points[i].Y))
            {
                continue;
            }

            // As far as there are values.
            var run = new List<(double X, double Y)>();
            var floor = new List<(double X, double Y)>();
            for (; i < Count && !double.IsNaN(points[i].Y); i++)
            {
                run.Add(points[i]);
                floor.Insert(0, under[i]);
            }

            line.Move(run[0].X, run[0].Y).Through(run, curve);
            if (types[index] == ChartType.Area)
            {
                area.Move(run[0].X, run[0].Y).Through(run, curve);
                area.Line(floor[0].X, floor[0].Y).Through(floor, stacked ? curve : ChartCurve.Straight);
                area.Append('Z');
            }
        }

        return new ChartDrawing { Line = line.ToString(), Area = area.Length == 0 ? null : area.ToString(), Dots = dots.ToString(), Points = points };
    }

    private void Value(int index, int at, double along, double up, bool inside, Func<double, string> format)
    {
        var value = series[index].At(at);
        if (double.IsNaN(value))
        {
            return;
        }

        var text = format(value);
        var side = value < 0 ? -1 : 1;
        if (inside)
        {
            var (x, y) = Put(along, up);
            Values.Add(new ChartCaption(x, y, "middle", text));
        }
        else if (Horizontal)
        {
            var (x, y) = Put(along, up + side * Gap / 2);
            Values.Add(new ChartCaption(x, y, side < 0 == Mirrored ? "start" : "end", text));
        }
        else
        {
            var (x, y) = Put(along, up - side * 10);
            Values.Add(new ChartCaption(x, y, "middle", text));
        }
    }
}
