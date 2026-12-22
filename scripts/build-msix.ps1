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
$arch = if ($Runtime -match "arm64") { "arm64" } else { "x64" }
$outputMsix = Join-Path $distDir "MediaControl2027_1.0.0.0_$arch.msix"

if (-not (Test-Path $manifestSrc)) {
    throw "Missing manifest at $manifestSrc"
}

if (-not $SkipPublish) {
    if (Test-Path $stageDir) {
        Remove-Item -Path $stageDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

    Write-Output "Publishing self-contained $Runtime ($Configuration, no debug symbols)..."
    $publishArgs = @(
        "publish",
        (Join-Path $root "MediaControll.csproj"),
        "-c", $Configuration,
        "-r", $Runtime,
        "--self-contained", "true",
        "-p:DebugType=none",
        "-p:DebugSymbols=false",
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

# Remove any leftover .pdb files in stage
Get-ChildItem -Path $stageDir -Filter "*.pdb" -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force

Write-Output "Copying manifest and Store assets to staging folder..."
Copy-Item -Path $manifestSrc -Destination (Join-Path $stageDir "AppxManifest.xml") -Force

$stageAssets = Join-Path $stageDir "Assets"
if (-not (Test-Path $stageAssets)) {
    New-Item -ItemType Directory -Path $stageAssets -Force | Out-Null
}
Copy-Item -Path (Join-Path $assetsSrc "*.png") -Destination $stageAssets -Force

function Find-SdkTool {
    param([string]$ToolName)
    $cmd = Get-Command $ToolName -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\$ToolName" -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending
    if ($candidates) { return $candidates[0].FullName }
    return $null
}

$makeAppx = Find-SdkTool -ToolName "makeappx.exe"
$makePri = Find-SdkTool -ToolName "makepri.exe"

if (-not $makeAppx) {
    Write-Warning "makeappx.exe was not found on this machine."
    Write-Output "Install the Windows SDK: winget install --id Microsoft.WindowsSDK.10.0.26100 -e"
    exit 1
}

if (-not $makePri) {
    Write-Warning "makepri.exe was not found on this machine."
    exit 1
}

# Generate resources.pri so Windows resolves scaled/targetsize Store PNG assets cleanly.
$priConfig = Join-Path $stageDir "priconfig.xml"
$priOutput = Join-Path $stageDir "resources.pri"
if (Test-Path $priOutput) { Remove-Item -Path $priOutput -Force }

Write-Output "Generating single merged resources.pri using $makePri ..."
& $makePri createconfig /cf $priConfig /dq en-US /o
if ($LASTEXITCODE -ne 0) {
    throw "makepri createconfig failed with exit code $LASTEXITCODE"
}

# Remove autoResourcePackage split rules so all scale/targetsize/language resources
# merge into a single resources.pri (required for single-.msix Store uploads).
[xml]$priXml = Get-Content -Path $priConfig
$packagingNode = $priXml.SelectSingleNode("//packaging")
if ($packagingNode -ne $null) {
    $packagingNode.ParentNode.RemoveChild($packagingNode) | Out-Null
    $priXml.Save($priConfig)
}

& $makePri new /pr $stageDir /cf $priConfig /mn (Join-Path $stageDir "AppxManifest.xml") /of $priOutput /o
$priExit = $LASTEXITCODE
if (Test-Path $priConfig) { Remove-Item -Path $priConfig -Force }
if ($priExit -ne 0) {
    throw "makepri new failed with exit code $priExit"
}

if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir -Force | Out-Null
}

Write-Output "Packing MSIX using $makeAppx ..."
& $makeAppx pack /d $stageDir /p $outputMsix /o
if ($LASTEXITCODE -ne 0) {
    throw "makeappx pack failed with exit code $LASTEXITCODE"
}

Write-Output "Store-ready MSIX package created: $outputMsix"
