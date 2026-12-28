# Last verified build: Ash 0.1.0

Date: 28 December 2026. Baseline source recompiled successfully on Linux using the pinned Microsoft .NET SDK 10.0.405; all 18 core checks passed. The native source and approved assets are unchanged. Native Windows testing remains outstanding.

- .NET SDK: 10.0.405. Target: `net10.0-windows10.0.19041.0`; RID: `win-x64`. NuGet: `Microsoft.Web.WebView2` 1.0.4443.33.
- Cloud build and publish: `dotnet publish src/Ash/Ash.csproj -c Release -r win-x64 --self-contained true -o out/portable` succeeded with no reported warnings or errors. The self-contained binary used .NET runtime 10.0.16.
- Cloud test package: `Ash-0.1.0-Windows-x64-Preview.zip`, 69,951,832 bytes, SHA-256 `c84922f5d1d49971c12b6481864187727067e84b3d4931d8192a85d643cefb00`. ZIP integrity and required executable/DLL checks passed, and `Ash.exe` is a Windows PE32+ GUI x64 executable. The package is reserved for native smoke testing; no public binary release yet.
- Automated core test command: `dotnet run --project tests/Ash.Core.Tests -c Release`.

## Last recorded test output

```
PASS bare domain
PASS HTTPS URL
PASS local web URL
PASS search encoding
PASS JavaScript scheme blocked
PASS File URL blocked
PASS Data URL blocked
PASS Credentials in URL blocked
PASS control characters blocked
PASS custom scheme blocked
PASS blank input
PASS new session
PASS workspace and sidebar restored
PASS tab, group and collapse restored
PASS shortcuts, folders and bookmarks restored
PASS invalid session values normalized
PASS corrupt session handled
PASS corrupt original preserved
18 tests passed.
```

## Not verified

Native Windows app launch, actual webpage paint and overlay ordering, keyboard focus from web content, DPI scaling/window snap, external navigations and actual downloads, login flows, protected media, resource usage with large tab sets, accessibility, and security/permission behavior in the real runtime. Treat the binary as an unsigned developer preview, not production-ready. Test with public non-sensitive websites and the checklist in `scripts/WINDOWS-SMOKE.md` before using for work accounts or sensitive browsing.
