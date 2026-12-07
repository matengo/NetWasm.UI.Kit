using System;
using NetWasm.UI;
using NetWasm.UI.Primitives;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A section that shows and hides its content: the NetWasm.UI.Primitives <see cref="Disclosure"/> with the Kit's
/// look and a chevron. The <see cref="Trigger"/> slot is the button's label; <see cref="ChildContent"/> is the panel.
/// </summary>
/// <remarks>
/// Controlled with <see cref="Open"/> (<c>@bind-Open</c>) or uncontrolled from <see cref="DefaultOpen"/>. Attributes
/// on the tag land on the root, which carries <c>data-state="open|closed"</c>; the button and the panel are styled
/// from there.
/// </remarks>
public sealed class Collapsible : Component
{
    public const string Classes =
        "group/collapsible flex w-full flex-col gap-1 " +
        "[&>button]:flex [&>button]:w-full [&>button]:items-center [&>button]:gap-2 [&>button]:rounded-md [&>button]:px-3 [&>button]:py-2 [&>button]:text-start [&>button]:text-sm [&>button]:font-medium [&>button]:outline-none [&>button]:transition-[color,box-shadow] " +
        "[&>button]:hover:bg-accent [&>button]:hover:text-accent-foreground [&>button]:focus-visible:ring-[3px] [&>button]:focus-visible:ring-ring/50 " +
        "[&>button]:disabled:pointer-events-none [&>button]:disabled:opacity-50 " +
        "[&>[role=region]]:px-3 [&>[role=region]]:pb-2 [&>[role=region]]:text-sm";

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? Trigger { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var trigger = Trigger;
        return new Disclosure
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OnOpenChange,
            Disabled = Disabled,
            Trigger = new Slot(() => new Content[]
            {
                Span(Class("flex-1"), trigger is null ? Spread() : trigger),
                SvgEl("svg",
                    Attr("viewBox", "0 0 24 24"),
                    Attr("fill", "none"),
                    Attr("stroke", "currentColor"),
                    Attr("stroke-width", "2"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-linejoin", "round"),
                    Attr("aria-hidden", "true"),
                    Class("size-4 shrink-0 text-muted-foreground transition-transform group-data-[state=open]/collapsible:rotate-180"),
                    SvgEl("path", Attr("d", "m6 9 6 6 6-6"))),
            }),
            ChildContent = ChildContent,
            Attributes = [Attr("data-slot", "collapsible"), Class(Classes), .. Attributes],
        }.Render();
    }
}
