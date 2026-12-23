using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A modal dialog. Compose it from <see cref="DialogTrigger"/> and <see cref="DialogContent"/> with a
/// <see cref="DialogHeader"/> (<see cref="DialogTitle"/>, <see cref="DialogDescription"/>) and a <see cref="DialogFooter"/>.
/// </summary>
/// <remarks>
/// Behaviour comes from the NetWasm.UI.Primitives dialog on the native <c>&lt;dialog&gt;</c>: focus trap, Escape,
/// backdrop click and focus back to the trigger. Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled
/// from <see cref="DefaultOpen"/>.
/// </remarks>
public sealed class Dialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Dialog
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dialog"), .. Attributes],
    }.Render();
}

/// <summary>The button that opens the dialog. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class DialogTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dialog-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The dialog box, with a close button in the corner.</summary>
public sealed class DialogContent : Component
{
    /// <summary>Close when the user clicks outside the box.</summary>
    public Prop<bool> CloseOnBackdrop { get; set; } = true;

    /// <summary>Shows the close button in the corner.</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>The accessible name of the close button.</summary>
    public string CloseLabel { get; set; } = "Close";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        return new P.DialogContent
        {
            CloseOnBackdrop = CloseOnBackdrop,
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Spread() : content,
                ShowClose ? new DialogCloseIcon { Label = CloseLabel } : Spread(),
            }),
            Attributes =
            [
                Attr("data-slot", "dialog-content"),
                Class(
                    "m-auto w-full max-w-[calc(100%-2rem)] gap-4 rounded-lg border bg-background p-6 text-foreground shadow-lg outline-hidden not-open:hidden open:grid sm:max-w-lg " +
                    "scale-95 opacity-0 transition-[opacity,scale,display,overlay] transition-discrete duration-200 open:scale-100 open:opacity-100 starting:open:scale-95 starting:open:opacity-0 " +
                    "backdrop:bg-black/50 backdrop:opacity-0 backdrop:transition-[opacity,display,overlay] backdrop:transition-discrete backdrop:duration-200 open:backdrop:opacity-100 starting:open:backdrop:opacity-0 " +
                    "motion-reduce:transition-none motion-reduce:backdrop:transition-none"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>The round-cornered X in the corner of a <see cref="DialogContent"/> or a <see cref="SheetContent"/>.</summary>
internal sealed class DialogCloseIcon : Component
{
    public string Label { get; set; } = "Close";

    protected override Node Build() => new P.DialogClose
    {
        ChildContent = new Slot(() => SvgEl("svg",
            Attr("viewBox", "0 0 24 24"),
            Attr("fill", "none"),
            Attr("stroke", "currentColor"),
            Attr("stroke-width", "2"),
            Attr("stroke-linecap", "round"),
            Attr("stroke-linejoin", "round"),
            Attr("aria-hidden", "true"),
            Class("size-4"),
            SvgEl("path", Attr("d", "M18 6 6 18M6 6l12 12")))),
        Attributes =
        [
            Attr("data-slot", "dialog-close-icon"),
            Attr("aria-label", Label),
            Class("absolute end-3 top-3 rounded-sm p-1 text-muted-foreground outline-none transition-colors hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50"),
        ],
    }.Render();
}

/// <summary>Groups the title and the description.</summary>
public sealed class DialogHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "dialog-header"),
        Splat(Attributes, "flex flex-col gap-2 text-center sm:text-start"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The row of buttons at the bottom.</summary>
public sealed class DialogFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "dialog-footer"),
        Splat(Attributes, "flex flex-col-reverse gap-2 sm:flex-row sm:justify-end"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The heading; it names the dialog for assistive technology, so always include one.</summary>
public sealed class DialogTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogTitle
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dialog-title"), Class("text-lg leading-none font-semibold"), .. Attributes],
    }.Render();
}

/// <summary>A short explanation, announced with the title.</summary>
public sealed class DialogDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogDescription
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dialog-description"), Class("text-sm text-muted-foreground"), .. Attributes],
    }.Render();
}

/// <summary>A button that closes the dialog. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class DialogClose : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogClose
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "dialog-close"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}
