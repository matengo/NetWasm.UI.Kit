using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A non-modal panel anchored to its trigger, for rich content such as a small form. Compose it from
/// <see cref="PopoverTrigger"/>, <see cref="PopoverContent"/> and <see cref="PopoverClose"/>.
/// </summary>
/// <remarks>
/// Behaviour comes from the NetWasm.UI.Primitives popover: top layer, Escape and click outside, focus in and back,
/// collision handling. Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled from <see cref="DefaultOpen"/>.
/// </remarks>
public sealed class Popover : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Popover
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "popover"), .. Attributes],
    }.Render();
}

/// <summary>The button that opens the popover. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class PopoverTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.PopoverTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "popover-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The panel. Give it an accessible name with <c>aria-label</c> or <c>aria-labelledby</c>.</summary>
public sealed class PopoverContent : Component
{
    /// <summary>The side of the trigger: <c>bottom</c> (default), <c>top</c>, <c>left</c> or <c>right</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "bottom";

    /// <summary><c>start</c>, <c>center</c> (default) or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "center";

    public double SideOffset { get; set; } = 4;

    public double AlignOffset { get; set; }

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the panel is built.</summary>
    public Prop<string?> Dir { get; set; }

    /// <summary>Moves focus into the panel when it opens.</summary>
    public bool AutoFocus { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.PopoverContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        AlignOffset = AlignOffset,
        CollisionPadding = 8,
        AutoFocus = AutoFocus,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "popover-content"),
            Class(
                "w-72 max-w-[calc(100vw-1rem)] rounded-md border bg-popover p-4 text-sm text-popover-foreground shadow-md outline-hidden " +
                "not-open:hidden opacity-0 transition-[opacity,translate] duration-150 open:opacity-100 starting:open:opacity-0 " +
                "data-[side=bottom]:starting:open:-translate-y-1 data-[side=top]:starting:open:translate-y-1 motion-reduce:transition-none"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>A button in the panel that closes it. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class PopoverClose : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "sm";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.PopoverClose
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "popover-close"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}
