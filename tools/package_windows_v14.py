#!/usr/bin/env python3
"""Package V14 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v14')
logs = Path('outputs/v14-verification')
source = Path('outputs/dwg-v14')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 230 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v14' in publish
assert '<Version>0.14.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('docs/23-plans-schedules-packages.md','V14-DELIVERABLES.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 8
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 3 and sorted(r['sheets'] for r in excel) == [9,9,10]
for result in excel:
    assert result['status'] == 'passed' and result['sha256'] == sha(source/result['file'])
shutil.copyfile(logs/'independent-excel-check.json',drawings/'independent-excel-check.json')

package = source/'Complete-Package'
manifest = json.loads((package/'manifest.json').read_text())
packagecheck = json.loads((logs/'independent-package-check.json').read_text())
assert packagecheck['status'] == 'passed' and packagecheck['drawings'] == 2
assert packagecheck['members'] == 36 and packagecheck['workbook_sheets'] == 10
assert packagecheck['manifest_sha256'] == sha(package/'manifest.json')
assert packagecheck['source_sha256'].upper() == manifest['SourceSha256']
assert {p.name for p in package.iterdir()} == {f['Name'] for f in manifest['Files']} | {'manifest.json'}
for f in manifest['Files']:
    assert sha(package/f['Name']).upper() == f['Sha256'] and (package/f['Name']).stat().st_size == f['Bytes']
package_reads = json.loads((logs/'package-dwg/independent-checks.json').read_text())
assert len(package_reads) == 2
assert {r['file'] for r in package_reads} == {s['FileName'] for s in manifest['Sheets']}
for r in package_reads:
    assert r['reader_status'] == 'SUCCESS 0x0' and r['sha256'] == sha(package/r['file'])
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','note-schedule.png','end-detail-schedule.png','joist-schedule.png'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V14 (0.14.0), self-contained single-file win-x64
Build date: 2026-10-17
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: eight samples and two package drawings SUCCESS 0x0
Reader diagnostic warnings retained in verification reports
Independent Excel reconciliation: three workbooks, plus all package workbook cells
Package source/manifest/file hashes: passed
Recording citations: 390 resolve across 51 sessions
Schedule images: independent DWG geometry renders inspected; not AutoCAD captures
Windows execution / pointer / keyboard / WPF visual review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Production engineering data/rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V14 (0.14.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v14.zip to a normal folder.
2. Open windows-cad-preview-v14 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
.NET 10 Windows Desktop is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V14 DELIVERABLES DEMO
The synthetic project contains 36 joists across Lower roof and Upper roof,
independent grids, column-linked supports and three live schedules per plan.
Tools > Plans and drawing sheets: create, edit, rename, copy or delete a plan.
Each sheet records title, number, revision, elevation, grid and paper/scale.
Copied plans receive independent IDs/grids and temporary joist marks. Re-mark
before ordinary export. Plan changes and dependent deletions undo together.
Tools > Add live drawing schedule: note, end-value or joist schedule.
Tools > Annotations: edit table position, width, text height and typical notes.
Change a member, re-mark it and check the schedule and BOM update together.
Select members and press Delete to preview removal with or without dependents.
File > Export > Complete drawing package: check all plans, choose a parent folder.
Export creates a new folder with separate native DWGs, full-project Excel BOM,
editable source and a SHA256 manifest. Cancellation leaves no partial package.
See V14-DELIVERABLES.md for the full exercise and implementation boundaries.

SAMPLE DRAWINGS AND WORKBOOKS
Complete-Package contains two ready-made native DWGs and a ten-sheet workbook
for the V14 demo. Open the DWGs directly in AutoCAD. Sample-DWG contains eight
individual DWG samples and three paired workbook/project examples.
Lower roof: J-101, 24x36, 1:96. Upper roof: J-102, 22x34, 1:192.
DWG geometry uses inches at 1:1 with a locked paper-space viewport.
Lines, text, dimensions and cloud arcs are editable. CAD edits do not update
the source project or BOM. Read DWG-COMPATIBILITY.md for SDK limitations.

EARLIER DETAILING TOOLS
V13-DETAILING.md covers move/copy/offset, joist runs from beams, smart-section
conditions, follow-current end revisions, F2 label dragging, column links,
support dimensions and manual bridging. These features remain available.
V12-WORKFLOWS.md covers catalogs, library revisions and archived issues.

PROJECT COMPATIBILITY
New plan/schedule fields require schema 4. V14 reads schemas 1, 2 and 3.
Older builds reject schema 4. Save separate copies when comparing releases.
Issued snapshots stay fixed and survive drafting undo. Elevation is recorded
sheet metadata; it does not calculate structural geometry or roof slopes.
No approved production engineering catalog is bundled. Imported uniform TL/LL
checks cover recorded criteria and are not complete structural design approval.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for 45 WPF review captures and workflow checks.
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
This harness has not run on the macOS build host. Check launch, menus, typing,
selection and dragging at 100% and 150% display scaling on Windows.
Review the native DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.
Verification schedule PNGs are independent geometry renders, not UI screenshots.

REMAINING RELEASE WORK
Approved engineering tables and end/slope/skew/bridging/girder rules; final
fabrication/rounding conventions; customer DWG/XLSX templates; full-job engineer
acceptance; Windows/AutoCAD qualification; installer/signing. Advanced angled
editing, automatic bridging and full structural detail geometry remain pending.
Deck is Phase 2. This is a development review build, not an approved release.
''')
exe=folder/'JoistDetailer.exe'
data=exe.read_bytes()
offset=struct.unpack_from('<I',data,0x3c)[0]
assert data[:2] == b'MZ' and data[offset:offset+4] == b'PE\0\0'
assert struct.unpack_from('<H',data,offset+4)[0] == 0x8664
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes() == (Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes() == (Path('third-party')/name).read_bytes()
sums=''.join(sha(p)+'  '+p.relative_to(folder).as_posix()+'\n' for p in sorted(folder.rglob('*')) if p.is_file() and p.name!='SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive=Path('dist/JoistDetailer-Windows-CAD-v14.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v14.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file(): z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.14.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='8 samples + 2 package drawings SUCCESS 0x0; diagnostic warnings retained',
    independent_excel_read='3 workbooks; 9/9/10 sheets; exact BOM and metadata reconciliation passed',
    package_consistency='passed; 36 members, 2 plans, all workbook cells and file hashes match',
    windows_ui_execution='pending',autocad_acceptance='pending',archive=str(archive.resolve()),
    archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v14-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
