# YuheiAI — build self-contained binaries for Windows, Linux and macOS.
# Usage: ./scripts/build.ps1 [-Target all|windows|linux|macos]
param(
    [ValidateSet('all', 'windows', 'linux', 'macos')]
    [string]$Target = 'all'
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Proj = Join-Path $Root 'src/YuheiAI/YuheiAI.csproj'

function Publish-Rid([string]$rid) {
    Write-Host "==> publishing $rid"
    dotnet publish $Proj `
        -c Release `
        -r $rid `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=embedded `
        -o (Join-Path $Root "dist/$rid")
    if ($LASTEXITCODE -ne 0) { throw "publish failed for $rid" }
}

switch ($Target) {
    'windows' { Publish-Rid 'win-x64' }
    'linux'   { Publish-Rid 'linux-x64'; Publish-Rid 'linux-arm64' }
    'macos'   { Publish-Rid 'osx-x64';   Publish-Rid 'osx-arm64' }
    'all'     {
        Publish-Rid 'win-x64'
        Publish-Rid 'linux-x64'
        Publish-Rid 'linux-arm64'
        Publish-Rid 'osx-x64'
        Publish-Rid 'osx-arm64'
    }
}

Write-Host ""
Write-Host "Done. Binaries are in $Root/dist/<rid>/"
