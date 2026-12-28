# Last verified build: Ash 0.1.0

Date: 28 December 2026. Baseline source recompiled successfully on Linux using the pinned Microsoft .NET SDK 10.0.405; all 18 core checks passed. The native source and approved assets are unchanged. Native Windows testing remains outstanding.

- .NET SDK: 10.0.405. Target: `net10.0-windows10.0.19041.0`; RID: `win-x64`. NuGet: `Microsoft.Web.WebView2` 1.0.4443.33.
- Last build: `dotnet build src/Ash/Ash.csproj -c Release -r win-x64 --no-restore` succeeded, 0 warnings and 0 errors.
- Last publish: `dotnet publish src/Ash/Ash.csproj -c Release -r win-x64 --self-contained true -o out/portable --no-restore` succeeded. The self-contained binary used .NET runtime 10.0.16.
- Package: `Ash-0.1.0-Windows-x64-Preview.zip`, 69,951,613 bytes, SHA-256 `ba35179b886f89ddb1fd09b49d21555a439ad4dddce61e1a93d557cb2e0d3098`. The archive passed ZIP integrity checks and contained `Ash.exe` (PE32+ GUI x64), `Ash.dll`, WebView2 managed and native loader files. This binary is not included in the compact source transfer; rebuild it from the included source or download the original preview separately from the original account.
- Original source archive: `Ash-0.1.0-Source.zip`, 882,766 bytes, SHA-256 `3a7840e3587eeffc31ceb51f3fa96686cc60d4f6162c0ea6c26e38c525795a1b`.
- Automated core test command: `dotnet run --project tests/Ash.Core.Tests`.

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
