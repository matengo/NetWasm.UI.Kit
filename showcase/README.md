# NwUi.Kit showcase

A NetWasm.UI app that shows every Kit component with live examples, in light and dark and left-to-right and right-to-left.

```sh
cd showcase/NwUi.Kit.Showcase
dotnet tool restore
dotnet nwui-dev            # http://localhost:8765, rebuilds when the Kit or the showcase changes
```

`dotnet run` works too, but has no SPA fallback, so only `/` loads directly; navigate from there.

The project imports `NwUi.Tailwind` from `src/` (not the package) and scans `src/NwUi.Kit` with
`<TailwindSource>`. Its stylesheet is `styles/app.css`, which imports Tailwind and the Kit's tokens.

## Adding a page

Create `Pages/<Name>Page.nwui` with a `DocPage` and one `Example` per demo, and add it to the `Pages`
array in `App.cs`.

## GitHub Pages

```sh
dotnet publish showcase/NwUi.Kit.Showcase -c Release
```

The site is in `showcase/NwUi.Kit.Showcase/bin/Release/net10.0-netwasm/publish/`. For a project site at
`https://<user>.github.io/NetWasm.UI.Kit/`, set `<base href="/NetWasm.UI.Kit/">` in the published
`index.html` and copy it to `404.html` so deep links work (see NetWasm.UI's
[deployment guide](https://github.com/matengo/NetWasm.UI/blob/main/docs/deployment.md)). A Pages
workflow is not set up yet.
