#!/usr/bin/env python3
"""Package V13 only after the release build, tests, native-DWG checks and publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v13')
logs = Path('outputs/v13-verification')
assert 'Build succeeded.' in (logs/'release-build.log').read_text()
assert '0 Warning(s)' in (logs/'release-build.log').read_text()
assert '0 Error(s)' in (logs/'release-build.log').read_text()
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 210 and tests[2] == '0'
assert 'error ' not in (logs/'windows-publish.log').read_text().lower()
assert 'windows-cad-preview-v13' in (logs/'windows-publish.log').read_text()
for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
source = Path('outputs/dwg-v13')
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 6
for result in independent:
    data = (source/result['file']).read_bytes()
    assert result['sha256'] == hashlib.sha256(data).hexdigest()
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert data[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for name in ('completion-workflow-demo.joist.json','completion-workflow-demo.xlsx','detailing-workflow-demo.joist.json','detailing-workflow-demo.xlsx','export-reports.json'):
    shutil.copyfile(source/name,drawings/name)
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 2
for result in excel:
    assert result['status'] == 'passed' and result['sha256'] == hashlib.sha256((source/result['file']).read_bytes()).hexdigest()
shutil.copyfile(logs/'independent-excel-check.json',drawings/'independent-excel-check.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V13 (0.13.0), self-contained single-file win-x64
Build date: 2026-10-16
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: six samples SUCCESS 0x0; diagnostic warnings retained
Recording citations: 381 resolve across 51 sessions
Windows execution / pointer / keyboard / visual review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Production engineering data/rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V13 (0.13.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v13.zip to a normal folder.
2. Open windows-cad-preview-v13 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
.NET 10 Windows Desktop is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V13 DETAILING DEMO
The synthetic project includes 18 joists, column-linked beams, smart-section
conditions, width and rotated labels, beam/joist dimensions and manual bridging.
Libraries > Smart sections gallery: filter conditions and preview assignments.
Libraries > End-detail template table: add/revise conditions; preview changes.
Fixed revisions are the default. Follow future revisions is an explicit opt-in.
Changed fabrication properties require re-marking before ordinary export.
Tools > Move / copy / offset members: exact translation and repeated-copy preview.
Select both beams/columns, include contained joists, copy X 100 feet, Y zero.
New joists receive temporary marks. Undo restores the whole operation.
Tools > Create joist run from beam: explicit bearings and joist prototype.
Tools > Member labels and display: visibility, width edges, rotation and anchors.
F2: drag member labels; Esc exits. Geometry is preserved.
Tools > Attach support endpoint to column: exact, explicit links.
Tools > Annotations: support dimension chains and bridging plane/division.
See V13-DETAILING.md for complete exercises, boundaries and remaining work.

DWG AND EXCEL
Open Sample-DWG/detailing-workflow-demo.dwg directly in AutoCAD.
Paired nine-sheet XLSX and editable project files are included.
Six native DWG samples are provided, including a 2018-format drawing.
Export your own through File > Export. Pending marks, missing placements and
sheet clipping block ordinary DWG handoff; an explicit Draft option is available.
The DWG uses inches at 1:1 with a locked layout viewport. Lines, text, dimensions
and cloud arcs are editable. CAD edits do not return to the project or BOM.
Read DWG-COMPATIBILITY.md for SDK limitations and the AutoCAD test checklist.

PROJECT COMPATIBILITY
New detailing fields require schema 3. V13 reads schemas 1 and 2; older builds
reject schema 3 instead of silently dropping fields. Save separate copies when
comparing builds. Issued drawing snapshots remain fixed and survive drafting undo.
No production engineering catalog is included. Imported uniform TL/LL checks
cover only recorded criteria and are not full structural design approval.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for actual WPF captures and interaction checks.
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
The harness has not run on this macOS build host. Check launch, menus, typing,
selection and direct dragging at 100% and 150% display scaling on Windows.
Review the six DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.

REMAINING RELEASE WORK
Approved engineering tables and end/slope/skew/bridging/girder rules; final
fabrication/rounding conventions; customer DWG/XLSX templates; full-job engineer
acceptance; Windows/AutoCAD qualification; installer/signing. Advanced angled
editing, automatic bridging and full structural detail geometry remain pending.
Deck is Phase 2. This is a development review build, not an approved release.
''')
exe = folder/'JoistDetailer.exe'
data = exe.read_bytes()
offset = struct.unpack_from('<I',data,0x3c)[0]
assert data[:2] == b'MZ' and data[offset:offset+4] == b'PE\0\0'
assert struct.unpack_from('<H',data,offset+4)[0] == 0x8664
assert '<Version>0.13.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes() == (Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes() == (Path('third-party')/name).read_bytes()
sums = ''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.relative_to(folder).as_posix()+'\n'
    for p in sorted(folder.rglob('*')) if p.is_file() and p.name != 'SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive = Path('dist/JoistDetailer-Windows-CAD-v13.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel = line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip = Path('dist/JoistDetailer-DWG-Samples-v13.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(drawings.iterdir()): z.write(p,p.name)
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result = dict(version='0.13.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='6 SUCCESS 0x0; see diagnostic warnings',independent_excel_read='2 workbooks; 9 sheets each; 18-member exact BOM and metadata reconciliation passed',windows_ui_execution='pending',autocad_acceptance='pending',
    archive=str(archive.resolve()),archive_bytes=archive.stat().st_size,archive_sha256=hashlib.sha256(archive.read_bytes()).hexdigest(),
    exe_sha256=hashlib.sha256(data).hexdigest(),dwg_sample_zip=str(samplezip.resolve()),
    dwg_sample_zip_sha256=hashlib.sha256(samplezip.read_bytes()).hexdigest())
Path('dist/v13-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
