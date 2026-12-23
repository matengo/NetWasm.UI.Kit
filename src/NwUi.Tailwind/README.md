# NwUi.Tailwind

Tailwind CSS v4 for .NET projects, without Node.

On build it downloads the pinned [standalone Tailwind CLI](https://tailwindcss.com/blog/standalone-cli),
verifies its SHA-256, and compiles `styles/app.css` into `app.css` at the root of your site. In a
NetWasm.UI app the result is served by `dotnet run`, copied by `dotnet publish` and picked up by
`nwui-dev`.

```xml
<PackageReference Include="NwUi.Tailwind" Version="0.1.0-preview.1" PrivateAssets="all" />
```

```css
/* styles/app.css */
@import "tailwindcss";
```

```html
<link rel="stylesheet" href="app.css" />
```

Tailwind finds class names in your `.nwui`, `.cs` and `.html` files. Add more folders with
`<TailwindSource Include="..\MyComponents" />`.

Offline or behind a proxy? Point `TailwindExecutablePath` at a Tailwind CLI you already have, or
`TailwindDownloadBaseUrl` at a mirror.

All options: https://github.com/matengo/NetWasm.UI.Kit/blob/main/docs/tailwind.md
