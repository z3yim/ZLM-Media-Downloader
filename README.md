<div align="center">

<img src="docs/screenshots/app-icon.png" width="112" alt="ZLM Media Downloader icon">

# ZLM Media Downloader

**Download videos and audio from YouTube, TikTok, Facebook and Instagram, and Instagram photos, on Windows, in one calm screen.**<br>
Copy a link, see what it holds, choose video, audio or photos. Free, with no ads, no subscription and no account.

<p dir="rtl" lang="ar"><b>نزّل الفيديو والصوت من YouTube وTikTok وFacebook وInstagram، وصور Instagram، على Windows في واجهة واحدة هادئة، مجانًا وبلا إعلانات ولا اشتراك ولا حساب.</b></p>

[![Version](https://img.shields.io/github/v/release/z3yim/ZLM-Media-Downloader?style=flat-square&label=version&color=0E7C86)](https://github.com/z3yim/ZLM-Media-Downloader/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-555555?style=flat-square)](LICENSE)
[![Windows](https://img.shields.io/badge/Windows-10_%7C_11_x64-0078D4?style=flat-square&logo=windows&logoColor=white)](#requirements)
[![Updates](https://img.shields.io/badge/updates-signed_%2B_SHA--256-2EA44F?style=flat-square)](#security)

<img src="https://img.shields.io/badge/YouTube-FF0000?style=flat-square" alt="YouTube">
<img src="https://img.shields.io/badge/TikTok-000000?style=flat-square" alt="TikTok">
<img src="https://img.shields.io/badge/Facebook-0866FF?style=flat-square" alt="Facebook">
<img src="https://img.shields.io/badge/Instagram-E4405F?style=flat-square" alt="Instagram">

[![Download for Windows](https://img.shields.io/badge/%E2%AC%87_Download_for_Windows-1.2.0-0A5C63?style=for-the-badge&logo=windows&logoColor=white&labelColor=0E7C86)](https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v1.2.0/ZLM-Media-Downloader-1.2.0-setup.exe)

[English](#english) · [العربية](#arabic) · [Legal disclaimer](#legal-disclaimer) · [Security](#security)

</div>

![ZLM Media Downloader, dark, with a video ready to download](docs/screenshots/ready-dark-en.png)

---

<a id="english"></a>

## English

> [!IMPORTANT]
> **New in 1.2.0:** a new design, **The Stage**: what you copied fills the window, whole and in its own light, with its title and keys
> on the floor below. The popup, Settings and the messages follow it, and so does a new Setup in a window of its own. Everything 1.1.12 does is still there.
> If your copy says the public release channel is not set up, install 1.2.0 once from the button above; later updates
> then install from inside the app. Updates stay signed and checked with SHA-256.

### What it does
ZLM Media Downloader is a native Windows app (WPF, .NET 10). Paste or copy a link from one of the four supported
sites and the app reads it at once. It shows the picture, title, channel, length, best resolution, frame rate and
approximate size. Then one click downloads the video or the audio, with the progress shown in place.

### Features

| Feature | What it does |
|---|---|
| **One screen** | The whole picture on the stage, never cropped, and below it the details and two buttons, **Download video** and **Download audio**. During a download the picture lights up as far as the file has come, with the progress and **Cancel** below, then **Open file** and **Open folder**. |
| **Four platforms** | YouTube, TikTok, Facebook and Instagram. |
| **Instagram photos** | One photo, a whole set, or a mixed post of photos and videos, shown in the same window with arrows and a counter. Download the item you see or all of them, in order, in one folder. Photos are saved as Instagram sends them, and Try again fetches only what is missing. |
| **YouTube thumbnails** | **Download Thumbnail** saves the largest picture YouTube has for the video, as the site sends it: not converted, resized or marked. The button shows its real size. It is there even when YouTube refuses the video itself, unless the video is private, removed or limited to some viewers. |
| **Light and dark** | One calm interface for the window, the popup and Settings, light, dark or as Windows is set, also when Windows changes while the app is open. |
| **Try again, always in reach** | When reading, downloading, merging, converting or saving fails, the card says which step failed and why. **Try again** repeats only that, with the same choices, and continues a file that was partly downloaded. |
| **Engines that look after themselves** | Each engine is checked every 24 hours in the background (a new FFmpeg at most once in 7 days); a new engine is verified and tested before it is used, never during a download, and the last good one comes back by itself if the new one fails. Damaged engines are repaired from their official source. |
| **Arabic and English** | With a full right-to-left layout in Arabic. |
| **Highest quality or Maximum compatibility** | Highest quality takes the best video the site offers, 4K, 60 fps and HDR included, without re-encoding it. Maximum compatibility gives an MP4 with H.264 video and AAC audio at the same resolution and frame rate: taken from the site as it is when offered, and otherwise converted with FFmpeg at high quality, which gives a larger file and takes longer for 4K. HDR becomes SDR there, with its light and colours adapted to a normal screen. |
| **Remove Audio Metadata (MP3zero)** | Audio is saved without a cover, title, artist, links or other tags; the sound itself stays the same. See [Remove Audio Metadata](#remove-audio-metadata). |
| **Detect copied links** | On from the first start; you can turn it off: see [Copied links](#copied-links). |
| **Minimize next to the clock** | Off by default: see [Next to the clock](#next-to-the-clock). |
| **Start with Windows** | Off by default: see [Start with Windows](#start-with-windows). |
| **Desktop popup** | See [The desktop popup](#the-desktop-popup). |
| **Cleanup when you close the app** | See [Privacy and cleanup](#privacy-and-cleanup). |
| **Updates you can trust** | The app checks this repository's releases and installs an update only if its ZLM Software publisher signature and SHA-256 match. |

### Screenshots
| Dark, English | Light, Arabic |
|---|---|
| ![A video ready to download, dark, English](docs/screenshots/ready-dark-en.png) | ![A video ready to download, light, Arabic](docs/screenshots/ready-light-ar.png) |
| The picture, channel, title, quality, frame rate, length and size, once the link is read. | The same screen in Arabic, laid out right to left. |
| **Downloading** | **Finished** |
| ![Download in progress, Arabic](docs/screenshots/downloading-light-ar.png) | ![Finished download](docs/screenshots/done-dark-en.png) |
| The picture lights up as far as the file has come. | Open the file or its folder. |
| **When something fails** | **Settings** |
| ![A failed download with Try again](docs/screenshots/retry-dark-en.png) | ![Settings, English](docs/screenshots/settings-en.png) |
| The step that failed, the reason, and Try again. | Seven sections, one at a time. |
| **Instagram photos** | **The same in Arabic** |
| ![The second photo of an Instagram post with three](docs/screenshots/photos-dark-en.png) | ![The same post, light, Arabic](docs/screenshots/photos-light-ar.png) |
| The arrows show each photo or video of the post. Download the one you see, or all of them into one folder. | Laid out right to left; the next photo is on the left. |
| **YouTube thumbnail** | **The same in Arabic** |
| ![A YouTube video with Download Thumbnail, light, English](docs/screenshots/thumbnail-light-en.png) | ![The same video, dark, Arabic](docs/screenshots/thumbnail-dark-ar.png) |
| Download Thumbnail, with the size of the picture. | Laid out right to left. |

**The desktop popup**

| Link found | Downloading from the popup |
|---|---|
| ![Popup, English](docs/screenshots/popup-en.png) | ![Popup downloading, English](docs/screenshots/popup-progress-en.png) |
| ![Popup, Arabic](docs/screenshots/popup-ar.png) | ![Popup downloading, Arabic](docs/screenshots/popup-progress-ar.png) |
| **A failure in the popup** | **The same in Arabic** |
| ![Popup with Try again](docs/screenshots/popup-retry-en.png) | ![Popup with Try again, Arabic](docs/screenshots/popup-retry-ar.png) |

**Setup**

| English | Arabic |
|---|---|
| ![Setup, English](docs/screenshots/setup-en.png) | ![Setup, Arabic](docs/screenshots/setup-ar.png) |

<sub>The pictures are from the real app, reading saved examples. The landscapes were drawn for them by ZLM Software, and their titles and accounts
are made up. The YouTube pictures show <i>Big Buck Bunny</i>, © 2008 Blender Foundation, www.bigbuckbunny.org, under CC BY 3.0.</sub>

### ⬇️ Install (new users)
1. Download [`ZLM-Media-Downloader-1.2.0-setup.exe`](https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v1.2.0/ZLM-Media-Downloader-1.2.0-setup.exe)
   with the button above, or from the [latest release](https://github.com/z3yim/ZLM-Media-Downloader/releases/latest).
2. Optional: check its SHA-256 (see [Security](#security)).
3. Run it. It installs for your Windows account only and needs no administrator rights. Setup is in Arabic and English; the switch is in its window.
4. On the first start the app downloads its engines (yt-dlp, FFmpeg/FFprobe and Deno) and checks each one with SHA-256.

> [!NOTE]
> **The installer is not digitally signed yet.** Windows SmartScreen may show "Windows protected your PC". Choose
> **More info › Run anyway**, after checking the SHA-256 if you like.

### 🔄 Update (existing users)
- Use **Settings › About › Check for updates**: the app closes, updates and opens again for you. Or run the new installer, and press
  **Open** at its end. A download or conversion is never stopped: the update waits until it finishes.
- If you once installed the app for all users, run the new installer: it moves the app to your account, and Windows asks for an administrator once.
- Your settings, engines and downloads are kept. No uninstall is needed.

### How to use
1. Copy a video link, or press **Paste** (Ctrl+V).
2. The app reads it and shows the video.
3. Press **Download video** or **Download audio** (MP3). For Instagram photos, press **Download photo** or **Download all**,
   and for a YouTube picture **Download Thumbnail**.
4. Follow the progress or press **Cancel**. When it finishes, open the file or its folder.

Files are saved to `Downloads\ZLM` unless you choose another folder in Settings.

### Remove Audio Metadata
**Settings › Downloads › Remove Audio Metadata** uses the engine of ZLM Software's
[MP3zero](https://github.com/z3yim/MP3zero), built into the app; MP3zero itself need not be installed.
- It is on in a new installation. After an update from an older version it stays off until you turn it on.
- **Download audio** then saves MP3, M4A, FLAC and WAV files without cover pictures, title, artist, album, date, comments,
  lyrics, links, chapters or custom tags. What a player needs, such as the seek table and gapless data, stays.
- The sound is never encoded again: it is copied, and its SHA-256 is compared before the file reaches your folder.
- If a file cannot be cleaned, you get the sound file as it is, and the app says so.
- Videos and photos are not affected. Turned off, audio files get the title, details and cover as before.
- Tags can hold an author's name or licence. If you share a work whose licence asks for credit, keep the credit with it.

### Copied links
On from the first start of a new installation, once you accept the terms. After an update from 1.1.9 or older, where it was
off by default, the app asks you once. To change it: **Settings › Links and notifications › Detect copied
links automatically**, or the menu of the icon next to the clock.
- Windows tells the app when something is copied, also while its window is minimized or hidden. After sleep, and twice a
  minute, the app only makes sure that this still works.
- It reacts only when what you copy is one link from the four supported sites. Other text, pictures, other sites and the
  same link reported twice are ignored, and text a password manager marks as private is not read.
- Nothing you copy is stored.
- If Settings are open in the window, the app goes back to the main view and reads the link there. What you changed is kept.
- A link is only read, never downloaded on its own, and a running download is never interrupted.

### Next to the clock
Turn on **Settings › Minimize next to the clock**.
- The minimize button then hides the window next to the clock, where the app keeps working.
- Double-click the icon to bring the window back.
- The icon's menu has **Open ZLM Media Downloader**, **Detect copied links**, **Settings** and **Exit**.
- While this option is on, the close button also hides the window next to the clock. Copied links, the popup and
  downloads keep working. To quit, choose **Exit** in the icon's menu; the cleanup runs then.
- While it is off, the close and minimize buttons work as usual.

### Start with Windows
Turn on **Settings › General › Start with Windows**.
- The app then starts when you sign in, next to the clock, without opening its window, and offers the links you copy.
- It uses the start-up list of your own Windows account: no service, no administrator. Windows lists it under
  **Settings › Apps › Startup**; if you turn it off there, it stays off until you turn it on there again.
- Turning the option off or uninstalling the app removes the entry. An update keeps it.

### The desktop popup
When you copy a supported link, a small card slides up at once at the bottom right, above the taskbar. It shows
"Reading the link..." for the few seconds the link takes to read, then fills in.
- **When:** whether the window is open, minimized or next to the clock.
- **What it shows:** the whole picture of the video, its title, resolution, length and approximate size.
- **Download video / Download audio:** starts the download in the background without opening the main window. Progress
  and **Cancel** show in the card, then **Open file** and **Open folder**.
- **Failures:** a dropped connection is retried by itself up to 3 times, with growing pauses, keeping what was already
  downloaded. If it still fails, the card shows the step, the reason and **Try again**, and stays until you retry or close
  it. The main window shows the same card with the same buttons.
- **Opening the app:** click the picture or the title to open the app on that video.
- **Look:** it follows your theme and language, and grows with what it has to say.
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

### When a site asks you to sign in
Sometimes a site asks for a sign-in, or asks a connection to prove it is not a robot. The app does not get around such
checks. The failure card then offers **Try again** and, as an option, **Sign in**:
- After you agree, the site's own sign-in page opens in a separate window with its own storage. Your browsers are not read.
- The app never sees or stores your password. The sign-in is kept on this PC only, protected by Windows, and is used only
  when that site asks for one. **Settings › Sign-ins** removes it at any time.

> **YouTube, December 2026:** YouTube sometimes refuses a connection with "Sign in to confirm you're not a bot". On the
> connection used for our tests it did so on 20 December 2026, stopped on 27 December and does so again since 29 December. It
> differs from one connection to another. The app offers Try again and an optional sign-in, and installs official updates of its download engine by itself. TikTok, Facebook and Instagram are not affected.

<a id="requirements"></a>

### 📋 Requirements

| | |
|---|---|
| **System** | Windows 10 version 1809 or later, or Windows 11, 64-bit. On Windows 10, install all updates from Windows Update: on some PCs the app does not open without them, and Setup says so |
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
- **You need:** the .NET 10 SDK.
- **Build and test:** run `dotnet build` and `dotnet test` in the repository folder.
- **The app as it is released:**
  ```powershell
  dotnet publish src/ZLM.MediaDownloader.App -c Release -r win-x64 --self-contained -o artifacts/publish/win-x64
  ```
- **Installer:** the scripts in `installer/` show what Setup does with this app. They are built with Inno Setup 7 and ZLM Software's own
  setup system, which all its apps share and which is not in this repository.

### ⚖️ Licence and credits
- **ZLM Media Downloader:** © 2026-2027 ZLM Software, released under the [MIT licence](LICENSE). It is free, with no ads and no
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
  - the .NET runtime and WPF: MIT, except coreclr.dll and four other native files (Microsoft .NET Library licence) and
    D3DCompiler_47_cor3.dll (Windows SDK licence), as listed in Microsoft's
    [licence information](https://github.com/dotnet/core/blob/main/license-information-windows.md);
  - [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet): MIT;
  - the [Inno Setup](https://jrsoftware.org/) setup and uninstall program: Inno Setup License;
  - the font [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono), for the numbers in the setup window: SIL Open Font License 1.1;
  - [Microsoft.Web.WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2), which shows a site's own sign-in page:
    BSD 3-Clause;
  - the font Alexandria: SIL Open Font License 1.1. Its licence text is installed in the
    app's `licenses` folder.
  - Segoe UI comes with Windows and is not included.
- **Source code only:** the test and storage project uses
  [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) (MIT), which is not part of the installer.
- **Site names:**
  - The app and this README name YouTube, TikTok, Facebook and Instagram to say which sites the app works with. They do
    not show those sites' logos: next to each name the app draws its own ZLM icon (a screen, a phone, people, a photo) in
    ZLM colours. The README badges are served by [shields.io](https://shields.io).
  - Under "Connect with me" in Settings, the marks of YouTube, Instagram, TikTok and Telegram (outlines from
    [Simple Icons](https://github.com/simple-icons/simple-icons), CC0) are links to ZLM Software's own pages there, and nothing more.
  - The names remain trademarks of their owners.
- **ZLM Software name and logo:** they identify the official project. Please don't use them to suggest that a modified
  version is official or endorsed.
- **Full texts:** [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

See [CHANGELOG.md](CHANGELOG.md) for the full history.

---

<a id="arabic"></a>

## العربية

> [!IMPORTANT]
> **الجديد في 1.2.0:** تصميم جديد باسم **المسرح**: يملأ ما نسخته النافذة كاملًا وبضوئه، وعنوانه وأزراره على الأرضية تحته. وتتبعه النافذة المنبثقة والإعدادات والرسائل، ومثبّت جديد في نافذة خاصة به. وتبقى كل وظائف 1.1.12 كما هي. إذا ظهرت في نسختك رسالة أن قناة الإصدارات العامة غير معدّة، فثبّت 1.2.0 مرة واحدة من الزر أعلاه، وبعدها تصل التحديثات من داخل التطبيق. تبقى التحديثات موقّعة ومُتحقَّقًا منها ببصمة SHA-256.

<div dir="rtl" lang="ar">

### ما هو التطبيق
برنامج ZLM Media Downloader تطبيق أصلي لنظام Windows، مبني بتقنيتي WPF و.NET 10. لتنزيل الفيديو أو الصوت من YouTube وTikTok وFacebook وInstagram في واجهة واحدة هادئة:
- انسخ رابطًا أو الصقه، فيقرؤه التطبيق فورًا.
- يعرض الصورة والعنوان والقناة والمدة وأعلى دقة ومعدل الإطارات والحجم التقريبي.
- بضغطة واحدة تنزّل الفيديو أو الصوت، ويظهر التقدّم في مكانه.

التطبيق مجاني بالكامل، بدون إعلانات ولا اشتراكات ولا حساب.

### المميزات

| الميزة | ما تقدمه |
|---|---|
| **واجهة واحدة** | الصورة كاملة على المسرح دون قص، وتحتها التفاصيل وزرّان: **تنزيل فيديو** و**تنزيل صوت**. وأثناء التنزيل تُضاء الصورة بقدر ما وصل من الملف، ويظهر تحتها التقدّم وزر **إلغاء**، ثم **فتح الملف** و**فتح المجلد**. |
| **أربع منصات** | YouTube وTikTok وFacebook وInstagram. |
| **صور Instagram** | صورة واحدة أو مجموعة كاملة أو منشور يجمع الصور والفيديو، في النافذة نفسها بأسهم وعدّاد. نزّل العنصر المعروض أو المجموعة كلها بترتيبها في مجلد واحد. تُحفظ الصور كما يرسلها Instagram، وتعيد **إعادة المحاولة** ما نقص فقط. |
| **الصورة المصغرة من YouTube** | يحفظ زر **تنزيل الصورة المصغرة** أكبر صورة لدى YouTube للمقطع كما يرسلها الموقع، دون تحويل أو تغيير مقاس أو علامة مائية، ويعرض الزر مقاسها الحقيقي. ويبقى متاحًا حتى إذا رفض YouTube المقطع نفسه، ما لم يكن خاصًا أو محذوفًا أو مقيّدًا لبعض المشاهدين. |
| **فاتح وداكن** | واجهة واحدة هادئة للنافذة الرئيسية والنافذة المنبثقة والإعدادات، فاتحة أو داكنة أو مثل Windows، وتتبعه فور تغيّره والتطبيق مفتوح. |
| **إعادة المحاولة في المتناول دائمًا** | عند فشل القراءة أو التنزيل أو الدمج أو التحويل أو الحفظ، توضّح البطاقة المرحلة التي فشلت وسببها. زر **إعادة المحاولة** يعيد تلك المرحلة فقط بالاختيارات نفسها، ويُكمل الملف الذي نُزّل جزء منه. |
| **محركات تعتني بنفسها** | يُفحص كل محرك كل 24 ساعة في الخلفية (ولا يُحدَّث FFmpeg تلقائيًا أكثر من مرة كل 7 أيام)، ويُتحقق من المحرك الجديد ويُختبر قبل استخدامه، ولا يُبدَّل أبدًا أثناء التنزيل، وتعود آخر نسخة سليمة تلقائيًا إذا فشل الجديد. وتُصلَح المحركات التالفة من مصدرها الرسمي. |
| **العربية والإنجليزية** | والواجهة العربية كاملة من اليمين إلى اليسار. |
| **أعلى جودة أو أقصى توافق** | أعلى جودة تأخذ أفضل فيديو يتيحه الموقع دون إعادة ترميز، بما في ذلك 4K و60 إطارًا وHDR. أقصى توافق ينتج ملف MP4 بترميز H.264 وصوت AAC بالدقة ومعدل الإطارات نفسيهما، يُؤخذ من الموقع كما هو إن كان متاحًا، وإلا حُوِّل بـ FFmpeg بجودة عالية، فيكون الملف أكبر ويستغرق فيديو 4K وقتًا أطول. ويتحوّل HDR فيه إلى SDR مع ضبط الإضاءة والألوان للشاشات العادية. |
| **حذف البيانات الوصفية من الصوت (MP3zero)** | يُحفظ الصوت دون غلاف أو عنوان أو اسم فنان أو روابط أو بيانات أخرى، ويبقى الصوت نفسه كما هو. مشروح في قسمه أدناه. |
| **اكتشاف الروابط المنسوخة** | مفعّل من أول تشغيل ويمكنك إيقافه، ومشروح في قسم «اكتشاف الروابط تلقائيًا». |
| **التصغير بجانب الساعة** | معطّل افتراضيًا، ومشروح في قسمه أدناه. |
| **التشغيل مع بدء Windows** | معطّل افتراضيًا، ومشروح في قسمه أدناه. |
| **النافذة المنبثقة المستقلة** | مشروحة في قسمها أدناه. |
| **تنظيف تلقائي عند الإغلاق** | مشروح في قسم الخصوصية والتنظيف. |
| **تحديثات موثوقة** | يتحقق التطبيق من إصدارات هذا المستودع، ولا يثبّت أي تحديث إلا إذا طابق توقيع ناشر ZLM Software وبصمة SHA-256. |

### الصور
الصور أعلاه، في القسم الإنجليزي، من التطبيق الحقيقي:
- الواجهة بالوضعين الفاتح والداكن وباللغتين؛
- معاينة الفيديو بعد قراءة الرابط؛
- شريط التقدّم أثناء التنزيل؛
- بطاقة الفشل وزر إعادة المحاولة؛
- الإعدادات؛
- النافذة المنبثقة وهي تعرض الفيديو ثم أثناء التنزيل؛
- المثبّت.

التُقطت الصور بقراءات محفوظة. المناظر الطبيعية فيها من رسم ZLM Software، وعناوينها وحساباتها للتوضيح فقط. وفي صورة YouTube فيلم Big Buck Bunny، © 2008 Blender Foundation، www.bigbuckbunny.org، بترخيص CC BY 3.0.

| فيديو جاهز للتنزيل | عند الفشل |
|---|---|
| ![فيديو جاهز للتنزيل](docs/screenshots/ready-light-ar.png) | ![بطاقة الفشل وزر إعادة المحاولة](docs/screenshots/retry-light-ar.png) |
| **الإعدادات بالعربية** | **النافذة المنبثقة بالعربية** |
| ![الإعدادات](docs/screenshots/settings-ar.png) | ![النافذة المنبثقة](docs/screenshots/popup-ar.png) |
| **صور Instagram** | **أثناء التنزيل** |
| ![الصورة الثانية من منشور فيه ثلاث صور](docs/screenshots/photos-light-ar.png) | ![تنزيل فيديو](docs/screenshots/downloading-light-ar.png) |
| **الصورة المصغرة من YouTube** | **المثبّت** |
| ![مقطع YouTube وزر تنزيل الصورة المصغرة](docs/screenshots/thumbnail-dark-ar.png) | ![المثبّت](docs/screenshots/setup-ar.png) |

### ⬇️ التثبيت للمستخدم الجديد
1. نزّل الملف [`ZLM-Media-Downloader-1.2.0-setup.exe`](https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v1.2.0/ZLM-Media-Downloader-1.2.0-setup.exe) من زر التنزيل أعلاه، أو من [أحدث إصدار](https://github.com/z3yim/ZLM-Media-Downloader/releases/latest).
2. اختياري: طابق بصمته كما في [قسم الأمان](#security).
3. شغّله. يُثبَّت لحسابك في ويندوز فقط، ولا يحتاج صلاحيات المسؤول. والمثبّت بالعربية والإنجليزية، وزر اللغة في نافذته.
4. عند أول تشغيل ينزّل التطبيق محركاته (yt-dlp وFFmpeg/FFprobe وDeno)، ويتحقق من كل منها ببصمة SHA-256.

</div>

> [!NOTE]
> **المثبت غير موقّع رقميًا حاليًا.** قد تظهر رسالة SmartScreen «Windows protected your PC». اختر **More info › Run anyway**، ويمكنك مطابقة البصمة قبل ذلك.

<div dir="rtl" lang="ar">

### 🔄 التحديث للمستخدم الحالي
- اختر **الإعدادات ‹ حول التطبيق ‹ التحقق من التحديثات**، فيُغلق التطبيق ويُحدَّث ويُفتح من جديد تلقائيًا. أو شغّل المثبت الجديد، ثم اضغط **فتح** في نهايته. لا يوقف التحديث أي تنزيل أو تحويل، بل ينتظر حتى ينتهي.
- إذا كنت قد ثبّتّ التطبيق لجميع المستخدمين، فشغّل المثبت الجديد: ينقل التطبيق إلى حسابك، ويطلب Windows صلاحيات المسؤول مرة واحدة.
- تبقى إعداداتك ومحركاتك وتنزيلاتك كما هي، ولا حاجة لإلغاء التثبيت.

### طريقة الاستخدام
1. انسخ رابط الفيديو أو اضغط **لصق** (Ctrl+V).
2. يقرأ التطبيق الرابط ويعرض الفيديو.
3. اضغط **تنزيل فيديو** أو **تنزيل صوت** (MP3). ولصور Instagram اضغط **تحميل الصورة** أو **تحميل المجموعة**، ولصورة مقطع YouTube اضغط **تنزيل الصورة المصغرة**.
4. تابع التقدّم أو اضغط **إلغاء**، وعند الاكتمال افتح الملف أو مجلده.

تُحفظ الملفات في `Downloads\ZLM` ما لم تختر مجلدًا آخر من الإعدادات.

### حذف البيانات الوصفية من الصوت
يستخدم خيار **الإعدادات › التنزيل › حذف البيانات الوصفية من الصوت** محرك برنامج [MP3zero](https://github.com/z3yim/MP3zero) من ZLM Software، وهو مدمج في التطبيق، فلا حاجة إلى تثبيت MP3zero نفسه.
- مفعّل في التثبيت الجديد. وبعد التحديث من إصدار أقدم يبقى متوقفًا حتى تفعّله أنت.
- يحفظ **تنزيل صوت** عندئذ ملفات MP3 وM4A وFLAC وWAV دون صور غلاف أو عنوان أو فنان أو ألبوم أو تاريخ أو تعليقات أو كلمات أو روابط أو فصول أو وسوم مخصصة. ويبقى ما يحتاج إليه المشغّل، مثل جدول التنقل وبيانات التشغيل المتصل.
- لا يُعاد ترميز الصوت أبدًا: يُنسخ كما هو، وتُقارن بصمته SHA-256 قبل أن يصل الملف إلى مجلدك.
- إذا تعذّر تنظيف ملف، تحصل على الملف الصوتي كما هو، ويخبرك التطبيق بذلك.
- لا يؤثر في الفيديو والصور. وعند إيقافه يُضاف العنوان والتفاصيل والغلاف إلى الصوت كما كان.
- قد تحمل البيانات اسم المؤلف أو ترخيصه. إذا شاركت عملًا يشترط ترخيصه ذكر صاحبه، فأبقِ الإسناد معه.

### اكتشاف الروابط تلقائيًا
مفعّل من أول تشغيل في التثبيت الجديد بعد موافقتك على الشروط. وبعد التحديث من 1.1.9 أو أقدم، حيث كان معطّلًا افتراضيًا، يسألك التطبيق مرة واحدة. ولتغييره: **الإعدادات › الروابط والإشعارات › اكتشاف الروابط المنسوخة تلقائيًا**، أو من قائمة الأيقونة بجانب الساعة.
- يُبلغ Windows التطبيق عند كل نسخ، حتى والنافذة مصغّرة أو مخفية. وبعد السكون، ومرتين في الدقيقة، يتأكد التطبيق فقط من أن ذلك ما زال يعمل.
- لا يتفاعل إلا إذا كان المنسوخ رابطًا واحدًا من المنصات الأربع. ويتجاهل النصوص الأخرى والصور والمواقع الأخرى وتكرار الإبلاغ عن الرابط نفسه، ولا يقرأ النص الذي تضع عليه برامج كلمات المرور علامة الخصوصية.
- لا يحفظ شيئًا مما تنسخه.
- إذا كانت الإعدادات مفتوحة في النافذة، يعود التطبيق إلى الشاشة الرئيسية ويقرأ الرابط فيها، ويبقى ما غيّرته محفوظًا.
- يقرأ الرابط فقط ولا يبدأ تنزيلًا من تلقاء نفسه، ولا يقاطع أي تنزيل جارٍ.

### التصغير بجانب الساعة
فعّل **الإعدادات › التصغير بجانب الساعة**:
- يصبح زر التصغير يخفي النافذة بجانب الساعة، ويستمر التطبيق في العمل.
- انقر الأيقونة نقرًا مزدوجًا لإعادة النافذة.
- في قائمة الأيقونة: **فتح ZLM Media Downloader** و**اكتشاف الروابط** و**الإعدادات** و**خروج**.
- ما دام الخيار مفعّلًا، يخفي زر الإغلاق أيضًا النافذة بجانب الساعة، وتستمر مراقبة الروابط والنافذة المنبثقة والتنزيلات. للخروج اختر **خروج** من قائمة الأيقونة، وعندها يتم التنظيف.
- عند تعطيله يعمل زرّا الإغلاق والتصغير كالمعتاد.

### التشغيل مع بدء Windows
فعّل **الإعدادات › عام › التشغيل مع بدء Windows**:
- يبدأ التطبيق عند تسجيل دخولك إلى Windows بجانب الساعة دون فتح نافذته، ويعرض عليك الروابط التي تنسخها.
- يستخدم قائمة بدء التشغيل في حسابك على Windows، دون خدمة ودون صلاحيات مسؤول. ويعرضه Windows في **الإعدادات › التطبيقات › بدء التشغيل**، وإن أوقفته هناك يبقى متوقفًا حتى تفعّله هناك.
- إيقاف الخيار أو إزالة التطبيق يحذف التسجيل، والتحديث يُبقيه.

### النافذة المنبثقة المستقلة
عند نسخ رابط مدعوم تظهر فورًا بطاقة صغيرة أسفل يمين الشاشة، فوق شريط المهام، وتعرض «جارٍ قراءة الرابط…» خلال الثواني التي تستغرقها قراءته ثم تكتمل:
- **متى تظهر:** سواء كانت الواجهة مفتوحة أو مصغّرة أو بجانب الساعة.
- **ما تعرضه:** صورة الفيديو كاملة وعنوانه ودقته ومدته وحجمه التقريبي.
- **تنزيل فيديو وتنزيل صوت:** يبدأ التنزيل في الخلفية دون فتح الواجهة الرئيسية. يظهر التقدّم وزر **إلغاء** داخل البطاقة، ثم **فتح الملف** و**فتح المجلد**.
- **عند الفشل:** يُعاد التنزيل تلقائيًا حتى 3 مرات عند انقطاع الاتصال، بفواصل متزايدة ومع الاحتفاظ بما نُزّل. وإن فشل بعدها تظهر المرحلة والسبب مع زر **إعادة المحاولة**، وتبقى البطاقة حتى تعيد المحاولة أو تغلقها. وتعرض الواجهة الرئيسية البطاقة نفسها بالأزرار نفسها.
- **فتح التطبيق:** انقر الصورة أو العنوان ليفتح التطبيق على ذلك الفيديو.
- **مظهرها:** تتبع مظهر التطبيق ولغته، ويكبر ارتفاعها مع محتواها.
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

### عندما يطلب الموقع تسجيل الدخول
قد يطلب موقع تسجيل الدخول، أو يطلب من اتصالك إثبات أنه ليس روبوتًا. لا يتجاوز التطبيق هذه الفحوص، بل تعرض بطاقة الفشل زر **إعادة المحاولة**، ومعه **تسجيل الدخول** كخيار إضافي:
- بعد موافقتك تُفتح صفحة الدخول الخاصة بالموقع نفسه في نافذة منفصلة لها تخزينها الخاص، ولا تُقرأ متصفحاتك.
- لا يرى التطبيق كلمة مرورك ولا يحفظها. يُحفظ الدخول على هذا الجهاز فقط محميًا من Windows، ولا يُستخدم إلا عندما يطلبه ذلك الموقع، ويمكنك إزالته في أي وقت من **الإعدادات › تسجيلات الدخول**.

> **YouTube، ديسمبر 2026:** يرفض YouTube أحيانًا بعض الاتصالات ويطلب إثبات أنك لست روبوتًا. حدث ذلك على اتصال اختباراتنا يوم 20 ديسمبر 2026، وتوقف يوم 27 ديسمبر، ثم عاد منذ 29 ديسمبر، ويختلف من اتصال إلى آخر. يعرض التطبيق إعادة المحاولة وتسجيل الدخول الاختياري، ويثبّت التطبيق التحديثات الرسمية لمحرك التنزيل بنفسه. لا تتأثر TikTok وFacebook وInstagram.

### 📋 متطلبات التشغيل

| | |
|---|---|
| **النظام** | ويندوز 10 إصدار 1809 أو أحدث، أو ويندوز 11، بنظام 64 بت. ثبّت على ويندوز 10 كل التحديثات من Windows Update: لا يفتح التطبيق دونها في بعض الأجهزة، ويوضح المثبّت ذلك |
| **المساحة** | نحو 150 ميغابايت للتطبيق، إضافة إلى المحركات التي ينزّلها عند أول تشغيل |
| **الإنترنت** | اتصال بالإنترنت لقراءة الروابط والتنزيل والتحديثات |

### إخلاء المسؤولية القانونية
- **الغرض من التطبيق:** ZLM Media Downloader مخصص لتنزيل المحتوى الذي تملكه، أو الذي لديك تصريح من صاحب حقوقه بتنزيله، مثل مقاطعك أنت أو المقاطع المنشورة بترخيص يسمح بذلك.
- **مسؤولية المستخدم:** أنت مسؤول عن طريقة استخدامك للتطبيق، ويشمل ذلك:
  - احترام حقوق النشر وسائر الحقوق؛
  - الالتزام بشروط استخدام كل منصة؛
  - الالتزام بالقوانين المعمول بها في بلدك.
  - بعض المنصات لا تسمح شروطها بالتنزيل حتى للاستخدام الشخصي.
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

### ⚖️ الحقوق والتراخيص
- **تطبيق ZLM Media Downloader:** © 2026-2027 ZLM Software، بترخيص [MIT](LICENSE)، مجاني بالكامل بلا إعلانات ولا اشتراكات.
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
  - بيئة .NET وWPF بترخيص MIT، عدا coreclr.dll وأربعة ملفات أصلية أخرى (ترخيص مكتبة Microsoft .NET) والملف D3DCompiler_47_cor3.dll (ترخيص Windows SDK)، حسب [قائمة Microsoft](https://github.com/dotnet/core/blob/main/license-information-windows.md).
  - مكتبة CommunityToolkit.Mvvm بترخيص MIT.
  - برنامج التثبيت والإزالة [Inno Setup](https://jrsoftware.org/) بترخيص Inno Setup License.
  - خط [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) للأرقام في نافذة المثبّت، بترخيص SIL OFL 1.1.
  - مكتبة Microsoft.Web.WebView2 التي تعرض صفحة الدخول الخاصة بالموقع، بترخيص BSD 3-Clause.
  - خط Alexandria بترخيص SIL OFL 1.1، ونص ترخيصه في مجلد `licenses` داخل التطبيق.
  - خط Segoe UI من Windows نفسه، ولا يتضمنه المثبت.
- **في الكود المصدري فقط:** مشروع التخزين والاختبارات يستخدم Microsoft.Data.Sqlite بترخيص MIT، ولا يدخل في المثبت.
- **أسماء المواقع:**
  - يذكر التطبيق وهذا الملف أسماء YouTube وTikTok وFacebook وInstagram لبيان المواقع المدعومة، ولا يعرضان شعاراتها: يرسم التطبيق بجانب كل اسم أيقونة خاصة بـ ZLM (شاشة، هاتف، أشخاص، صورة) بألوان ZLM. وشارات README تُعرض من خدمة shields.io.
  - تحت «تواصل معي» في الإعدادات، علامات YouTube وInstagram وTikTok وTelegram (رسومها من Simple Icons بترخيص CC0) روابط إلى صفحات ZLM Software نفسها هناك، ولا تعني أكثر من ذلك.
  - تبقى هذه الأسماء علامات تجارية لأصحابها.
- **اسم ZLM Software وشعارها:** يدلّان على المشروع الرسمي، فلا تستخدمهما للإيحاء بأن نسخة معدّلة رسمية أو معتمدة.
- **النصوص الكاملة:** في [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

</div>

---

<a id="security"></a>

## 🛡️ Security and verification

- **Signed updates:** each installer has a `.zlmsig` publisher signature (ECDSA P-256, key `zlm-update-2026-01`).
  From 1.1.3 on, the app installs an update only if the signature and the SHA-256 match.
- **Engines** (yt-dlp, FFmpeg, Deno) are accepted only from their official GitHub release pages, checked with SHA-256.
- **Check a download yourself:** compare the result with the `.sha256` file attached to the release.
  ```powershell
  Get-FileHash .\ZLM-Media-Downloader-1.2.0-setup.exe -Algorithm SHA256
  ```
- **Report a vulnerability privately:** see the [security policy](https://github.com/z3yim/.github/blob/main/SECURITY.md).

<div dir="rtl" lang="ar">

- **تحديثات موقّعة:** لكل مثبت توقيع ناشر `.zlmsig`، وبدءًا من 1.1.3 لا يثبّت التطبيق أي تحديث إلا إذا طابق التوقيع وبصمة SHA-256.
- **المحركات** لا تُقبل إلا من صفحات إصداراتها الرسمية على GitHub، وتُفحص ببصمة SHA-256.
- **للتحقق بنفسك:** شغّل الأمر أعلاه في PowerShell، وطابق النتيجة مع ملف `.sha256` المرفق بالإصدار.
- **للإبلاغ عن ثغرة بشكل خاص:** راجع [سياسة الأمان](https://github.com/z3yim/.github/blob/main/SECURITY.md).

</div>
