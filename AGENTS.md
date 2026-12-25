# NetWasm.UI Kit

Components that apps copy as source, for NetWasm.UI (C# compiled to WebAssembly; not Blazor). This file is for agents
that change this repository. To build an app with the Kit, read [the skill](skills/netwasm-ui-kit/SKILL.md) instead.

## Commands

```sh
dotnet build NetWasm.UI.Kit.slnx -p:CI=true                                   # warnings are errors
dotnet test NetWasm.UI.Kit.slnx --filter "FullyQualifiedName!~NwUi.Kit.E2E"   # unit tests
dotnet test tests/NwUi.Kit.E2E                                                # browser tests; see CONTRIBUTING.md
pwsh tests/smoke-test.ps1                                                     # the packages in a new app
cd showcase/NwUi.Kit.Showcase && dotnet tool restore && dotnet nwui-dev       # the site on http://localhost:8765
```

## Where things are

- `src/NwUi.Kit/Components/<Name>/`: the components. Follow [docs/components.md](docs/components.md) and its checklist.
- `src/NwUi.Cli`: the `nwui` tool. It embeds the components, the themes and the documentation, which it reads from the
  showcase's pages and the `<summary>` comments. So a page's example is also what `nwui view` tells other agents.
- `themes/*.json`: ready-made themes. See [CONTRIBUTING.md](CONTRIBUTING.md#adding-a-theme).
- `showcase/NwUi.Kit.Showcase`: the site. `tools/NwUi.Kit.SiteData` generates its data and `llms.txt`.
- `skills/netwasm-ui-kit/SKILL.md`: the guide for agents that build apps. Keep it true when behaviour changes.

## Rules

- Write Tailwind classes out in full, with the theme's colours and logical directions (`ms-`, `text-start`). Tests check it.
- No JavaScript in components.
- `*.g.cs` is generated. Do not edit it.
- Tests for behaviour, an entry in `CHANGELOG.md` for what users notice.
