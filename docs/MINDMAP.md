# خريطة KOMOO الحالية

> الحالة التنفيذية التفصيلية ومصدر الحقيقة: [PROJECT_STATUS.md](PROJECT_STATUS.md). الخريطة هنا لا تعني أن كل ما تحتها مكتمل.

```mermaid
mindmap
  root((KOMOO))
    أساس التطبيق
      WPF + .NET 10 + WebView2 — قائم حاليًا
      عربي وإنجليزي — موجود
      بيانات المستخدم — اختيار مسار D أو LocalAppData
      Brave-derived Chromium — tag v1.101.68 pinned، feasibility؛ غير مبني
    المتصفح
      التابات والجلسات — main
      المفضلة والسجل — main
      Memory Saver — main وPR23 refinements
      Fullscreen / Home shortcuts — main وPR23 refinements
      Browser foundation — P0 قرار معماري
    Kick
      Kick chat transport — main ومختبر على runner
      KickChatPanel — main، غير موصول بالنافذة
      Player / VOD — أغلبه لم يبدأ
      Reward/package popup — requirement، التنفيذ غير مثبت
    Updates
      Velopack Core updater — PR23
      Portable-to-MSI handoff — PR26
      MSI + profile + D: + delta integrity — PASS Build761
      Live delta apply/restart + downgrade — Build873 reached update plan; deltaCount mismatch; cache diagnostics next
      Corrupt-package recovery — لم يختبر
      Signed components — PR23، الإنتاج fail-closed
      Production signing feed — blocked
    Tools
      UsageLedger / HLS estimate — main، بلا tracker/UI
      aria2 segmented downloader — main
      Saved DownloadQueue — PR19 + PR27 merged in main؛ core فقط، UI wiring متبقية
      Subtitles / translation — لم يبدأ
      Passwords / privacy — لم يبدأ
      Upscaling / interpolation — لم يبدأ
```

