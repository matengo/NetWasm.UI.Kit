using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A modal dialog that interrupts the user with a decision. Unlike <see cref="Dialog"/> it doesn't close on a click
/// outside, and focus starts on <see cref="AlertDialogCancel"/>. Escape cancels.
/// </summary>
/// <remarks>Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled from <see cref="DefaultOpen"/>.</remarks>
public sealed class AlertDialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialog
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog"), .. Attributes],
    }.Render();
}

/// <summary>The button that opens the dialog. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class AlertDialogTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The dialog box.</summary>
public sealed class AlertDialogContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogContent
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "alert-dialog-content"),
            Class(
                "m-auto w-full max-w-[calc(100%-2rem)] gap-4 rounded-lg border bg-background p-6 text-foreground shadow-lg outline-hidden not-open:hidden open:grid sm:max-w-lg " +
                "scale-95 opacity-0 transition-[opacity,scale,display,overlay] transition-discrete duration-200 open:scale-100 open:opacity-100 starting:open:scale-95 starting:open:opacity-0 " +
                "backdrop:bg-black/50 backdrop:opacity-0 backdrop:transition-[opacity,display,overlay] backdrop:transition-discrete backdrop:duration-200 open:backdrop:opacity-100 starting:open:backdrop:opacity-0 " +
                "motion-reduce:transition-none motion-reduce:backdrop:transition-none"),
            .. Attributes,
        ],
    }.Render();
}

/// <summary>Groups the title and the description.</summary>
public sealed class AlertDialogHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "alert-dialog-header"),
        Splat(Attributes, "flex flex-col gap-2 text-center sm:text-start"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The row with <see cref="AlertDialogCancel"/> and <see cref="AlertDialogAction"/>.</summary>
public sealed class AlertDialogFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "alert-dialog-footer"),
        Splat(Attributes, "flex flex-col-reverse gap-2 sm:flex-row sm:justify-end"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The heading; it names the dialog for assistive technology, so always include one.</summary>
public sealed class AlertDialogTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogTitle
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog-title"), Class("text-lg font-semibold"), .. Attributes],
    }.Render();
}

/// <summary>What happens if the user goes ahead, announced with the title.</summary>
public sealed class AlertDialogDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogDescription
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog-description"), Class("text-sm text-muted-foreground"), .. Attributes],
    }.Render();
}

/// <summary>The button that goes ahead: put the work in its <c>@onclick</c>. It then closes the dialog.</summary>
public sealed class AlertDialogAction : Component
{
    public string Variant { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogAction
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog-action"), Class(ButtonStyles.Classes(Variant)), .. Attributes],
    }.Render();
}

/// <summary>The button that cancels. It has the focus when the dialog opens.</summary>
public sealed class AlertDialogCancel : Component
{
    public string Variant { get; set; } = "outline";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AlertDialogCancel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "alert-dialog-cancel"), Class(ButtonStyles.Classes(Variant)), .. Attributes],
    }.Render();
}
