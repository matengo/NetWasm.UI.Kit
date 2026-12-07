# Contributing

Thanks for helping. Issues and pull requests are welcome.

## Build and test

You need the .NET SDK pinned in `global.json` (10.0.303). The first build downloads the Tailwind
CLI (about 100 MB) into a per-user cache.

```sh
dotnet build NetWasm.UI.Kit.slnx -p:CI=true   # CI=true turns warnings into errors, as in CI
dotnet test NetWasm.UI.Kit.slnx --filter "FullyQualifiedName!~NwUi.Kit.E2E"   # unit tests
```

The browser tests (axe on every showcase page in light/dark × LTR/RTL, plus keyboard checks) need
Playwright's Chromium once:

```sh
pwsh tests/NwUi.Kit.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test tests/NwUi.Kit.E2E
```

CI fails on any axe violation. See [tests/NwUi.Kit.E2E/README.md](tests/NwUi.Kit.E2E/README.md).

Run the showcase with live reload:

```sh
cd showcase/NwUi.Kit.Showcase
dotnet tool restore
dotnet nwui-dev        # http://localhost:8765, rebuilds on .nwui, .cs and .css changes
```

## Writing a component

Read [docs/components.md](docs/components.md) first. In short:

- One folder per component under `src/NwUi.Kit/Components/<Name>/`, namespace `NwUi.Kit`, plus a
  `component.json` that matches the folder (a test checks it).
- Write full Tailwind class strings per variant. Never build class names (`bg-@Color-500`):
  Tailwind only sees literal strings.
- Put `data-slot="<name>"` on the root element and pass attributes through with `@attributes`
  (in `.nwui`) or `Class(Classes), Splat(Attributes, Classes)` (in C#).
- Use colours from the tokens (`bg-primary`, `text-muted-foreground`), not Tailwind's palette.
- Use logical utilities so components work right-to-left: `ms-`/`me-`, `ps-`/`pe-`, `start-`/`end-`,
  `text-start`/`text-end`, `rounded-s`/`rounded-e`, `border-s`/`border-e`, never `ml-`, `pr-`,
  `left-`, `text-left` and so on. Horizontal `translate-x-*` has no logical form: pair it with an
  `rtl:` counterpart. `LogicalPropertyTests` fails the build on physical utilities. See
  [docs/theming.md](docs/theming.md#right-to-left).
- No component JavaScript. Interactive behaviour belongs in C#, ideally on `NwUi.Primitives`.
- Add a page to the showcase and tests for anything with behaviour or variants. New pages must pass
  the axe scan; add the path to `AccessibilityTests.Pages`.

## WebAssembly size

Code that runs in the browser should avoid APIs that pull in the Unicode tables (about 100 KB):
`ToLowerInvariant`, `ToUpperInvariant`, `StringComparison.OrdinalIgnoreCase`, `char.IsWhiteSpace`,
`char.IsLetter` and `IndexOf(string, StringComparison)`. Tests may use them.

## Overlays

Popover, Dialog, Menu, Tooltip, Select and Combobox wait for the headless primitives in NetWasm.UI
([matengo/NetWasm.UI#67](https://github.com/matengo/NetWasm.UI/issues/67)). Please don't add interim
versions; feedback on the primitive APIs is very welcome in that repo instead.

## Commits and pull requests

Keep pull requests focused. Describe what changed and how you checked it (tests, showcase
screenshots for visual changes).
