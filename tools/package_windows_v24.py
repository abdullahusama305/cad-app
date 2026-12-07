#!/usr/bin/env python3
"""Package the V24 gridline increment; retain older full-job reports in their original releases."""
import hashlib
import json
import re
import shutil
import struct
import zipfile
from pathlib import Path

folder = Path('dist/windows-cad-preview-v24')
logs = Path('outputs/v24-verification')
samples = Path('outputs/dwg-v24')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

build = (logs / 'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.', '0 Warning(s)', '0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.', (logs / 'regression-results.log').read_text())
assert tests and int(tests[1]) >= 429 and tests[2] == '0'
publish = (logs / 'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v24' in publish
assert '<Version>0.24.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
assert sha(folder / 'JoistDetailer.dll') == sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64/JoistDetailer.dll'))
assert sha(folder / 'Samples/sample2-grid-study.joist.json') == sha(Path('samples/sample2-grid-study.joist.json'))
study = json.loads((folder / 'Samples/sample2-grid-study.joist.json').read_text())
assert next(l for l in study['Settings']['Layers'] if l['Name'] == 'GRID')['LineType'] == 'JD_GRID'
exe = (folder / 'JoistDetailer.exe').read_bytes()
pe = struct.unpack_from('<I', exe, 0x3c)[0]
assert exe[pe:pe+4] == b'PE\0\0' and struct.unpack_from('<H', exe, pe+4)[0] == 0x8664
assert struct.unpack_from('<I', exe, pe+24+112+4*8+4)[0] == 0  # unsigned
runtime = json.loads((folder / 'JoistDetailer.runtimeconfig.json').read_text())
assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']} == {'Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App'}
assert all((folder / name).exists() for name in ('coreclr.dll', 'hostfxr.dll', 'PresentationFramework.dll'))

independent = json.loads((samples / 'validation/independent-checks.json').read_text())
grid = json.loads((logs / 'gridline-check.json').read_text())
assert len(independent) == 4 and grid['status'] == 'passed' and len(grid['samples']) == 4
target = folder / 'Sample-DWG'
target.mkdir(exist_ok=True)
for result in independent:
    drawing = samples / result['file']
    assert result['reader_status'] == 'SUCCESS 0x0' and result['sha256'] == sha(drawing)
    extra = next(r for r in grid['samples'] if r['file'] == result['file'])
    assert extra['status'] == 'passed' and extra['sha256'] == sha(drawing)
    shutil.copyfile(drawing, target / drawing.name)
    project = drawing.with_suffix('.joist.json')
    shutil.copyfile(project, target / project.name)
shutil.copyfile(samples / 'export-reports.json', target / 'export-reports.json')

for name in ('docs', 'research/reviews/2026-10-27'):
    shutil.copytree(name, folder / name, dirs_exist_ok=True)
references = folder / 'research/references'
references.mkdir(parents=True, exist_ok=True)
for name in ('sample2-video-manifest.json', 'sample2-reupload-comparison-2026-10-27.json'):
    shutil.copyfile(Path('research/references') / name, references / name)
shutil.copyfile('tools/review_windows.cmd', folder / 'Review-Windows-UI.cmd')
shutil.copyfile('tools/Review-AutoCAD.ps1', folder / 'Review-AutoCAD.ps1')
verification = folder / 'Verification'
verification.mkdir(exist_ok=True)
for name in ('release-build.log', 'regression-results.log', 'windows-publish.log', 'citations.log', 'gridline-check.json', 'independent-dwg-check.log'):
    shutil.copyfile(logs / name, verification / name)
shutil.copyfile(samples / 'validation/independent-checks.json', verification / 'independent-dwg-checks.json')
(folder / 'README-FIRST.txt').write_text('''Joist Detailer V24 (0.24.0) — Windows x64 development build

Extract the entire ZIP. Run JoistDetailer.exe from the extracted folder.
Keep its DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

This increment changes gridline presentation and inventories the video features.
It does not implement the other new backlog items.

1. Open ? > Load Sample 2 grid study, or open your saved project.
2. For older projects, use Display > Match video gridlines. Undo restores the old type.
3. Optionally use Display > Restore video colors for the existing reference palette.
4. Zoom and select axes: long/short dashes should scale with the drawing, retain
   their spacing when selected, and leave the bubble jogs solid.
5. Export native DWG or inspect the four new examples in Sample-DWG.
   The 1:48 study can clip its sheet and is deliberately marked as a draft.

The detailed 47-feature inventory is docs/33-sample2-feature-audit.md.
Targeted source frames and their hashes are under research/reviews/2026-10-27.
The uploaded ZIP contains the same 31 recordings as the earlier sample set.

Verification: 429 regression checks; independent reading and grid-pattern checks
for four new DWGs. Windows rendering/input/DPI and AutoCAD acceptance have NOT
been run on the Mac build host. Exact original dash phase remains unverified.
Review-Windows-UI.cmd and Review-AutoCAD.ps1 remain available for target testing.
This is an unsigned development package; source/engineering acceptance is pending.
Older docs describe their original releases and may link evidence outside this ZIP.
''')

files = sorted(p for p in folder.rglob('*') if p.is_file() and p.name != 'package-manifest.json')
manifest = {'version': '0.24.0', 'platform': 'win-x64', 'self_contained': True, 'signed': False,
            'regression_tests_passed': int(tests[1]), 'independent_grid_dwgs': 4,
            'windows_ui': 'not run', 'autocad_acceptance': 'not run',
            'files': [{'path': p.relative_to(folder).as_posix(), 'bytes': p.stat().st_size, 'sha256': sha(p)} for p in files]}
(folder / 'package-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
archive = Path('dist/JoistDetailer-Windows-CAD-v24.zip')
with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED) as z:
    for file in sorted(folder.rglob('*')):
        if file.is_file(): z.write(file, file.relative_to(folder))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    assert len(z.namelist()) == len(manifest['files']) + 1
    for file in manifest['files']:
        assert hashlib.sha256(z.read(file['path'])).hexdigest() == file['sha256']
report = {'status': 'passed', 'zip': str(archive), 'bytes': archive.stat().st_size, 'sha256': sha(archive),
          'exe_sha256': sha(folder / 'JoistDetailer.exe'), 'files': len(files) + 1,
          'version': '0.24.0', 'regression_tests': int(tests[1]), 'independent_dwgs': 4,
          'windows_ui': 'not run', 'autocad_acceptance': 'not run'}
Path('dist/v24-package-verification.json').write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps(report, indent=2))
