using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// Picks one value from a list. Compose it from <see cref="SelectTrigger"/> with a <see cref="SelectValue"/>, and
/// <see cref="SelectContent"/> with <see cref="SelectItem"/>s.
/// </summary>
/// <remarks>
/// Behaviour comes from the NetWasm.UI.Primitives select: arrow keys, Home, End, typeahead, Escape, and a hidden input
/// when <see cref="Name"/> is set, so it posts with a form. Controlled with <see cref="Value"/> (<c>@bind-Value</c>) or
/// uncontrolled from <see cref="DefaultValue"/>.
/// </remarks>
public sealed class Select : Component
{
    /// <summary>The selected value; null when nothing is selected.</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string>? OnValueChange { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public bool Required { get; set; }

    /// <summary>The name to post the value under in a form.</summary>
    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Select
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Disabled = Disabled,
        Required = Required,
        Name = Name,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "select"), .. Attributes],
    }.Render();
}

/// <summary>
/// The box that shows the value and opens the list. Name it with <c>aria-label</c>, or with an <c>id</c> and a
/// <c>&lt;Label for&gt;</c>; with your own <c>id</c>, give the <see cref="SelectContent"/> an <c>aria-label</c> too.
/// </summary>
public sealed class SelectTrigger : Component
{
    /// <summary><c>default</c> or <c>sm</c>.</summary>
    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        return new P.SelectTrigger
        {
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Spread() : content,
                SvgEl("svg",
                    Attr("viewBox", "0 0 24 24"),
                    Attr("fill", "none"),
                    Attr("stroke", "currentColor"),
                    Attr("stroke-width", "2"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-linejoin", "round"),
                    Attr("aria-hidden", "true"),
                    Class("size-4 opacity-50"),
                    SvgEl("path", Attr("d", "m6 9 6 6 6-6"))),
            }),
            Attributes =
            [
                Attr("data-slot", "select-trigger"),
                Attr("data-size", Size),
                Class(
                    "flex w-fit items-center justify-between gap-2 rounded-md border border-input bg-transparent px-3 text-sm whitespace-nowrap shadow-xs outline-none transition-[color,box-shadow] " +
                    "data-[size=default]:h-9 data-[size=sm]:h-8 data-[placeholder]:text-muted-foreground dark:bg-input/30 dark:hover:bg-input/50 " +
                    "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
                    "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
                    "disabled:cursor-not-allowed disabled:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>The selected option's text, or <see cref="Placeholder"/> while nothing is selected.</summary>
public sealed class SelectValue : Component
{
    public string? Placeholder { get; set; }

    protected override Node Build() => new P.SelectValue
    {
        Placeholder = Placeholder,
        Attributes = [Attr("data-slot", "select-value"), Class("truncate"), .. Attributes],
    }.Render();
}

/// <summary>The list of options. At least as wide as the trigger, and it scrolls when there is no room.</summary>
public sealed class SelectContent : Component
{
    /// <summary>The side of the trigger: <c>bottom</c> (default) or <c>top</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "bottom";

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "start";

    public double SideOffset { get; set; } = 4;

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the list is built.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.SelectContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        CollisionPadding = 8,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "select-content"),
            Class(
                "max-h-[min(24rem,var(--nwui-available-height))] min-w-[max(8rem,var(--nwui-anchor-width))] overflow-x-hidden overflow-y-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md outline-hidden " +
                "not-open:hidden opacity-0 transition-[opacity,translate] duration-150 open:opacity-100 starting:open:opacity-0 " +
                "data-[side=bottom]:starting:open:-translate-y-1 data-[side=top]:starting:open:translate-y-1 motion-reduce:transition-none"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>
/// An option. The trigger and typeahead use <see cref="TextValue"/>, or <see cref="Value"/> without one, so set it when
/// the text on screen differs from the value.
/// </summary>
public sealed class SelectItem : Component
{
    public string Value { get; set; } = "";

    public string? TextValue { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        var text = TextValue ?? Value;
        return new P.SelectItem
        {
            Value = Value,
            TextValue = TextValue,
            Disabled = Disabled,
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Text(text) : content,
                SvgEl("svg",
                    Attr("viewBox", "0 0 24 24"),
                    Attr("fill", "none"),
                    Attr("stroke", "currentColor"),
                    Attr("stroke-width", "2"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-linejoin", "round"),
                    Attr("aria-hidden", "true"),
                    Class("absolute end-2 size-4 opacity-0 group-data-[state=checked]/select-item:opacity-100"),
                    SvgEl("path", Attr("d", "M20 6 9 17l-5-5"))),
            }),
            Attributes =
            [
                Attr("data-slot", "select-item"),
                Class(
                    "group/select-item relative flex w-full cursor-default items-center gap-2 rounded-sm py-1.5 ps-2 pe-8 text-sm outline-hidden select-none " +
                    "data-[highlighted]:bg-accent data-[highlighted]:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50 " +
                    "[&_svg]:pointer-events-none [&_svg]:shrink-0"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>Groups options, named by the <see cref="SelectLabel"/> in it.</summary>
public sealed class SelectGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.SelectGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "select-group"), .. Attributes],
    }.Render();
}

/// <summary>The heading of a <see cref="SelectGroup"/>.</summary>
public sealed class SelectLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.SelectLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "select-label"), Class("px-2 py-1.5 text-xs text-muted-foreground"), .. Attributes],
    }.Render();
}

/// <summary>A line between groups.</summary>
public sealed class SelectSeparator : Component
{
    protected override Node Build() => new P.SelectSeparator
    {
        Attributes = [Attr("data-slot", "select-separator"), Class("pointer-events-none -mx-1 my-1 h-px bg-border"), .. Attributes],
    }.Render();
}
