using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using NwUi.Icons;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// Goes between the pages of a long list: previous, next, and the pages around the current one. With <see cref="Href"/>
/// the pages are links.
/// </summary>
/// <remarks>Controlled with <see cref="Page"/> (<c>@bind-Page</c>) or uncontrolled from <see cref="DefaultPage"/>.</remarks>
public sealed class Pagination : Component
{
    /// <summary>The current page, from 1 (<c>@bind-Page</c>).</summary>
    public Signal<int>? Page { get; set; }

    /// <summary>The page to start on, when <see cref="Page"/> is not set.</summary>
    public int DefaultPage { get; set; } = 1;

    /// <summary>Called when the user goes to another page.</summary>
    public Action<int>? OnPageChange { get; set; }

    /// <summary>How many pages there are.</summary>
    public Prop<int> PageCount { get; set; } = 1;

    /// <summary>How many pages to show on each side of the current one.</summary>
    public int Siblings { get; set; } = 1;

    /// <summary>The path of a page, such as <c>page =&gt; "/orders?page=" + page</c>. Null makes the pages buttons.</summary>
    public Func<int, string>? Href { get; set; }

    /// <summary>The accessible name of the navigation.</summary>
    public string Label { get; set; } = "Pagination";

    /// <summary>The text of the button to the previous page.</summary>
    public string PreviousLabel { get; set; } = "Previous";

    /// <summary>The text of the button to the next page.</summary>
    public string NextLabel { get; set; } = "Next";

    /// <summary>What screen readers say before the number of a page.</summary>
    public string PageLabel { get; set; } = "Page";

    protected override Node Build()
    {
        var page = Page ?? new Signal<int>(DefaultPage);
        var count = PageCount;
        return Nav(
            Attr("data-slot", "pagination"),
            Attr("aria-label", Label),
            Splat(Attributes, "flex w-full justify-center"),
            Ul(
                Class("flex flex-row flex-wrap items-center gap-1"),
                Li(Step(page, -1)),
                Each(() => Numbers(page.Value, count.Value, Siblings), n => n, n => n < 0 ? Ellipsis() : Li(Number(page, n))),
                Li(Step(page, 1))));
    }

    /// <summary>
    /// The page numbers to show, with a negative number where pages are left out. The first and the last page are always
    /// there, and there are as many entries on every page, so the buttons don't move under the pointer.
    /// </summary>
    public static IReadOnlyList<int> Numbers(int page, int count, int siblings)
    {
        var numbers = new List<int>();
        var room = (siblings * 2) + 5;
        if (count <= room)
        {
            for (var n = 1; n <= count; n++)
            {
                numbers.Add(n);
            }

            return numbers;
        }

        // Where a gap would stand for a single page, that page is shown instead.
        var from = Math.Max(3, Math.Min(page - siblings, count - room + 3));
        var to = Math.Min(count - 2, Math.Max(page + siblings, room - 2));
        numbers.Add(1);
        numbers.Add(from == 3 ? 2 : -1);
        for (var n = from; n <= to; n++)
        {
            numbers.Add(n);
        }

        numbers.Add(to == count - 2 ? count - 1 : -2);
        numbers.Add(count);
        return numbers;
    }

    private Element Number(Signal<int> page, int number) => PageButton(
        page,
        () => number,
        Attr("data-slot", "pagination-link"),
        Attr("aria-label", PageLabel + " " + number.ToString()),
        Attr("aria-current", () => page.Value == number ? "page" : null),
        Class(() => ButtonStyles.Classes(page.Value == number ? "outline" : "ghost") + " min-w-9 px-2 tabular-nums"),
        Text(number.ToString()));

    private Element Step(Signal<int> page, int step)
    {
        var isNext = step > 0;
        var icon = new Icon { Of = isNext ? Lucide.ChevronRight : Lucide.ChevronLeft, Attributes = [Class("rtl:rotate-180")] };
        var text = Span(Class("sr-only sm:not-sr-only"), isNext ? NextLabel : PreviousLabel);
        return PageButton(
            page,
            () => page.Value + step,
            Attr("data-slot", isNext ? "pagination-next" : "pagination-previous"),
            // Not disabled at the ends: a button that is disabled while it has focus loses it.
            Attr("aria-disabled", () => IsPage(page.Value + step) ? null : "true"),
            Class(ButtonStyles.Classes("ghost") + " aria-disabled:pointer-events-none aria-disabled:opacity-50"),
            isNext ? Spread(text, icon) : Spread(icon, text));
    }

    private Element PageButton(Signal<int> page, Func<int> target, params Content[] content)
    {
        if (Href is not { } href)
        {
            return Html.Button(Type("button"), OnClick(() => Go(page, target())), Spread(content));
        }

        var router = Router.Current;
        return A(
            Attr("href", () => IsPage(target()) ? router?.Href(href(target())) ?? href(target()) : null),
            Attr("role", () => IsPage(target()) ? null : "link"),
            Attr("tabindex", () => IsPage(target()) ? null : "0"),
            On(
                "click",
                e =>
                {
                    var number = target();
                    if (e.IsPlainClick && IsPage(number))
                    {
                        Go(page, number);
                        router?.Navigate(href(number));
                    }
                },
                ListenerFlags.PreventDefaultPlainClick),
            Spread(content));
    }

    private bool IsPage(int number) => number >= 1 && number <= PageCount.Value;

    private void Go(Signal<int> page, int number)
    {
        if (IsPage(number) && number != page.Peek())
        {
            page.Value = number;
            OnPageChange?.Invoke(number);
        }
    }

    private static Element Ellipsis() => Li(
        Attr("data-slot", "pagination-ellipsis"),
        Attr("aria-hidden", "true"),
        Class("flex size-9 items-center justify-center text-muted-foreground"),
        new Icon { Of = Lucide.Ellipsis, Attributes = [Class("size-4")] });
}
