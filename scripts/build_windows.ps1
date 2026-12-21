param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$project = Join-Path $root "src\WindowsSender\SoundBridgeSender.csproj"
$publish = Join-Path $root "build\windows-publish"
$package = Join-Path $root "build\windows-package"
$dist = Join-Path $root "dist"
$zip = Join-Path $dist "SoundBridge-Windows-Sender-1.5-win-x64.zip"

New-Item -ItemType Directory -Force -Path $publish, $package, $dist | Out-Null

dotnet publish $project `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    -p:DebugType=None `
    -p:ContinuousIntegrationBuild=true `
    -o $publish

Copy-Item -LiteralPath (Join-Path $publish "SoundBridgeSender.exe") -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $root "packaging\windows\README-Windows.txt") -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $root "packaging\windows\THIRD-PARTY-NOTICES.txt") -Destination $package -Force

$files = Get-ChildItem -LiteralPath $package -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | Sort-Object Name
$lines = foreach ($file in $files) {
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($file.Name)"
}
Set-Content -LiteralPath (Join-Path $package "SHA256SUMS.txt") -Value $lines -Encoding ASCII

Compress-Archive -Path (Join-Path $package "*") -DestinationPath $zip -CompressionLevel Optimal -Force
Write-Host "Created $zip"
