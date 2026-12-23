using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

// The Kit's look for the NetWasm.UI.Primitives tabs. Behaviour (roving focus, arrow keys, ARIA, data-state)
// comes from the primitives; these only add classes. Written in C#: a .nwui tag cannot name the primitive
// Tabs, whose name these share.

/// <summary>
/// A set of tabs. Compose it from <see cref="TabsList"/>, <see cref="TabsTrigger"/> and <see cref="TabsContent"/>.
/// Controlled with <see cref="Value"/> (<c>@bind-Value</c>) or uncontrolled from <see cref="DefaultValue"/>.
/// </summary>
public sealed class Tabs : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    /// <summary>Lays the tab list out vertically; arrow up/down move between tabs.</summary>
    public bool Vertical { get; set; }

    /// <summary>
    /// The reading direction, <c>"ltr"</c> or <c>"rtl"</c>: in a right-to-left tab list ArrowLeft moves to the next tab.
    /// Null (the default) follows the nearest <see cref="DirectionProvider"/>.
    /// </summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Tabs
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Vertical = Vertical,
        Dir = Direction.Resolve(Dir),
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tabs"), Class("flex gap-2 data-[orientation=horizontal]:flex-col"), .. Attributes],
    }.Render();
}

/// <summary>The row of <see cref="TabsTrigger"/>s.</summary>
public sealed class TabsList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.TabList
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "tabs-list"),
            Class("inline-flex h-9 w-fit items-center justify-center rounded-lg bg-muted p-[3px] text-muted-foreground aria-[orientation=vertical]:h-auto aria-[orientation=vertical]:flex-col aria-[orientation=vertical]:items-stretch"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>A tab. <see cref="Value"/> matches the <see cref="TabsContent"/> it shows.</summary>
public sealed class TabsTrigger : Component
{
    public string Value { get; set; } = "";

    /// <summary>Disables the tab: it cannot be selected and the arrow keys skip it.</summary>
    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Tab
    {
        Value = Value,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "tabs-trigger"),
            Class(
                "inline-flex h-[calc(100%-1px)] flex-1 items-center justify-center gap-1.5 whitespace-nowrap rounded-md border border-transparent px-2 py-1 text-sm font-medium text-foreground transition-[color,box-shadow] dark:text-muted-foreground " +
                "data-[state=active]:bg-background data-[state=active]:shadow-sm dark:data-[state=active]:border-input dark:data-[state=active]:bg-input/30 dark:data-[state=active]:text-foreground " +
                "focus-visible:border-ring focus-visible:outline-1 focus-visible:outline-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
                "disabled:pointer-events-none disabled:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>The content for the <see cref="TabsTrigger"/> with the same <see cref="Value"/>.</summary>
public sealed class TabsContent : Component
{
    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.TabPanel
    {
        Value = Value,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "tabs-content"),
            Class("flex-1 rounded-md outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"),
            .. Attributes,
        ],
    }.Render();
}
