using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace NwUi.Kit.E2E;

/// <summary>Tests the components that keep only what is in view in the page, with real heights and scrolling.</summary>
public sealed class VirtualizationTests(ShowcaseFixture app) : PageTest(app)
{
    [Fact]
    public async Task Virtual_table_scrolls_to_its_last_row_under_a_header_that_stays()
    {
        await OpenAsync("/virtualtable");
        var table = Page.Locator("[data-slot=virtual-table]").First;
        var rows = table.Locator("[data-slot=virtual-table-rows]");
        await Expect(table.Locator("tbody")).ToContainTextAsync("#1000");
        Assert.InRange(await table.Locator("tbody tr").CountAsync(), 5, 60);
        Assert.Equal(384, (await table.BoundingBoxAsync())!.Height, 1.0);

        await rows.EvaluateAsync("e => e.scrollTop = e.scrollHeight");

        await Expect(table.Locator("tbody")).ToContainTextAsync("#50999");
        Assert.InRange(await table.Locator("tbody tr").CountAsync(), 5, 60);
        var top = (await rows.BoundingBoxAsync())!.Y;
        Assert.Equal(top, (await table.Locator("thead th").First.BoundingBoxAsync())!.Y, 2.0);
    }

    [Fact]
    public async Task Virtual_table_searches_sorts_and_selects_among_all_rows()
    {
        await OpenAsync("/virtualtable");
        var table = Page.Locator("[data-slot=virtual-table]").First;

        await table.GetByLabel("Search orders").FillAsync("#4242");
        await Expect(table.Locator("tbody tr[data-index]")).ToHaveCountAsync(11);
        await table.GetByLabel("Select all orders").ClickAsync();
        await Expect(table.Locator("[data-slot=virtual-table-count]")).ToContainTextAsync("11");

        await table.GetByLabel("Search orders").FillAsync("");
        await table.Locator("[data-slot=data-table-sort]").First.ClickAsync();
        await table.Locator("[data-slot=data-table-sort]").First.ClickAsync();
        await Expect(table.Locator("tbody tr[data-index='0']")).ToContainTextAsync("#50999");
    }

    [Fact]
    public async Task Feed_loads_more_as_it_is_scrolled_until_there_is_no_more()
    {
        await OpenAsync("/feed");
        var feed = Page.Locator("[data-slot=feed-items]").First;
        await Expect(feed).ToContainTextAsync("Post 1");

        await Repeat(async () =>
        {
            await feed.EvaluateAsync("e => e.scrollTop = e.scrollHeight");
            return await feed.GetByText("Post 60", new() { Exact = true }).CountAsync() == 1;
        });

        await Expect(feed.Locator("[data-slot=feed-status]")).Not.ToContainTextAsync("Loading");
    }

    [Fact]
    public async Task Feed_offers_to_try_again_when_loading_fails()
    {
        await OpenAsync("/feed");
        var feed = Page.Locator("[data-slot=feed]").Nth(1);

        await feed.GetByRole(AriaRole.Button).ClickAsync(new() { Timeout = 20_000 });

        await Expect(feed).ToContainTextAsync("It worked in the end");
    }

    [Fact]
    public async Task Message_list_starts_at_the_end_and_follows_an_answer()
    {
        await OpenAsync("/messagelist");
        var list = Page.Locator("[data-slot=message-list]").First;
        await list.ScrollIntoViewIfNeededAsync();
        await Expect(list.GetByText("Message 89", new() { Exact = true })).ToBeInViewportAsync();

        await Page.GetByPlaceholder("Write a message").FillAsync("Hello Grace");
        await Page.Keyboard.PressAsync("Enter");

        await Expect(list.GetByText("Hello Grace", new() { Exact = true })).ToBeInViewportAsync();
        await Expect(list.Locator("[data-slot=message-list-messages]").GetByText("Good, I will have a look.")).ToBeInViewportAsync();
    }

    [Fact]
    public async Task Message_list_keeps_its_place_when_older_messages_come_and_leads_back()
    {
        await OpenAsync("/messagelist");
        var list = Page.Locator("[data-slot=message-list]").First;
        var messages = list.Locator("[data-slot=message-list-messages]");
        await list.ScrollIntoViewIfNeededAsync();
        await Expect(list.GetByText("Message 89", new() { Exact = true })).ToBeInViewportAsync();
        await messages.FocusAsync();

        await Page.Keyboard.PressAsync("Home");
        await Expect(list.GetByText(new Regex("^Message 60\\."))).ToBeInViewportAsync();
        var before = (await list.GetByText(new Regex("^Message 60\\.")).BoundingBoxAsync())!.Y;
        await list.GetByRole(AriaRole.Button, new() { Name = "Show older messages" }).ClickAsync();
        await Expect(list.GetByText("Message 59", new() { Exact = true })).ToHaveCountAsync(1);
        await Expect(list.GetByRole(AriaRole.Button, new() { Name = "Show older messages" })).ToHaveAttributeAsync("aria-busy", "false");
        Assert.Equal(before, (await list.GetByText(new Regex("^Message 60\\.")).BoundingBoxAsync())!.Y, 60.0);

        await list.Locator("[data-slot=message-list-latest]").ClickAsync();
        await list.ScrollIntoViewIfNeededAsync();
        await Expect(list.GetByText("Message 89", new() { Exact = true })).ToBeInViewportAsync();
        await Expect(messages).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Message_list_scrolls_with_the_keys()
    {
        await OpenAsync("/messagelist");
        var list = Page.Locator("[data-slot=message-list]").First;
        var messages = list.Locator("[data-slot=message-list-messages]");
        await list.ScrollIntoViewIfNeededAsync();
        await Expect(list.GetByText("Message 89", new() { Exact = true })).ToBeInViewportAsync();
        await messages.FocusAsync();

        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(list.Locator("[data-slot=message-list-latest]")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("PageUp");
        await Expect(list.GetByText("Message 89", new() { Exact = true })).Not.ToBeInViewportAsync();
        await Page.Keyboard.PressAsync("End");
        await Expect(list.GetByText("Message 89", new() { Exact = true })).ToBeInViewportAsync();
        await Expect(list.Locator("[data-slot=message-list-latest]")).ToHaveCountAsync(0);
    }

    /// <summary>Repeats a step until it says that it is done.</summary>
    private static async Task Repeat(Func<Task<bool>> step)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await step())
            {
                return;
            }

            await Task.Delay(200);
        }

        Assert.Fail("It was not done in 20 seconds.");
    }
}
