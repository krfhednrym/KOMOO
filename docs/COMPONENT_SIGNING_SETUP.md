# One-time production component signing setup

The component updater deliberately fails closed. Do not publish an unsigned manifest and do not commit the private key.

## 1. Generate a key pair on a trusted Windows machine

Run from a PowerShell session with the repository checked out. Keep the files outside the repository:

```powershell
$dir = Join-Path $env:USERPROFILE 'KOMOO-Component-Signing'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
./tools/ComponentRelease/New-SigningKeyPair.ps1 `
  -PrivateKeyPath (Join-Path $dir 'component-signing-private.pem') `
  -PublicKeyPath (Join-Path $dir 'component-signing-public.pem')
```

The script creates a P-256 ECDSA key pair, restricts the private file ACL to the current Windows account, prints the public-key SHA-256 fingerprint, and refuses to overwrite existing files.

## 2. Pin the public key in the application

Open `src/Komoo.App/ComponentUpdateConfiguration.cs` and replace the null `PinnedPublicKeyPem` value with the complete contents of `component-signing-public.pem` using a C# raw string literal:

```csharp
public static string? PinnedPublicKeyPem { get; } = """
-----BEGIN PUBLIC KEY-----
...complete generated public key...
-----END PUBLIC KEY-----
""";
```

Keep the public key and the fingerprint in the review/commit. The public key is not secret.

## 3. Add the private key as a GitHub Actions secret

In the repository on GitHub:
1. Open **Settings → Secrets and variables → Actions**.
2. Choose **New repository secret**.
3. Name it exactly `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`.
4. Paste the complete contents of `component-signing-private.pem` as the secret value.
5. Save. Do not paste the private PEM into an issue, PR, commit, chat, or workflow log.

## 4. Validate before publishing components

- The release workflow compares the private key's derived public key with the public key pinned in the app and skips publication if they do not match.
- Run the signer tests and verify the generated manifest signature with the app-pinned public key.
- Publish the component prerelease feed only after this check passes.
- Confirm an installed older app can check the signed feed and download only the selected component package; do not infer success from fixture tests alone.

## 5. Secure cleanup and recovery

- Keep an encrypted offline backup of the private key in the organization's approved secret store.
- After the GitHub secret is saved and verified, securely remove the unencrypted local private PEM. Retain the public PEM.
- If the private key is lost, generate a new pair, pin the new public key in a reviewed app update, and coordinate the key rotation. Never accept a public key supplied by a downloaded manifest.
