using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Shows the toasts: short messages in a corner of the screen. Put one in the app's root, and show a toast from anywhere
/// with <c>Toasts.Default.Show("Saved")</c>.
/// </summary>
/// <remarks>
/// A toast goes away by itself, but not while the pointer or focus is on one, and never if it is an error or has a button:
/// those wait for the user. Screen readers hear the message without focus moving. A toast cannot be reached while a
/// modal dialog is open, so say what concerns the dialog inside it.
/// </remarks>
public sealed class Toaster : Component
{
    /// <summary>The toasts to show; <c>Toasts.Default</c> unless you keep your own.</summary>
    public Toasts Toasts { get; set; } = Toasts.Default;

    /// <summary>
    /// <c>bottom-end</c> (default), <c>bottom-center</c>, <c>bottom-start</c>, <c>top-end</c>, <c>top-center</c> or
    /// <c>top-start</c>. Start and end follow the reading direction.
    /// </summary>
    public string Position { get; set; } = "bottom-end";

    /// <summary>The accessible name of the area.</summary>
    public string Label { get; set; } = "Notifications";

    /// <summary>The accessible name of a toast's close button.</summary>
    public string CloseLabel { get; set; } = "Close";

    protected override Node Build()
    {
        var toasts = Toasts;
        var closeLabel = CloseLabel;
        var hovered = new Signal<bool>(false);
        var focused = new Signal<bool>(false);
        Element region = null!;
        region = Section(
            Attr("data-slot", "toaster"),
            Attr("aria-label", Label),
            Attr("tabindex", "-1"),
            On("pointerenter", () => hovered.Value = true),
            On("pointerleave", () => hovered.Value = false),
            Splat(Attributes, "pointer-events-none fixed z-50 flex w-full flex-col gap-2 p-4 outline-none sm:max-w-sm " + Place(Position)),
            Each(
                () => toasts.Items.Value,
                t => t.Id,
                t => new ToastItem
                {
                    Toast = t,
                    Paused = () => hovered.Value || focused.Value,
                    Focused = focused,
                    CloseLabel = closeLabel,
                    Close = () =>
                    {
                        // The button goes away with the toast. Keep focus here, not at the top of the page.
                        region.Focus();
                        focused.Value = false;
                        toasts.Dismiss(t.Id);
                    },
                    Expire = () => toasts.Dismiss(t.Id),
                }.Render()));

        return Div(
            Class("contents"),
            region,
            Announcer(toasts, errors: false),
            Announcer(toasts, errors: true));
    }

    // Separate from the toasts, and always there: a live region has to exist before its text does, and in the visible
    // toasts the buttons would be read out too.
    private static Element Announcer(Toasts toasts, bool errors) => Div(
        Attr("role", errors ? "alert" : "status"),
        Attr("data-slot", "toast-announcer"),
        Class("sr-only"),
        Each(
            () => toasts.ToAnnounce(errors),
            t => t.Id,
            t => new ToastAnnouncement { Toast = t, Done = () => toasts.Announced(t.Id) }.Render()));

    private static string Place(string position) => position switch
    {
        "bottom-center" => "inset-x-0 bottom-0 mx-auto",
        "bottom-start" => "start-0 bottom-0",
        "top-end" => "end-0 top-0",
        "top-center" => "inset-x-0 top-0 mx-auto",
        "top-start" => "start-0 top-0",
        _ => "end-0 bottom-0",
    };
}

/// <summary>The toasts of an app. Use <see cref="Default"/>, or one of your own with <see cref="Toaster.Toasts"/>.</summary>
public sealed class Toasts
{
    private const int DefaultDuration = 5000;

    private int lastId;

    /// <summary>The toasts a <see cref="Toaster"/> shows unless told otherwise. On a server, use one per request instead.</summary>
    public static Toasts Default { get; } = new();

    /// <summary>The most toasts on screen at a time. The oldest makes room for a new one.</summary>
    public int Limit { get; set; } = 4;

    internal Signal<IReadOnlyList<Toast>> Items { get; } = new(Array.Empty<Toast>());

    private Signal<IReadOnlyList<Toast>> Unannounced { get; } = new(Array.Empty<Toast>());

    /// <summary>Shows a toast.</summary>
    /// <param name="title">The message.</param>
    /// <param name="description">More about it, on a line of its own.</param>
    /// <param name="variant"><c>default</c>, <c>success</c> or <c>destructive</c>.</param>
    /// <param name="duration">Milliseconds until it goes away; 0 for never. Null is five seconds, or never for an error and for a toast with a button.</param>
    /// <param name="action">The text of a button, such as "Undo".</param>
    /// <param name="onAction">What the button does. The toast then closes.</param>
    /// <returns>A number to <see cref="Dismiss"/> it with.</returns>
    public int Show(string title, string? description = null, string variant = "default", int? duration = null, string? action = null, Action? onAction = null)
    {
        var stays = variant == "destructive" || action is not null;
        var toast = new Toast(++lastId, title, description, variant, duration ?? (stays ? 0 : DefaultDuration), action, onAction);
        var items = new List<Toast>(Items.Peek());
        while (items.Count > 0 && items.Count >= Limit)
        {
            // One that would go away by itself, rather than one that waits for the user.
            var oldest = items.FindIndex(t => t.Duration > 0);
            items.RemoveAt(oldest < 0 ? 0 : oldest);
        }

        items.Add(toast);
        Items.Value = items;
        Unannounced.Value = new List<Toast>(Unannounced.Peek()) { toast };
        return toast.Id;
    }

    /// <summary>Shows that something worked.</summary>
    public int Success(string title, string? description = null) => Show(title, description, "success");

    /// <summary>Shows that something went wrong. It stays until the user closes it.</summary>
    public int Error(string title, string? description = null) => Show(title, description, "destructive");

    /// <summary>Closes a toast.</summary>
    public void Dismiss(int id) => Items.Value = Without(Items.Peek(), id);

    /// <summary>Closes all of them.</summary>
    public void Clear() => Items.Value = Array.Empty<Toast>();

    internal IReadOnlyList<Toast> ToAnnounce(bool errors)
    {
        var result = new List<Toast>();
        foreach (var toast in Unannounced.Value)
        {
            if ((toast.Variant == "destructive") == errors)
            {
                result.Add(toast);
            }
        }

        return result;
    }

    internal void Announced(int id) => Unannounced.Value = Without(Unannounced.Peek(), id);

    private static List<Toast> Without(IReadOnlyList<Toast> toasts, int id)
    {
        var result = new List<Toast>(toasts.Count);
        foreach (var toast in toasts)
        {
            if (toast.Id != id)
            {
                result.Add(toast);
            }
        }

        return result;
    }
}

internal sealed class Toast(int id, string title, string? description, string variant, int duration, string? action, Action? onAction)
{
    public int Id => id;

    public string Title => title;

    public string? Description => description;

    public string Variant => variant;

    public int Duration => duration;

    public string? Action => action;

    public Action? OnAction => onAction;
}

internal sealed class ToastItem : Component
{
    public Toast Toast { get; set; } = null!;

    public Func<bool> Paused { get; set; } = null!;

    public Signal<bool> Focused { get; set; } = null!;

    public Action Close { get; set; } = null!;

    public Action Expire { get; set; } = null!;

    public string CloseLabel { get; set; } = "Close";

    protected override Node Build()
    {
        var toast = Toast;
        if (toast.Duration > 0)
        {
            // Pausing ends the effect's run and the timer with it. The toast gets its full time again after that.
            _ = new Effect(() =>
            {
                if (!Paused())
                {
                    After(toast.Duration, Expire);
                }
            });
        }

        return Div(
            Attr("data-slot", "toast"),
            Attr("data-variant", toast.Variant),
            On("focusin", () => Focused.Value = true),
            On("focusout", () => Focused.Value = false),
            Class(
                "pointer-events-auto relative flex items-start gap-3 rounded-lg border bg-popover p-4 pe-10 text-sm text-popover-foreground shadow-lg " +
                "transition-[opacity,translate] duration-200 starting:translate-y-2 starting:opacity-0 motion-reduce:transition-none " +
                "data-[variant=destructive]:border-destructive/50"),
            toast.Variant switch
            {
                "success" => new Icon { Of = Lucide.CircleCheck, Attributes = [Class("size-5 shrink-0")] },
                "destructive" => new Icon { Of = Lucide.CircleExclamationPoint, Attributes = [Class("size-5 shrink-0 text-destructive")] },
                _ => Spread(),
            },
            Div(
                Class("grid min-w-0 flex-1 gap-1 break-words"),
                P(Attr("data-slot", "toast-title"), Class("font-medium"), Text(toast.Title)),
                toast.Description is null ? Spread() : P(Attr("data-slot", "toast-description"), Class("text-muted-foreground"), Text(toast.Description))),
            toast.Action is null ? Spread() : new Button
            {
                Variant = "outline",
                Size = "sm",
                ChildContent = new Slot(() => Text(toast.Action)),
                Attributes =
                [
                    Attr("data-slot", "toast-action"),
                    OnClick(() =>
                    {
                        // First, so that the action can move focus on.
                        Close();
                        toast.OnAction?.Invoke();
                    }),
                ],
            },
            Html.Button(
                Type("button"),
                Attr("data-slot", "toast-close"),
                Attr("aria-label", CloseLabel),
                Class("absolute end-2 top-2 rounded-sm p-1 text-muted-foreground outline-none transition-colors hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50"),
                OnClick(Close),
                new Icon { Of = Lucide.X, Attributes = [Class("size-4")] }));
    }
}

internal sealed class ToastAnnouncement : Component
{
    public Toast Toast { get; set; } = null!;

    public Action Done { get; set; } = null!;

    protected override Node Build()
    {
        // Long enough to be read out. After that it is only a copy of the toast.
        After(3000, Done);
        return P(Text(Toast.Description is null ? Toast.Title : Toast.Title + ". " + Toast.Description));
    }
}
