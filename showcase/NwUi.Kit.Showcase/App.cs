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

/// <summary>The showcase shell: the menu, a sidebar on the pages about using the Kit, the routed page, and light/dark and LTR/RTL toggles.</summary>
public sealed class App : Component
{
    private static readonly (string Path, string Title, Func<Node> Page)[] Pages =
    [
        ("/accordion", "Accordion", () => new AccordionPage().Render()),
        ("/alert", "Alert", () => new AlertPage().Render()),
        ("/alertdialog", "Alert Dialog", () => new AlertDialogPage().Render()),
        ("/avatar", "Avatar", () => new AvatarPage().Render()),
        ("/badge", "Badge", () => new BadgePage().Render()),
        ("/breadcrumb", "Breadcrumb", () => new BreadcrumbDocPage().Render()),
        ("/button", "Button", () => new ButtonPage().Render()),
        ("/calendar", "Calendar", () => new CalendarPage().Render()),
        ("/card", "Card", () => new CardPage().Render()),
        ("/chart", "Chart", () => new ChartPage().Render()),
        ("/checkbox", "Checkbox", () => new CheckboxPage().Render()),
        ("/collapsible", "Collapsible", () => new CollapsiblePage().Render()),
        ("/combobox", "Combobox", () => new ComboboxPage().Render()),
        ("/command", "Command", () => new CommandPage().Render()),
        ("/datatable", "Data Table", () => new DataTablePage().Render()),
        ("/datepicker", "Date Picker", () => new DatePickerPage().Render()),
        ("/dialog", "Dialog", () => new DialogPage().Render()),
        ("/direction", "Direction Provider", () => new DirectionPage().Render()),
        ("/dropzone", "Drop Zone", () => new DropZonePage().Render()),
        ("/dropdownmenu", "Dropdown Menu", () => new DropdownMenuPage().Render()),
        ("/empty", "Empty", () => new EmptyPage().Render()),
        ("/feed", "Feed", () => new FeedPage().Render()),
        ("/form", "Form", () => new FormPage().Render()),
        ("/input", "Input", () => new InputPage().Render()),
        ("/kbd", "Kbd", () => new KbdPage().Render()),
        ("/label", "Label", () => new LabelPage().Render()),
        ("/messagelist", "Message List", () => new MessageListPage().Render()),
        ("/pagination", "Pagination", () => new PaginationPage().Render()),
        ("/popover", "Popover", () => new PopoverPage().Render()),
        ("/progress", "Progress", () => new ProgressPage().Render()),
        ("/radiogroup", "Radio Group", () => new RadioGroupPage().Render()),
        ("/select", "Select", () => new SelectPage().Render()),
        ("/separator", "Separator", () => new SeparatorPage().Render()),
        ("/sheet", "Sheet", () => new SheetPage().Render()),
        ("/sidebar", "Sidebar", () => new SidebarPage().Render()),
        ("/skeleton", "Skeleton", () => new SkeletonPage().Render()),
        ("/spinner", "Spinner", () => new SpinnerPage().Render()),
        ("/switch", "Switch", () => new SwitchPage().Render()),
        ("/table", "Table", () => new TablePage().Render()),
        ("/tabs", "Tabs", () => new TabsPage().Render()),
        ("/textarea", "Textarea", () => new TextareaPage().Render()),
        ("/toast", "Toast", () => new ToastPage().Render()),
        ("/toggle", "Toggle", () => new TogglePage().Render()),
        ("/togglegroup", "Toggle Group", () => new ToggleGroupPage().Render()),
        ("/tooltip", "Tooltip", () => new TooltipPage().Render()),
        ("/virtualtable", "Virtual Table", () => new VirtualTablePage().Render()),
    ];

    // The key is the file's name without "Example", lower-case; ShowcaseData has its source.
    private static readonly (string Key, string Title, string Description, Func<Component> View)[] Examples =
    [
        ("login", "Sign in", "A form with validation, an answer from the server, and a link to get a new password.", () => new LoginExample()),
        ("dashboard", "Dashboard", "Key figures, a chart and a table with a menu on every row.", () => new DashboardExample()),
        ("customers", "Customers", "A sidebar, and a table to sort, search and filter by date, with several rows changed at once.", () => new CustomersExample()),
        ("settings", "Settings", "Tabs with a profile form, notifications, and an action that asks first.", () => new SettingsExample()),
        ("tasks", "Tasks", "A list to add to, filter and tick off, where removing can be undone.", () => new TasksExample()),
    ];

    private static readonly (string Path, string Title)[] TopPages =
    [
        ("/docs", "Docs"),
        ("/components", "Components"),
        ("/examples", "Examples"),
        ("/themes", "Themes"),
        ("/charts", "Charts"),
    ];

    private const string LinkClasses = "rounded-md px-3 py-1.5 text-sm transition-colors hover:bg-accent hover:text-accent-foreground ";

    private const string Repository = "https://github.com/matengo/NetWasm.UI.Kit";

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
                    Class("sticky top-0 z-10 flex h-14 items-center gap-1 border-b bg-background/95 px-4 backdrop-blur sm:gap-2 md:px-6"),
                    new MobileNav { ChildContent = new Slot(() => Spread(MobileLinks())) },
                    Link("/", Class("font-semibold whitespace-nowrap"), "NetWasm.UI Kit"),
                    Span(Class("hidden text-xs text-muted-foreground xl:inline"), ShowcaseData.Version),
                    Nav(
                        Attr("aria-label", "Main"),
                        Class("ms-4 hidden items-center gap-1 lg:flex"),
                        Spread(TopLinks())),
                    Div(Class("flex-1")),
                    new ThemePicker(),
                    A(Href(Repository), Class("hidden px-2 text-sm text-muted-foreground hover:text-foreground lg:inline"), "GitHub"),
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
                    Attr("class", () => "mx-auto flex gap-10 px-4 md:px-6 " + (Path == "/" ? "max-w-[100rem]" : "max-w-6xl")),
                    El("aside",
                        Attr("class", () => HasSidebar(Path) ? "sticky top-14 hidden h-[calc(100vh-3.5rem)] w-48 shrink-0 overflow-y-auto py-8 lg:block" : "hidden"),
                        Nav(
                            Attr("aria-label", "Docs"),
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
                Route("/docs", () => new DocsPage().Render(), title: "Getting started - NetWasm.UI Kit"),
                Route("/docs/agents", () => new AgentsPage().Render(), title: "AI agents - NetWasm.UI Kit"),
                Route("/components", () => new ComponentsPage { Items = ComponentItems() }.Render(), title: "Components - NetWasm.UI Kit"),
                Route("/examples", () => new ExamplesPage { Items = ExampleItems() }.Render(), title: "Examples - NetWasm.UI Kit"),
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

    private static string Path => Router.Current?.PathName ?? "/";

    // The front page, the examples, the themes and the charts use the whole width.
    private static bool HasSidebar(string path) =>
        path != "/" && path != "/themes" && path != "/charts" && path != "/examples" && !path.StartsWith("/examples/", StringComparison.Ordinal);

    private static bool IsComponentPage(string path) => Array.Exists(Pages, p => p.Path == path);

    private static (string Path, string Title, string Description)[] ComponentItems() =>
        Array.ConvertAll(Pages, p => (p.Path, p.Title, ShowcaseData.Component(p.Path[1..])?.Description ?? ""));

    private static (string Path, string Title, string Description, Func<Component> View)[] ExampleItems() =>
        Array.ConvertAll(Examples, e => ("/examples/" + e.Key, e.Title, e.Description, e.View));

    private static Content[] TopLinks() => Array.ConvertAll(TopPages, p => (Content)TopLink(p.Path, p.Title));

    private static Content[] MobileLinks()
    {
        var links = new List<Content>();
        foreach (var (path, title) in TopPages)
        {
            links.Add(SideLink(path, title));
        }

        links.Add(A(Href(Repository), Class(LinkClasses + "text-muted-foreground"), "GitHub"));
        links.Add(SideHeading("Examples"));
        foreach (var (key, title, _, _) in Examples)
        {
            links.Add(SideLink("/examples/" + key, title));
        }

        links.AddRange(SideLinks());
        return [.. links];
    }

    private static Content[] SideLinks()
    {
        var links = new List<Content>
        {
            SideHeading("Guide"),
            SideLink("/docs", "Getting started"),
            SideLink("/docs/agents", "AI agents"),
            SideLink("/icons", "Icons"),
            SideHeading("Components"),
        };
        foreach (var (path, title, _) in Pages)
        {
            links.Add(SideLink(path, title));
        }

        return [.. links];
    }

    private static Element TopLink(string path, string title)
    {
        Func<bool> active = () => Router.Current is { } r && (r.IsActive(path) || (path == "/components" && IsComponentPage(r.PathName)));
        return Link(
            path,
            Attr("class", () => LinkClasses + (active() ? "font-medium text-foreground" : "text-muted-foreground")),
            Attr("aria-current", () => !active() ? null : Path == path ? "page" : "true"),
            title);
    }

    private static Element SideHeading(string text) =>
        P(Class("mt-4 mb-1 px-3 text-xs font-medium text-muted-foreground"), text);

    // Not Html.NavLink: its active class would be replaced by a Class(...) passed next to it.
    private static Element SideLink(string path, string title)
    {
        Func<bool> active = () => Router.Current is { } r && r.IsActive(path, exact: true);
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
            Link("/", Class("underline"), "Go to the first page"));
}
