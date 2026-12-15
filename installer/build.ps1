<#
ZLM Media Downloader: publish (Release, self-contained) + Inno Setup installer.

  Test build (default):  powershell -NoProfile -File installer\build.ps1 [-OutDir <folder>]
      Everything (publish + setup.exe) goes to -OutDir, default %TEMP%\zlm-md-build\<time>.
      A test build never writes to artifacts\ or release\.

  Final build:           powershell -NoProfile -File installer\build.ps1 -Final
      Writes artifacts\ZLM-Media-Downloader-<version>-setup.exe. Before anything is built it refuses (and deletes
      nothing) when that installer already exists, and runs check-legal.py --release (ZLM-LEGAL-1 release gate:
      legal\COMPONENTS.json must exist and every component's distribution right must be settled).
#>
param([switch]$Final, [string]$OutDir, [string]$Iscc)
$ErrorActionPreference = 'Stop'

$repo = Split-Path $PSScriptRoot -Parent
$version = ([xml](Get-Content -Encoding UTF8 (Join-Path $repo 'Directory.Build.props'))).Project.PropertyGroup.Version
$name = "ZLM-Media-Downloader-$version-setup.exe"

if ($Final) {
    if ($OutDir) { throw '-Final always writes to artifacts\; do not combine it with -OutDir.' }
    $OutDir = Join-Path $repo 'artifacts'
    $problems = @()
    if (Test-Path -LiteralPath (Join-Path $OutDir $name)) {
        $problems += "$name already exists in $OutDir. A build never overwrites or deletes a final installer: raise <Version> in Directory.Build.props, or move the old file yourself."
    }
    $legalTool = Join-Path (Split-Path $repo -Parent) 'ZLM Software Security\tools\check-legal.py'
    if (-not (Test-Path -LiteralPath $legalTool)) { $problems += "check-legal.py not found at $legalTool (required for a final build)." }
    else {
        & python -I $legalTool (Join-Path $repo 'legal') --expect-languages en,ar --release
        if ($LASTEXITCODE -ne 0) { $problems += 'check-legal.py --release failed (see LEGAL FAIL above).' }
    }
    if ($problems) { foreach ($p in $problems) { Write-Host "REFUSED: $p" -ForegroundColor Red }; exit 1 }
    $publish = Join-Path $OutDir 'publish\win-x64'
}
else {
    if (-not $OutDir) { $OutDir = Join-Path ([IO.Path]::GetTempPath()) ('zlm-md-build\' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
    $OutDir = [IO.Path]::GetFullPath($OutDir).TrimEnd('\')
    foreach ($kept in 'artifacts', 'release') {
        $k = [IO.Path]::GetFullPath((Join-Path $repo $kept))
        if (($OutDir + '\').StartsWith($k + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "A test build never writes to $k (final installers). Use a scratch -OutDir." }
    }
    if (Test-Path -LiteralPath (Join-Path $OutDir $name)) { throw "$name already exists in $OutDir; use a new, empty -OutDir." }
    $publish = Join-Path $OutDir 'publish'
}

if (-not $Iscc) {
    $Iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $Iscc) { throw 'ISCC.exe (Inno Setup 6) not found; pass -Iscc <path>.' }
}

& dotnet publish (Join-Path $repo 'src\ZLM.MediaDownloader.App') -c Release -r win-x64 --self-contained -o $publish
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
# the .iss refuses again if the installer exists, before ISCC would delete it
& $Iscc "/DAppVersion=$version" "/DPublish=$publish" "/DOutDir=$OutDir" (Join-Path $repo 'installer\ZLM_Media_Downloader.iss')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Installer: $(Join-Path $OutDir $name)"
