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

$bytes = [byte[]]::new(8MB); [Random]::new(7).NextBytes($bytes)
[IO.File]::WriteAllBytes("$work/www/file.bin", $bytes)
$server = Start-Process python -ArgumentList '-m', 'http.server', '8777', '--bind', '127.0.0.1', '--directory', "$work/www" -PassThru

$app = Start-Process $exe.FullName -ArgumentList '--background' -PassThru
$queues = $null
foreach ($i in 1..60) {
    try { $queues = Invoke-RestMethod http://127.0.0.1:15151/queues -Method Get; break } catch { Start-Sleep 1 }
}
if ($null -eq $queues) { throw 'local API never answered' }
Write-Host 'PASS local API answers while running in the background'

$body = @{ downloadSource = @{ link = 'http://127.0.0.1:8777/file.bin' }; folder = "$work/out".Replace('\', '/'); name = 'file.bin'; startDownload = $true } | ConvertTo-Json -Depth 4
Invoke-RestMethod http://127.0.0.1:15151/start-headless-download -Method Post -ContentType 'application/json' -Headers @{ 'X-API-Key' = $key } -Body $body | Write-Host
$expected = (Get-FileHash "$work/www/file.bin").Hash
$done = $false
foreach ($i in 1..60) {
    if ((Test-Path "$work/out/file.bin") -and (Get-Item "$work/out/file.bin").Length -eq 8MB) {
        try { $done = (Get-FileHash "$work/out/file.bin").Hash -eq $expected } catch {}
        if ($done) { break }
    }
    Start-Sleep 1
}
if (-not $done) {
    Get-ChildItem "$work/out", "$work/data", "$env:USERPROFILE/Downloads" -Recurse -File | ForEach-Object { Write-Host "FILE $($_.FullName) $($_.Length)" }
    Get-ChildItem "$work/data" -Recurse -File -Include *.json, *.log, *.txt | Where-Object Length -lt 4000 | ForEach-Object { Write-Host "CONTENT $($_.Name): $((Get-Content $_ -Raw) -replace '\s+', ' ' -replace $key, '***')" }
    throw 'download did not complete'
}
Write-Host 'PASS downloaded file matches the source'
Get-ChildItem "$work/data" -Recurse -File | ForEach-Object { Write-Host "DATA $($_.FullName.Substring($work.Length))" }
$dataFiles = @(Get-ChildItem "$work/data" -Recurse -File)
if ($dataFiles.Count -eq 0) { throw 'portable data folder was not used' }
Write-Host "PASS portable data written to the chosen folder ($($dataFiles.Count) files)"
Get-CimInstance Win32_Process -Filter "name='ABDownloadManager.exe'" | ForEach-Object { Write-Host "MEMORY MB $([int]($_.WorkingSetSize/1MB))" }
Write-Host "INSTALLED MB $([int]((Get-ChildItem "$work/app" -Recurse -File | Measure-Object Length -Sum).Sum/1MB))"
Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
Stop-Process -Id $server.Id -Force
