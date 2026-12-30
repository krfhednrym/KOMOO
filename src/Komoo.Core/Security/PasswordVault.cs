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
    private const int MaximumVaultBytes = 16 * 1024 * 1024;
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
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(master);
        if (master.Length < MinimumMasterLength)
            throw new ArgumentException($"The master password needs at least {MinimumMasterLength} characters.");
        if (File.Exists(path)) throw new IOException("A vault already exists; it is never overwritten.");
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var vault = new PasswordVault(path, salt, Derive(master, salt), []);
        try
        {
            vault.Save(vault._entries);
            return vault;
        }
        catch
        {
            vault.Dispose();
            throw;
        }
    }

    public static PasswordVault Unlock(string path, string master)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(master);
        var header = Magic.Length + SaltSize;
        var info = new FileInfo(path);
        if (!info.Exists) throw new FileNotFoundException("KOMOO vault was not found.", path);
        if (info.Length < header + NonceSize + TagSize || info.Length > MaximumVaultBytes)
            throw new VaultLockedException("The KOMOO vault size is invalid or exceeds the safety limit.");
        var file = File.ReadAllBytes(path);
        if (file.Length < header + NonceSize + TagSize || file.Length > MaximumVaultBytes
            || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new VaultLockedException("This is not a KOMOO vault, or it is damaged.");
        var salt = file.AsSpan(Magic.Length, SaltSize).ToArray();
        var key = Derive(master, salt);
        var plain = new byte[file.Length - header - NonceSize - TagSize];
        var keyTransferred = false;
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(file.AsSpan(header, NonceSize), file.AsSpan(header + NonceSize + TagSize),
                file.AsSpan(header + NonceSize, TagSize), plain, file.AsSpan(0, header));
            var entries = JsonSerializer.Deserialize<List<Credential>>(plain)
                ?? throw new InvalidDataException("The vault entry list is missing.");
            ValidateEntries(entries);
            var vault = new PasswordVault(path, salt, key, entries);
            keyTransferred = true;
            return vault;
        }
        catch (Exception e) when (e is CryptographicException or JsonException or InvalidDataException)
        {
            throw new VaultLockedException("Wrong master password, or the vault is damaged.", e);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
            if (!keyTransferred) CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(file);
        }
    }

    public Credential Add(Uri page, string username, string password, string notes = "")
    {
        Open();
        ArgumentNullException.ThrowIfNull(page);
        var origin = OriginOf(page) ?? throw new ArgumentException("Only web pages can have saved passwords.");
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(notes);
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
        ArgumentNullException.ThrowIfNull(text);
        return _entries.Where(e => e.Origin.Contains(text, StringComparison.OrdinalIgnoreCase)
            || e.Username.Contains(text, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    /// <summary>Non-ASCII host names are compared in punycode, so look-alike letters do not match.</summary>
    public static string? OriginOf(Uri page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (!page.IsAbsoluteUri
            || (page.Scheme != Uri.UriSchemeHttps && page.Scheme != Uri.UriSchemeHttp)
            || page.IdnHost.Length == 0)
            return null;
        return $"{page.Scheme}://{page.IdnHost.ToLowerInvariant()}:{page.Port}";
    }

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(_key);
        _entries.Clear();
        _locked = true;
    }

    private static void ValidateEntries(List<Credential> entries)
    {
        const int maximumEntries = 100_000;
        if (entries.Count > maximumEntries)
            throw new InvalidDataException("The vault contains too many entries.");

        var ids = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry is null || entry.Id == Guid.Empty
                || string.IsNullOrWhiteSpace(entry.Origin)
                || entry.Username is null || entry.Password is null || entry.Password.Length == 0
                || entry.Notes is null || entry.UpdatedUtc.Kind != DateTimeKind.Utc
                || !ids.Add(entry.Id)
                || !Uri.TryCreate(entry.Origin, UriKind.Absolute, out var uri)
                || !string.Equals(OriginOf(uri), entry.Origin, StringComparison.Ordinal))
                throw new InvalidDataException("The vault contains an invalid credential entry.");
        }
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
        var temp = _path + ".tmp";
        try
        {
            if (plain.Length + header.Length + NonceSize + TagSize > MaximumVaultBytes)
                throw new InvalidDataException("The KOMOO vault exceeds the safety size limit.");
            using (var aes = new AesGcm(_key, TagSize)) aes.Encrypt(nonce, plain, cipher, tag, header);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllBytes(temp, [.. header, .. nonce, .. tag, .. cipher]);
            // Keep the previous (still encrypted) version in case the disk fails mid-write.
            if (File.Exists(_path)) File.Replace(temp, _path, _path + ".bak");
            else File.Move(temp, _path);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
            CryptographicOperations.ZeroMemory(cipher);
            CryptographicOperations.ZeroMemory(tag);
            CryptographicOperations.ZeroMemory(nonce);
            if (File.Exists(temp))
            {
                try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static byte[] Derive(string master, byte[] salt)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(master);
        try { return Rfc2898DeriveBytes.Pbkdf2(passwordBytes, salt, Iterations, HashAlgorithmName.SHA256, 32); }
        finally { CryptographicOperations.ZeroMemory(passwordBytes); }
    }
}
