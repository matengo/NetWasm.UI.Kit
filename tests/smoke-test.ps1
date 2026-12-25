<#
.SYNOPSIS
  Does what the README tells users to do, with packages packed from this checkout: creates an app from the
  NetWasm.UI template, installs the CLI, runs init and add, builds, publishes and (-Browser) tries the dialog.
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
"@ | Set-Content (Join-Path $app 'nuget.config')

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

    # Every component builds in the app's namespace too.
    Invoke-Dotnet nwui add --all
    Invoke-Dotnet publish -c Release -nologo -warnaserror
    $css = Get-ChildItem (Join-Path $app 'bin/Release') -Recurse -Filter app.css | Where-Object FullName -Match 'publish' | Select-Object -First 1
    if (-not $css -or (Get-Content $css -Raw) -notmatch '\.bg-primary') { throw 'The published app.css does not have the components'' classes.' }

    if ($Browser) {
        $env:KIT_E2E_APP = $app
        Set-Location $repo
        Invoke-Dotnet test tests/NwUi.Kit.E2E --no-build -nologo --filter FullyQualifiedName~InstalledAppTests
    }

    Write-Host "Smoke test passed ($Version)." -ForegroundColor Green
}
finally {
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    Set-Location $repo
    if ($env:KIT_SMOKE_KEEP) { Write-Host "Kept $work" } else { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
}
