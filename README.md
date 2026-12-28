<p align="center"><img src="design/Ash-Pure-approved.png" width="96" alt="Ash flame logo"></p>

# Ash — developer preview 0.1.3

Ash is a Windows browser concept brought to life as a native C# / WPF app with the Chromium-based Microsoft Edge WebView2 runtime. The matte interface follows the approved V9 concept and uses the approved Pure ivory flame mark.

## Design

![Approved focus-mode concept](design/V9-01-Focus.png)

![Approved sidebar concept](design/V9-02-Sidebar.png)

These are approved design concepts, not screenshots of a tested Windows build.

## Try the Windows preview

1. Download the Windows x64 preview ZIP from [GitHub Releases](https://github.com/obaidkwork/Ash/releases), or build the app using the instructions below. Extract the ZIP into a normal folder and keep the files together.
2. Open **Ash.exe** on a Windows 11 x64 PC. The .NET runtime is bundled; the [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) needs to be installed (normally present on Windows 11).
3. Enter `https://example.org` or a search term in the floating address bar. The left-hand icon in the top strip toggles the sidebar.
4. Create tabs/workspaces with the sidebar, right-click a tab for grouping, and use the `+` in the new-tab shortcut dock to create a shortcut or shortcut folder.

This is an unsigned development preview, not a signed production installer or default-browser registration. Do not use it for sensitive browsing yet. If Windows reports a security warning, verify the download with the supplied SHA-256 digest before deciding whether to run it; do not disable OS protections. The Windows GUI and real webpage behavior still require Windows testing. **The executable was successfully cross-compiled for Windows x64, not launched in Windows.**

## What’s new in 0.1.3

- Responsive V9 shortcut dock: the exact 46×42 tiles, 22px spacing, 10px tile corners, 33px side insets and 94px shelf height. An empty dock contains only the add tile, and the width grows with shortcuts up to the original 656px width or the floating toolbar width, whichever is smaller. The last ellipsis tile contains overflow shortcuts and folders, including management actions.
- Unified icon-anchored, rounded matte menus for downloads, extensions, toolbar, workspace, bookmarks, tab actions and shortcuts. Bottom-toolbar menus open above their own icons when space permits. The download panel lists actual current-session operations and progress; extension management remains unavailable.
- Animated sidebar resizing, menu appearance, shortcut/page entry and subtle hover/press/focus states, respecting Windows animation preferences. Refined V9 icon paths, title/frame and address spacing, retaining the Pure logo.
- 51 automated checks, including 18,631 responsive dock combinations. Native Windows visual, animation and download testing remains pending.

## What’s new in 0.1.2

- Restore the approved V9 sidebar hierarchy, grouped tabs, full-width New tab row, workspace cards, title strip and inset address field with internal bookmark action.
- Match the approved matte surfaces, spacing, glyph scale, shortcut tiles, and embedded Inter typography.
- Maximize to the monitor work area rather than the full monitor; request rounded normal window corners on Windows 11.
- Real web pages remain real; the example Fieldnotes page in the design is a mockup, not a built-in website.

## What’s new in 0.1.1

- Recover the prior good session if the primary file is missing or damaged.
- Repair invalid workspace, tab, group and shortcut records without discarding valid entries.
- Improve browser-process retry controls and reject control characters in URLs.
- Preserve the approved V9 design. Native Windows verification is still pending.

## Implemented in the first phase

- Native 36px title strip with Pure icon, muted open-tab count, page title and window controls.
- Floating 706×42px bottom navigation bar, centered in the available webpage area, with URL entry/search, navigation controls, bookmark, download control and menu.
- 246px collapsible sidebar (including the V9 page gap) which resizes the webpage area and shifts the floating toolbar. Tab groups, group collapse, per-tab close, and workspace creation/switching.
- New-tab page only: centered logo and copy, responsive matte shortcut dock tucked behind the address bar, editable shortcut collection and shortcut folders.
- Local session restore: URLs, active workspace/tab, groups, sidebar state, shortcuts and bookmarks. Browser cookies and web data use the WebView2 profile. Workspaces organize tabs and **are not isolated browser profiles**.
- Session-local downloads menu with status and cancellation, backed by WebView2 operations; no persistent download-history manager yet.
- HTTP/HTTPS navigation only; web messages/host objects disabled, custom external scheme launches and privileged site permission requests denied. WebView2's normal certificate validation remains in force.

The app uses standard Chromium WebView2 and does not implement a new rendering engine. The extensions control explicitly identifies that extension management is not available yet. Camera/microphone/location and other privileged site permissions are disabled in the preview. Some popup-based sign-ins, media/DRM, and extensions may not work; WebView2 composition has known protected-media limitations. The current implementation does not provide Sync, browser profiles, history search, password-manager UI, private browsing, updater, installer or Chrome Web Store installation. Search queries entered in the address bar go to Google; direct URLs go to the requested website. No telemetry or cloud sync is added by Ash itself.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl+L | Address field |
| Ctrl+T | New tab |
| Ctrl+W | Close active tab |
| Ctrl+Tab / Ctrl+Shift+Tab | Next / previous tab |
| Ctrl+B | Sidebar |
| Ctrl+R / F5 | Reload |
| Alt+Left / Alt+Right | Back / forward |

Native shortcuts are implemented at the WPF window level; keyboard delivery from inside the composed WebView is part of Windows smoke testing.

## Build from source

Install the .NET 10 SDK. From the source root, on Windows:

```powershell
dotnet run --project tests/Ash.Core.Tests
dotnet publish src/Ash/Ash.csproj -c Release -r win-x64 --self-contained true -o out/portable
```

Run `out/portable/Ash.exe`. For distribution, include the license and notice files in `third-party/` alongside the published folder. The WebView2 SDK is pinned to 1.0.4443.33. Inter 4.1 is bundled under the SIL Open Font License; see `third-party/Inter-OFL.txt` and [the Inter project](https://github.com/rsms/inter). The .NET runtime in the supplied binary is 10.0.16. The built executable uses the approved flame icon; `design/` contains the V9 design reference images, not real application screenshots. `src/Ash/assets/` contains the selected SVG, PNG and ICO.

Session data is saved under `%LOCALAPPDATA%\AshBrowser\` rather than the executable folder. Removing an extracted app folder does not delete that data. Back up the folder while Ash is closed before future development builds. State writes flush a complete snapshot before atomic replacement. The previous successful session is kept as `session.json.bak`; if the current session is missing or corrupt, Ash attempts recovery from that backup and preserves the unreadable primary separately. Both files may contain browsing URLs, so keep them private. Do not publish the session/profile directory or browser cookies.

## Verification and remaining work

Cloud baseline reverified on December 28, 2026 with .NET SDK 10.0.405: Windows x64 self-contained cross-publish succeeded. Cross-platform console tests: 51 passed, covering responsive dock width and overflow, URL filtering, searches, session persistence, grouped tabs, workspaces, bookmarks/shortcut folders, malformed session repair, previous-session recovery, corrupt-file preservation, and unique tab identity across workspaces. See `tests/Ash.Core.Tests`.

Before calling this a working Windows daily-use browser, complete the smoke checklist in `scripts/WINDOWS-SMOKE.md` on Windows. Then prioritize browser focus/keyboard and navigation correctness, real favicons/shortcut presentation, security/permission UX, performance/restore, downloads and extension compatibility. This repository is the public source baseline. Windows test builds are published as [GitHub prereleases](https://github.com/obaidkwork/Ash/releases); native Windows smoke testing is still pending. Third-party notices and licenses are in `third-party/`. A separate license for Ash’s own code has not been selected.

Microsoft references: [WPF WebView2 composition](https://learn.microsoft.com/en-us/microsoft-edge/webview2/platforms/wpf), [WebView2 composition control](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.wpf.webview2compositioncontrol), [WebView2 SDK package](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4443.33).
