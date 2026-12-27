using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>A button that is on or off, such as bold in an editor. With only an icon in it, name it with <c>aria-label</c>.</summary>
/// <remarks>Controlled with <see cref="Pressed"/> (<c>@bind-Pressed</c>) or uncontrolled from <see cref="DefaultPressed"/>.</remarks>
public sealed class Toggle : Component
{
    /// <summary>Controls whether it is on (<c>@bind-Pressed</c>).</summary>
    public Signal<bool>? Pressed { get; set; }

    /// <summary>Whether it starts on, when <see cref="Pressed"/> is not set.</summary>
    public bool DefaultPressed { get; set; }

    /// <summary>Called when the user turns it on or off.</summary>
    public Action<bool>? OnPressedChange { get; set; }

    public Prop<bool> Disabled { get; set; } = false;

    /// <summary><c>default</c> or <c>outline</c>.</summary>
    public string Variant { get; set; } = "default";

    /// <summary><c>default</c>, <c>sm</c> or <c>lg</c>.</summary>
    public string Size { get; set; } = "default";

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var pressed = Pressed ?? new Signal<bool>(DefaultPressed);
        var disabled = Disabled;
        return Html.Button(
            Type("button"),
            Attr("data-slot", "toggle"),
            Attr("aria-pressed", () => pressed.Value ? "true" : "false"),
            Attr("data-state", () => pressed.Value ? "on" : "off"),
            Attr("disabled", () => disabled.Value ? "" : null),
            OnClick(() =>
            {
                pressed.Value = !pressed.Peek();
                OnPressedChange?.Invoke(pressed.Peek());
            }),
            Splat(Attributes, ToggleStyles.Classes(Variant, Size) + " rounded-md"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The classes of a <see cref="Toggle"/>, apart from its rounded corners.</summary>
public static class ToggleStyles
{
    private const string Base =
        "inline-flex shrink-0 items-center justify-center gap-2 text-sm font-medium whitespace-nowrap transition-[color,background-color,box-shadow] outline-none " +
        "hover:bg-muted hover:text-foreground data-[state=on]:bg-accent data-[state=on]:text-accent-foreground " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:pointer-events-none disabled:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4 ";

    /// <summary>All classes for a variant and size; unknown values fall back to the defaults.</summary>
    public static string Classes(string? variant = "default", string? size = "default") => Base + Look(variant) + " " + SizeOf(size);

    private static string Look(string? variant) => variant switch
    {
        "outline" => "border border-input bg-transparent shadow-xs",
        _ => "bg-transparent",
    };

    private static string SizeOf(string? size) => size switch
    {
        "sm" => "h-8 min-w-8 px-1.5",
        "lg" => "h-10 min-w-10 px-2.5",
        _ => "h-9 min-w-9 px-2",
    };
}
