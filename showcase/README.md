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

## Generated content

The build runs [`tools/NwUi.Kit.SiteData`](../tools/NwUi.Kit.SiteData), which reads the pages and the
Kit's source and writes `obj/site/`:

- the source shown under each `Example`, cut from the page itself, so it always matches the demo;
- the parameter tables, from the components' parameters and their `/// <summary>` comments;
- the registry JSON published under `/r/`.

The build fails when a component has no page or a parameter has no description.

## Adding a page

Create `Pages/<Title>Page.nwui` with a `DocPage` (set `Name` to the component's registry name) and one
`Example` per demo, and add it to the `Pages` array in `App.cs`. Separate members in `@code` with blank
lines: each example shows only the members it uses.

If the component has a part called `<Title>Page`, name the page something else, or it hides the part: Breadcrumb's is
`BreadcrumbDocPage`. It is `Name` that ties a page to its component.

## GitHub Pages

[`pages.yml`](../.github/workflows/pages.yml) publishes the site to
<https://matengo.github.io/NetWasm.UI.Kit/> on every push to `main` that touches it. To build it
locally:

```sh
dotnet publish showcase/NwUi.Kit.Showcase -c Release
```