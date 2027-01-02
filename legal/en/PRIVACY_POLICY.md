# ZLM Media Downloader — Privacy Policy

Version 1.6 · Effective 2027-01-02
Copyright © 2026-2027 ZLM Software

This policy explains what ZLM Media Downloader ("the app") does with data. It describes what the app's code does in this version. It was checked against the code before release.

## 1. In short

- No account, no ads, no analytics, no telemetry and no crash reports. The app sends nothing to ZLM Software.
- ZLM Software runs no servers for the app and receives no personal data from it.
- The app connects only to GitHub (for engines and app updates) and to the websites of the links you paste or open, or copy while the clipboard watch is on (section 4). If you choose to sign in to a site inside the app, Microsoft Edge WebView2 (part of Windows) shows that site's page.
- Your settings and the app's working files stay on your PC.

## 2. Network connections

Each connection below sends your IP address and normal web request details (such as the requested address and a "user agent" text that names the program). Under Federal Decree-Law No. 45 of 2021 on the Protection of Personal Data, an IP address can be personal data. The servers below are run by other companies, may be located outside the United Arab Emirates, and handle that data under their own privacy policies.

**Engine install and update (GitHub)**
- What: the app asks api.github.com for the latest release of yt-dlp (github.com/yt-dlp/yt-dlp, or yt-dlp/yt-dlp-nightly-builds if you turned on nightly builds), FFmpeg/FFprobe (github.com/yt-dlp/FFmpeg-Builds) and Deno (github.com/denoland/deno), and downloads the file, its published checksums and yt-dlp's signature from github.com and GitHub's download servers. The user agent sent is "ZLM-Media-Downloader".
- When: at start-up if an engine is missing or damaged; at most once a day, when no download is running, to look for updates of each engine (a new FFmpeg is downloaded at most once in 7 days; if GitHub cannot be reached, the app tries that engine again after 1 hour, then after longer and longer pauses); when a website has changed so that yt-dlp can no longer read it, or refuses yt-dlp, at most once an hour; and when you choose "Update and repair" in Settings. The first three happen only while "Check engines for updates automatically" is on (it is on by default).
- Can it be turned off: yes. In Settings, under "Download engines", turn off "Check engines for updates automatically". The app then does not check for, download or install engines by itself, not even a missing one. It connects for engines only when you choose "Update and repair" in Settings, or "Try again" on the start screen that appears when an engine is missing. The engines are needed for downloading.
- GitHub's privacy statement: https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement

**App updates (GitHub)**
- What: the app asks api.github.com for the latest release of github.com/z3yim/ZLM-Media-Downloader. If a newer version exists and you agree, it downloads the installer and its signature file from github.com and runs the installer only after checking its SHA-256 checksum and the ZLM Software signature.
- When: only when you choose "Check for updates" in Settings. The app does not check for app updates on its own.
- Can it be turned off: yes, simply do not use "Check for updates".

**The links you download**
- What: when you paste or open a link, or copy one while the clipboard watch is on, yt-dlp (helped by Deno for YouTube) connects to that website and its content servers to read the media details and download the files you choose. The app also loads the preview picture (thumbnail) from the site's image server, for example i.ytimg.com for YouTube, and keeps it in its cache folder until the app closes. Photos of an Instagram post are read the same way, and the app itself downloads the ones you choose from Instagram's image servers (cdninstagram.com and fbcdn.net).
- Who receives it: the website of the link, for example YouTube (Google), TikTok, Facebook or Instagram (Meta), or another site supported by yt-dlp. That website sees your IP address and the request, as it would in a browser, and may apply its own tracking and terms.
- When: only for links you paste or open yourself, or links to the four supported sites that you copy while the clipboard watch is on (see section 4).
- Privacy policies: Google and YouTube https://policies.google.com/privacy · TikTok https://www.tiktok.com/legal/privacy-policy · Meta (Facebook) https://www.facebook.com/privacy/policy · Instagram https://privacycenter.instagram.com/policy · for any other site, see that site's own policy.

**Links to ZLM Software's pages**
- "Connect with me" in Settings opens ZLM Software's page on YouTube, Instagram, TikTok or Telegram in your default browser, only when you press one. Until then nothing is requested from these sites for it; the marks are drawn by the app.

**Proxy (optional)**
If you enter a proxy in Settings, Advanced, yt-dlp, preview pictures and photo downloads go through that proxy, and the proxy operator can see that traffic. No proxy is set by default.

## 3. Sign-ins (only if you choose to)

Some content is available only when signed in, and some sites ask for it before they answer at all. Links are first read without any account. Only if the site asks for a sign-in does the app offer one, in two ways.

**Signing in inside the app**
- The app opens the site's own sign-in page in a separate window, shown by Microsoft Edge WebView2 (part of Windows). You type your password on that page: it goes to the site, and the app neither sees nor keeps it. The app looks only for the name of the cookie that shows the sign-in worked.
- The sign-in is kept in a browser profile of its own, in the app's data folder (signin, one folder per site). Windows encrypts its cookies for your Windows account. The app never writes them out as text, logs them, or sends them anywhere.
- yt-dlp sends the cookies of that site to that site only, and only after it asked for a sign-in since the app was started. The sites then know which account is downloading, under their own terms and privacy policies.
- It is kept until you choose "Sign out" in Settings, under "Sign-ins", which deletes the folder, or until you remove the app's data.
- WebView2 is made by Microsoft. While the sign-in window is open it may check addresses with Microsoft Defender SmartScreen and send Microsoft diagnostic data as your Windows settings allow. The app turns its crash reports off. https://privacy.microsoft.com/privacystatement

**Using a browser's sign-in**
- Nothing is read until you pick a browser and choose "Allow for this download".
- After you allow it, yt-dlp reads, read-only, the cookies stored by that browser and sends the cookies of the link's website to that website only, as your browser would. The permission applies to that link only and ends when you paste another link.
- The app does not save, copy, log or export these cookies, and it never deletes or changes browser data.
- Use this only with your own browser and account.

## 4. Clipboard watch (on by default in a new installation)

In a new installation, once you accept these terms, the app looks at text you copy while it runs, also while its window is minimized or next to the clock. This is so it can offer you a link as soon as you copy it. If you update from a version before 1.1.10, in which it was off by default, the app does not turn it on by itself: it asks you once, and it stays off unless you choose to turn it on.
- It happens on your PC only. The app uses only links to the supported sites. Anything else is dropped at once: it is not kept, logged or sent anywhere.
- Text that a password manager marks as private is not read, nor are pictures and files.
- You can turn it off at any time: in Settings, under "Links and notifications", turn off "Detect copied links automatically", or use the menu of the icon next to the clock. It then stays off.
When it finds such a link, the app reads its details and preview picture from that website at once, before you choose to download anything, as described in section 2. That website then sees your IP address.

## 5. What is stored on your PC

Apart from the start-up entry named below, all app data is in one folder: %LOCALAPPDATA%\ZLM Media Downloader (a test copy may use another folder set by the ZLM_DATA_DIR variable).

- settings.json: your settings, such as language, theme, download folder, formats, proxy if you set one, the size and position of the window, and the version and time you accepted these terms (legal_accepted_version and legal_accepted_at). It contains no passwords or cookies. settings.json.bak is the same file as it was before the last change, used if settings.json gets damaged.
- signin: the sign-ins you made inside the app, if any, one folder per site (see section 3).
- Start with Windows (off by default): if you turn it on in Settings, one entry in your own Windows account's start-up list (registry, HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run) holds the location of the app. It is removed when you turn the option off or uninstall the app.
- engines: the installed yt-dlp, FFmpeg/FFprobe and Deno, plus the previous version of each for rollback.
- logs: a daily log of what the app did, with passwords, tokens and cookies masked. Logs are deleted when the app closes and again at the next start.
- cache and temp: thumbnails, yt-dlp's cache, unfinished downloads, downloaded update installers, and the media details yt-dlp read for a link you download (so the download does not read the website again; never kept when a sign-in was used). They are deleted when the app closes and again at the next start.
- Download list: the list of downloads is kept in memory for the current session only and is not saved to disk. A history database left by version 1.0 (zlm.db) is deleted.
- Your downloads: saved in the folder you choose (by default Downloads\ZLM). If enabled, the title, details and cover picture from the website are written into the file. With "Remove Audio Metadata" (on in a new installation; you can turn it off in Settings) audio files get none of this, and tags and pictures already in them are removed on your PC, inside the app, before the file is saved; nothing is sent anywhere for it. The app never deletes your finished downloads.

## 6. Your choices and rights

- All data the app stores is on your PC and under your control. You can delete it by deleting the folder above. The uninstaller asks whether to delete it (the default is to keep it).
- Because ZLM Software receives no personal data from the app, it holds nothing it could show, correct or delete for you. For data held by GitHub or by a website you download from, contact that company or use the tools it provides.
- You can contact the competent authorities about data protection at any time.

## 7. Children

The app is not directed at children. Children should use it only with a parent's or guardian's supervision and only within the age limits of the platforms they use.

## 8. Changes

When the app's data handling changes, this policy is updated with a new version number and date, and the current version is always in the app under Settings, Legal. Changes that affect your rights raise the major version, and the app asks you to accept them again.

## 9. Contact

Questions about privacy: open an issue at https://github.com/z3yim/ZLM-Media-Downloader/issues (issues are public, so do not post personal details). Security problems: follow the security policy at https://github.com/z3yim/.github/blob/main/SECURITY.md.

ZLM Media Downloader · Privacy Policy · Version 1.6 · Copyright © 2026-2027 ZLM Software
