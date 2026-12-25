using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>An area to drop files on, with a button that opens the file picker.</summary>
/// <remarks>
/// It hands the files to <see cref="OnFiles"/> and keeps none itself: show and upload them as you like. Behaviour comes
/// from the NetWasm.UI.Primitives drop zone.
/// </remarks>
public sealed class DropZone : Component
{
    /// <summary>Called with the files that were dropped, picked or pasted.</summary>
    public Action<IReadOnlyList<BrowserFile>>? OnFiles { get; set; }

    /// <summary>
    /// The file types the file picker offers, such as <c>image/*,.pdf</c>. Dropped and pasted files are not filtered, so
    /// check the files too, for example with <c>FileValidators.Accept</c>.
    /// </summary>
    public string? Accept { get; set; }

    /// <summary>Take more than one file at a time.</summary>
    public bool Multiple { get; set; } = true;

    /// <summary>The most files to take at a time.</summary>
    public int MaxFiles { get; set; } = 10_000;

    /// <summary>Called when there were more than <see cref="MaxFiles"/> files, to tell the user.</summary>
    public Action? OnTooMany { get; set; }

    /// <summary>Take files pasted while focus is in the zone too.</summary>
    public bool AllowPaste { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary>The content of the button.</summary>
    public Slot? Browse { get; set; }

    /// <summary>What is above the button; an icon and "Drop files here, or" without it.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.DropZone
    {
        OnFiles = OnFiles,
        Accept = Accept,
        Multiple = Multiple,
        MaxFiles = MaxFiles,
        OnTooMany = OnTooMany,
        AllowPaste = AllowPaste,
        Disabled = Disabled,
        Browse = Browse,
        ChildContent = ChildContent ?? new Slot(() => new Content[]
        {
            new Icon { Of = Lucide.Upload, Attributes = [Class("size-6")] },
            Span("Drop files here, or"),
        }),
        Attributes =
        [
            Attr("data-slot", "drop-zone"),
            Class(
                "flex w-full flex-col items-center justify-center gap-3 rounded-lg border border-dashed border-input px-6 py-10 text-center text-sm text-muted-foreground transition-colors " +
                "data-[state=over]:border-ring data-[state=over]:bg-accent data-[disabled]:opacity-50 " +
                // The button is the primitive's own element, so it is styled from here.
                "[&>button]:inline-flex [&>button]:h-9 [&>button]:items-center [&>button]:justify-center [&>button]:gap-2 [&>button]:rounded-md [&>button]:border [&>button]:bg-background [&>button]:px-4 [&>button]:font-medium [&>button]:text-foreground [&>button]:shadow-xs [&>button]:transition-all [&>button]:outline-none " +
                "[&>button]:hover:bg-accent [&>button]:hover:text-accent-foreground [&>button]:focus-visible:border-ring [&>button]:focus-visible:ring-[3px] [&>button]:focus-visible:ring-ring/50 [&>button]:disabled:pointer-events-none " +
                "dark:[&>button]:border-input dark:[&>button]:bg-input/30 dark:[&>button]:hover:bg-input/50"),
            .. Attributes,
        ],
    }.Render();
}
