# monitor-adb.ps1
# Polls for adb every 15s and runs start.bat when adb becomes available
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root
Write-Output "[monitor] started in $(Get-Location)"
$i = 0
$max = 3600   # ~15 hours of polling (3600 * 15s)
while ($i -lt $max) {
    if (Get-Command adb -ErrorAction SilentlyContinue) {
        Write-Output "[monitor] adb found -> launching start.bat"
        & "$PWD\start.bat"
        break
    }
    else {
        Write-Output ("[monitor] adb not found, retrying in 15s (elapsed {0}s)" -f ($i*15))
        Start-Sleep -Seconds 15
    }
    $i += 1
}
Write-Output "[monitor] finished"