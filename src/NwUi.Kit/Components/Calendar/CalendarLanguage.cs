using System;
using System.Collections.Generic;

namespace NwUi.Kit;

/// <summary>
/// What a calendar and a date picker say, in one language. A new one is English; set what differs, and make it
/// <see cref="Default"/> when the app starts to use it everywhere.
/// </summary>
public sealed class CalendarLanguage
{
    /// <summary>The language of every calendar that has none of its own. Set it before the calendars are built.</summary>
    public static CalendarLanguage Default { get; set; } = new();

    /// <summary>The twelve months, from January.</summary>
    public IReadOnlyList<string> Months { get; set; } =
        new[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

    /// <summary>The seven days, from Sunday (as <see cref="DayOfWeek"/> counts).</summary>
    public IReadOnlyList<string> Weekdays { get; set; } =
        new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    /// <summary>The day a week starts with.</summary>
    public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Sunday;

    /// <summary>The name of the button to the month before.</summary>
    public string PreviousMonth { get; set; } = "Previous month";

    /// <summary>The name of the button to the month after.</summary>
    public string NextMonth { get; set; } = "Next month";

    /// <summary>The name of the list of months.</summary>
    public string Month { get; set; } = "Month";

    /// <summary>The name of the list of years.</summary>
    public string Year { get; set; } = "Year";

    /// <summary>The name of the column of week numbers.</summary>
    public string Week { get; set; } = "Week";

    /// <summary>The button that empties a date picker.</summary>
    public string Clear { get; set; } = "Clear";

    /// <summary>The heading over a month, from any day in it: <c>March 2026</c>.</summary>
    public Func<CalendarLanguage, DateTime, string> MonthFormat { get; set; } =
        (language, day) => language.Months[day.Month - 1] + " " + day.Year;

    /// <summary>What a screen reader says for a day: <c>Friday, March 6, 2026</c>.</summary>
    public Func<CalendarLanguage, DateTime, string> DayFormat { get; set; } =
        (language, day) => language.Weekdays[(int)day.DayOfWeek] + ", " + language.Months[day.Month - 1] + " " + day.Day + ", " + day.Year;

    /// <summary>What a date picker shows for a picked day: <c>Mar 6, 2026</c>.</summary>
    public Func<CalendarLanguage, DateTime, string> DateFormat { get; set; } =
        (language, day) => Short(language.Months[day.Month - 1], 3) + " " + day.Day + ", " + day.Year;

    internal static string Short(string name, int length) => name.Length <= length ? name : name.Substring(0, length);

    internal string DateText(DateTime day) => DateFormat(this, day);

    internal string RangeText(DateRange range) =>
        range.From == range.To ? DateText(range.From) : DateText(range.From) + " – " + DateText(range.To);
}
