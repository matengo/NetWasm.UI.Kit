using System;
using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A checkbox: a native <c>&lt;input type="checkbox"&gt;</c> drawn with Tailwind, so keyboard, forms and
/// labels work as usual. Attributes on the tag (id, name, disabled, aria-*, @on…) land on the input.
/// </summary>
/// <remarks>
/// Controlled with <see cref="Checked"/> (<c>@bind-Checked</c>) or a <see cref="Field"/>; otherwise it keeps its
/// own state from <see cref="DefaultChecked"/>. <see cref="OnCheckedChange"/> reports a change the user made.
/// The input and the wrapper carry <c>data-state="checked|unchecked"</c>.
/// </remarks>
public sealed class Checkbox : Component
{
    public const string Classes =
        "peer size-4 shrink-0 appearance-none rounded-[4px] border border-input shadow-xs outline-none transition-shadow dark:bg-input/30 " +
        "checked:border-primary checked:bg-primary dark:checked:bg-primary indeterminate:border-primary indeterminate:bg-primary dark:indeterminate:bg-primary " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Field<bool>? Field { get; set; }

    /// <summary>Shows a dash, for a checkbox that stands for others of which only some are checked.</summary>
    public Prop<bool> Indeterminate { get; set; } = false;

    public Action<bool>? OnCheckedChange { get; set; }

    protected override Node Build()
    {
        var field = Field;
        var state = Checked ?? new Signal<bool>(DefaultChecked);
        Func<bool> isChecked = field is not null ? () => field.Value : () => state.Value;
        Func<string?> dataState = () => isChecked() ? "checked" : "unchecked";
        var onChange = OnCheckedChange;
        var indeterminate = Indeterminate;

        return Span(
            Attr("data-slot", "checkbox"),
            Attr("data-state", dataState),
            Class("relative inline-flex size-4 shrink-0 items-center justify-center align-middle"),
            Html.Input(
                Type("checkbox"),
                Attr("data-state", dataState),
                field is not null ? Spread(Bind(field)) : Spread(Html.Checked(() => state.Value), OnChange(e => state.Value = e.Checked)),
                onChange is null ? Spread() : OnChange(e => onChange(e.Checked)),
                NetWasm.UI.Attr.BoolProperty("indeterminate", () => indeterminate.Value),
                Class(Classes),
                // Splat joins the caller's class with the base class only when the caller passes one.
                Splat(Attributes, Classes)),
            new Icon { Of = Lucide.Check, StrokeWidth = "3", Attributes = [Class("pointer-events-none absolute size-3.5 text-primary-foreground opacity-0 peer-checked:opacity-100 peer-indeterminate:opacity-0")] },
            new Icon { Of = Lucide.Minus, StrokeWidth = "3", Attributes = [Class("pointer-events-none absolute size-3.5 text-primary-foreground opacity-0 peer-indeterminate:opacity-100")] });
    }
}
