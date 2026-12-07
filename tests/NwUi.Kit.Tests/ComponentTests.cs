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
}
