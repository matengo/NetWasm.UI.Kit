using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Tests;

/// <summary>VirtualTable, Feed and MessageList: what they add to the lists of NwUi.Contrib.Virtualization.</summary>
public class VirtualizationTests
{
    private sealed record Row(int Id, string Name);

    private static readonly DataColumn<Row>[] Columns = [new("Name", r => r.Name), new("Id", r => r.Id.ToString()) { SortBy = r => r.Id }];

    private static List<Row> Rows(int count, int first = 0) => [.. Enumerable.Range(first, count).Select(i => new Row(i, "row " + i))];

    private static TestElement Scroller(TestRenderer r, double height = 400)
    {
        var scroller = r.Find("[data-virtual-list]");
        r.SetRect(scroller, new Rect(0, 0, 400, height));
        return scroller;
    }

    // A list held at its end only lets go for the user's own input.
    private static void UserScrolls(TestRenderer r, TestElement scroller, double top)
    {
        r.Dispatch(scroller, new DomEvent("wheel"));
        r.Scroll(scroller, 0, top);
    }

    private static List<TestElement> Shown(TestRenderer r) => [.. r.FindAll("tbody tr[data-index]")];

    [Fact]
    public void Virtual_table_only_has_the_rows_in_view_and_starts_over_for_another_search_or_order()
    {
        using var r = TestRenderer.Render(new VirtualTable<Row> { Columns = Columns, Rows = new(Rows(10_000)), ShowSearch = true, RowHeight = 40 });
        var scroller = Scroller(r);
        Assert.InRange(Shown(r).Count, 10, 60);
        Assert.Equal("10000 rows", r.Find("[role=status]").Text);

        r.Scroll(scroller, 0, 200_000);
        Assert.DoesNotContain(Shown(r), row => row.Text.StartsWith("row 0", StringComparison.Ordinal));

        r.Click(r.FindAll("[data-slot=data-table-sort]")[1]);
        r.Click(r.FindAll("[data-slot=data-table-sort]")[1]);
        Assert.Equal(0, scroller.ScrollTop);
        Assert.Equal("row 99999999", Shown(r)[0].Text);

        r.Scroll(scroller, 0, 200_000);
        r.Input(r.Find("input"), "ROW 12");
        Assert.Equal(0, scroller.ScrollTop);
        Assert.Equal("111 rows", r.Find("[role=status]").Text);

        r.Input(r.Find("input"), "zeta");
        Assert.Empty(Shown(r));
        Assert.Equal("Nothing found.", r.Find("[data-slot=virtual-table-empty]").Text);
    }

    [Fact]
    public void Virtual_table_stays_where_it_is_when_its_rows_change()
    {
        var rows = new Signal<IReadOnlyList<Row>>(Rows(1000));
        using var r = TestRenderer.Render(new VirtualTable<Row> { Columns = Columns, Rows = rows, RowHeight = 40 });
        var scroller = Scroller(r);
        r.Scroll(scroller, 0, 20_000);

        rows.Value = [.. rows.Value, .. Rows(5, 1000)];

        Assert.Equal(20_000, scroller.ScrollTop);
    }

    [Fact]
    public void Virtual_table_selects_a_row_or_all_that_the_search_finds()
    {
        var rows = Rows(1000);
        var selected = new Signal<IReadOnlyList<Row>>([rows[500]]);
        using var r = TestRenderer.Render(new VirtualTable<Row> { Columns = Columns, Rows = new(rows), Selected = selected, ShowSearch = true });
        Scroller(r);
        var all = r.Find("thead input");

        Assert.Equal("row 1", Shown(r)[1].Find("input").GetAttribute("aria-label"));
        r.Dispatch(Shown(r)[1].Find("input"), new DomEvent("change", isChecked: true));
        Assert.Equal([rows[500], rows[1]], selected.Value);
        // The attributes end up on the row that the list makes.
        Assert.Equal("selected", Shown(r)[1].GetAttribute("data-state"));
        Assert.Equal("table-row", Shown(r)[1].GetAttribute("data-slot"));
        Assert.Null(Shown(r)[0].GetAttribute("data-state"));
        Assert.Equal("unchecked", all.GetAttribute("data-state"));

        r.Input(r.Find("[type=search]"), "row 99");
        r.Dispatch(all, new DomEvent("change", isChecked: true));
        Assert.Equal(13, selected.Value.Count);
        Assert.Equal("checked", all.GetAttribute("data-state"));
        Assert.Equal("13 selected · 11 rows", r.Find("[role=status]").Text);

        r.Dispatch(all, new DomEvent("change", isChecked: false));
        Assert.Equal([rows[500], rows[1]], selected.Value);
    }

    [Fact]
    public void Virtual_table_keeps_a_changed_row_with_the_same_key_selected()
    {
        var before = Rows(3);
        var rows = new Signal<IReadOnlyList<Row>>(before);
        var selected = new Signal<IReadOnlyList<Row>>([before[1]]);
        using var r = TestRenderer.Render(new VirtualTable<Row> { Columns = Columns, Rows = rows, Key = row => row.Id, Selected = selected });
        Scroller(r);
        var all = r.Find("thead input");

        var changed = new Row(1, "renamed");
        rows.Value = [before[0], changed, before[2]];
        Assert.Contains("renamed", Shown(r)[1].Text);
        Assert.Equal("selected", Shown(r)[1].GetAttribute("data-state"));
        Assert.Equal(true, all.GetProperty("indeterminate"));

        // Selecting all does not count the row twice.
        r.Dispatch(all, new DomEvent("change", isChecked: true));
        Assert.Equal([before[0], changed, before[2]], selected.Value);

        rows.Value = [before[0], new Row(1, "renamed again"), before[2]];
        r.Dispatch(Shown(r)[1].Find("input"), new DomEvent("change", isChecked: false));
        Assert.Equal([before[0], before[2]], selected.Value);
        Assert.Null(Shown(r)[1].GetAttribute("data-state"));
    }

    [Fact]
    public void Feed_loads_more_near_its_end_and_says_when_that_was_all()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var items = new Signal<IReadOnlyList<Row>>([]);
        var more = new Signal<bool>(true);
        var loads = new List<TaskCompletionSource>();
        using var r = TestRenderer.Render(new Feed<Row>
        {
            Items = items,
            Key = i => i.Id,
            HasMore = more,
            ItemHeight = 100,
            Item = new Slot<Row>(i => Text(i.Name)),
            ItemLabel = i => "Post " + i.Id,
            OnLoadMore = _ =>
            {
                loads.Add(new TaskCompletionSource());
                return loads[^1].Task;
            },
        });
        var scroller = Scroller(r);
        Assert.Single(loads);
        Assert.Equal("Loading more…", r.Find("[data-slot=feed-status]").Text);
        Assert.Empty(r.FindAll("[data-slot=feed-empty]"));

        items.Value = Rows(50);
        loads[0].SetResult();
        Assert.Equal("", r.Find("[data-slot=feed-status]").Text);
        Assert.Equal("Post 0", r.FindAll("article")[0].GetAttribute("aria-label"));
        Assert.Equal("row 0", r.FindAll("article")[0].Text);

        r.Scroll(scroller, 0, 5_000);
        Assert.Equal(2, loads.Count);
        items.Value = Rows(60);
        more.Value = false;
        loads[1].SetResult();
        Assert.Equal("That is everything.", r.Find("[data-slot=feed-status]").Text);
        Assert.Equal(2, loads.Count);
    }

    [Fact]
    public void Feed_says_it_is_empty_only_once_it_knows()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var more = new Signal<bool>(true);
        var load = new TaskCompletionSource();
        using var r = TestRenderer.Render(new Feed<Row> { HasMore = more, OnLoadMore = _ => load.Task });
        Scroller(r);
        Assert.Empty(r.FindAll("[data-slot=feed-empty]"));

        more.Value = false;
        load.SetResult();

        Assert.Equal("Nothing here yet.", r.Find("[data-slot=feed-empty]").Text);
        // A feed has to have articles.
        Assert.Empty(r.FindAll("[role=feed]"));
    }

    [Fact]
    public void Feed_gives_a_button_when_loading_keeps_failing()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var items = new Signal<IReadOnlyList<Row>>([]);
        var broken = true;
        using var r = TestRenderer.Render(new Feed<Row>
        {
            Items = items,
            Item = new Slot<Row>(i => Text(i.Name)),
            OnLoadMore = _ =>
            {
                if (broken)
                {
                    throw new InvalidOperationException("offline");
                }

                items.Value = Rows(100);
                return Task.CompletedTask;
            },
        });
        Scroller(r);
        for (var i = 0; i < 30; i++)
        {
            r.AdvanceTime(1000);
        }

        Assert.Contains("Could not load more.", r.Find("[role=alert]").Text);
        Assert.Empty(r.FindAll("[data-slot=feed-empty]"));

        broken = false;
        r.Click(r.Find("[role=alert] button"));
        Assert.Empty(r.FindAll("[role=alert]"));
        Assert.Equal("row 0", r.FindAll("article")[0].Text);
    }

    [Fact]
    public void Message_list_follows_new_messages_until_the_user_reads_older_ones()
    {
        var items = new Signal<IReadOnlyList<Row>>(Rows(50));
        using var r = TestRenderer.Render(new MessageList<Row>
        {
            Items = items,
            Key = i => i.Id,
            Gap = 0,
            ItemHeight = 100,
            Item = new Slot<Row>(i => Text(i.Name)),
            Announce = i => i.Name + ".",
        });
        var scroller = Scroller(r);
        Assert.Equal(4600, scroller.ScrollTop);
        Assert.Empty(r.FindAll("[data-slot=message-list-latest]"));
        Assert.Equal("", r.Find("[role=status]").Text);

        items.Value = Rows(51);
        Assert.Equal(4700, scroller.ScrollTop);
        Assert.Equal("row 50.", r.Find("[role=status]").Text);

        UserScrolls(r, scroller, 1000);
        Assert.Equal("Latest messages", r.Find("[data-slot=message-list-latest]").Text);

        items.Value = Rows(53);
        Assert.Equal(1000, scroller.ScrollTop);
        Assert.Equal("2 new messages", r.Find("[data-slot=message-list-latest]").Text);
        Assert.Equal("row 51. row 52.", r.Find("[role=status]").Text);

        r.Click(r.Find("[data-slot=message-list-latest]"));
        Assert.Equal(4900, scroller.ScrollTop);
        Assert.Empty(r.FindAll("[data-slot=message-list-latest]"));
    }

    [Fact]
    public void Message_list_goes_to_a_message_that_was_just_sent()
    {
        var items = new Signal<IReadOnlyList<Row>>(Rows(50));
        var list = new MessageList<Row> { Items = items, Key = i => i.Id, Gap = 0, ItemHeight = 100 };
        using var r = TestRenderer.Render(list);
        var scroller = Scroller(r);
        UserScrolls(r, scroller, 1000);

        Scheduler.Batch(() =>
        {
            items.Value = Rows(51);
            list.ScrollToLatest();
        });

        Assert.Equal(4700, scroller.ScrollTop);
    }

    [Fact]
    public void Message_list_loads_older_messages_without_moving_or_announcing_them()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        var items = new Signal<IReadOnlyList<Row>>(Rows(50, 100));
        var older = new Signal<bool>(true);
        var load = new TaskCompletionSource();
        using var r = TestRenderer.Render(new MessageList<Row>
        {
            Items = items,
            Key = i => i.Id,
            Gap = 0,
            ItemHeight = 100,
            Announce = i => i.Name,
            HasOlder = older,
            OnLoadOlder = _ => load.Task,
        });
        var scroller = Scroller(r);
        UserScrolls(r, scroller, 0);
        var button = r.Find("[data-slot=message-list-older] button");

        r.Click(button);
        Assert.Equal("true", button.GetAttribute("aria-busy"));
        load.SetException(new InvalidOperationException("offline"));
        Assert.Equal("Could not load older messages.", r.Find("[role=alert]").Text);

        load = new TaskCompletionSource();
        r.Click(button);
        Assert.Empty(r.FindAll("[role=alert]"));
        items.Value = Rows(150);
        older.Value = false;
        load.SetResult();

        Assert.Equal(10_000, scroller.ScrollTop);
        Assert.Empty(r.FindAll("[data-slot=message-list-older] button"));
        Assert.Equal("", r.Find("[role=status]").Text);
        Assert.Equal("Latest messages", r.Find("[data-slot=message-list-latest]").Text);
    }
}
