namespace Komoo.Core;

public static class Texts
{
    public static readonly IReadOnlyDictionary<string, (string Ar, string En)> All = new Dictionary<string, (string, string)>
    {
        ["back"] = ("رجوع", "Back"),
        ["forward"] = ("للأمام", "Forward"),
        ["reload"] = ("تحديث الصفحة", "Reload"),
        ["home"] = ("Kick", "Kick"),
        ["fullscreenTaskbar"] = ("ملء الشاشة مع شريط ويندوز", "Fullscreen (keep Windows taskbar)"),
        ["fullscreenImmersive"] = ("ملء الشاشة بالكامل", "Immersive fullscreen (hide taskbar)"),
        ["update"] = ("تحديث البرنامج", "Update app"),
        ["data"] = ("فولدر البيانات", "Data folder"),
        ["language"] = ("English", "عربي"),
        ["pickFolder"] = ("اختار فولدر فاضي للبيانات", "Pick an empty folder for data"),
        ["badFolder"] = ("لازم فولدر فاضي تقدر تكتب فيه، ومش جوه الفولدر الحالي.", "Pick an empty, writable folder outside the current one."),
        ["restartToMove"] = ("هيتم النقل لما تقفل البرنامج وتفتحه تاني. الفولدر القديم مش هيتمسح.", "Data moves on the next start. The old folder is not deleted."),
        ["adsOn"] = ("حجب الإعلانات: شغال", "Ad block: on"),
        ["adsOff"] = ("حجب الإعلانات: واقف", "Ad block: off"),
        ["adsTip"] = ("uBlock Origin Lite (GPL-3.0) — ممكن بعض الإعلانات تفضل ظاهرة", "uBlock Origin Lite (GPL-3.0) — some ads may still show"),
        ["cancelMove"] = ("إلغاء نقل البيانات", "Cancel data move"),
        ["moveCanceled"] = ("تم إلغاء نقل البيانات.", "The data-folder move was canceled."),
        ["moveFailed"] = ("نقل البيانات فشل. البرنامج لسه شغال على الفولدر القديم.", "Moving data failed. The old folder is still used."),
        ["fallback"] = ("فولدر البيانات مش متاح. شغال مؤقتًا على فولدر بديل.", "Data folder unavailable. Using a temporary one."),
        ["upToDate"] = ("إنت على آخر نسخة.", "You have the latest version."),
        ["updating"] = ("بينزل التحديث", "Downloading update"),
        ["updateReady"] = ("التحديث جاهز. البرنامج هيقفل ويفتح تاني. نكمل؟", "Update ready. Restart now?"),
        ["updateFailed"] = ("التحديث فشل", "Update failed"),
        ["notInstalled"] = ("التحديث شغال بس في النسخة المنزلة من صفحة الإصدارات.", "Updates work only in a released build."),
        ["noWebView"] = ("WebView2 مش متاح على الجهاز أو فشل يفتح. ثبّت Microsoft Edge WebView2 Runtime.", "WebView2 is missing or failed. Install Microsoft Edge WebView2 Runtime."),
    };

    public static string Get(string key, string language) => language == "en" ? All[key].En : All[key].Ar;
}
