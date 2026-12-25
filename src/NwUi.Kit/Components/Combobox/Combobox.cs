using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;
using P = NetWasm.UI.Primitives;

namespace NwUi.Kit;

/// <summary>
/// A text input with a list of suggestions to pick one value from. Compose it from <see cref="ComboboxInput"/> and
/// <see cref="ComboboxContent"/> with <see cref="ComboboxItem"/>s.
/// </summary>
/// <remarks>
/// You decide which items to show: bind <see cref="Query"/>, and render the ones that match it, for example with
/// <see cref="ComboboxFilter"/>. That way a list can come from a server too. Behaviour comes from the
/// NetWasm.UI.Primitives combobox: arrow keys, Home, End, Enter, Escape, and a hidden input when <see cref="Name"/> is
/// set, so it posts with a form.
/// </remarks>
public sealed class Combobox : Component
{
    /// <summary>The picked value; null when nothing is picked.</summary>
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string>? OnValueChange { get; set; }

    /// <summary>What to filter the items by: what the user has typed since the list opened, and empty while it is closed.</summary>
    public Signal<string>? Query { get; set; }

    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary>Accept text that is not in the list as the value.</summary>
    public bool AllowCustomValue { get; set; }

    public bool Required { get; set; }

    public string? Name { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var text = new Signal<string>("");
        var open = Open ?? new Signal<bool>(DefaultOpen);
        if (Query is { } query)
        {
            // The input also shows the picked item's text. Filtering by that would leave only that item in the list.
            var settled = "";
            _ = new Effect(() =>
            {
                var current = text.Value;
                if (!open.Value)
                {
                    settled = current;
                }

                query.Value = current == settled ? "" : current;
            });
        }

        return new P.Combobox
        {
            Value = Value,
            DefaultValue = DefaultValue,
            OnValueChange = OnValueChange,
            Query = text,
            Open = open,
            OnOpenChange = OnOpenChange,
            Disabled = Disabled,
            AllowCustomValue = AllowCustomValue,
            Required = Required,
            Name = Name,
            ChildContent = ChildContent,
            Attributes = [Attr("data-slot", "combobox"), .. Attributes],
        }.Render();
    }
}

/// <summary>The label of the input and the list. Without one, give both the input and the content an <c>aria-label</c>.</summary>
public sealed class ComboboxLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.ComboboxLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-label"), Class(ComboboxStyles.Label), .. Attributes],
    }.Render();
}

/// <summary>
/// The text input. It fills its container, so set the width on an element around it. Attributes on the tag
/// (placeholder, aria-label, …) land on the <c>&lt;input&gt;</c>.
/// </summary>
public sealed class ComboboxInput : Component
{
    protected override Node Build() => Div(
        Attr("data-slot", "combobox-control"),
        Class("relative w-full"),
        new P.ComboboxInput
        {
            Attributes = [Attr("data-slot", "combobox-input"), Class(Input.Classes), Class("pe-9"), .. Attributes],
        },
        new Icon { Of = Lucide.ChevronsUpDown, Attributes = [Class("pointer-events-none absolute end-3 top-1/2 size-4 -translate-y-1/2 opacity-50")] });
}

/// <summary>The list of suggestions. As wide as the input, and it scrolls when there is no room.</summary>
public sealed class ComboboxContent : Component
{
    /// <summary>The side of the input: <c>bottom</c> (default) or <c>top</c>. Flips when there is no room.</summary>
    public string Side { get; set; } = "bottom";

    /// <summary><c>start</c> (default), <c>center</c> or <c>end</c>. Start and end follow the reading direction.</summary>
    public string Align { get; set; } = "start";

    public double SideOffset { get; set; } = 4;

    /// <summary>The reading direction; null follows the nearest <see cref="DirectionProvider"/>. Read when the list is built.</summary>
    public Prop<string?> Dir { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.ComboboxContent
    {
        Side = Side,
        Align = Direction.Align(Align, Side, Dir),
        SideOffset = SideOffset,
        CollisionPadding = 8,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-content"), Class(ComboboxStyles.Content), .. Attributes],
    }.Render();
}

/// <summary>A suggestion. The input shows <see cref="TextValue"/> once it is picked, or <see cref="Value"/> without one. In a <c>@foreach</c>, give it a <c>@key</c>.</summary>
public sealed class ComboboxItem : Component
{
    public string Value { get; set; } = "";

    public string? TextValue { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var content = ChildContent;
        var text = TextValue ?? Value;
        return new P.ComboboxItem
        {
            Value = Value,
            TextValue = text,
            Disabled = Disabled,
            ChildContent = new Slot(() => new Content[]
            {
                content is null ? Text(text) : content,
                new Icon { Of = Lucide.Check, Attributes = [Class(ComboboxStyles.Check)] },
            }),
            Attributes = [Attr("data-slot", "combobox-item"), Class(ComboboxStyles.Item), .. Attributes],
        }.Render();
    }
}

/// <summary>Groups suggestions, named by the <see cref="ComboboxGroupLabel"/> in it.</summary>
public sealed class ComboboxGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.ComboboxGroup
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-group"), .. Attributes],
    }.Render();
}

/// <summary>The heading of a <see cref="ComboboxGroup"/>.</summary>
public sealed class ComboboxGroupLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.ComboboxGroupLabel
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-group-label"), Class(ComboboxStyles.GroupLabel), .. Attributes],
    }.Render();
}

/// <summary>Shown when there are no items.</summary>
public sealed class ComboboxEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new P.ComboboxEmpty
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "combobox-empty"), Class(ComboboxStyles.Empty), .. Attributes],
    }.Render();
}

/// <summary>Matches items with what the user typed.</summary>
public static class ComboboxFilter
{
    /// <summary>
    /// Whether the text contains the query, ignoring case and spaces around the query. Case is ignored for the letters
    /// of Western European languages (a-z, å, é, ø, ü, …); others must match exactly, which keeps the Unicode tables
    /// out of the app.
    /// </summary>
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

    private static char Fold(char c) =>
        c is (>= 'A' and <= 'Z') or (>= '\u00C0' and <= '\u00DE' and not '\u00D7') ? (char)(c + 32) : c;
}

/// <summary>What <see cref="Combobox"/> and <see cref="MultiCombobox"/> have in common.</summary>
internal static class ComboboxStyles
{
    public const string Label = "mb-2 flex w-fit items-center text-sm leading-none font-medium select-none";

    public const string Content =
        "max-h-[min(24rem,var(--nwui-available-height))] w-(--nwui-anchor-width) min-w-32 overflow-x-hidden overflow-y-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md outline-hidden " +
        "not-open:hidden opacity-0 transition-[opacity,translate] duration-150 open:opacity-100 starting:open:opacity-0 " +
        "data-[side=bottom]:starting:open:-translate-y-1 data-[side=top]:starting:open:translate-y-1 motion-reduce:transition-none";

    public const string Item =
        "group/combobox-item relative flex w-full cursor-default items-center gap-2 rounded-sm py-1.5 ps-2 pe-8 text-sm outline-hidden select-none " +
        "data-[highlighted]:bg-accent data-[highlighted]:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0";

    public const string Check = "absolute end-2 size-4 opacity-0 group-data-[state=checked]/combobox-item:opacity-100";

    public const string GroupLabel = "px-2 py-1.5 text-xs text-muted-foreground";

    public const string Empty = "py-6 text-center text-sm text-muted-foreground";
}
