# Changelog

`NwUi.Cli` and `NwUi.Tailwind` are released together, with one version. The components are part of
`NwUi.Cli`. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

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
