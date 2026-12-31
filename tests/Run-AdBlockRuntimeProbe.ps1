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
    # Mirror the production component-package transformation: upstream uBOL's
    # unpacked archive omits a manifest key, so WebView2 otherwise derives a
    # different extension ID from the temporary extraction path on every run.
    $stablePublicKey = 'MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAqg8iVhYwkwcEbz5nak2/005ZZEgC4+jCIW8YxLVV83hQyKmAMHg6J9lz2p7TVq+PoqIkwzhGxsnSpr+RSB3+TJKRFXsnAX1FXJA328tZ/nkO+GHXSx0h5zGyTGAtbAXgZummOil4GF19q4zhpxcRRIiJ5HgCmDQ0A2cJrSCHTEsH+zxe3KNaOBSfk476A82lGjchO9dQn4DmiKJ167Ie4vi6LdAfsiQ3vQ4yJgdrZ0Gc3D9X86uZ6WKIlpwXVuiGQlkbssWJOaYqxgnSW9qtlTY6XsbMLMooyB2/DXcuV375E9F6a/0l3W3/Aw0czaqoFM03a6ZY2YJE2/xK3PPJjwIDAQAB'
    $ubolManifestPath = Join-Path $extension 'manifest.json'
    $ubolManifest = Get-Content -LiteralPath $ubolManifestPath -Raw | ConvertFrom-Json -AsHashtable
    $ubolManifest['key'] = $stablePublicKey
    [System.IO.File]::WriteAllText(
        $ubolManifestPath,
        ($ubolManifest | ConvertTo-Json -Depth 100),
        [System.Text.UTF8Encoding]::new($false))
    $verifiedUbolManifest = Get-Content -LiteralPath $ubolManifestPath -Raw | ConvertFrom-Json
    if ([string]$verifiedUbolManifest.key -ne $stablePublicKey) {
        throw 'The runtime probe did not preserve the stable uBlock manifest key.'
    }
    Write-Host 'PASS stable uBlock manifest key applied before WebView2 runtime probe.'

    $kickTools = Join-Path $tempRoot 'kick-tools'
    & ./tools/KickExtension/Build-KickTools.ps1 -Destination $kickTools
    if ($LASTEXITCODE -ne 0) { throw "KOMOO Kick Tools package build failed with exit code $LASTEXITCODE." }
    dotnet run --project tests/Komoo.AdBlockProbe -- $extension $kickTools
    if ($LASTEXITCODE -ne 0) { throw "WebView2 runtime probe failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path $tempRoot) { Remove-Item $tempRoot -Recurse -Force }
}
