# Changelog

`NwUi.Cli`, `NwUi.Icons` and `NwUi.Tailwind` are released together, with one version. The components
are part of `NwUi.Cli`. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [0.1.0]

The first stable release. It needs NetWasm.UI 0.23 and the .NET SDK 10.0.303. Until 1.0, a new minor
version may change components and APIs.

### Added

- **`NwUi.Icons`**, all 2,212 [Lucide](https://lucide.dev) icons as C#. A published app only contains the
  ones it uses. The components use it too, and `add` adds the package.
- **5 components**: Combobox (with MultiCombobox), Command, Drop Zone, Form and Toast.
- **Themes.** `nwui apply slate-violet-r8` writes `styles/theme.css` from a base grey, an accent colour,
  radius, shadows, density and font. All combinations meet WCAG AA. The
  [theme composer](https://matengo.github.io/NetWasm.UI.Kit/themes) shows them on the whole site.
- **`nwui diff`** shows which files you, or a newer version, changed; **`nwui remove`** deletes components;
  **`nwui new`** creates an app with the Kit set up.
- **Third-party registries**: `nwui registry add acme https://…` and then `nwui add @acme/rating`.
  `nwui registry build` makes one from a folder of components.
- The site has example pages, with their source, and a search for icons.

### Changed

- `kit.css` has the shadows as variables, `--elevation-xs` to `--elevation-lg`.
- `--muted-foreground` is slightly darker in light mode, so that text on `--muted` meets WCAG AA.

## [0.1.0-preview.1]

The first preview. It needs NetWasm.UI 0.23 and the .NET SDK 10.0.303. APIs may change.

### Added

- **`NwUi.Cli`**, the `dotnet nwui` tool. `init` sets an app up with Tailwind CSS and the design
  tokens, `add` copies components with the ones they build on, `list` shows them all. It works
  offline and never overwrites files you changed unless you pass `--overwrite`.
- **`NwUi.Tailwind`**, Tailwind CSS v4 as an MSBuild step, without Node. See
  [docs/tailwind.md](docs/tailwind.md).
- **23 components**: Accordion, Alert, Alert Dialog, Badge, Button, Card, Checkbox, Collapsible,
  Dialog, Direction Provider, Dropdown Menu, Input, Label, Popover, Radio Group, Select, Separator,
  Sheet, Skeleton, Switch, Tabs, Textarea and Tooltip. All work with the keyboard, in light and dark,
  and left-to-right and right-to-left.
- [Documentation with live examples](https://matengo.github.io/NetWasm.UI.Kit/), and the registry as
  JSON under `/r/`.
