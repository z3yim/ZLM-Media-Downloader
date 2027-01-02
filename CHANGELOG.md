# Changelog

All notable changes to ZLM Media Downloader. Format: Keep a Changelog; versions: SemVer.

## [1.2.0] - 2027-01-02

### Changed
- A new design, The Stage. What you copied fills the window: the whole picture, never cropped, with its own light around it, and
  its title, facts and keys on the floor below. Videos, upright videos, photos and sets, the download, its end and every failure happen
  in this one place, in light and dark, in Arabic and English.
- Settings have a list of sections on the side and show one section at a time. About has links to ZLM Software's own pages.
- The popup, the messages and the first start in the same design.
- Setup, update, repair and uninstall in a window of their own that matches the app, in Arabic and English with a switch in the window.
  Setup is now made with the 64-bit Inno Setup 7. If an update cannot be finished, the version before it is put back.
- Setup installs for your own Windows account. A copy of 1.1.12 or earlier that was installed for all users is moved there by the setup
  window; Windows asks for an administrator once for that.
- Setup does not put an older version over a newer one.
- While a download runs, its row also says how much of the file is there.

### Kept
- Every function of 1.1.12, the download engines and how they are used, your settings, sign-ins, downloads and the signed updates.

## [1.1.12] - 2026-12-30

### Added
- **Download Thumbnail** for YouTube, under the video and audio keys in the window and in the popup, with the picture's real
  size on it. It saves the largest picture YouTube has for the video, byte for byte as the site sends it: not converted,
  resized, cropped or marked. The size is read from the picture itself, not from its name; stand-ins, damaged files and pictures of
  other videos are refused, and a smaller one is never given because the best one did not answer.
- After a YouTube download the other two are offered at once, without copying the link again.
- When YouTube refuses to give the video, its public thumbnail can still be downloaded, unless the video is private,
  removed or limited to some viewers.

### Changed
- A new icon, The Pocket: film, picture and sound slip into a pocket of glass. The same one in the app, Setup, on the desktop and the
  taskbar, in Start and next to the clock, drawn for each size from 16 to 256 pixels. After an update Setup has Windows show it at once.
- Setup and Uninstall in the app's glass look, in light and dark like Windows, in Arabic and English, with the app's font: every page,
  the progress with its percentage, questions and errors. The steps, the choices, silent updates and what is kept are as they were.
- One set of icons in the window, Settings, popups and messages: the same line, the same corners and three sizes, in place
  of five line weights and seven sizes. Photos and thumbnails have a picture sign of their own; Paste and "Update and repair" have one now.
- File names that Windows keeps for devices (CON, NUL, COM1) get a "_" in front.

## [1.1.11] - 2026-12-29

### Added
- A supported link copied while Settings are open takes the app back to the main view, which reads it at once. Changed settings
  are kept, also a field that was still being typed in, a running download goes on and its end is announced, and no
  popup opens. Plain text and other sites change nothing, nor does copying while the detection of links is off.

### Changed
- A glass look in light and dark for the window, Settings, lists, switches, buttons, the popup and the messages. The window's
  size, the way it grows, the order of everything and the font are as they were. The look is drawn once with plain
  gradients: no live blur and no motion in the background.
- A new icon, ZLM Glass, drawn for each size from 16 to 256 pixels, in the app, Setup, the taskbar and next to the clock.
- **Automatically clean audio files – MP3zero** is now called **Remove Audio Metadata**. What it does and your choice stay the same.

## [1.1.10] - 2026-12-29

### Added
- Settings › Downloads › **Automatically clean audio files – MP3zero**: audio downloads are saved without cover, title, artist,
  links, comments, chapters or other tags, in MP3, M4A, FLAC and WAV. The sound is copied, not encoded again, and is
  compared with the original (SHA-256) before the file is saved; if a file cannot be cleaned, the sound file is kept and the app
  says so. On in a new installation; after an update it stays off until you turn it on. Videos and photos are not affected.
- Settings › General › **Start with Windows** (off by default). The app starts at sign-in next to the clock, without a
  window, and looks for engine updates only a minute later. It uses the start-up list of the user's own Windows account and
  respects "off" in Windows' own Startup list; uninstalling removes the entry.

### Changed
- A new installation detects copied links from the first start, after the terms are accepted. It was off until the user found
  the switch, so nothing happened when a link was copied.
- After an update from an older version where it is off, the app asks once whether to turn it on, and keeps the answer.
- Terms version 1.5: the Privacy Policy describes this, Start with Windows and the cleaning of audio files; the Terms say when
  credit has to stay with a work.
- Text that a password manager marks as private is no longer read.

### Fixed
- **Download audio** on TikTok saved the song a post uses, whole and without the speech, instead of the sound of the video.
  It now takes the sound out of the video itself.
- Windows 10 without its later updates, on a PC whose processor protects the stack (CET): .NET ended the app at its start without a
  word. Setup now says that Windows is missing updates and opens Windows Update. The protection itself stays on.
- Copied links no longer depend on the app's window, and a program that holds the clipboard for a moment no longer makes the
  app wait or lose the link. If Windows stops reporting copies, or after sleep, the app starts listening again by itself.
- A copied link surrounded by invisible marks, quotes or angle brackets, as some chat apps copy it, is recognised.
- The icon next to the clock also appears when the app starts before the taskbar is ready.
- The last line of the legal texts named an older version.

## [1.1.9] - 2026-12-28

### Added
- Instagram photos. A post with one photo shows it whole, with **Download photo**. A post with several shows them in the
  same window: arrows (or the arrow keys) go through them, with the number and the total on the picture. **Download photo**
  saves the one shown, **Download all** the whole set, in its order, in one folder named after the post.
- Mixed Instagram posts: every item has its own buttons, a photo or a video with its sound, and **Download all** saves both.
- If part of a set cannot be downloaded, the rest is saved, the app says which item is missing, and **Try again** fetches
  only that one.
- Photos are saved as Instagram sends them, in the largest size it offers: not converted, resized or cropped. Files that
  are already there are never replaced.

### Changed
- Text and icons are sharper. Text uses the ClearType smoothing Windows itself uses (greyscale on screens turned
  upright), and lines and icons are drawn on whole pixels. The font, the sizes and the layout are the same.
- Light and dark cover the whole app: title bar, link box, settings, lists, messages, popup and the menu next to the clock.
  With "Same as Windows" the app follows at once when Windows changes, without a restart.
- Each download engine has its own update schedule. yt-dlp, Deno and FFmpeg are looked up every 24 hours; a new FFmpeg is
  installed by itself at most once in 7 days, and at once with Update and repair. An engine whose source cannot be reached
  waits longer each time (1 hour up to 24) and does not hold up the others. The checks of every file are unchanged.
- Maximum compatibility keeps the full resolution and frame rate. It used to take 1080p H.264 from a site that also had 4K;
  now a 4K 60 fps video stays 4K 60 fps. The site's own H.264 and AAC are still copied as they are when they have the full
  quality. Otherwise the video is converted at a higher quality than before, on the NVIDIA graphics card (NVENC) where the PC has
  one and on the processor elsewhere, so the file is larger and 4K takes longer.
- HDR in Maximum compatibility: a normal (SDR) version of the site is taken when it has the same quality. Otherwise the light
  and the colours are tone mapped to SDR; before, such a video came out grey and washed out. Highest quality keeps the HDR.
  Settings now says so under Priority.
- M4A audio: the site's own AAC sound is copied, not encoded again.

### Fixed
- When the scaling of the screen changed while the app was open, the window could jump partly off the screen.
- While a video is being converted, the row no longer shows the size of the last part downloaded.

### Security
- Photos are accepted only over HTTPS from Instagram's own image servers, up to 50 MB, and only when the file really is a
  picture. They go through the proxy set in Settings.

## [1.1.8] - 2026-12-23

Security update. Nothing else changes: the interface, the download quality and the speed are those of 1.1.7.

### Security
- FFmpeg is never replaced by an older build. Its official source publishes a moving "latest" release with a SHA-256 but no
  signature, so the app now remembers the newest release it accepted. A release published before it is not downloaded,
  and a build dated before it is discarded after unpacking. Rolling back to the previous copy on this PC, and repairing
  with the same release, work as before.
- Thumbnails go through the proxy set in Settings, like the downloads. If that proxy cannot be used, the picture is not
  shown; it is never fetched directly instead. With no proxy set, nothing changes.
- A thumbnail stops downloading at 15 MB, even when the server does not say its size. A picture larger than 50 megapixels
  is not decoded.
- An app update stops downloading past the size its release states (at most 500 MB), its signature file past 4 KB, and a
  stopped or failed download leaves no file behind. The signature and SHA-256 checks are unchanged.
- The log hides passwords, cookies, headers and proxy passwords in every form yt-dlp accepts: "--option=value",
  shortened option names, "-p", and a proxy written without "http://". The commands themselves are unchanged.

## [1.1.7] - 2026-12-20

Reliability update, and one interface in place of three.

### Changed
- One new interface replaces Aurora, Mica and Studio: the window, the popup and Settings look alike, light or dark, Arabic
  or English. Your settings are carried over. The font is Alexandria.
- The window is as high as what it shows: small while it waits for a link, larger with a video. You choose its width, and
  it opens again where you left it. The video's picture is always shown whole, in its own proportions and colours: wide,
  square or upright.
- The key you press becomes the progress of that download, in the window and in the popup.
- Settings are seven lines that say what is chosen and open in place.
- Every failure, on every site, says which step failed (reading, starting, video, audio, merging, converting, saving, the
  engine) and why, with the same card and the same buttons in the window and in the popup.
- Try again is offered whenever repeating can help. It repeats only what failed, with the same link, kind, quality and
  format, and continues a partly downloaded file. Clicking it several times starts one attempt.
- The engines look after themselves: a daily check, an extra one after a technical failure (at most hourly), signature and
  SHA-256 checks and a trial run before a new one is used, never during a download. The last good engine comes back by
  itself if the new one fails, and damaged or missing engines are repaired from their official source.
- On small screens and at large Windows scales the middle of the window scrolls; the buttons always stay in view.
- The four sites have redrawn ZLM icons (a player, a phone, people, a photo). They are not the sites' logos, whose owners'
  rules do not allow them in this app.
- Signing in to a site is an extra choice, never a condition: every link is read without an account first, and Try again
  comes before Sign in.
- When YouTube refuses the connection, the app looks for a newer official engine within the hour instead of the next day,
  and says so at once instead of waiting and asking a second time.
- Cancel works while a link is being read, and at once.

### Added
- When a site asks for a sign-in, the failure card offers it: the site's own page, in a separate window, only after you
  agree. Settings > Sign-ins removes it.

### Removed
- The app no longer asks yt-dlp for an extra YouTube player client (tv_simply, which YouTube now refuses anyway). Which
  clients are used is left to the official engine, which is updated daily without a new version of the app. When YouTube
  asks to confirm you are not a robot, the card says so and offers Try again and the sign-in.

### Fixed
- Downloading the sound of a link after its video could delete the saved video when the site has no separate sound track.
  Every download now works in a temporary folder of its own and only adds files to yours: an existing file is never
  replaced, changed or removed. If its name is taken by a different file, the new one gets "(2)".
- The same link downloaded twice at the same moment, or as video and sound together, no longer shares unfinished files.
- A quality limit counted the height of upright videos, so "1080p" saved a smaller picture than the 1080 x 1920 on offer.
  Upright videos are now named by their shorter side too: 720 x 1280 is 720p, not 1280p.
- Maximum compatibility takes the highest H.264 resolution the site has; it could take 720p with 1080p on offer.
- Highest quality no longer prefers MP4 streams over better ones of the same size, the sound included.
- After a dropped connection, trying again could end in "Conversion failed" because of a half-saved cover picture.
- A dropped connection could be reported as a file that could not be converted.
- A link pasted again after its download had finished was not offered again.
- A damaged engine stopped downloads until it was repaired by hand, and a damaged record stopped engine updates.
- Settings damaged by a power loss came back as the defaults; now the copy from the save before is used. A settings file
  that cannot be written (full disk) no longer interrupts the app.
- Sizes and speeds could read in the wrong order in Arabic when the app was started in Arabic.
- A temporary file damaged on disk made every new try of that download fail.
- Deleted TikTok posts were reported as blocked in your country.
- After an update started from 1.1.5 or earlier, the app now opens again too.
- The installer asked you to close the app by hand when you ran it over an open copy. It now closes the app, installs and
  opens it again by itself, without questions, also over older versions. A running download or conversion is never stopped:
  the installer, and the update from Settings, wait until it finishes. The language is asked at the first installation only.

### Known issue
- YouTube can refuse a connection with "Sign in to confirm you're not a bot". In our tests on 2026-12-20 no YouTube video
  could be downloaded without an account, with 1.1.6 or with 1.1.7. The app does not get around such checks. It tries
  without an account, offers Try again and the optional sign-in, and installs an official yt-dlp fix by itself when one
  is released. TikTok, Facebook and Instagram are not affected.

## [1.1.6] - 2026-12-17

Performance and stability update. The three designs, the sites, quality, formats, engines and updates are unchanged.

### Changed
- A copied link's popup now appears at once (about 0.15-0.3 s instead of 2.6-6.5 s) with "Reading the link..." and
  fills in when the link has been read. Closing it, or a newer link pushing it out, stops the reading; at most four
  links are read at a time.
- A download starts from the details already read instead of reading the site a second time: YouTube starts about
  1.6 s after the click instead of 5-17 s. If those details have expired, it reads the link again by itself.
- A link pasted into the box is read at once; typing still waits until you stop.
- Next to the clock the app gives back the memory of the hidden window (working set about 26-40 MB instead of 145-160 MB).
- A dropped connection is waited out with growing pauses (1, 2, 4 ... 30 s) and the part already downloaded is kept.
- Uninstalling asks, in the app's language, whether to keep your settings and engines for a reinstall (the default)
  or remove everything, which asks once more. The videos and audio files you downloaded are never deleted.

### Fixed
- Copying the same link again after its popup closed showed nothing until another link was copied.
- After a failed download the main screen now offers Try again, which repeats the same download (link, kind, quality,
  format). A failed download's popup stays until you retry or close it; Try again works next to the clock.
- More than four popups could be shown at once during many quick copies.
- A video without sound, downloaded as audio, now says so clearly instead of "Something went wrong".
- The network error no longer says it will retry by itself when it has stopped retrying.
- After Check for updates the app now opens again by itself once the update is installed, as it was: with its window
  or next to the clock. This works for updates started from 1.1.6 on; after updating from 1.1.5 or earlier, open the
  app from the Start menu. The installer waits for the app to close instead of reporting it as still running.

## [1.1.5] - 2026-12-15

Visual update only; downloads, engines, quality, updates, the popup and Minimize next to the clock are unchanged.

### Changed
- Each supported site has its own original ZLM icon and colour next to its name: a screen (YouTube), a phone with a swipe
  (TikTok), people (Facebook) and a photo (Instagram). They are not the sites' logos or brand colours. Shown in the four
  home tiles of Studio, the site rows of Mica and Aurora, the link box, the video card and the picture placeholder, in
  light and dark, Arabic and English. Every icon colour has 4.4:1 contrast or more on its background.

## [1.1.4] - 2026-12-15

The three designs, popup, engines and quality are unchanged.

### Added
- Legal: Terms of Use, Privacy Policy, Disclaimer, Third-party licences and Credits & Acknowledgments (English, Arabic),
  readable offline in Settings > Legal; the terms are accepted once at first start.
- Settings: a switch to turn off the automatic engine check.

### Changed
- The four supported sites are shown by name, as text, instead of their logos: their brand terms do not allow a
  downloader to use the logos.

### Fixed
- Minimize next to the clock: with the option on, the close button (X) now hides the window next to the clock like the
  minimize button, instead of quitting. Clipboard detection, the popup and downloads keep running; double-click the
  icon to bring the window back. The app quits, and cleans up, only from Exit in the icon's menu. With the option off,
  both buttons work as before.
- Updates: builds made before the public release existed (an unpublished 1.1.2 test build) had no release channel and
  said so. The published 1.1.2, 1.1.3 and later find this release; an older test build needs 1.1.4 installed once by
  hand. Updates stay signed (`.zlmsig`) and checked with SHA-256; settings and engines are kept.

## [1.1.3] - 2026-12-14 (security update)

The screen, designs, quality options, engines and settings are unchanged.

### Security
- Updates are installed only with a valid ZLM publisher signature (`.zlmsig`, ECDSA P-256) from this repository's releases, on top of the SHA-256 check.
- Engine downloads must come from the official GitHub release pages of yt-dlp / FFmpeg builds.
- Advanced yt-dlp options: more options that run programs or read local files are blocked, including unique-prefix abbreviations and combined short flags; `--print` and `--netrc` still work.
- Output paths reported by yt-dlp must be inside the chosen output folder (no UNC paths).
- Explorer is started by its full Windows path.

## [1.1.2] - 2026-12-14 (first public release)

Clipboard detection, the tray and a desktop popup; the screen, designs, quality and engines are unchanged.

### Added
- Settings › Background (all saved at once): Detect copied links (off by default), Minimize to the notification area
  (off by default), and three popups: link found, download complete, download failed (on).
- Detect copied links: a Windows clipboard listener (no polling) picks up YouTube, TikTok, Facebook and Instagram
  links only; plain text, pictures, other sites and the same link twice are ignored, and nothing is kept. With the
  window open and free the video also shows on the screen, never downloaded; an active download is not interrupted.
- Minimize to the notification area: the minimize button hides the window next to the clock; double-click or Open
  brings it back. Menu: Open, Detect copied links (tick), Settings, Exit. The close button still exits the app.
- Desktop popup (the app's own WPF window, not Windows notifications): when a link is copied, whether the window is
  open, minimized or hidden next to the clock, a card slides up at the bottom right of the screen under the cursor, above the taskbar, with the
  picture, title, platform, resolution, frame rate and size, and Download video / Download audio. The download runs
  in the background with progress and Cancel inside the card, then Open file / Open folder; a failure shows the
  reason and Try again. Clicking the picture or title opens the app on that video. It follows the current design,
  theme and language, never takes the focus, hides after 15 s untouched (paused while the mouse is over it, never
  during a download) and stacks up to four cards, one per link. It does not depend on the Notification Center, so it
  appears while Windows Do Not Disturb is on; the app reads and changes no Windows setting.

## [1.1.1] - 2026-12-14 (not released separately)

Two changes; nothing else changed.

### Added
- Settings › Video quality: Highest quality (default, unchanged) or Maximum compatibility, an MP4 with H.264 video and
  AAC audio that every player opens, Windows Media Player Legacy included. It is taken from the site when offered (no
  re-encoding); when the site offers H.264 only at a lower resolution, the Download video line says so
  ("Maximum compatibility, 1080p (highest: 2160p)"; Studio shows it under the details). When the site offers no H.264
  at all, the file is converted with FFmpeg at the same resolution (H.264 CRF 18, AAC 192 kb/s), copying any stream
  that already fits. Cause found with FFprobe: YouTube's highest quality is often AV1, which WMP Legacy cannot decode.

### Changed
- The main content grows with the window in all three designs (one uniform scale from 1× at the normal size up to 3×,
  in device-independent pixels so any resolution and DPI keep the same proportions) and is centred both ways. Text,
  icons and logos are vectors; thumbnails are now decoded at up to 1280 px so they stay sharp when enlarged.
- Studio: the video picture keeps its 16:9 frame for portrait videos (reels, TikTok) instead of growing past the window.

## [1.1.0] - 2026-12-14 (not released separately)

One screen instead of pages, in three designs you can switch between.

### Added
- Three designs, each in light and dark and in Arabic and English: Aurora (default, lit by the video's colours,
  Readex Pro), Mica (Windows 11 material, Segoe UI) and Studio (picture and details side by side, IBM Plex Sans Arabic).
  Settings › Design switches at once, with a small preview of each; the choice is saved. Only the active design is
  loaded. Switching never stops a running download.
- Paste a link and it is read automatically (no Analyze button). The card shows the picture, title, channel, site
  logo, length, highest resolution, frame rate, HDR and approximate size. Two buttons: Download video, Download audio.
- Video downloads take the highest original quality (4K, 8K, 60 fps, HDR when offered) and merge without re-encoding.
- Progress in place: percent, size, speed, time left, merging/converting, Cancel; then Open file and Open folder.
- Engines install and repair themselves; Settings › Download engines › Update and repair.
- Automatic clean-up on exit and at the next start: cache, temp, partial and cancelled downloads, merge parts,
  thumbnails, logs, crash dumps in the app folder. Engines, settings and finished files are never touched.

### Changed
- Closing the window closes the app (asks first while a download runs). No notification-area icon, no clipboard watch.
- Partial files go to the app's temp folder (`--paths temp:`), so cancelled downloads leave nothing in Downloads.
- Video format choice prefers higher frame rate and HDR at the same resolution.
- Size estimate uses bitrate × length when a site lists no size (YouTube streams).
- Window caption buttons are drawn by the app where a design paints the title area (Windows still handles them, so
  Snap layouts work); Mica shows the real ones.

### Removed
- Sidebar and the Home, Downloads, Completed, History, Playlists, Media Tools, Subscriptions, Engine Manager and About
  pages; the download history database (the old `zlm.db` is deleted at start); sites other than YouTube, TikTok,
  Facebook and Instagram. The old pages are kept, not compiled, in `archive/ui-v1/`.

## [1.0.0] - 2026-12-14 (not released separately)

### Added
- Home: paste and analyze a link, real format list, quality/codec/container/audio track, size estimate, per-download
  folder, presets with URL-pattern auto pick, batch of many links.
- Downloads: queue with concurrency or sequential mode, stop/resume from `.part`, cancel that ends the whole process
  tree, auto retry, retry failed, move up, pause/resume/cancel all, clear finished, card and compact views, per-job
  log with search, verbose restart, copy command line, stream preview, delete file, drag out, taskbar progress.
- Crash safety: engines run in a Windows Job Object and die with the app; unfinished jobs restore as Interrupted.
- Completed page and History (search, filters by platform/date/type, re-download, export).
- Playlists and channels: select items, latest N, uploaded-after date, skip downloaded, oldest first, stop at the first
  downloaded item, folder per playlist; subscriptions with scheduled checks.
- Audio extraction (MP3, WAV, FLAC, M4A, AAC, OPUS, OGG), metadata and cover art, subtitles (download, embed, burn-in).
- Media tools: convert video/audio, trim (multi clip), extract audio, merge, compress, resize, FPS, frames, metadata
  editor, embed subtitles, thumbnail and subtitle download; NVENC/AMF/QSV with CPU fallback.
- Engine manager: install/update/repair/rollback yt-dlp, FFmpeg/FFprobe and Deno from official releases with SHA-256;
  stable/nightly channel, tag pinning, yt-dlp console.
- Settings: 14 tabs with search, pro mode with an Advanced tab (SponsorBlock, retries, timeouts, sleep, headers,
  file naming, info.json, fixup, post-processor args, extractor args, checked custom arguments), proxy and IPv4/IPv6,
  cookies with consent, before/after programs, export/import/reset.
- Arabic and English with full RTL and live switching; dark, light and system themes with six accent colours.
- Clipboard monitor (opt-in), tray icon, prevent sleep, completion notifications.
- Inno Setup installer (per-user, keep-data uninstall option) and SHA-256 checksum file.

### Fixed during testing
- The downloads list stopped showing new jobs in long sessions (view detached after garbage collection).
- YouTube's intermittent "confirm you're not a bot" now gets one automatic retry after 8 seconds (analysis and download).
- Dark theme lost Fluent styling; two navigation items could look selected; empty playlist titles; History actions
  off-screen; a stale settings copy could overwrite newer changes.

### Security
- Engine arguments are always a list, the URL goes after `--`, only http(s) links are accepted, and custom options
  are checked against a denylist. Secret header values are hidden in logs and never stored.
