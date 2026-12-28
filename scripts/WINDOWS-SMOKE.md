# Windows smoke checklist

Use a Windows 11 x64 test computer, current Edge WebView2 Evergreen Runtime, an ordinary non-administrator account and an isolated test user if possible. Record OS / WebView2 version and screenshots for each state. Do not sign into personal or business accounts during preview testing.

- Launch extracted Ash.exe, check minimum size, normal/maximize/restore/minimize/close, DPI 100%/125%/150%. Verify no missing runtime loader issue and taskbar icon is Pure.
- New tab: check exact matte design, centered greeting, shortcut dock behind floating toolbar. Resize; controls should remain usable. The toolbar must stay above actual webpage and receive mouse/keyboard input.
- Type https://example.org and Enter; verify actual page loads, title and full URL appear. Try a search, another page, back/forward/reload, address edit during redirects; verify invalid schemes are blocked and HTTP status is not misrepresented as secure.
- Open sidebar and verify page actually resizes, floating toolbar recenters within page, tabs are not overlapped; close sidebar and repeat. Check active tab count, add/close tabs and right-click group, collapse and ungroup. Switch among three live tabs. Close a tab while engine initialization/navigation is in progress.
- Create a workspace, add tabs and a group, switch between workspace selectors. Exit and open again. Verify prior active workspace/tab, grouped tabs and sidebar preference persist. Test an unavailable network and retry.
- In an isolated test session only: save two distinct session states, close Ash, deliberately corrupt the test session.json, and relaunch. Check recovery notice and previous good state. Confirm the corrupted primary is archived and the backup retained. Do not alter a real user profile.
- Exercise webpage process failure recovery and repeated retry/reload clicks; verify the active tab recovers without damaging other tabs.
- Add bookmark and shortcut, create folder and move a shortcut into it, open a folder member; switch to webpage to ensure shortcut dock disappears. Verify persistence after restart.
- Test Ctrl+L/T/W/Tab/B/R and Alt+Left/Right both from native chrome and when the web view is focused. Test title clipping, accessibility/tab order, keyboard input on webpage, site hover status, download UI (safe plain text file only).
- Test a user-initiated new-tab link, unsolicited popup, permission request, external scheme, invalid TLS page. Verify no automatic external app launch or permission grant and no TLS bypass. Verify no exposed host objects or native message bridge.
- Known limitations: no extensions, no privileged permissions, no isolated workspace profiles, no Chrome Web Store or production sign-in compatibility guarantee, no updater, no installer. Do not enable sensitive browsing until security/functional QA is complete.
