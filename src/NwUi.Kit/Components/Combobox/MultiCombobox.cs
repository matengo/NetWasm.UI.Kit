using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A <see cref="Combobox"/> for several values, shown as chips in the box. Compose it from
/// <see cref="MultiComboboxChips"/> with a <see cref="MultiComboboxChip"/> per value and a
/// <see cref="MultiComboboxInput"/>, and <see cref="MultiComboboxContent"/> with <see cref="MultiComboboxItem"/>s.
/// </summary>
/// <remarks>Picking an item toggles it and keeps the list open.</remarks>
public sealed class MultiCombobox : Component
{
    /// <summary>The picked values, in the order they were picked.</summary>
    public Signal<IReadOnlyList<string>>? Values { get; set; }

    /// <summary>The values picked to start with, when <see cref="Values"/> is not set.</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Called with the new values when the user picks or removes one.</summary>
    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    /// <summary>What to filter the items by: the typed text.</summary>
    public Signal<string>? Query { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public bool Required { get; set; }

    /// <summary>The name to post the values under in a form, once for each.</summary>
    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiCombobox
    {
        Values = Values,
        DefaultValues = DefaultValues,
        OnValuesChange = OnValuesChange,
        Query = Query,
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Disabled = Disabled,
        Required = Required,
        Name = Name,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox"), .. Attributes],
    }.Render();
}

/// <summary>The label of the input and the list. Without one, give both the input and the content an <c>aria-label</c>.</summary>
public sealed class MultiComboboxLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox-label"), Class(ComboboxStyles.Label), .. Attributes],
    }.Render();
}

/// <summary>The box around the chips and the input. It fills its container and grows with the chips.</summary>
public sealed class MultiComboboxChips : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxChips
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "multi-combobox-chips"),
            Class(
                "flex min-h-9 w-full flex-wrap items-center gap-1 rounded-md border border-input bg-transparent px-1.5 py-1 text-sm shadow-xs transition-[color,box-shadow] dark:bg-input/30 " +
                "focus-within:border-ring focus-within:ring-[3px] focus-within:ring-ring/50 " +
                "has-[input:disabled]:cursor-not-allowed has-[input:disabled]:opacity-50"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>A picked value. In a <c>@foreach</c>, give it a <c>@key</c>.</summary>
public sealed class MultiComboboxChip : Component
{
    /// <summary>The value the chip stands for.</summary>
    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxChip
    {
        Value = Value,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "multi-combobox-chip"),
            Class("inline-flex h-6 items-center gap-1 rounded-sm bg-secondary ps-2 pe-1 text-xs font-medium whitespace-nowrap text-secondary-foreground outline-none focus:ring-2 focus:ring-ring focus-within:ring-2 focus-within:ring-ring"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>The button in a chip that removes it. Shows a cross, and needs an <c>aria-label</c> such as "Remove Rust".</summary>
public sealed class MultiComboboxChipRemove : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxChipRemove
    {
        ChildContent = ChildContent ?? new Slot(() => new Icon { Of = Lucide.X, Attributes = [Class("size-3")] }),
        Attributes =
        [
            Attr("data-slot", "multi-combobox-chip-remove"),
            Class("inline-flex size-4 items-center justify-center rounded-sm text-muted-foreground outline-none hover:text-foreground focus-visible:text-foreground"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>The text input, after the chips. Attributes on the tag land on the <c>&lt;input&gt;</c>.</summary>
public sealed class MultiComboboxInput : Component
{
    protected override Node Build() => new P.MultiComboboxInput
    {
        Attributes =
        [
            Attr("data-slot", "multi-combobox-input"),
            Class("h-6 min-w-24 flex-1 bg-transparent px-1.5 text-base outline-none placeholder:text-muted-foreground md:text-sm"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>The list of suggestions. As wide as the box, and it scrolls when there is no room.</summary>
public sealed class MultiComboboxContent : Component
{
    /// <summary>The side of the input: <c>bottom</c> (default) or <c>top</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "bottom";

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "start";

    public double SideOffset { get; set; } = 4;

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the list is built.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        CollisionPadding = 8,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox-content"), Class(ComboboxStyles.Content), .. Attributes],
    }.Render();
}

/// <summary>A suggestion, with a check mark while it is picked. In a <c>@foreach</c>, give it a <c>@key</c>.</summary>
public sealed class MultiComboboxItem : Component
{
    public string Value { get; set; } = "";

    public string? TextValue { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        var text = TextValue ?? Value;
        return new P.MultiComboboxItem
        {
            Value = Value,
            TextValue = text,
            Disabled = Disabled,
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Text(text) : content,
                new Icon { Of = Lucide.Check, Attributes = [Class(ComboboxStyles.Check)] },
            }),
            Attributes = [Attr("data-slot", "multi-combobox-item"), Class(ComboboxStyles.Item), .. Attributes],
        }.Render();
    }
}

/// <summary>Groups suggestions, named by the <see cref="MultiComboboxGroupLabel"/> in it.</summary>
public sealed class MultiComboboxGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox-group"), .. Attributes],
    }.Render();
}

/// <summary>The heading of a <see cref="MultiComboboxGroup"/>.</summary>
public sealed class MultiComboboxGroupLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxGroupLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox-group-label"), Class(ComboboxStyles.GroupLabel), .. Attributes],
    }.Render();
}

/// <summary>Shown when there are no items.</summary>
public sealed class MultiComboboxEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MultiComboboxEmpty
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "multi-combobox-empty"), Class(ComboboxStyles.Empty), .. Attributes],
    }.Render();
}
