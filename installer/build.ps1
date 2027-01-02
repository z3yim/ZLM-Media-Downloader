<#
ZLM Media Downloader: publish (Release, self-contained), check of the build, then the setup (Inno Setup 7, native x64) in the
unified ZLM setup system, which lives in the private ZLM Software Security folder beside this one.

  Test build (default):  powershell -NoProfile -File installer\build.ps1 [-OutDir <folder>]
      Everything (publish + setup.exe) goes to -OutDir, default %TEMP%\zlm-md-build\<time>.
      A test build never writes to artifacts\ or release\. -Version <x.y.z> makes another version, for tests of an update.

  Final build:           powershell -NoProfile -File installer\build.ps1 -Final
      Writes artifacts\ZLM-Media-Downloader-<version>-setup.exe. Before anything is built it refuses (and deletes
      nothing) when that installer already exists, and runs check-legal.py --release (ZLM-LEGAL-1 release gate:
      legal\COMPONENTS.json must exist and every component's distribution right must be settled).
#>
param([switch]$Final, [string]$OutDir, [string]$Version, [string]$Iscc = "$env:ProgramFiles\Inno Setup 7\ISCC.exe", [string]$System)
$ErrorActionPreference = 'Stop'

$repo = Split-Path $PSScriptRoot -Parent
if (-not $System) { $System = Join-Path (Split-Path $repo -Parent) 'ZLM Software Security' }
if ($Final -and $Version) { throw '-Final builds the version in Directory.Build.props.' }
if (-not $Version) { $Version = ([xml](Get-Content -Encoding UTF8 (Join-Path $repo 'Directory.Build.props'))).Project.PropertyGroup.Version }
$name = "ZLM-Media-Downloader-$Version-setup.exe"

if ($Final) {
    if ($OutDir) { throw '-Final always writes to artifacts\; do not combine it with -OutDir.' }
    $OutDir = Join-Path $repo 'artifacts'
    $problems = @()
    if (Test-Path -LiteralPath (Join-Path $OutDir $name)) {
        $problems += "$name already exists in $OutDir. A build never overwrites or deletes a final installer: raise <Version> in Directory.Build.props, or move the old file yourself."
    }
    $legalTool = Join-Path $system 'tools\check-legal.py'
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

if (-not (Test-Path -LiteralPath $Iscc)) { throw "ISCC.exe (Inno Setup 7) not found at $Iscc; pass -Iscc <path>." }
function Step([string]$What, [scriptblock]$Do) { & $Do; if ($LASTEXITCODE -ne 0) { Write-Host "STOPPED: $What" -ForegroundColor Red; exit $LASTEXITCODE } }

Step 'publish' { & dotnet publish (Join-Path $repo 'src\ZLM.MediaDownloader.App') -c Release -r win-x64 --self-contained -o $publish "-p:Version=$Version" }
# what the check and the setup need to know of this build, beside the build
$check = Join-Path $OutDir 'packaged-check.json'
$source = $repo.Replace('\', '/')
@{ name = 'ZLM Media Downloader'; package = $publish.Replace('\', '/'); exe = 'ZLMMediaDownloader.exe'; out = (Join-Path $OutDir 'packaged-check').Replace('\', '/')
   files = @(@{ from = "$source/legal"; to = 'legal' }, @{ from = "$source/LICENSE"; to = 'LICENSE' }, @{ from = "$source/THIRD-PARTY-NOTICES.txt"; to = 'THIRD-PARTY-NOTICES.txt' })
   setup_only = @{ 'zlm.ico' = 'installed as zlm-pocket.ico: the icon of the shortcuts, in a file of its own so that Windows shows a new one' }
   self_test = @('--build-self-test', '{report}'); timeout = 180
   installed_exe = '%LOCALAPPDATA%\Programs\ZLM Media Downloader\ZLMMediaDownloader.exe' } | ConvertTo-Json -Depth 5 | Set-Content -Encoding ASCII $check
Step 'the check of the build' { & python -I (Join-Path $system 'tools\zlm-packaged-check.py') check $check }
$stage = Join-Path $OutDir 'stage'
if (Test-Path -LiteralPath $stage) { $stage += '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') }
Step 'the stage folder' { & python -I (Join-Path $system 'installer-system\stage.py') (Join-Path $PSScriptRoot 'zlm-setup.json') $stage --set "version=$Version" --set "files=$publish" }
Step 'Inno Setup' { & $Iscc /Qp "/DZlmStage=$stage" "/DZlmSystem=$(Join-Path $system 'installer-system')" "/DZlmOut=$OutDir" (Join-Path $PSScriptRoot 'ZLM_Media_Downloader.iss') }
Step 'the check of the setup' { & python -I (Join-Path $system 'tools\zlm-packaged-check.py') setup $check (Join-Path $OutDir $name) }
Step 'the gate of the engines' { & python -I (Join-Path $system 'tools\zlm-engines-check.py') setup 'ZLM Media Downloader' (Join-Path $OutDir $name) }
Write-Host "Installer: $(Join-Path $OutDir $name)"
