using System;
using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// An on/off switch: a native <c>&lt;input type="checkbox" role="switch"&gt;</c> with a thumb drawn next to it.
/// Attributes on the tag (id, name, disabled, aria-*, @on…) land on the input.
/// </summary>
/// <remarks>State works like <see cref="Checkbox"/>: <see cref="Checked"/>, <see cref="Field"/> or <see cref="DefaultChecked"/>.</remarks>
public sealed class Switch : Component
{
    public const string Classes =
        "peer absolute inset-0 size-full cursor-pointer appearance-none rounded-full border border-transparent bg-input shadow-xs outline-none transition-all dark:bg-input/80 " +
        "checked:bg-primary dark:checked:bg-primary " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    public const string ThumbClasses =
        "pointer-events-none relative block size-4 translate-x-px rounded-full bg-background ring-0 transition-transform " +
        "peer-checked:translate-x-[calc(100%-1px)] dark:bg-foreground dark:peer-checked:bg-primary-foreground " +
        // translate has no logical form, so right-to-left mirrors it.
        "rtl:-translate-x-px rtl:peer-checked:-translate-x-[calc(100%-1px)]";

    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Field<bool>? Field { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    protected override Node Build()
    {
        var field = Field;
        var state = Checked ?? new Signal<bool>(DefaultChecked);
        Func<bool> isChecked = field is not null ? () => field.Value : () => state.Value;
        Func<string?> dataState = () => isChecked() ? "checked" : "unchecked";
        var onChange = OnCheckedChange;

        return Span(
            Attr("data-slot", "switch"),
            Attr("data-state", dataState),
            Class("relative inline-flex h-[1.15rem] w-8 shrink-0 items-center"),
            Html.Input(
                Type("checkbox"),
                Attr("role", "switch"),
                Attr("data-state", dataState),
                field is not null ? Spread(Bind(field)) : Spread(Html.Checked(() => state.Value), OnChange(e => state.Value = e.Checked)),
                onChange is null ? Spread() : OnChange(e => onChange(e.Checked)),
                Class(Classes),
                // Splat joins the caller's class with the base class only when the caller passes one.
                Splat(Attributes, Classes)),
            Span(Attr("data-slot", "switch-thumb"), Attr("data-state", dataState), Class(ThumbClasses)));
    }
}
