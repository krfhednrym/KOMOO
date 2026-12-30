using System.Net;
using System.Text;
using Komoo.Core;

namespace Komoo.App;

internal static class HomePage
{
    public static string Build(string language, IReadOnlyList<HomeShortcut>? shortcuts = null)
    {
        var arabic = language == "ar";
        var html = """
<!doctype html>
<html lang="__LANG__" dir="__DIR__">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>KOMOO Home</title>
<style>
:root{color-scheme:dark;font-family:Segoe UI,Arial,sans-serif;background:#0f1b2d;color:#e6edf7}
*{box-sizing:border-box}
body{margin:0;min-height:100vh;display:grid;place-items:center;padding:32px;background:radial-gradient(ellipse at 50% 35%,#1b3553 0,#0f1b2d 58%)}
main{width:min(760px,100%);text-align:center}
.logo{font-size:clamp(42px,8vw,72px);font-weight:800;letter-spacing:5px;color:#22c7f2;margin:0}
h1{font-size:24px;margin:12px 0 8px}
p{color:#aabbd0;margin:0 0 30px}
form{display:flex;gap:8px;padding:8px;background:#182740;border:1px solid #294361;border-radius:12px;box-shadow:0 12px 40px #0005}
input{flex:1;min-width:0;border:0;outline:0;background:transparent;color:#e6edf7;font-size:16px;padding:10px}
button{border:0;border-radius:8px;padding:0 20px;background:#087fa4;color:white;font-size:15px;cursor:pointer}
h2{font-size:15px;font-weight:600;color:#aabbd0;margin:34px 0 14px}
.links{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px}
a{display:flex;align-items:center;justify-content:center;min-height:76px;text-decoration:none;color:#e6edf7;background:#182740;border:1px solid #294361;border-radius:10px;transition:border-color .15s,transform .15s}
a:hover{border-color:#22c7f2;transform:translateY(-2px)}
@media(max-width:520px){.links{grid-template-columns:repeat(2,minmax(0,1fr))}}
</style>
</head>
<body>
<main>
<div class="logo">KOMOO</div>
<h1>__HEADING__</h1>
<p>__SUBTITLE__</p>
<form action="https://www.google.com/search" method="get">
<input name="q" type="search" placeholder="__PLACEHOLDER__" aria-label="__SEARCH_LABEL__" autofocus>
<button type="submit">__SEARCH_LABEL__</button>
</form>
<h2>__SHORTCUTS__</h2>
<div class="links">
__LINKS__
</div>
</main>
</body>
</html>
""";

        return html
            .Replace("__LANG__", arabic ? "ar" : "en")
            .Replace("__DIR__", arabic ? "rtl" : "ltr")
            .Replace("__HEADING__", arabic ? "أهلاً بيك في KOMOO" : "Welcome to KOMOO")
            .Replace("__SUBTITLE__", arabic ? "ابحث على الإنترنت أو افتح موقعك المفضل" : "Search the web or open one of your favorite sites")
            .Replace("__PLACEHOLDER__", arabic ? "اكتب كلمة للبحث أو الصق رابط..." : "Search or paste a web address...")
            .Replace("__SEARCH_LABEL__", arabic ? "بحث" : "Search")
            .Replace("__SHORTCUTS__", arabic ? "اختصارات سريعة" : "Quick shortcuts")
            .Replace("__LINKS__", BuildShortcutLinks(shortcuts, arabic));

    }

    private static string BuildShortcutLinks(IReadOnlyList<HomeShortcut>? shortcuts, bool arabic)
    {
        var entries = shortcuts is { Count: > 0 } ? shortcuts : HomeShortcut.Defaults();
        var html = new StringBuilder();
        foreach (var item in entries.Take(100))
        {
            if (!Uri.TryCreate(item.Url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                continue;
            var title = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(item.Title) ? uri.Host : item.Title);
            var url = WebUtility.HtmlEncode(uri.AbsoluteUri);
            html.Append("<a href=\"").Append(url).Append("\">").Append(title).Append("</a>");
        }
        return html.ToString();
    }
}
