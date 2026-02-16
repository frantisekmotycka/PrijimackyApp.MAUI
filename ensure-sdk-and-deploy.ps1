# ensure-sdk-and-deploy.ps1
# Ensures Android SDK platform-tools + common platforms are installed, then runs start.bat
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$SdkRoot = "$env:LOCALAPPDATA\Android\Sdk"
Write-Host "SDK root: $SdkRoot"

function Has-ADB {
    return (Get-Command adb -ErrorAction SilentlyContinue) -or (Test-Path (Join-Path $SdkRoot 'platform-tools\adb.exe'))
}

if (Test-Path $SdkRoot) {
    Write-Host "SDK root exists; contents:"; Get-ChildItem $SdkRoot -Directory | ForEach-Object { Write-Host " - $($_.Name)" }
} else {
    Write-Host "SDK root not found at $SdkRoot"
}

if (Has-ADB) {
    Write-Host "adb already available"
} else {
    # locate sdkmanager
    $sdkmanager = $null
    $cmd = Get-Command sdkmanager -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue
    if ($cmd) { $sdkmanager = $cmd }
    $c1 = Join-Path $SdkRoot "cmdline-tools\latest\bin\sdkmanager.bat"
    $c2 = Join-Path $SdkRoot "cmdline-tools\bin\sdkmanager.bat"
    if (-not $sdkmanager) {
        if (Test-Path $c1) { $sdkmanager = $c1 }
        elseif (Test-Path $c2) { $sdkmanager = $c2 }
    }

    if ($sdkmanager) {
        Write-Host "Found sdkmanager: $sdkmanager — installing platform-tools + platforms"
        $env:ANDROID_SDK_ROOT = $SdkRoot
        & "$sdkmanager" --list || Write-Host "(sdkmanager --list failed or printed warnings)"
        & "$sdkmanager" "platform-tools" "platforms;android-33" "build-tools;33.0.0"
        Write-Host "Accepting licenses (if any)..."
        cmd /c "echo y | `"$sdkmanager`" --licenses" | Out-Null
    }
    else {
        Write-Host "sdkmanager not found — installing platform-tools via winget"
        winget install --id Google.AndroidPlatformTools -e --silent
    }
}

# re-check adb
if (-not (Test-Path (Join-Path $SdkRoot 'platform-tools\adb.exe'))) {
    Write-Error "adb still not found in $SdkRoot\platform-tools — aborting"
    exit 1
}

# add platform-tools to current PATH
$env:PATH = (Join-Path $SdkRoot 'platform-tools') + ";" + $env:PATH
Write-Host "adb version:"; adb version
Write-Host "adb devices:"; adb start-server; adb devices

# run start.bat to build & deploy
Write-Host "Running start.bat (build + deploy)..."
& "$root\start.bat"
$exit = $LASTEXITCODE
Write-Host "start.bat exit code: $exit"
exit $exit
