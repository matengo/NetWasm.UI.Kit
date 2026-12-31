# NwUi.Tailwind

`NwUi.Tailwind` compiles a [Tailwind CSS v4](https://tailwindcss.com) stylesheet on build with the
[standalone Tailwind CLI](https://tailwindcss.com/blog/standalone-cli). There is no Node and no
`package.json`: the package downloads a pinned CLI, checks its SHA-256 and runs it before the site is
assembled.

```xml
<PackageReference Include="NwUi.Tailwind" Version="0.5.0" PrivateAssets="all" />
```

`dotnet nwui init` ([registry.md](registry.md)) adds it for you. To use a clone instead of the package,
import the targets as the showcase does:

```xml
<Import Project="path\to\src\NwUi.Tailwind\build\NwUi.Tailwind.props" />
<!-- after the rest of the project -->
<Import Project="path\to\src\NwUi.Tailwind\build\NwUi.Tailwind.targets" />
```

## How it works

1. Picks the CLI asset for the build machine: `windows-x64.exe`, `macos-x64`/`macos-arm64`,
   `linux-x64`/`linux-arm64`, and the `-musl` variants on Alpine. Tailwind publishes no Windows ARM64
   binary, so Windows ARM64 uses the x64 one under emulation.
2. Downloads it once from GitHub releases into a per-user cache, verifies the SHA-256 against the
   value pinned in the package and reuses it for every project.
3. Compiles `styles/app.css` into `obj/<config>/<tfm>/tailwind/app.css`. Release builds are minified.
4. Adds the result to the site as `app.css`, so `dotnet run`, `dotnet publish` and `nwui-dev` serve
   it. In a non-NetWasm project, it is added as `Content` instead.

Tailwind scans the project folder for class names (`.nwui`, `.cs`, `.html`, ...), skipping `bin`
and `obj`. The build re-runs Tailwind only when a source or stylesheet changed.

## Properties

| Property | Default | |
|---|---|---|
| `TailwindEnabled` | `true` | Set `false` to skip Tailwind. |
| `TailwindVersion` | `4.3.5` | The Tailwind CLI version. Other versions also need `TailwindSha256`. |
| `TailwindSha256` | pinned for 4.3.5 | Expected SHA-256 of the CLI, from the release's `sha256sums.txt`. |
| `TailwindPlatform` | detected | The release asset suffix, e.g. `linux-x64`, `linux-arm64-musl`, `macos-arm64`, `windows-x64.exe`. |
| `TailwindExecutablePath` | | A Tailwind CLI already on disk. Not downloaded or verified. |
| `TailwindDownloadBaseUrl` | GitHub releases | A mirror with the same `v<version>/tailwindcss-<platform>` layout. |
| `TailwindCacheDir` | `%LOCALAPPDATA%\NwUi.Tailwind` / `~/.local/share/NwUi.Tailwind` | Where downloaded CLIs are kept, one folder per version. |
| `TailwindInputFile` | `styles\app.css` | The stylesheet to compile, relative to the project. |
| `TailwindOutputFile` | `obj\...\tailwind\app.css` | Where the compiled CSS is written. |
| `TailwindSitePath` | `app.css` | The path of the CSS in the published site. |
| `TailwindMinify` | `true` in Release | Minify the output. |

| Item | |
|---|---|
| `TailwindSource` | An extra folder to scan for class names, e.g. a component library outside the project: `<TailwindSource Include="..\MyComponents" />`. |

## Offline builds and proxies

The download uses MSBuild's `DownloadFile`, which honours the usual proxy settings
(`HTTPS_PROXY`). When the build machine cannot reach GitHub:

- set `TailwindExecutablePath` to a CLI you installed another way (a package manager, Nix, a shared
  drive), or
- set `TailwindDownloadBaseUrl` to an internal mirror; the SHA-256 is still checked, or
- copy a cache folder (`TailwindCacheDir`) from a machine that has built once.

## Errors

| Code | Meaning |
|---|---|
| NWTW001 | The input stylesheet (`TailwindInputFile`) does not exist. |
| NWTW002 | `TailwindExecutablePath` points to a file that does not exist. |
| NWTW003 | The build machine's platform is unknown; set `TailwindPlatform` or `TailwindExecutablePath`. |
| NWTW004 | No SHA-256 is known for this version and platform; set `TailwindSha256`. |
| NWTW005 | The downloaded CLI's SHA-256 did not match. The file is deleted. |
| NWTW006 | Tailwind ran but did not write the output file. |
| NWTW007 | Warning: the verified CLI could not be copied into the cache (for example, a parallel build has it open). The build uses the verified download from `obj/` and the next build tries the cache again. |

## Publish only the stylesheet

NetWasm.UI releases after 0.25 can publish changed files without compiling the app, when the app uses
versioned files (`NetWasmUIVersionedFiles`). Tailwind runs there too:

```sh
dotnet msbuild -restore -t:NetWasmUIPublishFiles -p:Configuration=Release -p:NetWasmUIPreviousPublish=out/current/ -p:PublishDir=out/new/
```

Use it for changes in a stylesheet. A class you add in a `.nwui` or `.cs` file gets its CSS, but the
file itself is part of the app and needs a normal publish.

## With nwui-dev

`nwui-dev` (the NetWasm.UI dev server) re-publishes the app when a file under the watched folder
changes, and the publish runs Tailwind. Editing a class in a `.nwui` file or a token in a stylesheet
therefore shows up after the reload, with fresh CSS:

```sh
dotnet tool install nwui.devserver   # or: dotnet tool restore
dotnet nwui-dev
```

`nwui-dev` watches the repository root (the nearest folder with `.git` or `global.json`), skipping
`bin` and `obj`. Components outside the project (`TailwindSource`) are therefore picked up when they
are in the same repository; otherwise pass a common parent with `--watch-root <dir>`. The showcase
relies on this: changes to `src/NwUi.Kit` (components and `kit.css`) rebuild it.

`dotnet run` also serves the compiled CSS, but has no SPA fallback: deep links such as `/card` return
"Not found". Use `nwui-dev` while developing a routed app.
