using System;
using System.Collections.Generic;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Shows the parts of a whole as a pie, or as a ring with room for a total in the middle. The pointer and the arrow keys
/// show a part's value and share, and the legend hides and shows parts.
/// </summary>
public sealed class PieChart : Component
{
    /// <summary>What the chart shows, for screen readers: "Visitors by browser".</summary>
    public string? Label { get; set; }

    /// <summary>The parts, clockwise from the top.</summary>
    public Prop<ChartSlice[]> Slices { get; set; } = Array.Empty<ChartSlice>();

    /// <summary>The size of the hole in the middle, from 0 for a pie to just under 1 for a thin ring.</summary>
    public Prop<double> InnerRadius { get; set; } = 0.0;

    /// <summary>The names of the parts, to click to hide them.</summary>
    public Prop<bool> ShowLegend { get; set; } = true;

    /// <summary>Writes the values in the legend.</summary>
    public Prop<bool> ShowValues { get; set; } = false;

    /// <summary>How values are written, for example <c>v => "€" + v</c>. Up to two decimals without it.</summary>
    public Func<double, string>? Format { get; set; }

    /// <summary>What to put in the middle of a ring, such as the total.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var format = Format ?? ChartMath.Number;
        var size = new Signal<ChartSize>(new ChartSize(640, 360));
        var active = new Signal<int>(-1);
        var hidden = new ChartHidden();

        // Where every part ends, in turns. The first starts at 0.
        var ends = new Computed<double[]>(() =>
        {
            var slices = Slices.Value;
            var total = Total(slices, hidden);
            var result = new double[slices.Length];
            double sum = 0;
            for (var i = 0; i < slices.Length; i++)
            {
                sum += hidden.Has(i) ? 0 : Math.Max(0, slices[i].Value);
                result[i] = total > 0 ? sum / total : 0;
            }

            return result;
        });
        Func<double> radius = () => Math.Max(1, Math.Min(size.Value.Width, size.Value.Height) / 2.0 - 6);
        Func<double> hole = () => radius() * Math.Clamp(InnerRadius.Value, 0, 0.95);
        Func<int, double> begin = i => i == 0 ? 0 : ends.Value[i - 1];

        return new ChartFrame
        {
            Kind = "pie-chart",
            Round = true,
            Label = Label,
            Size = size,
            Active = active,
            Hidden = hidden,
            Center = ChildContent,
            Count = () => Slices.Value.Length,
            Hit = (x, y) =>
            {
                x -= size.Value.Width / 2.0;
                y -= size.Value.Height / 2.0;
                var away = Math.Sqrt(x * x + y * y);
                if (away < hole() || away > radius() + 6)
                {
                    return -1;
                }

                var turns = ChartMath.Turns(x, y);
                var i = 0;
                while (i < ends.Value.Length && ends.Value[i] <= turns)
                {
                    i++;
                }

                return i < ends.Value.Length ? i : -1;
            },
            Place = i => i < ends.Value.Length
                ? ChartMath.OnCircle(size.Value.Width / 2.0, size.Value.Height / 2.0, (radius() + hole()) / 2, (begin(i) + ends.Value[i]) / 2)
                : (0, 0),
            Heading = _ => null,
            Values = i =>
            {
                var slices = Slices.Value;
                if (i >= slices.Length)
                {
                    return Array.Empty<ChartValue>();
                }

                var total = Total(slices, hidden);
                var share = hidden.Has(i) || total <= 0 ? 0 : slices[i].Value * 100 / total;
                var text = format(slices[i].Value) + " (" + ChartMath.Number(Math.Round(share)) + "%)";
                return new[] { new ChartValue(slices[i].Name, text, ChartMath.Color(slices[i].Color, i)) };
            },
            Legend = () => ShowLegend.Value ? Names(Slices.Value, ShowValues.Value ? format : null) : Array.Empty<ChartValue>(),
            Table = () => Numbers(Slices.Value, format),
            Attributes = Attributes,
            Drawing =
            [
                SvgEl(
                    "g",
                    Class("transition-opacity duration-500 starting:opacity-0 motion-reduce:transition-none"),
                    Each(() => ChartMath.Upto(Slices.Value.Length), i => i, i => SvgEl(
                        "path",
                        Attr("data-slot", "chart-slice"),
                        Attr("d", () => i < ends.Value.Length
                            ? Slice(size.Value, begin(i), ends.Value[i], hole(), radius() + (active.Value == i ? 5 : 0))
                            : null),
                        Attr("fill", () => i < Slices.Value.Length ? ChartMath.Color(Slices.Value[i].Color, i) : "none"),
                        Class("stroke-card stroke-2 [stroke-linejoin:round]")))),
            ],
        }.Render();
    }

    private static double Total(ChartSlice[] slices, ChartHidden hidden)
    {
        double total = 0;
        for (var i = 0; i < slices.Length; i++)
        {
            total += hidden.Has(i) ? 0 : Math.Max(0, slices[i].Value);
        }

        return total;
    }

    internal static ChartValue[] Names(ChartSlice[] slices, Func<double, string>? format)
    {
        var result = new ChartValue[slices.Length];
        for (var i = 0; i < slices.Length; i++)
        {
            result[i] = new ChartValue(slices[i].Name, format is null ? string.Empty : format(slices[i].Value), ChartMath.Color(slices[i].Color, i));
        }

        return result;
    }

    internal static List<string[]> Numbers(ChartSlice[] slices, Func<double, string> format)
    {
        var rows = new List<string[]> { Array.Empty<string>() };
        foreach (var slice in slices)
        {
            rows.Add(new[] { slice.Name, format(slice.Value) });
        }

        return rows;
    }

    private static string? Slice(ChartSize size, double from, double to, double hole, double radius)
    {
        if (to - from < 1e-6)
        {
            return null;
        }

        // An arc cannot go all the way round, so a part is drawn in two halves.
        double x = size.Width / 2.0, y = size.Height / 2.0, middle = (from + to) / 2;
        var path = new StringBuilder();
        var (startX, startY) = ChartMath.OnCircle(x, y, radius, from);
        var (halfX, halfY) = ChartMath.OnCircle(x, y, radius, middle);
        var (endX, endY) = ChartMath.OnCircle(x, y, radius, to);
        var whole = to - from > 0.999999;
        path.Move(startX, startY).Arc(radius, false, true, halfX, halfY).Arc(radius, false, true, endX, endY);
        if (whole)
        {
            path.Append('Z');
        }

        if (hole >= 1)
        {
            var (innerX, innerY) = ChartMath.OnCircle(x, y, hole, to);
            (halfX, halfY) = ChartMath.OnCircle(x, y, hole, middle);
            (endX, endY) = ChartMath.OnCircle(x, y, hole, from);
            _ = whole ? path.Move(innerX, innerY) : path.Line(innerX, innerY);
            path.Arc(hole, false, false, halfX, halfY).Arc(hole, false, false, endX, endY).Append('Z');
        }
        else if (!whole)
        {
            path.Line(x, y).Append('Z');
        }

        return path.ToString();
    }
}
