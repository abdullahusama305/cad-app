#!/usr/bin/env python3
"""Package the V25 grid-table/keymap/custom-dimension increment with verified evidence."""
import hashlib
import json
import re
import shutil
import struct
import zipfile
from pathlib import Path

folder = Path('dist/windows-cad-preview-v25')
logs = Path('outputs/v25-verification')
samples = Path('outputs/dwg-v25')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

build = (logs / 'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.', '0 Warning(s)', '0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.', (logs / 'regression-results.log').read_text())
assert tests and int(tests[1]) >= 446 and tests[2] == '0'
publish = (logs / 'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v25' in publish
assert '<Version>0.25.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
assert sha(folder / 'JoistDetailer.dll') == sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64/JoistDetailer.dll'))
assert sha(folder / 'Samples/interaction-workflow-demo.joist.json') == sha(Path('samples/interaction-workflow-demo.joist.json'))
assert sha(folder / 'Samples/interaction-workflow-demo.joist.json') == sha(samples / 'interaction-custom.joist.json')
study = json.loads((folder / 'Samples/interaction-workflow-demo.joist.json').read_text())
assert study['SchemaVersion'] == 12 and study['GridDimensions'][0]['TextOverride'] == '450'
assert next(l for l in study['Settings']['Layers'] if l['Name'] == 'GRID')['LineType'] == 'JD_GRID'
exe = (folder / 'JoistDetailer.exe').read_bytes()
pe = struct.unpack_from('<I', exe, 0x3c)[0]
assert exe[pe:pe+4] == b'PE\0\0' and struct.unpack_from('<H', exe, pe+4)[0] == 0x8664
assert struct.unpack_from('<I', exe, pe+24+112+4*8+4)[0] == 0
runtime = json.loads((folder / 'JoistDetailer.runtimeconfig.json').read_text())
assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']} == {'Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App'}
assert all((folder / name).exists() for name in ('coreclr.dll', 'hostfxr.dll', 'PresentationFramework.dll'))

independent = json.loads((samples / 'validation/independent-checks.json').read_text())
interactions = json.loads((logs / 'interaction-check.json').read_text())
assert len(independent) == 4 and interactions['status'] == 'passed' and len(interactions['samples']) == 4
assert interactions['dimension_geometry_unchanged_after_clearing']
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
for variant in ('custom', 'measured'):
    path = samples / ('interaction-' + variant + '.joist.json')
    shutil.copyfile(path, target / path.name)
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
for name in ('release-build.log', 'regression-results.log', 'windows-publish.log', 'citations.log', 'interaction-check.json', 'independent-dwg-check.log'):
    shutil.copyfile(logs / name, verification / name)
shutil.copyfile(samples / 'validation/independent-checks.json', verification / 'independent-dwg-checks.json')
(folder / 'README-FIRST.txt').write_text('''Joist Detailer V25 (0.25.0) — Windows x64 development build

Extract the entire ZIP. Run JoistDetailer.exe from the extracted folder.
Keep its DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

This increment adds grid-table spacing/length editing, Keep Spacing / Keep Running,
reference-based additions, Ctrl+D axis duplication, saved function-key assignments,
and custom grid/point dimension text in the drawing, native DWG and Excel.
The V24 long/short gridline style is retained.

1. Open ? > Load grid and dimension interaction study.
2. Double-click an axis. Under Keep Running, change X1 from 10 feet to 11 feet:
   X2 stays at 20 feet. Apply, close, then Undo.
3. Repeat under Keep Spacing: X2 moves to 21 feet. Apply, close, then Undo.
4. Ctrl+D duplicates the selected row. Reference / Spacing / Name / Add creates
   an axis at an explicit offset. Apply is one undoable transaction.
5. Preferences > User > Function keys assigns/clears keys and restores defaults.
   Accept, restart, and test with the drawing focused. Editors retain their keys.
6. Double-click the grid label 450. Its measured distance remains 112 inches.
   Change the custom text or clear it to restore the measurement.
   The point dimension labeled EQ. measures 500 inches; edit its detail dialog.
7. Export DWG and Excel. Sample-DWG has custom/cleared drawings in both supported
   DWG versions, two source projects, two workbooks and export reports.

Full test steps and choices: docs/34-grid-dimension-interactions.md.
Remaining work: docs/33-sample2-feature-audit.md. Other inventoried interactions,
combined marking, template transfer and engineering-derived rules remain open.
This sample contains drafting fixtures, not a completed engineered project.
New project schema 12 needs V25; retain older files for use with older app builds.

Verification: 446 regression checks passed; four new DWGs independently read and
checked for literal labels and unchanged measured geometry; two workbook checks.
Windows rendering/input/DPI and AutoCAD acceptance have NOT been run on the Mac
build host. Review-Windows-UI.cmd includes new sample/dialog captures 88-91.
Review-AutoCAD.ps1 remains available for target testing.
This is an unsigned development package; source/engineering acceptance is pending.
Older docs describe their original releases and may link evidence outside this ZIP.
''')
files = sorted(p for p in folder.rglob('*') if p.is_file() and p.name != 'package-manifest.json')
manifest = {'version': '0.25.0', 'platform': 'win-x64', 'self_contained': True, 'signed': False,
            'regression_tests_passed': int(tests[1]), 'independent_interaction_dwgs': 4,
            'independent_workbooks': 2, 'windows_ui': 'not run', 'autocad_acceptance': 'not run',
            'files': [{'path': p.relative_to(folder).as_posix(), 'bytes': p.stat().st_size, 'sha256': sha(p)} for p in files]}
(folder / 'package-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
archive = Path('dist/JoistDetailer-Windows-CAD-v25.zip')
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
          'version': '0.25.0', 'regression_tests': int(tests[1]), 'independent_dwgs': 4,
          'independent_workbooks': 2, 'windows_ui': 'not run', 'autocad_acceptance': 'not run'}
Path('dist/v25-package-verification.json').write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps(report, indent=2))
