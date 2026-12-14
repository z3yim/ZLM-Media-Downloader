<p align="center">
  <img src="docs/screenshots/app-icon.png" width="104" alt="ZLM Media Downloader icon">
</p>

<h1 align="center">ZLM Media Downloader</h1>

<p align="center">
  <b>Download videos and audio from YouTube, TikTok, Facebook and Instagram on Windows, in one calm screen.</b><br>
  Copy a link, see the video, choose video or audio. Free, with no ads, no subscription and no account.
</p>

<p align="center">
  <a href="https://github.com/z3yim/ZLM-Media-Downloader/releases/latest"><img src="https://img.shields.io/badge/Download_for_Windows-1.1.2-0E7C86?style=for-the-badge&logo=windows&logoColor=white" alt="Download for Windows"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/YouTube-FF0000?style=flat-square&logo=youtube&logoColor=white" alt="YouTube">
  <img src="https://img.shields.io/badge/TikTok-000000?style=flat-square&logo=tiktok&logoColor=white" alt="TikTok">
  <img src="https://img.shields.io/badge/Facebook-0866FF?style=flat-square&logo=facebook&logoColor=white" alt="Facebook">
  <img src="https://img.shields.io/badge/Instagram-E4405F?style=flat-square&logo=instagram&logoColor=white" alt="Instagram">
  <br>
  <img src="https://img.shields.io/github/v/release/z3yim/ZLM-Media-Downloader?style=flat-square&label=version" alt="Latest version">
  <img src="https://img.shields.io/badge/Windows-10_|_11_(64--bit)-0078D4?style=flat-square" alt="Windows 10 and 11, 64-bit">
  <img src="https://img.shields.io/badge/license-MIT-4c1?style=flat-square" alt="MIT licence">
</p>

<p align="center">
  <a href="#english">English</a> · <a href="#العربية">العربية</a> · <a href="#legal-disclaimer">Legal disclaimer</a>
</p>

![ZLM Media Downloader, Aurora design, dark, with a video ready to download](docs/screenshots/aurora-dark-en.png)

---

## English

### What it does
ZLM Media Downloader is a native Windows app (WPF, .NET 10). Paste or copy a link from one of the four supported
sites and the app reads it at once. It shows the picture, title, channel, length, best resolution, frame rate and
approximate size. Then one click downloads the video or the audio, with the progress shown in place.

### Features
- **One screen:** the link box, the video's details and two buttons, **Download video** and **Download audio**. Progress
  and **Cancel** show in place, then **Open file** and **Open folder**.
- **Four platforms:** YouTube, TikTok, Facebook and Instagram.
- **Three designs** in light and dark, switched at once in Settings:
  - **Aurora:** lit by the colours of the video;
  - **Mica:** the Windows 11 material;
  - **Studio:** the picture and the details side by side.
- **Arabic and English**, with a full right-to-left layout in Arabic.
- **Highest quality or Maximum compatibility:**
  - Highest quality takes the best video the site offers, 4K and 60 fps included.
  - Maximum compatibility gives an MP4 with H.264 video and AAC audio that every player opens. It is taken from the site
    when offered, and converted with FFmpeg only when the site has no H.264.
- **Detect copied links** (off by default): see [Copied links](#copied-links).
- **Minimize next to the clock** (off by default): see [Next to the clock](#next-to-the-clock).
- **Desktop popup:** see [The desktop popup](#the-desktop-popup).
- **Cleanup when you close the app:** see [Privacy and cleanup](#privacy-and-cleanup).
- **Updates you can trust:**
  - The app checks this repository's releases and verifies each installer with SHA-256 before running it.
  - The download engines can update once a day, never during a download.

### Screenshots
| Aurora, dark, English | Aurora, light, Arabic |
|---|---|
| ![Aurora dark English](docs/screenshots/aurora-dark-en.png) | ![Aurora light Arabic](docs/screenshots/aurora-light-ar.png) |
| The video's preview after the link is read: picture, channel, title, quality, frame rate and size. | The same screen in Arabic and light mode, laid out right to left. |
| **Mica, light, English** | **Mica, dark, Arabic** |
| ![Mica light English](docs/screenshots/mica-light-en.png) | ![Mica dark Arabic](docs/screenshots/mica-dark-ar.png) |
| Mica follows the Windows 11 look. | The dark Mica theme. |
| **Studio, dark, English** | **Studio, light, Arabic** |
| ![Studio dark English](docs/screenshots/studio-dark-en.png) | ![Studio light Arabic](docs/screenshots/studio-light-ar.png) |
| Studio puts a large picture beside the details. | Studio in Arabic and light mode. |
| **Downloading** | **Settings** |
| ![Download in progress](docs/screenshots/downloading-en.png) | ![Settings, English](docs/screenshots/settings-en.png) |
| Progress, size, speed and time left, with Cancel, in place. | Design, language, appearance, folder and quality in one panel. |

**The desktop popup**

| Link found | Downloading from the popup |
|---|---|
| ![Popup, English](docs/screenshots/popup-en.png) | ![Popup downloading, English](docs/screenshots/popup-progress-en.png) |
| ![Popup, Arabic](docs/screenshots/popup-ar.png) | ![Popup downloading, Arabic](docs/screenshots/popup-progress-ar.png) |

<sub>The video in the screenshots is <i>Big Buck Bunny</i>, © Blender Foundation, licensed under
<a href="https://creativecommons.org/licenses/by/3.0/">CC BY 3.0</a> (<a href="https://peach.blender.org/">peach.blender.org</a>).</sub>

### Install
1. Download `ZLM-Media-Downloader-1.1.2-setup.exe` from the [latest release](https://github.com/z3yim/ZLM-Media-Downloader/releases/latest).
2. Optional: check it against the `.sha256` file next to it:
   ```powershell
   Get-FileHash .\ZLM-Media-Downloader-1.1.2-setup.exe -Algorithm SHA256
   ```
3. Run it. It installs for your Windows account only and needs no administrator rights.
4. On the first start the app downloads its engines (yt-dlp, FFmpeg/FFprobe and Deno) and checks each one with SHA-256.

> **The installer is not digitally signed yet.** Windows SmartScreen may show "Windows protected your PC". Choose
> **More info › Run anyway**, after checking the SHA-256 if you like.

**Upgrading:** run the new installer, or use **Settings › Check for updates**. Close the app first. Your settings, engines
and downloads are kept.

### How to use
1. Copy a video link, or press **Paste** (Ctrl+V).
2. The app reads it and shows the video.
3. Press **Download video** or **Download audio** (MP3).
4. Follow the progress or press **Cancel**. When it finishes, open the file or its folder.

Files are saved to `Downloads\ZLM` unless you choose another folder in Settings.

### Copied links
Turn on **Settings › Detect copied links automatically**.
- The app listens to the Windows clipboard; it does not poll.
- It reacts only to links from the four supported sites. Plain text, pictures, other sites and the same link twice are
  ignored.
- Nothing you copy is stored.
- A link is only read, never downloaded on its own, and a running download is never interrupted.

### Next to the clock
Turn on **Settings › Minimize next to the clock**.
- The minimize button then hides the window next to the clock, where the app keeps working.
- Double-click the icon to bring the window back.
- The icon's menu has **Open ZLM Media Downloader**, **Detect copied links**, **Settings** and **Exit**.
- The close button still exits the app.

### The desktop popup
When you copy a supported link, a small card slides up at the bottom right, above the taskbar.
- **When:** whether the window is open, minimized or next to the clock.
- **What it shows:** the app's logo, the video's picture, title, platform, resolution and approximate size.
- **Download video / Download audio:** starts the download in the background without opening the main window. Progress
  and **Cancel** show in the card, then **Open file** and **Open folder**.
- **Failures:** a failed download shows the reason and **Try again**.
- **Opening the app:** click the picture or the title to open the app on that video.
- **Look:** it follows your design, theme and language.
- **Focus:** it never takes the focus from the app you are using, and it stays above other windows.
- **Hiding:**
  - it hides after 15 seconds untouched, but waits while the mouse is over it;
  - it never hides during a download;
  - closing it does not stop the download.
- **No repeats:** one card per link, up to four at a time.
- **Not a Windows notification:** it is the app's own window, so it also appears while Windows **Do not disturb** is on.
  The app reads and changes no Windows setting.
- **Turning it off:** use the three switches in **Settings › Links and notifications**: new video found, download
  finished and download failed.

### Privacy and cleanup
- No account, no telemetry, no ads.
- The network is used for the sites you download from, the engines' updates and the app's update check.
- When you close the app, it deletes its own cache, temporary files, logs and crash dumps (also at the next start, if
  Windows ended it early).
- It never touches your downloads, engines, settings or anything outside its own folder.
- Settings never hold passwords or cookies.
- Access to a browser's cookies is used only if you allow it for one download.

### Requirements
| | |
|---|---|
| **System** | Windows 10 version 1809 or later, or Windows 11, 64-bit |
| **Disk** | about 150 MB for the app, plus the engines it downloads on first start |
| **Network** | an internet connection for reading links, downloading and updates |

### Legal disclaimer
- **What it is for:** ZLM Media Downloader is meant for downloading content that you own, or that you have the rights
  holder's permission to download (for example your own uploads, or videos published under a licence that allows it).
- **Your responsibility:** you are responsible for how you use the app. That includes respecting copyright and other
  rights, each platform's terms of service, and the laws that apply where you live. Some platforms' terms do not allow
  downloading, even for personal use.
- **What the app does not do:**
  - It does not get past DRM, paywalls, passwords or private-content restrictions.
  - It uses only the access your own account already has, and only when you allow it for a download.
- **Independent software:** ZLM Media Downloader is an independent project by ZLM Software. It is not affiliated with,
  endorsed by or sponsored by YouTube, Google, TikTok, ByteDance, Facebook, Instagram or Meta.
- **No hosting:** the app does not host, store, mirror or redistribute any platform's content. It downloads what you
  ask for straight from the platform to your own PC. This repository and its releases contain no downloaded media.
- **Limits of this notice:** this disclaimer explains the intended use and the user's part. It does not remove any
  responsibility that the law places on the developer or on anyone else, and it is not legal advice.
- **Intellectual property reports:** if you believe this project, its code, its documentation or its images infringe
  your rights, [open an intellectual property report](https://github.com/z3yim/ZLM-Media-Downloader/issues/new?template=ip-report.yml). Describe the work and the material concerned, and don't
  post personal details publicly. For content hosted on GitHub itself, you can also use
  [GitHub's DMCA process](https://docs.github.com/site-policy/content-removal-policies/dmca-takedown-policy).

### Build from source
- **You need:** the .NET 10 SDK; Inno Setup 6 for the installer.
- **Build and test:** run `dotnet build` and `dotnet test` in the repository folder.
- **Installer:**
  ```powershell
  dotnet publish src/ZLM.MediaDownloader.App -c Release -r win-x64 --self-contained -o artifacts/publish/win-x64
  ISCC installer/ZLM_Media_Downloader.iss
  ```

### Licence and credits
- **ZLM Media Downloader:** © 2026 ZLM Software, released under the [MIT licence](LICENSE). It is free, with no ads and no
  subscription.
- **Engines:**
  - The app downloads them on first start from their official release pages and checks each one with SHA-256.
  - They run as separate programs.
  - They are not part of this repository or of the ZLM installer, and their own licences apply to them.
  - [yt-dlp](https://github.com/yt-dlp/yt-dlp): the yt-dlp **source code** is released under
    [The Unlicense](https://github.com/yt-dlp/yt-dlp/blob/master/LICENSE). The Windows **`yt-dlp.exe`** that the app
    downloads is a PyInstaller bundle that includes GPLv3+ code, so that executable as a combined work is licensed under
    the **GPLv3 or later** (see yt-dlp's
    [licensing notes](https://github.com/yt-dlp/yt-dlp#license) and THIRD_PARTY_LICENSES.txt).
  - [FFmpeg and FFprobe](https://ffmpeg.org/legal.html): the "gpl" Windows builds from
    [yt-dlp/FFmpeg-Builds](https://github.com/yt-dlp/FFmpeg-Builds). They are built with `--enable-gpl --enable-version3`
    (including x264 and x265), so they are licensed under the **GPL version 3 or later**; `ffmpeg -L` prints this.
    Source code: [ffmpeg.org](https://ffmpeg.org/download.html). FFmpeg is a trademark of Fabrice Bellard.
  - [Deno](https://github.com/denoland/deno): **MIT**. Deno is built on other open-source projects, such as V8 and Rust
    libraries, under their own licences.
- **Inside the installer:**
  - the .NET runtime and WPF, and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet): MIT;
  - the fonts Readex Pro and IBM Plex Sans Arabic: SIL Open Font License 1.1. Their licence texts are installed in the
    app's `licenses` folder.
  - Segoe UI and Segoe Fluent Icons come with Windows and are not included.
- **Source code only:** the test and storage project uses
  [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) (MIT), which is not part of the installer.
- **Platform logos:**
  - The YouTube, TikTok, Facebook and Instagram marks in the app are drawn from
    [Simple Icons](https://simpleicons.org) (CC0 1.0 for the drawings).
  - The README badges are served by [shields.io](https://shields.io).
  - The marks themselves remain trademarks of their owners and are used only to say which sites the app works with.
- **ZLM Software name and logo:** they identify the official project. Please don't use them to suggest that a modified
  version is official or endorsed.
- **Full texts:** [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

See [CHANGELOG.md](CHANGELOG.md) for the full history.

---

<div dir="rtl">

## العربية

### ما هو التطبيق
ZLM Media Downloader تطبيق أصلي لنظام Windows، مبني بتقنيتي WPF و.NET 10. لتنزيل الفيديو أو الصوت من YouTube وTikTok وFacebook وInstagram في واجهة واحدة هادئة:
- انسخ رابطًا أو الصقه، فيقرؤه التطبيق فورًا.
- يعرض الصورة والعنوان والقناة والمدة وأعلى دقة ومعدل الإطارات والحجم التقريبي.
- بضغطة واحدة تنزّل الفيديو أو الصوت، ويظهر التقدّم في مكانه.

التطبيق مجاني بالكامل، بدون إعلانات ولا اشتراكات ولا حساب.

### المميزات
- **واجهة واحدة:**
  - خانة الرابط وتفاصيل الفيديو وزرّان: **تنزيل فيديو** و**تنزيل صوت**؛
  - يظهر التقدّم وزر **إلغاء** في المكان نفسه، ثم **فتح الملف** و**فتح المجلد**.
- **أربع منصات:** YouTube وTikTok وFacebook وInstagram.
- **ثلاثة تصاميم** بالوضعين الفاتح والداكن، وتتبدّل فورًا من الإعدادات:
  - **Aurora:** تضيئه ألوان الفيديو؛
  - **Mica:** بمظهر Windows 11 الأصلي؛
  - **Studio:** الصورة والتفاصيل جنبًا إلى جنب.
- **العربية والإنجليزية**، والواجهة العربية كاملة من اليمين إلى اليسار.
- **أعلى جودة أو أقصى توافق:**
  - أعلى جودة تأخذ أفضل فيديو يتيحه الموقع، بما في ذلك 4K و60 إطارًا.
  - أقصى توافق ينتج MP4 بترميز H.264 وصوت AAC يعمل على أي مشغّل. يُؤخذ من الموقع إن كان متاحًا، ولا يُحوَّل بـ FFmpeg إلا إذا لم يوفّر الموقع H.264.
- **اكتشاف الروابط المنسوخة** (معطّل افتراضيًا)، **والتصغير بجانب الساعة** (معطّل افتراضيًا)، **والنافذة المنبثقة المستقلة**: كلها مشروحة في الأقسام التالية.
- **تنظيف تلقائي عند الإغلاق:** مشروح في قسم الخصوصية والتنظيف أدناه.
- **تحديثات موثوقة:**
  - يتحقق التطبيق من إصدارات هذا المستودع، ويطابق كل مثبت ببصمة SHA-256 قبل تشغيله.
  - تتحدّث المحركات مرة في اليوم، ولا تتحدّث أبدًا أثناء التنزيل.

### الصور
الصور أعلاه، في القسم الإنجليزي، من التطبيق الحقيقي:
- التصاميم الثلاثة بالوضعين الفاتح والداكن وباللغتين؛
- معاينة الفيديو بعد قراءة الرابط؛
- شريط التقدّم أثناء التنزيل؛
- الإعدادات؛
- النافذة المنبثقة وهي تعرض الفيديو ثم أثناء التنزيل.

الفيديو الظاهر فيها هو Big Buck Bunny من مؤسسة Blender، بترخيص CC BY 3.0.

| Aurora داكن | Studio فاتح بالعربية |
|---|---|
| ![Aurora](docs/screenshots/aurora-dark-en.png) | ![Studio](docs/screenshots/studio-light-ar.png) |
| **الإعدادات بالعربية** | **النافذة المنبثقة بالعربية** |
| ![الإعدادات](docs/screenshots/settings-ar.png) | ![النافذة المنبثقة](docs/screenshots/popup-ar.png) |

### التثبيت
1. نزّل `ZLM-Media-Downloader-1.1.2-setup.exe` من [أحدث إصدار](https://github.com/z3yim/ZLM-Media-Downloader/releases/latest).
2. اختياري: طابق بصمته مع ملف `.sha256` المرفق بالأمر `Get-FileHash .\ZLM-Media-Downloader-1.1.2-setup.exe -Algorithm SHA256`.
3. شغّله. يُثبَّت لحسابك في Windows فقط، ولا يحتاج صلاحيات المسؤول.
4. عند أول تشغيل ينزّل التطبيق محركاته (yt-dlp وFFmpeg/FFprobe وDeno)، ويتحقق من كل منها ببصمة SHA-256.

> **المثبت غير موقّع رقميًا حاليًا.** قد تظهر رسالة SmartScreen «Windows protected your PC». اختر **More info › Run anyway**، ويمكنك مطابقة البصمة قبل ذلك.

**الترقية:** شغّل المثبت الجديد، أو اختر **الإعدادات › التحقق من التحديثات**. أغلق التطبيق أولًا. تبقى إعداداتك ومحركاتك وتنزيلاتك كما هي.

### طريقة الاستخدام
1. انسخ رابط الفيديو أو اضغط **لصق** (Ctrl+V).
2. يقرأ التطبيق الرابط ويعرض الفيديو.
3. اضغط **تنزيل فيديو** أو **تنزيل صوت** (MP3).
4. تابع التقدّم أو اضغط **إلغاء**، وعند الاكتمال افتح الملف أو مجلده.

تُحفظ الملفات في `Downloads\ZLM` ما لم تختر مجلدًا آخر من الإعدادات.

### اكتشاف الروابط تلقائيًا
فعّل **الإعدادات › اكتشاف الروابط المنسوخة تلقائيًا**:
- يستمع التطبيق إلى حافظة Windows مباشرة، دون فحص دوري.
- لا يتفاعل إلا مع روابط المنصات الأربع، ويتجاهل النصوص العادية والصور والمواقع الأخرى وتكرار الرابط نفسه.
- لا يحفظ شيئًا مما تنسخه.
- يقرأ الرابط فقط ولا يبدأ تنزيلًا من تلقاء نفسه، ولا يقاطع أي تنزيل جارٍ.

### التصغير بجانب الساعة
فعّل **الإعدادات › التصغير بجانب الساعة**:
- يصبح زر التصغير يخفي النافذة بجانب الساعة، ويستمر التطبيق في العمل.
- انقر الأيقونة نقرًا مزدوجًا لإعادة النافذة.
- في قائمة الأيقونة: **فتح ZLM Media Downloader** و**اكتشاف الروابط** و**الإعدادات** و**خروج**.
- زر الإغلاق يُنهي التطبيق كما هو.

### النافذة المنبثقة المستقلة
عند نسخ رابط مدعوم تظهر بطاقة صغيرة أسفل يمين الشاشة، فوق شريط المهام:
- **متى تظهر:** سواء كانت الواجهة مفتوحة أو مصغّرة أو بجانب الساعة.
- **ما تعرضه:** شعار التطبيق وصورة الفيديو وعنوانه ومنصته ودقته وحجمه التقريبي.
- **تنزيل فيديو وتنزيل صوت:** يبدأ التنزيل في الخلفية دون فتح الواجهة الرئيسية. يظهر التقدّم وزر **إلغاء** داخل البطاقة، ثم **فتح الملف** و**فتح المجلد**.
- **عند الفشل:** يظهر السبب مع زر **إعادة المحاولة**.
- **فتح التطبيق:** انقر الصورة أو العنوان ليفتح التطبيق على ذلك الفيديو.
- **مظهرها:** تتبع تصميمك ووضعك ولغتك.
- **التركيز:** لا تسرق التركيز من البرنامج الذي تعمل عليه، وتبقى فوق النوافذ الأخرى.
- **الإخفاء:**
  - تختفي بعد 15 ثانية دون تفاعل، وينتظر العدّاد ما دام المؤشر فوقها؛
  - لا تختفي أثناء التنزيل؛
  - إغلاقها لا يوقف التنزيل.
- **بلا تكرار:** بطاقة واحدة لكل رابط، وحتى أربع بطاقات معًا.
- **ليست إشعار Windows:** هي نافذة خاصة بالتطبيق، لذلك تظهر حتى مع تفعيل **عدم الإزعاج**. لا يقرأ التطبيق أي إعداد من إعدادات Windows ولا يغيّره.
- **إيقافها:** من مفاتيح **الإعدادات › الروابط والإشعارات** الثلاثة: العثور على فيديو جديد، واكتمال التنزيل، وفشله.

### الخصوصية والتنظيف
- لا حساب ولا تتبّع ولا إعلانات.
- يُستخدم الإنترنت فقط للمواقع التي تنزّل منها، ولتحديث المحركات، وللتحقق من تحديثات التطبيق.
- عند الإغلاق يحذف التطبيق ذاكرته المؤقتة وملفاته المؤقتة وسجلّاته وملفات الأعطال. إن أُغلق فجأة يحذفها عند التشغيل التالي.
- لا يلمس أبدًا تنزيلاتك أو محركاته أو إعداداتك أو أي شيء خارج مجلده.
- لا تحتوي الإعدادات على كلمات مرور أو ملفات تعريف ارتباط.
- لا يُستخدم ملف تعريف الارتباط من المتصفح إلا إذا سمحت به لتنزيل بعينه.

### متطلبات التشغيل
- Windows 10 إصدار 1809 أو أحدث، أو Windows 11، بنظام 64 بت.
- نحو 150 ميغابايت للتطبيق، إضافة إلى المحركات التي ينزّلها عند أول تشغيل.
- اتصال بالإنترنت.

### إخلاء المسؤولية القانونية
- **الغرض من التطبيق:** ZLM Media Downloader مخصص لتنزيل المحتوى الذي تملكه، أو الذي لديك تصريح من صاحب حقوقه بتنزيله، مثل مقاطعك أنت أو المقاطع المنشورة بترخيص يسمح بذلك.
- **مسؤولية المستخدم:** أنت مسؤول عن طريقة استخدامك للتطبيق، ويشمل ذلك:
  - احترام حقوق النشر وسائر الحقوق؛
  - الالتزام بشروط استخدام كل منصة؛
  - الالتزام بالقوانين المعمول بها في بلدك.

  بعض المنصات لا تسمح شروطها بالتنزيل حتى للاستخدام الشخصي.
- **ما لا يفعله التطبيق:**
  - لا يتجاوز DRM ولا الاشتراكات المدفوعة ولا كلمات المرور ولا قيود المحتوى الخاص.
  - لا يستخدم إلا الصلاحيات المتاحة لحسابك أنت، وبإذنك لتنزيل بعينه.
- **تطبيق مستقل:** ZLM Media Downloader مشروع مستقل من ZLM Software، ولا يتبع YouTube أو Google أو TikTok أو ByteDance أو Facebook أو Instagram أو Meta، ولا تعتمده هذه الجهات ولا ترعاه.
- **لا استضافة للمحتوى:**
  - لا يستضيف التطبيق محتوى المنصات، ولا يخزّنه على خوادم، ولا يعيد توزيعه.
  - ينزّل ما تطلبه مباشرة من المنصة إلى جهازك.
  - لا يحتوي هذا المستودع ولا إصداراته على أي محتوى منزَّل.
- **حدود هذا الإشعار:** يوضح هذا الإشعار الغرض من التطبيق ودور المستخدم. لا يُسقط أي مسؤولية يفرضها القانون على المطوّر أو على غيره، وليس استشارة قانونية.
- **الإبلاغ عن انتهاك الملكية الفكرية:** إن رأيت أن هذا المشروع أو كوده أو توثيقه أو صوره ينتهك حقوقك، [افتح بلاغ ملكية فكرية](https://github.com/z3yim/ZLM-Media-Downloader/issues/new?template=ip-report.yml).
  - صِف العمل والمادة المعنية، ولا تنشر بياناتك الشخصية علنًا.
  - للمحتوى المستضاف على GitHub نفسه يمكنك أيضًا استخدام [إجراء DMCA الخاص بـ GitHub](https://docs.github.com/site-policy/content-removal-policies/dmca-takedown-policy).

### الحقوق والتراخيص
- **ZLM Media Downloader:** © 2026 ZLM Software، بترخيص [MIT](LICENSE)، مجاني بالكامل بلا إعلانات ولا اشتراكات.
- **المحركات:**
  - ينزّلها التطبيق عند أول تشغيل من صفحات إصداراتها الرسمية، ويتحقق من كل منها ببصمة SHA-256.
  - تعمل كبرامج منفصلة، وليست جزءًا من هذا المستودع ولا من مثبت ZLM، وتسري عليها تراخيصها الخاصة.
  - **yt-dlp:**
    - **الكود المصدري** منشور بترخيص The Unlicense.
    - ملف **`yt-dlp.exe`** الذي ينزّله التطبيق لنظام Windows حزمة PyInstaller تتضمن كودًا مرخّصًا بـ GPLv3+، لذلك يخضع هذا الملف التنفيذي، بوصفه عملًا مجمّعًا، لترخيص **GPLv3 أو أحدث**.
    - التفاصيل في [ملاحظات الترخيص لدى yt-dlp](https://github.com/yt-dlp/yt-dlp#license) وفي ملف THIRD_PARTY_LICENSES.txt.
  - **FFmpeg وFFprobe:**
    - نسخ «gpl» لنظام Windows من [yt-dlp/FFmpeg-Builds](https://github.com/yt-dlp/FFmpeg-Builds).
    - مبنية بالخيارين `--enable-gpl --enable-version3` (وتشمل x264 وx265)، لذلك ترخيصها **GPL الإصدار 3 أو أحدث**، ويعرض ذلك الأمر `ffmpeg -L`.
    - الكود المصدري على [ffmpeg.org](https://ffmpeg.org/download.html). FFmpeg علامة تجارية لـ Fabrice Bellard.
  - **Deno:** ترخيص **MIT**، وهو مبني على مشاريع مفتوحة أخرى مثل V8 ومكتبات Rust، ولكلٍّ منها ترخيصه.
- **داخل المثبت:**
  - بيئة .NET وWPF ومكتبة CommunityToolkit.Mvvm، بترخيص MIT.
  - خطّا Readex Pro وIBM Plex Sans Arabic بترخيص SIL OFL 1.1، ونصوص ترخيصهما في مجلد `licenses` داخل التطبيق.
  - خطّا Segoe UI وSegoe Fluent Icons من Windows نفسه، ولا يتضمنهما المثبت.
- **في الكود المصدري فقط:** مشروع التخزين والاختبارات يستخدم Microsoft.Data.Sqlite بترخيص MIT، ولا يدخل في المثبت.
- **شعارات المنصات:**
  - رموز YouTube وTikTok وFacebook وInstagram داخل التطبيق مأخوذة من [Simple Icons](https://simpleicons.org)، والرسوم نفسها بترخيص CC0 1.0.
  - شارات README تُعرض من خدمة shields.io.
  - تبقى الشعارات علامات تجارية لأصحابها، وتُستخدم فقط لبيان المواقع المدعومة.
- **اسم ZLM Software وشعارها:** يدلّان على المشروع الرسمي، فلا تستخدمهما للإيحاء بأن نسخة معدّلة رسمية أو معتمدة.
- **النصوص الكاملة:** في [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

</div>
