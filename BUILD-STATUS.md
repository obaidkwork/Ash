# Ash public beta 0.2.0

Unsigned Windows x64 public beta. 446 automated checks passed; native corner alignment verified on the exact application payload. Microsoft Store distribution is deferred. See PRE-BETA.md for validation results and remaining limitations; the release is not stable.

# Ash 0.1.2 — V9 interface and Windows window placement

December 28, 2026. Windows testing of 0.1.1 revealed that the sidebar/chrome differed from V9 and the maximized window overlapped the taskbar. The updated implementation was compared against the reported screenshot and the approved V9 SVG measurements. The original V9 illustrations and Pure icon are unchanged.

- Sidebar: Open tabs header and overflow menu, groups with counts, ungrouped heading, full-width New tab row, workspace selector card and create-workspace card.
- Toolbar: accurate matte dark address field, star inside field, small chevrons, dot menu, address origin/path presentation and true HTTPS navigation indicator (only after success). No fabricated site content or download badge.
- Fonts and icons: embedded official Inter 4.1 static fonts with SIL OFL license; consistent 24-unit glyph coordinate space, thumbnail tiles and shortcut folders.
- Window: native monitor work-area maximization hook and Windows 11 rounded-window preference; retain the actual WPF browser.
- 44 cross-platform core tests passed, including four physical monitor work-area geometry cases. Windows x64 self-contained publish succeeded with .NET SDK 10.0.405 and WebView2 1.0.4443.33. The native WPF layout, actual maximize/restore behavior and WebView2 focus still need Windows verification.

See `scripts/WINDOWS-SMOKE.md` for the specific visual and multi-monitor checks. This is an unsigned developer preview.
