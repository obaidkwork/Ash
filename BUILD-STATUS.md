# Ash 0.1.1 — cloud verification

December 28, 2026. Built from the public source with .NET SDK 10.0.405 on Linux. WebView2 SDK 1.0.4443.33 and Windows x64 target are unchanged. Approved design and logo assets are unchanged.

- `dotnet run --project tests/Ash.Core.Tests -c Release`: **40 tests passed**.
- `dotnet publish src/Ash/Ash.csproj -c Release -r win-x64 --self-contained true -o out/portable --no-restore`: successful.
- Session tests cover the previous good backup, missing/damaged primary, malformed entries, duplicate IDs, preserving damaged files, and normalization.
- Browser-process retry and reload wiring compiled; native WPF/WebView2 behavior is not yet verified.

## Next verification

Run `scripts/WINDOWS-SMOKE.md` on Windows 11 using an isolated test profile, including session recovery and repeated process retries. Live webpage rendering, overlay input, keyboard focus, download behavior and native permissions remain unverified. Do not use the unsigned test build for sensitive browsing or treat it as a production release.
