# Builds the installer and update packages into artifacts/releases.
# Used by the release workflow. To try it yourself: ./scripts/pack.ps1 -Version 0.1.0
param(
    [Parameter(Mandatory)] [string] $Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$publish = Join-Path $root 'artifacts/publish'
$releases = Join-Path $root 'artifacts/releases'

# PowerShell doesn't stop when a program fails, so check each one.
function Assert-Success($what) {
    if ($LASTEXITCODE -ne 0) { throw "$what failed with exit code $LASTEXITCODE" }
}

if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

# Self-contained: includes .NET, so users don't have to install it.
dotnet publish "$root/src/IconSwap.App" --configuration Release --runtime win-x64 --self-contained `
    --output $publish -p:Version=$Version
Assert-Success 'dotnet publish'

Copy-Item "$root/LICENSE" $publish

Push-Location $root
try {
    dotnet tool restore
    Assert-Success 'dotnet tool restore'

    # NEVER change packId after the first release: installed copies would stop getting updates.
    # It must also not be "IconSwap", because Velopack installs into %LocalAppData%\<packId> and
    # deletes that folder when uninstalling. %LocalAppData%\IconSwap holds the user's icons.
    dotnet vpk pack `
        --packId KyleGriffith.IconSwap `
        --packVersion $Version `
        --packTitle IconSwap `
        --packAuthors 'Kyle Griffith' `
        --packDir $publish `
        --mainExe IconSwap.exe `
        --icon "$root/assets/app/IconSwap.ico" `
        --runtime win-x64 `
        --shortcuts StartMenuRoot `
        --outputDir $releases
    Assert-Success 'vpk pack'
}
finally {
    Pop-Location
}
