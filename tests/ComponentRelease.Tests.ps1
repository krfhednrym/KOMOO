$ErrorActionPreference = 'Stop'
$root = Join-Path $env:RUNNER_TEMP ("komoo-component-release-test-" + [guid]::NewGuid().ToString('N'))
$packages = Join-Path $root 'packages'
$output = Join-Path $root 'signed'
New-Item -ItemType Directory -Path $packages -Force | Out-Null
try {
    $keygen = Join-Path $PSScriptRoot '..\tools\ComponentRelease\New-SigningKeyPair.ps1'
    $keyDirectory = Join-Path $root 'generated-keys'
    $privateKeyPath = Join-Path $keyDirectory 'component-signing-private.pem'
    $publicKeyPath = Join-Path $keyDirectory 'component-signing-public.pem'
    & $keygen -PrivateKeyPath $privateKeyPath -PublicKeyPath $publicKeyPath
    $generatedPrivate = [System.Security.Cryptography.ECDsa]::Create()
    $generatedPublic = [System.Security.Cryptography.ECDsa]::Create()
    try {
        $generatedPrivate.ImportFromPem([System.IO.File]::ReadAllText($privateKeyPath))
        $generatedPublic.ImportFromPem([System.IO.File]::ReadAllText($publicKeyPath))
        if (-not [System.Security.Cryptography.CryptographicOperations]::FixedTimeEquals(
            $generatedPrivate.ExportSubjectPublicKeyInfo(), $generatedPublic.ExportSubjectPublicKeyInfo())) {
            throw 'Generated private/public signing key pair does not match.'
        }
    }
    finally {
        $generatedPrivate.Dispose()
        $generatedPublic.Dispose()
    }
    Write-Host 'PASS signing key generator creates a matching ECDSA key pair'

    $collisionPrivate = Join-Path $keyDirectory 'case-collision.pem'
    $collisionPublic = Join-Path $keyDirectory 'CASE-COLLISION.PEM'
    $collisionRejected = $false
    try { & $keygen -PrivateKeyPath $collisionPrivate -PublicKeyPath $collisionPublic }
    catch { $collisionRejected = $_.Exception.Message -like '*must be different*' }
    if (-not $collisionRejected -or (Test-Path $collisionPrivate) -or (Test-Path $collisionPublic)) {
        throw 'Case-insensitive private/public key path collision was not rejected safely.'
    }
    Write-Host 'PASS case-insensitive signing key path collision rejected without creating files'

    $payload = Join-Path $root 'payload'
    New-Item -ItemType Directory -Path $payload -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $payload 'shortcuts.json') -Value '{"items":[{"title":"Example","url":"https://example.com"}]}' -NoNewline
    Compress-Archive -Path (Join-Path $payload '*') -DestinationPath (Join-Path $packages 'shortcuts-1.0.0.zip')
    $draft = [ordered]@{ schemaVersion = 1; appId = 'KOMOO'; minimumAppVersion = '0.1.0'; maximumAppVersion = $null; components = @(@{ id = 'shortcuts'; version = '1.0.0'; minimumAppVersion = '0.1.0'; maximumAppVersion = $null; releaseNotes = 'Initial shortcut set'; requiresRuntimeHandler = $true; packageFile = 'shortcuts-1.0.0.zip' }) }
    $draftPath = Join-Path $root 'draft.json'
    $draft | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $draftPath -Encoding utf8
    $signingKey = [System.Security.Cryptography.ECDsa]::Create()
    $signingKey.GenerateKey([System.Security.Cryptography.ECCurve]::CreateFromFriendlyName('nistP256'))
    try {
        $env:KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM = $signingKey.ExportPkcs8PrivateKeyPem()
        $env:KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM = $signingKey.ExportSubjectPublicKeyInfoPem()
        $builder = Join-Path $PSScriptRoot '..\tools\ComponentRelease\New-SignedManifest.ps1'
        & $builder -DraftPath $draftPath -PackageRoot $packages -OutputDirectory $output -Repository 'test-owner/KOMOO' -ReleaseTag 'v0.1.0'
        $manifestBytes = [System.IO.File]::ReadAllBytes((Join-Path $output 'manifest.json'))
        $signature = [Convert]::FromBase64String([System.IO.File]::ReadAllText((Join-Path $output 'manifest.sig')))
        if (-not $signingKey.VerifyData($manifestBytes, $signature, [System.Security.Cryptography.HashAlgorithmName]::SHA256)) { throw 'Generated detached signature did not verify.' }
        $manifest = [System.Text.Encoding]::UTF8.GetString($manifestBytes) | ConvertFrom-Json
        $package = Get-Item (Join-Path $packages 'shortcuts-1.0.0.zip')
        $expectedHash = (Get-FileHash $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($manifest.components.Count -ne 1 -or $manifest.components[0].requiresRuntimeHandler -ne $true -or $manifest.components[0].packageSize -ne $package.Length -or $manifest.components[0].sha256 -ne $expectedHash -or $manifest.components[0].releaseNotes -ne 'Initial shortcut set' -or $manifest.components[0].packageUrl -ne 'https://github.com/test-owner/KOMOO/releases/download/v0.1.0/shortcuts-1.0.0.zip') { throw 'Generated manifest metadata does not match the actual package.' }
        Write-Host 'PASS signed manifest, exact-byte signature, package size/hash, and release URL'
        $stableOutput = Join-Path $root 'stable-feed'
        & $builder -DraftPath $draftPath -PackageRoot $packages -OutputDirectory $stableOutput -Repository 'test-owner/KOMOO' -ReleaseTag 'components'
        $stableManifest = [System.IO.File]::ReadAllText((Join-Path $stableOutput 'manifest.json')) | ConvertFrom-Json
        if ($stableManifest.components[0].packageUrl -ne 'https://github.com/test-owner/KOMOO/releases/download/components/shortcuts-1.0.0.zip') {
            throw 'Stable component release tag was not preserved in the signed package URL.'
        }
        Write-Host 'PASS stable non-v application component release tag'
        $wrongKey = [System.Security.Cryptography.ECDsa]::Create()
        try {
            $wrongKey.GenerateKey([System.Security.Cryptography.ECCurve]::CreateFromFriendlyName('nistP256'))
            $env:KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM = $wrongKey.ExportSubjectPublicKeyInfoPem()
            $mismatchRejected = $false
            try {
                & $builder -DraftPath $draftPath -PackageRoot $packages -OutputDirectory (Join-Path $root 'mismatch-output') -Repository 'test-owner/KOMOO' -ReleaseTag 'components'
            }
            catch { $mismatchRejected = $_.Exception.Message -like '*does not match the public key pinned*' }
            if (-not $mismatchRejected) { throw 'A signing key that differs from the pinned application public key was not rejected.' }
            Write-Host 'PASS mismatched signing private key rejected before manifest publication'
        }
        finally {
            $wrongKey.Dispose()
            $env:KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM = $signingKey.ExportSubjectPublicKeyInfoPem()
        }
    }
    finally { if ($null -ne $signingKey) { $signingKey.Dispose() }; Remove-Item Env:\KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM -ErrorAction SilentlyContinue; Remove-Item Env:\KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM -ErrorAction SilentlyContinue }
    $badDraft = $draft | ConvertTo-Json -Depth 8 | ConvertFrom-Json -AsHashtable
    $badDraft.components[0].packageFile = '..\outside.zip'
    $badPath = Join-Path $root 'bad-draft.json'
    $badDraft | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $badPath -Encoding utf8
    $rejected = $false
    try { & (Join-Path $PSScriptRoot '..\tools\ComponentRelease\New-SignedManifest.ps1') -DraftPath $badPath -PackageRoot $packages -OutputDirectory (Join-Path $root 'bad-output') -Repository 'test-owner/KOMOO' -ReleaseTag 'v0.1.0' } catch { $rejected = $true }
    if (-not $rejected) { throw 'Unsafe package path was not rejected.' }
    Write-Host 'PASS unsafe package path rejected'

    $badDraft.components[0].packageFile = 'shortcuts?.zip'
    $badDraftPath = Join-Path $root 'bad-name-draft.json'
    $badDraft | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $badDraftPath -Encoding utf8
    $wrongNameRejected = $false
    try {
        & (Join-Path $PSScriptRoot '..\\tools\\ComponentRelease\\New-SignedManifest.ps1') -DraftPath $badDraftPath -PackageRoot $packages -OutputDirectory (Join-Path $root 'bad-name-output') -Repository 'test-owner/KOMOO' -ReleaseTag 'components'
    }
    catch { $wrongNameRejected = $true }
    if (-not $wrongNameRejected) { throw 'Invalid component package filename characters were not rejected.' }
    Write-Host 'PASS invalid component package filename rejected'
}
finally { Remove-Item Env:\KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM -ErrorAction SilentlyContinue; Remove-Item Env:\KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM -ErrorAction SilentlyContinue; if (Test-Path $root) { Remove-Item $root -Recurse -Force } }