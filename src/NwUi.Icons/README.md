# NwUi.Icons

The [Lucide](https://lucide.dev) icons for [NetWasm.UI](https://github.com/matengo/NetWasm.UI) apps. Part of
[NetWasm.UI Kit](https://github.com/matengo/NetWasm.UI.Kit), and usable without it.

```html
@using NwUi.Icons

<Icon Of="@Lucide.Check" width="16" height="16" />
<Icon Of="@Lucide.Trash2" Label="Delete" />
```

- Every icon is a property on `Lucide`, named like the icon: `arrow-right` is `Lucide.ArrowRight`.
  Trimming removes the ones you don't use.
- An icon has the colour of the text around it and is 24 pixels unless you say otherwise. With Tailwind,
  use `class="size-4 text-muted-foreground"`.
- Without `Label` an icon is decoration, hidden from assistive technology. Give it a `Label` when it
  carries meaning no text says.
- An icon of your own is the `d` of an SVG path on a 24 x 24 grid: `new IconData("M5 12h14")`.

Find icons in the [documentation](https://matengo.github.io/NetWasm.UI.Kit/icons).

The icons are licensed under the ISC and MIT licences; see THIRD-PARTY-NOTICES.md in the package.
