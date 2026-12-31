using System.Text;
using System.Text.RegularExpressions;
using MiniPty;

if (args.Length < 3)
{
    Console.Error.WriteLine("Usage: PtyProbe <ABDownloadManagerCli.exe> <download-id> <file-name>");
    return 64;
}

var executable = Path.GetFullPath(args[0]);
var id = args[1];
var fileName = args[2];
if (!File.Exists(executable)) throw new FileNotFoundException("ABDM CLI not found.", executable);

await using var session = Pty.Start(new PtyStartInfo
{
    FileName = executable,
    Arguments = ["download", "show", id, "--watch"],
    Size = new PtySize(140, 45),
    KillProcessTree = true,
});

var captured = new StringBuilder();
var reader = Task.Run(async () =>
{
    await foreach (var chunk in session.ReadOutputAsync())
    {
        captured.Append(Encoding.UTF8.GetString(chunk.Data.Span));
        if (captured.Length > 2_000_000)
            throw new InvalidDataException("PTY output exceeded the probe limit.");
    }
});

await Task.Delay(TimeSpan.FromSeconds(3));
session.Kill();
try { await session.WaitForExitAsync(); } catch { }
try { await reader.WaitAsync(TimeSpan.FromSeconds(5)); } catch (OperationCanceledException) { }

var raw = captured.ToString();
var plain = Regex.Replace(raw, @"\x1B(?:\[[0-?]*[ -/]*[@-~]|\][^\x07]*(?:\x07|\x1B\\))", "");
plain = plain.Replace("\r", "\n");
Console.WriteLine("PTY_CAPTURE_LENGTH " + raw.Length);
Console.WriteLine("PTY_CAPTURE_BASE64 " + Convert.ToBase64String(Encoding.UTF8.GetBytes(plain)));

if (raw.Length == 0)
{
    Console.Error.WriteLine("PTY produced no CLI watch output.");
    return 2;
}
if (!plain.Contains(fileName, StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("PTY output did not contain the requested download identity.");
    return 3;
}
if (!Regex.IsMatch(plain, @"Downloading|Paused", RegexOptions.IgnoreCase))
{
    Console.Error.WriteLine("PTY output did not capture a live state (Downloading/Paused); Finished alone is insufficient.");
    return 4;
}

Console.WriteLine("PASS PTY captured ABDM CLI watch status");
return 0;
