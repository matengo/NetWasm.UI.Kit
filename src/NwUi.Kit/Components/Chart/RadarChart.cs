using System;
using System.Collections.Generic;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>Compares series over the same handful of qualities, each on an axis of its own from the middle.</summary>
public sealed class RadarChart : Component
{
    // Room for the labels around the web.
    private const double Edge = 22;

    /// <summary>What the chart shows, for screen readers: "Skills per team".</summary>
    public string? Label { get; set; }

    /// <summary>The names of the axes, clockwise from the top. At least three.</summary>
    public Prop<string[]> Labels { get; set; } = Array.Empty<string>();

    /// <summary>The values: one or more series with a value for every label.</summary>
    public Prop<ChartSeries[]> Series { get; set; } = Array.Empty<ChartSeries>();

    /// <summary>The value at the outer edge, rounded up to an even number. Null takes the highest value.</summary>
    public Prop<double?> Max { get; set; } = default(double?);

    /// <summary>Fills the series, not only their outline.</summary>
    public Prop<bool> Filled { get; set; } = true;

    /// <summary>The names of the series, to click to hide them. Only shown when there are several.</summary>
    public Prop<bool> ShowLegend { get; set; } = true;

    /// <summary>How values are written, for example <c>v => v + "%"</c>. Up to two decimals without it.</summary>
    public Func<double, string>? Format { get; set; }

    protected override Node Build()
    {
        var format = Format ?? ChartMath.Number;
        var size = new Signal<ChartSize>(new ChartSize(640, 360));
        var active = new Signal<int>(-1);
        var hidden = new ChartHidden();
        var scale = new Computed<ChartScale>(() =>
        {
            double highest = 0;
            var series = Series.Value;
            for (var s = 0; s < series.Length; s++)
            {
                for (var i = 0; !hidden.Has(s) && i < series[s].Values.Count; i++)
                {
                    highest = Math.Max(highest, double.IsNaN(series[s].Values[i]) ? 0 : series[s].Values[i]);
                }
            }

            return ChartScale.Of(0, Max.Value ?? highest, 4, whole: false);
        });
        Func<double> radius = () => Math.Max(1, Math.Min(size.Value.Width, size.Value.Height) / 2.0 - Edge);
        Func<int, double, (double X, double Y)> at = (i, part) => ChartMath.OnCircle(
            size.Value.Width / 2.0,
            size.Value.Height / 2.0,
            radius() * part,
            (double)i / Math.Max(1, Labels.Value.Length));
        Func<int, int, double> value = (s, i) =>
        {
            var number = s < Series.Value.Length ? Series.Value[s].At(i) : 0;
            return double.IsNaN(number) ? 0 : scale.Value.At(number);
        };

        return new ChartFrame
        {
            Kind = "radar-chart",
            Round = true,
            Label = Label,
            Size = size,
            Active = active,
            Hidden = hidden,
            Count = () => Labels.Value.Length,
            Hit = (x, y) =>
            {
                x -= size.Value.Width / 2.0;
                y -= size.Value.Height / 2.0;
                var count = Labels.Value.Length;
                return count == 0 || Math.Sqrt(x * x + y * y) > radius() + Edge
                    ? -1
                    : (int)Math.Round(ChartMath.Turns(x, y) * count) % count;
            },
            Place = i => at(i, 0.6),
            Heading = i => i < Labels.Value.Length ? Labels.Value[i] : null,
            Values = i =>
            {
                var series = Series.Value;
                var result = new List<ChartValue>();
                for (var s = 0; s < series.Length; s++)
                {
                    if (!hidden.Has(s) && !double.IsNaN(series[s].At(i)))
                    {
                        result.Add(new ChartValue(series[s].Name, format(series[s].At(i)), ChartMath.Color(series[s].Color, s)));
                    }
                }

                return result;
            },
            Legend = () =>
            {
                var series = Series.Value;
                var names = new ChartValue[ShowLegend.Value && series.Length > 1 ? series.Length : 0];
                for (var s = 0; s < names.Length; s++)
                {
                    names[s] = new ChartValue(series[s].Name, string.Empty, ChartMath.Color(series[s].Color, s));
                }

                return names;
            },
            Table = () => Chart.Numbers(Labels.Value, Series.Value, format),
            Attributes = Attributes,
            Drawing =
            [
                SvgEl(
                    "path",
                    Attr("data-slot", "chart-grid"),
                    Class("fill-none stroke-border"),
                    Attr("d", () =>
                    {
                        var path = new StringBuilder();
                        var count = Labels.Value.Length;
                        foreach (var tick in scale.Value.Ticks)
                        {
                            Ring(path, count, i => at(i, scale.Value.At(tick)));
                        }

                        for (var i = 0; i < count; i++)
                        {
                            var (x, y) = at(i, 0);
                            var (outX, outY) = at(i, 1);
                            path.Move(x, y).Line(outX, outY);
                        }

                        return path.ToString();
                    })),
                Each(() => ChartMath.Upto(Series.Value.Length), s => s, s =>
                {
                    Func<string> color = () => s < Series.Value.Length ? ChartMath.Color(Series.Value[s].Color, s) : "none";
                    return SvgEl(
                        "g",
                        Attr("data-slot", "chart-series"),
                        Class("transition-opacity duration-500 starting:opacity-0 motion-reduce:transition-none"),
                        SvgEl(
                            "path",
                            Attr("fill", color),
                            Attr("fill-opacity", () => Filled.Value ? "0.25" : "0"),
                            Attr("stroke", color),
                            Class("stroke-2 [stroke-linejoin:round] group-data-[moves]/chart:transition-[d] group-data-[moves]/chart:duration-300 motion-reduce:transition-none"),
                            Attr("d", () =>
                            {
                                if (hidden.Has(s))
                                {
                                    return null;
                                }

                                var path = new StringBuilder();
                                Ring(path, Labels.Value.Length, i => at(i, value(s, i)));
                                return path.ToString();
                            })),
                        SvgEl(
                            "path",
                            Attr("data-slot", "chart-dot"),
                            Attr("fill", color),
                            Class("stroke-background stroke-2"),
                            Attr("d", () =>
                            {
                                if (active.Value < 0 || active.Value >= Labels.Value.Length || hidden.Has(s))
                                {
                                    return null;
                                }

                                var (x, y) = at(active.Value, value(s, active.Value));
                                var path = new StringBuilder();
                                path.Circle(x, y, 5);
                                return path.ToString();
                            })));
                }),
                Each(() => ChartMath.Upto(Labels.Value.Length), i => i, i =>
                {
                    Func<(double X, double Y)> place = () => at(i, 1 + 12 / radius());
                    return SvgEl(
                        "text",
                        Attr("x", () => ChartMath.Number(place().X)),
                        Attr("y", () => ChartMath.Number(place().Y)),
                        Attr("text-anchor", () =>
                        {
                            var side = place().X - size.Value.Width / 2.0;
                            return Math.Abs(side) < 2 ? "middle" : side > 0 ? "start" : "end";
                        }),
                        Attr("dominant-baseline", "central"),
                        Class("fill-muted-foreground text-xs"),
                        Text(() => i < Labels.Value.Length ? Labels.Value[i] : string.Empty));
                }),
            ],
        }.Render();
    }

    private static void Ring(StringBuilder path, int count, Func<int, (double X, double Y)> at)
    {
        for (var i = 0; i < count; i++)
        {
            var (x, y) = at(i);
            _ = i == 0 ? path.Move(x, y) : path.Line(x, y);
        }

        if (count > 0)
        {
            path.Append('Z');
        }
    }
}
