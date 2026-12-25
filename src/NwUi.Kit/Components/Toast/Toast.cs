using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Shows the toasts, in the manner of Sonner: short messages stacked in a corner of the screen, that spread out under the
/// pointer. Put one in the app's root, and show a toast from anywhere with <c>Toasts.Default.Show("Saved")</c>.
/// </summary>
/// <remarks>
/// A toast goes away by itself, but not while the pointer or focus is on one, and never if it is an error or has a button:
/// those wait for the user. On a touch screen it can be swiped away. Screen readers hear the message without focus moving.
/// A toast cannot be reached while a modal dialog is open, so say what concerns the dialog inside it.
/// </remarks>
public sealed class Toaster : Component
{
    /// <summary>The toasts to show; <c>Toasts.Default</c> unless you keep your own.</summary>
    public Toasts Toasts { get; set; } = Toasts.Default;

    /// <summary>
    /// <c>bottom-end</c> (default), <c>bottom-center</c>, <c>bottom-start</c>, <c>top-end</c>, <c>top-center</c> or
    /// <c>top-start</c>. Start and end follow the reading direction.
    /// </summary>
    public Prop<string> Position { get; set; } = "bottom-end";

    /// <summary>Whether the toasts always are in a list, rather than stacked until the pointer or focus is on them.</summary>
    public Prop<bool> Expand { get; set; } = false;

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
        Func<string> position = () => Known(Position.Value);
        Func<bool> held = () => hovered.Value || focused.Value;
        Element region = null!;

        // A finger has no hover: a touch spreads the toasts out until the next touch somewhere else.
        var touched = false;
        OnDocument("pointerdown", _ =>
        {
            if (!touched)
            {
                hovered.Value = false;
            }

            touched = false;
        });

        _ = new Effect(() =>
        {
            if (toasts.Items.Value.Count == 0)
            {
                hovered.Value = false;
            }
        });

        region = Section(
            Attr("data-slot", "toaster"),
            Attr("data-position", position),
            Attr("aria-label", Label),
            Attr("tabindex", "-1"),
            On("pointerenter", () => hovered.Value = true),
            On("pointerdown", () => touched = true),
            On("pointerleave", e => hovered.Value = e.PointerType == "touch" && hovered.Peek()),
            Splat(
                Attributes,
                "pointer-events-none fixed z-50 w-full outline-none sm:max-w-sm " +
                "data-[position$=end]:end-0 data-[position$=start]:start-0 data-[position$=center]:inset-x-0 data-[position$=center]:mx-auto " +
                "data-[position^=bottom]:bottom-0 data-[position^=top]:top-0"),
            Each(
                () => toasts.Items.Value,
                t => t.Id,
                t => new ToastItem
                {
                    Toast = t,
                    Place = () => toasts.Place(t, Expand.Value || held()),
                    Top = () => position().StartsWith("top", StringComparison.Ordinal),
                    Paused = held,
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
                }.Render()).AnimateExit());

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
            m => m,
            m => new ToastAnnouncement { Message = m, Done = () => toasts.Announced(m) }.Render()));

    private static string Known(string position) => position switch
    {
        "bottom-center" or "bottom-start" or "top-end" or "top-center" or "top-start" => position,
        _ => "bottom-end",
    };
}

/// <summary>The toasts of an app. Use <see cref="Default"/>, or one of your own with <see cref="Toaster.Toasts"/>.</summary>
public sealed class Toasts
{
    private int lastId;

    /// <summary>The toasts a <see cref="Toaster"/> shows unless told otherwise. On a server, use one per request instead.</summary>
    public static Toasts Default { get; } = new();

    /// <summary>The most toasts on screen at a time. The oldest makes room for a new one.</summary>
    public int Limit { get; set; } = 4;

    internal Signal<IReadOnlyList<Toast>> Items { get; } = new(Array.Empty<Toast>());

    private Signal<IReadOnlyList<ToastMessage>> Unannounced { get; } = new(Array.Empty<ToastMessage>());

    /// <summary>Shows a toast.</summary>
    /// <param name="title">The message.</param>
    /// <param name="description">More about it, on a line of its own.</param>
    /// <param name="variant"><c>default</c>, <c>success</c>, <c>info</c>, <c>warning</c>, <c>destructive</c> or <c>loading</c>.</param>
    /// <param name="duration">Milliseconds until it goes away; 0 for never. Null is five seconds, or never for an error, for something that is loading and for a toast with a button.</param>
    /// <param name="action">The text of a button, such as "Undo".</param>
    /// <param name="onAction">What the button does. The toast then closes.</param>
    /// <returns>A number to <see cref="Update"/> or <see cref="Dismiss"/> it with.</returns>
    public int Show(string title, string? description = null, string variant = "default", int? duration = null, string? action = null, Action? onAction = null)
    {
        var toast = new Toast(++lastId, new ToastMessage(title, description, variant, duration, action, onAction));
        var items = new List<Toast>(Items.Peek());
        while (items.Count > 0 && items.Count >= Limit)
        {
            // One that would go away by itself, rather than one that waits for the user.
            var oldest = items.FindIndex(t => t.Message.Peek().Duration > 0);
            items.RemoveAt(oldest < 0 ? 0 : oldest);
        }

        items.Add(toast);
        Items.Value = items;
        Announce(toast.Message.Peek());
        return toast.Id;
    }

    /// <summary>Shows that something worked.</summary>
    public int Success(string title, string? description = null) => Show(title, description, "success");

    /// <summary>Shows something worth knowing.</summary>
    public int Info(string title, string? description = null) => Show(title, description, "info");

    /// <summary>Shows something to be careful with.</summary>
    public int Warning(string title, string? description = null) => Show(title, description, "warning");

    /// <summary>Shows that something went wrong. It stays until the user closes it.</summary>
    public int Error(string title, string? description = null) => Show(title, description, "destructive");

    /// <summary>Shows that something is going on. It stays until you <see cref="Update"/> or <see cref="Dismiss"/> it.</summary>
    public int Loading(string title, string? description = null) => Show(title, description, "loading");

    /// <summary>Changes a toast that is on screen, and starts its time again. The parameters are those of <see cref="Show"/>.</summary>
    /// <returns>False if it is gone.</returns>
    public bool Update(int id, string title, string? description = null, string variant = "default", int? duration = null, string? action = null, Action? onAction = null)
    {
        foreach (var toast in Items.Peek())
        {
            if (toast.Id == id)
            {
                toast.Message.Value = new ToastMessage(title, description, variant, duration, action, onAction);
                Announce(toast.Message.Peek());
                return true;
            }
        }

        return false;
    }

    /// <summary>Follows a task: a toast that something is going on, which turns into how it went.</summary>
    /// <param name="task">The work. Its exception is shown, not thrown.</param>
    /// <param name="loading">The message while it runs.</param>
    /// <param name="success">The message when it is done.</param>
    /// <param name="error">The message when it fails. Null is the exception's message.</param>
    /// <returns>Whether it worked. A cancelled task closes the toast and gives false.</returns>
    public Task<bool> Track(Task task, string loading, string success, string? error = null) =>
        Follow(task, loading, () => success, error is null ? null : _ => error);

    /// <summary>Follows a task with a result, for messages that depend on it. Otherwise as the other <c>Track</c>.</summary>
    public Task<bool> Track<T>(Task<T> task, string loading, Func<T, string> success, Func<Exception, string>? error = null) =>
        Follow(task, loading, () => success(task.Result), error);

    /// <summary>Closes a toast.</summary>
    public void Dismiss(int id)
    {
        var items = new List<Toast>(Items.Peek());
        if (items.RemoveAll(t => t.Id == id) > 0)
        {
            Items.Value = items;
        }
    }

    /// <summary>Closes all of them.</summary>
    public void Clear() => Items.Value = Array.Empty<Toast>();

    internal IReadOnlyList<ToastMessage> ToAnnounce(bool errors)
    {
        var result = new List<ToastMessage>();
        foreach (var message in Unannounced.Value)
        {
            if ((message.Variant == "destructive") == errors)
            {
                result.Add(message);
            }
        }

        return result;
    }

    internal void Announced(ToastMessage message)
    {
        var left = new List<ToastMessage>(Unannounced.Peek());
        left.Remove(message);
        Unannounced.Value = left;
    }

    /// <summary>Where a toast goes: the newest at the edge of the screen, the others behind it or in a list from there.</summary>
    internal ToastPlace? Place(Toast toast, bool expanded)
    {
        var items = Items.Value;
        var offset = 0;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var index = items.Count - 1 - i;
            if (items[i] == toast)
            {
                return expanded
                    ? new ToastPlace(index, offset, toast.Height.Value, true)
                    : new ToastPlace(index, index * ToastPlace.Peek, items[^1].Height.Value, false);
            }

            if (expanded)
            {
                offset += items[i].Height.Value + ToastPlace.Gap;
            }
        }

        return null;
    }

    private void Announce(ToastMessage message) => Unannounced.Value = new List<ToastMessage>(Unannounced.Peek()) { message };

    private async Task<bool> Follow(Task task, string loading, Func<string> success, Func<Exception, string>? error)
    {
        var id = Loading(loading);
        string title;
        var worked = false;
        try
        {
            await task;
            title = success();
            worked = true;
        }
        catch (OperationCanceledException)
        {
            Dismiss(id);
            return false;
        }
        catch (Exception e)
        {
            title = error is null ? e.Message : error(e);
        }

        // The user may have closed the first one. How it went is news all the same.
        var variant = worked ? "success" : "destructive";
        if (!Update(id, title, variant: variant))
        {
            Show(title, variant: variant);
        }

        return worked;
    }
}

internal sealed class Toast(int id, ToastMessage message)
{
    public int Id => id;

    public Signal<ToastMessage> Message { get; } = new(message);

    /// <summary>Its own height in pixels, 0 before it is measured.</summary>
    public Signal<int> Height { get; } = new(0);
}

internal sealed class ToastMessage(string title, string? description, string variant, int? duration, string? action, Action? onAction)
{
    private const int DefaultDuration = 5000;

    public string Title => title;

    public string? Description => description;

    public string Variant => variant;

    public int Duration => duration ?? (variant is "destructive" or "loading" || action is not null ? 0 : DefaultDuration);

    public string? Action => action;

    public Action? OnAction => onAction;
}

internal sealed class ToastPlace(int index, int offset, int height, bool expanded)
{
    public const int Gap = 8;

    /// <summary>How much of a toast shows behind the one in front of it.</summary>
    public const int Peek = 12;

    /// <summary>How many are in a stack.</summary>
    private const int Stacked = 3;

    public int Index => index;

    public bool Front => index == 0;

    public bool Expanded => expanded;

    public string Style(bool top)
    {
        var shrink = expanded ? 100 : 100 - Math.Min(index, Stacked) * 5;
        return "--y:" + (top ? offset : -offset).ToString() + "px;--scale:" + shrink.ToString() + "%;z-index:" + (100 - index).ToString()
            + (height > 0 ? ";height:" + height.ToString() + "px" : string.Empty)
            + (!expanded && index >= Stacked ? ";opacity:0" : string.Empty);
    }
}

internal sealed class ToastItem : Component
{
    private const double SwipeAway = 60;

    public Toast Toast { get; set; } = null!;

    public Func<ToastPlace?> Place { get; set; } = null!;

    public Func<bool> Top { get; set; } = null!;

    public Func<bool> Paused { get; set; } = null!;

    public Signal<bool> Focused { get; set; } = null!;

    public Action Close { get; set; } = null!;

    public Action Expire { get; set; } = null!;

    public string CloseLabel { get; set; } = "Close";

    protected override Node Build()
    {
        var toast = Toast;

        // Pausing or a new message ends the effect's run and the timer with it. The toast then gets its full time again.
        _ = new Effect(() =>
        {
            var duration = toast.Message.Value.Duration;
            if (duration > 0 && !Paused())
            {
                After(duration, Expire);
            }
        });

        // One that is on its way out stays where it was.
        ToastPlace last = new(0, 0, 0, true);
        var place = new Computed<ToastPlace>(() => last = Place() ?? last);

        double? from = null;
        var swiped = new Signal<double>(0);
        Action release = () =>
        {
            from = null;
            swiped.Value = 0;
        };

        var body = Div(
            Attr("data-slot", "toast-body"),
            Class("relative transition-opacity duration-300 group-data-[behind]/toast:opacity-0 motion-reduce:transition-none"),
            Each(() => new[] { toast.Message.Value }, m => m, Message),
            Html.Button(
                Type("button"),
                Attr("data-slot", "toast-close"),
                Attr("aria-label", CloseLabel),
                Class("absolute end-2 top-2 rounded-sm p-1 text-muted-foreground outline-none transition-colors hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50"),
                OnClick(Close),
                new Icon { Of = Lucide.X, Attributes = [Class("size-4")] }));
        OnResize(body, rect => toast.Height.Value = (int)Math.Ceiling(rect.Height));

        return Div(
            Attr("data-slot", "toast"),
            Attr("data-variant", () => toast.Message.Value.Variant),
            Attr("data-behind", () => place.Value.Front || place.Value.Expanded ? null : ""),
            Attr("data-swiping", () => swiped.Value == 0 ? null : ""),
            On("focusin", () => Focused.Value = true),
            On("focusout", () => Focused.Value = false),

            // The mouse has the close button, and can select the text.
            On("pointerdown", e => from = e.PointerType is null or "mouse" ? null : e.ClientX),
            On("pointermove", e =>
            {
                if (from is { } start)
                {
                    swiped.Value = e.ClientX - start;
                }
            }),
            On("pointerup", () =>
            {
                if (Math.Abs(swiped.Peek()) > SwipeAway)
                {
                    from = null;
                    Expire();
                }
                else
                {
                    release();
                }
            }),
            On("pointercancel", release),
            Attr("style", () => place.Value.Style(Top()) + (Top() ? ";--from:-100%" : ";--from:100%")
                + ";--x:" + ((int)swiped.Value).ToString() + "px;--out:" + (swiped.Value > 0 ? "120%" : swiped.Value < 0 ? "-120%" : "0px")),
            Class(
                "group/toast pointer-events-auto absolute inset-x-4 touch-pan-y text-sm text-popover-foreground " +
                "in-data-[position^=bottom]:bottom-4 in-data-[position^=top]:top-4 " +

                // The space between two toasts belongs to them, or the list would fold when the pointer crosses it.
                "before:absolute before:inset-x-0 before:-inset-y-1 " +
                "[translate:var(--x)_var(--y)] transition-[translate,opacity,height] duration-300 ease-out data-[swiping]:transition-none " +
                "starting:opacity-0 starting:[translate:0px_var(--from)] " +
                "data-[state=closed]:opacity-0 data-[state=closed]:transition-[translate,opacity] data-[state=closed]:duration-200 data-[state=closed]:[translate:var(--out)_var(--y)] " +
                "motion-reduce:transition-none"),

            // The surface shrinks behind the first toast. The text does not, or its height could not be measured.
            Div(
                Attr("aria-hidden", "true"),
                Class(
                    "absolute inset-0 rounded-lg border bg-popover shadow-lg [scale:var(--scale)_100%] transition-[scale] duration-300 " +
                    "group-data-[variant=destructive]/toast:border-destructive/50 motion-reduce:transition-none")),
            body);
    }

    private Node Message(ToastMessage message) => Div(
        Class("flex items-start gap-3 p-4 pe-10"),
        message.Variant switch
        {
            "success" => new Icon { Of = Lucide.CircleCheck, Attributes = [Class("size-5 shrink-0")] },
            "info" => new Icon { Of = Lucide.Info, Attributes = [Class("size-5 shrink-0")] },
            "warning" => new Icon { Of = Lucide.TriangleExclamationPoint, Attributes = [Class("size-5 shrink-0")] },
            "destructive" => new Icon { Of = Lucide.CircleExclamationPoint, Attributes = [Class("size-5 shrink-0 text-destructive")] },
            "loading" => new Icon { Of = Lucide.LoaderCircle, Attributes = [Class("size-5 shrink-0 animate-spin text-muted-foreground")] },
            _ => Spread(),
        },
        Div(
            Class("grid min-w-0 flex-1 gap-1 break-words"),
            P(Attr("data-slot", "toast-title"), Class("font-medium"), Text(message.Title)),
            message.Description is null ? Spread() : P(Attr("data-slot", "toast-description"), Class("text-muted-foreground"), Text(message.Description))),
        message.Action is null ? Spread() : new Button
        {
            Variant = "outline",
            Size = "sm",
            ChildContent = new Slot(() => Text(message.Action)),
            Attributes =
            [
                Attr("data-slot", "toast-action"),
                OnClick(() =>
                {
                    // First, so that the action can move focus on.
                    Close();
                    message.OnAction?.Invoke();
                }),
            ],
        });
}

internal sealed class ToastAnnouncement : Component
{
    public ToastMessage Message { get; set; } = null!;

    public Action Done { get; set; } = null!;

    protected override Node Build()
    {
        // Long enough to be read out. After that it is only a copy of the toast.
        After(3000, Done);
        return P(Text(Message.Description is null ? Message.Title : Message.Title + ". " + Message.Description));
    }
}
