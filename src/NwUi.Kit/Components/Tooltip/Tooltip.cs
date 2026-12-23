using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// Shared delays for the tooltips inside it. Optional: after one tooltip has been open, the next one opens at once.
/// </summary>
public sealed class TooltipProvider : Component
{
    /// <summary>How long the pointer rests on a trigger before the tooltip opens, in milliseconds.</summary>
    public int DelayMs { get; set; } = 700;

    /// <summary>How long after a tooltip closed the next one still opens without delay, in milliseconds.</summary>
    public int SkipDelayMs { get; set; } = 300;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.TooltipProvider
    {
        DelayMs = DelayMs,
        SkipDelayMs = SkipDelayMs,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tooltip-provider"), .. Attributes],
    }.Render();
}

/// <summary>
/// A short description of its trigger, shown on hover and keyboard focus. Text only: use a <see cref="Popover"/> for
/// anything the user can click. It never opens on touch, so don't put anything essential in it.
/// </summary>
public sealed class Tooltip : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>The hover delay for this tooltip; null uses the <see cref="TooltipProvider"/>'s.</summary>
    public int? DelayMs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Tooltip
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        DelayMs = DelayMs,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tooltip"), .. Attributes],
    }.Render();
}

/// <summary>
/// The button the tooltip describes. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look. Give an
/// icon-only trigger an <c>aria-label</c>: the tooltip describes it, it does not name it.
/// </summary>
public sealed class TooltipTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.TooltipTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tooltip-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The text.</summary>
public sealed class TooltipContent : Component
{
    /// <summary>The side of the trigger: <c>top</c> (default), <c>bottom</c>, <c>left</c> or <c>right</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "top";

    /// <summary><c>start</c>, <c>center</c> (default) or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "center";

    public double SideOffset { get; set; } = 6;

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the tooltip is built.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.TooltipContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        CollisionPadding = 8,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "tooltip-content"),
            Class(
                "w-fit max-w-xs rounded-md bg-primary px-3 py-1.5 text-xs text-balance text-primary-foreground " +
                "not-open:hidden opacity-0 transition-opacity duration-100 open:opacity-100 starting:open:opacity-0 motion-reduce:transition-none"),
            .. Attributes,
        ],
    }.Render();
}
