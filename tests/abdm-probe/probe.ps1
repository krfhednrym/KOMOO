# CI probe: can the unmodified AB Download Manager (Apache-2.0) be driven by KOMOO?
# Portable data goes to a chosen folder, it runs in the background, and its local API starts a download.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$work = Join-Path $env:RUNNER_TEMP 'abdm'
New-Item -ItemType Directory -Force "$work/dl", "$work/app", "$work/data", "$work/out", "$work/www" | Out-Null

gh release view v1.12.0 -R amir1376/ab-download-manager --json assets --jq '.assets[] | "\(.name) \(.size)"'
gh release download v1.12.0 -R amir1376/ab-download-manager --pattern '*windows_x64.zip' -D "$work/dl"
$zip = Get-ChildItem "$work/dl/*.zip" | Select-Object -First 1
Write-Host "ASSET $($zip.Name) $($zip.Length) sha256=$((Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant())"
Expand-Archive $zip -DestinationPath "$work/app"
$exe = Get-ChildItem "$work/app" -Recurse -Filter 'ABDownloadManager.exe' | Select-Object -First 1
if (-not $exe) { Get-ChildItem "$work/app" -Recurse -Filter '*.exe' | ForEach-Object FullName; throw 'no executable' }
Set-Content -LiteralPath (Join-Path $exe.DirectoryName '.portable') -Value "$work/data" -NoNewline

# Its API requires a local key for silent downloads: KOMOO seeds one in the app's own settings file.
$key = -join ((1..24) | ForEach-Object { 'abcdefghijklmnopqrstuvwxyz0123456789'[(Get-Random -Maximum 36)] })
New-Item -ItemType Directory -Force "$work/data/config" | Out-Null
@{ apiAuthKey = $key } | ConvertTo-Json | Set-Content -LiteralPath "$work/data/config/appSettings.json"

$bytes = [byte[]]::new(32MB); [Random]::new(7).NextBytes($bytes)
[IO.File]::WriteAllBytes("$work/www/file.bin", $bytes)
$rangeLog = Join-Path $work 'range-requests.log'
$rangeServerScript = Join-Path $PSScriptRoot 'range-server.ps1'
$pwsh = (Get-Command pwsh).Source
$serverArguments = "-NoProfile -File `"$rangeServerScript`" -FilePath `"$work/www/file.bin`" -LogPath `"$rangeLog`" -Port 8777 -DelayMilliseconds 25"
$server = Start-Process -FilePath $pwsh -ArgumentList $serverArguments -PassThru
$serverReady = $false
foreach ($i in 1..20) {
    try {
        if ((Invoke-RestMethod 'http://127.0.0.1:8777/health' -TimeoutSec 2) -eq 'ok') { $serverReady = $true; break }
    } catch { Start-Sleep -Milliseconds 500 }
}
if (-not $serverReady) { throw 'Range-capable local HTTP fixture did not start.' }

$app = Start-Process $exe.FullName -ArgumentList '--background' -PassThru
$queues = $null
foreach ($i in 1..60) {
    try { $queues = Invoke-RestMethod http://127.0.0.1:15151/queues -Method Get; break } catch { Start-Sleep 1 }
}
if ($null -eq $queues) { throw 'local API never answered' }
Write-Host 'PASS local API answers while running in the background'

$body = @{ downloadSource = @{ link = 'http://127.0.0.1:8777/file.bin' }; folder = "$work/out".Replace('\', '/'); name = 'file.bin'; startDownload = $true } | ConvertTo-Json -Depth 4
# Regression check for upstream issue #1489: browser-style cross-origin requests
# with a safelisted text/plain content type must not start a download without a key.
$unauthorizedRejected = $false
try {
    Invoke-WebRequest http://127.0.0.1:15151/start-headless-download -Method Post -ContentType 'text/plain' -Headers @{ Origin = 'https://untrusted.invalid' } -Body $body | Out-Null
} catch {
    $statusCode = 0
    if ($_.Exception.Response -and $_.Exception.Response.StatusCode) { $statusCode = [int]$_.Exception.Response.StatusCode }
    if ($statusCode -notin 401, 403) { throw }
    $unauthorizedRejected = $true
}
if (-not $unauthorizedRejected) { throw 'Unauthenticated browser-style request was accepted; refusing insecure ABDM build.' }
if (Test-Path "$work/out/file.bin") { throw 'Unauthenticated request created an output file.' }
Write-Host 'PASS unauthenticated cross-origin-style request rejected (upstream API-key enforcement)'

Invoke-RestMethod http://127.0.0.1:15151/start-headless-download -Method Post -ContentType 'application/json' -Headers @{ 'X-API-Key' = $key } -Body $body | Write-Host
$expected = (Get-FileHash "$work/www/file.bin").Hash
$done = $false
foreach ($i in 1..120) {
    if ((Test-Path "$work/out/file.bin") -and (Get-Item "$work/out/file.bin").Length -eq $bytes.Length) {
        try { $done = (Get-FileHash "$work/out/file.bin").Hash -eq $expected } catch {}
        if ($done) { break }
    }
    Start-Sleep 1
}
if (-not $done) {
    Write-Host '--- range requests ---'
    if (Test-Path $rangeLog) { Get-Content $rangeLog | ForEach-Object { Write-Host $_ } }
    Write-Host '--- portable data files ---'
    Get-ChildItem "$work/data" -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "$($_.FullName) $($_.Length)" }
    throw 'download did not complete with the HTTP Range-capable fixture'
}
$rangeRequests = @()
if (Test-Path $rangeLog) { $rangeRequests = @(Get-Content $rangeLog | Where-Object { $_ -like 'RANGE *' }) }
Write-Host "PASS downloaded file matches the source ($($rangeRequests.Count) HTTP byte-range requests)"
if ($rangeRequests.Count -lt 2) { throw 'The transfer completed but did not demonstrate segmented HTTP Range requests.' }
Get-ChildItem "$work/data" -Recurse -File | ForEach-Object { Write-Host "DATA $($_.FullName.Substring($work.Length))" }
$dataFiles = @(Get-ChildItem "$work/data" -Recurse -File)
if ($dataFiles.Count -eq 0) { throw 'portable data folder was not used' }
Write-Host "PASS portable data written to the chosen folder ($($dataFiles.Count) files)"
Get-CimInstance Win32_Process -Filter "name='ABDownloadManager.exe'" | ForEach-Object { Write-Host "MEMORY MB $([int]($_.WorkingSetSize/1MB))" }
Write-Host "INSTALLED MB $([int]((Get-ChildItem "$work/app" -Recurse -File | Measure-Object Length -Sum).Sum/1MB))"
$cliExe = Get-ChildItem "$work/app" -Recurse -Filter 'ABDownloadManagerCli.exe' | Select-Object -First 1
if (-not $cliExe) { throw 'ABDownloadManagerCli.exe is missing from the portable package.' }
Write-Host 'PASS portable package includes the supported CLI/IPC client'
# Separate deliberately slow source for live CLI progress; keep checksum fixture fast.
$cliServerScript = Join-Path $PSScriptRoot 'range-server.ps1'
$cliServerArguments = "-NoProfile -File `"$cliServerScript`" -FilePath `"$work/www/file.bin`" -LogPath `"$work/cli-range-requests.log`" -Port 8778 -DelayMilliseconds 500"
$cliServer = Start-Process -FilePath $pwsh -ArgumentList $cliServerArguments -PassThru
$cliServerReady = $false
foreach ($i in 1..20) {
    try { if ((Invoke-RestMethod 'http://127.0.0.1:8778/health' -TimeoutSec 2) -eq 'ok') { $cliServerReady = $true; break } }
    catch { Start-Sleep -Milliseconds 500 }
}
if (-not $cliServerReady) { throw 'Slow CLI progress fixture did not start.' }
$cliOutput = & $cliExe.FullName download add http --link 'http://127.0.0.1:8778/file.bin' --folder "$work/out" --name 'cli-file.bin' --start 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI add failed: $cliOutput" }
$idLine = $cliOutput -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^[0-9]+$' } | Select-Object -Last 1
if (-not $idLine) { throw "ABDM CLI did not return a parseable download ID: $cliOutput" }
$cliId = [long]$idLine
Write-Host "PASS CLI created download ID $cliId"
Write-Host '--- PTY-backed CLI watch probe ---'
dotnet run --configuration Release --project "$PSScriptRoot/pty-probe/PtyProbe.csproj" -- "$($cliExe.FullName)" "$cliId" 'cli-file.bin'
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI watch PTY probe failed with exit code $LASTEXITCODE" }
$watchOut = Join-Path $work 'cli-watch.out'
$watchErr = Join-Path $work 'cli-watch.err'
$watchProcess = Start-Process -FilePath $cliExe.FullName -ArgumentList @('download', 'show', "$cliId", '--watch') -RedirectStandardOutput $watchOut -RedirectStandardError $watchErr -PassThru -NoNewWindow
Start-Sleep -Seconds 2
if ($watchProcess.HasExited) { throw 'ABDM CLI watch process exited unexpectedly.' }
Write-Host 'PASS CLI watch process remains attached to the download IPC stream'
$pauseOutput = & $cliExe.FullName download pause $cliId 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI pause failed: $pauseOutput" }
$paused = $false
foreach ($i in 1..15) {
    $pausedOutput = & $cliExe.FullName download show $cliId 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "ABDM CLI show after pause failed: $pausedOutput" }
    if ($pausedOutput -match 'Paused') { $paused = $true; break }
    if ($pausedOutput -match 'Finished') { throw 'Download finished before pause could be verified; fixture throttling is insufficient.' }
    Start-Sleep -Milliseconds 200
}
if (-not $paused) { throw "ABDM CLI did not report Paused after pause command: $pausedOutput" }
Write-Host 'PASS CLI pause command changes the active download state'
$resumeOutput = & $cliExe.FullName download resume $cliId 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI resume failed: $resumeOutput" }
Write-Host 'PASS CLI resume command accepted'
$cliFinished = $false
foreach ($i in 1..120) {
    $showOutput = & $cliExe.FullName download show $cliId 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "ABDM CLI show failed: $showOutput" }
    if ($showOutput -match 'Finished') { $cliFinished = $true; break }
    if ($showOutput -match 'Error') { throw "ABDM CLI reports a failed download: $showOutput" }
    Start-Sleep -Seconds 1
}
if (-not $cliFinished) { throw "ABDM CLI download did not reach Finished: $showOutput" }
if (-not (Test-Path "$work/out/cli-file.bin")) { throw 'CLI-reported Finished item has no output file.' }
Stop-Process -Id $watchProcess.Id -Force -ErrorAction SilentlyContinue
$watchText = if (Test-Path $watchOut) { [string](Get-Content -LiteralPath $watchOut -Raw) } else { '' }
$watchErrorText = if (Test-Path $watchErr) { [string](Get-Content -LiteralPath $watchErr -Raw) } else { '' }
$watchCombined = ($watchText + "`n" + $watchErrorText) -replace "`e\[[0-9;?]*[ -/]*[@-~]", ''
Write-Host "WATCH_STDOUT_LENGTH $($watchText.Length)"
Write-Host "WATCH_STDERR_LENGTH $($watchErrorText.Length)"
if ($watchText.Length -eq 0 -and $watchErrorText.Length -eq 0) {
    Write-Host 'LIMITATION CLI watch emits no output when redirected; it is terminal-only.'
} elseif ($watchCombined -notmatch 'cli-file.bin' -or $watchCombined -notmatch 'Downloading|Paused|Finished') {
    throw "ABDM CLI watch output did not expose a parseable download row: $watchCombined"
} else { Write-Host 'PASS CLI watch output exposes download identity and state' }
Get-ChildItem "$work/data/config/download_db" -Recurse -File -Include *.json | ForEach-Object {
    $dbText = [string](Get-Content -LiteralPath $_.FullName -Raw)
    Write-Host "DB_SAMPLE $($_.Name) $dbText"
}
Write-Host 'PASS CLI can add and inspect download state through the upstream IPC layer'
$removeOutput = & $cliExe.FullName download remove $cliId 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI remove failed: $removeOutput" }
if (-not (Test-Path "$work/out/cli-file.bin")) { throw 'CLI remove unexpectedly deleted the completed file without --remove-file.' }
Write-Host 'PASS CLI removes queue entry while preserving completed file by default'
$persistOutput = & $cliExe.FullName download add http --link 'http://127.0.0.1:8777/file.bin' --folder "$work/out" --name 'persisted.bin' 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI add for persistence test failed: $persistOutput" }
$persistId = 0L
foreach ($line in ($persistOutput -split "`n")) { $candidateId = 0L; if ([long]::TryParse($line.Trim(), [ref]$candidateId)) { $persistId = $candidateId } }
if ($persistId -le 0) { throw "ABDM CLI did not return persistence-test ID: $persistOutput" }
$exitOutput = & $cliExe.FullName gui exit 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI graceful exit failed: $exitOutput" }
try { Wait-Process -Id $app.Id -Timeout 30 -ErrorAction Stop } catch { throw 'ABDM main process did not exit gracefully within 30 seconds.' }
Write-Host 'PASS CLI requests graceful engine shutdown'
$restartApp = Start-Process -FilePath $exe.FullName -ArgumentList '--background' -PassThru
$persisted = $false
foreach ($i in 1..60) {
    $persistShow = & $cliExe.FullName download show $persistId 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -and $persistShow -match 'persisted.bin' -and $persistShow -match 'Paused') { $persisted = $true; break }
    Start-Sleep -Seconds 1
}
if (-not $persisted) { throw "ABDM did not restore the queued item as Paused after restart: $persistShow" }
Write-Host 'PASS queued item survives graceful shutdown and restart'
$removePersisted = & $cliExe.FullName download remove $persistId 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI could not remove restored item: $removePersisted" }
$exitAgain = & $cliExe.FullName gui exit 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "ABDM CLI second graceful exit failed: $exitAgain" }
try { Wait-Process -Id $restartApp.Id -Timeout 30 -ErrorAction Stop } catch { throw 'ABDM restarted process did not exit gracefully.' }
Write-Host 'PASS restarted engine shuts down cleanly'
Stop-Process -Id $cliServer.Id -Force -ErrorAction SilentlyContinue
Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue
