using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using NwUi.Kit;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Tests;

public class CalendarTests
{
    private static readonly DateTime Friday = new(2026, 3, 6);

    private static TestElement Day(TestRenderer r, string name) => r.Find($"[aria-label='{name}']");

    private static string? TabStop(TestRenderer r) =>
        Assert.Single(r.FindAll("[data-slot=calendar-day]"), d => d.GetAttribute("tabindex") == "0").GetAttribute("aria-label");

    [Fact]
    public void Calendar_starts_on_today_and_picks_a_day()
    {
        var value = new Signal<DateTime?>(null);
        using var r = TestRenderer.Render(new Calendar { Value = value, Today = Friday });

        Assert.Equal("March 2026", r.Find("[data-slot=calendar-caption]").Text);
        Assert.Equal("date", Day(r, "Friday, March 6, 2026").GetAttribute("aria-current"));

        r.Click(Day(r, "Wednesday, April 1, 2026"));

        Assert.Equal(new DateTime(2026, 4, 1), value.Value);
        Assert.Equal("April 2026", r.Find("[data-slot=calendar-caption]").Text);
        Assert.Equal("Wednesday, April 1, 2026", r.Focused?.GetAttribute("aria-label"));
        Assert.Equal("1", Assert.Single(r.FindAll("[aria-selected=true]")).Text);
    }

    [Theory]
    [InlineData("ArrowLeft", "Thursday, March 5, 2026")]
    [InlineData("ArrowRight", "Saturday, March 7, 2026")]
    [InlineData("ArrowUp", "Friday, February 27, 2026")]
    [InlineData("ArrowDown", "Friday, March 13, 2026")]
    [InlineData("Home", "Sunday, March 1, 2026")]
    [InlineData("End", "Saturday, March 7, 2026")]
    [InlineData("PageUp", "Friday, February 6, 2026")]
    [InlineData("PageDown", "Monday, April 6, 2026")]
    public void Calendar_moves_with_the_keyboard(string key, string expected)
    {
        using var r = TestRenderer.Render(new Calendar { Today = Friday });

        r.KeyDown(r.Find("table"), key);

        Assert.Equal(expected, TabStop(r));
        Assert.Equal(expected, r.Focused?.GetAttribute("aria-label"));
    }

    [Fact]
    public void Calendar_arrows_follow_the_reading_direction()
    {
        using var r = TestRenderer.Render(new Calendar { Today = Friday, Dir = "rtl" });

        r.KeyDown(r.Find("table"), "ArrowLeft");

        Assert.Equal("Saturday, March 7, 2026", TabStop(r));
    }

    [Fact]
    public void Calendar_stops_at_its_limits_and_does_not_pick_disabled_days()
    {
        var value = new Signal<DateTime?>(null);
        using var r = TestRenderer.Render(new Calendar
        {
            Value = value,
            Today = Friday,
            Min = Friday.AddDays(-2),
            Max = Friday.AddDays(4),
            IsDisabled = d => d.DayOfWeek == DayOfWeek.Saturday,
        });

        Assert.Equal("true", r.Find("[aria-label='Previous month']").GetAttribute("aria-disabled"));
        Assert.Equal("true", r.Find("[aria-label='Next month']").GetAttribute("aria-disabled"));

        r.Click(Day(r, "Tuesday, March 3, 2026"));
        r.Click(Day(r, "Saturday, March 7, 2026"));
        Assert.Null(value.Value);

        r.KeyDown(r.Find("table"), "PageDown");
        Assert.Equal("Tuesday, March 10, 2026", TabStop(r));
        r.Click(Day(r, "Tuesday, March 10, 2026"));
        Assert.Equal(Friday.AddDays(4), value.Value);
    }

    [Fact]
    public void Calendar_speaks_another_language_and_numbers_the_weeks()
    {
        var language = new CalendarLanguage
        {
            Weekdays = ["söndag", "måndag", "tisdag", "onsdag", "torsdag", "fredag", "lördag"],
            FirstDayOfWeek = DayOfWeek.Monday,
            MonthFormat = (_, d) => d.Month + "/" + d.Year,
        };
        // The first of January 2027 is in the last week of 2026.
        using var r = TestRenderer.Render(new Calendar { Today = new DateTime(2027, 1, 1), Language = language, ShowWeekNumbers = true });

        Assert.Equal("1/2027", r.Find("[data-slot=calendar-caption]").Text);
        Assert.Equal("måndag", r.FindAll("th[scope=col]")[1].GetAttribute("aria-label"));
        Assert.Equal(["53", "1", "2", "3", "4", "5"], r.FindAll("th[scope=row]").Select(e => e.Text));
    }

    [Fact]
    public void Range_calendar_takes_both_ends_in_any_order()
    {
        var value = new Signal<DateRange?>(null);
        using var r = TestRenderer.Render(new RangeCalendar { Value = value, Today = Friday });

        r.Click(Day(r, "Thursday, March 12, 2026"));
        Assert.Null(value.Value);
        r.Click(Day(r, "Tuesday, March 10, 2026"));

        Assert.Equal(new DateRange(new DateTime(2026, 3, 10), new DateTime(2026, 3, 12)), value.Value);
        Assert.Equal(["start", "middle", "end"], r.FindAll("[data-range]").Select(e => e.GetAttribute("data-range")));
    }

    [Fact]
    public void Date_picker_shows_its_day_and_posts_it()
    {
        var value = new Signal<DateTime?>(null);
        using var r = TestRenderer.Render(new DatePicker { Value = value, Name = "due", Today = Friday });
        var button = r.Find("[data-slot=date-picker]");
        var posted = r.Find("input[type=hidden]");
        Assert.Equal("Pick a date", button.Text);
        Assert.NotNull(posted.GetAttribute("disabled"));

        value.Value = Friday;

        Assert.Equal("2026-03-06", posted.GetAttribute("value"));
        Assert.Null(posted.GetAttribute("disabled"));
        Assert.Equal("Mar 6, 2026", button.Text);
    }

    [Fact]
    public void Date_picker_shows_the_error_of_its_field()
    {
        var form = new Form();
        var due = form.Field<DateTime?>(null, d => d is null ? "Pick a day." : null);
        using var r = TestRenderer.Render(new DatePicker { Field = due, Today = Friday });
        var button = r.Find("[data-slot=date-picker]");

        form.Submit(() => { });
        Assert.Equal("true", button.GetAttribute("aria-invalid"));
        Assert.Equal(due.ErrorId, button.GetAttribute("aria-describedby"));
        Assert.Equal(button, r.Focused);

        due.Value = Friday;
        Assert.Null(button.GetAttribute("aria-describedby"));
    }
}
