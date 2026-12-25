# Contributing

Thanks for helping. Issues and pull requests are welcome.

## Build and test

You need the .NET SDK pinned in `global.json` (10.0.303). The first build downloads the Tailwind
CLI (about 100 MB) into a per-user cache.

```sh
dotnet build NetWasm.UI.Kit.slnx -p:CI=true   # CI=true turns warnings into errors, as in CI
dotnet test NetWasm.UI.Kit.slnx --filter "FullyQualifiedName!~NwUi.Kit.E2E"   # unit tests
```

The browser tests (axe on every showcase page in light/dark × LTR/RTL, plus keyboard checks) need
Playwright's Chromium once:

```sh
pwsh tests/NwUi.Kit.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test tests/NwUi.Kit.E2E
```

CI runs them in Chromium, Firefox and WebKit and fails on any axe violation. See
[tests/NwUi.Kit.E2E/README.md](tests/NwUi.Kit.E2E/README.md).

The smoke test does what the README tells users to do, with packages from your checkout: a new app,
`nwui init`, `nwui add` and a build. Run it when you change the CLI, `NwUi.Tailwind` or a
`component.json`; `-Browser` also opens a dialog in the built app:

```sh
pwsh tests/smoke-test.ps1 -Browser
```

Run the showcase with live reload:

```sh
cd showcase/NwUi.Kit.Showcase
dotnet tool restore
dotnet nwui-dev        # http://localhost:8765, rebuilds on .nwui, .cs and .css changes
```

## Writing a component

Read [docs/components.md](docs/components.md) first. In short:

- One folder per component under `src/NwUi.Kit/Components/<Name>/`, namespace `NwUi.Kit`, plus a
  `component.json` that matches the folder (a test checks it).
- Write full Tailwind class strings per variant. Never build class names (`bg-@Color-500`):
  Tailwind only sees literal strings.
- Put `data-slot="<name>"` on the root element and pass attributes through with `@attributes`
  (in `.nwui`) or `Class(Classes), Splat(Attributes, Classes)` (in C#).
- Use colours from the tokens (`bg-primary`, `text-muted-foreground`), not Tailwind's palette.
- Use logical utilities so components work right-to-left: `ms-`/`me-`, `ps-`/`pe-`, `start-`/`end-`,
  `text-start`/`text-end`, `rounded-s`/`rounded-e`, `border-s`/`border-e`, never `ml-`, `pr-`,
  `left-`, `text-left` and so on. Horizontal `translate-x-*` has no logical form: pair it with an
  `rtl:` counterpart. `LogicalPropertyTests` fails the build on physical utilities. See
  [docs/theming.md](docs/theming.md#right-to-left).
- No component JavaScript. Interactive behaviour belongs in C#, ideally on `NwUi.Primitives`.
- Add a page to the showcase and tests for anything with behaviour or variants. New pages must pass
  the axe scan; add the path to `AccessibilityTests.Pages`.

## Adding a theme

A theme is one file, `themes/<name>.json`. No code is needed:

1. Put it together in the [theme composer](https://matengo.github.io/NetWasm.UI.Kit/themes) and press
   "Share it as a pull request". GitHub then opens with the file filled in. Or copy one of the
   [themes](themes) and change it.
2. Give it a `name` (the file's name), a `title`, your GitHub name as `author` and a `description` of one line.
3. If the choices are not enough, set single colours under `light` and `dark`, as [`candy`](themes/candy.json) and
   others do. The values are `oklch(…)`.
4. Open the pull request. The tests check the file, and that text has a contrast of at least 4.5:1 (WCAG AA) in light and
   dark.

Once it is merged the theme is in the list on the site, and in the next release `nwui apply <name>` has it.

## WebAssembly size

Code that runs in the browser should avoid APIs that pull in the Unicode tables (about 100 KB):
`ToLowerInvariant`, `ToUpperInvariant`, `StringComparison.OrdinalIgnoreCase`, `char.IsWhiteSpace`,
`char.IsLetter` and `IndexOf(string, StringComparison)`. Tests may use them.

## Overlays

Dialogs, menus, popovers and tooltips build on `NwUi.Primitives`, which owns focus, keyboard,
placement and dismissal. Style those parts; don't add your own behaviour. If a primitive falls short,
open an issue in [NetWasm.UI](https://github.com/matengo/NetWasm.UI/issues). The pattern is in
[docs/components.md](docs/components.md#overlays).

## Icons

`src/NwUi.Icons/Lucide.g.cs` is generated from the npm package `lucide-static`. To update it, unpack the
new version and run:

```sh
npm pack lucide-static && tar -xf lucide-static-*.tgz
dotnet run tools/generate-lucide.cs package src/NwUi.Icons/Lucide.g.cs showcase/NwUi.Kit.Showcase/wwwroot/icons.txt
```

Each icon is a property of its own, so an app only downloads the ones it uses. Don't add a list of all
icons to the package: it would keep every one of them.

## Commits and pull requests

Keep pull requests focused. Describe what changed and how you checked it (tests, showcase
screenshots for visual changes), and add a line to `CHANGELOG.md` for anything users notice.

## Releasing

`NwUi.Cli`, `NwUi.Icons` and `NwUi.Tailwind` share one version. Pushing a tag runs
[`release.yml`](.github/workflows/release.yml): tests, the smoke test on the exact packages, nuget.org
and a GitHub release.

Once per repository:

- On nuget.org, add a [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
  policy for this repository and the workflow `release.yml`.
- Set the repository variable `NUGET_USER` to the nuget.org user name that owns the policy.
- Under Settings > Pages, choose GitHub Actions as the source.

For each release:

1. Set `Version` in `Directory.Build.props` and add a `## [x.y.z]` section to `CHANGELOG.md`.
2. Merge to `main` and wait for CI.
3. `git tag vx.y.z && git push origin vx.y.z`
