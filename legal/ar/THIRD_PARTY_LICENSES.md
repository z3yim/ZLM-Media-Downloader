# ZLM Media Downloader — تراخيص الأطراف الثالثة

الإصدار 1.2 · تاريخ السريان 2026-12-17
Copyright © 2026 ZLM Software

ZLM Media Downloader برنامج حر بترخيص MIT (ملف LICENSE في مجلد التطبيق). ويستخدم المكونات التالية، ويبقى كل منها خاضعًا لترخيصه الخاص، ولا شيء في شروط استخدام التطبيق يقيّد الحقوق التي تمنحها تلك التراخيص. والإشعارات الكاملة في الملف THIRD-PARTY-NOTICES.txt والمجلد licenses، وكلاهما في مجلد تثبيت التطبيق.

## مضمَّنة في التطبيق

- **بيئة تشغيل .NET 10.0.16 وWPF، ومعها مظهر Fluent** (مضمّنة لأن التطبيق مستقل بذاته) — معظم ملفاتها: Copyright (c) .NET Foundation and Contributors. ترخيص MIT (licenses\DOTNET-LICENSE.txt). وإشعارات الشيفرة مفتوحة المصدر داخل بيئة التشغيل في الملف licenses\DOTNET-THIRD-PARTY-NOTICES.txt. https://github.com/dotnet/runtime و https://github.com/dotnet/wpf
- **ملفات .NET الخاضعة لترخيص مكتبة Microsoft .NET** — coreclr.dll وMicrosoft.DiaSymReader.Native.amd64.dll وPresentationNative_cor3.dll وvcruntime140_cor3.dll وwpfgfx_cor3.dll. شروط ترخيص Microsoft لمكتبة Microsoft .NET. https://dotnet.microsoft.com/dotnet_library_license.htm
- **الملف D3DCompiler_47_cor3.dll** (جزء من WPF) — شروط ترخيص Microsoft Windows SDK (الشيفرة القابلة للتوزيع). https://learn.microsoft.com/legal/windows-sdk/license
- **عن ملفات Microsoft** — تحديد ترخيص كل ملف من ملفات .NET مأخوذ من قائمة Microsoft نفسها: https://github.com/dotnet/core/blob/main/license-information-windows.md. وتضم ZLM Software هذه الملفات دون تعديل وجزءًا من التطبيق فقط، وتُبقي إشعارات Microsoft فيها. وMicrosoft لا تصنع ZLM Media Downloader ولا تؤيده ولا تدعمه.
- **CommunityToolkit.Mvvm 8.4.2** — Copyright (c) .NET Foundation and Contributors. ترخيص MIT. https://github.com/CommunityToolkit/dotnet
- **خط Readex Pro** (خط تصميم Aurora) — Copyright 2018 The Readex Pro Project Authors. ترخيص SIL Open Font License 1.1، والاسم المحجوز للخط "RevReading Lexend" (licenses\OFL-ReadexPro.txt). وقد وُلّدت الأوزان الثابتة من الخط المتغير، وتبقى بالترخيص نفسه. https://github.com/ThomasJockin/readexpro
- **خط IBM Plex Sans Arabic** (خط تصميم Studio) — Copyright 2017 IBM Corp. ترخيص SIL Open Font License 1.1، والاسم المحجوز للخط "Plex" (licenses\OFL-IBMPlexSansArabic.txt). https://github.com/IBM/plex
- **Inno Setup 6.7.3** (برنامج التثبيت والإزالة) — Copyright (C) 1997-2026 Jordan Russell. Portions Copyright (C) 2000-2026 Martijn Laan. ترخيص Inno Setup License. https://jrsoftware.org/files/is/license.txt

## أسماء المواقع

يذكر التطبيق أسماء YouTube وTikTok وFacebook وInstagram نصًا عاديًا، فقط لبيان المواقع التي يعمل معها، ولا يضم شعاراتها ولا يعرضها. وهذه الأسماء علامات تجارية لأصحابها.

## ينزّلها التطبيق عند أول استخدام (ليست في المثبّت)

ينزّل التطبيق هذه البرامج مباشرة من إصداراتها الرسمية على GitHub، ويتحقق من بصمة SHA-256 المنشورة، ويحفظها في مجلد بياناته. وهي تعمل برامجَ منفصلة، ولا تضمّها ZLM Software إلى مثبّتها أو شيفرتها المصدرية. وشيفرتها المصدرية متاحة من مشاريعها عبر الروابط أدناه.

- **yt-dlp** (الملف yt-dlp.exe، إصدار Windows) — من github.com/yt-dlp/yt-dlp (المستقر) أو github.com/yt-dlp/yt-dlp-nightly-builds (الليلي، إن فعّلته). الشيفرة المصدرية بترخيص The Unlicense (ملك عام). أما yt-dlp.exe لنظام Windows فحزمة PyInstaller تضم شيفرة بترخيص GPLv3+، لذا يخضع هذا الملف التنفيذي بوصفه عملًا مركّبًا لرخصة GNU العمومية الإصدار 3 أو أحدث. ويضم أيضًا Python وmutagen (GPL-2.0-or-later) ومكونات أخرى مذكورة في الملف THIRD_PARTY_LICENSES.txt في شيفرة yt-dlp المصدرية. https://github.com/yt-dlp/yt-dlp#license
- **FFmpeg وFFprobe** (إصدارات "gpl") — من github.com/yt-dlp/FFmpeg-Builds. مبنية بالخيارين --enable-gpl و--enable-version3 (ومنها libx264 وlibx265)، لذا تخضع لرخصة GNU العمومية الإصدار 3 أو أحدث (يطبع الأمر "ffmpeg -L" نص الترخيص). الشيفرة المصدرية: https://ffmpeg.org/download.html و https://github.com/FFmpeg/FFmpeg. وFFmpeg علامة تجارية لـ Fabrice Bellard.
- **Deno** — من github.com/denoland/deno. Copyright (c) the Deno authors. ترخيص MIT. ويعتمد Deno على مشاريع مفتوحة المصدر أخرى، مثل V8 وحزم Rust، بتراخيصها الخاصة. https://github.com/denoland/deno

## يوفّرها Windows (غير مضمَّنة)

- **خطا Segoe UI وSegoe Fluent Icons** — يستخدمهما تصميم Mica وأزرار النافذة. ويأتيان مع Windows، ولا يضمّهما التطبيق.

## في الشيفرة المصدرية فقط (ليست في التطبيق)

- **Microsoft.Data.Sqlite** (مشروع التخزين والاختبارات) — Copyright (c) .NET Foundation and Contributors. ترخيص MIT. https://github.com/dotnet/efcore

ZLM Media Downloader · تراخيص الأطراف الثالثة · الإصدار 1.2 · Copyright © 2026 ZLM Software
