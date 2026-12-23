# Registry and CLI

```sh
dotnet nwui init              # once per app
dotnet nwui add button card   # copies components, with the ones they build on
dotnet nwui list              # all components, and which are installed
```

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

All commands take `--project <path>` when the current folder is not the app's.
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
the folder, `NwUi.Primitives` must be listed exactly when the source uses it, and
`registryDependencies` must be exactly the other Kit components the source uses.