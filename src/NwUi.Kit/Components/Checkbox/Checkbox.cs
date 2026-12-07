using System;
using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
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
        "checked:border-primary checked:bg-primary dark:checked:bg-primary " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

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
            Attr("data-slot", "checkbox"),
            Attr("data-state", dataState),
            Class("relative inline-flex size-4 shrink-0 items-center justify-center"),
            Html.Input(
                Type("checkbox"),
                Attr("data-state", dataState),
                field is not null ? Spread(Bind(field)) : Spread(Html.Checked(() => state.Value), OnChange(e => state.Value = e.Checked)),
                onChange is null ? Spread() : OnChange(e => onChange(e.Checked)),
                Class(Classes),
                // Splat joins the caller's class with the base class only when the caller passes one.
                Splat(Attributes, Classes)),
            SvgEl("svg",
                Attr("viewBox", "0 0 24 24"),
                Attr("fill", "none"),
                Attr("stroke", "currentColor"),
                Attr("stroke-width", "3"),
                Attr("stroke-linecap", "round"),
                Attr("stroke-linejoin", "round"),
                Attr("aria-hidden", "true"),
                Class("pointer-events-none absolute size-3.5 text-primary-foreground opacity-0 peer-checked:opacity-100"),
                SvgEl("path", Attr("d", "M20 6 9 17l-5-5"))));
    }
}
