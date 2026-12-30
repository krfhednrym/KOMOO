$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$draftPath = Join-Path $repoRoot 'release/components/manifest-draft.json'
$sourceRoot = Join-Path $repoRoot 'release/components'
$toolPath = Join-Path $repoRoot 'tools/ComponentRelease/New-SignedManifest.ps1'
if (-not (Test-Path $draftPath -PathType Leaf)) { throw 'Component release manifest draft is missing.' }

$draft = Get-Content -LiteralPath $draftPath -Raw | ConvertFrom-Json
if ($draft.schemaVersion -ne 1 -or $draft.appId -ne 'KOMOO' -or $draft.components.Count -eq 0) {
    throw 'Component release draft schema is invalid or contains no components.'
}
$root = Join-Path $env:RUNNER_TEMP ('komoo-component-payload-' + [guid]::NewGuid().ToString('N'))
$packages = Join-Path $root 'packages'
$output = Join-Path $root 'signed'
New-Item -ItemType Directory -Path $packages -Force | Out-Null
$key = [System.Security.Cryptography.ECDsa]::Create()
try {
    $key.GenerateKey([System.Security.Cryptography.ECCurve]::CreateFromFriendlyName('nistP256'))
    $env:KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM = $key.ExportPkcs8PrivateKeyPem()
    foreach ($component in $draft.components) {
        $source = Join-Path $sourceRoot $component.id
        if (-not (Test-Path $source -PathType Container)) { throw "Missing source folder for component '$($component.id)'." }
        $packageName = [string]$component.packageFile
        if ([System.IO.Path]::GetFileName($packageName) -ne $packageName -or $packageName -notmatch '^[A-Za-z0-9._-]+\.zip$') {
            throw "Unsafe package filename in draft for '$($component.id)'."
        }
        $package = Join-Path $packages $packageName
        Compress-Archive -Path (Join-Path $source '*') -DestinationPath $package -CompressionLevel Optimal
        if ((Get-Item $package).Length -le 0) { throw "Generated component package '$packageName' is empty." }
    }
    & $toolPath -DraftPath $draftPath -PackageRoot $packages -OutputDirectory $output -Repository 'test-owner/KOMOO' -ReleaseTag 'v0.1.1'
    $manifestBytes = [System.IO.File]::ReadAllBytes((Join-Path $output 'manifest.json'))
    $signature = [Convert]::FromBase64String([System.IO.File]::ReadAllText((Join-Path $output 'manifest.sig'))
    if (-not $key.VerifyData($manifestBytes, $signature, [System.Security.Cryptography.HashAlgorithmName]::SHA256)) {
        throw 'Packaged component manifest signature verification failed.'
    }
    $manifest = [System.Text.Encoding]::UTF8.GetString($manifestBytes) | ConvertFrom-Json
    foreach ($component in $manifest.components) {
        $name = [System.IO.Path]::GetFileName(([uri]$component.packageUrl).AbsolutePath)
        $package = Get-Item (Join-Path $packages $name)
        $hash = (Get-FileHash $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($component.packageSize -ne $package.Length -or $component.sha256 -ne $hash) {
            throw "Manifest size/hash does not match generated package '$name'."
        }
    }
    Write-Host "PASS: packaged and signed $($manifest.components.Count) repository component(s)."
}
finally {
    [System.IO.File]::Delete($null) 2>$null
    $key.Dispose()
    Remove-Item Env:\KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM -ErrorAction SilentlyContinue
    if (Test-Path $root) { Remove-Item $root -Recurse -Force }
}
