using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A table made from a list, with sorting, searching, pages and rows to select. Describe the columns with
/// <see cref="DataColumn{T}"/>; every row must be a different object.
/// </summary>
/// <remarks>
/// All of it happens in the browser, on the rows it is given. For rows that a server sorts and pages, compose a
/// <see cref="Table"/> and a <see cref="Pagination"/> instead.
/// </remarks>
public sealed class DataTable<T> : Component
    where T : notnull
{
    /// <summary>The columns, in the order they are shown.</summary>
    public IReadOnlyList<DataColumn<T>> Columns { get; set; } = Array.Empty<DataColumn<T>>();

    /// <summary>The rows, in the order they have until the user sorts them.</summary>
    public Prop<IReadOnlyList<T>> Rows { get; set; } = new(Array.Empty<T>());

    /// <summary>What the table shows, for screen readers.</summary>
    public string Label { get; set; } = "Table";

    /// <summary>What to search the rows for (<c>@bind-Query</c>), for an input of your own.</summary>
    public Signal<string>? Query { get; set; }

    /// <summary>Shows a search input above the table.</summary>
    public bool ShowSearch { get; set; }

    /// <summary>The name of the search input, also shown in it while it is empty.</summary>
    public string SearchLabel { get; set; } = "Search";

    /// <summary>Content next to the search input, such as filters and buttons.</summary>
    public Slot? Toolbar { get; set; }

    /// <summary>How many rows there are on a page. 0 shows them all.</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>The selected rows (<c>@bind-Selected</c>). When it is set, every row has a checkbox.</summary>
    public Signal<IReadOnlyList<T>>? Selected { get; set; }

    /// <summary>The name of the checkbox of a row, for screen readers. Null uses the text of the first column.</summary>
    public Func<T, string>? SelectLabel { get; set; }

    /// <summary>The name of the checkbox that selects all rows on the page, for screen readers.</summary>
    public string SelectAllLabel { get; set; } = "Select all rows on this page";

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

    /// <summary>The accessible name of the navigation between pages.</summary>
    public string PaginationLabel { get; set; } = "Pages";

    /// <summary>The text of the button to the previous page.</summary>
    public string PreviousLabel { get; set; } = "Previous";

    /// <summary>The text of the button to the next page.</summary>
    public string NextLabel { get; set; } = "Next";

    /// <summary>What screen readers say before the number of a page.</summary>
    public string PageLabel { get; set; } = "Page";

    protected override Node Build()
    {
        var rows = Rows;
        var query = Query ?? new Signal<string>("");
        var sort = new Signal<DataSort>(new DataSort(-1, false));
        var page = new Signal<int>(1);

        var found = new Computed<IReadOnlyList<T>>(() => DataTableParts.Find(Columns, rows.Value, query.Value, sort.Value));
        var pageCount = new Computed<int>(() => PageSize <= 0 ? 1 : Math.Max(1, (found.Value.Count + PageSize - 1) / PageSize));
        var shown = new Computed<IReadOnlyList<T>>(() => PageOf(found.Value, Math.Min(page.Value, pageCount.Value)));

        var lastQuery = query.Peek();
        _ = new Effect(() =>
        {
            if (query.Value != lastQuery)
            {
                lastQuery = query.Value;
                page.Value = 1;
            }
            else if (page.Value > pageCount.Value)
            {
                page.Value = pageCount.Value;
            }
        });

        return Div(
            Attr("data-slot", "data-table"),
            Splat(Attributes, "flex w-full min-w-0 flex-col gap-4"),
            ShowSearch || Toolbar is not null ? Bar(query) : Spread(),
            Div(
                Class("overflow-hidden rounded-md border"),
                new Table
                {
                    Label = Label,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new TableHeader { ChildContent = new Slot(() => new Content[] { HeaderRow(sort, page, shown) }) },
                        new TableBody
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                Each(() => shown.Value, row => row, Row),
                                When(() => shown.Value.Count == 0, EmptyRow),
                            }),
                        },
                    }),
                }),
            Div(
                Class("flex flex-wrap items-center justify-between gap-x-4 gap-y-2"),
                P(
                    Attr("data-slot", "data-table-count"),
                    Attr("role", "status"),
                    Class("text-sm text-muted-foreground"),
                    Text(() => Selected is { } selected && selected.Value.Count > 0
                        ? SelectedText(selected.Value.Count) + " · " + CountText(found.Value.Count)
                        : CountText(found.Value.Count))),
                Div(When(
                    () => pageCount.Value > 1,
                    () => new Pagination
                    {
                        Page = page,
                        PageCount = new Prop<int>(() => pageCount.Value),
                        Label = PaginationLabel,
                        PreviousLabel = PreviousLabel,
                        NextLabel = NextLabel,
                        PageLabel = PageLabel,
                    }.Render()))));
    }

    private Element Bar(Signal<string> query) => Div(
        Attr("data-slot", "data-table-toolbar"),
        Class("flex flex-wrap items-center gap-2"),
        ShowSearch
            ? new Input { Value = query, Attributes = [Type("search"), Attr("aria-label", SearchLabel), Attr("placeholder", SearchLabel), Class("max-w-xs")] }
            : Spread(),
        Toolbar is null ? Spread() : Toolbar);

    private Node HeaderRow(Signal<DataSort> sort, Signal<int> page, Computed<IReadOnlyList<T>> shown)
    {
        var cells = new List<Content>();
        if (Selected is { } selected)
        {
            cells.Add(new TableHead
            {
                Attributes = [Class("w-10 ps-3")],
                ChildContent = new Slot(() => new Content[] { SelectAll(selected, shown) }),
            });
        }

        for (var i = 0; i < Columns.Count; i++)
        {
            cells.Add(DataTableParts.Head(Columns[i], i, sort, "", () => page.Value = 1));
        }

        if (RowActions is not null)
        {
            cells.Add(new TableHead { Attributes = [Class("w-10")], ChildContent = new Slot(() => new Content[] { Span(Class("sr-only"), RowActionsLabel) }) });
        }

        return new TableRow { ChildContent = new Slot(() => cells.ToArray()) }.Render();
    }

    private Node Row(T row)
    {
        var cells = new List<Content>();
        Func<string?> state = () => null;
        if (Selected is { } selected)
        {
            var isSelected = new Signal<bool>(false);
            _ = new Effect(() => isSelected.Value = IndexOf(selected.Value, row) >= 0);
            state = () => isSelected.Value ? "selected" : null;
            var label = SelectLabel is { } name ? name(row) : Columns.Count > 0 ? Columns[0].Text(row) : "";
            cells.Add(new TableCell
            {
                Attributes = [Class("ps-3")],
                ChildContent = new Slot(() => new Content[]
                {
                    new Checkbox
                    {
                        Checked = isSelected,
                        OnCheckedChange = on => Select(selected, new[] { row }, on),
                        Attributes = [Attr("aria-label", label)],
                    },
                }),
            });
        }

        foreach (var column in Columns)
        {
            cells.Add(new TableCell
            {
                Attributes = [Class(column.AlignClass + " px-3")],
                ChildContent = new Slot(() => new Content[] { column.Cell is { } cell ? cell(row) : Text(column.Text(row)) }),
            });
        }

        if (RowActions is { } actions)
        {
            cells.Add(new TableCell { Attributes = [Class("pe-3 text-end")], ChildContent = new Slot(() => new Content[] { actions.With(row) }) });
        }

        return new TableRow { Attributes = [Attr("data-state", state)], ChildContent = new Slot(() => cells.ToArray()) }.Render();
    }

    private Node EmptyRow() => new TableRow
    {
        Attributes = [Class("hover:bg-transparent")],
        ChildContent = new Slot(() => new Content[]
        {
            new TableCell
            {
                Attributes =
                [
                    Attr("colspan", (Columns.Count + (Selected is null ? 0 : 1) + (RowActions is null ? 0 : 1)).ToString()),
                    Class("h-24 text-center text-muted-foreground"),
                ],
                ChildContent = new Slot(() => new Content[] { Empty is null ? Text(EmptyText) : Empty }),
            },
        }),
    }.Render();

    private Checkbox SelectAll(Signal<IReadOnlyList<T>> selected, Computed<IReadOnlyList<T>> shown)
    {
        var count = new Computed<int>(() =>
        {
            var n = 0;
            foreach (var row in shown.Value)
            {
                n += IndexOf(selected.Value, row) >= 0 ? 1 : 0;
            }

            return n;
        });
        var all = new Signal<bool>(false);
        _ = new Effect(() => all.Value = count.Value > 0 && count.Value == shown.Value.Count);
        return new Checkbox
        {
            Checked = all,
            Indeterminate = new Prop<bool>(() => count.Value > 0 && count.Value < shown.Value.Count),
            OnCheckedChange = on => Select(selected, shown.Peek(), on),
            Attributes = [Attr("aria-label", SelectAllLabel)],
        };
    }

    private static void Select(Signal<IReadOnlyList<T>> selected, IReadOnlyList<T> rows, bool on)
    {
        var next = new List<T>(selected.Peek());
        foreach (var row in rows)
        {
            next.Remove(row);
            if (on)
            {
                next.Add(row);
            }
        }

        selected.Value = next;
    }

    private static int IndexOf(IReadOnlyList<T> rows, T row)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(rows[i], row))
            {
                return i;
            }
        }

        return -1;
    }

    private IReadOnlyList<T> PageOf(IReadOnlyList<T> rows, int page)
    {
        if (PageSize <= 0)
        {
            return rows;
        }

        var shown = new List<T>();
        for (var i = (page - 1) * PageSize; i < rows.Count && shown.Count < PageSize; i++)
        {
            shown.Add(rows[i]);
        }

        return shown;
    }
}

/// <summary>What the tables made from columns have in common.</summary>
internal static class DataTableParts
{
    /// <summary>The name of a column, with a button to sort by it. Sorting goes up, then down, then back to the order the rows came in.</summary>
    public static TableHead Head<T>(DataColumn<T> column, int index, Signal<DataSort> sort, string classes, Action sorted)
    {
        classes = (column.AlignClass + " " + column.Width + " " + classes).Trim();
        if (!column.Sortable)
        {
            return new TableHead { Attributes = [Class(classes + " px-3")], ChildContent = new Slot(() => new Content[] { Text(column.Title) }) };
        }

        return new TableHead
        {
            Attributes =
            [
                Class(classes),
                Attr("aria-sort", () => sort.Value.Column != index ? "none" : sort.Value.Descending ? "descending" : "ascending"),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                Html.Button(
                    Type("button"),
                    Attr("data-slot", "data-table-sort"),
                    OnClick(() =>
                    {
                        var now = sort.Peek();
                        sort.Value = now.Column != index ? new DataSort(index, false) : now.Descending ? new DataSort(-1, false) : new DataSort(index, true);
                        sorted();
                    }),
                    Class("group/sort inline-flex h-8 items-center gap-1.5 rounded-md px-1 outline-none transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50"),
                    column.Title,
                    new Icon
                    {
                        Of = new Prop<IconData>(() => sort.Value.Column != index ? Lucide.ChevronsUpDown : sort.Value.Descending ? Lucide.ArrowDown : Lucide.ArrowUp),
                        Attributes = [Class("size-3.5 text-muted-foreground")],
                    }),
            }),
        };
    }

    /// <summary>The rows that have the query in a column, in the order of the sorting.</summary>
    public static IReadOnlyList<T> Find<T>(IReadOnlyList<DataColumn<T>> columns, IReadOnlyList<T> rows, string query, DataSort sort)
    {
        var found = new List<T>();
        var all = query.Trim().Length == 0;
        foreach (var row in rows)
        {
            if (all || IsMatch(columns, row, query))
            {
                found.Add(row);
            }
        }

        if (sort.Column < 0)
        {
            return found;
        }

        // List.Sort can swap rows that are equal, so the place a row had decides between those.
        var column = columns[sort.Column];
        var order = new List<int>();
        for (var i = 0; i < found.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) =>
        {
            var result = column.Order(found[a], found[b]);
            return result == 0 ? a - b : sort.Descending ? -result : result;
        });

        var sorted = new List<T>();
        foreach (var i in order)
        {
            sorted.Add(found[i]);
        }

        return sorted;
    }

    private static bool IsMatch<T>(IReadOnlyList<DataColumn<T>> columns, T row, string query)
    {
        foreach (var column in columns)
        {
            if (column.Searchable && DataTableText.Matches(column.Text(row), query))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>Which column of a <see cref="DataTable{T}"/> is sorted (-1 for none), and which way.</summary>
internal readonly struct DataSort(int column, bool descending) : IEquatable<DataSort>
{
    public int Column => column;

    public bool Descending => descending;

    public bool Equals(DataSort other) => Column == other.Column && Descending == other.Descending;

    public override bool Equals(object? obj) => obj is DataSort other && Equals(other);

    public override int GetHashCode() => (Column * 2) + (Descending ? 1 : 0);
}

/// <summary>A column of a <see cref="DataTable{T}"/>: its title, and the text it has for a row.</summary>
public sealed class DataColumn<T>(string title, Func<T, string> text)
{
    /// <summary>The name of the column.</summary>
    public string Title => title;

    /// <summary>The text for a row. It is what is shown, searched and sorted by unless the other settings say otherwise.</summary>
    public Func<T, string> Text => text;

    /// <summary>What to show for a row instead of its text, such as a Badge.</summary>
    public Func<T, Node>? Cell { get; set; }

    /// <summary><c>start</c>, <c>center</c> or <c>end</c>. Use end for numbers.</summary>
    public string Align { get; set; } = "start";

    /// <summary>A class for the width of the column, such as <c>w-40</c>. The columns without one share the rest.</summary>
    public string Width { get; set; } = "";

    /// <summary>Lets the user sort by the column.</summary>
    public bool Sortable { get; set; } = true;

    /// <summary>The number to sort by, for amounts and for dates (their <c>Ticks</c>).</summary>
    public Func<T, double>? SortBy { get; set; }

    /// <summary>Compares two rows when sorting, for an order that neither the text nor a number gives.</summary>
    public Comparison<T>? Compare { get; set; }

    /// <summary>Lets the search find the text of the column.</summary>
    public bool Searchable { get; set; } = true;

    internal string AlignClass => Align switch
    {
        "center" => "text-center",
        "end" => "text-end tabular-nums",
        _ => "",
    };

    internal int Order(T a, T b)
    {
        if (Compare is { } compare)
        {
            return compare(a, b);
        }

        return SortBy is { } by ? by(a).CompareTo(by(b)) : OrderOfText(Text(a), Text(b));
    }

    private static int OrderOfText(string a, string b)
    {
        for (var i = 0; i < a.Length && i < b.Length; i++)
        {
            var difference = DataTableText.Fold(a[i]) - DataTableText.Fold(b[i]);
            if (difference != 0)
            {
                return difference;
            }
        }

        return a.Length - b.Length;
    }
}

/// <summary>
/// Compares text without case, for the letters of Western European languages (a-z, å, é, ø, ü, …). Others must match
/// exactly, which keeps the Unicode tables out of the app.
/// </summary>
internal static class DataTableText
{
    /// <summary>Whether the text contains the query, ignoring spaces around the query.</summary>
    public static bool Matches(string text, string query)
    {
        query = query.Trim();
        for (var start = 0; start + query.Length <= text.Length; start++)
        {
            var i = 0;
            while (i < query.Length && Fold(text[start + i]) == Fold(query[i]))
            {
                i++;
            }

            if (i == query.Length)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The lower-case letter.</summary>
    public static char Fold(char c) =>
        c is (>= 'A' and <= 'Z') or (>= '\u00C0' and <= '\u00DE' and not '\u00D7') ? (char)(c + 32) : c;
}
