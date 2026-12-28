"""Build both elevated Ash setup executables with a portable browser payload.

Run with the pinned .NET SDK on Windows or with cross-targeting enabled.
The resulting setup requires native Windows smoke testing before production.
"""
import hashlib, pathlib, shutil, subprocess, zipfile, xml.etree.ElementTree as ET
root=pathlib.Path(__file__).resolve().parents[1]
out=root/'out'
portable=out/'portable'; uninstaller=out/'uninstaller'; setup=out/'setup'; dist=out/'release'
for p in (portable,uninstaller,setup,dist):
    p.mkdir(parents=True,exist_ok=True)
version=ET.parse(root/'src/Ash/Ash.csproj').findtext('.//Version')
assert version==ET.parse(root/'src/Ash.Setup/Ash.Setup.csproj').findtext('.//Version')
def publish(project, folder, *extra):
    subprocess.run(['dotnet','publish',str(root/project),'-c','Release','-r','win-x64','--self-contained','true','-o',str(folder),*extra], check=True)
publish('src/Ash/Ash.csproj',portable)
publish('src/Ash.Setup/Ash.Setup.csproj',uninstaller,'-p:SetupMode=Uninstall')
shutil.copy2(uninstaller/'Ash-Uninstall.exe',portable/'Ash-Uninstall.exe')
shutil.copy2(root/'README.md',portable/'README.md')
shutil.copytree(root/'third-party',portable/'third-party',dirs_exist_ok=True)
payload=out/'Ash.InstallPayload.zip'
with zipfile.ZipFile(payload,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(portable.rglob('*')):
        if p.is_file() and p.suffix not in ('.pdb','.xml'):
            z.write(p,p.relative_to(portable).as_posix())
with zipfile.ZipFile(payload) as z:
    assert z.testzip() is None
    for name in ('Ash.exe','Ash.dll','Ash-Uninstall.exe','WebView2Loader.dll'):
        assert name in z.namelist()
    assert z.read('Ash.exe')[:2]==b'MZ' and z.read('Ash-Uninstall.exe')[:2]==b'MZ'
publish('src/Ash.Setup/Ash.Setup.csproj',setup,'-p:SetupMode=Install',f'-p:PayloadPath={payload}')
target=dist/f'Ash-{version}-Windows-x64-Setup.exe'
shutil.copy2(setup/'Ash-Setup.exe',target)
assert target.read_bytes()[:2]==b'MZ'
digest=hashlib.file_digest(target.open('rb'),'sha256').hexdigest()
(dist/'SHA256SUMS.txt').write_text(f'{digest}  {target.name}\n')
print(target.name, target.stat().st_size, digest)
