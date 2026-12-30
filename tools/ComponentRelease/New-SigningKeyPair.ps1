[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PrivateKeyPath,
    [Parameter(Mandatory = $true)][string]$PublicKeyPath
)
$ErrorActionPreference = 'Stop'
foreach ($path in @($PrivateKeyPath, $PublicKeyPath)) { if (Test-Path -LiteralPath $path) { throw "Refusing to overwrite existing key file: $path" } }
$privateFull = [System.IO.Path]::GetFullPath($PrivateKeyPath)
$publicFull = [System.IO.Path]::GetFullPath($PublicKeyPath)
if ($privateFull -eq $publicFull) { throw 'Private and public key paths must be different.' }
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($privateFull)) | Out-Null
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($publicFull)) | Out-Null
$key = [System.Security.Cryptography.ECDsa]::Create()
try {
    $key.GenerateKey([System.Security.Cryptography.ECCurve]::CreateFromFriendlyName('nistP256'))
    [System.IO.File]::WriteAllText($privateFull, $key.ExportPkcs8PrivateKeyPem(), [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::WriteAllText($publicFull, $key.ExportSubjectPublicKeyInfoPem(), [System.Text.UTF8Encoding]::new($false))
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    & icacls.exe $privateFull /inheritance:r /grant:r "$($identity):(F)" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not restrict private-key file permissions; remove the generated private file securely and retry.' }
    $publicDer = $key.ExportSubjectPublicKeyInfo()
    $fingerprint = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($publicDer)).ToLowerInvariant()
    Write-Host "Public key fingerprint (SHA-256): $fingerprint"
    Write-Host "Private key saved with current-user-only ACL: $privateFull"
    Write-Host "Public key saved: $publicFull"
    Write-Warning 'Never commit or upload the private key file. Copy its PEM into the KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM Actions secret, then securely remove the local copy.'
}
finally { $key.Dispose() }