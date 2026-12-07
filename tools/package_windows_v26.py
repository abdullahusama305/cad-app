#!/usr/bin/env python3
"""Package the V26 alignment and drafting increment with verified evidence."""
import hashlib
import json
import re
import shutil
import struct
import zipfile
from pathlib import Path

folder = Path('dist/windows-cad-preview-v26')
logs = Path('outputs/v26-verification')
samples = Path('outputs/dwg-v26')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

build = (logs / 'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.', '0 Warning(s)', '0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.', (logs / 'regression-results.log').read_text())
assert tests and int(tests[1]) >= 467 and tests[2] == '0'
publish = (logs / 'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v26' in publish
assert '<Version>0.26.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
assert sha(folder / 'JoistDetailer.dll') == sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64/JoistDetailer.dll'))
assert sha(folder / 'Samples/alignment-drafting-demo.joist.json') == sha(Path('samples/alignment-drafting-demo.joist.json'))
assert sha(folder / 'Samples/alignment-drafting-demo.joist.json') == sha(samples / 'drafting-before.joist.json')
study = json.loads((folder / 'Samples/alignment-drafting-demo.joist.json').read_text())
assert study['SchemaVersion'] == 13 and study['GridDimensions'][0]['TextOverride'] == 'EQ.'
assert next(l for l in study['Settings']['Layers'] if l['Name'] == 'GRID')['LineType'] == 'JD_GRID'
exe = (folder / 'JoistDetailer.exe').read_bytes()
pe = struct.unpack_from('<I', exe, 0x3c)[0]
assert exe[pe:pe+4] == b'PE\0\0' and struct.unpack_from('<H', exe, pe+4)[0] == 0x8664
assert struct.unpack_from('<I', exe, pe+24+112+4*8+4)[0] == 0
runtime = json.loads((folder / 'JoistDetailer.runtimeconfig.json').read_text())
assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']} == {'Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App'}
assert all((folder / name).exists() for name in ('coreclr.dll', 'hostfxr.dll', 'PresentationFramework.dll'))

independent = json.loads((samples / 'validation/independent-checks.json').read_text())
interactions = json.loads((logs / 'drafting-check.json').read_text())
assert len(independent) == 4 and interactions['status'] == 'passed' and len(interactions['samples']) == 4
assert all(s['ellipses'] == 2 and s['filled_dots'] == 4 for s in interactions['samples'])
target = folder / 'Sample-DWG'
target.mkdir(exist_ok=True)
for result in independent:
    drawing = samples / result['file']
    assert result['reader_status'] == 'SUCCESS 0x0' and result['sha256'] == sha(drawing)
    extra = next(r for r in interactions['samples'] if r['file'] == result['file'])
    assert extra['status'] == 'passed' and extra['sha256'] == sha(drawing)
    shutil.copyfile(drawing, target / drawing.name)
for book in interactions['workbooks']:
    path = samples / book['file']
    assert book['status'] == 'passed' and book['sha256'] == sha(path)
    shutil.copyfile(path, target / path.name)
for variant in ('before', 'aligned'):
    path = samples / ('drafting-' + variant + '.joist.json')
    shutil.copyfile(path, target / path.name)
shutil.copyfile(samples / 'export-reports.json', target / 'export-reports.json')

for name in ('docs', 'research/reviews/2026-10-27', 'research/reviews/v26'):
    shutil.copytree(name, folder / name, dirs_exist_ok=True)
references = folder / 'research/references'
references.mkdir(parents=True, exist_ok=True)
for name in ('sample2-video-manifest.json', 'sample2-reupload-comparison-2026-10-27.json'):
    shutil.copyfile(Path('research/references') / name, references / name)
shutil.copyfile('tools/review_windows.cmd', folder / 'Review-Windows-UI.cmd')
shutil.copyfile('tools/Review-AutoCAD.ps1', folder / 'Review-AutoCAD.ps1')
verification = folder / 'Verification'
verification.mkdir(exist_ok=True)
for name in ('release-build.log', 'regression-results.log', 'windows-publish.log', 'citations.log', 'drafting-check.json', 'independent-dwg-check.log'):
    shutil.copyfile(logs / name, verification / name)
shutil.copyfile(samples / 'validation/independent-checks.json', verification / 'independent-dwg-checks.json')
(folder / 'README-FIRST.txt').write_text('''Joist Detailer V26 (0.26.0) — Windows x64 development build

Extract the entire ZIP. Run JoistDetailer.exe from the extracted folder.
Keep its DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

New in this build:
- Last-selected-reference axis/dimension alignment with ordered Ctrl+Shift picks.
- Edit-label mode moves grid dimension text in two directions without changing
  measurements. Default F2; key assignments remain configurable.
- Line, Rectangle, Ellipse and Reference point (dot) drawing tools.
- Snap, preview, repeat placement, cancel, center/endpoint grips, coordinate editing,
  copy/delete and undo for independent drawing geometry.
- Axis offset to construction line; construction-line context edit/offset/delete.

1. Open ? > Load alignment and drafting study.
2. Ctrl+Shift+click X2, X1 and A1 last. A1 is cyan. Choose Tools > Align >
   Align axes top, then Yes. Ends align, spacing stays unchanged. Undo restores it.
3. Select EQ. then the higher 10-foot dimension last; Align dimensions aligns their
   lines while preserving the EQ. text offset and both 120-inch measurements.
4. Use Edit labels (default F2) to drag EQ. in two directions. Double-click to edit
   exact offsets. Save/reopen and compare DWG/Excel output.
5. Right-click an axis > Offset > check Offset to Construction Line. Enter count
   and spacing, accept, and click a side. Right-click construction lines to manage.
6. Draw rectangles at construction intersections, add lines, ellipses and dots.
   Esc cancels unfinished geometry or exits repeat mode. Drag center/corner grips;
   use Enter for properties, right-click for copy, Delete to remove, Ctrl+Z to undo.
7. Sample-DWG has before/aligned projects, DWGs in both supported formats and Excel
   files. These are synthetic drafting fixtures, not completed engineered projects.

Guide: docs/35-alignment-drafting-tools.md.
Updated backlog: docs/33-sample2-feature-audit.md.
Retained video frames and hashes: research/reviews/v26.
New project schema 13 requires V26; keep older files for older app versions.

Verification: 467 regression checks passed; four DWGs independently read and
checked for native ellipses, filled dots, line work, dimension geometry and text;
two independent workbook checks. Build and publish succeeded.
Windows rendering/input/DPI and AutoCAD acceptance have NOT been run on this Mac.
Review-Windows-UI.cmd adds captures 92-98; Review-AutoCAD.ps1 remains available.
This is an unsigned development package. Exact visual and engineering acceptance
remain pending. Other backlog items, including combined marking, template transfer,
full shared offset choices and engineering-derived bridging/end rules, remain open.
Older docs describe earlier releases and may link evidence outside this ZIP.
''')
files = sorted(p for p in folder.rglob('*') if p.is_file() and p.name != 'package-manifest.json')
manifest = {'version': '0.26.0', 'platform': 'win-x64', 'self_contained': True, 'signed': False,
            'regression_tests_passed': int(tests[1]), 'independent_drafting_dwgs': 4,
            'independent_workbooks': 2, 'windows_ui': 'not run', 'autocad_acceptance': 'not run',
            'files': [{'path': p.relative_to(folder).as_posix(), 'bytes': p.stat().st_size, 'sha256': sha(p)} for p in files]}
(folder / 'package-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
archive = Path('dist/JoistDetailer-Windows-CAD-v26.zip')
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
          'version': '0.26.0', 'regression_tests': int(tests[1]), 'independent_dwgs': 4,
          'independent_workbooks': 2, 'windows_ui': 'not run', 'autocad_acceptance': 'not run'}
Path('dist/v26-package-verification.json').write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps(report, indent=2))
