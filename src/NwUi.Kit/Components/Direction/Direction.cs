using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Sets the reading direction for the components inside it: <c>dir</c> for CSS, plus what CSS cannot mirror, namely the
/// arrow keys in <see cref="Tabs"/> and the <c>start</c>/<c>end</c> alignment of popovers, menus and selects.
/// A left-to-right app doesn't need it.
/// </summary>
/// <remarks>
/// Arrow keys follow a change of <see cref="Dir"/> at once. A floating panel reads the direction when it is built, so
/// rebuild the page if users can switch direction while the app runs.
/// </remarks>
public sealed class DirectionProvider : Component
{
    /// <summary><c>"ltr"</c> or <c>"rtl"</c>.</summary>
    public Prop<string> Dir { get; set; } = "ltr";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dir = Dir;
        Func<string?> current = () => dir.Value;
        Provide(Direction.Context, current);
        return Div(
            Attr("dir", current),
            Splat(Attributes, baseStyle: "display:contents"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>How the Kit's components find the reading direction. Call it while building a component.</summary>
public static class Direction
{
    internal static readonly Context<Func<string?>> Context = new("NwUi.Kit.Direction", () => null);

    /// <summary>The component's own direction when it is set, else the nearest <see cref="DirectionProvider"/>'s.</summary>
    public static Prop<string?> Resolve(Prop<string?> own)
    {
        var inherited = Use(Context);
        return new Prop<string?>(() => own.Value ?? inherited());
    }

    /// <summary>
    /// Turns a logical alignment into the physical one the primitives take: above and below a trigger, <c>start</c> is
    /// the right edge in a right-to-left layout.
    /// </summary>
    public static string Align(string align, string side, Prop<string?> own)
    {
        if (side == "left" || side == "right" || Resolve(own).Value != "rtl")
        {
            return align;
        }

        return align switch
        {
            "start" => "end",
            "end" => "start",
            _ => align,
        };
    }
}
