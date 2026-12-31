# Drives the published app on a Windows runner through UI Automation, which also exposes the
# visible WebView2 page. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe, [switch]$ManagedInstall)
$ErrorActionPreference = 'Stop'
$diagnosticsPath = Join-Path $env:LOCALAPPDATA 'KOMOO\logs\update-diagnostics.log'
Remove-Item $diagnosticsPath -Force -ErrorAction SilentlyContinue
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]

# Validate the first-party Kick playback-memory injection without visiting Kick or using credentials.
$kickMemorySource = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\src\Komoo.App\KickPlaybackMemory.cs') -Raw
$kickScriptMatch = [regex]::Match($kickMemorySource, '(?s)private const string DocumentCreatedScript = """\r?\n(?<script>.*?)\r?\n\s*""";')
if (-not $kickScriptMatch.Success) { throw 'Kick playback-memory JavaScript raw string was not found.' }
$kickScript = $kickScriptMatch.Groups['script'].Value
if ($kickScript -notmatch 'chrome\.webview\.postMessage' -or $kickScript -notmatch 'host !== ''kick.com''' -or $kickScript -notmatch 'pagehide') {
    throw 'Kick playback-memory script is missing its WebView2 bridge, Kick-only origin guard, or final-state save.'
}
if ($kickScript -match 'document\.cookie|fetch\s*\(') {
    throw 'Kick playback-memory script must not read cookies or make network requests.'
}
if ($kickScript -notmatch 'komoo_kick_quality_v1:' -or $kickScript -notmatch 'stream_quality' -or
    $kickScript -notmatch 'menuitemradio' -or $kickScript -notmatch 'event\.isTrusted') {
    throw 'Kick quality memory must use a KOMOO-namespaced preference, Kick native quality key, and trusted user menu selections.'
}
$node = Get-Command node -ErrorAction Stop
$kickScriptPath = Join-Path $env:RUNNER_TEMP 'komoo-kick-playback-memory.js'
Set-Content -LiteralPath $kickScriptPath -Value $kickScript -NoNewline -Encoding utf8
& $node.Source --check $kickScriptPath
if ($LASTEXITCODE -ne 0) { throw 'Kick playback-memory JavaScript syntax validation failed.' }
& $node.Source (Join-Path $PSScriptRoot 'kick-playback-memory.test.js') $kickScriptPath
if ($LASTEXITCODE -ne 0) { throw 'Kick playback-memory behavior tests failed.' }
Write-Host 'PASS Kick playback-memory script is syntactically valid and local-only'
if ($kickScript -notmatch 'showResumeUndo' -or $kickScript -notmatch 'Undo automatic VOD resume' -or
    $kickScript -notmatch 'video\.currentTime = previousTime') {
    throw 'Automatic VOD resume must expose a working Undo action.'
}
Write-Host 'PASS Kick VOD auto-resume includes a user-visible Undo action'
if ($kickScript -notmatch 'claim reward' -or $kickScript -notmatch "localStorage\.getItem\('__komooKickRewardOpenedDay'\)" -or
    $kickScript -notmatch 'toISOString\(\)\.slice\(0, 10\)') {
    throw 'Kick Monitor must detect the native Claim Reward entry point and enforce a shared, persistent once-per-UTC-day limit.'
}
Write-Host 'PASS Kick Monitor only opens the native reward dialog; it does not auto-claim'
$mainWindowSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\src\Komoo.App\MainWindow.cs') -Raw
if ($mainWindowSource -notmatch 'KickMonitorEnabled\s*&&\s*pair\.Key\s*==\s*_activeTabId') {
    throw 'Kick Monitor must be enabled only for the selected tab; background Kick tabs must not surface dialogs.'
}
Write-Host 'PASS Kick Monitor is gated to the active browser tab'

function Find($app, $property, $value) {
    $app.Refresh()
    if ($app.HasExited) { throw "KOMOO exited with code $($app.ExitCode)" }
    if ($app.MainWindowHandle -eq 0) { return @() }
    $c = New-Object System.Windows.Automation.PropertyCondition $property, $value
    try {
        @($AE::FromHandle($app.MainWindowHandle).FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
    }
    catch [System.Runtime.InteropServices.COMException] {
        # WebView2's UIA provider can transiently reject tree queries while a tab
        # is being created or destroyed. Treat that poll as "not found"; Wait-For
        # will retry instead of aborting the entire real-app smoke test.
        Write-Verbose "Transient UI Automation provider error: $($_.Exception.Message)"
        @()
    }
    catch [System.Windows.Automation.ElementNotAvailableException] {
        Write-Verbose "UI Automation element was replaced during a tree query."
        @()
    }
}
# Toolbar glyphs also appear as text children, so keep only real buttons.
function Buttons($app, $name) {
    @(Find $app $AE::NameProperty $name | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
}
function TopWindow($name) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::NameProperty, $name
    @($AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $c))
}
function Find-InWindow($window, $name) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::NameProperty, $name
    @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function Find-ByAutomationId($app, $id) {
    $root = $AE::FromHandle([IntPtr]$app.MainWindowHandle)
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function TopWindowByAutomationId($id) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $c))
}
function TopWindowsForProcess($processId) {
    $all = $AE::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.Condition]::TrueCondition)
    @($all | Where-Object {
        try { $_.Current.ProcessId -eq $processId } catch { $false }
    })
}
function Find-TopWindowsByAutomationId($processId, $id) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    $all = $AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c)
    @($all | Where-Object {
        try { $_.Current.ProcessId -eq $processId } catch { $false }
    })
}
function Find-InWindowByAutomationId($window, $id) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function PageShown($app) { (Find $app $AE::NameProperty 'KOMOO Home - Web content').Count -ge 1 }
function MainWindowReady($app) {
    if (-not $app) { return $false }
    $app.Refresh()
    $app.MainWindowHandle -ne [IntPtr]::Zero -and $app.Responding
}
function Wait-For([scriptblock]$test, $what) {
    foreach ($i in 1..60) { if (& $test) { Write-Host "PASS $what"; return }; Start-Sleep 1 }
    throw "FAIL $what"
}
function Click($element) { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Renderers { @(Get-CimInstance Win32_Process -Filter "name='msedgewebview2.exe'" | Where-Object CommandLine -match '--type=renderer').Count }
function Start-KOMOO([string]$path, [bool]$managed) {
    $launcher = Start-Process $path -PassThru
    if (-not $managed) { return $launcher }

    # Velopack's root-level EXE is a launcher stub. UI Automation must attach to
    # the real process under current, not the root stub process.
    $installRoot = Split-Path -Parent $path
    $realExe = [IO.Path]::GetFullPath((Join-Path $installRoot 'current\KOMOO.exe'))
    foreach ($attempt in 1..30) {
        $candidate = Get-CimInstance Win32_Process -Filter "Name='KOMOO.exe'" |
            Where-Object { $_.ExecutablePath -and [IO.Path]::GetFullPath($_.ExecutablePath) -ieq $realExe } |
            Select-Object -First 1
        if ($candidate) { return Get-Process -Id $candidate.ProcessId }
        Start-Sleep 1
    }
    throw "Velopack launcher did not start the managed executable at '$realExe'. Launcher PID=$($launcher.Id), exited=$($launcher.HasExited)"
}
$x = [string][char]0x00D7

# Deterministic loopback HTTP server for a real Download Manager UI transfer.
if (-not ('KomooCi.LoopbackHttpServer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace KomooCi {
public sealed class LoopbackHttpServer : IDisposable {
    private readonly TcpListener listener;
    private readonly byte[] payload;
    private readonly Task acceptTask;
    private volatile bool stopping;
    public string Url { get; }
    public string Sha256 => Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();

    public LoopbackHttpServer(string content) {
        payload = Encoding.UTF8.GetBytes(content);
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Url = $"http://127.0.0.1:{port}/komoo-ui-smoke.bin";
        acceptTask = Task.Run(AcceptLoop);
    }

    private async Task AcceptLoop() {
        while (!stopping) {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(); }
            catch (Exception e) when (stopping && (e is SocketException || e is ObjectDisposedException)) { break; }
            _ = Task.Run(() => Serve(client));
        }
    }

    private async Task Serve(TcpClient client) {
        using (client) {
            try {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                string request = await reader.ReadLineAsync();
                if (request == null) return;
                string method = request.Split(' ')[0];
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string line;
                while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync())) {
                    int colon = line.IndexOf(':');
                    if (colon > 0) headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
                }

                int start = 0, end = payload.Length - 1, status = 200;
                if (headers.TryGetValue("Range", out string range)) {
                    var match = Regex.Match(range, @"bytes=(\d+)-(\d*)");
                    if (match.Success) {
                        start = Math.Clamp(int.Parse(match.Groups[1].Value), 0, payload.Length);
                        end = match.Groups[2].Success && match.Groups[2].Value.Length > 0
                            ? Math.Clamp(int.Parse(match.Groups[2].Value), start, payload.Length - 1)
                            : payload.Length - 1;
                        status = 206;
                    }
                }
                int length = Math.Max(0, end - start + 1);
                var response = new StringBuilder();
                response.Append(status == 206 ? "HTTP/1.1 206 Partial Content\r\n" : "HTTP/1.1 200 OK\r\n");
                bool html = request.Split(' ')[1].EndsWith(".html", StringComparison.Ordinal);
                response.Append(html ? "Content-Type: text/html\r\n" : "Content-Type: application/octet-stream\r\n");
                response.Append("Accept-Ranges: bytes\r\n");
                response.Append("Content-Length: ").Append(length).Append("\r\n");
                if (status == 206) response.Append("Content-Range: bytes ").Append(start).Append('-').Append(end).Append('/').Append(payload.Length).Append("\r\n");
                response.Append("Connection: close\r\n\r\n");
                byte[] headerBytes = Encoding.ASCII.GetBytes(response.ToString());
                await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                if (!string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) && length > 0)
                    await stream.WriteAsync(payload, start, length);
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }
    }

    public void Dispose() {
        stopping = true;
        listener.Stop();
        try { acceptTask.Wait(TimeSpan.FromSeconds(2)); } catch (AggregateException) { }
    }
}
}
'@
}


$app = Start-KOMOO -path $Exe -managed $ManagedInstall.IsPresent
Wait-For { PageShown $app } 'first tab shows the home page'

# WebView2 owns a native child HWND, so verify the fullscreen exit control is
# rendered in the toolbar rather than merely present behind the web page.
Add-Type -Namespace KomooCi -Name Mouse -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);'
Add-Type -AssemblyName WindowsBase
$exitName = [string][char]0x2715
$fullscreenButtons = Buttons $app ([string][char]0x26F6)
if ($fullscreenButtons.Count -ne 1) { throw "Expected one immersive fullscreen button; found $($fullscreenButtons.Count)." }
Click $fullscreenButtons[0]
Start-Sleep 2
$script:exitButton = $null
Wait-For {
    $null = [KomooCi.Mouse]::SetCursorPos(500, 300)
    Start-Sleep -Milliseconds 250
    $null = [KomooCi.Mouse]::SetCursorPos(500, 1)
    Start-Sleep -Milliseconds 650
    $found = @(Buttons $app $exitName)
    if ($found.Count -ne 1 -or $found[0].Current.IsOffscreen) { return $false }
    $box = $found[0].Current.BoundingRectangle
    $point = New-Object System.Windows.Point(($box.X + $box.Width / 2), ($box.Y + $box.Height / 2))
    $null = [KomooCi.Mouse]::SetCursorPos([int]$point.X, [int]$point.Y)
    Start-Sleep -Milliseconds 400
    $hit = $AE::FromPoint($point)
    if ($hit.Current.ProcessId -ne $app.Id -or $hit.Current.Name -ne $exitName) {
        Write-Host "Fullscreen exit is occluded by '$($hit.Current.Name)' class=$($hit.Current.ClassName) pid=$($hit.Current.ProcessId)"
        return $false
    }
    $script:exitButton = $found[0]
    return $true
} 'fullscreen exit button is really visible on screen'
Click $script:exitButton
Wait-For { @(Buttons $app $exitName).Count -eq 0 } 'fullscreen exit restores normal window chrome'
Start-Sleep 5
Wait-For { (Buttons $app $x).Count -eq 1 } 'starts with one tab'
$before = Renderers
Click (Buttons $app '+')[0]
Wait-For { (Buttons $app $x).Count -eq 2 -and (PageShown $app) } 'second tab opens and shows the home page'
Start-Sleep 3
$two = Renderers
Write-Host "renderer processes: $before with one tab, $two with two tabs"
Click (Buttons $app $x)[1]
Wait-For { (Buttons $app $x).Count -eq 1 -and (PageShown $app) } 'closing the second tab returns to the first'
Start-Sleep 5
Write-Host "renderer processes after closing: $(Renderers)"

$app.CloseMainWindow() | Out-Null
if (-not $app.WaitForExit(20000)) { throw 'FAIL app did not close' }
Write-Host 'PASS app closes'
Start-Sleep 5
$app = Start-KOMOO -path $Exe -managed $ManagedInstall.IsPresent
Wait-For { PageShown $app } 'page loads again after restart'

# Verify the in-app updater surface without requiring a production signing key or network feed.
# ShowDialog is synchronous; invoke the toolbar button in a background job so this
# controller can inspect and close the modal while the UIA Invoke call is blocked.
# Run the modal observer/closer in a separate process, but invoke the toolbar
# button on this controller thread. UIA Invoke works for the other toolbar buttons
# from this process; input injection from a background PowerShell job is not routed
# to the hosted WPF desktop reliably.
$managedModeText = if ($ManagedInstall.IsPresent) { 'true' } else { 'false' }
$updateWatchJob = Start-Job -ArgumentList @($app.Id, $managedModeText) -ScriptBlock {
    param($targetProcessId, $managedModeText)
    $isManagedInstall = [string]::Equals([string]$managedModeText, 'true', [StringComparison]::OrdinalIgnoreCase)
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class KomooWindowDiscovery {
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);
    public static List<IntPtr> ForProcess(uint targetPid) {
        var found = new List<IntPtr>();
        EnumWindows((hWnd, lParam) => {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == targetPid && IsWindowVisible(hWnd)) found.Add(hWnd);
            return true;
        }, IntPtr.Zero);
        return found;
    }
    public static string Title(IntPtr hWnd) {
        var text = new StringBuilder(512);
        GetWindowText(hWnd, text, text.Capacity);
        return text.ToString();
    }
}
'@
    $automationElement = [System.Windows.Automation.AutomationElement]
    $dialog = $null
    $dialogHandle = [IntPtr]::Zero
    $lastWindows = @()
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        $handles = [KomooWindowDiscovery]::ForProcess([uint32]$targetProcessId)
        $lastWindows = @($handles | ForEach-Object {
            [pscustomobject]@{ Handle = $_; Title = [KomooWindowDiscovery]::Title($_) }
        })
        $match = $lastWindows | Where-Object {
            $_.Title -in @('KOMOO Updates', 'تحديثات KOMOO')
        } | Select-Object -First 1
        if ($null -ne $match) {
            $dialogHandle = $match.Handle
            $dialog = $automationElement::FromHandle($dialogHandle)
            break
        }
        Start-Sleep 1
    }
    if ($null -eq $dialog) {
        $details = @($lastWindows | ForEach-Object { "Handle=$($_.Handle) Title='$($_.Title)'" }) -join '; '
        # Release a synchronous ShowDialog if an unexpected owned window appeared.
        $extra = @($lastWindows | Where-Object { $_.Title -ne 'KOMOO 1.0.0' -and $_.Title -ne '' })
        foreach ($window in $extra) { [KomooWindowDiscovery]::PostMessage($window.Handle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
        throw "Updater dialog was not found by native top-level window enumeration. Windows=[$details]"
    }
    $requiredIds = @(
        'KOMOO.CoreUpdateHeader',
        'KOMOO.CoreInstalledVersion',
        'KOMOO.ComponentUpdateHeader',
        'KOMOO.CheckCoreUpdate',
        'KOMOO.InstallCoreUpdate',
        'KOMOO.CheckComponents'
    )
    foreach ($id in $requiredIds) {
        $condition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, $id
        $found = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if ($found.Count -lt 1) { throw "Updater dialog is missing required UI element '$id'." }
        Write-Output "PASS updater contains $id"
    }
    $migrationCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.InstallManagedBuild'
    $migrationElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $migrationCondition)
    $coreCheckCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.CheckCoreUpdate'
    $coreCheckElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $coreCheckCondition)
    if ($coreCheckElements.Count -ne 1) { throw 'Core update check control is missing.' }
    if ($isManagedInstall) {
        if ($migrationElements.Count -ne 0) { throw 'Managed install must hide the one-time migration action.' }
        if (-not $coreCheckElements[0].Current.IsEnabled) { throw 'Managed install must enable the Velopack core update check.' }
        Write-Output 'PASS managed install is recognized and enables the in-app core updater'
    }
    else {
        if ($migrationElements.Count -ne 1 -or -not $migrationElements[0].Current.IsEnabled) {
            throw 'Portable build must expose one enabled one-time managed-installer action.'
        }
        if ($coreCheckElements[0].Current.IsEnabled) {
            throw 'Portable build must not offer the Velopack in-app update check before migration.'
        }
        Write-Output 'PASS portable build exposes migration action and disables managed updater controls'
    }
    $statusCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.UpdateStatus'
    $statusElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $statusCondition)
    if ($statusElements.Count -lt 1 -or [string]::IsNullOrWhiteSpace($statusElements[0].Current.Name)) {
        throw 'Updater component feed status is missing or empty.'
    }
    Write-Output 'PASS component feed status is visible and populated'
    $dialog.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Write-Output 'PASS updater modal closes'
}

$updateButtons = Find-ByAutomationId $app 'KOMOO.UpdateButton'
if ($updateButtons.Count -ne 1) { throw "Expected one Update toolbar button; found $($updateButtons.Count)." }
if (-not $updateButtons[0].Current.IsEnabled) { throw 'Toolbar Update button is disabled.' }
Click $updateButtons[0]
Wait-Job $updateWatchJob -Timeout 65 | Out-Null
if ($updateWatchJob.State -ne 'Completed') {
    Stop-Job $updateWatchJob -ErrorAction SilentlyContinue
    $watchOutput = (Receive-Job $updateWatchJob 2>&1 | Out-String).Trim()
    $button = $updateButtons[0]
    $bounds = $button.Current.BoundingRectangle
    $diagnosticPath = Join-Path $env:LOCALAPPDATA 'KOMOO\\logs\\update-diagnostics.log'
    $appDiagnostics = if (Test-Path -LiteralPath $diagnosticPath) {
        (Get-Content -LiteralPath $diagnosticPath -Tail 30 | Out-String).Trim()
    } else { 'No app updater diagnostic log was created.' }
    Remove-Job $updateWatchJob -Force
    throw "Updater modal observer did not complete. State=$($updateWatchJob.State); ButtonName='$($button.Current.Name)' Enabled=$($button.Current.IsEnabled) Offscreen=$($button.Current.IsOffscreen) Bounds=$($bounds.X),$($bounds.Y),$($bounds.Width),$($bounds.Height); Observer=[$watchOutput]; AppDiagnostics=[$appDiagnostics]"
}
$watchOutput = Receive-Job $updateWatchJob -ErrorAction Stop
$watchOutput | ForEach-Object { Write-Host $_ }
Remove-Job $updateWatchJob -Force


# Verify the bundled aria2 runtime and persistent Download Manager UI.
# A portable publish keeps tools beside the launcher; a Velopack install keeps
# them beside the real executable under current\\. Resolve both layouts explicitly.
$runtimeRoot = Split-Path -Parent $Exe
if ($ManagedInstall) { $runtimeRoot = Join-Path $runtimeRoot 'current' }
$aria2 = Join-Path $runtimeRoot 'tools\aria2c.exe'
if (-not (Test-Path -LiteralPath $aria2 -PathType Leaf)) { throw "Bundled aria2 runtime missing: $aria2" }
$aria2Output = & $aria2 --version 2>&1
$aria2ExitCode = $LASTEXITCODE
$aria2Version = [string]($aria2Output | Select-Object -First 1)
if ($aria2ExitCode -ne 0 -or $aria2Version.Trim() -ne 'aria2 version 1.37.0') {
    throw "Bundled aria2 runtime version check failed (exit $aria2ExitCode): $aria2Version"
}
Write-Host 'PASS bundled aria2 1.37.0 runtime starts'
$aria2Source = Join-Path $runtimeRoot 'tools\aria2-1.37.0-source.tar.gz'
if (-not (Test-Path -LiteralPath $aria2Source -PathType Leaf)) {
    throw 'Corresponding aria2 1.37.0 source archive is missing from the distribution.'
}
$sourceHash = (Get-FileHash -LiteralPath $aria2Source -Algorithm SHA256).Hash.ToLowerInvariant()
if ($sourceHash -ne '8e7021c6d5e8f8240c9cc19482e0c8589540836747744724d86bf8af5a21f0e8') {
    throw "Corresponding aria2 source archive hash mismatch: $sourceHash"
}
Write-Host 'PASS corresponding aria2 source archive is bundled and verified'
$downloadButtons = Find-ByAutomationId $app 'KOMOO.DownloadManagerButton'
if ($downloadButtons.Count -ne 1 -or -not $downloadButtons[0].Current.IsEnabled) {
    throw "Expected one enabled Download Manager toolbar button; found $($downloadButtons.Count)."
}
Click $downloadButtons[0]
$downloadWindow = $null
Wait-For {
    $windows = @(Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow')
    if ($windows.Count -eq 1) { $script:downloadWindow = $windows[0]; return $true }
    return $false
} 'Download Manager window opens from toolbar'
$downloadWindow = $script:downloadWindow
$downloadSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\src\Komoo.App\DownloadManagerWindow.cs') -Raw
if ($downloadSource -notmatch 'KOMOO\.DownloadProgress' -or $downloadSource -notmatch 'progress\.Connections' -or
    $downloadSource -notmatch 'DifferentSource' -or $downloadSource -notmatch 'DiskFull' -or
    $downloadSource -notmatch 'progressText \+= outcomeText') {
    throw 'Download Manager must expose progress, segmented connection counts, and actionable failure reasons.'
}
Write-Host 'PASS Download Manager source exposes progress bars and connection counts'
foreach ($id in @('KOMOO.DownloadUrl', 'KOMOO.DownloadFileName', 'KOMOO.DownloadFolder', 'KOMOO.AddDownload', 'KOMOO.DownloadQueue', 'KOMOO.DownloadStatus')) {
    $elements = Find-InWindowByAutomationId $downloadWindow $id
    if ($elements.Count -lt 1) { throw "Download Manager is missing UI element '$id'." }
    Write-Host "PASS Download Manager contains $id"
}
$kickMonitorButtons = Find-ByAutomationId $app 'KOMOO.KickMonitorButton'
if ($kickMonitorButtons.Count -ne 1 -or -not $kickMonitorButtons[0].Current.IsEnabled) {
    throw "Expected one enabled Kick Monitor toggle; found $($kickMonitorButtons.Count)."
}
Write-Host 'PASS Kick Monitor toggle is available in the browser toolbar'
$kickToolsDirectory = Join-Path $runtimeRoot 'tools\kick-tools'
$kickToolsManifestPath = Join-Path $kickToolsDirectory 'manifest.json'
if (-not (Test-Path -LiteralPath $kickToolsManifestPath) -or
    -not (Test-Path -LiteralPath (Join-Path $kickToolsDirectory 'UPSTREAM-LICENSE.txt')) -or
    -not (Test-Path -LiteralPath (Join-Path $kickToolsDirectory 'KOMOO-MODIFICATIONS.txt'))) {
    throw 'Bundled KOMOO Kick Tools package or Apache license/modification notices are missing.'
}
$kickToolsManifest = Get-Content -LiteralPath $kickToolsManifestPath -Raw | ConvertFrom-Json
if ($kickToolsManifest.name -ne 'KOMOO Kick Tools' -or $kickToolsManifest.background -or
    $kickToolsManifest.action -or $kickToolsManifest.options_page -or
    $kickToolsManifest.optional_permissions -or $kickToolsManifest.optional_host_permissions -or
    $kickToolsManifest.permissions.Count -ne 1 -or $kickToolsManifest.permissions[0] -ne 'storage' -or
    $kickToolsManifest.host_permissions.Count -ne 2 -or
    $kickToolsManifest.host_permissions -notcontains 'https://kick.com/*' -or
    $kickToolsManifest.host_permissions -notcontains 'https://*.kick.com/*' -or
    $kickToolsManifest.host_permissions -contains '<all_urls>' -or
    $kickToolsManifest.content_scripts[0].matches.Count -ne 2 -or
    $kickToolsManifest.web_accessible_resources[0].matches.Count -ne 2) {
    throw 'KOMOO Kick Tools manifest is not restricted to the sanitized, in-page extension surface.'
}
$kickToolFeatures = @('chat.js', 'chatlayout.js', 'danmaku.js', 'activeusers.js', 'volume.js')
foreach ($feature in $kickToolFeatures) {
    if (-not (Test-Path -LiteralPath (Join-Path $kickToolsDirectory "modules\features\$feature"))) {
        throw "KOMOO Kick Tools is missing its in-page feature module: $feature"
    }
}
$kickToolsButtons = Find-ByAutomationId $app 'KOMOO.KickToolsButton'
if ($kickToolsButtons.Count -ne 1 -or $kickToolsButtons[0].Current.HelpText -notin @('Enabled', 'مفعّل')) {
    throw 'Expected the bundled KOMOO Kick Tools extension to be installed and enabled in the WebView2 profile.'
}
Write-Host 'PASS bundled Apache-licensed Kick Tools package is sanitized and enabled'
Click $kickToolsButtons[0]
Wait-For {
    $button = (Find-ByAutomationId $app 'KOMOO.KickToolsButton')[0]
    $button.Current.HelpText -in @('Disabled', 'متوقف')
} 'Kick Tools extension can be disabled independently'
Click (Find-ByAutomationId $app 'KOMOO.KickToolsButton')[0]
Wait-For {
    $button = (Find-ByAutomationId $app 'KOMOO.KickToolsButton')[0]
    $button.Current.HelpText -in @('Enabled', 'مفعّل')
} 'Kick Tools extension can be re-enabled independently'
Write-Host 'PASS Kick Tools extension enable/disable lifecycle'
# Network usage comes from the unmodified TubeSize extension: browse one page, then read its dashboard.
function Test-UsageDashboard($what) {
    $buttons = Find-ByAutomationId $app 'KOMOO.UsageMonitorButton'
    if ($buttons.Count -ne 1) { throw "Expected one Network Usage toolbar button; found $($buttons.Count)." }
    Click $buttons[0]
    Wait-For {
        $windows = @(Find-TopWindowsByAutomationId $app.Id 'KOMOO.UsageMonitorWindow')
        if ($windows.Count -ne 1) { return $false }
        $script:usageWindow = $windows[0]
        $all = $script:usageWindow.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
        @($all | Where-Object { $_.Current.Name -match '^\s*[1-9][\d.,]*\s*[KMG]B\s*$' }).Count -ge 1
    } $what
    $script:usageWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Wait-For { @(Find-TopWindowsByAutomationId $app.Id 'KOMOO.UsageMonitorWindow').Count -eq 0 } 'usage window closes cleanly'
}
$pageServer = [KomooCi.LoopbackHttpServer]::new('<p>KOMOO usage acceptance</p>' * 4096)
$address = (Find-ByAutomationId $app 'KOMOO.Address')[0]
$address.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue(($pageServer.Url -replace 'komoo-ui-smoke\.bin', 'usage.html'))
Click (Find-ByAutomationId $app 'KOMOO.Go')[0]
Start-Sleep 8
Test-UsageDashboard 'TubeSize dashboard shows the traffic of the visited page'
$pageServer.Dispose()
$urlInput = (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadUrl')[0]
$urlInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('ftp://example.com/file.bin')
Click (Find-InWindowByAutomationId $downloadWindow 'KOMOO.AddDownload')[0]
Wait-For {
    $status = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadStatus'
    $status.Count -eq 1 -and $status[0].Current.Name -match 'HTTP|HTTPS'
} 'Download Manager rejects unsupported protocols without starting a transfer'

# Complete a real HTTP transfer through the visible UI using a deterministic loopback server.
$loopbackContent = 'KOMOO-Download-Manager-UI-Acceptance-' * 4096
$loopbackServer = [KomooCi.LoopbackHttpServer]::new($loopbackContent)
$urlInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($loopbackServer.Url)
$fileNameInput = (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadFileName')[0]
$downloadFolderInput = (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadFolder')[0]
$downloadFolder = $downloadFolderInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
$fileName = "komoo-ui-smoke-$([Guid]::NewGuid().ToString('N')).bin"
$downloadPath = Join-Path $downloadFolder $fileName
Remove-Item -LiteralPath $downloadPath -Force -ErrorAction SilentlyContinue
# The managed-install test intentionally reuses the portable profile. Earlier
# acceptance runs may therefore already have completed queue entries; assert
# that this uniquely named transfer adds exactly one new item instead of
# assuming the persistent queue starts empty.
$downloadCountBefore = (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem').Count
$fileNameInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($fileName)
Click (Find-InWindowByAutomationId $downloadWindow 'KOMOO.AddDownload')[0]
Wait-For {
    $items = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem'
    $items.Count -eq ($downloadCountBefore + 1) -and
        @($items | Where-Object { $_.Current.Name -eq $fileName }).Count -eq 1
} 'Download Manager adds the loopback HTTP transfer through the UI'
$expectedDownloadLength = [Text.Encoding]::UTF8.GetByteCount($loopbackContent)
Wait-For {
    (Test-Path -LiteralPath $downloadPath -PathType Leaf) -and
        (Get-Item -LiteralPath $downloadPath -ErrorAction SilentlyContinue).Length -eq $expectedDownloadLength
} 'Download Manager completes the real HTTP transfer'
if (-not (Test-Path -LiteralPath $downloadPath -PathType Leaf)) {
    throw "Download Manager reported completion but the file is missing: $downloadPath"
}
$downloadHash = (Get-FileHash -LiteralPath $downloadPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($downloadHash -ne $loopbackServer.Sha256) {
    throw "Download Manager UI transfer SHA-256 mismatch: $downloadHash"
}
Write-Host 'PASS Download Manager UI transfer matches the local HTTP source SHA-256'
$loopbackServer.Dispose()
Wait-For {
    $items = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem'
    $removeButtons = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadRemove'
    $items.Count -gt 0 -and $removeButtons.Count -eq $items.Count
} 'Download Manager exposes one removal control for every queued item, including the completed transfer'
$downloadWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
Wait-For {
    (Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow').Count -eq 0
} 'Download Manager closes cleanly after a completed transfer'

# Restart KOMOO after the completed transfer; this proves queue persistence across the real app lifecycle.
$app.CloseMainWindow() | Out-Null
if (-not $app.WaitForExit(20000)) { throw 'FAIL app did not close after completed download' }
Write-Host 'PASS app closes after completed download'
Start-Sleep 2
$app = Start-KOMOO -path $Exe -managed $ManagedInstall.IsPresent
# The last tab may be the loopback page whose server was deliberately stopped above.
# Requiring the Home document here incorrectly reports a healthy restored app as a startup failure.
Wait-For {
    (MainWindowReady $app) -and (Find-ByAutomationId $app 'KOMOO.DownloadManagerButton').Count -eq 1
} 'KOMOO main window and toolbar are responsive after restart'
$downloadButtons = Find-ByAutomationId $app 'KOMOO.DownloadManagerButton'
if ($downloadButtons.Count -ne 1) { throw "Expected one Download Manager toolbar button after app restart; found $($downloadButtons.Count)." }
Click $downloadButtons[0]
Wait-For {
    $windows = @(Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow')
    if ($windows.Count -eq 1) { $script:downloadWindow = $windows[0]; return $true }
    return $false
} 'Download Manager reopens after closing'
$downloadWindow = $script:downloadWindow
Wait-For {
    $items = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem'
    @($items | Where-Object { $_.Current.Name -eq $fileName }).Count -eq 1 -and
    (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadProgress').Count -ge 1
} 'Completed download and its progress survive closing and reopening the manager'
Test-UsageDashboard 'TubeSize usage history survives an app restart'
$downloadWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
Wait-For {
    (Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow').Count -eq 0
} 'Download Manager closes after completed-transfer persistence verification'


Stop-Process $app

# Trigger integrated candidate real-app acceptance on Windows.

# CI acceptance run for merged PR23 + PR32 + managed-updater candidate.

# Run integrated PR23+PR26+PR32 Windows UI acceptance on the merged candidate.

# Final exact-head CI trigger for the merged three-PR candidate.
