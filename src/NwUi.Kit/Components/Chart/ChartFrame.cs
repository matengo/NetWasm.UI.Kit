using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

internal readonly struct ChartSize(int width, int height)
{
    public int Width => width;

    public int Height => height;
}

/// <summary>A line of a chart's tooltip.</summary>
internal sealed class ChartValue(string name, string text, string color)
{
    public string Name => name;

    public string Text => text;

    public string Color => color;
}

/// <summary>Which parts of a chart the user has hidden with the legend.</summary>
internal sealed class ChartHidden
{
    private readonly Signal<long> hidden = new(0);

    public bool Has(int index) => index < 63 && (hidden.Value & (1L << index)) != 0;

    // The last one stays: an empty chart looks broken.
    public void Toggle(int index, int count)
    {
        if (index >= 63)
        {
            return;
        }

        var next = hidden.Peek() ^ (1L << index);
        for (var i = 0; i < count; i++)
        {
            if (i >= 63 || (next & (1L << i)) == 0)
            {
                hidden.Value = next;
                return;
            }
        }
    }
}

/// <summary>
/// What the charts have in common: the drawing's size, the item under the pointer or picked with the arrow keys, the
/// tooltip, the legend, and the same numbers as a table for screen readers.
/// </summary>
internal sealed class ChartFrame : Component
{
    public string Kind { get; set; } = "chart";

    public string? Label { get; set; }

    public Signal<ChartSize> Size { get; set; } = null!;

    public Signal<int> Active { get; set; } = null!;

    /// <summary>How many items the arrow keys go through.</summary>
    public Func<int> Count { get; set; } = null!;

    /// <summary>The item at a point of the drawing, or -1.</summary>
    public Func<double, double, int> Hit { get; set; } = null!;

    /// <summary>Where an item's tooltip points.</summary>
    public Func<int, (double X, double Y)> Place { get; set; } = null!;

    public Func<int, string?> Heading { get; set; } = null!;

    public Func<int, IReadOnlyList<ChartValue>> Values { get; set; } = null!;

    /// <summary>Whether the first item is at the right.</summary>
    public Func<bool> Mirrored { get; set; } = () => false;

    /// <summary>For a round chart: a square box instead of a wide one.</summary>
    public bool Round { get; set; }

    public Content[] Drawing { get; set; } = [];

    public Slot? Center { get; set; }

    public Func<IReadOnlyList<ChartValue>>? Legend { get; set; }

    public ChartHidden Hidden { get; set; } = null!;

    /// <summary>The table's first row, then a row for every item.</summary>
    public Func<IReadOnlyList<string[]>> Table { get; set; } = null!;

    protected override Node Build()
    {
        var size = Size;
        var active = Active;
        var said = new Signal<string>(string.Empty);
        var moves = new Signal<bool>(false);
        IDisposable? settled = null;
        Func<int> current = () => active.Value < Count() ? active.Value : -1;

        Element plot = null!;
        Action<DomEvent> point = e =>
        {
            var rect = plot.GetRect();
            if (rect.Width > 0 && rect.Height > 0)
            {
                var now = size.Peek();
                active.Value = Hit((e.ClientX - rect.Left) / rect.Width * now.Width, (e.ClientY - rect.Top) / rect.Height * now.Height);
            }
        };

        plot = Div(
            Attr("data-slot", "chart-plot"),
            Attr("role", "group"),
            Label is null ? Spread() : Attr("aria-label", Label),
            Attr("tabindex", "0"),
            Attr("data-moves", () => moves.Value ? "" : null),
            Class("group/chart relative min-h-0 flex-1 touch-pan-y rounded-md outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"),
            On("pointermove", point),
            On("pointerdown", point),
            On("pointerleave", () => active.Value = -1),
            On("blur", () => active.Value = -1),
            On(
                "keydown",
                e =>
                {
                    var count = Count();
                    var next = Step(e.Key, current(), count, Mirrored());
                    if (next == -2 || count == 0)
                    {
                        return;
                    }

                    active.Value = next;
                    said.Value = next < 0 ? string.Empty : Say(next);
                },
                ListenerFlags.PreventDefaultKeys,
                "ArrowLeft ArrowRight ArrowUp ArrowDown Home End"),
            SvgEl(
                "svg",
                [
                    Attr("aria-hidden", "true"),

                    // The labels are placed from the left in every direction of reading.
                    Attr("direction", "ltr"),
                    Attr("viewBox", () => "0 0 " + size.Value.Width.ToString() + " " + size.Value.Height.ToString()),
                    Class("absolute inset-0 size-full overflow-visible"),
                    .. Drawing,
                ]),
            Center is null ? Spread() : Div(
                Attr("data-slot", "chart-center"),
                Class("pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center"),
                Center),
            When(() => current() >= 0, () => Tooltip(current)));

        OnResize(plot, rect =>
        {
            var next = new ChartSize((int)Math.Round(rect.Width), (int)Math.Round(rect.Height));
            if (next.Width < 1 || next.Height < 1 || (next.Width == size.Peek().Width && next.Height == size.Peek().Height))
            {
                return;
            }

            // New values move into place. A new size does not: the chart would lag behind its box.
            moves.Value = false;
            settled?.Dispose();
            settled = After(100, () => moves.Value = true);
            size.Value = next;
        });

        return Div(
            Attr("data-slot", Kind),
            Splat(Attributes, Round
                ? "flex aspect-square w-full max-w-72 min-w-0 flex-col gap-3 text-xs"
                : "flex aspect-video min-h-48 w-full min-w-0 flex-col gap-3 text-xs"),
            plot,
            Div(Attr("role", "status"), Class("sr-only"), Text(() => said.Value)),
            Numbers(),
            Legend is null ? Spread() : When(() => Legend().Count > 0, Buttons));
    }

    private static int Step(string? key, int current, int count, bool mirrored) => key switch
    {
        "ArrowRight" or "ArrowLeft" => key == "ArrowRight" != mirrored ? Math.Min(current + 1, count - 1) : Math.Max(current - 1, 0),
        "ArrowDown" => Math.Min(current + 1, count - 1),
        "ArrowUp" => Math.Max(current - 1, 0),
        "Home" => 0,
        "End" => count - 1,
        "Escape" => -1,
        _ => -2,
    };

    private string Say(int index)
    {
        var text = Heading(index) ?? string.Empty;
        foreach (var value in Values(index))
        {
            text += (text.Length == 0 ? string.Empty : ". ") + value.Name + " " + value.Text;
        }

        return text;
    }

    private Node Tooltip(Func<int> current)
    {
        Func<string?> heading = () => current() is >= 0 and var index ? Heading(index) : null;
        return Div(
            Attr("data-slot", "chart-tooltip"),
            Attr("aria-hidden", "true"),
            Class("pointer-events-none absolute z-10 grid w-max max-w-1/2 min-w-28 gap-1 rounded-md border bg-popover px-3 py-2 text-xs text-popover-foreground shadow-md"),
            Style(() =>
            {
                if (current() is not (>= 0 and var index))
                {
                    return null;
                }

                var (x, y) = Place(index);
                var now = size();
                var before = x > now.Width / 2.0;
                return "left:" + ChartMath.Number(x * 100 / now.Width) + "%;top:" + ChartMath.Number(y * 100 / now.Height)
                    + (before ? "%;transform:translate(calc(-100% - 12px),-50%)" : "%;transform:translate(12px,-50%)");
            }),
            When(() => !string.IsNullOrEmpty(heading()), () => P(Class("font-medium"), Text(() => heading() ?? string.Empty))),
            Each(
                () => current() is >= 0 and var index ? Values(index) : Array.Empty<ChartValue>(),
                v => v.Name,
                v => Div(
                    Class("flex items-center gap-2"),
                    Swatch(v.Color),
                    Span(Class("text-muted-foreground"), Text(v.Name)),
                    Span(Class("ms-auto ps-2 font-medium tabular-nums"), Text(v.Text)))));

        ChartSize size() => Size.Value;
    }

    private static Element Swatch(string color) =>
        Span(Class("size-2.5 shrink-0 rounded-[2px]"), Style("background:" + color));

    private Node Buttons() => Div(
        Attr("data-slot", "chart-legend"),
        Class("flex flex-wrap items-center justify-center gap-x-4 gap-y-1"),
        Each(
            () => ChartMath.Upto(Legend!().Count),
            i => i,
            i =>
            {
                Func<ChartValue?> item = () => Legend!() is var all && i < all.Count ? all[i] : null;
                return Html.Button(
                    Type("button"),
                    Attr("aria-pressed", () => Hidden.Has(i) ? "false" : "true"),
                    Class("flex items-center gap-1.5 rounded-sm py-1 outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 aria-[pressed=false]:text-muted-foreground aria-[pressed=false]:line-through [&[aria-pressed=false]>span:first-child]:opacity-30"),
                    OnClick(() => Hidden.Toggle(i, Legend!().Count)),
                    Span(Class("size-2.5 shrink-0 rounded-[2px]"), Style(() => "background:" + item()?.Color)),
                    Span(Text(() => item()?.Name ?? string.Empty)),
                    When(() => item()?.Text.Length > 0, () => Span(Class("font-medium tabular-nums"), Text(() => item()?.Text ?? string.Empty))));
            }));

    private Node Numbers()
    {
        var table = new Computed<IReadOnlyList<string[]>>(Table);
        return Div(
            Class("sr-only"),
            El("table",
                Label is null ? Spread() : El("caption", Text(Label)),
                El("thead", Rows(() => Part(table.Value, 0, 1), "col")),
                El("tbody", Rows(() => Part(table.Value, 1, table.Value.Count), "row"))));
    }

    private static Content Rows(Func<IReadOnlyList<string[]>> rows, string scope) => Each(
        rows,
        row => row,
        row =>
        {
            var cells = new Content[row.Length];
            for (var i = 0; i < row.Length; i++)
            {
                // The corner over the row headings says nothing, and an empty heading would be read as one.
                var heading = (i == 0 || scope == "col") && row[i].Length > 0;
                cells[i] = heading ? El("th", Attr("scope", scope), Text(row[i])) : El("td", Text(row[i]));
            }

            return El("tr", cells);
        });

    private static List<string[]> Part(IReadOnlyList<string[]> rows, int from, int to)
    {
        var result = new List<string[]>();
        for (var i = from; i < to && i < rows.Count; i++)
        {
            result.Add(rows[i]);
        }

        return result;
    }
}
