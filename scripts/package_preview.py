from pathlib import Path
import zipfile, hashlib, shutil, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]; dist=root/'out/dist'; portable=root/'out/portable';dist.mkdir(parents=True,exist_ok=True)
assert (portable/'Ash.exe').exists(), 'Publish Ash for win-x64 first'
shutil.copy2(root/'README.md',portable/'README.md');shutil.copytree(root/'third-party',portable/'third-party',dirs_exist_ok=True)
version=ET.parse(root/'src/Ash/Ash.csproj').findtext('.//Version')
assert version, 'Project version must be set'
bundles=[(f'Ash-{version}-Windows-x64-Preview.zip',portable),(f'Ash-{version}-Source.zip',root)]
for filename, base in bundles:
    zpath=dist/filename
    with zipfile.ZipFile(zpath,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for p in sorted(base.rglob('*')):
            if not p.is_file():continue
            rel=p.relative_to(base)
            if base==root and any(x in ('out','bin','obj','.git','.vs','__pycache__') for x in rel.parts):continue
            if base!=root and p.suffix in ('.pdb','.xml'):continue
            z.write(p,Path('Ash' if base!=root else 'Ash-Source')/rel)
    with zipfile.ZipFile(zpath) as z:
        assert z.testzip() is None
        if base!=root:
            assert z.read('Ash/Ash.exe')[:2]==b'MZ' and 'Ash/WebView2Loader.dll' in z.namelist() and 'Ash/Ash.dll' in z.namelist()
            assert hashlib.sha256(z.read('Ash/Ash.dll')).hexdigest()==hashlib.sha256((portable/'Ash.dll').read_bytes()).hexdigest()
        else:
            assert 'Ash-Source/src/Ash/MainWindow.cs' in z.namelist()
    print(filename, zpath.stat().st_size,hashlib.sha256(zpath.read_bytes()).hexdigest())
(dist/'SHA256SUMS.txt').write_text(''.join(f'{hashlib.sha256((dist/f).read_bytes()).hexdigest()}  {f}\n' for f,_ in bundles))
