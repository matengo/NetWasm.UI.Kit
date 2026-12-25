using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A list of commands with a search box. Compose it from <see cref="CommandInput"/> and <see cref="CommandList"/> with
/// <see cref="CommandItem"/>s, or put it in a <see cref="CommandDialog"/> for a command palette.
/// </summary>
/// <remarks>
/// It filters its items by the search text itself. Behaviour comes from the NetWasm.UI.Primitives command: focus stays in
/// the input while the arrow keys, Home, End and Enter work on the list.
/// </remarks>
public sealed class Command : Component
{
    /// <summary>The search text.</summary>
    public Signal<string>? Search { get; set; }

    /// <summary>Hide the items that do not match. Turn it off to filter them yourself, for example on a server.</summary>
    public bool ShouldFilter { get; set; } = true;

    /// <summary>The accessible name of the search box and the list.</summary>
    public string? Label { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Command
    {
        Search = Search,
        ShouldFilter = ShouldFilter,
        Label = Label,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command"),
            Class("flex w-full flex-col overflow-hidden rounded-md bg-popover text-popover-foreground"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>
/// A <see cref="Command"/> in a dialog: a command palette. Open it from a button or a keyboard shortcut of your own, and
/// close it in <see cref="CommandItem.OnSelect"/>.
/// </summary>
public sealed class CommandDialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>The search text.</summary>
    public Signal<string>? Search { get; set; }

    /// <summary>Hide the items that do not match. Turn it off to filter them yourself, for example on a server.</summary>
    public bool ShouldFilter { get; set; } = true;

    /// <summary>The accessible name of the dialog, the search box and the list.</summary>
    public string Label { get; set; } = "Commands";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.CommandDialog
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Search = Search,
        ShouldFilter = ShouldFilter,
        Label = Label,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-dialog"),
            Class(
                "mx-auto mt-[15vh] mb-auto w-full max-w-[calc(100%-2rem)] overflow-hidden rounded-lg border bg-popover text-popover-foreground shadow-lg outline-hidden sm:max-w-lg " +
                "scale-95 opacity-0 transition-[opacity,scale,display,overlay] transition-discrete duration-150 open:scale-100 open:opacity-100 starting:open:scale-95 starting:open:opacity-0 " +
                "backdrop:bg-black/50 backdrop:opacity-0 backdrop:transition-[opacity,display,overlay] backdrop:transition-discrete backdrop:duration-150 open:backdrop:opacity-100 starting:open:backdrop:opacity-0 " +
                "motion-reduce:transition-none motion-reduce:backdrop:transition-none"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>The search box. Attributes on the tag (placeholder, …) land on the <c>&lt;input&gt;</c>.</summary>
public sealed class CommandInput : Component
{
    protected override Node Build() => Div(
        Attr("data-slot", "command-search"),
        Class("flex h-11 shrink-0 items-center gap-2 border-b px-3"),
        new Icon { Of = Lucide.Search, Attributes = [Class("size-4 shrink-0 opacity-50")] },
        new P.CommandInput
        {
            Attributes =
            [
                Attr("data-slot", "command-input"),
                Class("h-10 w-full min-w-0 bg-transparent text-base outline-hidden placeholder:text-muted-foreground disabled:cursor-not-allowed disabled:opacity-50 md:text-sm"),
                .. Attributes,
            ],
        });
}

/// <summary>The items. It scrolls when they do not fit.</summary>
public sealed class CommandList : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.CommandList
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "command-list"), Class("max-h-80 scroll-py-1 overflow-x-hidden overflow-y-auto p-1"), .. Attributes],
    }.Render();
}

/// <summary>A command.</summary>
public sealed class CommandItem : Component
{
    /// <summary>The name passed to <see cref="OnSelect"/>, which the search looks in. Shown when the item has no content.</summary>
    public string Value { get; set; } = "";

    /// <summary>More words the search finds the item by.</summary>
    public IReadOnlyList<string>? Keywords { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary>Called with <see cref="Value"/> when the user clicks the item or presses Enter on it.</summary>
    public Action<string>? OnSelect { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var text = Value;
        return new P.CommandItem
        {
            Value = Value,
            Keywords = Keywords,
            Disabled = Disabled,
            OnSelect = OnSelect,
            ChildContent = ChildContent ?? new Slot(() => Text(text)),
            Attributes =
            [
                Attr("data-slot", "command-item"),
                Class(
                    "relative flex cursor-default items-center gap-2 rounded-sm px-2 py-1.5 text-sm outline-hidden select-none " +
                    "data-[highlighted]:bg-accent data-[highlighted]:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50 " +
                    "[&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg]:text-muted-foreground [&_svg:not([class*='size-'])]:size-4"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>Groups items under a heading. It is hidden while none of its items match.</summary>
public sealed class CommandGroup : Component
{
    /// <summary>The heading.</summary>
    public string? Heading { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.CommandGroup
    {
        Heading = Heading,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "command-group"),
            // The heading is the primitive's own element, so it is styled from here.
            Class("py-1 *:aria-hidden:px-2 *:aria-hidden:py-1.5 *:aria-hidden:text-xs *:aria-hidden:font-medium *:aria-hidden:text-muted-foreground"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>A line between groups, hidden while the user searches.</summary>
public sealed class CommandSeparator : Component
{
    /// <summary>Show the line during a search too.</summary>
    public bool AlwaysRender { get; set; }

    protected override Node Build() => new P.CommandSeparator
    {
        AlwaysRender = AlwaysRender,
        // A listbox may only hold options and groups, so the line is for the eye only.
        Attributes = [Attr("data-slot", "command-separator"), Attr("aria-hidden", "true"), Class("-mx-1 h-px bg-border"), .. Attributes],
    }.Render();
}

/// <summary>Shown when no item matches.</summary>
public sealed class CommandEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.CommandEmpty
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "command-empty"), Class("py-6 text-center text-sm text-muted-foreground"), .. Attributes],
    }.Render();
}

/// <summary>A keyboard shortcut at the end of an item. It only shows it: the app handles the keys.</summary>
public sealed class CommandShortcut : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "command-shortcut"),
        Splat(Attributes, "ms-auto text-xs tracking-widest text-muted-foreground"),
        ChildContent is null ? Spread() : ChildContent);
}
