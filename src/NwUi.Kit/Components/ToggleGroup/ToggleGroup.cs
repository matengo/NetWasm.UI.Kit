using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// <see cref="ToggleGroupItem"/>s of which one, or several, are on. Name it with <c>aria-label</c>. Tab goes to the group
/// and the arrow keys move inside it.
/// </summary>
/// <remarks>
/// One item is on at a time: <see cref="Value"/> (<c>@bind-Value</c>) or <see cref="DefaultValue"/>. With
/// <see cref="Multiple"/>, any number: <see cref="Values"/> or <see cref="DefaultValues"/>.
/// </remarks>
public sealed class ToggleGroup : Component
{
    /// <summary>The item that is on (<c>@bind-Value</c>); null when none is.</summary>
    public Signal<string?>? Value { get; set; }

    /// <summary>The item that is on at first, when <see cref="Value"/> is not set.</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Called with the item that is on, or null, when the user changes it.</summary>
    public Action<string?>? OnValueChange { get; set; }

    /// <summary>Lets several items be on at once.</summary>
    public bool Multiple { get; set; }

    /// <summary>With <see cref="Multiple"/>: the items that are on (<c>@bind-Values</c>).</summary>
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    /// <summary>With <see cref="Multiple"/>: the items that are on at first, when <see cref="Values"/> is not set.</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>With <see cref="Multiple"/>: called with the items that are on when the user changes them.</summary>
    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    /// <summary>Keeps the last item that is on from being turned off, for a choice that always has a value.</summary>
    public bool Required { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary><c>default</c> or <c>outline</c>.</summary>
    public string Variant { get; set; } = "default";

    /// <summary><c>default</c>, <c>sm</c> or <c>lg</c>.</summary>
    public string Size { get; set; } = "default";

    /// <summary>The reading direction for the arrow keys; null follows the nearest <see cref="DirectionProvider"/>.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var value = Value ?? new Signal<string?>(DefaultValue);
        var values = Values ?? new Signal<IReadOnlyList<string>>(DefaultValues ?? Array.Empty<string>());
        var multiple = Multiple;
        var disabled = Disabled;
        Provide(ToggleGroupState.Context, new ToggleGroupState(
            item => multiple ? Contains(values.Value, item) : value.Value == item,
            item =>
            {
                if (multiple)
                {
                    ToggleOneOfMany(item, values);
                }
                else
                {
                    ToggleOne(item, value);
                }
            },
            () => disabled.Value,
            ToggleStyles.Classes(Variant, Size) + (Variant == "outline" ? " not-first:border-s-0" : ""),
            Direction.Resolve(Dir)));
        return Div(
            Attr("data-slot", "toggle-group"),
            Attr("role", "group"),
            Splat(Attributes, "flex w-fit items-center rounded-md"),
            ChildContent is null ? Spread() : ChildContent);
    }

    private void ToggleOne(string item, Signal<string?> value)
    {
        var isOn = value.Peek() == item;
        if (isOn && Required)
        {
            return;
        }

        value.Value = isOn ? null : item;
        OnValueChange?.Invoke(value.Peek());
    }

    private void ToggleOneOfMany(string item, Signal<IReadOnlyList<string>> values)
    {
        var next = new List<string>(values.Peek());
        if (!next.Remove(item))
        {
            next.Add(item);
        }
        else if (Required && next.Count == 0)
        {
            return;
        }

        values.Value = next;
        OnValuesChange?.Invoke(next);
    }

    private static bool Contains(IReadOnlyList<string> values, string value)
    {
        foreach (var v in values)
        {
            if (v == value)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>One of the buttons. With only an icon in it, name it with <c>aria-label</c>.</summary>
public sealed class ToggleGroupItem : Component
{
    /// <summary>The value the group has when this item is on.</summary>
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(ToggleGroupState.Context);
        var value = Value;
        var disabled = Disabled;
        Func<bool> isDisabled = () => group.IsDisabled() || disabled.Value;
        var stop = new ToggleGroupStop(value, isDisabled);
        var item = Html.Button(
            Type("button"),
            Attr("data-slot", "toggle-group-item"),
            Attr("aria-pressed", () => group.IsOn(value) ? "true" : "false"),
            Attr("data-state", () => group.IsOn(value) ? "on" : "off"),
            Attr("tabindex", () => group.TabStop() == stop ? "0" : "-1"),
            Attr("disabled", () => isDisabled() ? "" : null),
            OnClick(() => group.Toggle(value)),
            On("focus", () => group.Current.Value = stop),
            On("keydown", e => group.Move(stop, e.Key), ListenerFlags.PreventDefaultKeys, "ArrowLeft ArrowRight Home End"),
            Splat(Attributes, group.Classes + " rounded-none first:rounded-s-md last:rounded-e-md focus-visible:z-10"),
            ChildContent is null ? Spread() : ChildContent);
        stop.Element = item;
        group.Add(stop);
        OnCleanup(() => group.Remove(stop));
        return item;
    }
}

internal sealed class ToggleGroupStop(string value, Func<bool> isDisabled)
{
    public string Value => value;

    public Func<bool> IsDisabled => isDisabled;

    public Element? Element { get; set; }
}

internal sealed class ToggleGroupState(Func<string, bool> isOn, Action<string> toggle, Func<bool> isDisabled, string classes, Prop<string?> dir)
{
    public static readonly Context<ToggleGroupState> Context = new("NwUi.Kit.ToggleGroup");

    private readonly Signal<IReadOnlyList<ToggleGroupStop>> stops = new(Array.Empty<ToggleGroupStop>());

    public Func<string, bool> IsOn => isOn;

    public Action<string> Toggle => toggle;

    public Func<bool> IsDisabled => isDisabled;

    public string Classes => classes;

    /// <summary>The item that had focus last.</summary>
    public Signal<ToggleGroupStop?> Current { get; } = new(null);

    public void Add(ToggleGroupStop stop) => stops.Value = new List<ToggleGroupStop>(stops.Peek()) { stop };

    public void Remove(ToggleGroupStop stop)
    {
        var rest = new List<ToggleGroupStop>(stops.Peek());
        rest.Remove(stop);
        stops.Value = rest;
    }

    /// <summary>The item that Tab goes to: the one that had focus last, else the first that is on, else the first.</summary>
    public ToggleGroupStop? TabStop()
    {
        ToggleGroupStop? first = null;
        ToggleGroupStop? on = null;
        foreach (var stop in stops.Value)
        {
            if (stop.IsDisabled())
            {
                continue;
            }

            if (stop == Current.Value)
            {
                return stop;
            }

            first ??= stop;
            on ??= isOn(stop.Value) ? stop : null;
        }

        return on ?? first;
    }

    public void Move(ToggleGroupStop from, string? key)
    {
        var all = stops.Peek();
        var index = 0;
        while (index < all.Count && all[index] != from)
        {
            index++;
        }

        var next = P.RovingFocus.Move(key, index, all.Count, vertical: false, rtl: dir.Value == "rtl", isDisabled: i => all[i].IsDisabled());
        if (next >= 0)
        {
            all[next].Element?.Focus();
        }
    }
}
