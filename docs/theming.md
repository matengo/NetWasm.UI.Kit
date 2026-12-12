# Theming

The Kit's colours and radius are CSS variables in [`kit.css`](../src/NwUi.Kit/styles/kit.css). The
components use Tailwind utilities that read them (`bg-primary`, `text-muted-foreground`,
`border-input`, `rounded-md`), so changing a theme means changing variables, not classes.

```css
/* styles/app.css */
@import "tailwindcss";
@import "./kit.css";
```

## Tokens

| Variable | Used for |
|---|---|
| `--background`, `--foreground` | the page |
| `--card`, `--card-foreground` | cards |
| `--popover`, `--popover-foreground` | floating surfaces (reserved for overlays) |
| `--primary`, `--primary-foreground` | primary buttons, checked controls, badges |
| `--secondary`, `--secondary-foreground` | secondary buttons and badges |
| `--muted`, `--muted-foreground` | quiet backgrounds, descriptions, placeholders |
| `--accent`, `--accent-foreground` | hover states |
| `--destructive` | destructive buttons, badges and alerts |
| `--border`, `--input`, `--ring` | borders, form control borders, focus rings |
| `--chart-1` … `--chart-5` | charts |
| `--radius` | the base corner radius; `rounded-sm/md/lg/xl` derive from it |

Each `--x` is exposed to Tailwind as `--color-x` through `@theme inline`, which keeps the `var()`
reference, so utilities follow the variable when it changes at runtime.

## Your own theme

Override variables after the import. The values are [OKLCH](https://oklch.com), as in shadcn/ui, but
any CSS colour works:

```css
@import "tailwindcss";
@import "./kit.css";

:root {
  --primary: oklch(0.55 0.22 263);
  --primary-foreground: oklch(0.98 0 0);
  --radius: 0.375rem;
}
.dark {
  --primary: oklch(0.7 0.16 263);
}
```

Themes from the [shadcn/ui theme editor](https://ui.shadcn.com/themes) can be pasted as they are: the
variable names are the same.

## Dark mode

`kit.css` defines Tailwind's `dark` variant as "inside an element with the `dark` class":

```css
@custom-variant dark (&:where(.dark, .dark *));
```

Put `dark` on `<html>` or on your app's root element. In a component:

```csharp
var dark = new Signal<bool>(false);
// ...
Div(Class(() => dark.Value ? "dark" : null), /* the app */)
```

To follow the operating system instead, replace the `@custom-variant` line with
`@custom-variant dark (@media (prefers-color-scheme: dark));` and move the `.dark { ... }`
variables into a `@media (prefers-color-scheme: dark) { :root { ... } }` block.

## Right-to-left

Components follow the `dir` attribute. Put `dir="rtl"` on `<html>` or on any ancestor:

```csharp
var rtl = new Signal<bool>(false);
// ...
Div(Attr("dir", () => rtl.Value ? "rtl" : "ltr"), /* the app */)
```

This works because the components only use logical utilities (`ms-`, `pe-`, `start-`, `text-start`,
`rounded-s`, `border-e`), which map to `margin-inline-start` and friends. The few things CSS cannot
mirror by itself use Tailwind's `rtl:` variant; the Switch thumb, for example, has
`peer-checked:translate-x-[calc(100%-1px)] rtl:peer-checked:-translate-x-[calc(100%-1px)]`.
Do the same in your own components: a test (`LogicalPropertyTests`) fails on physical `ml-`, `pr-`,
`left-`, `text-left`, `rounded-l`, `border-r`, ... utilities and on `translate-x-*` without an `rtl:`
counterpart.

Keyboard: arrow keys in horizontal Tabs come from `NwUi.Primitives`. Its `Tabs.Dir` (since 0.20)
swaps ArrowLeft and ArrowRight in a right-to-left group, but the Kit's `Tabs` doesn't pass it yet, so
ArrowRight still means "next" (see
[matengo/NetWasm.UI#70](https://github.com/matengo/NetWasm.UI/issues/70)).

The showcase has an LTR/RTL toggle next to the theme toggle.
