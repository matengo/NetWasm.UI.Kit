using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// How far something has come, as a bar. Name it with <c>aria-label</c> or <c>aria-labelledby</c>. Without a value, it
/// shows that something is going on but not how far it has come.
/// </summary>
public sealed class Progress : Component
{
    /// <summary>How far it has come, from 0 to <see cref="Max"/>; null when that isn't known.</summary>
    public Prop<double?> Value { get; set; } = (double?)null;

    /// <summary>The value when it is done.</summary>
    public Prop<double> Max { get; set; } = 100;

    protected override Node Build()
    {
        var value = Value;
        var max = Max;

        // Whole per cent, so that the text is the same in every culture.
        Func<string?> percent = () => value.Value is { } v && max.Value > 0
            ? ((int)Math.Round(Math.Max(0, Math.Min(1, v / max.Value)) * 100)).ToString()
            : null;
        return Div(
            Attr("data-slot", "progress"),
            Attr("role", "progressbar"),
            Attr("aria-valuemin", "0"),
            Attr("aria-valuemax", "100"),
            Attr("aria-valuenow", percent),
            Attr("data-state", () => percent() switch { null => "indeterminate", "100" => "complete", _ => "loading" }),
            Splat(Attributes, "group/progress h-2 w-full overflow-hidden rounded-full bg-muted"),
            Div(
                Attr("data-slot", "progress-indicator"),
                Class("h-full rounded-full bg-primary transition-[width] duration-300 group-data-[state=indeterminate]/progress:animate-pulse motion-reduce:transition-none"),
                Style(() => "width:" + (percent() ?? "100") + "%")));
    }
}
