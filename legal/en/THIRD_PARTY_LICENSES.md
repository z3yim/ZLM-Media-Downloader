# ZLM Media Downloader — Third-Party Licenses

Version 1.0 · Effective 2026-12-15
Copyright © 2026 ZLM Software

ZLM Media Downloader is free software under the MIT License (the LICENSE file in the app folder). It uses the components below. Each one stays under its own licence, and nothing in the app's Terms of Use limits the rights those licences give you. The full notices are in THIRD-PARTY-NOTICES.txt and the licenses folder, both in the app's installation folder.

## Included in the app

- **.NET runtime and WPF, including the Fluent theme** — Copyright (c) .NET Foundation and Contributors. MIT License. https://github.com/dotnet/runtime and https://github.com/dotnet/wpf
- **CommunityToolkit.Mvvm 8.4.2** — Copyright (c) .NET Foundation and Contributors. MIT License. https://github.com/CommunityToolkit/dotnet
- **Readex Pro** (font of the Aurora design) — Copyright 2018 The Readex Pro Project Authors. SIL Open Font License 1.1 (licenses\OFL-ReadexPro.txt). https://github.com/ThomasJockin/readexpro
- **IBM Plex Sans Arabic** (font of the Studio design) — Copyright 2017 IBM Corp. SIL Open Font License 1.1 (licenses\OFL-IBMPlexSansArabic.txt). https://github.com/IBM/plex
- **Site marks for YouTube, TikTok, Facebook and Instagram** — drawings from Simple Icons, CC0 1.0. https://simpleicons.org. The marks are trademarks of their owners and are shown only to say which sites the app works with.

## Downloaded by the app on first use (not in the installer)

The app downloads these programs directly from their official GitHub releases, checks the published SHA-256 checksum, and keeps them in its own data folder. They run as separate programs. ZLM Software does not include them in its installer or its source code. Their source code is available from their projects at the links below.

- **yt-dlp** (yt-dlp.exe, Windows release) — source from github.com/yt-dlp/yt-dlp (stable) or github.com/yt-dlp/yt-dlp-nightly-builds (nightly, if you turn it on). The source code is under The Unlicense (public domain). The Windows yt-dlp.exe is a PyInstaller bundle that includes GPLv3+ code, so that executable as a combined work is licensed under the GNU General Public License version 3 or later. https://github.com/yt-dlp/yt-dlp#license
- **FFmpeg and FFprobe** ("gpl" builds) — from github.com/yt-dlp/FFmpeg-Builds. Built with --enable-gpl --enable-version3 (including libx264 and libx265), so these builds are licensed under the GNU General Public License version 3 or later ("ffmpeg -L" prints the licence). Source code: https://ffmpeg.org/download.html and https://github.com/FFmpeg/FFmpeg. FFmpeg is a trademark of Fabrice Bellard.
- **Deno** — from github.com/denoland/deno. Copyright (c) the Deno authors. MIT License. Deno is built on other open-source projects, such as V8 and Rust crates, under their own licences. https://github.com/denoland/deno

## Provided by Windows (not included)

- **Segoe UI and Segoe Fluent Icons** — used by the Mica design and the window buttons. They come with Windows and are not included in the app.

## In the source code only (not in the app)

- **Microsoft.Data.Sqlite** (storage project and tests) — Copyright (c) .NET Foundation and Contributors. MIT License. https://github.com/dotnet/efcore

ZLM Media Downloader · Third-Party Licenses · Version 1.0 · Copyright © 2026 ZLM Software
