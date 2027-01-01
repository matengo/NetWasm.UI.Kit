using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Contrib;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// A long list of posts, cards or events, where only the items in view are in the page. With <see cref="OnLoadMore"/> it
/// loads more as its end comes near. Page Up and Page Down move between the items.
/// </summary>
/// <remarks>
/// It is 24rem high unless a class says otherwise, such as <c>h-full</c>. Give the items padding rather than margins;
/// <see cref="Gap"/> is the space between them.
/// </remarks>
public sealed class Feed<T> : Component
    where T : notnull
{
    /// <summary>The items, in the order they are shown.</summary>
    public Prop<IReadOnlyList<T>> Items { get; set; } = new(Array.Empty<T>());

    /// <summary>What identifies an item, such as its id. Null uses the item itself, which then has to be unlike the others.</summary>
    public Func<T, object>? Key { get; set; }

    /// <summary>What to show for an item, such as a Card.</summary>
    public Slot<T>? Item { get; set; }

    /// <summary>The name of an item, for screen readers, such as the title of a post.</summary>
    public Func<T, string>? ItemLabel { get; set; }

    /// <summary>What the feed shows, for screen readers.</summary>
    public string Label { get; set; } = "Feed";

    /// <summary>The space between the items, in pixels.</summary>
    public double Gap { get; set; } = 16;

    /// <summary>How high an item is, in pixels, before it has been shown. It only has to be about right.</summary>
    public double ItemHeight { get; set; } = 120;

    /// <summary>
    /// Adds the next items to <see cref="Items"/>, when the end comes near. If it throws, it is tried again twice before
    /// the user gets a button for it.
    /// </summary>
    public Func<CancellationToken, Task>? OnLoadMore { get; set; }

    /// <summary>Whether there is more to load.</summary>
    public Prop<bool> HasMore { get; set; } = true;

    /// <summary>What it says while it loads more.</summary>
    public string LoadingText { get; set; } = "Loading more…";

    /// <summary>What it says when it could not load more.</summary>
    public string ErrorText { get; set; } = "Could not load more.";

    /// <summary>The text of the button that tries again.</summary>
    public string RetryLabel { get; set; } = "Try again";

    /// <summary>What it says after the last item, when all have been loaded.</summary>
    public string EndText { get; set; } = "That is everything.";

    /// <summary>What it says when there are no items.</summary>
    public string EmptyText { get; set; } = "Nothing here yet.";

    /// <summary>Content to show instead of <see cref="EmptyText"/>.</summary>
    public Slot? Empty { get; set; }

    protected override Node Build()
    {
        var items = Items;
        var hasMore = HasMore;
        var loads = OnLoadMore is not null;
        return Div(
            Attr("data-slot", "feed"),
            // :where gives way to the caller's height.
            Splat(Attributes, "w-full min-w-0 [:where(&)]:h-96"),
            // A feed without items is not a feed to screen readers. While there is more to load, the list has to be there.
            When(() => items.Value.Count > 0 || (loads && hasMore.Value), () => List(items, hasMore), Nothing));
    }

    private Element Nothing() => Div(
        Attr("data-slot", "feed-empty"),
        Class("flex h-full min-h-24 items-center justify-center p-4 text-center text-sm text-muted-foreground"),
        Empty is null ? Text(EmptyText) : Empty);

    private Node List(Prop<IReadOnlyList<T>> items, Prop<bool> hasMore)
    {
        var list = new VirtualList<T>
        {
            Items = () => items.Value,
            Key = Key,
            Label = Label,
            Gap = Gap,
            DefaultSize = ItemHeight,
            Row = new Slot<T>(item => new Content[]
            {
                // The list makes the item's element, which takes the attributes here.
                Attr("data-slot", "feed-item"),
                Class("block rounded-xl outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"),
                ItemLabel is { } label ? Attr("aria-label", label(item)) : Spread(),
                Item is { } slot ? slot.With(item) : Text(item.ToString() ?? ""),
            }),
            Attributes =
            [
                Attr("data-slot", "feed-items"),
                // The padding has room for the focus ring.
                Class("h-full p-1"),
            ],
        };

        if (OnLoadMore is { } load)
        {
            list.OnNearEnd = load;
            list.HasMore = () => hasMore.Value;
            list.LoadError = new Slot<BoundedLoader>(loader => new Content[]
            {
                Div(
                    Attr("data-slot", "feed-error"),
                    Attr("role", "alert"),
                    Class("flex flex-wrap items-center justify-center gap-3 p-4 text-sm text-destructive"),
                    ErrorText,
                    new Button { Variant = "outline", Size = "sm", Attributes = [OnClick(() => loader.Retry())], ChildContent = new Slot(RetryLabel) }),
            });
            list.Footer = new Slot(() => new Content[]
            {
                Div(
                    Attr("data-slot", "feed-status"),
                    Attr("role", "status"),
                    Class("flex items-center justify-center gap-2 p-4 text-sm text-muted-foreground empty:hidden"),
                    When(() => IsLoading(list), () => new Spinner { Label = "" }.Render()),
                    Text(() => IsLoading(list) ? LoadingText : !hasMore.Value && items.Value.Count > 0 ? EndText : "")),
            });
        }

        list.EmptyContent = new Slot(() => new Content[]
        {
            // While the first items load, it isn't known to be empty.
            When(() => list.NearEndLoader?.State == LoadState.Idle, Nothing),
        });
        return list.Render();
    }

    private static bool IsLoading(VirtualList<T> list) => list.NearEndLoader?.State is LoadState.Loading or LoadState.Waiting;
}
