using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A dialog that slides in from an edge of the screen, for navigation or a form next to the page. It is a
/// <see cref="Dialog"/> in behaviour: modal, closed by Escape and a click outside.
/// </summary>
/// <remarks>Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled from <see cref="DefaultOpen"/>.</remarks>
public sealed class Sheet : Component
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
        Attributes = [Attr("data-slot", "sheet"), .. Attributes],
    }.Render();
}

/// <summary>The button that opens the sheet. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class SheetTrigger : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogTrigger
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "sheet-trigger"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}

/// <summary>The panel, with a close button in the corner.</summary>
public sealed class SheetContent : Component
{
    private const string Base =
        "flex-col gap-4 bg-background text-foreground shadow-lg outline-hidden not-open:hidden open:flex " +
        "transition-[translate,display,overlay] transition-discrete duration-300 " +
        "backdrop:bg-black/50 backdrop:opacity-0 backdrop:transition-[opacity,display,overlay] backdrop:transition-discrete backdrop:duration-300 open:backdrop:opacity-100 starting:open:backdrop:opacity-0 " +
        "motion-reduce:transition-none motion-reduce:backdrop:transition-none ";

    /// <summary>The edge it slides in from: <c>end</c> (default), <c>start</c>, <c>top</c> or <c>bottom</c>. Start and end follow <c>dir</c>.</summary>
    public string Side { get; set; } = "end";

    /// <summary>Close when the user clicks outside the panel.</summary>
    public Prop<bool> CloseOnBackdrop { get; set; } = true;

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
                new DialogCloseIcon { Label = CloseLabel },
            }),
            Attributes =
            [
                Attr("data-slot", "sheet-content"),
                Attr("data-side", Side),
                Class(Base + SideClasses(Side)),
                .. Attributes,
            ],
        }.Render();
    }

    private static string SideClasses(string side) => side switch
    {
        "start" => "me-auto h-dvh max-h-none w-3/4 border-e sm:max-w-sm -translate-x-full rtl:translate-x-full open:translate-x-0 rtl:open:translate-x-0 starting:open:-translate-x-full rtl:starting:open:translate-x-full",
        "top" => "mb-auto w-full max-w-none border-b -translate-y-full open:translate-y-0 starting:open:-translate-y-full",
        "bottom" => "mt-auto w-full max-w-none border-t translate-y-full open:translate-y-0 starting:open:translate-y-full",
        _ => "ms-auto h-dvh max-h-none w-3/4 border-s sm:max-w-sm translate-x-full rtl:-translate-x-full open:translate-x-0 rtl:open:translate-x-0 starting:open:translate-x-full rtl:starting:open:-translate-x-full",
    };
}

/// <summary>Groups the title and the description.</summary>
public sealed class SheetHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sheet-header"),
        Splat(Attributes, "flex flex-col gap-1.5 p-4 pe-12"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The buttons at the bottom of the panel.</summary>
public sealed class SheetFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sheet-footer"),
        Splat(Attributes, "mt-auto flex flex-col gap-2 p-4"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The heading; it names the sheet for assistive technology, so always include one.</summary>
public sealed class SheetTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogTitle
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "sheet-title"), Class("font-semibold"), .. Attributes],
    }.Render();
}

/// <summary>A short explanation, announced with the title.</summary>
public sealed class SheetDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogDescription
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "sheet-description"), Class("text-sm text-muted-foreground"), .. Attributes],
    }.Render();
}

/// <summary>A button that closes the sheet. It looks like a <see cref="Button"/>; <c>Variant="none"</c> removes the look.</summary>
public sealed class SheetClose : Component
{
    public string Variant { get; set; } = "outline";

    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DialogClose
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "sheet-close"), Class(ButtonStyles.Classes(Variant, Size)), .. Attributes],
    }.Render();
}
