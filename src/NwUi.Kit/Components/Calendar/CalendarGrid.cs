using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>The settings the calendars and the date pickers share.</summary>
internal sealed class CalendarOptions(
    Prop<DateTime?> min,
    Prop<DateTime?> max,
    Func<DateTime, bool>? isDisabled,
    DateTime? today,
    bool dropdowns,
    bool showWeekNumbers,
    CalendarLanguage? language,
    Prop<string?> dir)
{
    public DateTime Today { get; } = (today ?? CalendarClock.Today()).Date;

    public bool Dropdowns => dropdowns;

    public bool ShowWeekNumbers => showWeekNumbers;

    public CalendarLanguage Language { get; } = language ?? CalendarLanguage.Default;

    public bool IsRtl => dir.Value == "rtl";

    /// <summary>The first day the calendar can show as the current one. A calendar with lists stops where they do.</summary>
    public DateTime First => min.Value?.Date ?? new DateTime(dropdowns ? Today.Year - 100 : 1000, 1, 1);

    public DateTime Last => max.Value?.Date ?? new DateTime(dropdowns ? Today.Year + 10 : 9000, 12, 31);

    public DateTime Clamp(DateTime day) => day < First ? First : day > Last ? Last : day;

    public bool CanPick(DateTime day) =>
        !(day < min.Value?.Date) && !(day > max.Value?.Date) && !(isDisabled?.Invoke(day) ?? false);
}

/// <summary>How a day looks.</summary>
internal enum CalendarMark
{
    None,
    Selected,
    Start,
    Middle,
    End,
}

/// <summary>What is picked, and what a pick does.</summary>
internal abstract class CalendarSelection
{
    /// <summary>The day to show when the value changes; null when nothing is picked.</summary>
    public abstract DateTime? Anchor { get; }

    public abstract CalendarMark Mark(DateTime day);

    public abstract void Pick(DateTime day);

    /// <summary>The pointer or the keyboard is on the day.</summary>
    public virtual void Preview(DateTime day)
    {
    }
}

internal sealed class CalendarSingle(Func<DateTime?> value, Action<DateTime> pick) : CalendarSelection
{
    public override DateTime? Anchor => value()?.Date;

    public override CalendarMark Mark(DateTime day) => value()?.Date == day ? CalendarMark.Selected : CalendarMark.None;

    public override void Pick(DateTime day) => pick(day);
}

internal sealed class CalendarPeriod(Func<DateRange?> value, Action<DateRange> pick) : CalendarSelection
{
    private readonly Signal<DateTime?> start = new(null);
    private readonly Signal<DateTime?> preview = new(null);

    public override DateTime? Anchor => value()?.From;

    public override CalendarMark Mark(DateTime day)
    {
        var range = start.Value is { } from ? new DateRange(from, preview.Value ?? from) : value();
        if (range is not { } shown || !shown.Contains(day))
        {
            return CalendarMark.None;
        }

        return shown.From == shown.To ? CalendarMark.Selected
            : day == shown.From ? CalendarMark.Start
            : day == shown.To ? CalendarMark.End
            : CalendarMark.Middle;
    }

    public override void Pick(DateTime day)
    {
        if (start.Peek() is not { } from)
        {
            preview.Value = day;
            start.Value = day;
            return;
        }

        pick(new DateRange(from, day));
        start.Value = null;
    }

    public override void Preview(DateTime day)
    {
        if (start.Peek() is not null)
        {
            preview.Value = day;
        }
    }

    /// <summary>Forgets a first click that got no second one.</summary>
    public void Cancel() => start.Value = null;
}

/// <summary>The month that every calendar and date picker shows. The rows and cells stay; what they show changes.</summary>
internal sealed class CalendarGrid
{
    private const int Rows = 6;

    private readonly CalendarOptions options;
    private readonly CalendarSelection selection;
    private readonly Element?[] days = new Element?[Rows * 7];

    /// <summary>The day that Tab goes to. The calendar shows its month.</summary>
    private readonly Signal<DateTime> current;

    private readonly Computed<DateTime> firstCell;

    public CalendarGrid(CalendarOptions options, CalendarSelection selection)
    {
        this.options = options;
        this.selection = selection;
        current = new Signal<DateTime>(options.Clamp(selection.Anchor ?? options.Today));
        firstCell = new Computed<DateTime>(() =>
        {
            var first = new DateTime(current.Value.Year, current.Value.Month, 1);
            return first.AddDays(-(((int)first.DayOfWeek - (int)options.Language.FirstDayOfWeek + 7) % 7));
        });
        _ = new Effect(() =>
        {
            if (selection.Anchor is { } anchor)
            {
                current.Value = options.Clamp(anchor);
            }
        });
    }

    public void Focus()
    {
        var index = (current.Peek() - firstCell.Peek()).Days;
        if (index >= 0 && index < days.Length)
        {
            days[index]?.Focus();
        }
    }

    public Element Build(string slot, Content[] attributes)
    {
        var language = options.Language;
        var captionId = UseId("calendar-caption");
        var rows = new Content[Rows];
        for (var row = 0; row < Rows; row++)
        {
            rows[row] = Week(row);
        }

        return Div(
            Attr("data-slot", slot),
            Splat(attributes, "w-fit p-3 text-sm"),
            Div(
                Class("mb-2 flex items-center justify-between gap-1"),
                Step(-1, language.PreviousMonth, Lucide.ChevronLeft),
                // The lists don't say the month and the year together, so the heading is still there to name the grid.
                Div(
                    Id(captionId),
                    Attr("data-slot", "calendar-caption"),
                    Attr("aria-live", "polite"),
                    Class(options.Dropdowns ? "sr-only" : "font-medium"),
                    Text(() => language.MonthFormat(language, current.Value))),
                options.Dropdowns ? Lists() : Spread(),
                Step(1, language.NextMonth, Lucide.ChevronRight)),
            Html.Table(
                Attr("role", "grid"),
                Attr("aria-labelledby", captionId),
                Class("border-collapse"),
                On(
                    "keydown",
                    OnKey,
                    ListenerFlags.PreventDefaultKeys,
                    "ArrowLeft ArrowRight ArrowUp ArrowDown Home End PageUp PageDown"),
                Thead(Weekdays()),
                Tbody(rows)));
    }

    private Element Step(int months, string label, IconData icon)
    {
        // aria-disabled, not disabled: a button that is disabled while it has focus loses it.
        Func<bool> isAtEnd = () =>
        {
            var month = new DateTime(current.Value.Year, current.Value.Month, 1);
            return months < 0 ? month <= options.First : month.AddMonths(1) > options.Last;
        };
        return Html.Button(
            Type("button"),
            Attr("aria-label", label),
            Attr("aria-disabled", () => isAtEnd() ? "true" : null),
            Class(
                "inline-flex size-8 shrink-0 items-center justify-center rounded-md outline-none transition-colors hover:bg-accent hover:text-accent-foreground " +
                "focus-visible:ring-[3px] focus-visible:ring-ring/50 aria-disabled:pointer-events-none aria-disabled:opacity-50"),
            OnClick(() => MoveMonths(months)),
            new Icon { Of = icon, Attributes = [Class("size-4 rtl:rotate-180")] });
    }

    private Element Lists()
    {
        var language = options.Language;
        var months = new List<Content>();
        for (var i = 1; i <= 12; i++)
        {
            var month = i;
            months.Add(Html.Option(
                Attr("value", month.ToString()),
                NetWasm.UI.Attr.BoolProperty("selected", () => current.Value.Month == month),
                language.Months[month - 1]));
        }

        var years = new List<Content>();
        for (var i = options.First.Year; i <= options.Last.Year; i++)
        {
            var year = i;
            years.Add(Html.Option(
                Attr("value", year.ToString()),
                NetWasm.UI.Attr.BoolProperty("selected", () => current.Value.Year == year),
                year.ToString()));
        }

        return Div(
            Class("flex gap-1"),
            List(language.Month, months, month => month - current.Peek().Month),
            List(language.Year, years, year => (year - current.Peek().Year) * 12));
    }

    private Element List(string label, List<Content> items, Func<int, int> monthsTo) => Html.Select(
        Attr("aria-label", label),
        Class(
            "h-8 rounded-md border border-input bg-background px-1.5 text-sm text-foreground outline-none " +
            "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50"),
        OnChange(e =>
        {
            if (int.TryParse(e.Value, out var picked))
            {
                MoveMonths(monthsTo(picked));
            }
        }),
        Spread(items.ToArray()));

    private Element Weekdays()
    {
        var language = options.Language;
        var cells = new List<Content>();
        if (options.ShowWeekNumbers)
        {
            cells.Add(Th(
                Attr("scope", "col"),
                Class("size-8 text-xs font-normal text-muted-foreground"),
                Span(Class("sr-only"), language.Week)));
        }

        for (var i = 0; i < 7; i++)
        {
            var name = language.Weekdays[((int)language.FirstDayOfWeek + i) % 7];
            cells.Add(Th(
                Attr("scope", "col"),
                Attr("aria-label", name),
                Class("h-8 w-9 text-xs font-normal text-muted-foreground"),
                CalendarLanguage.Short(name, 2)));
        }

        return Tr(cells.ToArray());
    }

    private Element Week(int row)
    {
        var cells = new List<Content>();
        if (options.ShowWeekNumbers)
        {
            cells.Add(Th(
                Attr("scope", "row"),
                Class("size-8 text-xs font-normal text-muted-foreground tabular-nums"),
                Text(() => WeekNumber(firstCell.Value.AddDays(row * 7)).ToString())));
        }

        for (var column = 0; column < 7; column++)
        {
            cells.Add(Cell((row * 7) + column));
        }

        return Tr(cells.ToArray());
    }

    private Element Cell(int index)
    {
        var date = new Computed<DateTime>(() => firstCell.Value.AddDays(index));
        var mark = new Computed<CalendarMark>(() => selection.Mark(date.Value));
        var canPick = new Computed<bool>(() => options.CanPick(date.Value));
        var button = Html.Button(
            Type("button"),
            Attr("data-slot", "calendar-day"),
            Attr("aria-label", () => options.Language.DayFormat(options.Language, date.Value)),
            Attr("aria-current", () => date.Value == options.Today ? "date" : null),
            Attr("aria-disabled", () => canPick.Value ? null : "true"),
            Attr("tabindex", () => date.Value == current.Value ? "0" : "-1"),
            OnClick(() =>
            {
                var day = date.Peek();
                if (canPick.Peek())
                {
                    current.Value = day;
                    selection.Pick(day);
                    // A day of another month moves to another cell when that month is shown.
                    Focus();
                }
            }),
            On("mouseover", () => selection.Preview(date.Peek())),
            Class(() => DayClasses(mark.Value, canPick.Value, date.Value.Month != current.Value.Month, date.Value == options.Today)),
            Text(() => date.Value.Day.ToString()));
        days[index] = button;
        return Td(
            Attr("role", "gridcell"),
            Attr("aria-selected", () => mark.Value == CalendarMark.None ? "false" : "true"),
            Attr("data-range", () => mark.Value switch
            {
                CalendarMark.Start => "start",
                CalendarMark.Middle => "middle",
                CalendarMark.End => "end",
                _ => null,
            }),
            Class("p-0 py-0.5 text-center"),
            Div(
                Class(() => mark.Value switch
                {
                    CalendarMark.Start => "rounded-s-md bg-accent",
                    CalendarMark.Middle => "bg-accent",
                    CalendarMark.End => "rounded-e-md bg-accent",
                    _ => null,
                }),
                button));
    }

    private static string DayClasses(CalendarMark mark, bool canPick, bool isOutside, bool isToday)
    {
        const string Base =
            "relative inline-flex size-9 items-center justify-center rounded-md border border-transparent tabular-nums outline-none transition-colors " +
            "focus-visible:z-10 focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 ";
        var look = mark switch
        {
            CalendarMark.None when !canPick => "text-muted-foreground line-through opacity-50 cursor-not-allowed",
            CalendarMark.None when isOutside => "text-muted-foreground hover:bg-accent hover:text-accent-foreground",
            CalendarMark.None => "hover:bg-accent hover:text-accent-foreground",
            CalendarMark.Middle => "text-accent-foreground",
            _ => "bg-primary text-primary-foreground hover:bg-primary/90",
        };
        return Base + look + (isToday ? " font-semibold underline underline-offset-4" : "");
    }

    private void OnKey(DomEvent e)
    {
        var day = current.Peek();
        var intoWeek = ((int)day.DayOfWeek - (int)options.Language.FirstDayOfWeek + 7) % 7;
        var forward = options.IsRtl ? -1 : 1;
        DateTime? next = e.Key switch
        {
            "ArrowLeft" => day.AddDays(-forward),
            "ArrowRight" => day.AddDays(forward),
            "ArrowUp" => day.AddDays(-7),
            "ArrowDown" => day.AddDays(7),
            "Home" => day.AddDays(-intoWeek),
            "End" => day.AddDays(6 - intoWeek),
            "PageUp" => day.AddMonths(e.Shift ? -12 : -1),
            "PageDown" => day.AddMonths(e.Shift ? 12 : 1),
            _ => null,
        };
        if (next is { } to)
        {
            current.Value = options.Clamp(to);
            selection.Preview(current.Peek());
            Focus();
        }
    }

    private void MoveMonths(int months) => current.Value = options.Clamp(current.Peek().AddMonths(months));

    /// <summary>The ISO 8601 week, which is the one its Thursday is in.</summary>
    private static int WeekNumber(DateTime day)
    {
        while (day.DayOfWeek != DayOfWeek.Thursday)
        {
            day = day.AddDays(1);
        }

        return ((day.DayOfYear - 1) / 7) + 1;
    }
}
