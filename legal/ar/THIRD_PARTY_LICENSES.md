# ZLM Media Downloader — تراخيص الأطراف الثالثة

الإصدار 1.6 · تاريخ السريان 2027-01-02
Copyright © 2026-2027 ZLM Software

ZLM Media Downloader برنامج حر بترخيص MIT (ملف LICENSE في مجلد التطبيق). ويستخدم المكونات التالية، ويبقى كل منها خاضعًا لترخيصه الخاص، ولا شيء في شروط استخدام التطبيق يقيّد الحقوق التي تمنحها تلك التراخيص. والإشعارات الكاملة في الملف THIRD-PARTY-NOTICES.txt والمجلد licenses، وكلاهما في مجلد تثبيت التطبيق.

## مضمَّنة في التطبيق

- **بيئة تشغيل .NET 10.0.16 وWPF، ومعها مظهر Fluent** (مضمّنة لأن التطبيق مستقل بذاته) — معظم ملفاتها: Copyright (c) .NET Foundation and Contributors. ترخيص MIT (licenses\DOTNET-LICENSE.txt). وإشعارات الشيفرة مفتوحة المصدر داخل بيئة التشغيل في الملف licenses\DOTNET-THIRD-PARTY-NOTICES.txt. https://github.com/dotnet/runtime و https://github.com/dotnet/wpf
- **ملفات .NET الخاضعة لترخيص مكتبة Microsoft .NET** — coreclr.dll وMicrosoft.DiaSymReader.Native.amd64.dll وPresentationNative_cor3.dll وvcruntime140_cor3.dll وwpfgfx_cor3.dll. شروط ترخيص Microsoft لمكتبة Microsoft .NET. https://dotnet.microsoft.com/dotnet_library_license.htm
- **الملف D3DCompiler_47_cor3.dll** (جزء من WPF) — شروط ترخيص Microsoft Windows SDK (الشيفرة القابلة للتوزيع). https://learn.microsoft.com/legal/windows-sdk/license
- **عن ملفات Microsoft** — تحديد ترخيص كل ملف من ملفات .NET مأخوذ من قائمة Microsoft نفسها: https://github.com/dotnet/core/blob/main/license-information-windows.md. وتضم ZLM Software هذه الملفات دون تعديل وجزءًا من التطبيق فقط، وتُبقي إشعارات Microsoft فيها. وMicrosoft لا تصنع ZLM Media Downloader ولا تؤيده ولا تدعمه.
- **CommunityToolkit.Mvvm 8.4.2** — Copyright (c) .NET Foundation and Contributors. ترخيص MIT. https://github.com/CommunityToolkit/dotnet
- **Microsoft.Web.WebView2 1.0.4370.26** (يعرض صفحة تسجيل الدخول الخاصة بالموقع) — Copyright (C) Microsoft Corporation. All rights reserved. ترخيص BSD 3-Clause (licenses\WEBVIEW2-LICENSE.txt، والإشعارات في licenses\WEBVIEW2-NOTICE.txt). https://www.nuget.org/packages/Microsoft.Web.WebView2
- **خط Alexandria 5.100** (خط الواجهة) — Copyright 2022 The Alexandria Project Authors. ترخيص SIL Open Font License 1.1 (licenses\OFL-Alexandria.txt). مضمّن دون تعديل. https://github.com/Gue3bara/Alexandria
- **خط JetBrains Mono** (للأرقام في نافذة التثبيت والإزالة فقط) — Copyright 2020 The JetBrains Mono Project Authors. ترخيص SIL Open Font License 1.1 (licenses\OFL-JetBrainsMono.txt). مضمّن دون تعديل. https://github.com/JetBrains/JetBrainsMono
- **Simple Icons 16.42.0** (رسوم العلامات على روابط صفحات ZLM Software نفسها) — ترخيص CC0 1.0. والعلامات نفسها ملك لأصحابها. https://github.com/simple-icons/simple-icons
- **Inno Setup 7.1.1** (برنامج التثبيت والإزالة) — Copyright (C) 1997-2026 Jordan Russell. Portions Copyright (C) 2000-2026 Martijn Laan. ترخيص Inno Setup License. https://jrsoftware.org/files/is/license.txt

## أسماء المواقع

يذكر التطبيق أسماء YouTube وTikTok وFacebook وInstagram نصًا عاديًا، فقط لبيان المواقع التي يعمل معها، بجانب أيقونات أصلية من رسم ZLM Software لا شعاراتها. ولا تظهر علامات YouTube وInstagram وTikTok وTelegram إلا على روابط صفحات ZLM Software نفسها هناك (الإعدادات، «تواصل معي»). والأسماء والعلامات ملك لأصحابها.

## ينزّلها التطبيق عند أول استخدام (ليست في المثبّت)

ينزّل التطبيق هذه البرامج مباشرة من إصداراتها الرسمية على GitHub، ويتحقق من بصمة SHA-256 المنشورة، ويحفظها في مجلد بياناته. وهي تعمل برامجَ منفصلة، ولا تضمّها ZLM Software إلى مثبّتها أو شيفرتها المصدرية. وشيفرتها المصدرية متاحة من مشاريعها عبر الروابط أدناه.

- **yt-dlp** (الملف yt-dlp.exe، إصدار Windows) — من github.com/yt-dlp/yt-dlp (المستقر) أو github.com/yt-dlp/yt-dlp-nightly-builds (الليلي، إن فعّلته). الشيفرة المصدرية بترخيص The Unlicense (ملك عام). أما yt-dlp.exe لنظام Windows فحزمة PyInstaller تضم شيفرة بترخيص GPLv3+، لذا يخضع هذا الملف التنفيذي بوصفه عملًا مركّبًا لرخصة GNU العمومية الإصدار 3 أو أحدث. ويضم أيضًا Python وmutagen (GPL-2.0-or-later) ومكونات أخرى مذكورة في الملف THIRD_PARTY_LICENSES.txt في شيفرة yt-dlp المصدرية. https://github.com/yt-dlp/yt-dlp#license
- **FFmpeg وFFprobe** (إصدارات "gpl") — من github.com/yt-dlp/FFmpeg-Builds. مبنية بالخيارين --enable-gpl و--enable-version3 (ومنها libx264 وlibx265)، لذا تخضع لرخصة GNU العمومية الإصدار 3 أو أحدث (يطبع الأمر "ffmpeg -L" نص الترخيص). الشيفرة المصدرية: https://ffmpeg.org/download.html و https://github.com/FFmpeg/FFmpeg. وFFmpeg علامة تجارية لـ Fabrice Bellard.
- **Deno** — من github.com/denoland/deno. Copyright (c) the Deno authors. ترخيص MIT. ويعتمد Deno على مشاريع مفتوحة المصدر أخرى، مثل V8 وحزم Rust، بتراخيصها الخاصة. https://github.com/denoland/deno

## يوفّرها Windows (غير مضمَّنة)

- **بيئة Microsoft Edge WebView2 Runtime** — تستخدمها نافذة تسجيل الدخول فقط. وهي جزء من Windows 11 (ومن Microsoft Edge على Windows 10)، ولا يثبّتها التطبيق ولا ينزّلها.

## في الشيفرة المصدرية فقط (ليست في التطبيق)

- **Microsoft.Data.Sqlite** (مشروع التخزين والاختبارات) — Copyright (c) .NET Foundation and Contributors. ترخيص MIT. https://github.com/dotnet/efcore

ZLM Media Downloader · تراخيص الأطراف الثالثة · الإصدار 1.6 · Copyright © 2026-2027 ZLM Software
