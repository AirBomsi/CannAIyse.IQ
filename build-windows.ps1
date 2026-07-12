# Release-Installer Build & Package Script für Windows (Velopack)
# CannAlyse.io v0.2.0 – self-contained win-x64
# Voraussetzung: dotnet tool install -g vpk
#
# Icon:
#   Assets/icon.svg          → Transparent (Standard)
#   Assets/icon.ico          → Bevorzugt, falls vorhanden
#
# Ausführung: .\build-windows.ps1

param(
    [string]$Version = "0.2.1"
)

$ErrorActionPreference = "Stop"

Write-Host "=== CannAlyse.io Release-Installer v$Version (Velopack) ===" -ForegroundColor Green

if (-not (Test-Path "Assets/icon.svg")) {
    Write-Host "FEHLER: Assets/icon.svg nicht gefunden!" -ForegroundColor Red
    exit 1
}

$iconArg = "Assets/icon.svg"
if (Test-Path "Assets/icon.ico") {
    $iconArg = "Assets/icon.ico"
    Write-Host "Icon: Assets/icon.ico" -ForegroundColor Green
} else {
    Write-Host "Icon: Assets/icon.svg (Tipp: icon.ico für bessere Installer-Darstellung)" -ForegroundColor Yellow
}

Write-Host "Publish: Release, win-x64, self-contained..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:Version=$Version `
    -o ./publish-win

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Velopack pack v$Version..." -ForegroundColor Cyan
vpk pack `
    --packId CannAlyse.Client `
    --packVersion $Version `
    --packTitle "CannAlyse.io" `
    --packAuthors "CannAlyse.io" `
    --releaseNotes ./RELEASE_NOTES.md `
    --packDir ./publish-win `
    --mainExe CannAlyse.Client.exe `
    --icon $iconArg `
    --outputDir ./releases

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$setupName = "CannAlyse.Client-win-Setup.exe"
$portableName = "CannAlyse.Client-win-Portable.zip"
Write-Host ""
Write-Host "Fertig! Artefakte in ./releases:" -ForegroundColor Green
Write-Host "  - $setupName (Velopack Setup)" -ForegroundColor White
Write-Host "  - $portableName (Portable)" -ForegroundColor White
Write-Host "  - CannAlyse.Client-$Version-full.nupkg" -ForegroundColor White
Write-Host "Release Notes: RELEASE_NOTES.md" -ForegroundColor White
Write-Host ""
Write-Host "Nach Installation:" -ForegroundColor Cyan
Write-Host "  1. App starten"
Write-Host "  2. Optional Ollama: https://ollama.com → ollama pull qwen2.5-vl:7b"
Write-Host "  3. Einstellungen → Ollama testen"
Write-Host ""
Write-Host "Hinweis: Ollama ist NICHT im Installer enthalten (privacy-first, low-cost)." -ForegroundColor DarkGray