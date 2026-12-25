using System;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Shows how far values have come, each as a ring that fills up: progress towards goals, or one number as a gauge.
/// </summary>
public sealed class RadialChart : Component
{
    /// <summary>What the chart shows, for screen readers: "Goals this month".</summary>
    public string? Label { get; set; }

    /// <summary>The rings, from the outside in.</summary>
    public Prop<ChartSlice[]> Slices { get; set; } = Array.Empty<ChartSlice>();

    /// <summary>The value of a full ring.</summary>
    public Prop<double> Max { get; set; } = 100.0;

    /// <summary>The names of the rings, to click to hide them. Only shown when there are several.</summary>
    public Prop<bool> ShowLegend { get; set; } = true;

    /// <summary>Writes the values in the legend.</summary>
    public Prop<bool> ShowValues { get; set; } = false;

    /// <summary>How values are written, for example <c>v => v + "%"</c>. Up to two decimals without it.</summary>
    public Func<double, string>? Format { get; set; }

    /// <summary>What to put in the middle, such as the number itself.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var format = Format ?? ChartMath.Number;
        var size = new Signal<ChartSize>(new ChartSize(640, 360));
        var active = new Signal<int>(-1);
        var hidden = new ChartHidden();
        Func<double> outer = () => Math.Max(8, Math.Min(size.Value.Width, size.Value.Height) / 2.0 - 2);

        // The rings share the outer part. The middle stays free.
        Func<double> pitch = () => Math.Min(24, outer() * 0.65 / Math.Max(1, Slices.Value.Length));
        Func<int, double> radius = i => outer() - pitch() * (i + 0.5);
        Func<int, double> part = i => i < Slices.Value.Length && Max.Value > 0 ? Math.Clamp(Slices.Value[i].Value / Max.Value, 0, 1) : 0;

        return new ChartFrame
        {
            Kind = "radial-chart",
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
                var ring = Math.Floor((outer() - Math.Sqrt(x * x + y * y)) / pitch());
                return ring >= 0 && ring < Slices.Value.Length ? (int)ring : -1;
            },
            Place = i => ChartMath.OnCircle(size.Value.Width / 2.0, size.Value.Height / 2.0, radius(i), part(i) / 2),
            Heading = _ => null,
            Values = i => i < Slices.Value.Length
                ? new[] { new ChartValue(Slices.Value[i].Name, format(Slices.Value[i].Value), ChartMath.Color(Slices.Value[i].Color, i)) }
                : Array.Empty<ChartValue>(),
            Legend = () => ShowLegend.Value && Slices.Value.Length > 1
                ? PieChart.Names(Slices.Value, ShowValues.Value ? format : null)
                : Array.Empty<ChartValue>(),
            Table = () => PieChart.Numbers(Slices.Value, format),
            Attributes = Attributes,
            Drawing =
            [
                Each(() => ChartMath.Upto(Slices.Value.Length), i => i, i => SvgEl(
                    "g",
                    Attr("data-slot", "chart-ring"),
                    Attr("fill", "none"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-width", () => ChartMath.Number(pitch() * 0.72)),
                    SvgEl("path", Class("stroke-muted"), Attr("d", () => Arc(size.Value, radius(i), 1))),
                    SvgEl(
                        "path",
                        Attr("stroke", () => i < Slices.Value.Length ? ChartMath.Color(Slices.Value[i].Color, i) : "none"),
                        Attr("d", () => hidden.Has(i) ? null : Arc(size.Value, radius(i), part(i))),
                        Class("transition-opacity duration-500 starting:opacity-0 motion-reduce:transition-none")))),
            ],
        }.Render();
    }

    // An arc cannot go all the way round, so it is drawn in two halves.
    private static string? Arc(ChartSize size, double radius, double turns)
    {
        if (turns <= 0 || radius <= 0)
        {
            return null;
        }

        double x = size.Width / 2.0, y = size.Height / 2.0;
        var (middleX, middleY) = ChartMath.OnCircle(x, y, radius, turns / 2);
        var (endX, endY) = ChartMath.OnCircle(x, y, radius, turns);
        return new StringBuilder()
            .Move(x, y - radius)
            .Arc(radius, false, true, middleX, middleY)
            .Arc(radius, false, true, endX, endY)
            .ToString();
    }
}
