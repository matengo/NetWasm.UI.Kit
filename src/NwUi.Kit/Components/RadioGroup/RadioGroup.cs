using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A set of <see cref="RadioGroupItem"/>s of which one is picked. Name it with <c>aria-label</c> or <c>aria-labelledby</c>.
/// </summary>
/// <remarks>
/// The items are native radio buttons with a shared name, so the arrow keys, forms and labels work as usual.
/// Controlled with <see cref="Value"/> (<c>@bind-Value</c>) or uncontrolled from <see cref="DefaultValue"/>.
/// </remarks>
public sealed class RadioGroup : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    /// <summary>The name to post the value under in a form. Generated when it is not set.</summary>
    public string? Name { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var disabled = Disabled;
        Provide(RadioGroupState.Context, new RadioGroupState(
            Name ?? UseId("radio-group"),
            Value ?? new Signal<string>(DefaultValue),
            () => disabled.Value,
            OnValueChange));
        return Div(
            Attr("role", "radiogroup"),
            Attr("data-slot", "radio-group"),
            Splat(Attributes, "grid gap-3"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// One radio button. Attributes on the tag (<c>id</c>, <c>aria-*</c>, …) land on the input, so point a
/// <c>&lt;Label for&gt;</c> at its <c>id</c>.
/// </summary>
public sealed class RadioGroupItem : Component
{
    public const string Classes =
        "peer size-4 shrink-0 appearance-none rounded-full border border-input shadow-xs outline-none transition-[color,box-shadow] dark:bg-input/30 " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; } = false;

    protected override Node Build()
    {
        var group = Use(RadioGroupState.Context);
        var value = Value;
        var disabled = Disabled;
        Func<string?> dataState = () => group.Value.Value == value ? "checked" : "unchecked";

        return Span(
            Attr("data-slot", "radio-group-item"),
            Attr("data-state", dataState),
            Class("relative inline-flex size-4 shrink-0 items-center justify-center"),
            Html.Input(
                Type("radio"),
                Attr("name", group.Name),
                Attr("value", value),
                Attr("data-state", dataState),
                Attr("disabled", () => group.Disabled() || disabled.Value ? "" : null),
                Html.Checked(() => group.Value.Value == value),
                OnChange(e =>
                {
                    if (e.Checked)
                    {
                        group.Select(value);
                    }
                }),
                Class(Classes),
                Splat(Attributes, Classes)),
            Span(
                Attr("aria-hidden", "true"),
                Class("pointer-events-none absolute size-2 rounded-full bg-primary opacity-0 peer-checked:opacity-100")));
    }
}

internal sealed class RadioGroupState
{
    public static readonly Context<RadioGroupState> Context = new("NwUi.Kit.RadioGroup");

    private readonly Action<string>? onValueChange;

    public RadioGroupState(string name, Signal<string> value, Func<bool> disabled, Action<string>? onValueChange)
    {
        Name = name;
        Value = value;
        Disabled = disabled;
        this.onValueChange = onValueChange;
    }

    public string Name { get; }

    public Signal<string> Value { get; }

    public Func<bool> Disabled { get; }

    public void Select(string value)
    {
        if (Value.Peek() != value)
        {
            Value.Value = value;
            onValueChange?.Invoke(value);
        }
    }
}
