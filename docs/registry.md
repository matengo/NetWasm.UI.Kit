# Registry (planned)

The goal is a shadcn-style workflow:

```sh
dotnet nwui add button card
```

copies the components' source into the app, adds the NuGet packages they need and pulls in the Kit
components they depend on. The app then owns the code. The CLI and the registry do not exist yet;
this page describes the format they will read, which every component already has.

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
the folder, `NwUi.Primitives` must be listed exactly when the source uses it, and every
`registryDependencies` entry must exist.

## Open questions for the CLI

- Where the registry is served from (a JSON index built from these files on GitHub Pages is the
  simplest option) and how it is versioned against NetWasm.UI minor versions.
- How `kit.css` is installed and updated (`dotnet nwui init`).
- Rewriting the `NwUi.Kit` namespace to the app's namespace on copy.
