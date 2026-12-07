using System;
using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A text input. Attributes on the tag (type, placeholder, id, name, disabled, aria-*, @on…) land on the
/// <c>&lt;input&gt;</c>.
/// </summary>
/// <remarks>
/// Bind it to a <see cref="Field{T}"/> for forms (validation, touched state, <c>aria-invalid</c>), or to a
/// <see cref="Signal{T}"/> with <c>@bind-Value</c>. Without either it keeps its own value, starting from
/// <see cref="DefaultValue"/>. <see cref="OnValueChange"/> reports every edit.
/// </remarks>
public sealed class Input : Component
{
    public const string Classes =
        "h-9 w-full min-w-0 rounded-md border border-input bg-transparent px-3 py-1 text-base shadow-xs outline-none transition-[color,box-shadow] md:text-sm dark:bg-input/30 " +
        "selection:bg-primary selection:text-primary-foreground placeholder:text-muted-foreground " +
        "file:inline-flex file:h-7 file:border-0 file:bg-transparent file:text-sm file:font-medium file:text-foreground " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50";

    /// <summary>The value, owned by the caller (<c>@bind-Value</c>).</summary>
    public Signal<string>? Value { get; set; }

    /// <summary>The initial value when neither <see cref="Value"/> nor <see cref="Field"/> is set.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>A form field to bind to; takes precedence over <see cref="Value"/>.</summary>
    public Field<string>? Field { get; set; }

    /// <summary>Called with the new value on every edit.</summary>
    public Action<string>? OnValueChange { get; set; }

    protected override Node Build()
    {
        var onChange = OnValueChange;
        return Html.Input(
            Attr("data-slot", "input"),
            Field is not null ? Spread(Bind(Field)) : Spread(Bind(Value ?? new Signal<string>(DefaultValue))),
            onChange is null ? Spread() : OnInput(e => onChange(e.Value)),
            Class(Classes),
            // Splat joins the caller's class with the base class only when the caller passes one.
            Splat(Attributes, Classes));
    }
}
