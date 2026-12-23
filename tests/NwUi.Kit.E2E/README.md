# NwUi.Kit.E2E

Browser tests for the showcase, with [Playwright for .NET](https://playwright.dev/dotnet/) and
[axe-core](https://github.com/dequelabs/axe-core) (via `Deque.AxeCore.Playwright`):

- `AccessibilityTests` runs axe on every showcase page in light and dark, left-to-right and
  right-to-left, and fails on any violation.
- `KeyboardTests` checks Tabs, Checkbox, Switch and Collapsible, including arrow keys right-to-left.
- `OverlayTests` checks dialogs, sheets, menus, selects, popovers, tooltips, radio groups and
  accordions: focus, keyboard, dismissal and placement.
- `SiteTests` checks the documentation site: source, copy, parameters, themes, the mobile menu and the
  registry JSON.
- `InstalledAppTests` opens a dialog in an app made with the CLI. It is skipped unless `KIT_E2E_APP`
  is set, which [`tests/smoke-test.ps1`](../smoke-test.ps1) does.

All are test-only. Nothing in this project is referenced by the Kit or the showcase.
## Run locally

```sh
dotnet build tests/NwUi.Kit.E2E
pwsh tests/NwUi.Kit.E2E/bin/Debug/net10.0/playwright.ps1 install chromium   # once
dotnet test tests/NwUi.Kit.E2E
```

The tests restore the local tools and start `nwui-dev --no-watch` on a free port, which publishes the
showcase (Debug) first. Settings, as environment variables:

| Variable | Effect |
|---|---|
| `KIT_E2E_URL` | Test an already running showcase, e.g. `http://localhost:8765` from `dotnet nwui-dev`. |
| `KIT_E2E_RELEASE=1` | Serve a Release build (`nwui-dev --release`). |
| `E2E_BROWSER` | `chromium` (default), `firefox` or `webkit`. Install that browser first. |
| `E2E_CHANNEL` | `chrome`, `msedge` or `chromium`. On Windows ARM64 the default is an installed Chrome, else Edge, because Playwright's Chromium there is an emulated x64 build. |
| `KIT_E2E_APP` | The published app `InstalledAppTests` opens. Set by the smoke test. |
| `HEADED=1` | Show the browser. |

Only one axe theory case: `dotnet test tests/NwUi.Kit.E2E --filter "DisplayName~/tabs"`.

A failing scan lists each rule, its help link and the offending elements.
