using System;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A button that shows a date and opens a <see cref="Calendar"/> to pick it from. Attributes on the tag land on the
/// button: name it with <c>aria-label</c>, or with an <c>id</c> and a <c>&lt;Label for&gt;</c>.
/// </summary>
/// <remarks>
/// Bind it to a <c>Field&lt;DateTime?&gt;</c> for forms, or to a signal with <c>@bind-Value</c>. Without either it keeps
/// its own value, starting from <see cref="DefaultValue"/>.
/// </remarks>
public sealed class DatePicker : Component
{
    /// <summary>The picked day (<c>@bind-Value</c>), without a time; null when none is.</summary>
    public Signal<DateTime?>? Value { get; set; }

    /// <summary>The picked day at first, when neither <see cref="Value"/> nor <see cref="Field"/> is set.</summary>
    public DateTime? DefaultValue { get; set; }

    /// <summary>A form field to bind to; takes precedence over <see cref="Value"/>.</summary>
    public Field<DateTime?>? Field { get; set; }

    /// <summary>Called with the day the user picks, or null when it is cleared.</summary>
    public Action<DateTime?>? OnValueChange { get; set; }

    /// <summary>What the button says until a day is picked.</summary>
    public string Placeholder { get; set; } = "Pick a date";

    /// <summary>The name to post the day under in a form, as <c>2026-03-06</c>.</summary>
    public string? Name { get; set; }

    /// <summary>Shows a button in the panel that empties the picker.</summary>
    public bool Clearable { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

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

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the panel is built.</summary>
    public Prop<string?> Dir { get; set; }

    protected override Node Build()
    {
        var field = Field;
        var signal = Value ?? new Signal<DateTime?>(DefaultValue);
        var changed = OnValueChange;
        Func<DateTime?> value = () => field is null ? signal.Value : field.Value;
        Action<DateTime?> set = day =>
        {
            if (field is null)
            {
                signal.Value = day;
            }
            else
            {
                field.Value = day;
            }

            changed?.Invoke(day);
        };

        var open = new Signal<bool>(false);
        var options = new CalendarOptions(Min, Max, IsDisabled, Today, Dropdowns, ShowWeekNumbers, Language, Direction.Resolve(Dir));
        var grid = new CalendarGrid(options, new CalendarSingle(value, day =>
        {
            set(day);
            open.Value = false;
        }));
        return new DatePickerPanel(options.Language, grid, open)
        {
            Text = () => value() is { } day ? options.Language.DateText(day) : null,
            Placeholder = Placeholder,
            Disabled = Disabled,
            Field = field,
            Clear = Clearable ? () => set(null) : null,
            Dir = Dir,
            Inputs = Name is null ? Spread() : DatePickerPanel.Posted(Name, value),
        }.Build("date-picker", Attributes);
    }
}

/// <summary>
/// A button that shows a period and opens a <see cref="RangeCalendar"/> to pick it from. Attributes on the tag land on
/// the button: name it with <c>aria-label</c>, or with an <c>id</c> and a <c>&lt;Label for&gt;</c>.
/// </summary>
/// <remarks><see cref="Value"/> changes, and the panel closes, when both ends are picked.</remarks>
public sealed class DateRangePicker : Component
{
    /// <summary>The picked period (<c>@bind-Value</c>); null when none is.</summary>
    public Signal<DateRange?>? Value { get; set; }

    /// <summary>The picked period at first, when neither <see cref="Value"/> nor <see cref="Field"/> is set.</summary>
    public DateRange? DefaultValue { get; set; }

    /// <summary>A form field to bind to; takes precedence over <see cref="Value"/>.</summary>
    public Field<DateRange?>? Field { get; set; }

    /// <summary>Called with the period the user picks, or null when it is cleared.</summary>
    public Action<DateRange?>? OnValueChange { get; set; }

    /// <summary>What the button says until a period is picked.</summary>
    public string Placeholder { get; set; } = "Pick a period";

    /// <summary>The name to post the first day under in a form, as <c>2026-03-06</c>.</summary>
    public string? NameFrom { get; set; }

    /// <summary>The name to post the last day under in a form.</summary>
    public string? NameTo { get; set; }

    /// <summary>Shows a button in the panel that empties the picker.</summary>
    public bool Clearable { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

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

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the panel is built.</summary>
    public Prop<string?> Dir { get; set; }

    protected override Node Build()
    {
        var field = Field;
        var signal = Value ?? new Signal<DateRange?>(DefaultValue);
        var changed = OnValueChange;
        Func<DateRange?> value = () => field is null ? signal.Value : field.Value;
        Action<DateRange?> set = range =>
        {
            if (field is null)
            {
                signal.Value = range;
            }
            else
            {
                field.Value = range;
            }

            changed?.Invoke(range);
        };

        var open = new Signal<bool>(false);
        var options = new CalendarOptions(Min, Max, IsDisabled, Today, Dropdowns, ShowWeekNumbers, Language, Direction.Resolve(Dir));
        var period = new CalendarPeriod(value, range =>
        {
            set(range);
            open.Value = false;
        });
        return new DatePickerPanel(options.Language, new CalendarGrid(options, period), open)
        {
            Text = () => value() is { } range ? options.Language.RangeText(range) : null,
            Placeholder = Placeholder,
            Disabled = Disabled,
            Field = field,
            Clear = Clearable ? () => set(null) : null,
            Closed = period.Cancel,
            Dir = Dir,
            Inputs = Spread(
                NameFrom is null ? Spread() : DatePickerPanel.Posted(NameFrom, () => value()?.From),
                NameTo is null ? Spread() : DatePickerPanel.Posted(NameTo, () => value()?.To)),
        }.Build("date-range-picker", Attributes);
    }
}

/// <summary>The button and the panel that the two date pickers have in common.</summary>
internal sealed class DatePickerPanel(CalendarLanguage language, CalendarGrid grid, Signal<bool> open)
{
    public Func<string?> Text { get; set; } = () => null;

    public string Placeholder { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public FormField? Field { get; set; }

    public Action? Clear { get; set; }

    public Action? Closed { get; set; }

    public Prop<string?> Dir { get; set; }

    public Content Inputs { get; set; } = Spread();

    public static Element Posted(string name, Func<DateTime?> value) => Html.Input(
        Type("hidden"),
        Attr("name", name),
        Attr("value", () => value() is { } day ? day.Year.ToString("D4") + "-" + day.Month.ToString("D2") + "-" + day.Day.ToString("D2") : ""),
        Attr("disabled", () => value() is null ? "" : null));

    public Node Build(string slot, Content[] attributes)
    {
        var field = Field;
        var disabled = Disabled;
        var popover = new Popover
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new PopoverTrigger
                {
                    Attributes =
                    [
                        Attr("data-slot", slot),
                        field is null ? Spread() : Spread(FieldAttributes(field)),
                        // Not a plain button: a label would replace the date that it says, and this has it as its value.
                        Attr("role", "combobox"),
                        On("keydown", e => open.Value |= e.Key == "ArrowDown", ListenerFlags.PreventDefaultKeys, "ArrowDown"),
                        Attr("disabled", () => disabled.Value ? "" : null),
                        Class(
                            "min-w-56 justify-start font-normal " +
                            "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40"),
                        .. attributes,
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new Icon { Of = Lucide.Calendar, Attributes = [Class("size-4 text-muted-foreground")] },
                        Span(
                            Class(() => Text() is null ? "truncate text-muted-foreground" : "truncate"),
                            Html.Text(() => Text() ?? Placeholder)),
                    }),
                },
                new PopoverContent
                {
                    Align = "start",
                    Dir = Dir,
                    AutoFocus = false,
                    Attributes = [Attr("aria-label", Placeholder), Class("w-auto p-0!")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        grid.Build("calendar", Array.Empty<Content>()),
                        Clear is { } clear ? ClearButton(clear) : Spread(),
                    }),
                },
                Inputs,
            }),
        }.Render();

        var wasOpen = false;
        _ = new Effect(() =>
        {
            if (open.Value)
            {
                wasOpen = true;
                // After the panel is shown: what is hidden can't take focus.
                OnMount(grid.Focus);
            }
            else if (wasOpen)
            {
                wasOpen = false;
                field?.MarkTouched();
                Closed?.Invoke();
            }
        });
        return popover;
    }

    private Element ClearButton(Action clear) => Div(
        Class("border-t p-2"),
        new Button
        {
            Variant = "ghost",
            Size = "sm",
            Attributes =
            [
                Class("w-full"),
                Attr("disabled", () => Text() is null ? "" : null),
                OnClick(() =>
                {
                    // First, so that focus goes back before the button is disabled.
                    open.Value = false;
                    clear();
                }),
            ],
            ChildContent = new Slot(language.Clear),
        });
}
