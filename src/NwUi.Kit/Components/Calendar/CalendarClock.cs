using System;

namespace NwUi.Kit;

/// <summary>What day it is, for every calendar and date picker.</summary>
public static class CalendarClock
{
    /// <summary>
    /// Today, where the user is. A NetWasm app has no time zone, so this is the date in UTC until you set it when the app
    /// starts, from the browser's <c>new Date().getTimezoneOffset()</c>.
    /// </summary>
    public static Func<DateTime> Today { get; set; } = () => DateTime.Today;
}