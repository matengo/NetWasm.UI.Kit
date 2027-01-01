# Registry and CLI

```sh
dotnet nwui init              # once per app
dotnet nwui add button card   # copies components, with the ones they build on
dotnet nwui list              # all components, and which are installed
dotnet nwui diff              # what you, or a newer version, changed
dotnet nwui remove card       # deletes components
dotnet nwui apply slate-blue  # uses a theme
```

To start from nothing, `dnx NwUi.Cli new MyApp dialog --theme slate-blue` creates a
NetWasm.UI app and runs `init`, `apply` and `add` in it.

The registry is bundled in the `NwUi.Cli` package, so the CLI works offline and the components always
match the NetWasm.UI version the CLI was made for. The same data is published as JSON at
`https://matengo.github.io/NetWasm.UI.Kit/r/index.json` and `/r/<name>.json`.

## What the commands do

`init` adds the `NwUi.Tailwind` package, creates `styles/app.css` and `styles/kit.css` (the design
tokens), and writes `nwui.json`. An existing `wwwroot/app.css` moves to `styles/site.css` and is
imported from the new stylesheet. Options: `--namespace` (default `<RootNamespace>.Components.UI`)
and `--dir` (default `Components/UI`).

`add` copies the files, rewrites the `NwUi.Kit` namespace to yours, and adds missing NuGet packages.
`--all` adds everything. It stops with an error when the app uses another NetWasm.UI minor version than
the components were built for.

`nwui.json` belongs in source control. It holds the namespace, the folder and a hash of every
installed file. Running `init` or `add` again updates files you have not touched and leaves the ones
you changed alone; `--overwrite` replaces those too.

`diff` lists the files that are not as this version of the tool has them, and whether it is you or the
version that changed them. `diff <component>` (or `diff kit.css`) shows the lines that `add
--overwrite` would change, as a unified diff.

`remove` deletes components, but not files you changed (`--force` does), and not a component that
another one uses. It tells you which components and packages nothing uses any more.

`apply` writes a [theme](theming.md#your-own-theme) to `styles/theme.css`, imported after `kit.css`.

All commands take `--project <path>` when the current folder is not the app's.

### Updating

```sh
dotnet tool update NwUi.Cli
dotnet nwui diff                     # "update" is safe to take; "by you, and by this version" needs a look
dotnet nwui init && dotnet nwui add button card
```

For a component you both changed, look at `diff`, and either copy the lines you want or commit, run
`add --overwrite`, and bring your changes back with git.

## Components from elsewhere

An app can use other registries next to the Kit's:

```sh
dotnet nwui registry add acme https://acme.example/r
dotnet nwui list @acme
dotnet nwui add @acme/rating
```

The components land in `Components/UI/@acme`, in the namespace `<yours>.Acme`. The rest works as for the
Kit's: `diff`, `remove`, and files you changed are kept. `registry list` shows the registries, and
`registry remove acme` removes one that no component comes from.

You run a registry's code in your app, and its packages in your build, so add only ones you trust, and
review what `add` wrote before you commit it. The tool itself only accepts registries over HTTPS, and
only writes `.cs` and `.nwui` files in the component's own folder.

### Publishing your own

A registry is a folder with a `registry.json`, a folder for each component with a
[`component.json`](#componentjson), and optionally a `LICENSE`, which is copied along:

```json
{
  "namespace": "Acme.Kit",
  "version": "1.0.0",
  "nwUi": "[0.26.0, 0.27.0)",
  "packages": { "Acme.Core": "3.1.0" }
}
```

| Field | |
|---|---|
| `namespace` | The namespace of the source. `add` replaces it with the app's. |
| `version` | The registry's version. |
| `nwUi` | The NetWasm.UI versions the components work with. Default: the Kit's. |
| `packages` | Versions of the NuGet packages the components use, except NwUi's and the Kit's. |

Components can use the Kit's, from the namespace `NwUi.Kit`, and list them as `@nwui/button` in
`registryDependencies`. Dependencies on a third registry are not supported.

```sh
dotnet nwui registry build src/Components wwwroot/r
```

writes `index.json` and a `<name>.json` for each component. Put them on any web server that uses HTTPS.
`http://localhost` works too, for trying it out.

## component.json

Each folder under `src/NwUi.Kit/Components/` has a `component.json`, validated by
[`schemas/component.schema.json`](../schemas/component.schema.json):

```json
{
  "$schema": "../../../../schemas/component.schema.json",
  "name": "tabs",
  "title": "Tabs",
  "description": "Styled tabs on the NetWasm.UI.Primitives Tabs.",
  "files": ["Tabs.cs"],
  "dependencies": { "nuget": ["NwUi", "NwUi.Primitives"] },
  "registryDependencies": []
}
```

| Field | |
|---|---|
| `name` | The registry name: the folder name in lower case. |
| `title` | The folder name. |
| `files` | The `.nwui` and `.cs` files to copy, relative to the folder. |
| `dependencies.nuget` | NuGet packages the app needs. Versions come from the Kit's compatibility table. |
| `registryDependencies` | Other Kit components (by `name`) to add first. |

`tests/NwUi.Kit.Tests/ComponentManifestTests.cs` keeps the manifests honest: the file list must match
the folder, `NwUi.Primitives` and `NwUi.Contrib.Virtualization` must each be listed exactly when the source uses it, and
`registryDependencies` must be exactly the other Kit components the source uses.