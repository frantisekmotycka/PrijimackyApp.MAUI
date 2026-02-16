# wait-for-adb.ps1
# Poll for adb/platform-tools presence and exit with code 0 when found.
$interval = 15
$maxLoops = 240   # 240 * 15s = 3600s = 60 minutes
Write-Output "Waiting for adb (poll every ${interval}s, timeout ${([math]::Round($maxLoops*$interval/60,1))} min)..."
for ($i=0; $i -lt $maxLoops; $i++) {
    if (Get-Command adb -ErrorAction SilentlyContinue) {
        Write-Output "ADB_FOUND"
        exit 0
    }

    $adbPath = Join-Path $env:LOCALAPPDATA "Android\Sdk\platform-tools\adb.exe"
    if (Test-Path $adbPath) {
        Write-Output "ADB_FOUND"
        exit 0
    }

    Start-Sleep -Seconds $interval
    Write-Output ("retry #{0}..." -f ($i+1))
}
Write-Output "TIMEOUT"
exit 2
