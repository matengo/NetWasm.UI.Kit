using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Contrib;
using NetWasm.UI.Reactive;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// The messages of a chat. It opens at the latest one and follows new ones, until the user scrolls up to read; then a
/// button leads back. Only the messages in view are in the page.
/// </summary>
/// <remarks>
/// It is 24rem high unless a class says otherwise, such as <c>h-full</c>. Give the messages padding rather than margins;
/// <see cref="Gap"/> is the space between them.
/// </remarks>
public sealed class MessageList<T> : Component
    where T : notnull
{
    private VirtualList<T>? list;

    /// <summary>The messages, with the latest one last.</summary>
    public Prop<IReadOnlyList<T>> Items { get; set; } = new(Array.Empty<T>());

    /// <summary>What identifies a message, such as its id. Null uses the message itself, which then has to be unlike the others.</summary>
    public Func<T, object>? Key { get; set; }

    /// <summary>What to show for a message. It is a flex column, so <c>self-end</c> puts a message at the end.</summary>
    public Slot<T>? Item { get; set; }

    /// <summary>What screen readers say when a message arrives, such as who wrote it and its text. Null says nothing.</summary>
    public Func<T, string>? Announce { get; set; }

    /// <summary>What the list shows, for screen readers.</summary>
    public string Label { get; set; } = "Messages";

    /// <summary>The space between the messages, in pixels.</summary>
    public double Gap { get; set; } = 12;

    /// <summary>How high a message is, in pixels, before it has been shown. It only has to be about right.</summary>
    public double ItemHeight { get; set; } = 48;

    /// <summary>Adds older messages before the others in <see cref="Items"/>. When it is set, a button at the top calls it.</summary>
    public Func<CancellationToken, Task>? OnLoadOlder { get; set; }

    /// <summary>Whether there are older messages to load.</summary>
    public Prop<bool> HasOlder { get; set; } = true;

    /// <summary>The text of the button that loads older messages.</summary>
    public string LoadOlderLabel { get; set; } = "Show older messages";

    /// <summary>What it says when it could not load older messages.</summary>
    public string ErrorText { get; set; } = "Could not load older messages.";

    /// <summary>The text of the button that leads back to the latest message.</summary>
    public string LatestLabel { get; set; } = "Latest messages";

    /// <summary>The text of that button when messages have arrived that the user has not seen.</summary>
    public Func<int, string> NewText { get; set; } = count => count == 1 ? "1 new message" : count.ToString() + " new messages";

    /// <summary>What it says when there are no messages.</summary>
    public string EmptyText { get; set; } = "No messages yet.";

    /// <summary>Content to show instead of <see cref="EmptyText"/>.</summary>
    public Slot? Empty { get; set; }

    /// <summary>Goes to the latest message, also one that was just added. Call it when the user sends a message.</summary>
    public void ScrollToLatest() => Scheduler.AfterFlush(() =>
    {
        if (list is { Count: > 0 })
        {
            list.ScrollToIndex(list.Count - 1, ScrollAlign.End);
        }
    });

    protected override Node Build()
    {
        var items = Items;
        var atEnd = new Signal<bool>(true);
        var unseen = new Signal<int>(0);
        var announced = new Signal<string>("");

        object? latest = null;
        object? seen = null;
        _ = new Effect(() =>
        {
            var now = items.Value;
            var key = now.Count > 0 ? KeyOf(now[now.Count - 1]) : null;
            if (latest is not null && !Equals(latest, key) && Announce is { } announce)
            {
                var text = "";
                for (var i = now.Count - After(now, latest); i < now.Count; i++)
                {
                    text += (text.Length > 0 ? " " : "") + announce(now[i]);
                }

                announced.Value = text;
            }

            latest = key;
            if (now.Count == 0)
            {
                // The next message makes a new list, which starts at its end.
                atEnd.Value = true;
            }

            if (atEnd.Value)
            {
                seen = key;
            }

            unseen.Value = After(now, seen);
        });

        Node? messages = null;
        VirtualList<T> List() => list = new VirtualList<T>
        {
            Items = () => items.Value,
            Key = Key,
            Label = Label,
            Gap = Gap,
            DefaultSize = ItemHeight,
            AnchorMode = VirtualAnchorMode.End,
            OnEdgesChanged = (_, end) => atEnd.Value = end,
            // One stop for the Tab key, with the arrow keys to scroll: the input is after the list, not after every message.
            FeedKeys = false,
            Row = new Slot<T>(item => new Content[]
            {
                // The list makes the message's element, which takes the attributes here.
                Attr("data-slot", "message"),
                Attr("tabindex", "-1"),
                Class("flex flex-col outline-none"),
                Item is { } slot ? slot.With(item) : Text(item.ToString() ?? ""),
            }),
            EmptyContent = new Slot(() => new Content[] { Nothing() }),
            Header = OnLoadOlder is { } load ? new Slot(() => new Content[] { Older(load) }) : null,
            Attributes =
            [
                Attr("data-slot", "message-list-messages"),
                Attr("tabindex", "0"),
                On("keydown", e => ScrollBy(e, messages as Element)),
                Class("h-full rounded-md p-1 outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 focus-visible:ring-inset"),
            ],
        };

        Element Nothing() => Div(
            Attr("data-slot", "message-list-empty"),
            Class("flex h-full min-h-24 items-center justify-center p-4 text-center text-sm text-muted-foreground"),
            Empty is null ? Text(EmptyText) : Empty);

        var hasOlder = HasOlder;
        var loads = OnLoadOlder is not null;
        return Div(
            Attr("data-slot", "message-list"),
            // :where gives way to the caller's height and place, whichever class comes first in the stylesheet.
            Splat(Attributes, "w-full min-w-0 [:where(&)]:relative [:where(&)]:h-96"),
            // A feed without messages is not a feed to screen readers. The button for older ones is in the list.
            When(() => items.Value.Count > 0 || (loads && hasOlder.Value), () => messages = List().Render(), Nothing),
            When(() => !atEnd.Value, () => new Button
            {
                Variant = "outline",
                Size = "sm",
                Attributes =
                [
                    Attr("data-slot", "message-list-latest"),
                    Class("absolute inset-x-0 bottom-3 mx-auto w-fit"),
                    OnClick(() =>
                    {
                        // The button goes away at the end, which would leave the focus nowhere.
                        (messages as Element)?.Focus();
                        ScrollToLatest();
                    }),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    new Icon { Of = Lucide.ArrowDown },
                    Text(() => unseen.Value > 0 ? NewText(unseen.Value) : LatestLabel),
                }),
            }.Render()),
            Div(Attr("data-slot", "message-list-announcer"), Attr("role", "status"), Class("sr-only"), Text(() => announced.Value)));
    }

    /// <summary>
    /// Scrolls at once for a key. WebKit animates it otherwise, and the list ends an animation when it measures a message
    /// that comes into view, so Home would stop on the way.
    /// </summary>
    private void ScrollBy(DomEvent e, Element? scroller)
    {
        // A field or a button in a message keeps its keys.
        if (scroller is null || e.TargetId != scroller.Id || e.Ctrl || e.Alt || e.Meta)
        {
            return;
        }

        var at = e.TargetScroll;
        var page = at.ClientHeight * 0.875;
        double? by = e.Key switch
        {
            "ArrowUp" when !e.Shift => -40,
            "ArrowDown" when !e.Shift => 40,
            "PageUp" => -page,
            "PageDown" => page,
            " " => e.Shift ? -page : page,
            "Home" => -at.Top,
            "End" => at.Remaining,
            _ => null,
        };
        // With no room left, the key is the page's.
        if (by is { } distance && (distance < 0 ? at.Top : at.Remaining) >= 1)
        {
            e.PreventDefault();
            scroller.ScrollBy(0, distance);
        }
    }

    private object KeyOf(T item) => Key is { } key ? key(item) : item;

    /// <summary>How many messages come after the one with a key. None when that one is gone.</summary>
    private int After(IReadOnlyList<T> items, object? key)
    {
        for (var i = items.Count - 1; key is not null && i >= 0; i--)
        {
            if (Equals(KeyOf(items[i]), key))
            {
                return items.Count - 1 - i;
            }
        }

        return 0;
    }

    private Element Older(Func<CancellationToken, Task> load)
    {
        var hasOlder = HasOlder;
        var loading = new Signal<bool>(false);
        var failed = new Signal<bool>(false);
        var cancel = new CancellationTokenSource();
        OnCleanup(() => cancel.Cancel());

        return Div(
            Attr("data-slot", "message-list-older"),
            Class("flex flex-wrap items-center justify-center gap-3 pb-3 empty:hidden"),
            When(() => failed.Value, () => Span(Attr("role", "alert"), Class("text-sm text-destructive"), ErrorText)),
            When(() => hasOlder.Value, () => new Button
            {
                Variant = "ghost",
                Size = "sm",
                // Not disabled while it loads: that would take the focus from it.
                Attributes = [Attr("aria-busy", () => loading.Value ? "true" : "false"), OnClick(() => _ = Load())],
                ChildContent = new Slot(() => new Content[]
                {
                    When(() => loading.Value, () => new Spinner { Label = "" }.Render()),
                    LoadOlderLabel,
                }),
            }.Render()));

        async Task Load()
        {
            if (loading.Peek())
            {
                return;
            }

            loading.Value = true;
            failed.Value = false;
            var ok = true;
            try
            {
                await load(cancel.Token);
            }
            catch (Exception)
            {
                ok = false;
            }

            if (!cancel.IsCancellationRequested)
            {
                Scheduler.Batch(() =>
                {
                    loading.Value = false;
                    failed.Value = !ok;
                });
            }
        }
    }
}
