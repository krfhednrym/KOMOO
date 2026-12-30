using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
// Integration probe for the real KOMOO WebView2 extension runtime adapter.
// Usage: dotnet run --project tests/Komoo.AdBlockProbe -- <unpacked uBOL folder>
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
var extension = Path.GetFullPath(args[0]);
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

            var handler = new WebView2ExtensionRuntimeHandler(core.Profile, "adblock", "uBlock Origin Lite");
            await handler.ApplyAsync(true, extension);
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

            Console.WriteLine("PASS: live enable, disable, re-enable, version switch, and rollback all work in WebView2.");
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
