<p align="center"><img src="design/Ash-Pure-approved.png" width="96" alt="Ash flame logo"></p>

# Ash — public beta 0.2.0

Ash is a Windows browser concept brought to life as a native C# / WPF app with the Chromium-based Microsoft Edge WebView2 runtime. The matte interface follows the approved V9 concept and uses the approved Pure ivory flame mark.

[Visit the Ash website](https://getash.app/) · [GitHub Pages mirror](https://obaidkwork.github.io/Ash/) · [Support](mailto:support@getash.app) · [Download the Windows beta](https://github.com/obaidkwork/Ash/releases)

## Ash in action

Actual Windows screenshots supplied by Obaid K. (December 29, 2026). The browser window has been cropped from the desktop for clarity; its interface has not been recreated.

### Focus mode and custom wallpaper

![Ash focus mode, custom sunset wallpaper and floating navigation](docs/assets/screenshots/ash-focus.webp)

### Sidebar and Spaces

![Ash with the sidebar open and custom wallpaper](docs/assets/screenshots/ash-sidebar.webp)

### Matte Dark and Light

![Ash matte Dark with the sidebar open](docs/assets/screenshots/ash-dark.webp)

![Ash Light theme browsing YouTube](docs/assets/screenshots/ash-light.webp)

### Glass

![Ash Dark with glass navigation over a webpage](docs/assets/screenshots/ash-glass.webp)

The original approved concept images are retained in [design/](design/).

## Try the Windows public beta

**Security notice: this is an unsigned public beta, not a production release.** The installer, Ash binaries and uninstaller have no verified publisher signature. Windows Smart App Control may block installation outright. The SHA-256 digest checks download integrity, not publisher identity. Do not disable Windows security protections or use the beta for sensitive browsing.

1. Download **Ash Windows x64 Setup.exe** from [GitHub Releases](https://github.com/obaidkwork/Ash/releases). Confirm Windows' administrator prompt, then click **Install** (or use the top-right × to close without changing files). The custom matte setup installs Ash to the Windows Program Files folder, normally `C:\Program Files\Ash`, and creates a Start menu shortcut. On success, leave **Open Ash** checked and click **Done** to launch through the normal Windows desktop, or uncheck it to finish without launching.
2. Open Ash from Start if you did not launch it from setup. The .NET runtime is bundled; the [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) must already be installed (normally present on Windows 11).
3. On a genuinely new profile, explore the six-step Studio setup or select **Skip setup**. Existing profiles are not interrupted by upgrades; choose **Setup tour** in the browser menu to revisit it. Enter `https://example.org` or a search term in the floating address bar. The left-hand icon in the top strip toggles the sidebar.
4. Under the floating bar's three-dot menu, select **Check for updates**. Download a newer compatible setup and explicitly select Install update. Windows prompts for administrator approval; Ash closes only after the installer starts; confirm **Install** in the setup window.
5. To uninstall, open Windows Settings → Apps → Installed apps → Ash Browser → Uninstall. The matching matte uninstaller asks for confirmation. By default it preserves your local browsing data. Select **Delete all Ash files, including my local data** to also permanently remove the interactive Windows user’s Ash profile (history, cookies, saved passwords, Spaces and preferences). Downloads saved outside the profile and other users’ profiles are not removed.

The v0.1.24 preview passed native upgrade, restored-window placement, crash recovery, download consent, private cleanup and local unpacked MV3 compatibility. A scripted popup closed the entire browser and lost its opener in v0.1.24. Native v0.1.25 testing then found stalls on new-window requests. v0.1.26 removes controller initialization from the native callback and passed the core Windows loopback popup retest (opener messaging, child-only close, ordinary links and private-window isolation). Cold-target races and real identity-provider flows remain unverified.

## Public beta status

This is an **unsigned public beta**, not a stable or production browser. Compatibility and security testing continues during beta. Windows 11 x64 is recommended, with Microsoft Edge WebView2 Evergreen Runtime and administrator approval for setup. The .NET runtime is bundled; x86/Arm64 builds are not offered. See [the pre-beta test gate](PRE-BETA.md), [privacy notes](PRIVACY.md), [security reporting](SECURITY.md), and [third-party notices](third-party/).

## What’s new in 0.2.0

- First Windows public beta, based on the preceding developer previews and their native regression checks.
- Restore consistent rounded outer window corners with one theme-matched edge; align inner and outer bottom arcs with equal spacing. Maximized and immersive fullscreen remain rectangular.
- 446 automated checks passed; the exact final application payload was verified on Windows in both themes, with sidebar and maximize/restore regression checks. See [native evidence](PRE-BETA.md#released-public-beta--v020).
- Report reproducible issues to [support@getash.app](mailto:support@getash.app). Include the version, Windows build, WebView2 version, display scale and steps; redact personal data. Microsoft Store distribution is planned after the beta.

## What’s new in 0.1.31

- Keep anchored browser, download and extension menus inside Ash's own window, intersected with the monitor work area. Menus keep their natural width and height whenever space permits; compact windows scroll only when necessary.
- Position the notch against the actual button after clamping and re-fit as the owner or anchor moves. Preserve the floating bar's clearance and theme.
- 441 automated checks passed (7 new); native compact onboarding and keyboard baseline passed on v0.1.30, with the dropdown overflow corrected in this candidate. See [PRE-BETA.md](PRE-BETA.md) for native regression status. Unsigned developer preview, not a public beta.

## What’s new in 0.1.30

- Replace the startup session-recovery modal with a themed, dismissible and non-blocking notice. Normal navigation and four-digit Space unlock remain available; fullscreen hides the notice and private windows never acquire it.
- Capture the recovery reason before autosaves clear recovery flags; show it once per process and queue persistence without waiting for a locked Space to be unlocked. Preserve the existing storage-layer recovery and certificate policy.
- 434 automated checks passed (6 new). Native Windows upgrade and all three recovery-presentation scenarios passed on Obaid-VM, including locked-Space unlock, fullscreen, private window and restart; see [the test record](PRE-BETA.md#native-upgrade-and-recovery-notice-retest--2026-12-30). This is an unsigned developer preview, not a public beta.

## What’s new in 0.1.29

- Show a dedicated certificate-not-trusted screen for failed HTTPS main-document navigation, preserve the exact attempted URL instead of the old page or blank tab, and suppress misleading stale document details and previews.
- Keep certificate cancellation unconditional. Retry or navigate to another address; there is no exception or continue-anyway control. Unrelated resource errors do not mark the current main document.
- 428 automated checks passed (11 new). Native v0.1.28 confirmed rejection but exposed unclear error presentation; v0.1.29 native certificate, locked-Space and recovery-storage retests passed; full recovery presentation requires remediation. See [the pre-beta test record](PRE-BETA.md). This is an unsigned developer preview, not a public beta.

## What’s new in 0.1.28

- Stabilize immersive fullscreen transitions without replacing the window's existing WPF chrome or unnecessarily restoring and re-maximizing the window. Resize a maximized window directly to the monitor or normal work area, and preserve the pre-fullscreen state.
- Defer host geometry changes until after WebView2's fullscreen event callback returns. Refresh only the current selected presentation after layout; no page reload, zoom change, or perpetual rendering loop.
- Add clearly visible corner markers to the local static fullscreen fixture to make incomplete frames and clipping easier to diagnose.
- 417 automated checks passed (7 new). Partial native retest: the v0.1.28 upgrade, fullscreen geometry, YouTube playback, Escape and prior window/form state passed on Windows. Static-page remote captures can still show stale frames that clear on repaint; direct display verification is outstanding. See [the native test record](PRE-BETA.md#native-upgrade-and-fullscreen-retest--2026-12-30). This is not a public beta.

## What’s new in 0.1.27

- Preserve the last completed document’s title and connection metadata when an interrupted attachment navigation leaves the exact same document visible. Never restore stale HTTPS metadata for new content or certificate failures.
- Native WebView2 fullscreen events expand the active web content to the monitor, hiding the Ash titlebar, sidebar, dock and floating bar. A transient host cue explains how to exit; Escape or leaving the selected document restores the previous window state and chrome.
- Scope immersive mode to a live, selected, foreground and unlocked tab; ordinary maximize continues to respect the Windows work area.
- 410 automated checks passed. Native download and YouTube fullscreen regression passed; the static fixture capture exhibited artifacts. This is a developer preview, not a public beta.

## What’s new in 0.1.26

- Prepare at most one hidden, never-navigated popup WebView2 in the active window’s profile outside native new-window callbacks. Assign it synchronously when ready; do not wait for controller creation or UI work while the opener is blocked.
- If the spare is unavailable, a user-initiated HTTP(S) request opens an ordinary tab after the callback returns. A cold blank target is blocked rather than pretending to have a native opener. Native opener/closure passed the Windows loopback regression; the cold-target fallback still requires targeted native testing.
- Prevent stale or background requests from consuming a spare; discard it on lock, Space switch, process failure or retry. Continue blocking non-web requests, and keep normal/private browsing storage separate.
- Preserve the current interface. 394 automated checks; core native Windows popup retest passed. See PRE-BETA.md for outstanding compatibility checks.

## What’s new in 0.1.25

- The v0.1.25 candidate attempted to use a fresh WebView2 child tab in the opener's current browser profile, preserving native opener messaging. Scripted closure is scoped to a live popup tab and returns to the opener when possible.
- Exact initial blank popup documents are permitted for subsequent HTTP(S) navigation; other non-web schemes, unsolicited popups, and stale/background/locked requests remain blocked. Neither popup nor opener is auto-suspended while linked.
- The SDK's automatic host-window closure is intercepted without changing ordinary window close behavior. Expanded local-only popup test fixture and 381 automated checks. Native popup, private window and normal window closure retest is required; real identity providers may still reject embedded browsers.

## What’s new in 0.1.24

- Size the browser window to the Windows usable display area before first launch; fit oversized or off-screen restored windows to the nearest monitor.
- Preserve user-sized windows that already fit and keep the approved native corner/frame design. Respect the taskbar and negative monitor coordinates.
- Apply the same restored-window guard to Studio onboarding.
- 355 automated checks, including eight restored-window placement regressions. Native small-display upgrade and restored-window placement passed on Obaid-VM.

## What’s new in 0.1.23

- Studio onboarding theme cards now display Ash’s actual new-tab gradient or selected wallpaper, with no decorative shapes. Dark, Light, tint and live glass previews remain interactive.
- Tutorial badges 2 and 3 attach directly to the shortcut dock and floating navigation bar edges, keeping their positions aligned when the preview scales.
- Simplified the optional default-browser step to one centered Open Windows settings button; Next continues without changing defaults.
- Windows Installed Apps publisher and executable company metadata now identify Obaid K.; the preview remains unsigned.

## What’s new in 0.1.22

- Use one compositor-owned window frame and rounded corner treatment on Windows 11, with theme-matched borders and the previous WPF fallback on older Windows. Maximized windows remain fitted to the monitor work area.
- Unified Studio onboarding and the browser's Create Space dialog, including name, icon and color selection. Glass appearance previews now use visibly frosted live controls with a meaningful sample backdrop, in both Light and Dark.
- Branded **ash.** splash fades in before first-launch Studio setup and again after completion, following Windows reduced-motion settings. Existing users can still replay Setup tour.
- Installer's optional Open Ash launches as the interactive desktop user and requests foreground activation without permanently pinning Ash on top.
- Optional, unchecked full-profile removal in the uninstaller. Only the interactive user's Ash local data is eligible; unrelated and linked paths are not followed. Normal uninstalls preserve the profile. Native Windows visual, foreground, and uninstall validation is still pending.

## What’s new in 0.1.21

- Studio first-launch onboarding: six native screens with editorial typography, bento appearance and Space cards, a miniature floating-bar/sidebar tutorial, optional Windows default-apps settings and a ready screen.
- Light/dark previews, independent glass toggle, existing tint palette and local wallpaper selection. Optional Work, Study and custom Spaces; existing tabs, data and profile selection are preserved. Changes are applied only on Start browsing. Skip setup retains the current settings; closing exits the unfinished first launch.
- A completed marker is stored atomically with the session; older profiles do not see the wizard automatically. Setup tour is available in normal unlocked windows for explicit replay. An initial external link opens directly; links arriving during the first-launch wizard are queued and opened after it closes.
- 336 automated checks passed; Windows x64 cross-build. Native first-launch layout, input, Windows default settings and restart remain pending in the public beta QA matrix. The preview remains unsigned.

## What’s new in 0.1.20

- Windows HTTP/HTTPS default-browser registration. Open **Set as default browser** from the menu to use Windows Settings; Ash never changes your choice automatically. External links route into an unlocked normal window, including when Ash is already running. Private or locked Spaces are not reused. Native Windows registration, link routing and uninstall tests remain pending.
- Explicit confirmation before new foreground downloads; hidden or locked download starts are rejected. Neutral connection icon avoids suggesting that HTTPS alone proves a site is safe. Private profile cleanup retries while Ash is running.
- Updated privacy/security information and a local-only website/extension QA fixture. Supported WebView2 APIs, native sign-in/cookies, fullscreen and popup-dependent behavior require native verification. Direct store installation is unsupported.
- The website retains its approved appearance controls and developer preview label. First-launch onboarding was deferred in this release.

## What’s new in 0.1.19

- Performance settings: optional five-minute inactive-tab sleeping, off by default. Selecting a sleeping tab resumes the live WebView without navigation. Pinned tabs, active navigation, audio, downloads, locked Spaces and private windows are excluded. Existing automatic low-memory hints remain available.
- Session recovery can repair an interrupted atomic save using the newest complete Ash snapshot if the main file is unavailable; valid committed state takes precedence. The damaged primary and backup are preserved until a successful replacement. Ignore stale, partial and unrelated temporary files.
- Downloads can start only from the active unlocked view; existing transfers continue. Explicitly cancel certificate errors and retain default-deny site permissions. Handle password-saving preference errors without silently changing the saved setting.
- Recover main renderer/browser failures without treating auxiliary-process failures as tab crashes. Local extension review accepts UTF-8 BOM manifests and resolves declared localized names, without following linked locale paths. Direct store installation remains unsupported.
- Windows x64 cross-build and automated regression checks; native Windows sleeping, recovery and extension tests remain pending. See [reliability checklist](scripts/WINDOWS-SMOKE.md#reliability-and-security-0119).

## What’s new in 0.1.18

- Pinned bento tiles now discover the site's higher-resolution declared raster icons (including large touch icons) independently of ordinary tab favicons. Theme-specific results are stored in a separate cache and refresh on loaded pinned tiles, without opening their pages.
- Prefer sufficiently large ICO frames, retain sharper artwork, and never stretch a small fallback beyond its available physical pixels. Icon sizes adapt to monitor DPI; normal tab and shortcut icons retain their existing behavior.
- 286 automated checks passed and Windows x64 cross-build. Native Windows presentation still requires validation; see [pinned icon QA](scripts/WINDOWS-SMOKE.md#pinned-tab-favicon-0018).

## What’s new in 0.1.17

- Add shortcut and Add website now use one themed dialog with separate Name and Web address fields; comfortable input padding, visible caret/selection and keyboard focus.
- Dock and folder menu actions open the dialog after closing the menu, avoiding competing focus. Both Shortcut and Bookmark managers use the same form.
- Pasting an entire URL or entering a bare domain works. Validation stays in the dialog, preserves both fields and never creates a shortcut to a search or non-web scheme.
- 272 automated checks and Windows x64 cross-build; native Windows textbox/DPI validation remains pending.

## What’s new in 0.1.16

- One shared session autosave across normal windows: coalesces busy navigation/title events with a two-second maximum delay; identical snapshots skip disk flush and preserve the last good backup. Changes still write atomically, and closing flushes the normal session immediately.
- Background page events coalesce sidebar refreshes while direct user actions remain immediate. Repeated identical titles are ignored; page previews are not captured on every successful navigation with the sidebar closed. Existing background-memory hints and live tab/Space lock retention remain intact.
- Native WebView cleanup now tolerates disposal failures without preventing tab or Space closure. Hidden, locked, stale and closing views cannot summon HTTP authentication prompts; default JavaScript/context dialogs are enabled only for the active unlocked view. Existing navigation, external URI and permission restrictions remain unchanged.
- Download operations release their native event subscriptions on completion, interruption or invalid handles; closing a private window also releases its subscriptions before temporary-profile cleanup. No private metadata is written to the normal session.
- 259 cross-platform tests passed; Windows x64 setup and uninstaller are cross-built. Native Windows installer, browsing, privacy and performance testing remain necessary; see [the stability smoke checklist](scripts/WINDOWS-SMOKE.md#stability-and-performance-0116).

## What’s new in 0.1.15

- Simplified installer and uninstaller: centered Install/Uninstall, Retry, or Done button. The top-right close icon (or Escape) closes the ready, failed, or completed wizard. Closing remains disabled during an active transaction, and the success page keeps the Open Ash checkbox.
- Tab previews now render within a clipped window overlay. They anchor their pointer to the hovered row or pinned tile, reposition near the edges, and shrink when space is tight.
- Sidebar favicons use pixel-aligned rendering and can upgrade low-resolution site artwork to matching higher-resolution variants. The real icon and theme-specific caching remain intact.
- Ash reduces background overhead by asking WebView2 to use a lower memory target for eligible idle background tabs, reusing vector geometry, and avoiding rebuilding hidden sidebar rows. Active pages, media and downloads are not intentionally suspended or reloaded, and the memory saving is best-effort.
- 241 automated checks passed and Windows x64 cross-build succeeded. Native Windows UI and resource measurements remain pending.

## What’s new in 0.1.14

- The floating bar now fills progressively clockwise from a fixed top-center point in the selected tint. The fill grows through WebView2's real navigation milestones, reaches the complete rim only on success, then disappears. Progress before completion is an estimate, not a measured byte percentage. The reduced-motion mode uses stepped fills.
- Stale navigation events cannot reset or complete the current tab's progress. Lock and tab switching conceal the previous tab's indicator without interrupting its load.

- Smaller full setup, about 138 MB rather than 210 MB (roughly 34% smaller). The browser and uninstaller share their byte-identical self-contained runtime; unnecessary Windows SDK assemblies were removed from setup. The installer remains offline-capable with the WebView2 runtime already installed, and previous Ash installations can use the existing in-app updater.
- Uninstall staging verifies its runtime files and cleans the temporary worker, with locked files deferred until reboot. Existing confirmation, transactional upgrade, and profile preservation behavior are unchanged.
- 210 automated checks passed; native Windows UI, clean installation, upgrade and uninstall verification remain pending.

## What’s new in 0.1.13

- Thin tint-colored loading trace animates around the floating toolbar while the selected webpage navigates. It follows the rounded perimeter as the toolbar resizes, works in Light/Dark and Glass, and stops when the actual main-frame navigation completes, fails or is canceled. The reduced-motion alternative is a static tint-colored rim. No fabricated percentage is displayed.
- Redirects, overlapping navigation IDs and switching tabs do not incorrectly clear or display someone else's loading trace.
- 187 automated checks passed; native Windows visual verification remains pending.

## What’s new in 0.1.12

- Installer opens after the Windows admin prompt with **Install** and **Cancel**; installation no longer begins on window load.
- On successful installation, **Open Ash** is checked by default above **Done**. Uncheck to exit without opening. Launch uses the interactive, unelevated Windows Explorer desktop to avoid running a browser with the installer’s administrative identity; if that is unavailable, open from Start instead.
- Retry after a failed installation and explicit uninstaller confirmation remain in place. The matte design and hairline progress bar are unchanged.
- Locking the currently open Space preserves its live WebView instances and page state, instead of reloading on unlock. The entire browser stays hidden and disabled until PIN entry; switching away or closing still disposes those views. Hidden pages may continue running, as this is a UI lock, not an encrypted profile.
- Pinned bento tiles now also support **2×1** and **3×2** (six total sizes).
- 180 automated checks passed; native Windows installation, browser launch, lock-state preservation and upgrade validation still pending.

## What’s new in 0.1.11

- More visible default tint gradient, pointer-local glow and expanding click ripples on Ash chrome controls, consistent subtle corner radii and padded surfaces. Motion follows Windows accessibility settings.
- Pinned tabs form a four-column, four-row bento grid (additional sheets as needed). Right-click to resize to 1×1, 2×2, 1×2 or 2×3. Drag to reorder or move tabs to/from groups; pin, group and ungrouped sections are separated by dividers without redundant headings.
- Drag shortcuts and bookmarks to reorder or drop on folders. The collection managers include hidden/overflow links and folder contents, with persistent ordering.
- Hover tab tiles or rows for anchored, session-only page thumbnails. Unvisited tabs remain unloaded and show a placeholder; previews are cleared on Space change/lock.
- Download dropdown displays the latest five. See all opens a dedicated searchable download history window with progress and cancel; normal metadata persists and private history stays isolated.
- Space lock shows the approved logo at top left and a lock glyph above four PIN cells. The backdrop uses a deliberately obscured low-resolution color capture when locking the current Space; hidden pages are not kept running or loaded on a cold lock screen. Lock form / unlock transition animations respect reduced motion.
- Extension manager loads locally unpacked Chromium extensions with manifest/permission review, enable/disable and remove. Browse Chrome Web Store and Edge Add-ons catalogs; direct store installation is **not supported by WebView2**, and extension APIs may differ from full Chrome/Edge. Private windows do not load extensions. [Microsoft API reference](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2profile.addbrowserextensionasync).
- Native WebView2 Save/Update Password prompt after supported logins remains enabled by default; no credential interception.
- 167 automated checks passed; Windows x64 cross-build. Native Windows interactions, extension execution and sign-in prompts need testing.

## What’s new in 0.1.10

- Subtle default new-tab tint gradient, with exact Dark/Light starting colors and restrained tint at the far corner; custom wallpapers stay unchanged. Appearance preview uses the same gradient.
- Space lock automatically validates as soon as four digits are entered (including a complete paste), with no Unlock button. Wrong PIN handling and cooldown remain; creating/changing a PIN still requires confirmation.
- Anchored menus use their natural content height until actual window/monitor room runs out, rather than a fixed 440-DIP cap. Longer menus scroll only at small sizes.
- New blank tabs use a clean compass outline instead of the square placeholder.
- 133 automated checks passed; Windows x64 cross-publish. Native Windows visual and PIN input verification remain pending.

## What’s new in 0.1.9

- Dark uses exact #202020 base and Light uses exact #f5f5f5 base. Glass is now an independent ON/OFF material switch for both, with matte off. A previously saved Glass theme becomes Dark + Glass automatically.
- Real rounded frosted blur underneath floating browser controls and the Appearance preview: independent WPF backdrop sampling and Gaussian blur, with tinted highlight on top. The underlying visual is not captured to disk; text and controls remain sharp. This is in-app page/wallpaper blur, not system-wide desktop blur. Native Windows visual confirmation remains pending.
- Better favicon updating: use the runtime's actual website favicon on navigation completion and FaviconChanged; for shortcuts, discover site-declared dark/light icons, with a bounded anonymous request to the site's own icon as a fallback. Cache separately by theme, notify existing tiles across normal windows, protect low-contrast artwork with a neutral plate, and use a globe when a site does not provide a usable icon. Private windows keep icons in memory and don't perform anonymous discovery. Sites may supply only one icon.
- Sharp vector artwork based on the approved original logo in title bar, new tab, wallpaper greeting, lock screen, dialogs and setup/uninstall; native multi-size executable icon retained.
- Full-window frosted Space lock wall: no real protected browser pixels or tab details visible behind it. Browser chrome is disabled and hidden, live views released, and the wall shows the original logo, Space name and four masked PIN cells. Switch to a different Space without exposing protected content. All PIN entry and verification dialogs use four separate cells with digit auto-advance, backspace, paste and Enter.
- Removed Close window from the browser menu, and replaced the grouped/ungrouped label with a divider between sections where needed.
- 125 automated checks passed; Windows x64 build and setup package cross-published. Native blur rendering, icon transitions, PIN keyboard behavior and installer upgrade still need Windows validation. The PIN remains a local UI gate, not encryption or separate browsing profile.

## What’s new in 0.1.8

- Browser menu icons, right-side muted version label, New window (Ctrl+N), New private window (Ctrl+Shift+N), History (Ctrl+H), Password saver, Downloads, and Close window.
- Shared Ash dialog design with consistent typography, padding, fixed action footers and scrolling when screen height is limited. Graphical tint color picker with a live preview. Tooltips center on their controls, floating scrollbar thumbs expand when hovered or dragged, and supported WebView2 pages use native Fluent overlay scrollbars.
- More translucent, Mica-inspired Glass toolbar and shortcut dock with restrained edge highlights. This is app-drawn glass over page content, not system-level acrylic blur. New-tab wallpapers have a backdrop-free, color-adaptive Pure flame and text with subtle contrasting shadows.
- Website icons use the actual WebView2 favicon when available; shortcuts may fetch their site's own /favicon.ico and cache the icon locally, without a third-party icon service. A neutral globe is the fallback.
- **Spaces and pins:** Right-click a tab to pin/unpin it or change its auto-start behavior. Only the open unlocked Space initializes its selected and auto-start pinned pages. Switching the Space releases its old WebViews; locking conceals and retains existing views (since 0.1.12). Regular new windows create a separately named Space; the Space menu also opens an existing Space in a new window or focuses its existing window.
- Optional four-digit Space PIN: salt and PBKDF2 verification with an in-session attempt cooldown. Set/change/remove it from the Space menu, or lock immediately. The lock gates the local Space UI only; it is not encryption, an OS security boundary, or a separate browsing profile. Spaces still share normal cookies, shortcuts and saved passwords.
- History records successful normal navigation locally, with search/open and confirmed clear. Locked-Space history is hidden from other Spaces until that Space opens unlocked. Private windows use a separate InPrivate WebView2 environment and temporary storage; their visits, tabs and favicon cache aren't written to the normal session. Downloaded files still remain on disk.
- Password saver uses WebView2's built-in profile password prompt/autofill; Ash does not capture plaintext passwords. Toggle saving or explicitly clear the profile's saved passwords. The underlying runtime manages credentials; a password list/reveal/export UI is not provided. See [Microsoft WebView2 password saving](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2profile.ispasswordautosaveenabled).
- 116 automated checks passed (including PIN verification, cooldown, history filtering, pin persistence and launch eligibility). Windows x64 cross-publish verified; native UI, private browsing/password behavior, and upgrade testing still need Windows confirmation.

## What’s new in 0.1.7

- Sidebar and menus use a thin, trackless scrollbar; tooltips have compact matte styling.
- Workspaces are now called **Spaces** throughout the UI. Existing tabs, groups, space names, colors and icons are preserved.
- Dropdowns clear the floating bar and shortcut shelf, with an anchored pointer, single dividers and small muted uppercase shortcuts aligned right.
- **About Ash Browser** opens a dedicated window in the shape of the update dialog.
- **Change appearance** opens a matching dialog to choose Dark (approved V9 default), Light or Glass, a preset or custom hex tint, and an optional new-tab wallpaper. Glass uses translucent browser chrome over the page rather than desktop transparency. Preview the combination before applying. Wallpapers are imported into the local profile with bounded dimensions; settings persist without changing websites or deleting the original image.
- 98 automated checks; Windows x64 self-contained cross-publish. Native UI and upgrade testing remain pending.

## What’s new in 0.1.6

- Update/installer handoff fix: setup changes its working directory out of the existing installation, even when started by the older updater, and the browser now passes its process ID and releases the WebView2 controls before exit.
- Setup and uninstaller wait for Ash to exit and retry only temporary Windows sharing/lock/access errors. If files stay locked, setup reports the issue and offers Retry; no unrelated process is terminated.
- Preserve prior Windows registration and shortcut if an upgrade cannot replace locked files. User data is untouched.
- 82 automated checks, including temporary sharing violations, bounded retries and non-lock-error behavior. Native Windows upgrade still needs confirmation.

## What’s new in 0.1.5

- Unified matte menus: single inset hairline dividers, consistent 32px rows, no trailing download divider, and a tooltip-style pointer following the actual dropdown icon (including screen-edge repositioning).
- Remove the persistent mouse-click focus ring. Keyboard navigation keeps a quiet neutral accessibility cue.
- Clicking outside the sidebar closes it after the original click, so webpage and toolbar actions are not swallowed.
- Refined V9 grouped header height, indents, counts and color markers. Right-click a group to customize its name, color and icon; use the workspace selector's Customize workspace command (or right-click the workspace card) for the same controls. New groups and workspaces have the picker at creation. The choices persist in the existing local session.
- 76 automated checks, including appearance persistence, default migration and pointer geometry. Native Windows visual and click-away tests remain pending.

## What’s new in 0.1.4

- Custom Ash setup and matching uninstaller: matte background, centered approved Pure mark and name, full-width 3px progress strip, Inter typography.
- Administrator permission, fixed Program Files installation, Start menu shortcut, Windows Installed apps entry. Upgrades stage a verified embedded payload, retain recognized prior installation until the replacement is in place, and keep browsing data outside the application folder. The uninstaller removes only a recognized Ash installation.
- Check for updates in the floating toolbar's three-dot menu. Reads only the official public Ash release catalog on GitHub, selects a newer compatible x64 installer with a published SHA-256 digest, verifies size and digest before installation, and requires the user's explicit Install update click and Windows elevation.
- 69 cross-platform checks; native setup, uninstall, upgrade and visual validation pending.

## What’s new in 0.1.3

- Responsive V9 shortcut dock: the exact 46×42 tiles, 22px spacing, 10px tile corners, 33px side insets and 94px shelf height. An empty dock contains only the add tile, and the width grows with shortcuts up to the original 656px width or the floating toolbar width, whichever is smaller. The last ellipsis tile contains overflow shortcuts and folders, including management actions.
- Unified icon-anchored, rounded matte menus for downloads, extensions, toolbar, workspace, bookmarks, tab actions and shortcuts. Bottom-toolbar menus open above their own icons when space permits. At that release the download panel listed current-session operations and extension management was unavailable (both updated in 0.1.11).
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
- Local session restore: URLs, active workspace/tab, groups, sidebar state, shortcuts and bookmarks. Browser cookies and web data use the WebView2 profile. Spaces organize tabs and **are not isolated browser profiles**. Private windows use separate InPrivate storage.
- Download history with status and cancellation, backed by WebView2 operations; the menu shows the latest five and See all opens the searchable manager.
- HTTP/HTTPS navigation only; web messages/host objects disabled, custom external scheme launches and privileged site permission requests denied. WebView2's normal certificate validation remains in force.

The app uses standard Chromium WebView2 and does not implement a new rendering engine. The extensions control opens the locally unpacked extension manager and official store catalog links; WebView2 does not support direct store installation. Camera/microphone/location and other privileged site permissions are disabled in the preview. Some popup-based sign-ins, media/DRM, and extensions may not work; WebView2 composition has known protected-media limitations. The current implementation does not provide Sync, separate persistent Space profiles, saved-password list/reveal/export or direct Chrome Web Store/Edge Add-ons installation. Normal browsing includes local history and WebView2 password saving; private windows use separate InPrivate storage. Search queries entered in the address bar go to Google; direct URLs go to the requested website. No telemetry or cloud sync is added by Ash itself.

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
python scripts/build_setup.py
```

The build creates the standalone elevated installer and SHA-256 file under `out/release/`. Run the installer on a test Windows machine. The unpackaged browser is also in `out/portable/`. For distribution, include the license and notice files in `third-party/` alongside the published folder. The WebView2 SDK is pinned to 1.0.4443.33. Inter 4.1 is bundled under the SIL Open Font License; see `third-party/Inter-OFL.txt` and [the Inter project](https://github.com/rsms/inter). The .NET runtime in the supplied binary is 10.0.16. The built executable uses the approved flame icon; `design/` contains the V9 design reference images, not real application screenshots. `src/Ash/assets/` contains the selected SVG, PNG and ICO.

Session data is saved under `%LOCALAPPDATA%\AshBrowser\` rather than the executable folder. Removing an extracted app folder does not delete that data. Back up the folder while Ash is closed before future development builds. State writes flush a complete snapshot before atomic replacement. The previous successful session is kept as `session.json.bak`; if the current session is missing or corrupt, Ash attempts recovery from a complete interrupted snapshot or that backup and preserves the unreadable primary separately. Both files may contain browsing URLs, so keep them private. Do not publish the session/profile directory or browser cookies.

## Verification and remaining work

Previous cloud baseline (December 29, 2026): v0.1.20 Windows x64 self-contained cross-publish with .NET SDK 10.0.405 and 320 passing cross-platform console checks; [release](https://github.com/obaidkwork/Ash/releases/tag/v0.1.20) payload and published SHA-256 verified. These do not establish native Windows launch, UI, performance, compatibility, install, upgrade or uninstall success. See `tests/Ash.Core.Tests`, `scripts/WINDOWS-SMOKE.md` and the [pre-beta gate](PRE-BETA.md).

Before calling this a working Windows daily-use browser, complete the smoke checklist in `scripts/WINDOWS-SMOKE.md` on Windows. Then prioritize browser focus/keyboard and navigation correctness, real favicons/shortcut presentation, security/permission UX, performance/restore, downloads and extension compatibility. This repository is the public source baseline. Windows test builds are published as [GitHub prereleases](https://github.com/obaidkwork/Ash/releases); native Windows smoke testing is still pending. Third-party notices and licenses are in `third-party/`. A separate license for Ash’s own code has not been selected.

Microsoft references: [WPF WebView2 composition](https://learn.microsoft.com/en-us/microsoft-edge/webview2/platforms/wpf), [WebView2 composition control](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.wpf.webview2compositioncontrol), [WebView2 SDK package](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4443.33).
