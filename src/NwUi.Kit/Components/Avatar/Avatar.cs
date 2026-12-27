using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A round picture of a person or a team. Compose it from an <see cref="AvatarImage"/> and an <see cref="AvatarFallback"/>.
/// A size above <c>lg</c> is a class, such as <c>size-16</c>.
/// </summary>
public sealed class Avatar : Component
{
    internal static readonly Context<Signal<bool>?> Loaded = new("NwUi.Kit.Avatar", null);

    /// <summary><c>default</c>, <c>sm</c> or <c>lg</c>.</summary>
    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Provide(Loaded, new Signal<bool>(false));
        return Span(
            Attr("data-slot", "avatar"),
            Splat(Attributes, "relative flex shrink-0 overflow-hidden rounded-full " + SizeOf(Size)),
            ChildContent is null ? Spread() : ChildContent);
    }

    private static string SizeOf(string? size) => size switch
    {
        "sm" => "size-6",
        "lg" => "size-10",
        _ => "size-8",
    };
}

/// <summary>The picture. It shows once it has loaded, and the fallback until then or if it can't be loaded.</summary>
public sealed class AvatarImage : Component
{
    /// <summary>The picture's address.</summary>
    public Prop<string> Src { get; set; } = "";

    /// <summary>Who it is, for screen readers. Leave it empty when the name is next to the picture.</summary>
    public Prop<string> Alt { get; set; } = "";

    protected override Node Build()
    {
        var loaded = Use(Avatar.Loaded) ?? new Signal<bool>(false);
        var alt = Alt;
        var src = Src;
        OnCleanup(() => loaded.Value = false);
        return Img(
            Attr("data-slot", "avatar-image"),
            Attr("alt", () => alt.Value),
            Attr("hidden", () => loaded.Value ? null : ""),
            On("load", () => loaded.Value = true),
            On("error", () => loaded.Value = false),
            Splat(Attributes, "aspect-square size-full object-cover"),
            Attr("src", () => src.Value.Length == 0 ? null : src.Value));
    }
}

/// <summary>Shown while there is no picture: initials or an icon.</summary>
public sealed class AvatarFallback : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var loaded = Use(Avatar.Loaded);
        return Span(
            Attr("data-slot", "avatar-fallback"),
            Attr("hidden", () => loaded?.Value == true ? "" : null),
            Splat(Attributes, "flex size-full items-center justify-center rounded-full bg-muted text-xs font-medium text-foreground select-none"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>Avatars that overlap each other in a row.</summary>
public sealed class AvatarGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "avatar-group"),
        Splat(Attributes, "flex *:not-first:-ms-1.5 *:data-[slot=avatar]:ring-2 *:data-[slot=avatar]:ring-background"),
        ChildContent is null ? Spread() : ChildContent);
}
