# PowerShell script to run Android emulator and install app

# Set environment variables
$env:ANDROID_HOME = "C:\android-sdk"
$env:JAVA_HOME = "C:\jdk"

Write-Host "Spouštím Android emulátor..." -ForegroundColor Green

# Start emulator in background
$emulatorProcess = Start-Process -FilePath "C:\android-sdk\emulator\emulator.exe" `
    -ArgumentList "-avd", "PrijimackyApp_Emulator", "-no-snapshot-load" `
    -PassThru -WindowStyle Normal

Write-Host "Čekám na spuštění emulátoru (může to trvat 30-60 sekund)..." -ForegroundColor Yellow

# Wait for emulator to start
$timeout = 120
$elapsed = 0
$deviceFound = $false

while ($elapsed -lt $timeout -and -not $deviceFound) {
    Start-Sleep -Seconds 5
    $elapsed += 5

    $devices = & "C:\android-sdk\platform-tools\adb.exe" devices
    if ($devices -match "emulator-\d+\s+device") {
        $deviceFound = $true
        Write-Host "Emulátor je připraven!" -ForegroundColor Green
    } else {
        Write-Host "Stále čekám... ($elapsed/$timeout sekund)" -ForegroundColor Yellow
    }
}

if (-not $deviceFound) {
    Write-Host "Emulátor se nepodařilo spustit v časovém limitu." -ForegroundColor Red
    exit 1
}

# Wait for emulator to fully boot
Write-Host "Čekám na úplné spuštění systému..." -ForegroundColor Yellow

# Wait for boot to complete
$bootComplete = $false
$bootTimeout = 120
$bootElapsed = 0

while ($bootElapsed -lt $bootTimeout -and -not $bootComplete) {
    Start-Sleep -Seconds 5
    $bootElapsed += 5

    $bootStatus = & "C:\android-sdk\platform-tools\adb.exe" shell getprop sys.boot_completed 2>$null
    if ($bootStatus -match "1") {
        $bootComplete = $true
        Write-Host "Systém je úplně nabootovaný!" -ForegroundColor Green
    } else {
        Write-Host "Čekám na boot... ($bootElapsed/$bootTimeout sekund)" -ForegroundColor Yellow
    }
}

if (-not $bootComplete) {
    Write-Host "Systém se nepodařilo nabootovat v časovém limitu. Pokračuji stejně..." -ForegroundColor Yellow
}

# Wait extra time for all services to start
Start-Sleep -Seconds 10

# Install APK
Write-Host "Instaluji aplikaci..." -ForegroundColor Green
$apkPath = "c:\Projects\prijimacky maui - claude\PrijimackyApp.MAUI\PrijimackyApp\bin\Debug\net9.0-android\com.companyname.prijimackyapp-Signed.apk"

& "C:\android-sdk\platform-tools\adb.exe" install -r $apkPath

if ($LASTEXITCODE -eq 0) {
    Write-Host "Aplikace byla úspěšně nainstalována!" -ForegroundColor Green
    Write-Host "Spouštím aplikaci..." -ForegroundColor Green

    # Launch the app using monkey (more reliable)
    Write-Host "Spouštím aplikaci pomocí monkey..." -ForegroundColor Green
    & "C:\android-sdk\platform-tools\adb.exe" shell monkey -p com.companyname.prijimackyapp -c android.intent.category.LAUNCHER 1 | Out-Null

    Write-Host "`nAplikace byla spuštěna v emulátoru!" -ForegroundColor Green
    Write-Host "Zkontrolujte okno emulátoru - aplikace by měla být viditelná." -ForegroundColor Cyan
} else {
    Write-Host "Instalace aplikace selhala." -ForegroundColor Red
    exit 1
}

Write-Host "`nPro zastavení emulátoru zavřete jeho okno nebo použijte: adb emu kill" -ForegroundColor Cyan
