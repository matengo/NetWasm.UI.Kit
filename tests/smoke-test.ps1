<#
.SYNOPSIS
  Does what the README tells users to do, with packages packed from this checkout: creates an app from the
  NetWasm.UI template, installs the CLI, runs init and add, builds, publishes and (-Browser) tries the dialog.
  Then the rest of the CLI: diff, apply, remove and new.
.PARAMETER Feed
  A folder with NwUi.Cli, NwUi.Icons and NwUi.Tailwind packages. Packed from this checkout when omitted.
.PARAMETER Browser
  Also runs tests/NwUi.Kit.E2E/InstalledAppTests. Needs a built E2E project and its Playwright browser.
#>
param([string] $Feed, [string] $Version, [switch] $Browser)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$work = Join-Path ([IO.Path]::GetTempPath()) "nwui-smoke-$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
$app = Join-Path $work 'SmokeApp'

function Invoke-Dotnet {
    Write-Host "> dotnet $args" -ForegroundColor Cyan
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed ($LASTEXITCODE)." }
}

function Get-Property([string] $name) {
    ([xml](Get-Content (Join-Path $repo 'Directory.Build.props') -Raw)).SelectSingleNode("//$name").InnerText
}

New-Item -ItemType Directory $work | Out-Null
$saved = @{}
foreach ($name in 'NUGET_PACKAGES', 'KIT_E2E_APP', 'MSBUILDDISABLENODEREUSE', 'DOTNET_CLI_HOME', 'DOTNET_GENERATE_ASPNET_CERTIFICATE', 'DOTNET_NOLOGO') {
    $saved[$name] = [Environment]::GetEnvironmentVariable($name)
}
$env:MSBUILDDISABLENODEREUSE = '1' # Idle build nodes would keep the folder's files open.
$env:DOTNET_CLI_HOME = Join-Path $work 'home' # The SDK caches where a tool is installed, per version.
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = 'true'
try {
    if (-not $Version) { $Version = Get-Property 'Version' }
    if (-not $Feed) {
        $Feed = Join-Path $work 'feed'
        foreach ($project in 'NwUi.Cli', 'NwUi.Icons', 'NwUi.Tailwind') {
            Invoke-Dotnet pack (Join-Path $repo "src/$project") -c Release -o $Feed "-p:Version=$Version" -nologo -v quiet
        }
    }
    $Feed = (Resolve-Path $Feed).Path

    # A package cache of its own: an earlier build of the same version must not be picked up. The machine's
    # cache serves as a source for everything else.
    $env:NUGET_PACKAGES = Join-Path $work 'packages'
    Set-Location $work
    $hive = Join-Path $work 'templates'
    Invoke-Dotnet new install "NwUi.Templates@$(Get-Property 'NwUiToolsVersion')" --debug:custom-hive $hive
    Invoke-Dotnet new netwasm-ui -o $app --debug:custom-hive $hive
    Set-Location $app
    @"
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$Feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@ | Set-Content (Join-Path $work 'nuget.config')

    Invoke-Dotnet tool install NwUi.Cli --version $Version
    Invoke-Dotnet nwui init
    Invoke-Dotnet nwui add button dialog
    @"
@using SmokeApp.Components.UI

<Dialog>
    <DialogTrigger Variant="default">Open</DialogTrigger>
    <DialogContent>
        <DialogTitle>Installed</DialogTitle>
        <DialogDescription>From the package.</DialogDescription>
    </DialogContent>
</Dialog>
"@ | Set-Content (Join-Path $app 'Pages/HomePage.nwui')
    Invoke-Dotnet build -nologo -warnaserror

    # Every component builds in the app's namespace too, and so do the site's examples.
    Invoke-Dotnet nwui add --all
    New-Item -ItemType Directory (Join-Path $app 'Examples') | Out-Null
    foreach ($example in Get-ChildItem (Join-Path $repo 'showcase/NwUi.Kit.Showcase/Examples') -Filter *.nwui) {
        "@using SmokeApp.Components.UI`n" + (Get-Content $example -Raw) | Set-Content (Join-Path $app "Examples/$($example.Name)")
    }
    # What the skill tells agents to write has to build.
    $skill = Get-Content (Join-Path $repo 'skills/netwasm-ui-kit/SKILL.md') -Raw
    [regex]::Match($skill, '(?s)```razor\r?\n(.*?)```').Groups[1].Value.Replace('MyApp', 'SmokeApp') | Set-Content (Join-Path $app 'Examples/Newsletter.nwui')
    Invoke-Dotnet publish -c Release -nologo -warnaserror
    $css = Get-ChildItem (Join-Path $app 'bin/Release') -Recurse -Filter app.css | Where-Object FullName -Match 'publish' | Select-Object -First 1
    if (-not $css -or (Get-Content $css -Raw) -notmatch '\.bg-primary') { throw 'The published app.css does not have the components'' classes.' }

    if ($Browser) {
        $env:KIT_E2E_APP = $app
        Set-Location $repo
        Invoke-Dotnet test tests/NwUi.Kit.E2E --no-build -nologo --filter FullyQualifiedName~InstalledAppTests
    }

    Set-Location $app
    $diff = Invoke-Dotnet nwui diff | Out-String
    if ($diff -match '(?m)^[-+] ') { throw "nwui diff finds differences in an unchanged app:`n$diff" }
    Invoke-Dotnet nwui apply zinc-violet-r4
    Remove-Item (Join-Path $app 'Examples') -Recurse
    Invoke-Dotnet nwui remove toast command combobox
    Invoke-Dotnet build -nologo -warnaserror
    if ((Get-Content (Join-Path $app 'styles/theme.css') -Raw) -notmatch 'zinc-violet-r4') { throw 'nwui apply did not write the theme.' }

    $new = Join-Path $work 'NewApp'
    Invoke-Dotnet nwui new $new button --theme slate-blue
    Set-Location $new
    Invoke-Dotnet nwui add badge
    Invoke-Dotnet build -nologo -warnaserror

    Write-Host "Smoke test passed ($Version)." -ForegroundColor Green
}
finally {
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    Set-Location $repo
    if ($env:KIT_SMOKE_KEEP) { Write-Host "Kept $work" } else { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
}
