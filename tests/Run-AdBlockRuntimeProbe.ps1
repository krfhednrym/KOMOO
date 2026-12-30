$ErrorActionPreference = 'Stop'
$tag = '2026.1228.1533'
$assetUrl = "https://github.com/uBlockOrigin/uBOL-home/releases/download/$tag/uBOLite_$tag.chromium.zip"
$expectedSize = 9453568L
$expectedHash = 'df2da56b58a3322df722771caad81fdf334a482f44254f9f010956d978a7daf0'
$tempRoot = Join-Path $env:RUNNER_TEMP ('komoo-adblock-runtime-' + [guid]::NewGuid().ToString('N'))
$archive = Join-Path $tempRoot 'uBOLite.zip'
$extension = Join-Path $tempRoot 'extension'
try {
    New-Item -ItemType Directory -Path $extension -Force | Out-Null
    Invoke-WebRequest -Uri $assetUrl -OutFile $archive -MaximumRedirection 5 -TimeoutSec 180
    if ((Get-Item $archive).Length -ne $expectedSize) { throw 'uBOL upstream archive size mismatch.' }
    $actualHash = (Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actualHash -ne $expectedHash) { throw 'uBOL upstream archive SHA-256 mismatch.' }
    Expand-Archive -LiteralPath $archive -DestinationPath $extension -Force
    if (-not (Test-Path (Join-Path $extension 'manifest.json') -PathType Leaf)) {
        throw 'uBOL archive did not contain a root manifest.json.'
    }
    $kickTools = Join-Path $tempRoot 'kick-tools'
    & ./tools/KickExtension/Build-KickTools.ps1 -Destination $kickTools
    if ($LASTEXITCODE -ne 0) { throw "KOMOO Kick Tools package build failed with exit code $LASTEXITCODE." }
    dotnet run --project tests/Komoo.AdBlockProbe -- $extension $kickTools
    if ($LASTEXITCODE -ne 0) { throw "WebView2 runtime probe failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path $tempRoot) { Remove-Item $tempRoot -Recurse -Force }
}
