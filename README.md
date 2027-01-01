# NetWasm.UI Kit

Styled, accessible components for [NetWasm.UI](https://github.com/matengo/NetWasm.UI), inspired by
[shadcn/ui](https://ui.shadcn.com). You add the components you need to your app and own the code.
See them live in the [documentation](https://matengo.github.io/NetWasm.UI.Kit/).

[![Front page of NetWasm.UI Kit with a theme picker and example cards showing charts, savings goals and activity rings.](showcase/NwUi.Kit.Showcase/wwwroot/social.png)](https://matengo.github.io/NetWasm.UI.Kit/)

```sh
dotnet tool install NwUi.Cli
dotnet nwui init
dotnet nwui add dialog button
```

- **Tailwind CSS v4, no Node.** [`NwUi.Tailwind`](src/NwUi.Tailwind) is an MSBuild package that runs
  the standalone Tailwind CLI on build: pinned version, SHA-256 verified, works with `dotnet run`,
  `dotnet publish` and `nwui-dev`.
- **One file is the whole component.** The Tailwind classes live in the `.nwui`/`.cs` source, so
  copying a component folder copies its styling.
- **Themes are CSS variables.** Colours, radius and dark mode come from [`kit.css`](src/NwUi.Kit/styles/kit.css)
  (shadcn's tokens, `@theme inline`), not from classes.
- **Made for AI agents too.** `nwui search` and `nwui view`, an MCP server, a [skill](skills/netwasm-ui-kit/SKILL.md) and
  [`llms.txt`](https://matengo.github.io/NetWasm.UI.Kit/llms.txt) tell them how every component is used. See
  [docs/agents.md](docs/agents.md).
- **No component JavaScript.** Behaviour is C# compiled to WebAssembly; interactive parts build on
  the headless [`NwUi.Primitives`](https://github.com/matengo/NetWasm.UI/blob/main/docs/headless-libraries.md).

> **0.x:** a new minor version may change components and APIs. See the [changelog](CHANGELOG.md).

## Components

| Component | Notes |
|---|---|
| Accordion | one or several open, `@bind-Value`/`@bind-Values`, arrow keys |
| Alert | `default`, `destructive`; title and description parts |
| AlertDialog | a dialog that asks for a decision; starts on Cancel |
| Avatar | picture, with initials until it has loaded or when it can't; `AvatarGroup` overlaps several |
| Badge | `default`, `secondary`, `destructive`, `outline`; `Badge.Classes(...)` for links |
| Breadcrumb | the way to this page; links, separators and an ellipsis |
| Button | `default`, `destructive`, `outline`, `secondary`, `ghost`, `link`; sizes `default`, `sm`, `lg`, `icon` |
| Calendar | pick a day, or a period with `RangeCalendar`; keyboard, week numbers, your language. [Set today's date](docs/dates.md) |
| Card | header, title, description, action, content and footer parts |
| Chart | line, area, bar, scatter, pie, radar, radial and sparkline; keyboard, tooltip, legend, a table for screen readers |
| Checkbox | native `<input type="checkbox">`, `@bind-Checked`, `Field<bool>` |
| Collapsible | on `NwUi.Primitives` Disclosure, `@bind-Open` |
| Combobox | a text input with suggestions; `MultiCombobox` picks several as chips; you filter, also from a server |
| Command | searchable commands, on the page or as a palette in a dialog |
| DataTable | a typed table that sorts, searches, pages and selects rows, with actions for each |
| DatePicker | a calendar in a popover, `DateRangePicker` for periods; `Field<DateTime?>` |
| Dialog | modal: focus stays inside, the page does not scroll, Escape closes, `@bind-Open` |
| Direction | `DirectionProvider`: left-to-right or right-to-left for everything inside |
| DropdownMenu | items, checkbox and radio items, labels, shortcuts; arrow keys and typeahead |
| DropZone | drop, pick or paste files |
| Empty | what to show when there is nothing yet |
| Feed | a long list of posts or cards that loads more as the user scrolls |
| Form | `FormItem`, label, description and error message around a `Field<T>` |
| Input | native `<input>`, `@bind-Value`, `Field<string>` |
| Kbd | a key, or several with `KbdGroup` |
| Label | |
| MessageList | a chat's messages: follows new ones, loads older ones, leads back to the latest |
| Pagination | `@bind-Page`, or links with `Href` |
| Popover | placed next to its trigger, `@bind-Open` |
| Progress | how far something has come, or that it is under way |
| RadioGroup | `@bind-Value`, arrow keys |
| Select | listbox with groups, `@bind-Value`, typeahead |
| Separator | horizontal/vertical, decorative or semantic |
| Sheet | a dialog from an edge: `start`, `end`, `top`, `bottom` |
| Sidebar | navigation that collapses to icons, and becomes a sheet on narrow screens |
| Skeleton | |
| Spinner | |
| Switch | native `<input type="checkbox" role="switch">`, `@bind-Checked` |
| Table | a plain table: header, body, footer, caption |
| Tabs | on `NwUi.Primitives` Tabs, horizontal/vertical |
| Textarea | native `<textarea>`, `@bind-Value`, `Field<string>` |
| Toast | `Toasts.Default.Success("Saved")` from anywhere; stacks like Sonner, follows a task, swipe to dismiss |
| Toggle | a button that stays pressed, `@bind-Pressed` |
| ToggleGroup | one or several pressed, `@bind-Value`/`@bind-Values`, arrow keys |
| Tooltip | on hover and focus |
| VirtualTable | DataTable's columns, sorting, searching and selecting for thousands of rows, which scroll |

Feed, MessageList and VirtualTable keep only what is in view in the page, with the community package
[`NwUi.Contrib.Virtualization`](https://github.com/ahazelwood/NetWasm.UI.Contrib.Virtualization). `nwui add` adds it with
them.

Icons come from [`NwUi.Icons`](src/NwUi.Icons): all of [Lucide](https://lucide.dev) as
`<Icon Of="@Lucide.Check" />`, with only the ones you use in the published app.

Every component passes extra attributes (`class`, `id`, `aria-*`, `@onclick`, ...) through to its
element. The [documentation](https://matengo.github.io/NetWasm.UI.Kit/) has examples with source and
every parameter.

## Get started

You need the .NET SDK 10.0.303 or later and a NetWasm.UI app. To create one:

```sh
dotnet new install NwUi.Templates
dotnet new netwasm-ui -o MyApp
cd MyApp
```

1. Install the CLI and set up the app. This adds `NwUi.Tailwind`, `styles/app.css` with the design
   tokens in `styles/kit.css`, and `nwui.json`, which records what is installed:

   ```sh
   dotnet tool install NwUi.Cli
   dotnet nwui init
   ```

2. Add components. The source lands in `Components/UI`, with the components it builds on:

   ```sh
   dotnet nwui add dialog button
   ```

3. Use them, for example in `Pages/Home.nwui`:

   ```html
   @using MyApp.Components.UI

   <Dialog>
       <DialogTrigger>Open</DialogTrigger>
       <DialogContent>
           <DialogHeader>
               <DialogTitle>Hello</DialogTitle>
               <DialogDescription>A dialog you own.</DialogDescription>
           </DialogHeader>
       </DialogContent>
   </Dialog>
   ```

`dotnet nwui list` shows all components. `add` never overwrites a file you changed unless you pass
`--overwrite`; `diff` shows what a newer version changes, and `remove` deletes components. Components can
also come from [other registries](docs/registry.md#components-from-elsewhere). See [docs/registry.md](docs/registry.md).

Themes: pick a [ready-made one](https://matengo.github.io/NetWasm.UI.Kit/themes), such as `dotnet nwui apply ocean`, or put
one together there. [Share yours](CONTRIBUTING.md#adding-a-theme) with a pull request. Dark mode: put the `dark` class on any ancestor. Right-to-left: wrap the app in
`<DirectionProvider Dir="rtl">` (`dotnet nwui add direction`). See [docs/theming.md](docs/theming.md).

## Compatibility

| Kit | NwUi, NwUi.Primitives | NetWasm.Sdk | .NET SDK | Tailwind CSS | Browsers |
|---|---|---|---|---|---|
| 0.6 | `[0.26.0, 0.27.0)` | 0.18.1 | 10.0.303 | 4.3.5 | Chrome 137, Firefox 131, Safari 18.4 |
| 0.5 | `[0.25.0, 0.26.0)` | 0.18.1 | 10.0.303 | 4.3.5 | Chrome 137, Firefox 131, Safari 18.4 |
| 0.4 | `[0.24.0, 0.25.0)` | 0.18.1 | 10.0.303 | 4.3.5 | Chrome 137, Firefox 131, Safari 18.4 |
| 0.1, 0.2, 0.3 | `[0.23.0, 0.24.0)` | 0.17.1 | 10.0.303 | 4.3.5 | Chrome 137, Firefox 131, Safari 18.4 |

The NwUi range is capped because a new NetWasm.UI minor version may change the APIs the components
use. To try the NetWasm.UI preview feed, build with `-p:NwUiVersion="*-*"` (see `nuget.config`).

## Repository

| Path | What |
|---|---|
| `src/NwUi.Kit` | the components (`Components/<Name>/`) and the tokens (`styles/kit.css`); shipped inside NwUi.Cli |
| `src/NwUi.Cli` | the `dotnet nwui` tool |
| `src/NwUi.Icons` | the Lucide icons, generated by `tools/generate-lucide.cs` |
| `src/NwUi.Tailwind` | the Tailwind MSBuild package |
| `showcase/NwUi.Kit.Showcase` | the documentation site: every component with examples, source and parameters |
| `tools/NwUi.Kit.SiteData` | generates the site's source, parameter tables, registry JSON and `llms.txt` |
| `themes/` | the ready-made themes |
| `skills/netwasm-ui-kit` | the skill for AI agents that build apps with the Kit |
| `tests/` | component tests (NwUi.Testing), CLI tests, NwUi.Tailwind build tests, a [smoke test](tests/smoke-test.ps1) of the packages in a new app, and [browser tests](tests/NwUi.Kit.E2E/README.md) (Playwright + axe) |
| `schemas/component.schema.json` | the schema for each component's `component.json` |
| `docs/` | [Tailwind](docs/tailwind.md), [theming](docs/theming.md), [writing components](docs/components.md), [registry](docs/registry.md), [dates](docs/dates.md), [AI agents](docs/agents.md) |

```sh
dotnet build NetWasm.UI.Kit.slnx
dotnet test NetWasm.UI.Kit.slnx
cd showcase/NwUi.Kit.Showcase && dotnet tool restore && dotnet nwui-dev
```

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT. The design tokens and component styles are adapted from [shadcn/ui](https://github.com/shadcn-ui/ui)
(MIT, © shadcn), and the icons from [Lucide](https://lucide.dev) (ISC and MIT). See [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).
