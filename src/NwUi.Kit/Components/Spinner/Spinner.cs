using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>Shows that something is going on. It has the size and colour of an icon, so it fits in a button.</summary>
public sealed class Spinner : Component
{
    /// <summary>What screen readers say. Set it to an empty text when the text next to it says so already.</summary>
    public string Label { get; set; } = "Loading";

    protected override Node Build() => Span(
        Attr("data-slot", "spinner"),
        Label is "" ? Attr("aria-hidden", "true") : Spread(Attr("role", "status"), Attr("aria-label", Label)),
        Splat(Attributes, "inline-flex size-4 shrink-0"),
        new Icon { Of = Lucide.LoaderCircle, Attributes = [Class("size-full animate-spin motion-reduce:animate-pulse")] });
}
