using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Rows and columns, in native table elements. Compose it from <see cref="TableHeader"/>, <see cref="TableBody"/>,
/// <see cref="TableFooter"/>, <see cref="TableRow"/>, <see cref="TableHead"/>, <see cref="TableCell"/> and
/// <see cref="TableCaption"/>. It scrolls sideways when there is no room. For sorting, searching and pages, use DataTable.
/// </summary>
public sealed class Table : Component
{
    /// <summary>What the table shows, for screen readers. It also lets the keyboard scroll a table that is wider than its place.</summary>
    public string? Label { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "table-container"),
        Label is null ? Spread() : Spread(Attr("role", "region"), Attr("aria-label", Label), Attr("tabindex", "0")),
        Class("relative w-full overflow-x-auto rounded-md outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"),
        Html.Table(
            Attr("data-slot", "table"),
            Splat(Attributes, "w-full caption-bottom text-sm"),
            ChildContent is null ? Spread() : ChildContent));
}

/// <summary>The rows with the names of the columns.</summary>
public sealed class TableHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Thead(
        Attr("data-slot", "table-header"),
        Splat(Attributes, "[&_tr]:border-b"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The rows with data.</summary>
public sealed class TableBody : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Tbody(
        Attr("data-slot", "table-body"),
        Splat(Attributes, "[&_tr:last-child]:border-0"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>Rows at the end, such as a total.</summary>
public sealed class TableFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => El(
        "tfoot",
        Attr("data-slot", "table-footer"),
        Splat(Attributes, "border-t bg-muted/50 font-medium [&_tr:last-child]:border-0"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>One row. With <c>data-state="selected"</c> it is marked.</summary>
public sealed class TableRow : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Tr(
        Attr("data-slot", "table-row"),
        Splat(Attributes, "border-b transition-colors hover:bg-muted/50 data-[state=selected]:bg-muted"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The name of a column, or of a row with <c>scope="row"</c>.</summary>
public sealed class TableHead : Component
{
    public Slot? ChildContent { get; set; }

    // text-start would win over the caller's text-end, which comes before it in Tailwind's stylesheet.
    protected override Node Build() => Th(
        Attr("data-slot", "table-head"),
        Attr("scope", "col"),
        Splat(Attributes, "h-10 px-2 [text-align:start] align-middle font-medium whitespace-nowrap text-foreground"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>One value.</summary>
public sealed class TableCell : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Td(
        Attr("data-slot", "table-cell"),
        Splat(Attributes, "p-2 align-middle whitespace-nowrap"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>What the table shows, in a line under it.</summary>
public sealed class TableCaption : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => El(
        "caption",
        Attr("data-slot", "table-caption"),
        Splat(Attributes, "mt-4 text-sm text-muted-foreground"),
        ChildContent is null ? Spread() : ChildContent);
}
