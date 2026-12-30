# KOMOO — الحالة التنفيذية الموحدة
آخر مراجعة: 2026-12-30 11:58 +02:00

**قاعدة التنفيذ:** ChatGPT هو المسؤول التقني والتنفيذي. لا ننتظر Claude؛ إذا توقف أو لم يرد نكمل بدونه. لا ننتظر CI دون عمل موازٍ. لا نرسل للمستخدم نسخًا تجريبية متكررة؛ الإصدار الذي سنطلب اختباره هو Release واحد متكامل.

## الحالة الحالية

- **main:** PR #19 وPR #27 تم دمجهما. نواة DownloadQueue موجودة ومختبرة.
- **PR #23:** مرشح التكامل الأساسي (المتصفح، إدارة المكونات، تجربة الواجهة) — Draft، لم يدمج.
- **PR #26:** تحديث التطبيق من Portable إلى MSI مُدار، ثم اختبار التحديث الفعلي وإعادة التشغيل والرجوع — Draft فوق #23.
- **PR #31:** دفعة واحدة تضم نافذة Kick Chat للقراءة فقط (مع تعبئة القناة تلقائيًا) + نافذة Download Manager وaria2 الموثق ببصمة SHA-256 — Draft مباشرة فوق #23.
- **PR #28:** مغلق؛ كل كوده مضمّن في #31. PR #29 و#30 مغلقان أيضًا كنسخ سابقة من Download Manager.
- **PR #29 و#30:** مغلقان لأن #31 حل محلهما؛ لا نعيد العمل فيهما.

## اختبارات CI المفتوحة

| المسار | آخر تشغيل | الحالة الحالية |
|---|---:|---|
| تحديث MSI ثم v2→v3 delta ثم rollback | Build #52727517243 | يعمل؛ حاليًا عند uBOL probe قبل اختبار الترقية الحية |
| Kick Chat | Build #52729297334 (combined PR31) | في الانتظار؛ يشمل app-side logging وAutomationId diagnostics بعد فشل اكتشاف النافذة في التشغيل السابق |
| Combined Kick + Download Manager | Build #52729297334 | في الانتظار |
| Download Manager UI | Real App #52728852193 | يعمل على head سابق؛ لا يُعتمد كقبول نهائي |
| Download Engine | #52728852266 | PASS على head سابق؛ الكود الأساسي لم يتغير في آخر تعديلات الواجهة |

ملاحظة مهمة لاختبار التحديث: أول تحديث بعد تثبيت MSI قد يكون Full إذا لم يحتفظ MSI بحزمة الأساس محليًا؛ هذا مقبول لمرة الانتقال. الاختبار الآن يقبل Full أو Delta في خطوة v1→v2، لكنه يشترط Delta حقيقية في v2→v3، ثم يختبر الرجوع v3→v1. لم نثبت نجاح التحديث الحي بعد.

## خطة الإصدار

1. إكمال CI وإصلاح أي فشل في #26 و#28 و#31، دون مطالبة المستخدم بتنزيل Artifacts الاختبارية.
2. دمج #28 ثم #31 في فرع #23 بعد نجاح الاختبارات، ثم إعادة اختبار #26 على الشجرة النهائية.
3. مراجعة #23 و#26 ودمج الدفعة المتكاملة إلى main.
4. حسم بوابة أساس المتصفح أولًا: المستخدم طلب Brave/Chromium open-source foundation. لا ننشر WebView2 باعتباره النسخة النهائية؛ إما إكمال feasibility/migration إلى Brave-derived build أو أخذ موافقة صريحة من المستخدم على Release انتقالي واضح أنه WebView2.
5. بعد حسم ذلك فقط، رفع VERSION من 0.1.1 إلى 0.2.0، كتابة ملاحظات الإصدار، ثم نشر GitHub Release رسمي واحد يحوي MSI وPortable ZIP وملفات Velopack المناسبة.
6. فحص أصول الإصدار والبصمات وإثبات أن التحديث من الإصدار السابق يعمل قبل تسليم رابط الإصدار.
7. بعدها فقط نطلب من المستخدم دورة اختبار واحدة على النسخة الرسمية.

## متطلبات لم تُحل بعد — لا ندّعي اكتمالها

- **توقيع تحديثات المكونات:** المحرك والواجهة موجودان، لكن الـProduction feed يظل مغلقًا لحين تثبيت Public Key المطابق وتوفير Private PEM كـGitHub Actions Secret باسم `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`. لا نضع المفتاح الخاص داخل المستودع.
- **أساس المتصفح:** النسخة الحالية تستخدم WebView2 (محرك Chromium الخاص بـMicrosoft Edge)، وليست Brave مبنية من مصدر Brave. مصدر Brave الرسمي يجلب Chromium وتاريخه وحجمه عشرات الجيجابايت ويحتاج بيئة بناء Windows مخصصة؛ لذلك لا نصف النسخة الحالية بأنها Brave-based. نُبقي هذا فرقًا معماريًا واضحًا ولا نخفيه في وصف الإصدار.
- **Rollback للتطبيق الأساسي بعد تلف الحزمة:** مسار الرجوع اليدوي في الاختبار مختلف عن زر استرجاع إنتاجي؛ لا ندّعي وجود زر إنتاجي قبل بنائه واختباره.
- **اختبار جهاز المستخدم:** CI يثبت تشغيل Windows runner فقط، ولا يثبت تجربة فعلية على جهاز المستخدم أو Kick live playback.

## قواعد العمل

- لا ننتظر Claude ولا ندّعي أنه يواصل العمل في الخلفية.
- إذا كان اختبار واحد يعمل، ننجز مهامًا مستقلة بالتوازي.
- لا ندمج PR قبل مراجعة diff ونتائج exact-head CI.
- لا ننشر Test Release أو نسخة صغيرة لكل تعديل.
- لا نقول «جاهز» إلا بعد نجاح البناء، اختبار التطبيق الفعلي، إنشاء أصول الإصدار، والتحقق من رابط الإصدار النهائي.


## 2026-12-30 — active integrated batch (PR #32)
1. Finish exact-head Windows Build, Real app, and Download engine CI. Earlier failure in runs 52730547591 / 52730547571 was a brittle aria2 version assertion; corrected by capturing native exit code before comparing the exact version string. The download-engine test run 52730547588 passed.
2. PR #32 removes the incorrect standalone Kick Chat window and connects the Download Manager to the existing toolbar; do not merge/release until all current checks pass and review is complete.
3. Complete the uKick-based KOMOO Kick Tools integration in PR #32. The pinned Apache-2.0 package is trimmed to remove background/native-messaging/remote-sync surfaces, installs through WebView2, and has a persisted `K+` enable/disable toggle. KOMOO's own playback bridge handles quality/volume/VOD memory and safe Daily Reward dialog auto-open. Run exact-head Windows validation, then live Kick checks; weekly/event/Drops popup detection remains open.
4. Keep Kick's native chat as the only chat surface. Do not add a separate chat window, chat service, Pusher transport, or duplicate message UI. Validate the in-page uKick-derived controls on live Kick before claiming completion.
5. Component updater production signing/feed is still fail-closed pending a pinned public key, Actions private-key secret, and signed feed. No user test until the integrated original app is stable and the update path is proven.
