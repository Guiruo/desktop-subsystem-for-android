# Smoke test: start setup.exe and prove the bootstrapper application connects
# to the Burn engine and stays alive showing its window. A BA that dies before
# connecting the pipe makes Burn log 0x80070080 and exit with no window at
# all, which is exactly the failure this guards against.
param([Parameter(Mandatory = $true)][string]$SetupPath)

$ErrorActionPreference = 'Stop'
$setup = (Resolve-Path -LiteralPath $SetupPath).Path
$crashLog = Join-Path $env:TEMP 'PixelSetup-crash.log'
Remove-Item -LiteralPath $crashLog -Force -ErrorAction SilentlyContinue
$started = Get-Date

function Show-Diagnostics {
    Write-Host '----- PixelSetup crash log -----'
    if (Test-Path -LiteralPath $crashLog) { Get-Content -LiteralPath $crashLog }
    else { Write-Host '(no crash log: the BA process never reached managed code)' }
    Write-Host '----- Burn log -----'
    $log = Get-ChildItem -LiteralPath $env:TEMP -Filter '*.log' -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -ge $started.AddSeconds(-5) } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($log) { Write-Host $log.FullName; Get-Content -LiteralPath $log.FullName }
    else { Write-Host '(no Burn log found)' }
    Write-Host '----- Application event log -----'
    Get-WinEvent -LogName Application -MaxEvents 30 -ErrorAction SilentlyContinue |
        Where-Object { $_.TimeCreated -ge $started.AddSeconds(-5) } |
        ForEach-Object { "EVENT $($_.Id) $($_.ProviderName)"; $_.Message }
}

$proc = Start-Process -FilePath $setup -PassThru
$deadline = (Get-Date).AddSeconds(60)
$baSeen = $false
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 2
    $ba = Get-Process -Name 'PixelSetup' -ErrorAction SilentlyContinue
    if ($ba) { $baSeen = $true }
    if ($proc.HasExited) { break }
    if ($baSeen -and ((Get-Date) - $started).TotalSeconds -ge 20) { break }
}

$ba = Get-Process -Name 'PixelSetup' -ErrorAction SilentlyContinue
$logText = ''
$log = Get-ChildItem -LiteralPath $env:TEMP -Filter '*.log' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge $started.AddSeconds(-5) -and $_.FullName -ne $crashLog } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($log) { $logText = Get-Content -Raw -LiteralPath $log.FullName }

try {
    if ($proc.HasExited) {
        Show-Diagnostics
        throw "setup.exe exited early with code $($proc.ExitCode); the BA never showed a window"
    }
    if (-not $ba) {
        Show-Diagnostics
        throw 'setup.exe is running but no PixelSetup BA process exists'
    }
    if ($logText -match '0x80070080') {
        Show-Diagnostics
        throw 'Burn log contains 0x80070080: BA failed to connect to the pipe'
    }
    Write-Host "SMOKE OK: setup.exe pid $($proc.Id), PixelSetup pid $($ba.Id), BA alive and connected"
    if ($log) { Write-Host "Burn log: $($log.FullName)" }
}
finally {
    Get-Process -Name 'PixelSetup' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue }
}
