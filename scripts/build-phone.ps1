#requires -Version 7
<#
Builds the Android app (TaskTracker.Phone) and puts the signed APK in phone-release\TaskTracker.apk, where the
server offers it at /app-update/apk/TaskTracker.apk.

Needs: Node 24 or later (the Capacitor CLI), JDK 21, the Android SDK (ANDROID_HOME, or Android Studio's default
%LOCALAPPDATA%\Android\Sdk), TaskTracker.Phone\android\keystore.properties and the keystore password in
TASKTRACKER_KEYSTORE_PASSWORD. The screens talk to https://<CUSTOM_HOST from .env>, the same address the Docker
build packs the over-the-air screens for; -ApiBase picks another.
#>
param([string]$ApiBase)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path $PSScriptRoot
$web = Join-Path $root 'TaskTracker.Web'
$phone = Join-Path $root 'TaskTracker.Phone'
$android = Join-Path $phone 'android'

# Checked before anything is built, so a missing piece doesn't show up minutes in.
$node = [version]((node --version).TrimStart('v'))
if ($node.Major -lt 24) { throw "The Capacitor CLI needs Node 24 or later; this is Node $node." }
if (-not (Test-Path (Join-Path $android 'keystore.properties'))) {
    throw 'TaskTracker.Phone\android\keystore.properties is missing: see "The phone app" in README.md to make the keystore.'
}
if (-not $env:TASKTRACKER_KEYSTORE_PASSWORD) { throw 'Set TASKTRACKER_KEYSTORE_PASSWORD to the keystore password first.' }
if (-not $env:ANDROID_HOME) {
    $sdk = Join-Path $env:LOCALAPPDATA 'Android\Sdk'
    if (-not (Test-Path $sdk)) { throw 'No Android SDK: install Android Studio, or set ANDROID_HOME.' }
    $env:ANDROID_HOME = $sdk
}

if (-not $ApiBase) {
    $hostLine = Get-Content (Join-Path $root '.env') -ErrorAction SilentlyContinue | Where-Object { $_ -match '^CUSTOM_HOST=(.+)$' } | Select-Object -First 1
    if (-not $hostLine) { throw 'No CUSTOM_HOST in .env: pass -ApiBase https://your.server instead.' }
    $ApiBase = 'https://' + ($hostLine -replace '^CUSTOM_HOST=', '').Trim()
}

# 1. The screens, into TaskTracker.Phone\www.
Push-Location $web
try {
    $env:VITE_API_BASE = $ApiBase
    npm run build:phone
} finally {
    Remove-Item Env:VITE_API_BASE -ErrorAction SilentlyContinue
    Pop-Location
}

# 2. Into the Android project, with its plugins.
Push-Location $phone
try {
    if (-not (Test-Path 'node_modules')) { npm ci }
    npx cap sync android
} finally {
    Pop-Location
}

# 3. The signed release APK.
Push-Location $android
try {
    .\gradlew.bat assembleRelease
} finally {
    Pop-Location
}

# 4. Checked, then where the server serves it.
$apk = Join-Path $android 'app\build\outputs\apk\release\app-release.apk'
$buildTools = Get-ChildItem (Join-Path $env:ANDROID_HOME 'build-tools') -Directory | Sort-Object { [version]$_.Name } | Select-Object -Last 1
& (Join-Path $buildTools.FullName 'apksigner.bat') verify $apk
$release = Join-Path $root 'phone-release'
Copy-Item $apk (Join-Path $release 'TaskTracker.apk') -Force

# 5. Done.
"Built $(Join-Path $release 'TaskTracker.apk') (screens talk to $ApiBase)."
