[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PrivateKeyPath,
    [Parameter(Mandatory = $true)][string]$PublicKeyPath
)
$ErrorActionPreference = 'Stop'
foreach ($path in @($PrivateKeyPath, $PublicKeyPath)) {
    if (Test-Path -LiteralPath $path) { throw "Refusing to overwrite existing key file: $path" }
}
$privateFull = [System.IO.Path]::GetFullPath($PrivateKeyPath)
$publicFull = [System.IO.Path]::GetFullPath($PublicKeyPath)
if ([string]::Equals($privateFull, $publicFull, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'Private and public key paths must be different.'
}
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($privateFull)) | Out-Null
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($publicFull)) | Out-Null

$key = [System.Security.Cryptography.ECDsa]::Create()
$privateCreated = $false
$publicCreated = $false
try {
    $key.GenerateKey([System.Security.Cryptography.ECCurve]::CreateFromFriendlyName('nistP256'))

    # CreateNew prevents a path race from silently overwriting another key file.
    $privateBytes = [System.Text.UTF8Encoding]::new($false).GetBytes($key.ExportPkcs8PrivateKeyPem())
    $privateStream = [System.IO.File]::Open(
        $privateFull,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $privateCreated = $true
    try {
        $privateStream.Write($privateBytes, 0, $privateBytes.Length)
        $privateStream.Flush()
    }
    finally { $privateStream.Dispose() }

    # Lock down the private key before writing the public file or reporting success.
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    & icacls.exe $privateFull /inheritance:r /grant:r "$($identity):(F)" | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not restrict private-key file permissions; the incomplete key files will be removed.'
    }

    $publicBytes = [System.Text.UTF8Encoding]::new($false).GetBytes($key.ExportSubjectPublicKeyInfoPem())
    $publicStream = [System.IO.File]::Open(
        $publicFull,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    $publicCreated = $true
    try {
        $publicStream.Write($publicBytes, 0, $publicBytes.Length)
        $publicStream.Flush()
    }
    finally { $publicStream.Dispose() }

    $publicDer = $key.ExportSubjectPublicKeyInfo()
    $fingerprint = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($publicDer)).ToLowerInvariant()
    Write-Host "Public key fingerprint (SHA-256): $fingerprint"
    Write-Host "Private key saved with current-user-only ACL: $privateFull"
    Write-Host "Public key saved: $publicFull"
    Write-Warning 'Never commit or upload the private key file. Copy its PEM into the KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM Actions secret, then securely remove the local copy.'
}
catch {
    if ($publicCreated -and (Test-Path -LiteralPath $publicFull)) {
        Remove-Item -LiteralPath $publicFull -Force -ErrorAction SilentlyContinue
    }
    if ($privateCreated -and (Test-Path -LiteralPath $privateFull)) {
        Remove-Item -LiteralPath $privateFull -Force -ErrorAction SilentlyContinue
    }
    throw
}
finally { $key.Dispose() }
