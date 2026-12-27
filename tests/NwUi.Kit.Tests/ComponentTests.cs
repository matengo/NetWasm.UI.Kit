using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using NwUi.Kit;
using static NetWasm.UI.Html;

namespace NwUi.Kit.Tests;

public class ComponentTests
{
    private static Slot TextSlot(string text) => new(() => Text(text));

    private static string[] ClassList(TestElement e) => (e.GetAttribute("class") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void Button_defaults_to_type_button_and_the_default_variant()
    {
        using var r = TestRenderer.Render(new Button { ChildContent = TextSlot("Save") });

        var button = r.Find("button[data-slot=button]");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("Save", button.Text);
        Assert.Contains("bg-primary", ClassList(button));
        Assert.Contains("h-9", ClassList(button));
    }

    [Theory]
    [InlineData("destructive", "sm", "bg-destructive", "h-8")]
    [InlineData("outline", "lg", "border", "h-10")]
    [InlineData("ghost", "icon", "hover:bg-accent", "size-9")]
    [InlineData("link", "default", "underline-offset-4", "h-9")]
    [InlineData("unknown", "unknown", "bg-primary", "h-9")]
    public void Button_variants_and_sizes_pick_their_classes(string variant, string size, string variantClass, string sizeClass)
    {
        using var r = TestRenderer.Render(new Button { Variant = variant, Size = size });

        var classes = ClassList(r.Find("button"));
        Assert.Contains(variantClass, classes);
        Assert.Contains(sizeClass, classes);
    }

    [Fact]
    public void Button_appends_caller_classes_and_passes_attributes_and_handlers_through()
    {
        var clicks = 0;
        using var r = TestRenderer.Render(new Button
        {
            Attributes = [Class("w-full"), Attr("aria-label", "Close"), Attr("type", "submit"), OnClick(() => clicks++)],
        });

        var button = r.Find("button");
        var classes = ClassList(button);
        Assert.Contains("w-full", classes);
        Assert.Contains("bg-primary", classes);
        Assert.Equal("Close", button.GetAttribute("aria-label"));
        Assert.Equal("submit", button.GetAttribute("type"));

        r.Click(button);
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Button_variant_follows_a_signal()
    {
        var variant = new Signal<string>("default");
        using var r = TestRenderer.Render(new Button { Variant = variant });

        variant.Value = "secondary";

        Assert.Contains("bg-secondary", ClassList(r.Find("button")));
    }

    [Theory]
    [InlineData("default", "bg-primary")]
    [InlineData("secondary", "bg-secondary")]
    [InlineData("destructive", "bg-destructive")]
    [InlineData("outline", "text-foreground")]
    public void Badge_variants(string variant, string expected)
    {
        using var r = TestRenderer.Render(new Badge { Variant = variant, ChildContent = TextSlot("New") });

        var badge = r.Find("span[data-slot=badge]");
        Assert.Contains(expected, ClassList(badge));
        Assert.Equal("New", badge.Text);
    }

    [Fact]
    public void Separator_is_decorative_and_horizontal_by_default()
    {
        using var r = TestRenderer.Render(new Separator());

        var sep = r.Find("[data-slot=separator]");
        Assert.Equal("none", sep.GetAttribute("role"));
        Assert.Equal("horizontal", sep.GetAttribute("data-orientation"));
        Assert.False(sep.Attributes.ContainsKey("aria-orientation"));
    }

    [Fact]
    public void A_semantic_vertical_separator_says_so()
    {
        using var r = TestRenderer.Render(new Separator { Orientation = "vertical", Decorative = false });

        var sep = r.Find("[data-slot=separator]");
        Assert.Equal("separator", sep.GetAttribute("role"));
        Assert.Equal("vertical", sep.GetAttribute("aria-orientation"));
        Assert.Equal("vertical", sep.GetAttribute("data-orientation"));
    }

    [Fact]
    public void Alert_has_role_alert_and_a_destructive_variant()
    {
        using var r = TestRenderer.Render(new Alert
        {
            Variant = "destructive",
            ChildContent = new Slot(() => new Content[]
            {
                new AlertTitle { ChildContent = TextSlot("Error") },
                new AlertDescription { ChildContent = TextSlot("Try again.") },
            }),
        });

        var alert = r.Find("[data-slot=alert]");
        Assert.Equal("alert", alert.GetAttribute("role"));
        Assert.Contains("text-destructive", ClassList(alert));
        Assert.Equal("Error", r.Find("[data-slot=alert-title]").Text);
        Assert.Equal("Try again.", r.Find("[data-slot=alert-description]").Text);
    }

    [Fact]
    public void Alert_role_can_be_overridden()
    {
        using var r = TestRenderer.Render(new Alert { Attributes = [Attr("role", "status")] });

        Assert.Equal("status", r.Find("[data-slot=alert]").GetAttribute("role"));
    }

    [Fact]
    public void Card_parts_render_their_slots()
    {
        using var r = TestRenderer.Render(new Card
        {
            ChildContent = new Slot(() => new Content[]
            {
                new CardHeader
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new CardTitle { ChildContent = TextSlot("Title") },
                        new CardDescription { ChildContent = TextSlot("Description") },
                        new CardAction { ChildContent = TextSlot("Action") },
                    }),
                },
                new CardContent { ChildContent = TextSlot("Body") },
                new CardFooter { ChildContent = TextSlot("Footer") },
            }),
        });

        foreach (var (slot, text) in new[]
        {
            ("card-title", "Title"), ("card-description", "Description"), ("card-action", "Action"),
            ("card-content", "Body"), ("card-footer", "Footer"),
        })
        {
            Assert.Equal(text, r.Find($"[data-slot=card] [data-slot={slot}]").Text);
        }
    }

    [Fact]
    public void Label_and_Skeleton_pass_attributes_through()
    {
        using var r = TestRenderer.Render(new Card
        {
            ChildContent = new Slot(() => new Content[]
            {
                new Label { Attributes = [Attr("for", "email")], ChildContent = TextSlot("Email") },
                new Skeleton { Attributes = [Class("h-4 w-48")] },
            }),
        });

        Assert.Equal("email", r.Find("label[data-slot=label]").GetAttribute("for"));
        var skeleton = ClassList(r.Find("[data-slot=skeleton]"));
        Assert.Contains("animate-pulse", skeleton);
        Assert.Contains("w-48", skeleton);
    }

    public static TheoryData<string, Func<Component>, string> NativeControls() => new()
    {
        { "input[data-slot=input]", () => new Input(), "border-input" },
        { "textarea[data-slot=textarea]", () => new Textarea(), "min-h-16" },
        { "[data-slot=checkbox] input", () => new Checkbox(), "appearance-none" },
        { "[data-slot=switch] input", () => new Switch(), "appearance-none" },
    };

    [Theory]
    [MemberData(nameof(NativeControls))]
    public void Native_controls_keep_their_classes_with_and_without_caller_classes(string selector, Func<Component> create, string baseClass)
    {
        using (var r = TestRenderer.Render(create()))
        {
            Assert.Contains(baseClass, ClassList(r.Find(selector)));
        }

        var withClass = create();
        withClass.Attributes = [Class("extra")];
        using (var r = TestRenderer.Render(withClass))
        {
            var classes = ClassList(r.Find(selector));
            Assert.Contains(baseClass, classes);
            Assert.Contains("extra", classes);
        }
    }

    [Fact]
    public void Input_writes_to_a_bound_signal_and_reports_changes()
    {
        var value = new Signal<string>("a");
        var reported = new List<string>();
        using var r = TestRenderer.Render(new Input
        {
            Value = value,
            OnValueChange = reported.Add,
            Attributes = [Attr("placeholder", "Email"), Class("max-w-sm")],
        });

        var input = r.Find("input[data-slot=input]");
        Assert.Equal("a", input.Value);
        Assert.Equal("Email", input.GetAttribute("placeholder"));
        Assert.Contains("max-w-sm", ClassList(input));

        r.Input(input, "abc");
        Assert.Equal("abc", value.Value);
        Assert.Equal(["abc"], reported);

        value.Value = "reset";
        Assert.Equal("reset", input.Value);
    }

    [Fact]
    public void Input_without_a_signal_keeps_its_own_value()
    {
        using var r = TestRenderer.Render(new Input { DefaultValue = "start" });

        var input = r.Find("input");
        Assert.Equal("start", input.Value);
        r.Input(input, "typed");
        Assert.Equal("typed", input.Value);
    }

    [Fact]
    public void Input_binds_to_a_field()
    {
        var field = new Field<string>("");
        using var r = TestRenderer.Render(new Input { Field = field });

        r.Input(r.Find("input"), "hello");

        Assert.Equal("hello", field.Value);
    }

    [Fact]
    public void Textarea_writes_to_a_bound_signal()
    {
        var value = new Signal<string>("");
        using var r = TestRenderer.Render(new Textarea { Value = value, Attributes = [Attr("rows", "4")] });

        var textarea = r.Find("textarea[data-slot=textarea]");
        Assert.Equal("4", textarea.GetAttribute("rows"));
        r.Input(textarea, "line 1");
        Assert.Equal("line 1", value.Value);
    }

    [Fact]
    public void Checkbox_toggles_its_signal_and_data_state()
    {
        var isChecked = new Signal<bool>(false);
        var reported = new List<bool>();
        using var r = TestRenderer.Render(new Checkbox
        {
            Checked = isChecked,
            OnCheckedChange = reported.Add,
            Attributes = [Attr("id", "terms"), Attr("aria-label", "Accept")],
        });

        var input = r.Find("input#terms");
        Assert.Equal("checkbox", input.GetAttribute("type"));
        Assert.Equal("Accept", input.GetAttribute("aria-label"));
        Assert.Equal("unchecked", input.GetAttribute("data-state"));

        r.Dispatch(input, new DomEvent("change", isChecked: true));

        Assert.True(isChecked.Value);
        Assert.Equal([true], reported);
        Assert.Equal("checked", input.GetAttribute("data-state"));
        Assert.Equal("checked", r.Find("[data-slot=checkbox]").GetAttribute("data-state"));
        Assert.Equal(true, input.GetProperty("checked"));
    }

    [Fact]
    public void Checkbox_starts_from_default_checked()
    {
        using var r = TestRenderer.Render(new Checkbox { DefaultChecked = true });

        Assert.Equal("checked", r.Find("input").GetAttribute("data-state"));
    }

    [Fact]
    public void Checkbox_indeterminate_follows_its_signal()
    {
        var some = new Signal<bool>(true);
        using var r = TestRenderer.Render(new Checkbox { Indeterminate = some });
        Assert.Equal(true, r.Find("input").GetProperty("indeterminate"));

        some.Value = false;

        Assert.Equal(false, r.Find("input").GetProperty("indeterminate"));
    }

    [Fact]
    public void Checkbox_binds_to_a_field()
    {
        var field = new Field<bool>(false);
        using var r = TestRenderer.Render(new Checkbox { Field = field });

        r.Dispatch(r.Find("input"), new DomEvent("change", isChecked: true));

        Assert.True(field.Value);
        Assert.Equal("checked", r.Find("input").GetAttribute("data-state"));
    }

    [Fact]
    public void Switch_has_role_switch_and_moves_with_its_state()
    {
        var on = new Signal<bool>(false);
        using var r = TestRenderer.Render(new Switch { Checked = on, Attributes = [Attr("aria-label", "Airplane mode")] });

        var input = r.Find("input[role=switch]");
        Assert.Equal("checkbox", input.GetAttribute("type"));
        Assert.Equal("Airplane mode", input.GetAttribute("aria-label"));
        Assert.Equal("unchecked", r.Find("[data-slot=switch-thumb]").GetAttribute("data-state"));

        r.Dispatch(input, new DomEvent("change", isChecked: true));

        Assert.True(on.Value);
        Assert.Equal("checked", r.Find("[data-slot=switch-thumb]").GetAttribute("data-state"));

        on.Value = false;
        Assert.Equal("unchecked", input.GetAttribute("data-state"));
    }

    private static Tabs AccountTabs(Signal<string>? value = null, Action<string>? onChange = null) => new()
    {
        Value = value,
        DefaultValue = "account",
        OnValueChange = onChange,
        ChildContent = new Slot(() => new Content[]
        {
            new TabsList
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new TabsTrigger { Value = "account", ChildContent = TextSlot("Account") },
                    new TabsTrigger { Value = "password", ChildContent = TextSlot("Password") },
                }),
            },
            new TabsContent { Value = "account", ChildContent = TextSlot("Account settings") },
            new TabsContent { Value = "password", ChildContent = TextSlot("Change password") },
        }),
    };

    [Fact]
    public void Tabs_show_the_default_tab_with_styled_parts()
    {
        using var r = TestRenderer.Render(AccountTabs());

        Assert.Equal("horizontal", r.Find("[data-slot=tabs]").GetAttribute("data-orientation"));
        Assert.Equal("tablist", r.Find("[data-slot=tabs-list]").GetAttribute("role"));
        var triggers = r.FindAll("[data-slot=tabs-trigger]");
        Assert.Equal(2, triggers.Count);
        Assert.Equal("active", triggers[0].GetAttribute("data-state"));
        Assert.Equal("true", triggers[0].GetAttribute("aria-selected"));
        Assert.Equal("inactive", triggers[1].GetAttribute("data-state"));
        Assert.Equal("tabpanel", r.Find("[data-slot=tabs-content][data-state=active]").GetAttribute("role"));
        Assert.Equal("Account settings", r.Find("[data-slot=tabs-content][data-state=active]").Text);
    }

    [Fact]
    public void Clicking_a_tab_selects_it_and_updates_the_bound_value()
    {
        var value = new Signal<string>("account");
        var reported = new List<string>();
        using var r = TestRenderer.Render(AccountTabs(value, reported.Add));

        r.Click(r.FindAll("[data-slot=tabs-trigger]")[1]);

        Assert.Equal("password", value.Value);
        Assert.Equal(["password"], reported);
        Assert.Equal("Change password", r.Find("[data-slot=tabs-content][data-state=active]").Text);
    }

    [Fact]
    public void Collapsible_opens_and_closes_from_its_button()
    {
        var open = new Signal<bool>(false);
        using var r = TestRenderer.Render(new Collapsible
        {
            Open = open,
            Trigger = TextSlot("Details"),
            ChildContent = TextSlot("More text"),
            Attributes = [Class("max-w-md")],
        });

        var root = r.Find("[data-slot=collapsible]");
        Assert.Contains("max-w-md", ClassList(root));
        Assert.Equal("closed", root.GetAttribute("data-state"));
        var button = r.Find("[data-slot=collapsible] button");
        Assert.Equal("false", button.GetAttribute("aria-expanded"));
        Assert.Contains("Details", button.Text);

        r.Click(button);

        Assert.True(open.Value);
        Assert.Equal("open", root.GetAttribute("data-state"));
        Assert.Equal("true", button.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Tabs_trigger_can_be_disabled()
    {
        using var r = TestRenderer.Render(new Tabs
        {
            DefaultValue = "a",
            ChildContent = new Slot(() => new Content[]
            {
                new TabsList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new TabsTrigger { Value = "a" },
                        new TabsTrigger { Value = "b", Disabled = true },
                    }),
                },
            }),
        });

        Assert.NotNull(r.FindAll("[role=tab]")[1].GetAttribute("disabled"));
    }

    [Fact]
    public void Direction_comes_from_the_provider_unless_the_component_sets_its_own()
    {
        var dir = new Signal<string>("rtl");
        using var r = TestRenderer.Render(new DirectionProvider
        {
            Dir = dir,
            ChildContent = new Slot(() => new Content[]
            {
                new Tabs { Attributes = [Id("inherited")] },
                new Tabs { Dir = "ltr", Attributes = [Id("own")] },
            }),
        });

        Assert.Equal("rtl", r.Find("#inherited").GetAttribute("dir"));
        Assert.Equal("ltr", r.Find("#own").GetAttribute("dir"));

        dir.Value = "ltr";
        Assert.Equal("ltr", r.Find("#inherited").GetAttribute("dir"));
    }

    [Fact]
    public void Without_a_provider_no_direction_is_set()
    {
        using var r = TestRenderer.Render(new Tabs { Attributes = [Id("tabs")] });

        Assert.Null(r.Find("#tabs").GetAttribute("dir"));
    }

    [Theory]
    [InlineData("start", "bottom", "rtl", "end")]
    [InlineData("end", "top", "rtl", "start")]
    [InlineData("center", "bottom", "rtl", "center")]
    [InlineData("start", "left", "rtl", "start")]
    [InlineData("start", "bottom", "ltr", "start")]
    public void Alignment_is_mirrored_above_and_below_in_right_to_left(string align, string side, string dir, string expected)
    {
        string? actual = null;
        using var r = TestRenderer.Render(new DirectionProvider
        {
            Dir = dir,
            ChildContent = new Slot(() =>
            {
                actual = Direction.Align(align, side, default);
                return Text("");
            }),
        });

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Dialog_opens_from_its_trigger_and_closes_from_the_corner_button()
    {
        var open = new Signal<bool>(false);
        using var r = TestRenderer.Render(new Dialog
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new DialogTrigger { ChildContent = TextSlot("Edit") },
                new DialogContent { CloseLabel = "Stäng", ChildContent = new Slot(() => new DialogTitle { ChildContent = TextSlot("Profile") }) },
            }),
        });

        r.Click(r.Find("[data-slot=dialog-trigger]"));
        Assert.True(open.Value);

        r.Click(r.Find("[aria-label=Stäng]"));
        Assert.False(open.Value);
    }

    [Fact]
    public void Dialog_corner_button_can_be_left_out()
    {
        using var r = TestRenderer.Render(new Dialog
        {
            DefaultOpen = true,
            ChildContent = new Slot(() => new DialogContent { ShowClose = false }),
        });

        Assert.Empty(r.FindAll("[data-slot=dialog-close-icon]"));
    }

    [Fact]
    public void Trigger_with_variant_none_has_no_look()
    {
        using var r = TestRenderer.Render(new Dialog
        {
            ChildContent = new Slot(() => new DialogTrigger { Variant = "none", Attributes = [Class("mine")] }),
        });

        Assert.Equal(["mine"], ClassList(r.Find("button")));
    }

    [Fact]
    public void Alert_dialog_action_runs_the_handler_and_closes()
    {
        var open = new Signal<bool>(true);
        var deleted = false;
        using var r = TestRenderer.Render(new AlertDialog
        {
            Open = open,
            ChildContent = new Slot(() => new AlertDialogContent
            {
                ChildContent = new Slot(() => new AlertDialogAction { Attributes = [OnClick(() => deleted = true)] }),
            }),
        });

        r.Click(r.Find("[data-slot=alert-dialog-action]"));

        Assert.True(deleted);
        Assert.False(open.Value);
    }

    [Fact]
    public void Dropdown_menu_items_report_their_selection()
    {
        var picked = "";
        var wrap = new Signal<bool>(false);
        var size = new Signal<string>("s");
        using var r = TestRenderer.Render(new DropdownMenu
        {
            DefaultOpen = true,
            ChildContent = new Slot(() => new Content[]
            {
                new DropdownMenuTrigger(),
                new DropdownMenuContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new DropdownMenuItem { OnSelect = _ => picked = "copy" },
                        new DropdownMenuCheckboxItem { Checked = wrap },
                        new DropdownMenuRadioGroup
                        {
                            Value = size,
                            ChildContent = new Slot(() => new Content[]
                            {
                                new DropdownMenuRadioItem { Value = "s" },
                                new DropdownMenuRadioItem { Value = "l" },
                            }),
                        },
                    }),
                },
            }),
        });

        // Picking an item closes the menu.
        var trigger = r.Find("[data-slot=dropdown-menu-trigger]");
        r.Click(r.Find("[role=menuitem]"));
        r.Click(trigger);
        r.Click(r.Find("[role=menuitemcheckbox]"));
        r.Click(trigger);
        r.Click(r.FindAll("[role=menuitemradio]")[1]);

        Assert.Equal("copy", picked);
        Assert.True(wrap.Value);
        Assert.Equal("l", size.Value);
    }

    [Fact]
    public void Select_shows_the_text_of_the_picked_option()
    {
        var value = new Signal<string?>(null);
        using var r = TestRenderer.Render(new Select
        {
            Value = value,
            DefaultOpen = true,
            ChildContent = new Slot(() => new Content[]
            {
                new SelectTrigger { ChildContent = new Slot(() => new SelectValue { Placeholder = "Pick" }) },
                new SelectContent { ChildContent = new Slot(() => new SelectItem { Value = "se", TextValue = "Sweden" }) },
            }),
        });
        Assert.Equal("Pick", r.Find("[data-slot=select-value]").Text);
        Assert.Equal("Sweden", r.Find("[role=option]").Text);

        r.Click(r.Find("[role=option]"));

        Assert.Equal("se", value.Value);
        Assert.Equal("Sweden", r.Find("[data-slot=select-value]").Text);
    }

    [Fact]
    public void Accordion_opens_one_item_at_a_time()
    {
        using var r = TestRenderer.Render(new Accordion
        {
            DefaultValue = "a",
            ChildContent = new Slot(() => new Content[] { Item("a"), Item("b") }),
        });

        r.Click(r.FindAll("[data-slot=accordion-trigger]")[1]);

        Assert.Equal(["closed", "open"], r.FindAll("[data-slot=accordion-content]").Select(e => e.GetAttribute("data-state")));

        static AccordionItem Item(string value) => new()
        {
            Value = value,
            ChildContent = new Slot(() => new Content[] { new AccordionTrigger(), new AccordionContent() }),
        };
    }

    [Fact]
    public void Radio_group_shares_a_name_and_updates_its_signal()
    {
        var value = new Signal<string>("a");
        var changes = new List<string>();
        using var r = TestRenderer.Render(new RadioGroup
        {
            Value = value,
            OnValueChange = changes.Add,
            ChildContent = new Slot(() => new Content[] { new RadioGroupItem { Value = "a" }, new RadioGroupItem { Value = "b" } }),
        });
        var inputs = r.FindAll("input[type=radio]");
        Assert.Equal(inputs[0].GetAttribute("name"), inputs[1].GetAttribute("name"));
        Assert.False(string.IsNullOrEmpty(inputs[0].GetAttribute("name")));

        r.Dispatch(inputs[1], new DomEvent("change", isChecked: true));

        Assert.Equal("b", value.Value);
        Assert.Equal(["b"], changes);
        Assert.Equal("unchecked", inputs[0].GetAttribute("data-state"));
        Assert.Equal("checked", inputs[1].GetAttribute("data-state"));
    }

    [Fact]
    public void Disabled_radio_group_disables_every_item()
    {
        using var r = TestRenderer.Render(new RadioGroup
        {
            Disabled = true,
            ChildContent = new Slot(() => new RadioGroupItem { Value = "a" }),
        });

        Assert.NotNull(r.Find("input").GetAttribute("disabled"));
    }
}
