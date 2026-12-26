using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// An app with navigation at its side: a <see cref="Sidebar"/> and a <see cref="SidebarInset"/> with the page in it. A
/// <see cref="SidebarTrigger"/> anywhere inside collapses the sidebar, or opens it as a sheet on a narrow screen.
/// </summary>
/// <remarks>
/// The CSS variables <c>--sidebar-width</c> (16rem) and <c>--sidebar-height</c> (the screen's) size it, set with a class
/// such as <c>[--sidebar-width:18rem]</c>.
/// </remarks>
public sealed class SidebarLayout : Component
{
    /// <summary>Whether the sidebar is expanded on a wide screen (<c>@bind-Open</c>).</summary>
    public Signal<bool>? Open { get; set; }

    /// <summary>Whether it is expanded at first, when <see cref="Open"/> is not set.</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Called when the user collapses or expands it, for example to remember the choice.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new SidebarState(Open ?? new Signal<bool>(DefaultOpen), OnOpenChange);
        Provide(SidebarState.Context, state);
        OnMount(state.Measure);
        OnWindow("resize", _ => state.Measure());
        return Div(
            Attr("data-slot", "sidebar-layout"),
            Splat(Attributes, "flex min-h-[var(--sidebar-height,100svh)] w-full"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The navigation. Compose it from <see cref="SidebarHeader"/>, <see cref="SidebarContent"/> and
/// <see cref="SidebarFooter"/>. Below 768 pixels it is a sheet, closed until a <see cref="SidebarTrigger"/> opens it.
/// </summary>
public sealed class Sidebar : Component
{
    /// <summary><c>start</c> (default), or <c>end</c> for a sidebar after the <see cref="SidebarInset"/>.</summary>
    public string Side { get; set; } = "start";

    /// <summary>What collapsing leaves: <c>icon</c> (default) a column of icons, <c>offcanvas</c> nothing. <c>none</c> never collapses.</summary>
    public string Collapsible { get; set; } = "icon";

    /// <summary>What the sheet is called on a narrow screen.</summary>
    public string Label { get; set; } = "Sidebar";

    /// <summary>The accessible name of the sheet's close button.</summary>
    public string CloseLabel { get; set; } = "Close";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = Use(SidebarState.Context);
        return Div(Class("contents"), When(() => state.IsNarrow.Value, () => InSheet(state), () => InPage(state)));
    }

    private Node InPage(SidebarState state)
    {
        var collapsible = Collapsible;
        Func<bool> isCollapsed = () => collapsible != "none" && !state.Open.Value;
        return Div(
            Attr("data-slot", "sidebar"),
            Attr("data-collapsed", () => isCollapsed() ? collapsible : null),
            Splat(
                Attributes,
                // Hidden when narrow already before the width is known, so a phone never sees it flash by.
                "group/sidebar sticky top-0 hidden h-[var(--sidebar-height,100svh)] w-[var(--sidebar-width,16rem)] shrink-0 overflow-hidden bg-card text-card-foreground md:block " +
                "transition-[width,visibility] duration-200 motion-reduce:transition-none " +
                "data-[collapsed=icon]:w-13 data-[collapsed=offcanvas]:invisible data-[collapsed=offcanvas]:w-0 data-[collapsed=offcanvas]:border-0 " +
                (Side == "end" ? "border-s" : "border-e")),
            Div(
                Class(
                    "flex h-full flex-col " +
                    (collapsible == "offcanvas" ? "w-[var(--sidebar-width,16rem)]" : "w-full")),
                ChildContent is null ? Spread() : ChildContent));
    }

    private Node InSheet(SidebarState state)
    {
        var content = ChildContent;
        return new Sheet
        {
            Open = state.SheetOpen,
            ChildContent = new Slot(() => new Content[]
            {
                new SheetContent
                {
                    Side = Side,
                    CloseLabel = CloseLabel,
                    Attributes =
                    [
                        Attr("data-slot", "sidebar"),
                        Attr("data-sheet", ""),
                        Class("group/sidebar gap-0 bg-card text-card-foreground"),
                        .. Attributes,
                    ],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new SheetTitle { Attributes = [Class("sr-only")], ChildContent = new Slot(Label) },
                        content is null ? Spread() : content,
                    }),
                },
            }),
        }.Render();
    }
}

/// <summary>The top of the sidebar, for the app's name or a workspace switcher. It stays when the rest scrolls.</summary>
public sealed class SidebarHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-header"),
        // Room for the sheet's close button.
        Splat(Attributes, "flex flex-col gap-2 p-2 group-data-sheet/sidebar:pe-12"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The part with the <see cref="SidebarGroup"/>s, a <c>&lt;nav&gt;</c>. It scrolls when they don't fit.</summary>
public sealed class SidebarContent : Component
{
    /// <summary>The accessible name of the navigation.</summary>
    public string Label { get; set; } = "Main";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Nav(
        Attr("data-slot", "sidebar-content"),
        Attr("aria-label", Label),
        Splat(Attributes, "flex min-h-0 flex-1 flex-col gap-2 overflow-x-hidden overflow-y-auto p-2"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The bottom of the sidebar, for example for the signed-in user.</summary>
public sealed class SidebarFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-footer"),
        Splat(Attributes, "flex flex-col gap-2 p-2"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A <see cref="SidebarGroupLabel"/> and a <see cref="SidebarMenu"/>.</summary>
public sealed class SidebarGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-group"),
        Splat(Attributes, "flex w-full min-w-0 flex-col"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The group's heading. Only screen readers get it while the sidebar is a column of icons.</summary>
public sealed class SidebarGroupLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-group-label"),
        Splat(Attributes, "flex h-8 shrink-0 items-center px-2 text-xs font-medium whitespace-nowrap text-muted-foreground group-data-[collapsed=icon]/sidebar:sr-only"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>A list of <see cref="SidebarMenuItem"/>s.</summary>
public sealed class SidebarMenu : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Ul(
        Attr("data-slot", "sidebar-menu"),
        Splat(Attributes, "flex w-full min-w-0 flex-col gap-1"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>One line: a <see cref="SidebarMenuButton"/>, and perhaps a <see cref="SidebarMenuBadge"/> or a <see cref="SidebarMenuSub"/>.</summary>
public sealed class SidebarMenuItem : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Li(
        Attr("data-slot", "sidebar-menu-item"),
        Splat(Attributes, "relative"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// A link when it has a <see cref="Href"/>, else a button. Put an icon and a <c>&lt;span&gt;</c> with the text in it: the
/// span is what goes away when the sidebar is a column of icons.
/// </summary>
/// <remarks>A link is marked as the current page by itself, and closes the sheet on a narrow screen.</remarks>
public sealed class SidebarMenuButton : Component
{
    /// <summary>A path in the app.</summary>
    public string? Href { get; set; }

    /// <summary>The link is only current on its own path, not on those below it. That is always so for <c>/</c>.</summary>
    public bool Exact { get; set; }

    /// <summary>Marks it as the current page, whatever its <see cref="Href"/> is.</summary>
    public Prop<bool> Active { get; set; } = false;

    /// <summary><c>default</c>, <c>sm</c> or <c>lg</c>.</summary>
    public string Size { get; set; } = "default";

    /// <summary>The text to show on hover while the sidebar is a column of icons.</summary>
    public string? Tooltip { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = Use(SidebarState.Context);
        var href = Href;
        var exact = Exact || href == "/";
        var active = Active;
        var tooltip = Tooltip;
        Func<bool> isActive = () => active.Value || (href is not null && (Router.Current?.IsActive(href, exact) ?? false));
        var content = Spread(
            Attr("data-slot", "sidebar-menu-button"),
            Attr("data-active", () => isActive() ? "" : null),
            Attr("aria-current", () => isActive() ? "page" : null),
            tooltip is null ? Spread() : Attr("title", () => state.IsNarrow.Value || state.Open.Value ? null : tooltip),
            href is null ? Spread() : OnClick(() => state.SheetOpen.Value = false),
            Splat(
                Attributes,
                "flex w-full items-center gap-2 overflow-hidden rounded-md px-2.5 text-start whitespace-nowrap outline-none transition-colors " +
                "hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
                "data-active:bg-accent data-active:font-medium data-active:text-accent-foreground " +
                "disabled:pointer-events-none disabled:opacity-50 aria-disabled:pointer-events-none aria-disabled:opacity-50 " +
                "[&>span]:truncate group-data-[collapsed=icon]/sidebar:[&>span]:sr-only [&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0 " +
                SizeOf(Size)),
            ChildContent is null ? Spread() : ChildContent);
        return href is null ? Html.Button(Type("button"), content) : Link(href, content);
    }

    private static string SizeOf(string size) => size switch
    {
        "sm" => "h-7 text-xs",
        "lg" => "h-12 text-sm group-data-[collapsed=icon]/sidebar:h-9 group-data-[collapsed=icon]/sidebar:px-0.5",
        _ => "h-9 text-sm",
    };
}

/// <summary>A number at the end of the line. Say what it counts in the link too, for example with an <c>sr-only</c> text.</summary>
public sealed class SidebarMenuBadge : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-menu-badge"),
        Splat(Attributes, "pointer-events-none absolute end-2 top-2 flex h-5 min-w-5 items-center justify-center px-1 text-xs font-medium tabular-nums text-muted-foreground group-data-[collapsed=icon]/sidebar:hidden"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// A list below an item, with <see cref="SidebarMenuItem"/>s of its own. It is hidden while the sidebar is a column of
/// icons. Put it in a <see cref="Collapsible"/> to fold it.
/// </summary>
public sealed class SidebarMenuSub : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Ul(
        Attr("data-slot", "sidebar-menu-sub"),
        Splat(Attributes, "ms-4.5 mt-1 flex min-w-0 flex-col gap-1 border-s ps-2 group-data-[collapsed=icon]/sidebar:hidden"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The button that collapses the sidebar, or opens the sheet on a narrow screen. Put it in the page's header.</summary>
public sealed class SidebarTrigger : Component
{
    /// <summary>The accessible name.</summary>
    public string Label { get; set; } = "Toggle sidebar";

    protected override Node Build()
    {
        var state = Use(SidebarState.Context);
        return Html.Button(
            Type("button"),
            Attr("data-slot", "sidebar-trigger"),
            Attr("aria-label", Label),
            Attr("aria-expanded", () => (state.IsNarrow.Value ? state.SheetOpen.Value : state.Open.Value) ? "true" : "false"),
            OnClick(state.Toggle),
            Splat(Attributes, ButtonStyles.Classes("ghost", "icon")),
            new Icon { Of = Lucide.PanelLeft, Attributes = [Class("size-4 rtl:rotate-180")] });
    }
}

/// <summary>The rest of the app, next to the sidebar. Put your <c>&lt;main&gt;</c> in it.</summary>
public sealed class SidebarInset : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "sidebar-inset"),
        Splat(Attributes, "flex min-w-0 flex-1 flex-col"),
        ChildContent is null ? Spread() : ChildContent);
}

internal sealed class SidebarState(Signal<bool> open, Action<bool>? onOpenChange)
{
    // Tailwind's md, where the classes hide the sidebar.
    private const double NarrowBelow = 768;

    public static readonly Context<SidebarState> Context = new("NwUi.Kit.Sidebar");

    public Signal<bool> Open => open;

    public Signal<bool> SheetOpen { get; } = new(false);

    public Signal<bool> IsNarrow { get; } = new(false);

    public void Measure()
    {
        IsNarrow.Value = Viewport().Width < NarrowBelow;
        if (!IsNarrow.Peek())
        {
            SheetOpen.Value = false;
        }
    }

    public void Toggle()
    {
        if (IsNarrow.Peek())
        {
            SheetOpen.Value = !SheetOpen.Peek();
            return;
        }

        open.Value = !open.Peek();
        onOpenChange?.Invoke(open.Peek());
    }
}
