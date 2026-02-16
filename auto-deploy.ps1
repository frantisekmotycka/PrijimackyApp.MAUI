# auto-deploy.ps1
# Wait for adb (uses wait-for-adb.ps1) and run start.bat automatically when available.
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root
$log = Join-Path $root "auto-deploy.log"
Add-Content $log "[auto-deploy] started at $(Get-Date -Format o)"

# Call wait-for-adb (will exit 0 on adb found)
& "$root\wait-for-adb.ps1"
$rc = $LASTEXITCODE
if ($rc -eq 0) {
    Add-Content $log "[auto-deploy] adb detected at $(Get-Date -Format o)"
    Add-Content $log "[auto-deploy] invoking start.bat"
    try {
        & "$root\start.bat" 2>&1 | Tee-Object -FilePath $log -Append
        Add-Content $log "[auto-deploy] start.bat finished at $(Get-Date -Format o) (exit $LASTEXITCODE)"
    }
    catch {
        Add-Content $log "[auto-deploy] ERROR running start.bat: $_"
    }
}
else {
    Add-Content $log "[auto-deploy] wait-for-adb timed out or failed (rc=$rc) at $(Get-Date -Format o)"
}
Add-Content $log "[auto-deploy] script ended at $(Get-Date -Format o)"
