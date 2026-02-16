@echo off
setlocal enabledelayedexpansion

REM start.bat - spustí run-emulator.ps1, počká na adb/emulator boot,
REM postaví Android debug build a nainstaluje APK do emulátoru.

set ROOT=%~dp0

REM Hledej Android SDK v typických umístěních
echo Searching for Android SDK...
set "SDK_PATH="
set "JDK_PATH="

REM Kontrola vlastní cesty C:\android-sdk
if exist "C:\android-sdk\platform-tools\adb.exe" (
  set "SDK_PATH=C:\android-sdk"
  echo Found SDK in C:\android-sdk: !SDK_PATH!
  goto have_sdk
)

REM Kontrola ANDROID_SDK_ROOT (pokud je již nastaven)
if not "!ANDROID_SDK_ROOT!"=="" (
  if exist "!ANDROID_SDK_ROOT!\platform-tools\adb.exe" (
    set "SDK_PATH=!ANDROID_SDK_ROOT!"
    echo Found ANDROID_SDK_ROOT: !SDK_PATH!
    goto have_sdk
  )
)

REM Kontrola AppData\Local\Android\Sdk
if exist "%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe" (
  set "SDK_PATH=%LOCALAPPDATA%\Android\Sdk"
  echo Found SDK in LocalAppData: !SDK_PATH!
  goto have_sdk
)

REM Kontrola Program Files\Android\Sdk
if exist "C:\Program Files\Android\Sdk\platform-tools\adb.exe" (
  set "SDK_PATH=C:\Program Files\Android\Sdk"
  echo Found SDK in Program Files: !SDK_PATH!
  goto have_sdk
)

REM Kontrola adb v PATH
where adb >nul 2>&1
if errorlevel 1 (
  echo ERROR: Android SDK not found. Install Android SDK Tools or set ANDROID_SDK_ROOT.
  echo Typical locations:
  echo   - C:\android-sdk
  echo   - %%LOCALAPPDATA%%\Android\Sdk
  echo   - C:\Program Files\Android\Sdk
  pause
  exit /b 1
)

:have_sdk
if not "!SDK_PATH!"=="" (
  set "PATH=!SDK_PATH!\platform-tools;!PATH!"
  set "ANDROID_SDK_ROOT=!SDK_PATH!"
  set "ANDROID_HOME=!SDK_PATH!"
)

REM Nastav JDK cestu
if exist "C:\jdk\bin\java.exe" (
  set "JDK_PATH=C:\jdk"
  set "JAVA_HOME=C:\jdk"
  echo Found JDK in C:\jdk
)

echo Checking for adb availability...
where adb >nul 2>&1
if errorlevel 1 (
  echo ERROR: adb still not found after SDK search.
  pause
  exit /b 1
)

echo Checking for connected Android device/emulator (adb devices)...
set "EMULATOR_CONNECTED=0"
set "DEVICE_ID="
for /f "skip=1 tokens=1,2" %%a in ('adb devices') do (
  if "%%b"=="device" (
    set "EMULATOR_CONNECTED=1"
    set "DEVICE_ID=%%a"
    goto :aftercheck
  )
)

:aftercheck
if "%EMULATOR_CONNECTED%"=="1" (
  echo Found device: %DEVICE_ID%
  echo Skipping emulator start and proceeding to build+deploy.
  goto build
)

echo No running emulator/device detected. Starting emulator (run-emulator.ps1)...
powershell -ExecutionPolicy Bypass -NoProfile -File "%ROOT%run-emulator.ps1" > nul 2>&1

echo Waiting for device to appear (adb wait-for-device)...
adb wait-for-device

set BOOT=0
set /a i=0
:waitboot
set BOOT=
for /f "usebackq tokens=*" %%s in (`adb shell getprop sys.boot_completed 2^>nul`) do set BOOT=%%s
if "%BOOT%"=="1" goto afterboot
set /a i+=1
if %i% GEQ 180 (
  echo WARNING: emulator did not report boot completed after %i% seconds.
  goto build
)
timeout /t 1 >nul
goto waitboot

:afterboot
echo Emulator boot completed.

:build
echo Building Android app (Release)...
dotnet build "%ROOT%PrijimackyApp\PrijimackyApp.csproj" -f net9.0-android -c Release -p:AndroidSdkDirectory="!SDK_PATH!" -p:JavaSdkDirectory="!JDK_PATH!"
if errorlevel 1 (
  echo ERROR: dotnet build failed. Check Android SDK/NDK and build output.
  pause
  exit /b 1
)

echo Searching for APK in build outputs...
set "APK="
for /R "%ROOT%PrijimackyApp\bin\Debug\net9.0-android\" %%f in (*.apk) do (
  set "APK=%%f"
  goto :foundapk
)
for /R "%ROOT%PrijimackyApp\bin\Release\net9.0-android\" %%f in (*.apk) do (
  set "APK=%%f"
  goto :foundapk
)

:foundapk
if "%APK%"=="" (
  echo No APK found in typical output folders.
  echo If the build created an .aab (bundle) you must deploy via Visual Studio or use bundletool to create an APK.
  pause
  exit /b 1
)

echo Found APK: %APK%
echo Installing APK on emulator...
adb install -r "%APK%"
if errorlevel 1 (
  echo ERROR: adb install failed.
  pause
  exit /b 1
)

echo Install succeeded.
pause
endlocal
exit /b 0
