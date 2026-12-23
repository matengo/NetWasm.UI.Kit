using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// Stacked headings that each show and hide a section. Compose it from <see cref="AccordionItem"/>s with an
/// <see cref="AccordionTrigger"/> and an <see cref="AccordionContent"/>.
/// </summary>
/// <remarks>
/// One item is open at a time: <see cref="Value"/> (<c>@bind-Value</c>) or <see cref="DefaultValue"/>. With
/// <see cref="Multiple"/>, any number: <see cref="Values"/> or <see cref="DefaultValues"/>.
/// </remarks>
public sealed class Accordion : Component
{
    /// <summary>The open item; null when none is open.</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    /// <summary>Lets the user close the open item, so none is open.</summary>
    public bool Collapsible { get; set; }

    /// <summary>Lets several items be open at once.</summary>
    public bool Multiple { get; set; }

    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    /// <summary>The level of the headings, 1 to 6. Pick the one that fits the page's outline.</summary>
    public int HeadingLevel { get; set; } = 3;

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.Accordion
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Collapsible = Collapsible,
        Multiple = Multiple,
        Values = Values,
        DefaultValues = DefaultValues,
        OnValuesChange = OnValuesChange,
        HeadingLevel = HeadingLevel,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "accordion"), .. Attributes],
    }.Render();
}

/// <summary>One section.</summary>
public sealed class AccordionItem : Component
{
    /// <summary>Identifies the item. Used in element ids, so keep it id-safe.</summary>
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AccordionItem
    {
        Value = Value,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "accordion-item"), Class("border-b last:border-b-0"), .. Attributes],
    }.Render();
}

/// <summary>The heading button, with a chevron.</summary>
public sealed class AccordionTrigger : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        return new P.AccordionTrigger
        {
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Spread() : content,
                SvgEl("svg",
                    Attr("viewBox", "0 0 24 24"),
                    Attr("fill", "none"),
                    Attr("stroke", "currentColor"),
                    Attr("stroke-width", "2"),
                    Attr("stroke-linecap", "round"),
                    Attr("stroke-linejoin", "round"),
                    Attr("aria-hidden", "true"),
                    Class("pointer-events-none size-4 shrink-0 translate-y-0.5 text-muted-foreground transition-transform duration-200 group-data-[state=open]/accordion-trigger:rotate-180"),
                    SvgEl("path", Attr("d", "m6 9 6 6 6-6"))),
            }),
            Attributes =
            [
                Attr("data-slot", "accordion-trigger"),
                Class(
                    "group/accordion-trigger flex w-full items-start justify-between gap-4 rounded-md py-4 text-start text-sm font-medium outline-none transition-all hover:underline " +
                    "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:pointer-events-none disabled:opacity-50"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>The section's content. Its height animates when it opens and closes.</summary>
public sealed class AccordionContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.AccordionContent
    {
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "accordion-content"),
            Class(
                "h-[var(--nwui-accordion-content-height)] overflow-hidden text-sm transition-[height,display] transition-discrete duration-200 " +
                "data-[state=closed]:h-0 starting:data-[state=open]:h-0 motion-reduce:transition-none [&>div]:pb-4"),
            .. Attributes,
        ],
    }.Render();
}
