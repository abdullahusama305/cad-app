#!/usr/bin/env python3
"""Package V12 only after the release build, tests, native-DWG checks and publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v12')
logs = Path('outputs/v12-verification')
assert 'Build succeeded.' in (logs/'release-build.log').read_text()
assert '0 Warning(s)' in (logs/'release-build.log').read_text()
assert '0 Error(s)' in (logs/'release-build.log').read_text()
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 188 and tests[2] == '0'
assert 'error ' not in (logs/'windows-publish.log').read_text().lower()
assert 'windows-cad-preview-v12' in (logs/'windows-publish.log').read_text()
for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
source = Path('outputs/dwg-v12')
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 5
for result in independent:
    data = (source/result['file']).read_bytes()
    assert result['sha256'] == hashlib.sha256(data).hexdigest()
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert data[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for name in ('completion-workflow-demo.joist.json','completion-workflow-demo.xlsx','export-reports.json'):
    shutil.copyfile(source/name,drawings/name)
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert excel['status'] == 'passed' and excel['sha256'] == hashlib.sha256((source/excel['file']).read_bytes()).hexdigest()
shutil.copyfile(logs/'independent-excel-check.json',drawings/'independent-excel-check.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V12 (0.12.0), self-contained single-file win-x64
Build date: 2026-10-16
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: five samples SUCCESS 0x0; diagnostic warnings retained
Recording citations: 365 resolve across 51 sessions
Windows execution / pointer / keyboard / visual review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Production engineering data/rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V12 (0.12.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v12.zip to a normal folder.
2. Open windows-cad-preview-v12 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
.NET 10 Windows Desktop is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH THE V12 DEMO
Choose ? > Load V12 workflow demo.
The synthetic drawing contains 18 joists, grid-linked supports, dimensions,
grouped marks, equipment/opening annotations, manual bridging and a revision cloud.
Tools > Drawing issues and changes: issue A should show one changed member.
Save the archived issue as a separate project to inspect its earlier geometry.
Tools also opens annotation editing/copying, label offsets, grid attachments,
grid alignment and a descriptive steel section selector.
Preferences > Revision Clouds adds a manually positioned cloud.

REFERENCE DATA AND LOADS
Libraries > Engineering reference catalog imports the team's reviewed JSON.
No production SJI/AISC tables or invented capacities are included.
Use reference-catalog.schema.json and V12-WORKFLOWS.md for the import contract.
Joist Properties > Loads and reference checks accepts uniform service TL/LL.
Checks require an exact span and explicit basis. A pass covers only recorded
TL/LL criteria, not full structural design. Nonstandard retention records a
reviewer/reason and expires after relevant inputs change.

DWG AND EXCEL
Open Sample-DWG/completion-workflow-demo.dwg directly in AutoCAD.
A paired XLSX with nine sheets and its editable project are included.
Four simpler DWG samples are also supplied, including a 2018-format drawing.
Export your own through File > Export. Pending marks, missing placements and
sheet clipping block ordinary DWG handoff; an explicit Draft option is available.
The DWG uses inches at 1:1 with a default 24x36 sheet / locked 1:96 viewport.
Standard lines, text, dimensions and cloud arcs are editable. No AutoCAD plug-in
or converter is required to save from this app. Changes made in AutoCAD do not
return to the source project or its BOM.

PROJECT COMPATIBILITY
V12 records save as project schema 2; older builds reject them instead of
silently losing fields. V12 reads older schema-1 projects. Save a separate copy
when retaining an older build for comparison. Issue archives survive drafting undo.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd to capture actual WPF windows and exercise workflows.
Results go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
This capture harness has not run on the macOS build host.
Read V12-WORKFLOWS.md for detailed exercises and remaining work, and
DWG-COMPATIBILITY.md for SDK limitations and the AutoCAD acceptance checklist.

REMAINING RELEASE GATES
Approved engineering tables and worked end/slope/skew/bridging/girder rules;
remaining detailing interactions; original customer DWG/XLSX templates;
complete engineer-reviewed jobs; Windows/AutoCAD testing; installer/signing.
Deck remains Phase 2. This build is for review, not approved construction output.
''')
exe = folder/'JoistDetailer.exe'
data = exe.read_bytes()
offset = struct.unpack_from('<I',data,0x3c)[0]
assert data[:2] == b'MZ' and data[offset:offset+4] == b'PE\0\0'
assert struct.unpack_from('<H',data,offset+4)[0] == 0x8664
assert '<Version>0.12.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes() == (Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes() == (Path('third-party')/name).read_bytes()
sums = ''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.relative_to(folder).as_posix()+'\n'
    for p in sorted(folder.rglob('*')) if p.is_file() and p.name != 'SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive = Path('dist/JoistDetailer-Windows-CAD-v12.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel = line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip = Path('dist/JoistDetailer-DWG-Samples-v12.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(drawings.iterdir()): z.write(p,p.name)
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result = dict(version='0.12.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='5 SUCCESS 0x0; see diagnostic warnings',independent_excel_read='9 sheets and 18-member reconciliation passed',windows_ui_execution='pending',autocad_acceptance='pending',
    archive=str(archive.resolve()),archive_bytes=archive.stat().st_size,archive_sha256=hashlib.sha256(archive.read_bytes()).hexdigest(),
    exe_sha256=hashlib.sha256(data).hexdigest(),dwg_sample_zip=str(samplezip.resolve()),
    dwg_sample_zip_sha256=hashlib.sha256(samplezip.read_bytes()).hexdigest())
Path('dist/v12-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
