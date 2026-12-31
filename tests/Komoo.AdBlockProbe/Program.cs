using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
// Integration probe for the real KOMOO WebView2 extension runtime adapter.
// Usage: dotnet run --project tests/Komoo.AdBlockProbe -- <unpacked uBOL folder> <KOMOO Kick Tools folder>
using Komoo.App;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

string[] adScripts =
[
    "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js",
    "https://pagead2.googlesyndication.com/pagead/show_ads.js",
    "https://cdn.taboola.com/libtrc/unip/1/tfa.js",
    "https://static.criteo.net/js/ld/ld.js",
    "https://c.amazon-adsystem.com/aax2/apstag.js",
];
const string NormalScript = "https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js";
if (args.Length < 2)
    throw new ArgumentException("Expected paths to the unpacked uBOL and KOMOO Kick Tools extension folders.");
var extension = Path.GetFullPath(args[0]);
var kickTools = Path.GetFullPath(args[1]);
var exitCode = 1;

var thread = new Thread(() =>
{
    var form = new Form { Width = 800, Height = 600 };
    var web = new WebView2 { Dock = DockStyle.Fill };
    form.Controls.Add(web);
    form.Load += async (_, _) =>
    {
        var profilePath = Directory.CreateTempSubdirectory("komoo-adblock-runtime").FullName;
        try
        {
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            var environment = await CoreWebView2Environment.CreateAsync(null, profilePath, options);
            await web.EnsureCoreWebView2Async(environment);
            var core = web.CoreWebView2;
            Console.WriteLine("WebView2 runtime " + environment.BrowserVersionString);

            async Task<bool> Loads(string url)
            {
                var completed = new TaskCompletionSource();
                void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e) => completed.TrySetResult();
                core.NavigationCompleted += OnNavigationCompleted;
                core.Navigate("https://example.com/?" + Guid.NewGuid());
                await completed.Task.WaitAsync(TimeSpan.FromSeconds(30));
                core.NavigationCompleted -= OnNavigationCompleted;

                var urlLiteral = System.Text.Json.JsonSerializer.Serialize(url);
                var script = "new Promise(r=>{let done=false;const finish=v=>{if(done)return;done=true;clearTimeout(timer);r(v)};" +
                    "const timer=setTimeout(()=>finish(false),8000);const s=document.createElement('script');" +
                    "s.onload=()=>finish(true);s.onerror=()=>finish(false);s.src=" + urlLiteral +
                    "+'?'+Date.now();document.head.appendChild(s)})";
                var response = await core.CallDevToolsProtocolMethodAsync(
                    "Runtime.evaluate",
                    System.Text.Json.JsonSerializer.Serialize(new { expression = script, awaitPromise = true, returnByValue = true }))
                    .WaitAsync(TimeSpan.FromSeconds(15));
                return System.Text.Json.JsonDocument.Parse(response).RootElement
                    .GetProperty("result").GetProperty("value").GetBoolean();
            }

            var reachable = new List<string>();
            async Task<int> CountBlockedAsync()
            {
                var blocked = 0;
                foreach (var url in reachable)
                    if (!await Loads(url)) blocked++;
                return blocked;
            }


            foreach (var url in adScripts)
                if (await Loads(url)) reachable.Add(url);
            if (reachable.Count == 0)
                throw new InvalidOperationException("No ad test script was reachable before installing the extension.");
            var normalBaseline = await Loads(NormalScript);
            if (!normalBaseline)
                throw new InvalidOperationException("The ordinary-script control was not reachable before installing the extension.");
            Console.WriteLine($"Baseline: {reachable.Count}/{adScripts.Length} ad scripts and the ordinary-script control are reachable.");

            var duplicateNameDirectory = Path.Combine(profilePath, "duplicate-name-extension");
            Directory.CreateDirectory(duplicateNameDirectory);
            await File.WriteAllTextAsync(Path.Combine(duplicateNameDirectory, "manifest.json"),
                """{"manifest_version":3,"name":"uBlock Origin Lite","version":"1.0.0","background":{"service_worker":"worker.js"}}""");
            await File.WriteAllTextAsync(Path.Combine(duplicateNameDirectory, "worker.js"), "// duplicate display-name identity probe");
            var duplicateNameExtension = await core.Profile.AddBrowserExtensionAsync(duplicateNameDirectory);
            if (duplicateNameExtension.Id == "ddkjiahejlhfcafbddmgiahcphecmpfh")
                throw new InvalidOperationException("The duplicate-name probe unexpectedly received the official uBlock extension ID.");

            var wrongIdRejected = false;
            try
            {
                var wrongIdentityHandler = new WebView2ExtensionRuntimeHandler(
                    core.Profile, "adblock-wrong-id-probe", "uBlock Origin Lite",
                    expectedExtensionId: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
                await wrongIdentityHandler.ApplyAsync(true, extension);
            }
            catch (InvalidDataException)
            {
                wrongIdRejected = true;
            }
            if (!wrongIdRejected)
                throw new InvalidOperationException("The runtime adapter accepted a package whose installed extension ID did not match the pinned ID.");
            var afterWrongId = await core.Profile.GetBrowserExtensionsAsync();
            if (!afterWrongId.Any(item => item.Id == duplicateNameExtension.Id)
                || afterWrongId.Any(item => item.Id == "ddkjiahejlhfcafbddmgiahcphecmpfh"))
                throw new InvalidOperationException("A wrong-ID probe modified the duplicate-name extension or left the mismatched extension installed.");
            Console.WriteLine("PASS: wrong extension IDs fail closed without touching a same-name extension.");

            var handler = new WebView2ExtensionRuntimeHandler(core.Profile, "adblock", "uBlock Origin Lite", expectedExtensionId: "ddkjiahejlhfcafbddmgiahcphecmpfh");
            await handler.ApplyAsync(true, extension);
            var installedUbol = (await core.Profile.GetBrowserExtensionsAsync())
                .SingleOrDefault(item => item.Id == "ddkjiahejlhfcafbddmgiahcphecmpfh");
            if (installedUbol is null || installedUbol.Name != "uBlock Origin Lite")
                throw new InvalidOperationException("The installed uBlock extension did not match the pinned official extension ID.");
            Console.WriteLine("PASS: uBlock Origin Lite resolved by its pinned stable extension ID.");
            await Task.Delay(15000);
            var blocked = await CountBlockedAsync();
            var normalLoads = await Loads(NormalScript);
            Console.WriteLine($"Enabled: blocked {blocked}/{reachable.Count}; ordinary script loads={normalLoads}");
            if (blocked == 0 || !normalLoads)
                throw new InvalidOperationException("The runtime adapter did not block ad traffic while preserving ordinary scripts.");

            await handler.ApplyAsync(false, null);
            await Task.Delay(3000);
            var allowedAfterDisable = 0;
            foreach (var url in reachable)
                if (await Loads(url)) allowedAfterDisable++;
            Console.WriteLine($"Disabled: {allowedAfterDisable}/{reachable.Count} previously reachable ad scripts load again.");
            if (allowedAfterDisable == 0)
                throw new InvalidOperationException("Disabling the component did not restore ad script loading.");

            await handler.ApplyAsync(true, extension);
            await Task.Delay(10000);
            if (await CountBlockedAsync() == 0)
                throw new InvalidOperationException("Re-enabling the component did not restore ad blocking.");

            // A different immutable directory simulates component update; switching back simulates rollback.
            var updatedDirectory = Path.Combine(profilePath, "component-version-copy");
            CopyDirectory(extension, updatedDirectory);
            await handler.ApplyAsync(true, updatedDirectory);
            await Task.Delay(10000);
            if (await CountBlockedAsync() == 0)
                throw new InvalidOperationException("Switching to a new component directory did not activate the extension.");
            await handler.ApplyAsync(true, extension);
            await Task.Delay(10000);
            if (await CountBlockedAsync() == 0)
                throw new InvalidOperationException("Rolling back to the prior component directory did not reactivate the extension.");

            await handler.UninstallAsync();
            var afterUninstall = await core.Profile.GetBrowserExtensionsAsync();
            if (afterUninstall.Any(item => item.Id == "ddkjiahejlhfcafbddmgiahcphecmpfh")
                || !afterUninstall.Any(item => item.Id == duplicateNameExtension.Id))
                throw new InvalidOperationException("Uninstall did not remove only the pinned extension identity.");
            await duplicateNameExtension.RemoveAsync();
            Console.WriteLine("PASS: uninstall removes only the pinned extension ID and leaves a duplicate-name extension untouched.");

            await ProbeKickToolsAsync(core, kickTools, profilePath);
            Console.WriteLine("PASS: uBlock and KOMOO Kick Tools runtime probes completed.");
            exitCode = 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
        finally
        {
            form.Close();
        }
    };
    System.Windows.Forms.Application.Run(form);
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
if (!thread.Join(TimeSpan.FromMinutes(6)))
{
    Console.WriteLine("WebView2 runtime probe timed out.");
    Environment.Exit(1);
}
Console.WriteLine(exitCode == 0 ? "ADBLOCK RUNTIME PROBE PASSED" : "ADBLOCK RUNTIME PROBE FAILED");
Environment.Exit(exitCode);

static void CopyDirectory(string source, string destination)
{
    Directory.CreateDirectory(destination);
    foreach (var file in Directory.EnumerateFiles(source))
        File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
    foreach (var directory in Directory.EnumerateDirectories(source))
        CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
}


static async Task ProbeKickToolsAsync(CoreWebView2 core, string sourceDirectory, string profilePath)
{
    var testDirectory = Path.Combine(profilePath, "komoo-kick-tools-local-probe");
    CopyDirectory(sourceDirectory, testDirectory);
    var manifestPath = Path.Combine(testDirectory, "manifest.json");
    var manifest = JsonNode.Parse(await File.ReadAllTextAsync(manifestPath))!.AsObject();
    const string localMatch = "http://127.0.0.1/*";
    ((JsonArray)manifest["host_permissions"]!).Add(localMatch);
    ((JsonArray)manifest["content_scripts"]![0]!["matches"]!).Add(localMatch);
    ((JsonArray)manifest["web_accessible_resources"]![0]!["matches"]!).Add(localMatch);
    await File.WriteAllTextAsync(manifestPath, manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

    using var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    using var serverCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(120));
    var serverTask = ServeProbePagesAsync(listener, serverCancellation.Token);
    var pageUrl = $"http://127.0.0.1:{port}/";
    var handler = new WebView2ExtensionRuntimeHandler(core.Profile, "kick-tools-probe", "KOMOO Kick Tools", expectedExtensionId: "ceaempogoocdhdmhnnmpeppelgmfnbbn");

    try
    {
        await handler.ApplyAsync(true, testDirectory);
        var installedKickTools = (await core.Profile.GetBrowserExtensionsAsync())
            .SingleOrDefault(item => item.Id == "ceaempogoocdhdmhnnmpeppelgmfnbbn");
        if (installedKickTools is null || installedKickTools.Name != "KOMOO Kick Tools")
            throw new InvalidOperationException("KOMOO Kick Tools did not resolve to its pinned stable extension ID.");
        Console.WriteLine("PASS: KOMOO Kick Tools resolved by its pinned stable extension ID.");
        if (!await NavigateProbePageAsync(core, pageUrl + "?phase=enabled"))
            throw new InvalidOperationException("The local Kick Tools probe page did not load.");
        if (!await WaitForKickToolsStyleAsync(core, expected: true))
            throw new InvalidOperationException("KOMOO Kick Tools content script did not load its web-accessible feature modules.");

        await handler.ApplyAsync(false, null);
        if (!await NavigateProbePageAsync(core, pageUrl + "?phase=disabled"))
            throw new InvalidOperationException("The disabled Kick Tools probe page did not load.");
        if (!await WaitForKickToolsStyleAsync(core, expected: false))
            throw new InvalidOperationException("Disabling KOMOO Kick Tools did not stop content-script injection.");

        await handler.ApplyAsync(true, testDirectory);
        if (!await NavigateProbePageAsync(core, pageUrl + "?phase=reenabled"))
            throw new InvalidOperationException("The re-enabled Kick Tools probe page did not load.");
        if (!await WaitForKickToolsStyleAsync(core, expected: true))
            throw new InvalidOperationException("Re-enabling KOMOO Kick Tools did not restore content-script injection.");

        Console.WriteLine("PASS: KOMOO Kick Tools content script, module resources, disable, and re-enable work in WebView2.");
    }
    finally
    {
        serverCancellation.Cancel();
        listener.Stop();
        try { await serverTask; } catch (OperationCanceledException) { } catch (SocketException) { } catch (IOException) { }
        var installed = (await core.Profile.GetBrowserExtensionsAsync())
            .FirstOrDefault(x => x.Id == "ceaempogoocdhdmhnnmpeppelgmfnbbn");
        if (installed is not null)
            await installed.RemoveAsync();
    }
}

static async Task<bool> NavigateProbePageAsync(CoreWebView2 core, string url)
{
    var completed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    EventHandler<CoreWebView2NavigationCompletedEventArgs>? handler = null;
    handler = (_, e) =>
    {
        core.NavigationCompleted -= handler;
        completed.TrySetResult(e.IsSuccess);
    };
    core.NavigationCompleted += handler;
    core.Navigate(url);
    return await completed.Task.WaitAsync(TimeSpan.FromSeconds(20));
}

static async Task<bool> WaitForKickToolsStyleAsync(CoreWebView2 core, bool expected)
{
    if (!expected)
    {
        await Task.Delay(2000);
        var disabledResult = await core.ExecuteScriptAsync("document.getElementById('ukick-btn-styles') !== null");
        return !string.Equals(disabledResult.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    for (var attempt = 0; attempt < 40; attempt++)
    {
        var result = await core.ExecuteScriptAsync("document.getElementById('ukick-btn-styles') !== null");
        if (string.Equals(result.Trim(), "true", StringComparison.OrdinalIgnoreCase)) return true;
        await Task.Delay(250);
    }
    return false;
}

static async Task ServeProbePagesAsync(TcpListener listener, CancellationToken cancellationToken)
{
    var body = Encoding.UTF8.GetBytes(
        "<!doctype html><html><head><link rel='icon' href='data:,'></head><body>KOMOO Kick Tools local extension probe</body></html>");
    var header = Encoding.ASCII.GetBytes(
        $"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");

    while (!cancellationToken.IsCancellationRequested)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        using var stream = client.GetStream();
        var buffer = new byte[4096];
        var received = 0;
        while (received < buffer.Length)
        {
            var count = await stream.ReadAsync(buffer.AsMemory(received), cancellationToken);
            if (count == 0) break;
            received += count;
            if (Encoding.ASCII.GetString(buffer, 0, received).Contains("\r\n\r\n", StringComparison.Ordinal))
                break;
        }
        await stream.WriteAsync(header.AsMemory(), cancellationToken);
        await stream.WriteAsync(body.AsMemory(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
