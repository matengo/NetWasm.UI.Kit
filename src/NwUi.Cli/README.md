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
| `diff [component...]` | Shows which files you, or a newer version, changed, and how. |
| `remove <component...>` | Deletes components that no other component uses. |
| `apply <theme>` | Uses a theme, such as `slate-violet-r8`. [Put one together](https://matengo.github.io/NetWasm.UI.Kit/themes). |
| `new <folder> [component...]` | Creates a NetWasm.UI app with the Kit set up. |
| `registry add <name> <url>` | Gets components from elsewhere, with `add @<name>/<component>`. `registry build` makes such a registry. |

The [documentation](https://github.com/matengo/NetWasm.UI.Kit/blob/main/docs/registry.md) has the details.
Files you have changed are never replaced unless you pass `--overwrite`. `nwui.json` remembers what was
copied; commit it. Each version of the tool carries the components of the same Kit version, so `add` works
offline.
