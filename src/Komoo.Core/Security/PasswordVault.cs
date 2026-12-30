using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Komoo.Core.Security;

public sealed record Credential(Guid Id, string Origin, string Username, string Password, string Notes, DateTime UpdatedUtc);

/// <summary>Wrong master password, or the file was altered or damaged: the two cannot be told apart.</summary>
public sealed class VaultLockedException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Passwords encrypted with AES-256-GCM under a key derived from a master password (PBKDF2-SHA256).
/// A forgotten master password cannot be recovered. Nothing here is ever logged.
/// </summary>
public sealed class PasswordVault : IDisposable
{
    public const int MinimumMasterLength = 10;
    private const int Iterations = 600_000, SaltSize = 16, NonceSize = 12, TagSize = 16;
    private static readonly byte[] Magic = "KMVT1"u8.ToArray();

    private readonly string _path;
    private readonly byte[] _salt;
    private readonly byte[] _key;
    private List<Credential> _entries;
    private bool _locked;

    private PasswordVault(string path, byte[] salt, byte[] key, List<Credential> entries) =>
        (_path, _salt, _key, _entries) = (path, salt, key, entries);

    /// <summary>A copy: changing it does not change the vault.</summary>
    public IReadOnlyList<Credential> Entries { get { Open(); return Array.AsReadOnly(_entries.ToArray()); } }

    public static PasswordVault Create(string path, string master)
    {
        if (master.Length < MinimumMasterLength)
            throw new ArgumentException($"The master password needs at least {MinimumMasterLength} characters.");
        if (File.Exists(path)) throw new IOException("A vault already exists; it is never overwritten.");
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var vault = new PasswordVault(path, salt, Derive(master, salt), []);
        vault.Save(vault._entries);
        return vault;
    }

    public static PasswordVault Unlock(string path, string master)
    {
        var file = File.ReadAllBytes(path);
        var header = Magic.Length + SaltSize;
        if (file.Length < header + NonceSize + TagSize || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new VaultLockedException("This is not a KOMOO vault, or it is damaged.");
        var salt = file.AsSpan(Magic.Length, SaltSize).ToArray();
        var key = Derive(master, salt);
        var plain = new byte[file.Length - header - NonceSize - TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(file.AsSpan(header, NonceSize), file.AsSpan(header + NonceSize + TagSize),
                file.AsSpan(header + NonceSize, TagSize), plain, file.AsSpan(0, header));
            var entries = JsonSerializer.Deserialize<List<Credential>>(plain) ?? [];
            return new PasswordVault(path, salt, key, entries);
        }
        catch (Exception e) when (e is CryptographicException or JsonException)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new VaultLockedException("Wrong master password, or the vault is damaged.", e);
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    public Credential Add(Uri page, string username, string password, string notes = "")
    {
        Open();
        var origin = OriginOf(page) ?? throw new ArgumentException("Only web pages can have saved passwords.");
        if (password.Length == 0) throw new ArgumentException("The password is empty.");
        var entry = new Credential(Guid.NewGuid(), origin, username, password, notes, DateTime.UtcNow);
        Commit([.. _entries.Where(e => e.Origin != origin || e.Username != username), entry]);
        return entry;
    }

    public bool Remove(Guid id)
    {
        Open();
        var next = _entries.Where(e => e.Id != id).ToList();
        if (next.Count == _entries.Count) return false;
        Commit(next);
        return true;
    }

    /// <summary>
    /// For autofill: same scheme, host and port only. No subdomain or look-alike matching,
    /// so an https password is never offered to http or to another site.
    /// </summary>
    public IReadOnlyList<Credential> FindForPage(Uri page)
    {
        Open();
        var origin = OriginOf(page);
        return origin is null ? [] : _entries.Where(e => e.Origin == origin).ToArray();
    }

    public IReadOnlyList<Credential> Search(string text)
    {
        Open();
        return _entries.Where(e => e.Origin.Contains(text, StringComparison.OrdinalIgnoreCase)
            || e.Username.Contains(text, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    /// <summary>Non-ASCII host names are compared in punycode, so look-alike letters do not match.</summary>
    public static string? OriginOf(Uri page) =>
        page.IsAbsoluteUri && page.Scheme is "https" or "http" && page.IdnHost.Length > 0
            ? $"{page.Scheme}://{page.IdnHost.ToLowerInvariant()}:{page.Port}" : null;

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(_key);
        _entries.Clear();
        _locked = true;
    }

    private void Open() => ObjectDisposedException.ThrowIf(_locked, this);

    // Memory changes only after the file does, so a failed save leaves both alike.
    private void Commit(List<Credential> next)
    {
        Save(next);
        _entries = next;
    }

    private void Save(List<Credential> entries)
    {
        var header = Magic.Concat(_salt).ToArray();
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = JsonSerializer.SerializeToUtf8Bytes(entries);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(_key, TagSize)) aes.Encrypt(nonce, plain, cipher, tag, header);
        CryptographicOperations.ZeroMemory(plain);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        var temp = _path + ".tmp";
        File.WriteAllBytes(temp, [.. header, .. nonce, .. tag, .. cipher]);
        // Keep the previous (still encrypted) version in case the disk fails mid-write.
        if (File.Exists(_path)) File.Replace(temp, _path, _path + ".bak");
        else File.Move(temp, _path);
    }

    private static byte[] Derive(string master, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(master), salt, Iterations, HashAlgorithmName.SHA256, 32);
}
