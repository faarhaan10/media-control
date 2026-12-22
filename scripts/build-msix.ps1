param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [switch]$SkipPublish,
    [switch]$NoRestore
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$stageDir = Join-Path $root "msix-stage"
$distDir = Join-Path $root "dist"
$manifestSrc = Join-Path $root "Packaging\Package.appxmanifest"
$assetsSrc = Join-Path $root "Assets"
$outputMsix = Join-Path $distDir "MediaControll_$Runtime.msix"

if (-not (Test-Path $manifestSrc)) {
    throw "Missing manifest at $manifestSrc"
}

if (-not $SkipPublish) {
    if (Test-Path $stageDir) {
        Remove-Item -Path $stageDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

    Write-Output "Publishing self-contained $Runtime ($Configuration)..."
    $publishArgs = @(
        "publish",
        (Join-Path $root "MediaControll.csproj"),
        "-c", $Configuration,
        "-r", $Runtime,
        "--self-contained", "true",
        "-o", $stageDir
    )
    if ($NoRestore) {
        $publishArgs += "--no-restore"
    }
    dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }
}

Write-Output "Copying manifest and Store assets to staging folder..."
Copy-Item -Path $manifestSrc -Destination (Join-Path $stageDir "AppxManifest.xml") -Force

$stageAssets = Join-Path $stageDir "Assets"
if (-not (Test-Path $stageAssets)) {
    New-Item -ItemType Directory -Path $stageAssets -Force | Out-Null
}
Copy-Item -Path (Join-Path $assetsSrc "*.png") -Destination $stageAssets -Force

# Locate makeappx.exe from PATH or Windows Kits
$makeAppx = $null
$cmd = Get-Command makeappx.exe -ErrorAction SilentlyContinue
if ($cmd) {
    $makeAppx = $cmd.Source
} else {
    $candidates = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending
    if ($candidates) {
        $makeAppx = $candidates[0].FullName
    }
}

if (-not $makeAppx) {
    Write-Warning "makeappx.exe was not found on this machine."
    Write-Output ""
    Write-Output "Staging folder is ready at: $stageDir"
    Write-Output "Install the Windows SDK to pack the MSIX:"
    Write-Output "  winget install --id Microsoft.WindowsSDK.10.0.26100 -e"
    Write-Output "Then re-run:"
    Write-Output "  .\scripts\build-msix.ps1 -SkipPublish"
    exit 1
}

if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir -Force | Out-Null
}

Write-Output "Packing MSIX using $makeAppx ..."
& $makeAppx pack /d $stageDir /p $outputMsix /o
if ($LASTEXITCODE -ne 0) {
    throw "makeappx pack failed with exit code $LASTEXITCODE"
}

Write-Output "MSIX package created: $outputMsix"
Write-Output "Note: Replace Identity Name and Publisher in Packaging\Package.appxmanifest with your exact Partner Center values before Store upload."
