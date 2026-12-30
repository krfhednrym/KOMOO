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
    $env:KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM = $key.ExportSubjectPublicKeyInfoPem()
    $packageBuilder = Join-Path $repoRoot 'tools/ComponentRelease/Build-ComponentPackages.ps1'
    & $packageBuilder -DraftPath $draftPath -SourceRoot $sourceRoot -PackageRoot $packages
    & $toolPath -DraftPath $draftPath -PackageRoot $packages -OutputDirectory $output -Repository 'test-owner/KOMOO' -ReleaseTag 'v0.1.1'
    $manifestBytes = [System.IO.File]::ReadAllBytes((Join-Path $output 'manifest.json'))
    $signature = [Convert]::FromBase64String([System.IO.File]::ReadAllText((Join-Path $output 'manifest.sig')))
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
    $key.Dispose()
    Remove-Item Env:\KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM -ErrorAction SilentlyContinue
    Remove-Item Env:\KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM -ErrorAction SilentlyContinue
    if (Test-Path $root) { Remove-Item $root -Recurse -Force }
}
