using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using NwUi.Icons;
using NwUi.Kit;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Tests;

public class PickerAndFeedbackTests
{
    private static Slot TextSlot(string text) => new(() => Text(text));

    [Fact]
    public void Icon_is_hidden_from_assistive_technology_unless_it_has_a_label()
    {
        using (var r = TestRenderer.Render(new Icon { Of = Lucide.Check }))
        {
            Assert.Equal("true", r.Find("svg").GetAttribute("aria-hidden"));
        }

        using var labelled = TestRenderer.Render(new Icon { Of = Lucide.Check, Label = "Done" });
        Assert.Null(labelled.Find("svg").GetAttribute("aria-hidden"));
        Assert.Equal("img", labelled.Find("svg").GetAttribute("role"));
        Assert.Equal("Done", labelled.Find("svg").GetAttribute("aria-label"));
    }

    [Fact]
    public void Icon_follows_a_signal()
    {
        var icon = new Signal<IconData>(Lucide.Sun);
        using var r = TestRenderer.Render(new Icon { Of = icon });

        icon.Value = Lucide.Moon;

        Assert.Equal(Lucide.Moon.Path, r.Find("path").GetAttribute("d"));
    }

    [Theory]
    [InlineData("New York", "", true)]
    [InlineData("New York", "YORK", true)]
    [InlineData("New York", " york ", true)]
    [InlineData("New York", "jersey", false)]
    public void Combobox_filter_ignores_case_and_surrounding_spaces(string text, string query, bool expected) =>
        Assert.Equal(expected, ComboboxFilter.Matches(text, query));

    [Fact]
    public void Combobox_filters_by_its_query_and_picks_an_item()
    {
        var value = new Signal<string?>(null);
        var query = new Signal<string>("");
        using var r = TestRenderer.Render(new Combobox
        {
            Value = value,
            Query = query,
            ChildContent = new Slot(() => new Content[]
            {
                new ComboboxInput(),
                new ComboboxContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        Each(
                            () => new[] { "Sweden", "Norway" }.Where(n => ComboboxFilter.Matches(n, query.Value)).ToArray(),
                            n => n,
                            n => new ComboboxItem { Value = n }.Render()),
                        new ComboboxEmpty { ChildContent = TextSlot("None") },
                    }),
                },
            }),
        });

        var input = r.Find("[data-slot=combobox-input]");
        r.Focus(input);
        r.Input(input, "nor");
        Assert.Equal("Norway", Assert.Single(r.FindAll("[role=option]")).Text);

        r.Click(r.Find("[role=option]"));
        Assert.Equal("Norway", value.Value);
        Assert.Equal("", query.Value);

        r.KeyDown(input, "ArrowDown");
        Assert.Equal(2, r.FindAll("[role=option]").Count);
    }

    [Fact]
    public void Multi_combobox_removes_a_value_from_its_chip()
    {
        var values = new Signal<IReadOnlyList<string>>(["a", "b"]);
        using var r = TestRenderer.Render(new MultiCombobox
        {
            Values = values,
            ChildContent = new Slot(() => new MultiComboboxChips
            {
                ChildContent = new Slot(() => new Content[]
                {
                    Each(() => values.Value, v => v, v => new MultiComboboxChip
                    {
                        Value = v,
                        ChildContent = new Slot(() => new MultiComboboxChipRemove { Attributes = [Attr("aria-label", "Remove " + v)] }),
                    }.Render()),
                    new MultiComboboxInput(),
                }),
            }),
        });

        r.Click(r.Find("[aria-label='Remove a']"));

        Assert.Equal(["b"], values.Value);
        Assert.Single(r.FindAll("[data-slot=multi-combobox-chip]"));
    }

    [Fact]
    public void Command_hides_what_does_not_match_and_runs_the_highlighted_item()
    {
        var ran = new List<string>();
        using var r = TestRenderer.Render(new Command
        {
            ChildContent = new Slot(() => new Content[]
            {
                new CommandInput(),
                new CommandList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new CommandItem { Value = "Calendar", OnSelect = ran.Add },
                        new CommandItem { Value = "Settings", Keywords = ["preferences"], OnSelect = ran.Add },
                    }),
                },
            }),
        });
        var input = r.Find("[data-slot=command-input]");

        r.Input(input, "prefer");
        var items = r.FindAll("[role=option]");
        Assert.NotNull(items[0].GetAttribute("hidden"));
        Assert.Null(items[1].GetAttribute("hidden"));

        r.KeyDown(input, "Enter");
        Assert.Equal(["Settings"], ran);
    }

    [Fact]
    public void Form_item_ties_label_description_and_error_to_the_control()
    {
        var form = new Form();
        var email = form.Field("", Validators.Required("Needed"));
        using var r = TestRenderer.Render(new FormItem
        {
            For = email,
            ChildContent = new Slot(() => new Content[]
            {
                new FormLabel { ChildContent = TextSlot("Email") },
                new Input { Field = email },
                new FormDescription { ChildContent = TextSlot("Hint") },
                new FormMessage(),
            }),
        });
        var input = r.Find("input");
        var message = r.Find("[data-slot=form-message]");

        Assert.Equal(input.GetAttribute("id"), r.Find("label").GetAttribute("for"));
        Assert.Equal(r.Find("[data-slot=form-description]").GetAttribute("id"), r.Find("[role=group]").GetAttribute("aria-describedby"));
        Assert.Equal("", message.Text);

        form.Submit(() => { });

        Assert.Equal("Needed", message.Text);
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Contains(message.GetAttribute("id")!, input.GetAttribute("aria-describedby"));
        Assert.NotNull(r.Find("label").GetAttribute("data-invalid"));
    }

    [Fact]
    public void Form_item_without_a_description_is_no_group()
    {
        using var r = TestRenderer.Render(new FormItem { For = new Form().Field("") });

        Assert.Null(r.Find("[data-slot=form-item]").GetAttribute("role"));
    }

    [Fact]
    public void Toast_goes_away_by_itself_but_waits_while_the_pointer_is_on_it()
    {
        var toasts = new Toasts();
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });
        toasts.Show("Saved", duration: 1000);
        Assert.Equal("Saved", r.Find("[data-slot=toast-title]").Text);

        r.Dispatch(r.Find("[data-slot=toaster]"), new DomEvent("pointerenter"));
        r.AdvanceTime(5000);
        Assert.Single(r.FindAll("[data-slot=toast]"));

        r.Dispatch(r.Find("[data-slot=toaster]"), new DomEvent("pointerleave"));
        r.AdvanceTime(1000);
        Assert.Empty(r.FindAll("[data-slot=toast]"));
    }

    [Fact]
    public void Errors_and_toasts_with_a_button_wait_for_the_user()
    {
        var toasts = new Toasts();
        var undone = 0;
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });
        toasts.Error("Failed");
        toasts.Show("Archived", action: "Undo", onAction: () => undone++);

        r.AdvanceTime(60_000);
        Assert.Equal(2, r.FindAll("[data-slot=toast]").Count);

        r.Click(r.Find("[data-slot=toast-action]"));
        Assert.Equal(1, undone);
        r.Click(r.Find("[data-slot=toast-close]"));
        Assert.Empty(r.FindAll("[data-slot=toast]"));
        Assert.Equal("toaster", r.Focused?.GetAttribute("data-slot"));
    }

    [Fact]
    public void Toasts_are_announced_politely_and_errors_at_once()
    {
        var toasts = new Toasts();
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });

        toasts.Show("Saved", "All of it");
        toasts.Error("Failed");

        Assert.Equal("Saved. All of it", r.Find("[role=status]").Text);
        Assert.Equal("Failed", r.Find("[role=alert]").Text);
        r.AdvanceTime(3000);
        Assert.Equal("", r.Find("[role=status]").Text);
    }

    [Fact]
    public void A_toast_over_the_limit_replaces_one_that_would_go_away_by_itself()
    {
        var toasts = new Toasts { Limit = 2 };
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });

        toasts.Error("Failed");
        toasts.Show("One");
        toasts.Show("Two");

        Assert.Equal(["Failed", "Two"], r.FindAll("[data-slot=toast-title]").Select(e => e.Text));
    }

    [Fact]
    public void Toasts_are_stacked_and_spread_out_under_the_pointer()
    {
        var toasts = new Toasts();
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });
        toasts.Show("One");
        toasts.Show("Two");
        foreach (var body in r.FindAll("[data-slot=toast-body]"))
        {
            r.SetRect(body, new Rect(0, 0, 300, 50));
        }

        Assert.Equal(["", null], r.FindAll("[data-slot=toast]").Select(e => e.GetAttribute("data-behind")));
        Assert.Contains("--y:-12px;--scale:95%", r.Find("[data-slot=toast]").GetAttribute("style"));

        r.Dispatch(r.Find("[data-slot=toaster]"), new DomEvent("pointerenter"));
        Assert.Contains("--y:-58px;--scale:100%", r.Find("[data-slot=toast]").GetAttribute("style"));
        Assert.All(r.FindAll("[data-slot=toast]"), e => Assert.Null(e.GetAttribute("data-behind")));
    }

    [Fact]
    public async Task A_followed_task_turns_its_toast_into_how_it_went()
    {
        var toasts = new Toasts();
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });
        var upload = new TaskCompletionSource<int>();

        var tracked = toasts.Track(upload.Task, "Uploading", n => n + " photos uploaded");
        r.AdvanceTime(60_000);
        Assert.Equal("loading", r.Find("[data-slot=toast]").GetAttribute("data-variant"));

        upload.SetResult(3);
        Assert.True(await tracked);
        var toast = Assert.Single(r.FindAll("[data-slot=toast]"));
        Assert.Equal("success", toast.GetAttribute("data-variant"));
        Assert.Equal("3 photos uploaded", r.Find("[data-slot=toast-title]").Text);
        r.AdvanceTime(5000);
        Assert.Empty(r.FindAll("[data-slot=toast]"));

        Assert.False(await toasts.Track(Task.FromException(new InvalidOperationException("Too big")), "Uploading", "Uploaded"));
        Assert.Equal("Too big", r.Find("[role=alert]").Text);
    }

    [Fact]
    public void A_toast_is_swiped_away_by_touch()
    {
        var toasts = new Toasts();
        using var r = TestRenderer.Render(new Toaster { Toasts = toasts });
        toasts.Error("Failed");

        Swipe(30);
        Assert.Single(r.FindAll("[data-slot=toast]"));
        Swipe(-90);
        Assert.Empty(r.FindAll("[data-slot=toast]"));

        void Swipe(int distance)
        {
            var toast = r.Find("[data-slot=toast]");
            r.Dispatch(toast, new DomEvent("pointerdown", clientX: 100) { PointerType = "touch" });
            r.Dispatch(toast, new DomEvent("pointermove", clientX: 100 + distance) { PointerType = "touch" });
            r.Dispatch(toast, new DomEvent("pointerup", clientX: 100 + distance) { PointerType = "touch" });
        }
    }
}
