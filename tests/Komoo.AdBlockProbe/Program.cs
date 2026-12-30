// CI probe: does an unpacked uBlock Origin Lite block ad requests inside WebView2?
// Usage: probe <extension folder>. Exit 0 only if the ad loads without it and is blocked with it,
// while an ordinary script still loads.
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

const string Ad = "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js";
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

            var before = await Loads(Ad);
            Console.WriteLine($"Without extension: ad loads = {before}");

            var added = await core.Profile.AddBrowserExtensionAsync(extension);
            Console.WriteLine($"Added extension: {added.Name}, enabled = {added.IsEnabled}");
            var blocked = false;
            for (var i = 0; i < 10 && !blocked; i++)
            {
                await Task.Delay(3000);
                blocked = !await Loads(Ad);
            }
            var normal = await Loads(Normal);
            Console.WriteLine($"With extension: ad blocked = {blocked}, normal script loads = {normal}");
            exit = before && blocked && normal ? 0 : 1;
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
