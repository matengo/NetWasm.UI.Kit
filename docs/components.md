# Writing components

Kit components are ordinary NetWasm.UI components ([templates](https://github.com/matengo/NetWasm.UI/blob/main/docs/templates.md),
[components](https://github.com/matengo/NetWasm.UI/blob/main/docs/components.md)) with Tailwind
classes. They are written to be copied: an app takes a component folder and owns it.

## Layout

```
src/NwUi.Kit/Components/Card/
  Card.nwui
  CardHeader.nwui
  ...
  component.json      # what a registry needs to copy it (see registry.md)
```

- One folder per component, named like its main type. Parts (`CardHeader`, `AlertTitle`) live in
  the same folder.
- Namespace `NwUi.Kit` for every file (`@namespace NwUi.Kit` in `.nwui`).
- A component may use another Kit component; list it in `registryDependencies`.

`.nwui` suits markup-shaped components (Card, Badge, Alert). C# suits components with state or
bindings (Input, Checkbox) and wrappers whose name clashes with the primitive they wrap (Tabs).

## Classes

- **Full strings per variant.** Tailwind finds classes by scanning source text, so every class must
  appear literally. Use a `switch` that returns whole strings; never build names such as
  `$"bg-{color}-500"`.

  ```csharp
  public static string Classes(string? variant) => "inline-flex ... " + (variant switch
  {
      "secondary" => "bg-secondary text-secondary-foreground",
      "destructive" => "bg-destructive text-white",
      _ => "bg-primary text-primary-foreground",
  });
  ```

- **Variants are strings** (`Variant="outline"`), as in shadcn. Unknown values fall back to the
  default.
- **Use the tokens** (`bg-primary`, `border-input`, `text-muted-foreground`, `rounded-md`), not
  Tailwind's palette, so themes work. See [theming.md](theming.md).
- **Logical, not physical.** Use `ms-`/`me-`, `ps-`/`pe-`, `start-`/`end-`, `text-start`/`text-end`,
  `rounded-s`/`rounded-e` and `border-s`/`border-e` instead of their left/right forms, and give every
  horizontal `translate-x-*` an `rtl:` counterpart, so components mirror under `dir="rtl"`.
  `LogicalPropertyTests` checks the Kit and the showcase. See [theming.md](theming.md#right-to-left).
- **Expose the class string** (`public const string Classes` or a static `Classes(...)` method) when
  it is useful on other elements, e.g. a link styled as a badge.
- There is no class merging: the caller's `class` is appended after the component's. Prefer adding
  classes to overriding them.

## Attributes

Every component passes attributes it does not declare (class, id, `aria-*`, `data-*`, `@onclick`,
`disabled`, ...) to its main element.

In `.nwui`:

```html
<span data-slot="badge" class="@(Classes(Variant.Value))" @attributes="Attributes">@render(ChildContent)</span>
```

In C#, set the base class **and** splat. `Splat(attrs, baseClass)` only rewrites `class` when the
caller passes one; without `Class(...)` first, the element would have no classes at all:

```csharp
Html.Input(Attr("data-slot", "input"), Class(Classes), Splat(Attributes, Classes))
```

When wrapping a primitive, put the classes into the primitive's `Attributes` instead:

```csharp
new P.TabsList { Attributes = [Attr("data-slot", "tabs-list"), Class(ListClasses), .. Attributes] }
```

## Conventions

- `data-slot="<part>"` on each part's root (`card`, `card-header`, `button`), so apps can target
  parts from CSS (`has-data-[slot=card-action]:...`).
- State is exposed as `data-state` (`checked`/`unchecked`, `open`/`closed`, `active`/`inactive`), as
  in NwUi.Primitives, and styled with `data-[state=checked]:...`.
- Controlled and uncontrolled: `Value`/`Checked`/`Open` take a `Signal<T>` (`@bind-...`);
  `DefaultValue`/`DefaultChecked`/`DefaultOpen` set the initial value otherwise; `On...Change` reports
  changes. Form controls also take a `Field<T>`.
- Native elements first: Checkbox and Switch are `<input type="checkbox">` with `appearance-none`,
  so forms, labels and keyboard support work without code.
- No component JavaScript.
- Long lists (VirtualTable, Feed, MessageList) wrap `VirtualList` from the community package `NwUi.Contrib.Virtualization`,
  whose range is in `Directory.Build.props`. Its `Row` content may start with attributes, which go to the row's element.
- Avoid APIs that pull in the Unicode tables in Wasm code (see [CONTRIBUTING.md](../CONTRIBUTING.md)).

## Overlays

Dialog, Sheet, Popover, DropdownMenu, Select and Tooltip wrap `NwUi.Primitives`. The primitive owns
focus, keyboard, placement and dismissal; the Kit adds classes and `data-slot`.

- **Triggers look like buttons.** They take `Variant` (default `outline`) and `Size`, and use
  `Button`'s classes. `Variant="none"` removes the look, for a trigger you style yourself.
- **Closed panels stay in the page.** They are native popovers and dialogs; a `flex` or `grid` class
  would show them, so add `not-open:hidden`.
- **Direction.** Components with arrow keys or placement take `Dir` (`Prop<string?>`); null follows
  `DirectionProvider`.
- **Typeahead needs text.** Menu and select items take `TextValue` when their content is more than
  plain text.

## Checklist

1. The component folder with its sources and a `component.json` (a test checks that it matches). Its `keywords` are other
   words for the component, such as `modal` for Dialog; `nwui search` finds it by them.
2. A `/// <summary>` on every component and parameter: the site shows them, and its build fails without.
3. A page in `showcase/NwUi.Kit.Showcase/Pages/` and an entry in `App.cs`'s `Pages`. `nwui view` shows its examples too, each
   with the members of `@code` that it mentions.
4. Tests in `tests/NwUi.Kit.Tests` for variants, attribute pass-through and behaviour.
5. The path in `AccessibilityTests.Pages`, and a browser test for keyboard and focus.
6. A row in the README's component table.
