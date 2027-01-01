using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Contrib;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A table for thousands of rows. It scrolls under its header instead of having pages, and only the rows in view are in
/// the page. Describe the columns with <see cref="DataColumn{T}"/>; every row must be a different object.
/// </summary>
/// <remarks>
/// It is 24rem high unless a class says otherwise, such as <c>h-full</c>, and lower when its rows need less. The browser's
/// own search and printing only find the rows in view, so use <see cref="DataTable{T}"/> for what fits on a few pages.
/// </remarks>
public sealed class VirtualTable<T> : Component
    where T : notnull
{
    /// <summary>The columns, in the order they are shown. They share the width, apart from those with a <c>Width</c>.</summary>
    public IReadOnlyList<DataColumn<T>> Columns { get; set; } = Array.Empty<DataColumn<T>>();

    /// <summary>The rows, in the order they have until the user sorts them.</summary>
    public Prop<IReadOnlyList<T>> Rows { get; set; } = new(Array.Empty<T>());

    /// <summary>What identifies a row, such as its id, when a changed row is a new object. Null uses the row itself.</summary>
    public Func<T, object>? Key { get; set; }

    /// <summary>What the table shows, for screen readers.</summary>
    public string Label { get; set; } = "Table";

    /// <summary>How high a row is, in pixels, before it has been shown. It only has to be about right.</summary>
    public double RowHeight { get; set; } = 37;

    /// <summary>What to search the rows for (<c>@bind-Query</c>), for an input of your own.</summary>
    public Signal<string>? Query { get; set; }

    /// <summary>Shows a search input above the table.</summary>
    public bool ShowSearch { get; set; }

    /// <summary>The name of the search input, also shown in it while it is empty.</summary>
    public string SearchLabel { get; set; } = "Search";

    /// <summary>Content next to the search input, such as filters and buttons.</summary>
    public Slot? Toolbar { get; set; }

    /// <summary>
    /// The selected rows (<c>@bind-Selected</c>). When it is set, every row has a checkbox. A changed row with the same
    /// <see cref="Key"/> stays selected; this then still has the object that was selected.
    /// </summary>
    public Signal<IReadOnlyList<T>>? Selected { get; set; }

    /// <summary>The name of the checkbox of a row, for screen readers. Null uses the text of the first column.</summary>
    public Func<T, string>? SelectLabel { get; set; }

    /// <summary>The name of the checkbox that selects all rows that the search finds, for screen readers.</summary>
    public string SelectAllLabel { get; set; } = "Select all rows";

    /// <summary>Content at the end of every row, such as a menu.</summary>
    public Slot<T>? RowActions { get; set; }

    /// <summary>The name of the column with <see cref="RowActions"/>, for screen readers.</summary>
    public string RowActionsLabel { get; set; } = "Actions";

    /// <summary>What it says when there are no rows to show.</summary>
    public string EmptyText { get; set; } = "Nothing found.";

    /// <summary>Content to show instead of <see cref="EmptyText"/>.</summary>
    public Slot? Empty { get; set; }

    /// <summary>The text about how many rows there are.</summary>
    public Func<int, string> CountText { get; set; } = count => count == 1 ? "1 row" : count.ToString() + " rows";

    /// <summary>The text about how many rows are selected, shown when some are.</summary>
    public Func<int, string> SelectedText { get; set; } = count => count.ToString() + " selected";

    protected override Node Build()
    {
        var rows = Rows;
        var query = Query ?? new Signal<string>("");
        var sort = new Signal<DataSort>(new DataSort(-1, false));
        var found = new Computed<IReadOnlyList<T>>(() => DataTableParts.Find(Columns, rows.Value, query.Value, sort.Value));

        // With every row selected, looking through the list for each row would take too long.
        var selected = new Computed<HashSet<object>>(() => Selected is null ? new HashSet<object>() : Keys(Selected.Value));

        var list = new VirtualList<T>
        {
            Items = () => found.Value,
            Key = Key,
            Label = Label,
            Layout = VirtualLayout.Table,
            DefaultSize = RowHeight,
            TableHeader = new Slot(() => new Content[] { HeaderRow(sort, found, selected) }),
            Row = new Slot<T>(row => new Content[] { Row(row, selected) }),
            EmptyContent = new Slot(() => new Content[]
            {
                Div(
                    Attr("data-slot", "virtual-table-empty"),
                    Class("flex min-h-24 items-center justify-center p-2 text-center text-sm text-muted-foreground"),
                    Empty is null ? Text(EmptyText) : Empty),
            }),
            Attributes =
            [
                Attr("data-slot", "virtual-table-rows"),
                Class("isolate min-h-0 rounded-md border bg-background outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 scroll-pt-10 [&>table]:w-full [&>table]:table-fixed [&>table]:text-sm " + MinWidth),
            ],
        };

        // Other rows, or another order, are read from the start, wherever the old ones were scrolled to.
        var last = (query.Peek(), sort.Peek());
        _ = new Effect(() =>
        {
            var now = (query.Value, sort.Value);
            if (now.Item1 != last.Item1 || !now.Item2.Equals(last.Item2))
            {
                last = now;
                Scheduler.AfterFlush(() =>
                {
                    if (list.Count > 0)
                    {
                        list.ScrollToIndex(0);
                    }
                });
            }
        });

        return Div(
            Attr("data-slot", "virtual-table"),
            // :where gives way to the caller's height, whichever class comes first in the stylesheet.
            Splat(Attributes, "flex w-full min-w-0 flex-col gap-4 [:where(&)]:h-96"),
            ShowSearch || Toolbar is not null ? Bar(query) : Spread(),
            list,
            P(
                Attr("data-slot", "virtual-table-count"),
                Attr("role", "status"),
                Class("text-sm text-muted-foreground"),
                Text(() => Selected is { } chosen && chosen.Value.Count > 0
                    ? SelectedText(chosen.Value.Count) + " · " + CountText(found.Value.Count)
                    : CountText(found.Value.Count))));
    }

    // Narrower than this, the table scrolls sideways.
    private string MinWidth => Columns.Count switch
    {
        <= 2 => "",
        <= 5 => "[&>table]:min-w-[40rem]",
        _ => "[&>table]:min-w-[64rem]",
    };

    private Element Bar(Signal<string> query) => Div(
        Attr("data-slot", "virtual-table-toolbar"),
        Class("flex flex-wrap items-center gap-2"),
        ShowSearch
            ? new Input { Value = query, Attributes = [Type("search"), Attr("aria-label", SearchLabel), Attr("placeholder", SearchLabel), Class("max-w-xs")] }
            : Spread(),
        Toolbar is null ? Spread() : Toolbar);

    private TableRow HeaderRow(Signal<DataSort> sort, Computed<IReadOnlyList<T>> found, Computed<HashSet<object>> selected)
    {
        // A border would scroll away with the rows, so the line is a shadow.
        const string Sticky = "sticky top-0 z-10 bg-background shadow-[inset_0_-1px_0_var(--border)]";
        var cells = new List<Content>();
        if (Selected is not null)
        {
            cells.Add(new TableHead
            {
                Attributes = [Class("w-10 ps-3 " + Sticky)],
                ChildContent = new Slot(() => new Content[] { SelectAll(found, selected) }),
            });
        }

        for (var i = 0; i < Columns.Count; i++)
        {
            cells.Add(DataTableParts.Head(Columns[i], i, sort, Sticky, () => { }));
        }

        if (RowActions is not null)
        {
            cells.Add(new TableHead { Attributes = [Class("w-14 " + Sticky)], ChildContent = new Slot(() => new Content[] { Span(Class("sr-only"), RowActionsLabel) }) });
        }

        return new TableRow { Attributes = [Class("hover:bg-transparent")], ChildContent = new Slot(() => cells.ToArray()) };
    }

    // The list makes the row's element, which takes the attributes here.
    private Content Row(T row, Computed<HashSet<object>> selected)
    {
        var cells = new List<Content>
        {
            Attr("data-slot", "table-row"),
            Class("border-b transition-colors hover:bg-muted/50 data-[state=selected]:bg-muted"),
        };
        if (Selected is not null)
        {
            var key = KeyOf(row);
            var isSelected = new Signal<bool>(false);
            _ = new Effect(() => isSelected.Value = selected.Value.Contains(key));
            cells.Add(Attr("data-state", () => isSelected.Value ? "selected" : null));
            var label = SelectLabel is { } name ? name(row) : Columns.Count > 0 ? Columns[0].Text(row) : "";
            cells.Add(new TableCell
            {
                Attributes = [Class("ps-3")],
                ChildContent = new Slot(() => new Content[]
                {
                    new Checkbox
                    {
                        Checked = isSelected,
                        OnCheckedChange = on => Select(new[] { row }, on),
                        Attributes = [Attr("aria-label", label)],
                    },
                }),
            });
        }

        foreach (var column in Columns)
        {
            cells.Add(new TableCell
            {
                Attributes = [Class((column.AlignClass + " truncate px-3").Trim())],
                ChildContent = new Slot(() => new Content[] { column.Cell is { } cell ? cell(row) : Text(column.Text(row)) }),
            });
        }

        if (RowActions is { } actions)
        {
            cells.Add(new TableCell { Attributes = [Class("pe-3 text-end")], ChildContent = new Slot(() => new Content[] { actions.With(row) }) });
        }

        return Spread(cells.ToArray());
    }

    private Checkbox SelectAll(Computed<IReadOnlyList<T>> found, Computed<HashSet<object>> selected)
    {
        var count = new Computed<int>(() =>
        {
            var n = 0;
            if (selected.Value.Count > 0)
            {
                foreach (var row in found.Value)
                {
                    n += selected.Value.Contains(KeyOf(row)) ? 1 : 0;
                }
            }

            return n;
        });
        var all = new Signal<bool>(false);
        _ = new Effect(() => all.Value = count.Value > 0 && count.Value == found.Value.Count);
        return new Checkbox
        {
            Checked = all,
            Indeterminate = new Prop<bool>(() => count.Value > 0 && count.Value < found.Value.Count),
            OnCheckedChange = on => Select(found.Peek(), on),
            Attributes = [Attr("aria-label", SelectAllLabel)],
        };
    }

    private object KeyOf(T row) => Key is { } key ? key(row) : row;

    private HashSet<object> Keys(IReadOnlyList<T> rows)
    {
        var keys = new HashSet<object>();
        foreach (var row in rows)
        {
            keys.Add(KeyOf(row));
        }

        return keys;
    }

    private void Select(IReadOnlyList<T> rows, bool on)
    {
        var changed = Keys(rows);
        var next = new List<T>();
        foreach (var row in Selected!.Peek())
        {
            if (!changed.Contains(KeyOf(row)))
            {
                next.Add(row);
            }
        }

        if (on)
        {
            next.AddRange(rows);
        }

        Selected.Value = next;
    }
}
