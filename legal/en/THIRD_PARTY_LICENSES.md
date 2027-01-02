# ZLM Media Downloader — Third-Party Licenses

Version 1.6 · Effective 2027-01-02
Copyright © 2026-2027 ZLM Software

ZLM Media Downloader is free software under the MIT License (the LICENSE file in the app folder). It uses the components below. Each one stays under its own licence, and nothing in the app's Terms of Use limits the rights those licences give you. The full notices are in THIRD-PARTY-NOTICES.txt and the licenses folder, both in the app's installation folder.

## Included in the app

- **.NET runtime 10.0.16 and WPF, including the Fluent theme** (included because the app is self-contained) — Most files: Copyright (c) .NET Foundation and Contributors. MIT License (licenses\DOTNET-LICENSE.txt). The notices for the open-source code inside the runtime are in licenses\DOTNET-THIRD-PARTY-NOTICES.txt. https://github.com/dotnet/runtime and https://github.com/dotnet/wpf
- **.NET files under the Microsoft .NET Library licence** — coreclr.dll, Microsoft.DiaSymReader.Native.amd64.dll, PresentationNative_cor3.dll, vcruntime140_cor3.dll and wpfgfx_cor3.dll. Microsoft Software License Terms for the Microsoft .NET Library. https://dotnet.microsoft.com/dotnet_library_license.htm
- **D3DCompiler_47_cor3.dll** (part of WPF) — Microsoft Windows SDK License Terms (distributable code). https://learn.microsoft.com/legal/windows-sdk/license
- **About the Microsoft files** — Which .NET file has which licence comes from Microsoft's own list: https://github.com/dotnet/core/blob/main/license-information-windows.md. ZLM Software includes these files unmodified and only as part of the app, and keeps Microsoft's notices in them. Microsoft does not make, endorse or support ZLM Media Downloader.
- **CommunityToolkit.Mvvm 8.4.2** — Copyright (c) .NET Foundation and Contributors. MIT License. https://github.com/CommunityToolkit/dotnet
- **Microsoft.Web.WebView2 1.0.4370.26** (shows a site's own sign-in page) — Copyright (C) Microsoft Corporation. All rights reserved. BSD 3-Clause licence (licenses\WEBVIEW2-LICENSE.txt, notices in licenses\WEBVIEW2-NOTICE.txt). https://www.nuget.org/packages/Microsoft.Web.WebView2
- **Alexandria 5.100** (interface font) — Copyright 2022 The Alexandria Project Authors. SIL Open Font License 1.1 (licenses\OFL-Alexandria.txt). Included unmodified. https://github.com/Gue3bara/Alexandria
- **JetBrains Mono** (numbers in the setup and uninstall window only) — Copyright 2020 The JetBrains Mono Project Authors. SIL Open Font License 1.1 (licenses\OFL-JetBrainsMono.txt). Included unmodified. https://github.com/JetBrains/JetBrainsMono
- **Simple Icons 16.42.0** (the outlines of the marks on the links to ZLM Software's own pages) — CC0 1.0. The marks themselves belong to their owners. https://github.com/simple-icons/simple-icons
- **Inno Setup 7.1.1** (the setup and uninstall program) — Copyright (C) 1997-2026 Jordan Russell. Portions Copyright (C) 2000-2026 Martijn Laan. Inno Setup License. https://jrsoftware.org/files/is/license.txt

## Site names

The app names YouTube, TikTok, Facebook and Instagram in plain text, only to say which sites it works with, next to original icons by ZLM Software and not their logos. The marks of YouTube, Instagram, TikTok and Telegram appear only on the links to ZLM Software's own pages there (Settings, "Connect with me"). The names and marks are trademarks of their owners.

## Downloaded by the app on first use (not in the installer)

The app downloads these programs directly from their official GitHub releases, checks the published SHA-256 checksum, and keeps them in its own data folder. They run as separate programs. ZLM Software does not include them in its installer or its source code. Their source code is available from their projects at the links below.

- **yt-dlp** (yt-dlp.exe, Windows release) — source from github.com/yt-dlp/yt-dlp (stable) or github.com/yt-dlp/yt-dlp-nightly-builds (nightly, if you turn it on). The source code is under The Unlicense (public domain). The Windows yt-dlp.exe is a PyInstaller bundle that includes GPLv3+ code, so that executable as a combined work is licensed under the GNU General Public License version 3 or later. It also contains Python, mutagen (GPL-2.0-or-later) and other components, listed in THIRD_PARTY_LICENSES.txt in the yt-dlp source. https://github.com/yt-dlp/yt-dlp#license
- **FFmpeg and FFprobe** ("gpl" builds) — from github.com/yt-dlp/FFmpeg-Builds. Built with --enable-gpl --enable-version3 (including libx264 and libx265), so these builds are licensed under the GNU General Public License version 3 or later ("ffmpeg -L" prints the licence). Source code: https://ffmpeg.org/download.html and https://github.com/FFmpeg/FFmpeg. FFmpeg is a trademark of Fabrice Bellard.
- **Deno** — from github.com/denoland/deno. Copyright (c) the Deno authors. MIT License. Deno is built on other open-source projects, such as V8 and Rust crates, under their own licences. https://github.com/denoland/deno

## Provided by Windows (not included)

- **Microsoft Edge WebView2 Runtime** — used only by the sign-in window. It is part of Windows 11 (and of Microsoft Edge on Windows 10); the app does not install or download it.

## In the source code only (not in the app)

- **Microsoft.Data.Sqlite** (storage project and tests) — Copyright (c) .NET Foundation and Contributors. MIT License. https://github.com/dotnet/efcore

ZLM Media Downloader · Third-Party Licenses · Version 1.6 · Copyright © 2026-2027 ZLM Software
