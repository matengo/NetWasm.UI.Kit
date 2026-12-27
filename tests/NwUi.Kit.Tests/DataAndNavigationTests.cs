using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using NwUi.Kit;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Tests;

public class DataAndNavigationTests
{
    private static readonly Order[] Orders = [new("Berta", 10), new("adam", 9), new("Cesar", 100), new("Berta", 2)];

    private static readonly DataColumn<Order>[] Columns =
    [
        new("Name", o => o.Name),
        new("Amount", o => o.Amount + " kr") { SortBy = o => o.Amount, Align = "end" },
    ];

    private static string[] Shown(TestRenderer r) => [.. r.FindAll("tbody tr").Select(row => row.Text)];

    [Fact]
    public void Data_table_sorts_up_then_down_then_not_at_all()
    {
        using var r = TestRenderer.Render(new DataTable<Order> { Columns = Columns, Rows = new(Orders) });
        var (name, amount) = (r.FindAll("[data-slot=data-table-sort]")[0], r.FindAll("[data-slot=data-table-sort]")[1]);

        r.Click(name);
        // Letters of both cases together, and equal rows in the order they came.
        Assert.Equal(["adam9 kr", "Berta10 kr", "Berta2 kr", "Cesar100 kr"], Shown(r));
        r.Click(name);
        Assert.Equal(["Cesar100 kr", "Berta10 kr", "Berta2 kr", "adam9 kr"], Shown(r));
        Assert.Equal("descending", r.FindAll("th")[0].GetAttribute("aria-sort"));

        r.Click(amount);
        Assert.Equal(["Berta2 kr", "adam9 kr", "Berta10 kr", "Cesar100 kr"], Shown(r));
        Assert.Equal(["none", "ascending"], r.FindAll("th").Select(h => h.GetAttribute("aria-sort")));

        r.Click(amount);
        r.Click(amount);
        Assert.Equal(["Berta10 kr", "adam9 kr", "Cesar100 kr", "Berta2 kr"], Shown(r));
    }

    [Fact]
    public void Data_table_search_starts_from_the_first_page_and_says_when_nothing_is_found()
    {
        using var r = TestRenderer.Render(new DataTable<Order> { Columns = Columns, Rows = new(Orders), PageSize = 1, ShowSearch = true });
        r.Click(r.Find("[aria-label='Page 4']"));
        Assert.Equal(["Berta2 kr"], Shown(r));

        r.Input(r.Find("input"), "BERTA");
        Assert.Equal(["Berta10 kr"], Shown(r));
        Assert.Equal("2 rows", r.Find("[role=status]").Text);

        r.Input(r.Find("input"), "zeta");
        Assert.Equal(["Nothing found."], Shown(r));
        Assert.Empty(r.FindAll("[data-slot=pagination]"));
    }

    [Fact]
    public void Data_table_goes_to_the_last_page_when_the_current_one_is_gone()
    {
        var rows = new Signal<IReadOnlyList<Order>>(Orders);
        using var r = TestRenderer.Render(new DataTable<Order> { Columns = Columns, Rows = rows, PageSize = 3 });
        r.Click(r.Find("[aria-label='Page 2']"));

        rows.Value = Orders[..2];

        Assert.Equal(["Berta10 kr", "adam9 kr"], Shown(r));
        Assert.Equal("2 rows", r.Find("[role=status]").Text);
    }

    [Fact]
    public void Data_table_selects_a_row_or_the_page_and_keeps_what_is_on_other_pages()
    {
        var selected = new Signal<IReadOnlyList<Order>>([Orders[3]]);
        using var r = TestRenderer.Render(new DataTable<Order> { Columns = Columns, Rows = new(Orders), PageSize = 3, Selected = selected });
        var all = r.Find("thead input");

        r.Dispatch(r.FindAll("tbody input")[1], new DomEvent("change", isChecked: true));
        Assert.Equal([Orders[3], Orders[1]], selected.Value);
        Assert.Equal("selected", r.FindAll("tbody tr")[1].GetAttribute("data-state"));
        Assert.Equal("adam", r.FindAll("tbody input")[1].GetAttribute("aria-label"));
        Assert.Equal("unchecked", all.GetAttribute("data-state"));

        r.Dispatch(all, new DomEvent("change", isChecked: true));
        Assert.Equal(4, selected.Value.Count);
        Assert.Equal("4 selected · 4 rows", r.Find("[role=status]").Text);
        Assert.Equal("checked", all.GetAttribute("data-state"));

        r.Dispatch(all, new DomEvent("change", isChecked: false));
        Assert.Equal([Orders[3]], selected.Value);
    }

    [Theory]
    [InlineData(1, 1, "1")]
    [InlineData(4, 7, "1 2 3 4 5 6 7")]
    [InlineData(1, 10, "1 2 3 4 5 … 10")]
    [InlineData(4, 10, "1 2 3 4 5 … 10")]
    [InlineData(5, 10, "1 … 4 5 6 … 10")]
    [InlineData(7, 10, "1 … 6 7 8 9 10")]
    [InlineData(10, 10, "1 … 6 7 8 9 10")]
    public void Pagination_shows_the_ends_and_the_pages_around_the_current(int page, int count, string expected) =>
        Assert.Equal(expected, string.Join(" ", Pagination.Numbers(page, count, 1).Select(n => n < 0 ? "…" : n.ToString())));

    [Fact]
    public void Pagination_stops_at_the_ends()
    {
        var page = new Signal<int>(2);
        using var r = TestRenderer.Render(new Pagination { Page = page, PageCount = 3 });
        var next = r.Find("[data-slot=pagination-next]");

        r.Click(next);
        Assert.Equal(3, page.Value);
        Assert.Equal("true", next.GetAttribute("aria-disabled"));
        Assert.Equal("Page 3", r.Find("[aria-current=page]").GetAttribute("aria-label"));

        r.Click(next);
        Assert.Equal(3, page.Value);
    }

    [Fact]
    public void Toggle_group_turns_one_on_and_off()
    {
        var value = new Signal<string?>(null);
        using var r = TestRenderer.Render(Group(new ToggleGroup { Value = value }));
        r.Click(r.FindAll("button")[1]);
        Assert.Equal("b", value.Value);
        r.Click(r.FindAll("button")[1]);
        Assert.Null(value.Value);
    }

    [Fact]
    public void Toggle_group_that_is_required_keeps_the_last_one_on()
    {
        var value = new Signal<string?>("a");
        using var r = TestRenderer.Render(Group(new ToggleGroup { Value = value, Required = true }));
        r.Click(r.FindAll("button")[0]);
        Assert.Equal("a", value.Value);
    }

    [Fact]
    public void Toggle_group_with_several_on_has_one_tab_stop_that_the_arrows_move()
    {
        var values = new Signal<IReadOnlyList<string>>(["b"]);
        using var r = TestRenderer.Render(Group(new ToggleGroup { Multiple = true, Values = values }));
        var items = r.FindAll("button");
        Assert.Equal(["-1", "0", "-1"], items.Select(i => i.GetAttribute("tabindex")));

        r.Click(items[0]);
        Assert.Equal(["b", "a"], values.Value);

        r.Focus(items[1]);
        r.KeyDown(items[1], "ArrowRight");
        // The last item is disabled, so it goes round to the first.
        Assert.Equal(items[0], r.Focused);
        Assert.Equal(["0", "-1", "-1"], items.Select(i => i.GetAttribute("tabindex")));
    }

    [Fact]
    public void Sidebar_collapses_and_reports_it()
    {
        var reported = new List<bool>();
        using var r = TestRenderer.Render(new SidebarLayout
        {
            OnOpenChange = reported.Add,
            ChildContent = new Slot(() => new Content[]
            {
                new Sidebar { ChildContent = new Slot(() => new Content[] { new SidebarMenuButton { Tooltip = "Inbox", Active = true, ChildContent = new Slot("Inbox") } }) },
                new SidebarTrigger(),
            }),
        });
        var trigger = r.Find("[data-slot=sidebar-trigger]");
        var item = r.Find("[data-slot=sidebar-menu-button]");
        Assert.Equal("page", item.GetAttribute("aria-current"));
        Assert.Null(item.GetAttribute("title"));

        r.Click(trigger);

        Assert.Equal([false], reported);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Equal("icon", r.Find("[data-slot=sidebar]").GetAttribute("data-collapsed"));
        Assert.Equal("Inbox", item.GetAttribute("title"));
    }

    [Fact]
    public void Avatar_shows_its_initials_until_the_picture_has_loaded()
    {
        using var r = TestRenderer.Render(new Avatar
        {
            ChildContent = new Slot(() => new Content[]
            {
                new AvatarImage { Src = "/ada.png", Alt = "Ada" },
                new AvatarFallback { ChildContent = new Slot("AL") },
            }),
        });
        var (image, fallback) = (r.Find("img"), r.Find("[data-slot=avatar-fallback]"));
        Assert.NotNull(image.GetAttribute("hidden"));
        Assert.Null(fallback.GetAttribute("hidden"));

        r.Dispatch(image, new DomEvent("load"));
        Assert.Null(image.GetAttribute("hidden"));
        Assert.NotNull(fallback.GetAttribute("hidden"));

        r.Dispatch(image, new DomEvent("error"));
        Assert.Null(fallback.GetAttribute("hidden"));
    }

    [Theory]
    [InlineData(null, 100, null, "indeterminate")]
    [InlineData(1.0, 3, "33", "loading")]
    [InlineData(9.0, 3, "100", "complete")]
    [InlineData(-1.0, 3, "0", "loading")]
    public void Progress_is_a_share_of_its_max(double? value, double max, string? percent, string state)
    {
        using var r = TestRenderer.Render(new Progress { Value = value, Max = max });
        var bar = r.Find("[role=progressbar]");

        Assert.Equal(percent, bar.GetAttribute("aria-valuenow"));
        Assert.Equal(state, bar.GetAttribute("data-state"));
    }

    private static ToggleGroup Group(ToggleGroup group)
    {
        group.ChildContent = new Slot(() => new Content[]
        {
            new ToggleGroupItem { Value = "a" },
            new ToggleGroupItem { Value = "b" },
            new ToggleGroupItem { Value = "c", Disabled = true },
        });
        return group;
    }

    private sealed class Order(string name, int amount)
    {
        public string Name => name;

        public int Amount => amount;
    }
}
