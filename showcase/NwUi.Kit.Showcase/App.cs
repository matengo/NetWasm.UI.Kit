using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using NwUi.Icons;
using NwUi.Kit.Showcase.Examples;
using NwUi.Kit.Showcase.Pages;
using NwUi.Kit.Showcase.Shared;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Showcase;

// Inside namespace NwUi.Kit, the Kit's Button, Label and Input types hide Html.Button and friends,
// so this file calls them as Html.Button etc.

/// <summary>The showcase shell: a sidebar with every component, the routed page, and light/dark and LTR/RTL toggles.</summary>
public sealed class App : Component
{
    private static readonly (string Path, string Title, Func<Node> Page)[] Pages =
    [
        ("/accordion", "Accordion", () => new AccordionPage().Render()),
        ("/alert", "Alert", () => new AlertPage().Render()),
        ("/alertdialog", "Alert Dialog", () => new AlertDialogPage().Render()),
        ("/badge", "Badge", () => new BadgePage().Render()),
        ("/button", "Button", () => new ButtonPage().Render()),
        ("/card", "Card", () => new CardPage().Render()),
        ("/chart", "Chart", () => new ChartPage().Render()),
        ("/checkbox", "Checkbox", () => new CheckboxPage().Render()),
        ("/collapsible", "Collapsible", () => new CollapsiblePage().Render()),
        ("/combobox", "Combobox", () => new ComboboxPage().Render()),
        ("/command", "Command", () => new CommandPage().Render()),
        ("/dialog", "Dialog", () => new DialogPage().Render()),
        ("/direction", "Direction Provider", () => new DirectionPage().Render()),
        ("/dropdownmenu", "Dropdown Menu", () => new DropdownMenuPage().Render()),
        ("/dropzone", "Drop Zone", () => new DropZonePage().Render()),
        ("/form", "Form", () => new FormPage().Render()),
        ("/input", "Input", () => new InputPage().Render()),
        ("/label", "Label", () => new LabelPage().Render()),
        ("/popover", "Popover", () => new PopoverPage().Render()),
        ("/radiogroup", "Radio Group", () => new RadioGroupPage().Render()),
        ("/select", "Select", () => new SelectPage().Render()),
        ("/separator", "Separator", () => new SeparatorPage().Render()),
        ("/sheet", "Sheet", () => new SheetPage().Render()),
        ("/skeleton", "Skeleton", () => new SkeletonPage().Render()),
        ("/switch", "Switch", () => new SwitchPage().Render()),
        ("/tabs", "Tabs", () => new TabsPage().Render()),
        ("/textarea", "Textarea", () => new TextareaPage().Render()),
        ("/toast", "Toast", () => new ToastPage().Render()),
        ("/tooltip", "Tooltip", () => new TooltipPage().Render()),
    ];

    // The key is the file's name without "Example", lower-case; ShowcaseData has its source.
    private static readonly (string Key, string Title, string Description, Func<Component> View)[] Examples =
    [
        ("login", "Sign in", "A form with validation, an answer from the server, and a link to get a new password.", () => new LoginExample()),
        ("dashboard", "Dashboard", "Key figures, a chart and a table with a menu on every row.", () => new DashboardExample()),
        ("settings", "Settings", "Tabs with a profile form, notifications, and an action that asks first.", () => new SettingsExample()),
        ("tasks", "Tasks", "A list to add to, filter and tick off, where removing can be undone.", () => new TasksExample()),
    ];

    private const string LinkClasses = "rounded-md px-3 py-1.5 text-sm transition-colors hover:bg-accent hover:text-accent-foreground ";

    private readonly Signal<bool> rtl = new(false);

    protected override Node Build()
    {
        var dark = SiteTheme.Dark;
        return Div(
            Attr("class", () => dark.Value ? "font-sans dark" : "font-sans"),
            Attr("dir", () => rtl.Value ? "rtl" : "ltr"),
            Attr("style", SiteTheme.Style),
            Div(
                Class("min-h-screen bg-background text-foreground"),
                Header(
                    Class("sticky top-0 z-10 flex h-14 items-center gap-2 border-b bg-background/95 px-4 backdrop-blur md:gap-4 md:px-6"),
                    new MobileNav { ChildContent = new Slot(() => Spread(SideLinks())) },
                    Link("/", Class("font-semibold whitespace-nowrap"), "NetWasm.UI Kit"),
                    Span(Class("hidden text-xs text-muted-foreground sm:inline"), ShowcaseData.Version),
                    Div(Class("flex-1")),
                    A(Href("https://github.com/matengo/NetWasm.UI.Kit"), Class("text-sm text-muted-foreground hover:text-foreground"), "GitHub"),
                    new Button
                    {
                        Variant = "ghost",
                        Size = "sm",
                        ChildContent = new Slot(() => Span("RTL")),
                        Attributes =
                        [
                            Attr("data-testid", "dir-toggle"),
                            Attr("aria-pressed", () => rtl.Value ? "true" : "false"),
                            Attr("title", "Right-to-left"),
                            OnClick(() => rtl.Value = !rtl.Value),
                        ],
                    },
                    new Button
                    {
                        Variant = "ghost",
                        Size = "icon",
                        ChildContent = new Slot(() => new Icon { Of = new Prop<IconData>(() => dark.Value ? Lucide.Sun : Lucide.Moon) }),
                        Attributes =
                        [
                            Attr("data-testid", "theme-toggle"),
                            Attr("aria-label", () => dark.Value ? "Switch to light theme" : "Switch to dark theme"),
                            OnClick(() =>
                            {
                                dark.Value = !dark.Value;
                                SiteJs.SaveTheme(dark.Value);
                            }),
                        ],
                    }),
                Div(
                    Class("mx-auto flex max-w-6xl gap-10 px-4 md:px-6"),
                    El("aside",
                        Class("sticky top-14 hidden h-[calc(100vh-3.5rem)] w-48 shrink-0 overflow-y-auto py-8 md:block"),
                        Nav(
                            Attr("aria-label", "Components"),
                            Class("flex flex-col gap-1"),
                            Spread(SideLinks()))),
                    Main(
                        Class("min-w-0 flex-1 py-8"),
                        new DirectionProvider
                        {
                            Dir = new Prop<string>(() => rtl.Value ? "rtl" : "ltr"),

                            // Floating panels read the direction when they are built, so the page is rebuilt for a new one.
                            ChildContent = new Slot(() => DynamicComponent(() => rtl.Value ? RightToLeft : LeftToRight)),
                        }))),
            new Toaster { Position = new Prop<string>(() => SiteTheme.ToastPosition.Value ?? "bottom-end") });
    }

    private static readonly Func<Component> LeftToRight = () => new PageRoutes();

    private static readonly Func<Component> RightToLeft = () => new PageRoutes();

    private sealed class PageRoutes : Component
    {
        protected override Node Build()
        {
            var routes = new List<Route>
            {
                Route("/", () => new HomePage().Render(), title: "NetWasm.UI Kit"),
                Route("/themes", () => new ThemesPage().Render(), title: "Themes - NetWasm.UI Kit"),
                Route("/charts", () => new ChartsPage().Render(), title: "Charts - NetWasm.UI Kit"),
                Route("/icons", () => new IconsPage().Render(), title: "Icons - NetWasm.UI Kit"),
            };
            foreach (var (key, title, description, view) in Examples)
            {
                routes.Add(Route(
                    "/examples/" + key,
                    () => new ExamplePage { Name = key, Title = title, Description = description, View = view }.Render(),
                    title: title + " example - NetWasm.UI Kit"));
            }

            foreach (var (path, title, page) in Pages)
            {
                routes.Add(Route(path, page, title: title + " - NetWasm.UI Kit"));
            }

            return Div(Routes(NotFound, [.. routes]));
        }
    }

    private static Content[] SideLinks()
    {
        var links = new List<Content>
        {
            SideLink("/", "Getting started"),
            SideLink("/themes", "Themes"),
            SideLink("/icons", "Icons"),
            SideHeading("Examples"),
        };
        foreach (var (key, title, _, _) in Examples)
        {
            links.Add(SideLink("/examples/" + key, title));
        }

        links.Add(SideHeading("Components"));
        foreach (var (path, title, _) in Pages)
        {
            links.Add(SideLink(path, title));
        }

        return [.. links];
    }

    private static Element SideHeading(string text) =>
        P(Class("mt-4 mb-1 px-3 text-xs font-medium text-muted-foreground"), text);

    // Not Html.NavLink: its active class would be replaced by a Class(...) passed next to it.
    private static Element SideLink(string path, string title)
    {
        Func<bool> active = () => Router.Current is { } r && r.IsActive(path);
        return Link(
            path,
            Attr("class", () => LinkClasses + (active() ? "bg-accent font-medium text-accent-foreground" : "text-muted-foreground")),
            Attr("aria-current", () => active() ? "page" : null),
            title);
    }

    private static Node NotFound() =>
        Section(
            Class("flex flex-col gap-2"),
            H1(Class("text-2xl font-semibold"), "Not found"),
            P(Class("text-muted-foreground"), "Nothing lives at ", Code(Text(() => Router.Current!.PathName)), "."),
            Link("/", Class("underline"), "Go to getting started"));
}
