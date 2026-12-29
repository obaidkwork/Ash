"""Build both elevated Ash setup executables with a portable browser payload.

Run with the pinned .NET SDK on Windows or with cross-targeting enabled.
The resulting setup requires native Windows smoke testing before production.
"""
import filecmp, hashlib, pathlib, shutil, subprocess, zipfile, xml.etree.ElementTree as ET
root=pathlib.Path(__file__).resolve().parents[1]
out=root/'out'
portable=out/'portable'; uninstaller=out/'uninstaller'; setup=out/'setup'; dist=out/'release'
# Avoid accidentally shipping a stale standalone uninstaller or a runtime
# file left behind by a previous publish.
for p in (portable,uninstaller,setup):
    if p.exists(): shutil.rmtree(p)
    p.mkdir(parents=True)
dist.mkdir(parents=True,exist_ok=True)
version=ET.parse(root/'src/Ash/Ash.csproj').findtext('.//Version')
assert version==ET.parse(root/'src/Ash.Setup/Ash.Setup.csproj').findtext('.//Version')
def publish(project, folder, *extra):
    subprocess.run(['dotnet','publish',str(root/project),'-c','Release','-r','win-x64','--self-contained','true','-o',str(folder),*extra], check=True)
publish('src/Ash/Ash.csproj',portable)
publish('src/Ash.Setup/Ash.Setup.csproj',uninstaller,'-p:SetupMode=Uninstall')
# Both applications target the same pinned self-contained runtime. Collapse
# duplicate runtime files, but fail instead of silently mixing different ones.
worker_entries=[]
for source in sorted(uninstaller.rglob('*')):
    if not source.is_file() or source.suffix in ('.pdb','.xml'): continue
    relative=source.relative_to(uninstaller)
    target=portable/relative
    if target.exists():
        if not filecmp.cmp(source,target,shallow=False):
            raise RuntimeError(f'Browser and uninstaller published incompatible shared file: {relative}')
    else:
        target.parent.mkdir(parents=True,exist_ok=True)
        shutil.copy2(source,target)
    with target.open('rb') as f:
        worker_entries.append((hashlib.file_digest(f,'sha256').hexdigest(),relative.as_posix()))
worker_manifest='Ash-Uninstall.files'
worker_names={name for _,name in worker_entries}
assert {'Ash-Uninstall.exe','Ash-Uninstall.dll','Ash-Uninstall.deps.json','Ash-Uninstall.runtimeconfig.json',
        'hostfxr.dll','hostpolicy.dll','coreclr.dll','PresentationFramework.dll'} <= worker_names
(portable/worker_manifest).write_text(''.join(f'{digest}  {name}\n' for digest,name in worker_entries),encoding='utf-8')
for name in ('README.md','PRIVACY.md','SECURITY.md','PRE-BETA.md'):
    shutil.copy2(root/name,portable/name)
shutil.copytree(root/'third-party',portable/'third-party',dirs_exist_ok=True)
payload=out/'Ash.InstallPayload.zip'
with zipfile.ZipFile(payload,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(portable.rglob('*')):
        if p.is_file() and p.suffix not in ('.pdb','.xml'):
            z.write(p,p.relative_to(portable).as_posix())
with zipfile.ZipFile(payload) as z:
    assert z.testzip() is None
    for name in ('Ash.exe','Ash.dll','Ash-Uninstall.exe','Ash-Uninstall.dll','Ash-Uninstall.deps.json','Ash-Uninstall.runtimeconfig.json','WebView2Loader.dll',worker_manifest):
        assert name in z.namelist()
    assert z.read('Ash.exe')[:2]==b'MZ' and z.read('Ash-Uninstall.exe')[:2]==b'MZ'
    # Verify the packaged worker list against the actual extracted bytes.
    assert set(z.namelist())>=worker_names
    for expected,name in worker_entries:
        with z.open(name) as f:
            assert hashlib.file_digest(f,'sha256').hexdigest()==expected,name
publish('src/Ash.Setup/Ash.Setup.csproj',setup,'-p:SetupMode=Install',f'-p:PayloadPath={payload}')
target=dist/f'Ash-{version}-Windows-x64-Setup.exe'
shutil.copy2(setup/'Ash-Setup.exe',target)
assert target.read_bytes()[:2]==b'MZ'
digest=hashlib.file_digest(target.open('rb'),'sha256').hexdigest()
(dist/'SHA256SUMS.txt').write_text(f'{digest}  {target.name}\n')
print(target.name, target.stat().st_size, digest)
