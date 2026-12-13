"""Create a portable distribution from a tested build. Uses only the Python standard library."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
build = root / 'Build'
out = root / 'Release'
exe = build / '大肥鱼.exe'
report = build / 'Build' / 'test-result.txt'
if not report.is_file() or report.stat().st_mtime < exe.stat().st_mtime or \
        report.read_text(encoding='utf-8-sig').strip().splitlines()[-1] != 'PASS':
    raise SystemExit('Run .\\build.ps1 -Test before packaging.')

out.mkdir(exist_ok=True)
bundle = out / 'WhalePet-Windows-x64.zip'
payloads = {
    exe.name: exe.read_bytes(),
    '使用说明.txt': (root / 'docs' / '使用说明.txt').read_text(
        encoding='utf-8-sig').replace('\n', '\r\n').encode('utf-8-sig'),
    '动作预览.mp4': (root / 'docs' / 'WhalePet.mp4').read_bytes(),
}
with ZipFile(bundle, 'w', ZIP_DEFLATED, compresslevel=6) as archive:
    for name, data in payloads.items():
        archive.writestr(name, data)
with ZipFile(bundle) as archive:
    assert set(archive.namelist()) == set(payloads)
    assert all(archive.read(key) == data for key, data in payloads.items())
digest = sha256(bundle.read_bytes()).hexdigest()
(out / 'SHA256SUMS.txt').write_bytes(f'{digest}  {bundle.name}\n'.encode('ascii'))
print(bundle.name, bundle.stat().st_size, digest)
