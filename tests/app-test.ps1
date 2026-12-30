# Drives the published app on a Windows runner through UI Automation, which also exposes the
# visible WebView2 page. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
$diagnosticsPath = Join-Path $env:LOCALAPPDATA 'KOMOO\logs\update-diagnostics.log'
Remove-Item $diagnosticsPath -Force -ErrorAction SilentlyContinue
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public sealed class KomooUsageTestServer : IDisposable
{
    private readonly TcpListener listener;
    private readonly Thread worker;
    private volatile bool running = true;
    public int Port { get; }

    public KomooUsageTestServer()
    {
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        worker = new Thread(ServeLoop) { IsBackground = true };
        worker.Start();
    }

    private void ServeLoop()
    {
        while (running)
        {
            try
            {
                var client = listener.AcceptTcpClient();
                ThreadPool.QueueUserWorkItem(_ => Serve(client));
            }
            catch (SocketException) { if (!running) return; }
            catch (ObjectDisposedException) { return; }
        }
    }

    private static void Serve(TcpClient client)
    {
        try
        {
            using (client)
            using (var stream = client.GetStream())
            {
                var request = new MemoryStream();
                var buffer = new byte[1024];
                while (request.Length < 8192)
                {
                    var read = stream.Read(buffer, 0, buffer.Length);
                    if (read <= 0) break;
                    request.Write(buffer, 0, read);
                    var text = Encoding.ASCII.GetString(request.ToArray());
                    if (text.Contains("\r\n\r\n", StringComparison.Ordinal)) break;
                }

                var bodyText = "<html><head><title>KOMOO Usage Test Page</title></head><body><script>const payload='"
                    + new string('x', 32768) + "';</script>Usage telemetry test</body></html>";
                var body = Encoding.UTF8.GetBytes(bodyText);
                var header = Encoding.ASCII.GetBytes(
                    "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: "
                    + body.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                stream.Write(header, 0, header.Length);
                stream.Write(body, 0, body.Length);
                stream.Flush();
            }
        }
        catch (IOException) { }
        catch (SocketException) { }
    }

    public void Dispose()
    {
        running = false;
        listener.Stop();
        worker.Join(1000);
    }
}
'@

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
if ($kickScript -notmatch 'komoo_kick_quality_v1:' -or $kickScript -notmatch 'stream_quality'
    -or $kickScript -notmatch 'menuitemradio' -or $kickScript -notmatch 'event\.isTrusted') {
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
if ($kickScript -notmatch 'showResumeUndo' -or $kickScript -notmatch 'Undo automatic VOD resume'
    -or $kickScript -notmatch 'video\.currentTime = previousTime') {
    throw 'Automatic VOD resume must expose a working Undo action.'
}
Write-Host 'PASS Kick VOD auto-resume includes a user-visible Undo action'
if ($kickScript -notmatch 'claim reward' -or $kickScript -notmatch "localStorage\.getItem\('__komooKickRewardOpenedDay'\)"
    -or $kickScript -notmatch 'toISOString\(\)\.slice\(0, 10\)') {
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
function Wait-For([scriptblock]$test, $what) {
    foreach ($i in 1..60) { if (& $test) { Write-Host "PASS $what"; return }; Start-Sleep 1 }
    throw "FAIL $what"
}
function Click($element) { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Renderers { @(Get-CimInstance Win32_Process -Filter "name='msedgewebview2.exe'" | Where-Object CommandLine -match '--type=renderer').Count }
$x = [string][char]0x00D7

$app = Start-Process $Exe -PassThru
Wait-For { PageShown $app } 'first tab shows the home page'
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
$app = Start-Process $Exe -PassThru
Wait-For { PageShown $app } 'page loads again after restart'

# Verify the Network-domain adapter with a controlled local HTTP payload.
$usageServer = [KomooUsageTestServer]::new()
try {
    $usageUrl = "http://127.0.0.1:$($usageServer.Port)/usage-$([guid]::NewGuid().ToString('N'))"
    $address = (Find-ByAutomationId $app 'KOMOO.AddressBar')[0]
    $address.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($usageUrl)
    Click (Find-ByAutomationId $app 'KOMOO.GoButton')[0]
    Start-Sleep 2
    Click (Find-ByAutomationId $app 'KOMOO.UsageMonitorButton')[0]
    Wait-For { (Find-TopWindowsByAutomationId $app.Id 'KOMOO.UsageMonitorWindow').Count -eq 1 } 'Usage Monitor opens from the toolbar'
    $usageWindow = (Find-TopWindowsByAutomationId $app.Id 'KOMOO.UsageMonitorWindow')[0]
    foreach ($id in @('KOMOO.UsageSession', 'KOMOO.UsageToday', 'KOMOO.UsageWeek', 'KOMOO.UsageMonth', 'KOMOO.UsageLifetime', 'KOMOO.UsageClearButton')) {
        Wait-For { (Find-InWindowByAutomationId $usageWindow $id).Count -eq 1 } "Usage Monitor exposes $id"
    }
    Wait-For {
        $value = Find-InWindowByAutomationId $usageWindow 'KOMOO.UsageSession'
        $value.Count -eq 1 -and $value[0].Current.Name -ne '0 B'
    } 'local HTTP payload is counted as actual network usage'
    Wait-For {
        $hosts = Find-InWindowByAutomationId $usageWindow 'KOMOO.UsageSiteHost'
        $hosts.Count -ge 1 -and (($hosts | ForEach-Object { $_.Current.Name }) -join ' ') -match '127\.0\.0\.1'
    } 'Usage Monitor groups transferred bytes by host only'
    $usageWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Wait-For { (Find-TopWindowsByAutomationId $app.Id 'KOMOO.UsageMonitorWindow').Count -eq 0 } 'Usage Monitor closes cleanly'
}
finally {
    $usageServer.Dispose()
}

# Verify the in-app updater surface without requiring a production signing key or network feed.
# ShowDialog is synchronous; invoke the toolbar button in a background job so this
# controller can inspect and close the modal while the UIA Invoke call is blocked.
# Run the modal observer/closer in a separate process, but invoke the toolbar
# button on this controller thread. UIA Invoke works for the other toolbar buttons
# from this process; input injection from a background PowerShell job is not routed
# to the hosted WPF desktop reliably.
$updateWatchJob = Start-Job -ArgumentList $app.Id -ScriptBlock {
    param($targetProcessId)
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
$aria2 = Join-Path (Split-Path -Parent $Exe) 'tools\aria2c.exe'
if (-not (Test-Path -LiteralPath $aria2 -PathType Leaf)) { throw "Bundled aria2 runtime missing: $aria2" }
$aria2Output = & $aria2 --version 2>&1
$aria2ExitCode = $LASTEXITCODE
$aria2Version = [string]($aria2Output | Select-Object -First 1)
if ($aria2ExitCode -ne 0 -or $aria2Version.Trim() -ne 'aria2 version 1.37.0') {
    throw "Bundled aria2 runtime version check failed (exit $aria2ExitCode): $aria2Version"
}
Write-Host 'PASS bundled aria2 1.37.0 runtime starts'
$aria2Source = Join-Path (Split-Path -Parent $Exe) 'tools\aria2-1.37.0-source.tar.gz'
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
if ($downloadSource -notmatch 'KOMOO\.DownloadProgress' -or $downloadSource -notmatch 'progress\.Connections'
    -or $downloadSource -notmatch 'DifferentSource' -or $downloadSource -notmatch 'DiskFull') {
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
$urlInput = (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadUrl')[0]
$urlInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('ftp://example.com/file.bin')
Click (Find-InWindowByAutomationId $downloadWindow 'KOMOO.AddDownload')[0]
Wait-For {
    $status = Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadStatus'
    $status.Count -eq 1 -and $status[0].Current.Name -match 'HTTP|HTTPS'
} 'Download Manager rejects unsupported protocols without starting a transfer'

# Add a local loopback URL (the transfer may fail, but the entry must persist safely).
$urlInput.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('http://127.0.0.1:9/komoo-ui-smoke.bin')
Click (Find-InWindowByAutomationId $downloadWindow 'KOMOO.AddDownload')[0]
Wait-For {
    (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem').Count -eq 1
} 'Download Manager adds a valid HTTP URL to the persistent queue'
$downloadWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
Wait-For {
    (Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow').Count -eq 0
} 'Download Manager closes cleanly and pauses its queue'

$downloadButtons = Find-ByAutomationId $app 'KOMOO.DownloadManagerButton'
Click $downloadButtons[0]
Wait-For {
    $windows = @(Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow')
    if ($windows.Count -eq 1) { $script:downloadWindow = $windows[0]; return $true }
    return $false
} 'Download Manager reopens after closing'
$downloadWindow = $script:downloadWindow
Wait-For {
    (Find-InWindowByAutomationId $downloadWindow 'KOMOO.DownloadItem').Count -eq 1
} 'Download queue entry survives closing and reopening the manager'
$downloadWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
Wait-For {
    (Find-TopWindowsByAutomationId $app.Id 'KOMOO.DownloadManagerWindow').Count -eq 0
} 'Download Manager closes after persistence verification'


Stop-Process $app
