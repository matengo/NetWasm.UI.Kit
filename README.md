# NetWasm.UI Kit

Styled, accessible components for [NetWasm.UI](https://github.com/matengo/NetWasm.UI), inspired by
[shadcn/ui](https://ui.shadcn.com). You copy the components you need into your app and own the code.

- **Tailwind CSS v4, no Node.** [`NwUi.Tailwind`](src/NwUi.Tailwind) is an MSBuild package that runs
  the standalone Tailwind CLI on build: pinned version, SHA-256 verified, works with `dotnet run`,
  `dotnet publish` and `nwui-dev`.
- **One file is the whole component.** The Tailwind classes live in the `.nwui`/`.cs` source, so
  copying a component folder copies its styling.
- **Themes are CSS variables.** Colours, radius and dark mode come from [`kit.css`](src/NwUi.Kit/styles/kit.css)
  (shadcn's tokens, `@theme inline`), not from classes.
- **No component JavaScript.** Behaviour is C# compiled to WebAssembly; interactive parts build on
  the headless [`NwUi.Primitives`](https://github.com/matengo/NetWasm.UI/blob/main/docs/headless-libraries.md).

> **Status: preview.** The components and APIs may change. Nothing is published to nuget.org yet.

## Components

| Component | Notes |
|---|---|
| Alert | `default`, `destructive`; title and description parts |
| Badge | `default`, `secondary`, `destructive`, `outline`; `Badge.Classes(...)` for links |
| Button | `default`, `destructive`, `outline`, `secondary`, `ghost`, `link`; sizes `default`, `sm`, `lg`, `icon` |
| Card | header, title, description, action, content and footer parts |
| Checkbox | native `<input type="checkbox">`, `@bind-Checked`, `Field<bool>` |
| Collapsible | on `NwUi.Primitives` Disclosure, `@bind-Open` |
| Input | native `<input>`, `@bind-Value`, `Field<string>` |
| Label | |
| Separator | horizontal/vertical, decorative or semantic |
| Skeleton | |
| Switch | native `<input type="checkbox" role="switch">`, `@bind-Checked` |
| Tabs | on `NwUi.Primitives` Tabs, horizontal/vertical |
| Textarea | native `<textarea>`, `@bind-Value`, `Field<string>` |

Every component passes extra attributes (`class`, `id`, `aria-*`, `@onclick`, ...) through to its
element. See them all in the [showcase](showcase/NwUi.Kit.Showcase).

Popover, Dialog, Menu, Tooltip, Select, Combobox and Accordion wait for the headless primitives
being built in NetWasm.UI ([matengo/NetWasm.UI#67](https://github.com/matengo/NetWasm.UI/issues/67)).

## Use the components

Until `dotnet nwui add` exists (see [docs/registry.md](docs/registry.md)), copy by hand:

1. Add `NwUi.Tailwind` to your NetWasm.UI app (pack it from `src/NwUi.Tailwind` for now, see
   [docs/tailwind.md](docs/tailwind.md)) and create `styles/app.css`:

   ```css
   @import "tailwindcss";
   @import "./kit.css";
   ```

2. Copy [`src/NwUi.Kit/styles/kit.css`](src/NwUi.Kit/styles/kit.css) to `styles/kit.css` and link
   `app.css` from `wwwroot/index.html`: `<link rel="stylesheet" href="app.css" />`.
3. Copy a component folder, such as `src/NwUi.Kit/Components/Button`, into your project. Its
   `component.json` lists the NuGet packages it needs (`NwUi`, sometimes `NwUi.Primitives`).
4. Use it: `<Button Variant="outline" @onclick="Save">Save</Button>`.

Dark mode: put the `dark` class on any ancestor. Right-to-left: put `dir="rtl"` on any ancestor; the components use logical utilities only. See [docs/theming.md](docs/theming.md).

## Compatibility

| NwUi.Kit | NwUi, NwUi.Primitives | NetWasm.Sdk | .NET SDK | Tailwind CSS | Browsers |
|---|---|---|---|---|---|
| 0.1 (preview) | `[0.19.0, 0.20.0)` | 0.16.0 | 10.0.303 | 4.3.5 | Chrome 137, Firefox 131, Safari 18.4 |

The NwUi range is capped because a new NetWasm.UI minor version may change the APIs the components
use. To try the NetWasm.UI preview feed, build with `-p:NwUiVersion="*-*"` (see `nuget.config`).

## Repository

| Path | What |
|---|---|
| `src/NwUi.Kit` | the components (`Components/<Name>/`) and the tokens (`styles/kit.css`); not packed |
| `src/NwUi.Tailwind` | the Tailwind MSBuild package |
| `showcase/NwUi.Kit.Showcase` | a NetWasm.UI app with every component, light/dark and LTR/RTL |
| `tests/` | component tests (NwUi.Testing), NwUi.Tailwind build tests and [browser tests](tests/NwUi.Kit.E2E/README.md) (Playwright + axe) |
| `schemas/component.schema.json` | the schema for each component's `component.json` |
| `docs/` | [Tailwind](docs/tailwind.md), [theming](docs/theming.md), [writing components](docs/components.md), [registry](docs/registry.md) |

```sh
dotnet build NetWasm.UI.Kit.slnx
dotnet test NetWasm.UI.Kit.slnx
cd showcase/NwUi.Kit.Showcase && dotnet tool restore && dotnet nwui-dev
```

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT. The design tokens and component styles are adapted from [shadcn/ui](https://github.com/shadcn-ui/ui)
(MIT, © shadcn).
