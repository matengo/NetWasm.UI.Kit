using System;
using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A multi-line text input that grows with its content (where the browser supports <c>field-sizing</c>).
/// Attributes on the tag (rows, placeholder, id, disabled, aria-*, @on…) land on the <c>&lt;textarea&gt;</c>.
/// </summary>
/// <remarks>Binds like <see cref="Input"/>: a <see cref="Field{T}"/>, a <see cref="Signal{T}"/> or its own value.</remarks>
public sealed class Textarea : Component
{
    public const string Classes =
        "flex field-sizing-content min-h-16 w-full rounded-md border border-input bg-transparent px-3 py-2 text-base shadow-xs outline-none transition-[color,box-shadow] md:text-sm dark:bg-input/30 " +
        "placeholder:text-muted-foreground " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    public Signal<string>? Value { get; set; }

    public string DefaultValue { get; set; } = "";

    public Field<string>? Field { get; set; }

    public Action<string>? OnValueChange { get; set; }

    protected override Node Build()
    {
        var onChange = OnValueChange;
        return Html.Textarea(
            Attr("data-slot", "textarea"),
            Field is not null ? Spread(Bind(Field)) : Spread(Bind(Value ?? new Signal<string>(DefaultValue))),
            onChange is null ? Spread() : OnInput(e => onChange(e.Value)),
            Class(Classes),
            // Splat joins the caller's class with the base class only when the caller passes one.
            Splat(Attributes, Classes));
    }
}
