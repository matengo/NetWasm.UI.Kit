using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Icons;

/// <summary>
/// Shows an icon as an inline <c>&lt;svg&gt;</c> in the text colour: <c>&lt;Icon Of="@Lucide.Check" class="size-4" /&gt;</c>.
/// Without a class it is 24 pixels.
/// </summary>
public sealed class Icon : Component
{
    /// <summary>The icon.</summary>
    public Prop<IconData> Of { get; set; }

    /// <summary>What the icon means, for assistive technology. Without it the icon is decoration and hidden from it.</summary>
    public string? Label { get; set; }

    /// <summary>The thickness of the lines, on the 24 x 24 grid.</summary>
    public string StrokeWidth { get; set; } = "2";

    /// <inheritdoc />
    protected override Node Build()
    {
        var icon = Of;
        return SvgEl("svg",
            Attr("width", "24"),
            Attr("height", "24"),
            Attr("viewBox", "0 0 24 24"),
            Attr("fill", "none"),
            Attr("stroke", "currentColor"),
            Attr("stroke-width", StrokeWidth),
            Attr("stroke-linecap", "round"),
            Attr("stroke-linejoin", "round"),
            Label is null ? Attr("aria-hidden", "true") : Attr("role", "img"),
            Label is null ? Spread() : Attr("aria-label", Label),
            Splat(Attributes),
            SvgEl("path", Attr("d", () => icon.Value.Path)));
    }
}
