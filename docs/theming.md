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
| `--popover`, `--popover-foreground` | menus, popovers and selects |
| `--primary`, `--primary-foreground` | primary buttons, checked controls, badges |
| `--secondary`, `--secondary-foreground` | secondary buttons and badges |
| `--muted`, `--muted-foreground` | quiet backgrounds, descriptions, placeholders |
| `--accent`, `--accent-foreground` | hover states |
| `--destructive` | destructive buttons, badges and alerts |
| `--border`, `--input`, `--ring` | borders, form control borders, focus rings |
| `--chart-1` … `--chart-5` | charts |
| `--radius` | the base corner radius; `rounded-sm/md/lg/xl` derive from it |
| `--elevation-xs` … `--elevation-lg` | shadows: `shadow-xs` on controls, up to `shadow-lg` on dialogs |

`--spacing` and `--font-sans` are Tailwind's own: every size and gap is a multiple of the first.

Each `--x` is exposed to Tailwind as `--color-x` through `@theme inline`, which keeps the `var()`
reference, so utilities follow the variable when it changes at runtime.

## Ready-made themes

```sh
dotnet nwui themes          # lists them
dotnet nwui apply ocean
```

The list at the top of the [site](https://matengo.github.io/NetWasm.UI.Kit/) shows them on every page. They are files in
[`themes`](../themes), and yours is welcome: see [CONTRIBUTING.md](../CONTRIBUTING.md#adding-a-theme). `apply` also takes
such a file of your own: `dotnet nwui apply brand.json`.

## Your own theme

Put one together in the [theme composer](https://matengo.github.io/NetWasm.UI.Kit/themes): a base grey, an
accent colour (also one of your own), radius, shadows, density and font. The whole site shows the
result. Then apply its code:

```sh
dotnet nwui apply slate-violet-r8-flat
```

This writes the variables to `styles/theme.css`, imported after `kit.css`. Applying another theme
replaces the file, unless you changed it. The words of the code, in any order; leave out what should
stay as in `kit.css`:

| Choice | Words |
|---|---|
| Base grey | `neutral`, `zinc`, `slate`, `stone` |
| Accent | `mono`, `blue`, `violet`, `green`, `orange`, `rose`, or a hue and chroma such as `h210c14` |
| Radius | `r0` to `r32`, in sixteenths of a rem; `kit.css` has `r10` |
| Shadows | `soft`, `flat`, `raised` |
| Density | `regular`, `compact`, `roomy` |
| Font | `sans`, `humanist`, `geometric`, `rounded`, `serif`, `code`, all from the operating system |

Text has a contrast of at least 4.5:1 (WCAG AA) in every combination, in light and dark. A test checks
that.

In dark mode the link button lightens `--primary` to a lightness of at least 0.65, because a primary that is dark enough for
white text, as in `nova`, is too dark to be text itself. Do the same if your own dark surfaces have `text-primary`:
`dark:text-[oklch(from_var(--primary)_max(l,0.65)_c_h)]`.

### By hand

Override variables after the import, or edit `styles/theme.css`. The values are [OKLCH](https://oklch.com), as in shadcn/ui, but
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

CSS follows `dir`, but arrow keys and the placement of menus are C#, which has to be told. Wrap the
app in `DirectionProvider`, which sets `dir` on its element and tells the components inside:

```html
<DirectionProvider Dir="rtl">...</DirectionProvider>
```

Tabs, DropdownMenu, Popover, Select and Tooltip also have a `Dir` parameter that overrides the
provider.
The showcase has an LTR/RTL toggle next to the theme toggle.
