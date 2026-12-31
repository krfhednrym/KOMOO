// CI probe: does the unmodified TubeSize extension measure traffic inside WebView2?
// Usage: probe <extension folder>. Exit 0 only if its dashboard reports the 5 MB transfer.
using System.Net;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

const string Site = "http://localhost:8765/";
var extension = Path.GetFullPath(args[0]);
var exit = 1;

var server = new HttpListener();
server.Prefixes.Add(Site);
server.Start();
_ = Task.Run(async () =>
{
    while (server.IsListening)
    {
        var context = await server.GetContextAsync();
        var big = context.Request.Url!.AbsolutePath == "/big.bin";
        var body = big ? new byte[5 * 1024 * 1024]
            : "<h1>probe</h1><script>fetch('/big.bin').then(r=>r.arrayBuffer()).then(()=>document.title='done')</script>"u8.ToArray();
        context.Response.ContentType = big ? "application/octet-stream" : "text/html";
        context.Response.ContentLength64 = body.Length;
        await context.Response.OutputStream.WriteAsync(body);
        context.Response.Close();
    }
});

var thread = new Thread(() =>
{
    var form = new Form { Width = 1100, Height = 800 };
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

            var added = await core.Profile.AddBrowserExtensionAsync(extension);
            Console.WriteLine($"Added extension: {added.Name} {added.Id}, enabled = {added.IsEnabled}");
            await Task.Delay(8000); // let the service worker register its listeners

            async Task Go(string url)
            {
                var done = new TaskCompletionSource();
                void Completed(object? s, CoreWebView2NavigationCompletedEventArgs e) => done.TrySetResult();
                core.NavigationCompleted += Completed;
                core.Navigate(url);
                await done.Task.WaitAsync(TimeSpan.FromSeconds(30));
                core.NavigationCompleted -= Completed;
            }
            async Task<string> Text(string script) =>
                JsonSerializer.Deserialize<string>(await core.ExecuteScriptAsync(script)) ?? "";

            await Go(Site);
            for (var i = 0; i < 30 && await Text("document.title") != "done"; i++) await Task.Delay(1000);
            Console.WriteLine("Page transfer finished: " + (await Text("document.title") == "done"));
            await Task.Delay(8000); // TubeSize saves every 3 seconds

            await Go($"chrome-extension://{added.Id}/dashboard.html");
            await Task.Delay(5000);
            var text = await Text("document.body.innerText");
            Console.WriteLine("--- dashboard ---\n" + text);
            await using (var png = File.Create("probe-dashboard.png"))
                await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, png);
            exit = text.Contains("5.24 MB") || text.Contains("5 MB") ? 0 : 1;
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
