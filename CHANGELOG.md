# Changelog

`NwUi.Cli`, `NwUi.Icons` and `NwUi.Tailwind` are released together, with one version. The components
are part of `NwUi.Cli`. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- `VirtualTable`, `Feed` and `MessageList`, for long lists: only what is in view is in the page. `VirtualTable` has
  `DataTable`'s columns, sorting, searching and selecting, and scrolls instead of having pages. `Feed` loads more as its end
  comes near. `MessageList` stays at the latest message of a chat, and keeps its place when older ones are loaded. They use
  the community package [NwUi.Contrib.Virtualization](https://github.com/ahazelwood/NetWasm.UI.Contrib.Virtualization)
  (`[0.1.1, 0.2.0)`), which `nwui add` adds to the app with them.
- `DataColumn` has `Width`, a class such as `w-40` for the column of a `DataTable` or `VirtualTable`.

## [0.6.0]

For NetWasm.UI 0.26. The components are the same as in 0.5.0.

### Added

- `NwUi.Tailwind` compiles the stylesheet when you publish only changed files with `NetWasmUIPublishFiles`, new in
  NetWasm.UI 0.26. A changed stylesheet can then be deployed without compiling the app. See
  [docs/tailwind.md](docs/tailwind.md#publish-only-the-stylesheet).

### Changed

- The components, `NwUi.Icons` and the `nwui` tool are for NetWasm.UI 0.26 (`[0.26.0, 0.27.0)`). **Upgrading:** in your app,
  set the NwUi packages and `nwui-dev` to 0.26.0 first; `nwui` stops with an error in an app that uses NwUi 0.25. See
  [NetWasm.UI's changelog](https://github.com/matengo/NetWasm.UI/blob/main/CHANGELOG.md).

## [0.5.0]

For NetWasm.UI 0.25. The components are the same as in 0.4.0.

### Changed

- The components, `NwUi.Icons` and the `nwui` tool are for NetWasm.UI 0.25 (`[0.25.0, 0.26.0)`). **Upgrading:** in your app,
  set the NwUi packages and `nwui-dev` to 0.25.0 first; `nwui` stops with an error in an app that uses NwUi 0.24. See
  [NetWasm.UI's changelog](https://github.com/matengo/NetWasm.UI/blob/main/CHANGELOG.md).

## [0.4.0]

For NetWasm.UI 0.24. The components are the same as in 0.3.0.

### Security

- NetWasm.Sdk 0.18.1 fixes nine vulnerabilities in the NetWasm compiler and runtime. That code is compiled into your app,
  so rebuild and publish your apps again with it.

### Changed

- The components, `NwUi.Icons` and the `nwui` tool are for NetWasm.UI 0.24 (`[0.24.0, 0.25.0)`), and are built with
  NetWasm.Sdk 0.18.1. **Upgrading:** in your app, set the NwUi packages and `nwui-dev` to 0.24.0 and `NetWasm.Sdk` to 0.18.1
  first; `nwui` stops with an error in an app that uses NwUi 0.23. If the app has
  `<NetWasmTypeNames>false</NetWasmTypeNames>`, change the value to `ExceptionTypeNamesOnly`. See
  [NetWasm.UI's changelog](https://github.com/matengo/NetWasm.UI/blob/main/CHANGELOG.md).

## [0.3.0]

Components for data, dates and navigation. It needs NetWasm.UI 0.23, like 0.2.0.

### Added

- **14 components**: Avatar, Breadcrumb, Calendar (with `RangeCalendar`), DataTable, DatePicker (with `DateRangePicker`),
  Empty, Kbd, Pagination, Progress, Sidebar, Spinner, Table, Toggle and ToggleGroup.
- `Checkbox` has `Indeterminate`, for one that stands for others of which only some are checked.
- `CalendarClock.Today` tells the calendars what day it is where the user is. An app has to set it, since NetWasm has no time
  zone. See [docs/dates.md](docs/dates.md).
- The site has an example page for customers, with a sidebar and a data table.
- The ready-made theme `nova`, after the Nova palette of [Blaizio](https://blaiz.io): `nwui apply nova`. In an app that already
  has Button, update it too (`nwui diff` shows the change), so that link buttons are light enough in dark mode.

### Changed

- The link variant of Button is never darker than a lightness of 0.65 in dark mode. The other ready-made themes look the same.

## [0.2.0]

Charts, ready-made themes and tools for AI agents. It needs NetWasm.UI 0.23, like 0.1.0.

### Added

- **Charts**: `Chart` for lines, areas, bars and combinations, `ScatterChart`, `PieChart`, `RadarChart`, `RadialChart` and
  `Sparkline`. They follow the theme, animate, work with the keyboard and have a table for screen readers.
- **Ready-made themes**: `nwui themes` lists them and `nwui apply ocean` uses one. Add your own with a
  [pull request](CONTRIBUTING.md#adding-a-theme), or `nwui apply` a file. The site has a list to pick from on every page.
- **For AI agents**: `nwui search`, `nwui view` and `nwui info`, the MCP server `nwui mcp`, a section in the app's `AGENTS.md`
  from `init`, a skill, and `llms.txt` with Markdown for every component. See [docs/agents.md](docs/agents.md).
- `Toasts` has `Success`, `Info`, `Warning`, `Error`, `Loading`, `Update` and `Track`, which follows a task.
- The site has a menu with Docs, Components, Examples, Themes and Charts, and examples on its first page.

### Changed

- Toasts stack in the manner of Sonner, spread out while the pointer or focus is on them, and can be swiped away.
- The accent's hue also gives the chart colours, `--chart-1` to `--chart-5`.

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
