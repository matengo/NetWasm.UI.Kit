# NwUi.Cli

Adds [NetWasm.UI Kit](https://github.com/matengo/NetWasm.UI.Kit) components (styled, accessible, Tailwind CSS v4)
to a [NetWasm.UI](https://github.com/matengo/NetWasm.UI) app. The source is copied into your project and is
yours to change.

```sh
dotnet new netwasm-ui -o MyApp && cd MyApp
dotnet tool install NwUi.Cli --prerelease

dotnet nwui init
dotnet nwui add button dialog
```

```html
@using MyApp.Components.UI

<Dialog>
    <DialogTrigger>Open</DialogTrigger>
    <DialogContent>
        <DialogTitle>Hello</DialogTitle>
    </DialogContent>
</Dialog>
```

| Command | |
|---|---|
| `init` | Adds `NwUi.Tailwind`, `styles/app.css`, `styles/kit.css` (the design tokens) and `nwui.json`. |
| `add <component...>` | Copies components, the components they use and the NuGet packages they need. `--all` for everything. |
| `list` | Shows the components, and which ones the app has. |

Files you have changed are never replaced unless you pass `--overwrite`. `nwui.json` remembers what was
copied; commit it. Each version of the tool carries the components of the same Kit version, so `add` works
offline.
