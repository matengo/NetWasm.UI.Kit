using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A menu of actions behind a button. Compose it from <see cref="DropdownMenuTrigger"/> and
/// <see cref="DropdownMenuContent"/> with items, checkbox items, radio items, labels and separators.
/// </summary>
/// <remarks>
/// Behaviour comes from the NetWasm.UI.Primitives menu: arrow keys, Home, End, typeahead, Escape and focus back to the
/// trigger. Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled from <see cref="DefaultOpen"/>.
/// Submenus are not supported yet.
/// </remarks>
public sealed class DropdownMenu : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Menu
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dropdown-menu"), .. Attributes],
    }.Render();
}

/// <summary>The button that opens the menu. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class DropdownMenuTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dropdown-menu-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The menu itself, named by its trigger.</summary>
public sealed class DropdownMenuContent : Component
{
    /// <summary>The side of the trigger: <c>bottom</c> (default), <c>top</c>, <c>left</c> or <c>right</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "bottom";

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "start";

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the menu is built.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        CollisionPadding = 8,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "dropdown-menu-content"),
            Class(
                "max-h-[var(--nwui-available-height)] min-w-32 overflow-x-hidden overflow-y-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md outline-hidden " +
                "not-open:hidden opacity-0 transition-[opacity,translate] duration-150 open:opacity-100 starting:open:opacity-0 " +
                "data-[side=bottom]:starting:open:-translate-y-1 data-[side=top]:starting:open:translate-y-1 motion-reduce:transition-none"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>An action. <see cref="OnSelect"/> runs on click, Enter and Space, and then the menu closes.</summary>
public sealed class DropdownMenuItem : Component
{
    /// <summary><c>default</c> or <c>destructive</c>.</summary>
    public string Variant { get; set; } = "default";

    /// <summary>Indents the item so it lines up with checkbox and radio items.</summary>
    public bool Inset { get; set; }

    /// <summary>The action. Set <c>KeepOpen</c> on the argument to leave the menu open.</summary>
    public Action<P.MenuSelectEventArgs>? OnSelect { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary>The item's text for typeahead. Without it, typing a letter skips the item.</summary>
    public string? TextValue { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuItem
    {
        OnSelect = OnSelect,
        Disabled = Disabled,
        TextValue = TextValue,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "dropdown-menu-item"),
            Attr("data-variant", Variant),
            Inset ? Attr("data-inset", "") : Spread(),
            Class(
                DropdownMenuStyles.Item + " px-2 data-[inset]:ps-8 " +
                "data-[variant=destructive]:text-destructive data-[variant=destructive]:data-[highlighted]:bg-destructive/10 data-[variant=destructive]:data-[highlighted]:text-destructive dark:data-[variant=destructive]:data-[highlighted]:bg-destructive/20"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>An item that is on or off. Controlled with <see cref="Checked"/> (<c>@bind-Checked</c>) or uncontrolled.</summary>
public sealed class DropdownMenuCheckboxItem : Component
{
    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    /// <summary>Runs when the item is picked. Set <c>KeepOpen</c> on the argument to leave the menu open.</summary>
    public Action<P.MenuSelectEventArgs>? OnSelect { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public string? TextValue { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        return new P.MenuCheckboxItem
        {
            Checked = Checked,
            DefaultChecked = DefaultChecked,
            OnCheckedChange = OnCheckedChange,
            OnSelect = OnSelect,
            Disabled = Disabled,
            TextValue = TextValue,
            ChildContent = new Slot(() => new Content[]
            {
                DropdownMenuStyles.Indicator(SvgEl("svg",
                    Attr("viewBox", "0 0 24 24"),
                    Attr("fill", "none"),
                    Attr("stroke", "currentColor"),
                    Attr("stroke-width", "2"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-linejoin", "round"),
                    SvgEl("path", Attr("d", "M20 6 9 17l-5-5")))),
                content is null ? Spread() : content,
            }),
            Attributes = [Attr("data-slot", "dropdown-menu-checkbox-item"), Class(DropdownMenuStyles.Item + " ps-8 pe-2"), .. Attributes],
        }.Render();
    }
}

/// <summary>A set of <see cref="DropdownMenuRadioItem"/>s of which one is picked.</summary>
public sealed class DropdownMenuRadioGroup : Component
{
    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Action<string>? OnValueChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuRadioGroup
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dropdown-menu-radio-group"), .. Attributes],
    }.Render();
}

/// <summary>One choice in a <see cref="DropdownMenuRadioGroup"/>.</summary>
public sealed class DropdownMenuRadioItem : Component
{
    public string Value { get; set; } = "";

    /// <summary>Runs when the item is picked. Set <c>KeepOpen</c> on the argument to leave the menu open.</summary>
    public Action<P.MenuSelectEventArgs>? OnSelect { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public string? TextValue { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        return new P.MenuRadioItem
        {
            Value = Value,
            OnSelect = OnSelect,
            Disabled = Disabled,
            TextValue = TextValue,
            ChildContent = new Slot(() => new Content[]
            {
                DropdownMenuStyles.Indicator(Span(Class("size-2 rounded-full bg-current"))),
                content is null ? Spread() : content,
            }),
            Attributes = [Attr("data-slot", "dropdown-menu-radio-item"), Class(DropdownMenuStyles.Item + " ps-8 pe-2"), .. Attributes],
        }.Render();
    }
}

/// <summary>A heading in the menu; the keys skip it.</summary>
public sealed class DropdownMenuLabel : Component
{
    /// <summary>Indents the label so it lines up with checkbox and radio items.</summary>
    public bool Inset { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuLabel
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "dropdown-menu-label"),
            Inset ? Attr("data-inset", "") : Spread(),
            Class("px-2 py-1.5 text-sm font-medium data-[inset]:ps-8"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>Groups items that belong together; name it with <c>aria-label</c>.</summary>
public sealed class DropdownMenuGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.MenuGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dropdown-menu-group"), .. Attributes],
    }.Render();
}

/// <summary>A line between groups.</summary>
public sealed class DropdownMenuSeparator : Component
{
    protected override Node Build() => new P.MenuSeparator
    {
        Attributes = [Attr("data-slot", "dropdown-menu-separator"), Class("-mx-1 my-1 h-px bg-border"), .. Attributes],
    }.Render();
}

/// <summary>A keyboard shortcut at the end of an item. It is only a hint: the app handles the keys.</summary>
public sealed class DropdownMenuShortcut : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "dropdown-menu-shortcut"),
        Attr("aria-hidden", "true"),
        Splat(Attributes, "ms-auto ps-4 text-xs tracking-widest text-muted-foreground in-data-[highlighted]:text-accent-foreground"),
        ChildContent is null ? Spread() : ChildContent);
}

internal static class DropdownMenuStyles
{
    public const string Item =
        "relative flex cursor-default items-center gap-2 rounded-sm py-1.5 text-sm outline-hidden select-none " +
        "data-[highlighted]:bg-accent data-[highlighted]:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4";

    public static Content Indicator(Content icon) => Span(
        Class("pointer-events-none absolute start-2 flex size-3.5 items-center justify-center"),
        new P.MenuItemIndicator { ChildContent = new Slot(() => icon) });
}
