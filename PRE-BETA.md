# Ash pre-beta release gate

The project owner approved implementing Studio onboarding before native Windows testing, with the outstanding Windows verification, compatibility and security checks to be performed during the public beta. Until a beta is explicitly published, releases remain developer previews. Do not claim native Windows results before testing. Record the build/tag and commit, Windows edition/build/architecture, WebView2 runtime version, display DPI, date, outcome and evidence for native tests. Never use a personal browsing profile or real credentials for security fixtures.

## Released public beta — v0.2.0

[GitHub release](https://github.com/obaidkwork/Ash/releases/tag/v0.2.0) · [getash.app](https://getash.app/). Source commit `93aa384ab5a2931d9f8beeb48d2a054c508e774a`; installer 138,542,700 bytes; SHA-256 `9f308d30c3e47fbc660dc7fcd4c73682a65c21fa1d881c2d6c9cbb0595abae47`. All 446 automated checks passed; installer archive and uninstaller manifests verified. Unsigned pre-release, not a stable build.

Native QA on Obaid-VM, Windows 11 Pro 26H2 x64 build 26300.10251, WebView2 159.0.4402.78, 96 DPI, 1366×768 display: installed v0.1.31→0.2.0 initial candidate upgrade passed; the owner then reported the lower inner/outer arcs did not align. The final build uses an 18-DIP outer radius and 12-DIP inner radius with a 6-DIP inset; maximized geometry is rectangular. All 421 application payload files from the final candidate were independently hash-verified and the exact executable tested in an isolated scratch profile. Native visual checks passed in Light and Dark, sidebar open/closed, maximized/restored, custom wallpaper, appearance dialog and HTTPS navigation. Final installer payload differs from the installed candidate only by the verified rebuild; no new installed-upgrade run was performed. Original session and backup hashes were restored unchanged. Broader systems, DPI, website authentication, extension coverage and security testing remain beta work.

## Public beta signing decision — updated by the project owner

On 2026-12-31, the owner explicitly approved proceeding with an **unsigned public beta after final QA**, with the Microsoft Store release deferred until afterward. This supersedes the initial requirement for publicly trusted signing before beta. The beta must prominently disclose that its EXE, browser payload and uninstaller are unsigned, that the publisher name is metadata only, and that Smart App Control may block installation outright. Do not instruct users to disable or bypass Windows security. Publish SHA-256 checksums and verify the release's asset digest; a checksum verifies the file's integrity, not publisher identity. UAC elevation remains expected when installing under Program Files.

Publicly trusted code signing remains a future distribution objective: sign applicable internal first-party binaries before bundling, sign the final installer afterward, then regenerate checksums and verify trust/timestamps on a clean Windows environment. Obtain approval before purchasing a certificate or beginning identity validation. No local/test certificate may be presented as public trust. See [Microsoft code signing options](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options), [Smart App Control](https://learn.microsoft.com/windows/apps/develop/smart-app-control/overview), and [SmartScreen reputation](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation).

## Distribution roadmap

1. **Priority: public Windows beta.** Finish the existing GitHub/website EXE release track, including the final native QA and explicit unsigned-release disclosures above. The Store package is not a prerequisite for this milestone.
2. **After public beta: Microsoft Store distribution.** Complete the separate MSIX variant, reserve the actual Partner Center product identity, validate packaged HTTP(S) activation, profile isolation, Store-managed updates and uninstall, and run native package testing before a restricted Store test submission. Proceed to public Store distribution only after certification, including confirmation of WebView2 eligibility. The Store package must not install or launch the GitHub EXE updater. Microsoft signs certified Store MSIX packages; this does not sign the independent GitHub installer.

An initial unsigned MSIX QA prototype has been built and package-verified; native installation and Store submission are deferred. No Store publication or production identity has been obtained.

## Studio onboarding (0.1.23) — initial native smoke passed; remaining cases pending

- Clean new profile: all six screens show once. Validate dark and light, independent glass/tint/wallpaper previews, keyboard navigation, screen scaling and resizing, titlebar controls, reduced motion, custom Space validation and optional default-browser Settings.
- Finish applies chosen preferences and adds only unique Spaces with empty tabs. Restart shows the browser, not the wizard. Skip setup leaves current settings intact; closing an unfinished first run leaves it available next launch. An upgrade on an existing profile opens normally.
- Existing normal unlocked profile: open Setup tour from the menu; cancel/skip must preserve settings, finish applies explicit preferences and never replaces an existing Space. Verify theme refresh across windows and no unexpected page reload.
- External HTTP/HTTPS initial launch bypasses onboarding; open a second link during first-run and verify queued link reaches a normal window when setup closes. Windows Settings opens only by explicit click; never change defaults automatically.
- Verify both first-launch branded splash transitions, and that closing setup leaves no orphan splash/window or saved completion marker. Check reduced motion, install-launch foreground, and no permanent always-on-top behavior.
- Verify Windows 11 standard rounded corners and a single border in Dark/Light, restored/maximized/snapped windows, dialogs, DPI scaling and Windows 10 WPF fallback. Confirm no titlebar or web content leaks outside corners and no overlap with the taskbar.
- Onboarding Create Space should match the browser's own popup in both themes, with icon/color/name and inline validation. Verify both theme tiles use only the real new-tab gradient (no decorative shapes) or chosen wallpaper. Toggle Glass repeatedly with the default gradient and custom wallpaper and compare matte vs real frosted controls. Verify the tutorial badges remain attached to their controls after resizing. Initial Windows visuals and basic functionality are verified as recorded below; remaining cases require native testing.

## Previous published preview — v0.1.31 compact dropdown placement

[v0.1.31](https://github.com/obaidkwork/Ash/releases/tag/v0.1.31), source `63777dd5d1b50d598b99fac33b878822e2df53cf`, installer 138,540,142 bytes, SHA-256 `65c39f45209b0eef01c853981a0e1f828d99bd5c3d8931f52435c42108d46192` matches GitHub. 441 automated checks passed (7 new); Windows self-contained build and installer-payload checks passed. Native v0.1.31 compact-dropdown visual retest passed on the exact browser payload (see below); installed upgrade remains separate.

The installed v0.1.30 native UI retest on Obaid-VM (Windows 11 Pro 26H2 x64 build 26300.10251, 1366×768 display, 1366×720 work area, 96 DPI, WebView2 159.0.4402.78) identified an issue with the browser, downloads and extensions anchored menus: at a roughly 723×484 restored window, right edges extended beyond the owning window although the popup remained on the monitor. The candidate intersects the owner and monitor work-area bounds in device-independent coordinates, clamps placement horizontally, limits menu width only when space is insufficient, preserves natural height/responsive scrolling, and repositions when the owner or anchor moves. The notch continues to track the actual anchor; its corners remain clear.

### Native compact onboarding and UI baseline (v0.1.30) — 2026-12-31

- Fresh isolated profile: the Welcome window was shrunk to approximately 807×532. All six screens, footer/back/next controls, tutorial badge attachments and optional default-browser step fit. Keyboard focus cue visible and Tab/Enter reached Get started. Default browser was not changed.
- Dark/Light preview switching, Mint tint, Glass off/on and actual custom wallpaper loaded through the file picker; both theme cards used the real wallpaper with distinct matte/frosted controls. Actual new tab used the custom image with legible logo/text, shadow and matching Glass.
- Create Space dialog matched Dark theme; duplicate Personal name was rejected inline. A unique QA Design Space with Mint color and Design icon was accepted; Work preset selected. The completed session had three Spaces and onboarding version 1.
- Main window was resized to approximately 723×484; navigation bar and shortcut dock fit with sidebar open or closed. Ctrl+B, Ctrl+T, Ctrl+Tab, Ctrl+W, Ctrl+J, Ctrl+H and Escape dismissal worked; keyboard Down/Enter opened the extensions manager. Downloads/history/extension dialogs fit the monitor with accessible footer and search controls.
- Browser, downloads and extensions menus were observed extending beyond the compact owner edge (v0.1.31 candidate addresses this). Native retest required at small and maximized sizes, both themes, owner movement and sidebar layout. Additional DPI, multi-monitor, reduced motion and Windows 10 remain pending.

Original profile restored; all tests used a disposable QA profile. No OS defaults/security changes. This is not a complete accessibility certification.

### Native v0.1.31 compact-dropdown regression — 2026-12-31

Same Obaid-VM Windows/WebView2/display configuration as the v0.1.30 baseline. The released v0.1.31 browser was exercised through its normal executable entry point in a scratch copy, verified byte-for-byte against all 406 browser payload files from the built installer. This is a native browser visual test, not an installed v0.1.30→v0.1.31 upgrade.

| Case | Result |
| --- | --- |
| Restore prior synthetic profile | Pass: normal browser opened without onboarding; custom wallpaper, Glass, Mint tint, three Spaces retained. |
| Compact restored window, ~723×484, Dark Glass | Pass: browser menu right edge stayed ~8 px inside window; notch aligned to three-dot button and gap preserved. Responsive vertical scrolling worked. |
| Compact restored window, Light Glass | Pass: Downloads and Extensions menus fully inside owner with same inset, correct anchor notch and gap above floating bar. No unnecessary scrolling. |
| Sidebar menu, Light Glass | Pass: after Ctrl+B, tab menu opened below anchor with top notch and within the owner. |
| Maximized window | Pass: full browser menu fits naturally, all entries including About v0.1.31 visible without scrollbar. |
| Repeat setup tour / Skip | Pass: Dark selected in repeat appearance step then Skip; existing Light/Glass/Mint, wallpaper and Personal/QA Design/Work stayed unchanged. Each Space retained exactly one tab; onboarding version 1. |

Original user profile restored byte-for-byte, scratch process closed; installed app remains v0.1.30. The 125% DPI and reduced-motion smoke was subsequently completed below. Broader scaling, multi-monitor and Windows 10 fallback remain pending. No OS default/security changes.

### Native installed v0.1.30 → v0.1.31 update — 2026-12-31

- On the same Obaid-VM configuration, the installed v0.1.30 updater selected v0.1.31, displayed its release notes, and let a download be canceled. The dialog closed, no partial file remained after the retried download, and the browser stayed open.
- The retried update was explicitly downloaded; 138,540,142-byte asset SHA-256 matched the published digest. The updater showed Update ready only after verification, and did not start setup until Install update was selected. The owner approved the normal Windows UAC and setup; browser and uninstaller were installed at 0.1.31.0.
- Light/Glass, Mint tint, the existing custom wallpaper, three synthetic Spaces (one tab per Space), and onboarding completion survived. The installed browser opened normally and the live update check returned up to date. HTTP/HTTPS remained Edge, and the original profile was restored with identical primary and backup hashes.
- A visual outer-window corner issue was reported by the owner after this upgrade; public-beta promotion awaits correction and native retest. Existing published v0.1.31 remains a developer preview.

### Native 125% DPI and reduced-motion smoke (v0.1.31) — 2026-12-31

On the same Obaid-VM, temporarily changed Windows Display scale from 100% to 125% (120 DPI, 1366×768 physical resolution; the only other offered standard scale) and Accessibility > Visual effects > Animation effects from On to Off. Used the previously hash-verified v0.1.31 scratch browser payload, a new disposable profile, and the normal executable entry point.

| Case | Observed result |
| --- | --- |
| First-run cancellation | Pass: changed appearance preview, closed unfinished tour; no session/completion marker and no orphan window. Relaunch offered Welcome and reset uncommitted Light choice to Dark. |
| Scaled Studio setup | Pass: all six steps laid out without hidden required actions or clipped footer; Dark/Glass toggled, Work selected, tutorial badges anchored, default-browser choice skipped. Start browsing reached main window and saved onboarding version 1, Dark/Glass and Personal/Work. |
| Create Space | Pass: themed dialog fit; labelled name field had initial selection; blank name disabled Save; Cancel returned to tour. |
| Main window and menu | Pass: resized to ~722×483 logical capture; titlebar, floating bar and dock fit. Long menu inside owner with anchored notch; arrow keys highlighted successive entries and scrolled to About v0.1.31; Enter opened About. Its content scrolled while Done remained visible. |
| Keyboard navigation and WebView2 | Pass: Ctrl+L focused address with neutral outline, Enter loaded an ordinary HTTPS page with correct title and connection description; Ctrl+B showed sidebar with page still visible and repositioned floating bar. |
| Reduced-motion operation | Pass for usable navigation and transitions with Windows Animation effects Off. Source gates splash fade, onboarding step fade, sidebar animation, ripple/hover and progress transitions on `AshVisuals.Motion`; no high-speed animation capture was claimed. |

Closed the test process, restored Windows scale to 100%, animation effects to On, and original profile with identical session hash. Installed app remains v0.1.30; no system default-browser/security changes. Native 150%+ and multiple monitors/Windows 10 were not available in this configuration, and full screen-reader/accessibility certification remains outside this smoke test.

## Previous published preview — v0.1.30 recovery-notice remediation

[v0.1.30](https://github.com/obaidkwork/Ash/releases/tag/v0.1.30), source `3253d76b625b698eb849e99dcd93afd800372450`, Windows x64 setup 138,536,046 bytes, SHA-256 `8c9d36d73177272415f01647e31637f6900644c1ad46512cf7ba15c80c9ea739` matches GitHub's published digest. 434 automated checks passed (6 new); the self-contained cross-build and installer payload verification passed. Native Windows recovery presentation passed as recorded below.

Native v0.1.29 storage recovery passed for valid primary, newer completed orphan and backup, preserving the good backup and archiving corrupt input. Full-browser launch with a corrupt primary started a process but did not expose a visible window in remote automation. The Loaded callback contained a blocking MessageBox. The v0.1.30 candidate removes that startup modal, stores the one-time generic recovery message before autosave clears recovery flags, presents an in-window Ash-styled dismissible banner (including over the locked Space wall), and queues persistence without waiting for PIN unlock. The banner never contains URLs, titles or other profile details, and hides in immersive fullscreen. Private windows cannot receive it.

Native regression required: install/upgrade, healthy startup without notice; corrupt primary with newer complete orphan, corrupt primary with backup, and unreadable primary without valid recovery. Verify browser and banner appear together, no blocked UI, protected Space remains locked without navigation, correct PIN unlock works without dismissing banner, backup/orphan selection and corrupt archive correct, restart no repeated notice. Verify normal and private windows, dismiss action, fullscreen and no regression of locks, tabs or certificates. Storage behavior is unchanged; do not claim native presentation until retested.

### Native upgrade and recovery-notice retest — 2026-12-30

Installed v0.1.30 on Obaid-VM, Windows 11 Pro 26H2 x64 build 26300.10251, WebView2 159.0.4402.78, 96 DPI. Downloaded the official installer to the VM and independently matched its length and SHA-256. Owner completed Windows setup. File version 0.1.30.0; original QA Studio three-tab session and Glass setting preserved. Healthy upgrade startup showed no recovery notice.

| Case | Native observed result |
| --- | --- |
| Corrupt primary with newer complete orphan | **Pass:** browser opens directly to restored locked Space and themed Session recovered notice, with two restored tabs. No local fixture request before unlocking. Recovered primary was saved while still locked, original corrupt bytes archived, good backup hash unchanged, and exact recovered orphan retired. |
| Non-blocking lock and browsing | **Pass:** correct four-digit fictional PIN unlocks without dismissing notice; recovered page and two tabs visible. Fullscreen hides notice and Escape restores it. Private window has no notice; dismissing notice leaves browsing functional, link navigates normally. |
| Restart | **Pass:** closing and restarting recovered profile retained the locked Space, PIN, two tabs and changed active URL; no recovery notice repeated. |
| Corrupt primary with good backup | **Pass:** browser opens directly to normal restored page and two tabs, with correct backup-recovery banner; dismiss works and corrupt primary archived. |
| No valid recovery | **Pass:** usable blank normal browser with explicit Session could not be read notice, damaged file archived. Second normal window does not repeat notice. Dismiss works. |

Three distinct corrupt fixtures were archived byte-for-byte, valid session saved, private-folder count zero, original user's session-file SHA-256 restored exactly, and loopback server stopped. No user browsing data, Windows defaults, or security configuration changed. The v0.1.29 inaccessible startup prompt regression is resolved for those scenarios; this is still a developer preview, not a complete pre-beta or security certification.

### Native uninstaller, reinstall and first-launch retest — 2026-12-30

Ash v0.1.30 Windows x64 verified installer on Obaid-VM (Windows 11 Pro 26H2 build 26300.10251, WebView2 159.0.4402.78, 96 DPI). Original profile moved safely aside and its session-file digest recorded; all removal tests used a disposable locally scoped QA profile. Owner completed elevated setup/uninstall prompts.

| Case | Observed result |
| --- | --- |
| Default uninstall (delete checkbox unchecked) | **Pass:** Program Files Ash installation and Ash-specific uninstall, browser client, URL ProgID and RegisteredApplications entries removed. QA session JSON byte-identical, local sentinel and external download unchanged. Edge registration and HTTP/HTTPS defaults unchanged. |
| Reinstall after preserving data | **Pass:** browser and uninstaller reported 0.1.30.0; restored the active local fixture page, both tabs, one pinned tab, one bookmark, Light theme, Glass, and finished onboarding without rerunning it. Ash registration restored; Edge remained default. |
| Opt-in full-data uninstall | **Pass:** with owner explicitly selecting complete data removal, active disposable AshBrowser profile and Program Files installation removed; Ash registrations again removed. Original backup and external Downloads sentinel digest unchanged; Edge registration/defaults unchanged. |
| Clean reinstall after full removal | **Pass:** first-launch Studio welcome automatically opened. All six screens reached; Light/Glass/Mint preview worked, Light Create Space dialog matched current theme (cancelled), Work preset selected, floating-bar tutorial badges attached, default-browser step skipped without changing defaults. Start browsing opened new-tab page with Light Glass and Mint tint. Saved onboarding version 1, Personal and Work Spaces, and no prior QA Space or sentinel. |
| Restore user's original data | **Pass:** final installed browser/uninstaller are 0.1.30.0, original profile restored with identical session-file hash, QA server stopped and external synthetic sentinel moved into fixture evidence. |

Pending separate edge cases: filesystem links/locked paths and other-user cleanup isolation in native uninstall; code signing and other pre-beta gates. The user-selected Windows default remained Edge throughout. The cleanup tests do not establish behavior for profiles with filesystem links or locked files.

## Previous published preview — v0.1.29 certificate rejection presentation remediation

[v0.1.29](https://github.com/obaidkwork/Ash/releases/tag/v0.1.29), source `5d4ad6987f2c2ccae85ac490e55df2672927c52d`, Windows x64 setup 138,531,950 bytes, SHA-256 `b2fb6601dead457268781804e7f8860b28df987439ac46edbaf629f43cdce117` matches GitHub's published digest.

The native v0.1.28 certificate test below verified that untrusted TLS loads are blocked, but clicking a link left the previous HTTP page visible with a generic error title and direct address entry reverted to a blank tab. Track the exact current main-navigation HTTPS target and correlate the certificate callback (ignoring fragments, which are not sent to the network), or a certificate-specific navigation completion status. On a matching failed completion, show the attempted URL and an explicit certificate-not-trusted screen, hide the stale WebView and preview, and remove any successful HTTPS metadata. Suppress stale callbacks from that failed view and create a fresh view for explicit retry or another address. All certificate errors still cancel without exception.

428 automated checks passed (11 new); the cross-target Windows build does not establish native behavior. On Obaid-VM, repeat both existing-page link and fresh-tab address attempts with the untrusted loopback certificate. Verify the attempted address, explicit error, no stale document, no untrusted document GET, no trust-store change, no history entry for the blocked target, no bypass, retry, successful normal HTTP/HTTPS navigation after rejection, attachment metadata retention and private/locked scope. Test a same-origin subresource error independently if available. Native top-level certificate regression passed as recorded below; this is a developer preview, not beta promotion.

### Native upgrade and certificate rejection retest — 2026-12-30

Obaid-VM, Windows 11 Pro 26H2 x64 build 26300.10251, WebView2 159.0.4402.78. The v0.1.28 in-app updater discovered v0.1.29, displayed its release notes, downloaded 138,531,950 bytes, verified the SHA-256 (independently matched), and launched setup only when Install update was selected. The owner approved Windows elevation and completed setup. The file reports 0.1.29.0; existing QA Studio workspace (three tabs) and Glass setting were preserved.

Tested using a separate synthetic QA profile and loopback-only HTTP/HTTPS fixtures with a date-valid self-signed certificate, never imported into a Windows root store.

- **Pass:** clicking an untrusted HTTPS link from the loaded HTTP fixture displayed the explicit Certificate not trusted screen, retained the full attempted HTTPS address, hid prior page content, and offered retry only (no bypass). The connection indicator was non-secure and bookmarking disabled.
- **Pass:** Try again retained the error, and entering the known HTTP fixture URL restored the document. A direct address entered into a fresh tab retained the exact untrusted URL including query and fragment, displaying the same error.
- **Pass:** entering https://getash.app/ from the rejected tab restored a healthy HTTPS page, title and neutral HTTPS indicator. Cancelling a real GitHub installer download prompted for consent and retained the committed HTTPS page, title, and address.
- **Pass:** fixture logs recorded seven TLS certificate-unknown alerts and **zero HTTPS document requests**. The blocked targets were absent from history; normal HTTP and HTTPS visits were recorded. No trust-store entry was added. Original profile restored with identical session SHA-256; fixture stopped, browser closed.
- See the follow-up below for subresource, private-window and attachment acceptance. Locked-Space scope is tested below; remaining pre-beta cases are pending.

### Native subresource certificate and private-window retest — 2026-12-30

Installed v0.1.29 on Obaid-VM (Windows 11 Pro 26H2 x64, build 26300.10251, WebView2 159.0.4402.78, 96 DPI). Separate synthetic profile and loopback HTTP/HTTPS servers; used a date-valid self-signed certificate absent from Windows trust roots.

| Case | Observed result |
| --- | --- |
| Subresource rejection | Pass: a visible HTTP fixture requested an HTTPS image on the same loopback hostname but a different scheme/port (not same origin). The image onerror fired, the main HTTP document/title/address remained visible and correct, and no whole-page certificate error appeared. Repeated successfully in private recovery. |
| Accepted attachment | Pass: explicit consent identified the synthetic filename and loopback source; acceptance yielded Completed in Downloads with the correct file contents. The original document/title/address remained unchanged. |
| Private certificate handling | Pass: direct untrusted HTTPS with query and fragment retained the exact address, displayed Private · Certificate not trusted and retry only. Try again re-blocked. Navigating to the valid HTTP recovery fixture restored normal content. |
| Isolation and cleanup | Pass: normal window remained on its original document; private recovery URL and rejected target were absent from normal session history. Zero private session directories remained after close. |
| Network evidence | Four TLS certificate-unknown alerts, two onerror callbacks, zero HTTPS requests, and no test certificate in either Windows root store. |

The original browser profile was restored byte-for-byte at the session-file level; the synthetic attachment was moved to fixture evidence, QA browser closed, and the local test server stopped. No binary or trust configuration was changed. Actual same-origin HTTPS subresource behavior and other pre-beta matrix cases remain pending; these are not a security certification.

### Native locked-Space and session recovery retest — 2026-12-30

Installed Ash v0.1.29, Obaid-VM (Windows 11 Pro 26H2 x64 build 26300.10251, WebView2 159.0.4402.78, 96 DPI). Discrete synthetic profile, fictional PIN generated in Ash's own format, and loopback-only untrusted HTTPS/HTTP fixture.

- **Pass:** cold start with a PIN-protected Space containing two restored tabs (selected untrusted HTTPS URL and a dormant HTTP tab) showed only the lock wall. The server logged zero new requests or TLS attempts before unlock, even though a newer complete orphan and older backup existed; the valid primary Space name won.
- **Pass:** deliberately incorrect fictional PIN was denied. Correct four digits auto-unlocked, producing the explicit certificate rejection with its complete attempted query/fragment URL and no bookmark or bypass. Locking again concealed the page and URL from both screenshot and accessibility tree; Ctrl+T and Ctrl+L did not expose browser controls or create tabs. Correct PIN restored the same certificate error. One TLS certificate-unknown alert total; zero HTTPS GETs.
- **Pass:** switching to the ordinary HTTP tab, entering fictional form text, locking and unlocking retained both tabs and exact form text; the server logged only one GET to that document, confirming no reload. Original profile restored with identical session-file SHA-256; test server stopped.
- **Pass (installed storage component only):** invoked the actual installed v0.1.29 Ash.dll StateStore.Load and Save against three new separate synthetic directories. Valid primary won over a newer complete orphan. With a corrupt primary, newer complete orphan was recovered (consumed only after save); with only an older orphan, good backup was recovered. Both corrupt-primary cases preserved the known-good backup digest, archived the exact corrupt primary, and restored both tabs and PIN metadata. All three cases passed.
- **Pending native recovery presentation:** when launching the full browser with a corrupt primary and recoverable newer orphan or good backup, Ash process started but no accessible window appeared in the VM capture; this repeated on relaunch. Source currently displays a blocking MessageBox from the Loaded callback before normal interaction. Cannot distinguish hidden startup prompt/capture limitation from an actual presentation bug without a visible retest. Replace or defer the blocking startup notice and verify the full browser opens and recovers interactively before claiming end-to-end recovery. Storage-layer pass is not a native UI pass.

No installer, original user data, or Windows trust settings changed. This does not certify Space PINs as encryption or establish comprehensive security.

## Previous published preview — v0.1.28 static fullscreen presentation (partial native retest)

[v0.1.28](https://github.com/obaidkwork/Ash/releases/tag/v0.1.28), source `f07e69bf1a9321cef0cf805bbd3446f903734134`, Windows x64 setup 138,526,830 bytes, SHA-256 `6abbcd83a3e70a67577cf056c512a2a660e1e4377f70d93f1718992b922efbfd` verified against GitHub's published digest.

On the v0.1.27 VM the original YouTube fullscreen and attachment navigation cases passed, but the static fullscreen fixture was blank once and showed dark bands on subsequent remote captures. The cause is not independently isolated. Microsoft's [WebView2 WPF CompositionControl documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.wpf.webview2compositioncontrol) describes the control's captured-image presentation. The candidate reduces competing HWND/layout changes: preserve the same WindowChrome instance, resize an already maximized HWND in place using monitor/work-area bounds, defer host changes outside the WebView callback, and perform one guarded WPF presentation invalidation after layout. Ordinary maximize, Escape, site exit, lock and private scope remain unchanged; no reload or per-frame timer.

Native regression: run the new static fullscreen fixture from restored and maximized windows repeatedly, checking the full gold border, distinct left/right color fields and all four corner markers. Compare capture with physical display if artifacts persist; verify Escape and site exit restore exact previous bounds and tab/form state. Repeat YouTube silent video, lock/tab-switch and private-window scope; test minimize/restore, taskbar and secondary monitor. 417 automated checks passed (7 new). Do not claim the graphics glitch is fixed until native verification.

### Native upgrade and fullscreen retest — 2026-12-30

Obaid-VM, Windows 26H2 x64 build 26300.10251, WebView2 159.0.4402.78, DPI 96 (1366 × 768 monitor, 1366 × 720 work area). In-app 0.1.27 → 0.1.28 upgrade downloaded 138,526,830 bytes, verified SHA-256 independently, and completed with owner-approved elevated setup. The executable reports 0.1.28; all three original QA Studio tabs and appearance were retained.

| Case | Observed result |
| --- | --- |
| Static fullscreen fixture | Partial: fullscreen entry from restored and maximized windows reached a 1366 × 768 captured window with Ash chrome hidden and the origin/Escape cue. The remote capture still showed stale-size lower/right bands after the hint disappeared, despite all four labels being present. Escape restored the 1334 × 688 window, and the page's Exit button restored 1366 × 720. The fictional form value remained unchanged. |
| Independent viewport probe | Pass for geometry: local-only resize/fullscreen reporting confirmed `innerWidth/innerHeight`, visual viewport and fullscreen element bounds all equal 1366 × 768 at origin (0,0), DPR 1, from both restored and maximized states. Exit restored respectively 1322 × 646 and 1354 × 678 page viewports. |
| Probe visual presentation | Mixed: the probe repaints after fullscreen and after 1.5 seconds. Both settled captures had a continuous gold border and all four corners; restored entry briefly showed stale-sized pieces before the repaint. A small animated marker then moved smoothly with the complete border visible. This supports a stale-frame/presentation issue rather than incorrect final layout dimensions. Whether the physical display also shows the artifact versus remote window capture is still unverified. |
| YouTube silent archive | Pass from restored window: fullscreen rendered advancing video at monitor size, hid Ash chrome, and Escape restored previous layout. |

All original tabs and sidebar state were restored, Ash closed, and both loopback diagnostic servers stopped. No crash observed. Do not declare static fullscreen rendering fully fixed; next compare physical display and remote capture on the static fixture, or develop a bounded post-resize presentation refresh only if a real display defect is confirmed. Further private/locked/background fullscreen, other displays and DPI remain untested.

### Native protected-tab sleeping regression (v0.1.30) — 2026-12-30

Obaid-VM, Windows 11 Pro x64 build 26300.10251, WebView2 159.0.4402.78, 96 DPI. A scratch-only diagnostic was cross-built with the pinned SDK from published source `3253d76b625b698eb849e99dcd93afd800372450` (v0.1.30); the sleeping/resource logic remained unchanged. The diagnostic added an isolated entry point, assertions and a test-only elapsed-eligibility timestamp injection to exercise the five-minute boundary quickly against actual WebView2 `IsSuspended` state. The earlier v0.1.28 native test below covers real elapsed five-minute timing. This run used only synthetic loopback pages and a separate disposable profile; the installed app and original profile were unchanged.

| Native behavior | Outcome |
| --- | --- |
| Eligible quiet background tab; pinned and selected tabs | Quiet suspended; pinned and selected stayed awake. |
| Active audio and ongoing navigation | Engine reported audio playback; both protected tabs remained awake. |
| Disable/re-enable sleeping | Disabling immediately resumed a suspended quiet tab; re-enabling permitted it to sleep again. |
| Retention and switching | Fictional form value and scroll position (650 px) retained; one quiet-page GET; rapid selection during a pending suspension left the active tab awake, and rapid switching reset grace. |
| Active download | Controlled slow local attachment, explicit diagnostic consent to scratch destination; active download resumed a sleeping page and protected same-Space background tabs. Cancellation released the guard; sleep could resume. |
| Space lock and private window | Locking resumed a previously suspended page and blocked further suspension. Native InPrivate profile remained awake even with the test-only sleep flag enabled. |

**17 passed, 0 failed, 0 skipped.** No source/product changes or new release. Diagnostic exited, fixture server stopped; the installed executable remained v0.1.30 and original session hash was unchanged. The test harness exited immediately after closing the private window; private-folder removal timing is not asserted here (separate native cleanup tests above/below). This does not constitute a RAM/CPU benchmark or a universal website performance claim.

### Native tab-sleeping retest — 2026-12-30

Obaid-VM, Windows 11 Pro x64 build 26300, WebView2 159.0.4402.78. A diagnostic-only scratch copy was cross-built from v0.1.28 source `f07e69bf1a9321cef0cf805bbd3446f903734134` with the original five-minute grace period and sleeping logic unchanged. Only an isolated test entry point and runtime-state logging/assertions were added; the installed application and existing profile remained untouched. Two separate disposable profiles and a loopback-only static fixture ran the enabled and disabled cases concurrently for 315 seconds.

| Case | Observed result |
| --- | --- |
| Enabled, quiet unpinned background tab | Pass: after approximately 300 seconds, `TrySuspendAsync` returned true and `IsSuspended` was true. Immediately before reselecting the tab (315 seconds), `IsSuspended` remained true. |
| Pinned background tab | Pass: `IsSuspended` was false at the same pre-wake checkpoint with sleeping enabled. |
| Sleeping disabled, quiet background tab | Pass: `IsSuspended` was false at the 315-second checkpoint. |
| Resume and document retention | Pass for both quiet tabs: after normal selection, `IsSuspended` was false, the same WebView was retained, fictional input “Ash QA retained”, scrollY 1200 and document timeOrigin were unchanged. The loopback log contained one GET per fixture page and no document reload on selection. |

Both diagnostic cases reported PASS; the scratch app exited and the loopback fixture was stopped. No new release was published. Direct native suspension and resumption are verified for the tested quiet/pinned/disabled cases on this runtime; at the time, audio, navigation, downloading, locked/private Space exclusions, rapid selection and toggling sleep off while suspended remained separate regression cases (now checked in the v0.1.30 diagnostic above).

### Native locked-Space external dispatch and URL validation — 2026-12-30

Obaid-VM, installed v0.1.28 (Windows 11 Pro x64 build 26300; WebView2 159.0.4402.78). Used only an isolated synthetic QA profile with a fictional PIN, and a loopback fixture. Invoked the registered `Ash.exe --open-url` entry point directly; Windows defaults were not changed.

| Case | Observed result |
| --- | --- |
| Cold launch of locked Space | Pass: the original document, sidebar and address were not exposed, and the locked fixture received no request before unlocking. |
| Link while only a locked window exists | Pass: a second, unlocked window/Space opened the intended URL with query and fragment intact. The original window stayed locked. |
| PIN and loaded-page retention | Pass: a wrong fictional PIN was rejected; the fourth correct digit unlocked without Enter. After typing a fictional form value, Lock Space now obscured the page, and unlocking restored the original tab/form value without a reload. |
| Link while another unlocked window exists | Pass: the existing unlocked window gained one tab, preserving query and fragment; the original locked window remained locked. |
| Invalid external command arguments | Pass: data URI, file URI, javascript URI, custom scheme, HTTP URI with fictional userinfo and oversized HTTP URI each produced the HTTP/HTTPS-only rejection dialog; none added a tab or reached the loopback endpoint. |
| External link at cold start with saved active PIN-protected Space | Pass: a new unlocked Space opened the requested URL while the original protected Space and its sole tab were retained in session state. |

The local server recorded exactly one GET to the original document (on unlock), one each for the three external test requests and zero invalid-target requests. All test windows were closed, loopback server stopped, and the original complete browser profile restored with its session.json SHA-256 unchanged from the pre-test baseline. No real credentials used; no new release published. Space locks provide visual privacy, not encryption at rest. These tests do not certify all navigation/permission or security cases.

### Native Drift unpacked extension compatibility — 2026-12-30

Obaid-VM, installed Ash v0.1.28, Windows 11 Pro x64 build 26300, WebView2 159.0.4402.78. Drift v0.2.2 from the owner's public repository, tag source `5f0adbcdc763440ea9a9278bbcca982a1be853bb`, unmodified unpacked extension manifest V3. Used a separate disposable browser profile and a loopback-only two-video page with silent generated canvas streams, no personal data or external media.

| Case | Observed result |
| --- | --- |
| Load unpacked | Pass: normal Ash Extensions manager displayed reviewed version, folder, activeTab/scripting permissions and HTTP/HTTPS content-script access, and showed Drift enabled after installation. |
| Automatic minimized controller | Pass: after reload with video playing, Drift's minimized controller appeared without clicking the Extensions menu. Expand/minimize controls were available. |
| Regular video native PiP | Pass: clicking Open Picture-in-Picture produced a real separate WebView2 PiP window; the fixture reported video 1 as its pictureInPictureElement and logged enterpictureinpicture. Advancing frame numbers and playback time were visible in the browser capture. |
| Generic feed manually switched to Shorts & reels mode | Pass: in-page Next and Previous scrolled between the two visible videos and reported “Video changed.” |
| Auto-advance and transfer while PiP active | Pass: selecting a 15-second interval and opening PiP caused the fixture to log leave-video-1 and enter-video-2 without a second click. The second video continued in PiP, then Drift stopped auto-advance when no subsequent video existed. In-page Previous transferred PiP back to video 1; Close PiP exited the native window and disabled auto-advance. The interval was selected before PiP entry; this was a functional transition check, not an exact timer measurement. |
| Private browsing | Pass: the same first video played in a separate private window without the Drift controller, while the normal window still had it. Zero private session directories remained after closing. |
| Remove extension | Pass: the tested Drift entry disappeared from manager after explicit removal. As expected for injected content, the existing page retained its UI until reload; after reload, video played without Drift. Original extension source files unchanged. |

Native PiP toolbar media-action Previous/Next buttons were not independently operated (separate runtime-window access was unavailable), and site-specific YouTube Shorts/Instagram/TikTok/Facebook adapters/DRM are not covered by the synthetic feed. Direct Chrome Web Store/Edge Add-ons installation and extension action popup APIs remain unsupported. No new binary published. Test windows and fixture server closed; original full profile restored and session.json SHA-256 verified unchanged.

### Native certificate and permission-denial retest — 2026-12-30

Obaid-VM, installed v0.1.28, Windows 11 Pro x64 build 26300, WebView2 159.0.4402.78. A separate synthetic profile and two loopback servers were used. The HTTPS server used a generated self-signed certificate with correct localhost/127.0.0.1 SAN, valid dates and server-auth usage; it was never imported into Windows trust stores. Permission callbacks reported result codes only; no media, location coordinates, real credentials or private data were captured or stored.

| Case | Observed result |
| --- | --- |
| Geolocation | Pass: browser returned error 1 (permission denied), no coordinates. |
| Notifications | Pass: request resolved to `denied`; no notification shown. |
| Camera and microphone | Partial: both requests returned `NotFoundError` on the VM, so no devices were accessed. This does not independently prove Ash's denial handler when a usable device exists; retain as outstanding native coverage. |
| Untrusted HTTPS from an existing HTTP page | Security pass: TLS handshake rejected with certificate-unknown alert, no HTTPS document GET and no exception/continue control. **Presentation defect:** the old HTTP page and address remained visible with title “Page unavailable,” rather than a clear explanation that the attempted certificate was rejected. |
| Untrusted HTTPS typed in a fresh tab | Security pass: the TLS handshake was rejected and no HTTPS document GET occurred. **Presentation defect:** the tab reverted to “New tab,” losing the requested URL and error explanation. |
| History and cleanup | Pass: only the initial HTTP fixture was recorded in history; no untrusted HTTPS entry. Certificate absent from user/machine root stores before and after. Original browser profile restored with identical session.json hash, test windows and server closed. |

The rejection policy prevented both untrusted loads. Improve the native certificate-error UI and attempted-address tracking before promotion; do not offer a bypass or weaken trust validation. A real camera/microphone denial retest requires available test devices or isolated runtime instrumentation. No binary or security settings changed.

## Previous published preview — v0.1.27 download and fullscreen remediation (partial native retest)

[v0.1.27](https://github.com/obaidkwork/Ash/releases/tag/v0.1.27), source `b474ca5a24171ad4901ba4c529350647fdc7c693`, Windows x64 setup 138,524,270 bytes, SHA-256 `c527ff41ab725bbdc20489ce62740676850d930cbdadb78e1a1e25ffcf43424e` verified against GitHub’s published digest.

The native v0.1.26 tests below found two regressions. The candidate tracks the last successful document per live WebView. It restores metadata only for interrupted navigation with the exact same source and no intervening new document or certificate error; genuine failures remain failures. Download consent is unchanged. Fullscreen responds to the actual WebView2 fullscreen state of the foreground selected tab, expands to monitor bounds rather than the normal taskbar work area, hides chrome and shows a brief host origin/Escape cue. It restores prior layout and window state on exit; switching tabs, closing, navigation, lock and renderer failure cannot leave stale fullscreen ownership.

Native regression: reproduce GitHub release asset download and cancel; verify title, current address, connection tooltip, progress reset and no new history entry. Try ordinary network/certificate errors (do not bypass warnings). Test fullscreen in maximized and restored windows using a silent local fixture and public video; verify monitor coverage, no chrome after the host cue, Escape and player-exit restoration, switching/closing tabs, lock and private windows, multiple monitor/taskbar positions and DPI. 410 automated checks passed, including 16 additional policy and metadata regressions. Observed native results follow.

### Native upgrade and regression retest — 2026-12-30

Obaid-VM, Windows 26H2 x64 build 26300.10251, WebView2 159.0.4402.78. The installed v0.1.26 updater offered v0.1.27, downloaded 138,524,270 bytes and displayed the SHA-256 verification. Independent SHA-256 matched the official asset. Explicit Install update followed by the owner-completed elevated setup installed 0.1.27, preserving QA Studio, appearance and all three original tabs; no repeat onboarding.

| Case | Observed result |
| --- | --- |
| Genuine network failure | Pass: when the loopback fixture could not be reached, WebView2 showed ERR_CONNECTION_TIMED_OUT and Ash reported "Page unavailable." Reloading after starting the reachable fixture displayed the original page and title. |
| Local attachment consent and cancellation | Pass: the same-document title, URL including query, tab count and rendered page remained after cancellation. Accepting a second request gave the same result and downloaded the 41-byte test payload. |
| Real GitHub HTTPS attachment | Pass: the v0.1.27 release page retained its title, precise URL and HTTPS connection tooltip through consent and successful download. The 99-byte checksum file matched published SHA-256 `904798ff626589d54f9fa11436f1ff1bde00497469b9b3c7c3ba9637ffcaa92d`. The v0.1.26 title regression did not reproduce. |
| Fullscreen DOM fixture | Partial: Chrome hid, the transient origin/Escape cue appeared, DOM fullscreen was reported and Escape or the page's Exit fullscreen button returned to the respective restored or maximized arrangement. First restored entry was blank behind the cue in remote capture; other entries displayed the page with horizontal dark bands in the lower portion. Physical display versus capture/graphics composition is not independently distinguished. Investigate static-content rendering before beta. |
| YouTube silent archive video | Pass for tested video: from restored window, fullscreen displayed moving video without Ash titlebar or floating bar; hint faded, Escape restored previous layout and playback. From maximized window, paused video showed correctly fullscreen, and player Exit fullscreen restored the maximized window. |

The original QA Studio three tabs and sidebar state were restored, Ash closed and the loopback server stopped (two attachment requests). No crash observed. History entries, certificates, private/locked/background fullscreen, other monitor/taskbar layouts and DPI variants remain to be tested. This is partial native QA, not a public-beta signoff.

## Previous published preview — v0.1.26 non-blocking popup dispatch (core native retest passed)

[v0.1.26](https://github.com/obaidkwork/Ash/releases/tag/v0.1.26), checked source `a60eadf0bf1a8cd539305fd1e86e255635ae2b55`, Windows x64 setup 138,519,150 bytes, SHA-256 `4316af4316ea02a5fb8204576d8665cf11cb0e47e7d7fc61578b2ec9eff8e131` verified against the official published release asset.

The v0.1.25 native upgrade succeeded but both scripted and target-blank popup requests stalled, with no GET to the intended popup. The precise failing runtime operation was not independently instrumented. Remove the native new-window deferral entirely: initialize one never-navigated hidden composition control outside the callback, using the same live window environment/profile. Assign only a ready, same-generation child. A cold user-initiated HTTP(S) request opens an ordinary tab after the callback returns, without claiming opener linkage; a cold blank request is blocked, not emulated. Do not touch a renderer or await UI initialization while the opener is blocked. Clear unused spares on lock, switch, retry or engine failure.

Native test: verify ordinary link and direct scripted popup both load without an unresponsive renderer, then verify opener messaging and tab-scoped close when the spare is ready. Repeat rapid requests while the spare is cold (links still open; blank does not create a ghost), direct blank-then-HTTP after warmup, blocked schemes/background requests, private isolation, user close and lock/switch races. Confirm at most one hidden spare and its resource cost. 394 automated checks; cross-target build does not prove native behavior. Not a beta.

### Native upgrade and popup retest — 2026-12-30

Obaid-VM, Windows x64 build 26300.10251, WebView2 159.0.4402.78, DPI 96. In-app 0.1.25 → 0.1.26 upgrade passed: release, download, independently matched SHA-256, explicit Install update and owner-completed elevated setup. The executable reports 0.1.26; QA Studio and its three tabs and appearance were retained.

| Case | Observed result |
| --- | --- |
| Direct scripted popup | Pass: 3→4 tabs; child loaded local /popup.html with "Opener present." The child's window.close returned to the opener, 4→3 tabs, with "Popup opener message received." |
| Blank then web | Pass: initial about:blank, then HTTP navigation after the fixture's delay; opener present, postMessage received, child-only close; 3→4→3 tabs. |
| Ordinary target-blank link | Pass: child loaded and displayed "No opener." Its close button closed only the child; normal browser remained. |
| Blocked and background requests | Pass: data URI created no new tab. Timer popup after switching to a new tab created no additional tab; fixture showed the timer was triggered and original page remained responsive. |
| Regular tab and window close | Pass: navigating directly to /popup.html in an ordinary tab and invoking window.close left Ash and the tab open. Explicit tab close and titlebar X worked; normal session was saved as valid JSON. |
| Private popup | Pass: separate private window, 1→2→1 tabs, opener present and message received, normal window remained unchanged. User-close private window; zero private folder entries afterwards and the unique private test URL marker was not present in normal session.json. |

Loopback served five successful popup target GETs; no renderer-stop screen or extra unexpected tab observed. The original GitHub, YouTube and empty tabs were restored and the local server stopped. One hidden about:blank accessibility pane was visible alongside the active test page, with no corresponding spare in tab counts. Cold-target fallback and rapid request races, lock/switch races and resource overhead have not been independently instrumented; real-world sign-in and full compatibility remain outstanding; core default-link dispatch and initial public website testing are recorded below. The previously reproduced core popup blocker is resolved on this specific environment, not a production security or compatibility certification.

### Native default-browser and public website checks — 2026-12-30

Obaid-VM, installed v0.1.26, same Windows/WebView2 environment above. Windows Settings initially assigned HTTP and HTTPS to Edge. With owner approval, selected Ash using the official default-app controls only; no direct registry changes.

| Case | Observed result |
| --- | --- |
| External HTTP, Ash closed | Pass: shell-opened a loopback URL in a normal Ash window; query/fragment and the original three QA Studio tabs were retained. |
| External HTTPS, Ash minimized | Pass: same normal window activated; loaded the public page with the query/fragment retained. |
| External HTTP, private-only | Pass: opened a new normal window/Space, not the private window; URL query/fragment retained. |
| Restore previous default | Pass: Windows Settings showed Microsoft Edge for HTTP and HTTPS again. The prior .webp association remained unchanged. |
| Google Search and Wikipedia | Pass: search results, article link, Back/Forward, and scrolling. |
| GitHub public release and download | Partial: release and asset list loaded, download consent appeared, file completed (99-byte SHA256SUMS.txt, independent SHA-256 matched published asset). After the download, the original release page and URL remained visible but Ash's title became "Page unavailable" and the secure connection indicator was no longer shown. Fix download/cancelled navigation state and retest. |
| Gmail | Public sign-in page loaded after redirect; no credentials entered. Authentication itself remains unverified. |
| YouTube | Public silent video played, progressed, paused, and entered/exited the player fullscreen via Escape. Partial: Ash's titlebar and floating bar remained visible during fullscreen; immersive fullscreen needs remediation. |

Original QA Studio tabs restored; temporary test Space left empty, both test windows closed and local fixture server stopped. Locked-Space external dispatch, invalid URLs in native shell, uninstall registration cleanup, real sign-in, protected streaming and broader compatibility remain pending. Do not promote a public beta based solely on these checks.

## Previous published preview — v0.1.25 popup lifecycle remediation (native retest failed)

[v0.1.25](https://github.com/obaidkwork/Ash/releases/tag/v0.1.25), source commit `b013071afe91c18f628243c44908870c1958d9fd`, Windows x64 setup 138,516,590 bytes and SHA-256 `d5021a2f5da5b1df8fb54cedac5a19f18607def1330083d2263f582060656a4a`, verified against the published release asset.

The v0.1.24 native test found lost opener messaging and whole-window closure on a scripted popup. The candidate creates a fresh, never-navigated WebView2 with the exact opener environment/profile, defers the engine's NewWindow request until initialization completes, revalidates ownership and selected/unlocked state after await, and lets WebView2 perform native navigation/opener linkage. The pinned WPF WebView2 SDK 1.0.4443.33 independently closes its containing Window synchronously in its WindowCloseRequested handler; Ash cancels only that SDK-originated Closing callback and dispatches a tab-scoped close for a live popup. Normal user/OS/updater closes remain allowed. Initial exact about:blank is scoped to popup initialization; ordinary address, history and restored-session restrictions remain. Popup/opener sleeping is suppressed while linked.

Native regression required: direct and blank-then-web popup, opener postMessage, popup close returns to opener without closing Ash, ordinary tab/window close, noopener link, user closes/switches opener during async initialization, blocked data URI, background timer popup, locked and private isolation, and upgrade. Use the local fixture only, then separately verify identity providers/media on their supported flows. 381 automated checks passed; Windows x64 cross-build. This is a developer preview, not a blanket claim of OAuth or store compatibility.

### Native upgrade and popup retest — 2026-12-29

Obaid-VM, Windows x64 build 26300.10251, WebView2 159.0.4402.78, DPI 96. The in-app 0.1.24 → 0.1.25 upgrade downloaded and verified the expected SHA-256, waited for explicit Install update, and installed after owner-completed elevated setup. Installed executable reported 0.1.25; QA Studio, GitHub, YouTube and the empty tab were restored.

- **Fail (release blocker):** the local fixture's direct scripted popup stalled with no new tab, then Ash reported "The webpage process stopped." Try again recovered the fixture. Retesting with the ordinary target-blank link also stalled and reproduced the renderer-stop screen.
- The loopback server reported three GETs to the fixture and none to the popup target. The original Ash window remained open with three tabs; closing only the disposable fixture tab and creating an empty tab via the sidebar restored the initial three-tab session.
- Opener/postMessage, scoped window.close, about:blank transition, private and blocked background popup behavior could not be validated. No identity-provider claims. Fix the new-window initialization/lifecycle path and repeat the native fixture before promotion.

## Previous published preview — v0.1.24 window-placement remediation

[v0.1.24](https://github.com/obaidkwork/Ash/releases/tag/v0.1.24) (f419303) is a developer preview with a verified Windows x64 installer (138,512,494 bytes, SHA-256 `a9bc2185653930c4a66ac1de45d56d0156d063c5c5b50e06c439eafa1be6deaf`). Native Windows status for this release: **in-app upgrade and small-display placement regression passed on Obaid-VM**.

Work-area-aware startup sizing and normal-state restoration address the small-display titlebar clipping observed in the v0.1.23 native smoke. Eight added geometry regressions pass (355 total automated checks). Native retest (2026-12-29): v0.1.23 found v0.1.24 in the in-app updater, displayed the new release notes, downloaded the 132.1 MiB installer, verified GitHub SHA-256 and waited for explicit Install update. Ash closed after verified Windows setup launched; elevated setup was completed by the owner. The installed executable reports 0.1.24 and Obaid K. Startup and maximize/restore retained visible titlebar and controls on the 1366×720 usable display, and close/reopen retained QA Studio, its two tabs and glass appearance without rerunning onboarding. Replay Studio, other taskbar positions, multiple monitors and DPI changes remain to be tested. This change does not establish full native compatibility.

## Native compatibility and reliability — v0.1.24, 2026-12-29

Obaid-VM, same native Windows/WebView2 environment as above; installed x64 developer preview 0.1.24. Tests used a disposable QA Studio Space and a loopback-only fixture, not personal credentials.

| Case | Observed result |
| --- | --- |
| Download consent | Pass: foreground download displayed source and explicit consent; cancellation and acceptance worked. Downloads showed one completed harmless file; a delayed request after switching tabs produced no new completed item or prompt. |
| Site permissions | Pass: loopback camera permission request returned denial. |
| New tab and popup | Partial/fail: target-blank link opened a tab. Scripted window.open opened a tab with no opener; its window.close() closed the entire normal Ash window instead of just its own tab. Reopening recovered the session. Popup handling is a release blocker; opener/postMessage and tab-scoped closure need remediation and native retest. |
| Inactive tab retention | Pass for observed retention: enabled five-minute tab sleeping, switched away for over five minutes, returned to unchanged scroll position, fictional form value and permission result; loopback server showed no new GET on return. Actual WebView2 suspension was not independently instrumented; protected-tab exclusions remain unverified. |
| App-process crash recovery | Pass: force-stopped only the identified Ash test process twice (one with private window active). Relaunch restored QA Studio, all four normal tabs and active fixture URL, without onboarding. Unsubmitted form text is not persisted across a process crash. Renderer-specific recovery remains pending. |
| Private isolation and cleanup | Pass: private history URL absent in normal History search, separate downloads empty, password/history/bookmark/extension management unavailable. Private directory count was zero after normal close. In a second private run, one temporary directory existed; after force-stop it remained, then Ash relaunch restored only normal tabs and removed the private directory. No real credentials used. |
| Local unpacked MV3 extension | Pass: reviewed exact folder, storage permission, loopback-only host and content-script sites; installed with owner approval. Content script, service worker messaging and storage passed after reload and normal restart. Disable/re-enable each produced the expected result after reload. Private window showed extension not detected while normal window passed; the fixture was disabled at test end. Removal and Drift-specific behavior remain untested; not a store compatibility pass. |

No new binary was published as part of this QA session. This is partial native evidence, not a beta-readiness or comprehensive security certification.

## Previous published preview (native smoke baseline)

- [v0.1.23](https://github.com/obaidkwork/Ash/releases/tag/v0.1.23) (28a7d1f): accurate onboarding theme previews, anchored tutorial badges, simplified default step and Obaid K. publisher metadata. 347 automated checks passed; Windows x64 setup payload and published SHA-256 `b94f3b2313a078f46fe1262fe9faa8197010c4a83db9c8d9a65b49047cef814d` verified. Native Windows status: **partial smoke passed; restored window placement failed**.

## Native smoke — 2026-12-29

Test environment: Obaid-VM, Windows build 26300.10251 (26H2), x64 installer, WebView2 159.0.4402.78, display DPI 96. Published setup SHA-256 matched before installation; installed executable reported 0.1.23 and company Obaid K. (unsigned). No existing Ash installation or profile was found before setup.

| Case | Result |
| --- | --- |
| Clean install | Pass: manual Install shown, correct Program Files destination, owner completed elevated setup, Ash welcome opened. Foreground launch and splash animation timing not observed end-to-end. |
| Studio walkthrough | Pass: all six screens; dark/light selection; glass changes both theme miniatures; actual gradient without decorative shapes; dark Create Space with name, mint color and design icon; badges 2/3 attached to dock/bar; no redundant Not now; Finish opens browser. |
| Setup persistence | Pass: custom QA Studio Space and glass styling persisted; normal close/relaunch restored active Space and two tabs without repeating onboarding. |
| Windows default registration | Pass: explicit button opened Apps → Default apps → Ash Browser; HTTP and HTTPS still assigned to Edge. No default was changed. External links and uninstall cleanup remain untested. |
| Browsing smoke | Pass: Wikipedia loaded after address entry, GitHub and YouTube public landing pages loaded via shortcut dock, new tab via Ctrl+T, sidebar/Space switch and tab title favicons worked. No sign-in, media playback, popup or extension compatibility claims. |
| Native update check | Pass: v0.1.23 reported up to date in the in-app GitHub dialog. Real upgrade and in-use installer tests are still pending. |
| Window placement | **Fail:** first restored browser window had titlebar outside visible screen area; native system maximize made all controls visible, but restoring reproduced the clipped titlebar. Fix fit-to-work-area/restore bounds before public beta. |

Not tested yet: two splash animations, full accessibility and DPI matrix, actual crash recovery, tab sleeping with preserved form state, update installation, default-link dispatch, private isolation, site permissions, download consent and unpacked extension integration. These are not implied by the smoke test.

## Previous published baseline

- [v0.1.22](https://github.com/obaidkwork/Ash/releases/tag/v0.1.22) (cd81f0f): Studio polish, branded splash, window frame, foreground launch and optional profile cleanup. 347 automated checks passed and the Windows x64 setup payload and published installer SHA-256 `2cceaf8f5da8f8a22411bfd90e76d05c58085103b4b64f834478593a62865362` were verified. Native Windows status: **pending**.

- [v0.1.21](https://github.com/obaidkwork/Ash/releases/tag/v0.1.21) (3d6be30): Studio onboarding, 336 automated checks and verified Windows x64 setup.

- [v0.1.20](https://github.com/obaidkwork/Ash/releases/tag/v0.1.20) (9b549ce) is the published unsigned test preview. 320 cross-platform checks passed and the Windows x64 setup payload and published SHA-256 were verified. Native Windows status: **pending**.
- v0.1.19 is the prior version for upgrade tests. Default-browser registration, URL handoff, WPF/WebView2 execution and native compatibility still require Windows tests; source builds and pure tests are not substitutes.

## Native Windows reliability — pending

- **Native v0.1.30 pass:** default uninstall and reinstall retained profile, bookmarks, pinned tabs and appearance; explicit full removal of disposable profile, clean reinstall and first-run onboarding passed. External Downloads preserved. Correct browser/uninstaller version and explicit Install verified. Older-version upgrade, other-user profile isolation and native locked/linked-directory cases remain pending.
- **Storage-layer pass on installed v0.1.29:** valid primary wins, newer complete orphan and older good backup recover with corrupt input archived; end-to-end recovery notice and browser launch passed on v0.1.30 (see above).
- Use Task Manager on a disposable test VM: stop only Ash's test process or its identifiable renderer. Relaunch, check recovery and Try again. Do not terminate unrelated WebView2/Edge processes.
- **Passed for quiet, pinned and disabled cases on the isolated v0.1.28 diagnostic build:** direct WebView2 suspension after five minutes, resumption with form/scroll/document retained and no reload. Remaining: test audio, navigation, download, lock and private exclusions, rapid selection and toggle off while suspended.
- Live updater: select Check for updates, download, hash verified, explicitly install; test cancellation, checksum rejection with fixture, locked files, and unchanged user profile.

## Website and extension compatibility — partial native verification

| Site or fixture | Native cases |
| --- | --- |
| Google Search and Wikipedia | Search, HTTP/HTTPS navigation, links, back/forward, scroll, tabs |
| GitHub public pages | Deep links, release pages, intentional download |
| YouTube public pages | Video/Shorts playback, audio, full screen/Escape |
| Microsoft public services | Navigation; use disposable test login only if available |
| Local fixture | New tab, popup opener, delayed download, permission denial |
| Local unpacked MV3 fixture | Content script, service worker, storage, enable/disable, restart, removal, exclusion from private |
| Drift unpacked | **Pass on v0.1.28 synthetic feed:** installation, minimized control, native regular PiP, in-page Previous/Next, timed PiP transfer, removal and private exclusion. Native PiP toolbar controls and external site adapters pending. |
| Chrome Web Store and Edge Add-ons | Catalog only; direct installation not supported |

Known limitations: Google or other identity providers may reject embedded browsers. Native v0.1.25 retest stalled and stopped the renderer on both direct scripted popup and ordinary target-blank link. v0.1.26 passed the core loopback popup regression, including opener messaging, child-only close and private window; cold-target races and real identity-provider flows remain unverified. Privileged site permissions are denied. WebView2 does not expose all Chromium extension features, including some browser action UI. Do not infer sign-in, conferencing or store compatibility from successful navigation.

### Local test fixture (no personal data)

From the repository, run `python tests/fixtures/compat/serve.py` to serve the loopback fixture with a real attachment response and navigate Ash to `http://127.0.0.1:8765/`. Install the adjacent unpacked `tests/fixtures/compat/extension` folder through Ash's extension manager. The page reports whether the content script, worker and storage succeed. Disable/remove it and reload; repeat in private mode. Test explicit download acceptance/cancellation, navigational attachment title/connection retention, the fullscreen panel and Escape, and a delayed download after switching tabs. Permission test should report denial. Stop the local server when finished.

## Privacy/security — source review complete, partial native verification

Source review identified automatic foreground downloads without consent, cleanup of temporarily locked private data, and a misleading green HTTPS lock cue. Version 0.1.20 implemented a consent gate, bounded private cleanup retry and neutral connection icon; native download and private-session checks are recorded above. v0.1.28 rejected a local untrusted certificate and location/notification permissions; improve the certificate failure presentation and independently verify camera/microphone denial with available devices. Existing default-deny permissions, certificate cancellation, external scheme restrictions, updater hash verification and profile isolation remain intact. Test all of these natively; verify no automatic file execution, no plaintext secret collection, no private metadata in the normal session, no extension activity in private, and private downloads retained separately. Space PINs are visual locks, not encryption. Installer remains unsigned. The Obaid K. publisher name in Installed Apps and executable metadata does not establish a verified code-signing identity.

## Windows default-browser integration — core native dispatch passed; edge cases pending

- Install with approval and verify Ash Browser appears under Windows Settings → Apps → Default apps. Use Ash's menu to open that page; confirm Ash does not set defaults silently.
- **Passed:** default-browser shell dispatch while closed, running/minimized and private-only on v0.1.26; v0.1.28 directly verified the registered URL entry point while a Space was locked, with and without an existing unlocked window, and at cold start. Windows defaults were restored after the earlier test and not changed during the lock test.
- **Passed on v0.1.28 for tested samples:** oversized URL, file/data/javascript/custom schemes and fictional userinfo all rejected by the native URL entry point. Ash registers HTTP/HTTPS only; local HTML association is not advertised. Other malformed/control-character cases remain covered by automated checks.
- **Native v0.1.30 pass:** both uninstall modes removed Ash-owned registration while Edge's registration and HTTP/HTTPS default remained unchanged; reinstall restored Ash registration. No direct UserChoice edits.

## Documentation and website

- Public beta label and unsigned warning after publication; link the latest verified installer and checksum, system requirements, privacy, security and support.
- Retain real screenshots, approved appearance interactions, third-party notices and truthful limitations. Validate mobile/desktop links and interactive controls after deployment.
- Studio onboarding is implemented before native checks at the project owner’s request. Record native test results during the beta; request approval before promoting a developer preview.
- For tester feedback, use support@getash.app. Include the Ash version, Windows build, WebView2 version, display scale, exact action, expected and observed behavior, and an optional redacted screenshot. Do not send credentials, profile or session files, or screenshots of private tabs.
