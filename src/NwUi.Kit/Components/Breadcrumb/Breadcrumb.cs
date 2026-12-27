using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Where the page is in the app, with links to the pages above it. Compose it from <see cref="BreadcrumbItem"/>s with a
/// <see cref="BreadcrumbSeparator"/> between them; the last one has a <see cref="BreadcrumbPage"/>.
/// </summary>
public sealed class Breadcrumb : Component
{
    /// <summary>The accessible name of the navigation.</summary>
    public string Label { get; set; } = "Breadcrumb";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Nav(
        Attr("data-slot", "breadcrumb"),
        Attr("aria-label", Label),
        Splat(Attributes),
        Ol(
            Attr("data-slot", "breadcrumb-list"),
            Class("flex flex-wrap items-center gap-1.5 text-sm break-words text-muted-foreground sm:gap-2.5"),
            ChildContent is null ? Spread() : ChildContent));
}

/// <summary>One step.</summary>
public sealed class BreadcrumbItem : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Li(
        Attr("data-slot", "breadcrumb-item"),
        Splat(Attributes, "inline-flex items-center gap-1.5"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A link to a page above this one.</summary>
public sealed class BreadcrumbLink : Component
{
    /// <summary>The page: a path in the app, or the full address of another site.</summary>
    public string Href { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Content[] content =
        [
            Attr("data-slot", "breadcrumb-link"),
            Splat(Attributes, "rounded-xs outline-none transition-colors hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50"),
            ChildContent is null ? Spread() : ChildContent,
        ];

        return Href.Contains(':') ? A(Html.Href(Href), Spread(content)) : Link(Href, content);
    }
}

/// <summary>The page the user is on.</summary>
public sealed class BreadcrumbPage : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Span(
        Attr("data-slot", "breadcrumb-page"),
        Attr("aria-current", "page"),
        Splat(Attributes, "font-normal text-foreground"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The sign between two steps: a chevron, or its own content.</summary>
public sealed class BreadcrumbSeparator : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Li(
        Attr("data-slot", "breadcrumb-separator"),
        Attr("role", "presentation"),
        Attr("aria-hidden", "true"),
        Splat(Attributes, "[&>svg]:size-3.5"),
        ChildContent is null ? new Icon { Of = Lucide.ChevronRight, Attributes = [Class("rtl:rotate-180")] } : ChildContent);
}

/// <summary>Stands for steps that are left out. Put it in the trigger of a DropdownMenu to show them.</summary>
public sealed class BreadcrumbEllipsis : Component
{
    /// <summary>What screen readers say.</summary>
    public string Label { get; set; } = "More";

    protected override Node Build() => Span(
        Attr("data-slot", "breadcrumb-ellipsis"),
        Splat(Attributes, "flex size-5 items-center justify-center"),
        new Icon { Of = Lucide.Ellipsis, Attributes = [Class("size-4")] },
        Span(Class("sr-only"), Label));
}
