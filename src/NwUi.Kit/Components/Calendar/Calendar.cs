using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace NwUi.Kit;

/// <summary>
/// A month to pick a day from. Tab goes to one day; the arrow keys move a day or a week, Home and End to the ends of the
/// week, Page Up and Page Down a month, and with Shift a year.
/// </summary>
/// <remarks>
/// The names of months and days are English until <see cref="CalendarLanguage.Default"/> or <see cref="Language"/> is
/// set. A <see cref="DatePicker"/> is this in a popover.
/// </remarks>
public sealed class Calendar : Component
{
    /// <summary>The picked day (<c>@bind-Value</c>), without a time; null when none is.</summary>
    public Signal<DateTime?>? Value { get; set; }

    /// <summary>The picked day at first, when <see cref="Value"/> is not set.</summary>
    public DateTime? DefaultValue { get; set; }

    /// <summary>Called with the day the user picks.</summary>
    public Action<DateTime>? OnValueChange { get; set; }

    /// <summary>The first day that can be picked.</summary>
    public Prop<DateTime?> Min { get; set; }

    /// <summary>The last day that can be picked.</summary>
    public Prop<DateTime?> Max { get; set; }

    /// <summary>True for a day that can't be picked, such as a weekend or a booked day.</summary>
    public Func<DateTime, bool>? IsDisabled { get; set; }

    /// <summary>The day to mark as today; null for <see cref="CalendarClock.Today"/>.</summary>
    public DateTime? Today { get; set; }

    /// <summary>Lists for the month and the year instead of a heading, to reach a far-off day such as a birthday.</summary>
    public bool Dropdowns { get; set; }

    /// <summary>Shows the ISO week number before each week.</summary>
    public bool ShowWeekNumbers { get; set; }

    /// <summary>The names, the first day of the week and the date formats; null for <see cref="CalendarLanguage.Default"/>.</summary>
    public CalendarLanguage? Language { get; set; }

    /// <summary>The reading direction for the arrow keys; null follows the nearest <see cref="DirectionProvider"/>.</summary>
    public Prop<string?> Dir { get; set; }

    protected override Node Build()
    {
        var value = Value ?? new Signal<DateTime?>(DefaultValue);
        var picked = OnValueChange;
        return new CalendarGrid(
            new CalendarOptions(Min, Max, IsDisabled, Today, Dropdowns, ShowWeekNumbers, Language, Direction.Resolve(Dir)),
            new CalendarSingle(
                () => value.Value,
                day =>
                {
                    value.Value = day;
                    picked?.Invoke(day);
                })).Build("calendar", Attributes);
    }
}

/// <summary>
/// A month to pick a period from: the first click is one end and the second is the other. The keys are the
/// <see cref="Calendar"/>'s.
/// </summary>
/// <remarks><see cref="Value"/> changes with the second click, so it is always a whole period.</remarks>
public sealed class RangeCalendar : Component
{
    /// <summary>The picked period (<c>@bind-Value</c>); null when none is.</summary>
    public Signal<DateRange?>? Value { get; set; }

    /// <summary>The picked period at first, when <see cref="Value"/> is not set.</summary>
    public DateRange? DefaultValue { get; set; }

    /// <summary>Called with the period the user picks.</summary>
    public Action<DateRange>? OnValueChange { get; set; }

    /// <summary>The first day that can be picked.</summary>
    public Prop<DateTime?> Min { get; set; }

    /// <summary>The last day that can be picked.</summary>
    public Prop<DateTime?> Max { get; set; }

    /// <summary>True for a day that can't be an end of the period. The period may still go across it.</summary>
    public Func<DateTime, bool>? IsDisabled { get; set; }

    /// <summary>The day to mark as today; null for <see cref="CalendarClock.Today"/>.</summary>
    public DateTime? Today { get; set; }

    /// <summary>Lists for the month and the year instead of a heading, to reach a far-off day.</summary>
    public bool Dropdowns { get; set; }

    /// <summary>Shows the ISO week number before each week.</summary>
    public bool ShowWeekNumbers { get; set; }

    /// <summary>The names, the first day of the week and the date formats; null for <see cref="CalendarLanguage.Default"/>.</summary>
    public CalendarLanguage? Language { get; set; }

    /// <summary>The reading direction for the arrow keys; null follows the nearest <see cref="DirectionProvider"/>.</summary>
    public Prop<string?> Dir { get; set; }

    protected override Node Build()
    {
        var value = Value ?? new Signal<DateRange?>(DefaultValue);
        var picked = OnValueChange;
        return new CalendarGrid(
            new CalendarOptions(Min, Max, IsDisabled, Today, Dropdowns, ShowWeekNumbers, Language, Direction.Resolve(Dir)),
            new CalendarPeriod(
                () => value.Value,
                range =>
                {
                    value.Value = range;
                    picked?.Invoke(range);
                })).Build("range-calendar", Attributes);
    }
}

/// <summary>A period from one day to another, both included.</summary>
public readonly struct DateRange : IEquatable<DateRange>
{
    /// <summary>The two days may come in any order.</summary>
    public DateRange(DateTime from, DateTime to)
    {
        From = from.Date <= to.Date ? from.Date : to.Date;
        To = from.Date <= to.Date ? to.Date : from.Date;
    }

    public DateTime From { get; }

    public DateTime To { get; }

    /// <summary>The number of days, both ends included.</summary>
    public int Days => (To - From).Days + 1;

    public bool Contains(DateTime day) => day.Date >= From && day.Date <= To;

    public bool Equals(DateRange other) => From == other.From && To == other.To;

    public override bool Equals(object? obj) => obj is DateRange other && Equals(other);

    public override int GetHashCode() => (From.GetHashCode() * 397) ^ To.GetHashCode();
}
