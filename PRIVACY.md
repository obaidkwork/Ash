# Ash privacy notes

Ash is a Windows developer preview. The Ash application code does not include dedicated analytics, telemetry or cloud sync. The Microsoft WebView2 engine, Windows, websites and extensions may make their own requests or collect data under their own policies.

## Local browsing data

Normal session data, tab URLs, Spaces, history, bookmarks, shortcuts, preferences and download metadata are stored under `%LOCALAPPDATA%\AshBrowser\`. WebView2 manages website storage, cookies and its built-in password-saving profile. Session backups and recovery files may contain browsing URLs. Spaces share the normal browsing profile: the optional four-digit PIN is a local visual/UI lock, not encrypted storage or an OS security boundary. Ash does not capture plaintext passwords.

## Private windows

Private windows use isolated InPrivate WebView2 data directories and omit normal history/session/favicons. Temporary profile cleanup is best effort; files held open by the engine may remain until cleanup at a later startup. Files you download remain on disk. Private mode does not hide activity from websites, networks, Windows or administrators. Uninstall retains normal local browsing data by default. If you explicitly choose the full Ash data removal checkbox, the uninstaller attempts to remove the interactive desktop user’s Ash local profile, including normal and private profile data, preferences, and history. Downloads stored outside the Ash profile and other Windows users’ data are unaffected.

## Network requests

Navigation goes to the requested site; address searches go to Google. Normal favicon discovery may request a site's declared artwork and cache it locally, including higher-resolution pinned icons. Updates use the official Ash GitHub Releases API and assets. getash.app is hosted by Vercel and its page checks GitHub for the current release; the site code contains no advertising or analytics script. These providers and website operators may receive request data under their own policies.

## Extensions and permissions

Locally unpacked Chromium extensions require review before installation. They may independently access pages or communicate with their services, including across normal Spaces. Private windows exclude extensions. Camera, microphone, location and other privileged permission requests are denied in the preview. Direct Chrome Web Store and Edge Add-ons installations are unsupported. Some popup-dependent sign-ins and extension APIs may not work.

Avoid sensitive browsing until native Windows QA is complete. Questions: [support@getash.app](mailto:support@getash.app).
