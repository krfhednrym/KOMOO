// CI probe: does an unpacked uBlock Origin Lite block ad requests inside WebView2?
// Usage: probe <extension folder>. Exit 0 only if the ad loads without it and is blocked with it,
// while an ordinary script still loads.
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// uBO may swap some well-known ad scripts for empty stubs (which still "load"), so try several.
string[] ads =
[
    "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js",
    "https://pagead2.googlesyndication.com/pagead/show_ads.js",
    "https://cdn.taboola.com/libtrc/unip/1/tfa.js",
    "https://static.criteo.net/js/ld/ld.js",
    "https://c.amazon-adsystem.com/aax2/apstag.js",
];
const string Normal = "https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js";
var extension = Path.GetFullPath(args[0]);
var exit = 1;

var thread = new Thread(() =>
{
    var form = new Form { Width = 800, Height = 600 };
    var web = new WebView2 { Dock = DockStyle.Fill };
    form.Controls.Add(web);
    form.Load += async (_, _) =>
    {
        try
        {
            var profile = Directory.CreateTempSubdirectory("komoo-probe").FullName;
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            var environment = await CoreWebView2Environment.CreateAsync(null, profile, options);
            await web.EnsureCoreWebView2Async(environment);
            var core = web.CoreWebView2;
            Console.WriteLine("Runtime " + environment.BrowserVersionString);

            async Task<bool> Loads(string url)
            {
                var done = new TaskCompletionSource();
                void Completed(object? s, CoreWebView2NavigationCompletedEventArgs e) => done.TrySetResult();
                core.NavigationCompleted += Completed;
                core.Navigate("https://example.com/?" + Guid.NewGuid());
                await done.Task.WaitAsync(TimeSpan.FromSeconds(30));
                core.NavigationCompleted -= Completed;
                var script = $"new Promise(r=>{{const s=document.createElement('script');s.onload=()=>r(true);s.onerror=()=>r(false);s.src='{url}?'+Date.now();document.head.appendChild(s)}})";
                var json = await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",
                    System.Text.Json.JsonSerializer.Serialize(new { expression = script, awaitPromise = true, returnByValue = true }));
                return System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("result").GetProperty("value").GetBoolean();
            }

            var reachable = new List<string>();
            foreach (var ad in ads)
                if (await Loads(ad)) reachable.Add(ad);
            Console.WriteLine($"Without extension: {reachable.Count}/{ads.Length} ad scripts load");

            var added = await core.Profile.AddBrowserExtensionAsync(extension);
            Console.WriteLine($"Added extension: {added.Name}, enabled = {added.IsEnabled}");
            await Task.Delay(15000);
            var blocked = 0;
            foreach (var ad in reachable)
            {
                var loads = await Loads(ad);
                if (!loads) blocked++;
                Console.WriteLine($"With extension: {(loads ? "loads  " : "BLOCKED")} {ad}");
            }
            var normal = await Loads(Normal);
            Console.WriteLine($"Blocked {blocked}/{reachable.Count}, normal script loads = {normal}");
            exit = blocked > 0 && normal ? 0 : 1;
        }
        catch (Exception e) { Console.WriteLine(e); }
        finally { form.Close(); }
    };
    Application.Run(form);
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join(TimeSpan.FromMinutes(4));
Console.WriteLine(exit == 0 ? "PROBE PASSED" : "PROBE FAILED");
Environment.Exit(exit);
