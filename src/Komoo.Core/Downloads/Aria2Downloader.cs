using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Komoo.Core.Downloads;

public enum DownloadOutcome
{
    Completed, Paused, FileExists, CannotResume, NotFound, DiskFull, Failed,
    /// <summary>The partial file belongs to another address (or an unknown one).</summary>
    DifferentSource,
    /// <summary>Another download is already writing this file.</summary>
    Busy,
    /// <summary>aria2c could not be started.</summary>
    EngineMissing,
}

public sealed record DownloadRequest(Uri Url, string Folder, string FileName, int Connections = 8);

public sealed record DownloadProgress(int Percent, int Connections, string Speed);

/// <summary>
/// Segmented downloads through aria2c (GPL-2.0, run as a separate program, never linked).
/// Pause = cancel the token; resume = run the same request again.
/// </summary>
public sealed partial class Aria2Downloader(string aria2Path)
{
    // Windows file names ignore case.
    private static readonly ConcurrentDictionary<string, byte> Active = new(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\((\d{1,3})%\).*?CN:(\d+)(?:.*?DL:([0-9.]+[KMGT]?i?B))?")]
    private static partial Regex Summary();

    public static DownloadProgress? ParseProgress(string line)
    {
        var m = Summary().Match(line);
        return m.Success
            ? new DownloadProgress(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), m.Groups[3].Value)
            : null;
    }

    public static IReadOnlyList<string> Arguments(DownloadRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Url);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Folder);
        if (!request.Url.IsAbsoluteUri
            || (request.Url.Scheme != Uri.UriSchemeHttp && request.Url.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Only absolute http and https downloads are supported.");
        var name = request.FileName;
        var invalidName = string.IsNullOrWhiteSpace(name) || name is "." or ".."
            || name.Length > 255 || name.EndsWith(' ') || name.EndsWith('.')
            || name.Any(char.IsControl)
            || name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || Path.IsPathRooted(name);
        var deviceName = name?.Split('.')[0].TrimEnd(' ', '.');
        if (invalidName || deviceName is not null && Regex.IsMatch(deviceName,
            @"^(CON|PRN|AUX|NUL|CONIN[$]|CONOUT[$]|COM[1-9¹²³]|LPT[1-9¹²³])$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            throw new ArgumentException("Not a safe Windows file name: " + name);
        var connections = Math.Clamp(request.Connections, 1, 16).ToString(CultureInfo.InvariantCulture);
        return
        [
            "--no-conf", "--continue=true", "--allow-overwrite=false", "--auto-file-renaming=false",
            "--split=" + connections, "--max-connection-per-server=" + connections, "--min-split-size=1M",
            "--max-tries=5", "--retry-wait=3", "--auto-save-interval=1", "--file-allocation=none",
            "--summary-interval=1", "--show-console-readout=false", "--enable-color=false",
            "--dir=" + request.Folder, "--out=" + name, request.Url.AbsoluteUri,
        ];
    }

    public async Task<DownloadOutcome> RunAsync(DownloadRequest request,
        IProgress<DownloadProgress>? progress = null, CancellationToken pause = default)
    {
        var arguments = Arguments(request);
        Directory.CreateDirectory(request.Folder);
        var target = Path.GetFullPath(Path.Combine(request.Folder, request.FileName));
        if (!Active.TryAdd(target, 0)) return DownloadOutcome.Busy;
        try { return await RunOwnedAsync(request, target, arguments, progress, pause); }
        finally { Active.TryRemove(target, out _); }
    }

    private async Task<DownloadOutcome> RunOwnedAsync(DownloadRequest request, string target,
        IReadOnlyList<string> arguments, IProgress<DownloadProgress>? progress, CancellationToken pause)
    {
        // Remembers which address a partial file came from. Only a hash: addresses can carry tokens.
        var sourceFile = target + ".komoo";
        var source = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Url.AbsoluteUri)));
        var partial = File.Exists(target + ".aria2");
        if (partial && !(File.Exists(sourceFile) && File.ReadAllText(sourceFile) == source))
            return DownloadOutcome.DifferentSource;
        // Without aria2's control file an existing file is someone else's: never append to it.
        if (File.Exists(target) && !partial) return DownloadOutcome.FileExists;
        if (pause.IsCancellationRequested) return DownloadOutcome.Paused;

        var start = new ProcessStartInfo(aria2Path)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null && ParseProgress(e.Data) is { } p) progress?.Report(p);
        };
        process.ErrorDataReceived += (_, _) => { }; // drain so the process cannot block
        File.WriteAllText(sourceFile, source);
        try { process.Start(); }
        catch (Win32Exception)
        {
            if (!partial) File.Delete(sourceFile);
            return DownloadOutcome.EngineMissing;
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        try { await process.WaitForExitAsync(pause); }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { } // it exited between the pause and the kill
            await process.WaitForExitAsync(CancellationToken.None);
            if (process.ExitCode != 0) return DownloadOutcome.Paused;
        }

        if (process.ExitCode == 0) File.Delete(sourceFile);
        return process.ExitCode switch
        {
            0 => DownloadOutcome.Completed,
            3 => DownloadOutcome.NotFound,
            8 => DownloadOutcome.CannotResume,
            9 => DownloadOutcome.DiskFull,
            _ => DownloadOutcome.Failed,
        };
    }
}
