#!/usr/bin/env python3
"""Package V15 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v15')
logs = Path('outputs/v15-verification')
source = Path('outputs/dwg-v15')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 250 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v15' in publish
assert '<Version>0.15.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('docs/23-plans-schedules-packages.md','V14-DELIVERABLES.md'),
    ('docs/24-assemblies-and-linked-bridging.md','V15-ASSEMBLIES.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 9
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables','assembly'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 4 and sorted(r['sheets'] for r in excel) == [9,9,10,10]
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
metadata = source/'Metadata-Boundaries'
boundaries=json.loads((metadata/'validation/independent-checks.json').read_text())
assert len(boundaries)==128
for r in boundaries:
    assert r['reader_status']=='SUCCESS 0x0' and r['sha256']==sha(metadata/r['file'])
summarycheck=json.loads((logs/'metadata-summary-check.json').read_text())
assert summarycheck['status']=='passed' and summarycheck['samples']==128
assemblycheck=json.loads((logs/'independent-assembly-check.json').read_text())
assert assemblycheck['status']=='passed' and len(assemblycheck['linked_rows'])==6
assert assemblycheck['dwg_sha256']==sha(source/'assembly-workflow-demo.dwg')
assert assemblycheck['workbook_sha256']==sha(source/'assembly-workflow-demo.xlsx')
assert assemblycheck['project_sha256']==sha(source/'assembly-workflow-demo.joist.json')
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','assembly-dwg-geometry.png','independent-assembly-check.json','metadata-summary-check.json'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')
shutil.copyfile(metadata/'validation/independent-checks.json',verification/'metadata-boundary-checks.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V15 (0.15.0), self-contained single-file win-x64
Build date: 2026-10-17
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: nine samples, two package drawings and 128 metadata-boundary samples SUCCESS 0x0
Reader diagnostic warnings retained in verification reports
Independent Excel reconciliation: four workbooks, plus all package workbook cells
Package source/manifest/file hashes: passed
Recording citations: 393 resolve across 51 sessions
Assembly image: independent DWG geometry render inspected; not an AutoCAD capture
Windows execution / pointer / keyboard / WPF visual review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Production engineering data/rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V15 (0.15.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v15.zip to a normal folder.
2. Open windows-cad-preview-v15 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
.NET 10 Windows Desktop is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V15 ASSEMBLY DEMO
36 synthetic joists in an original bay and a rotated copy; six linked bridging
rows, column-linked supports, dimensions, reversed ends and an earlier issue.
Tools > Rotate / mirror framing assembly: exact 90/180/270-degree rotations,
vertical/horizontal mirrors, pivot and final translation; move or copy.
Connected members and linked annotations travel together. Grid links require
an explicit detach choice. Free annotations and grids stay in place.
Copies receive temporary marks; re-mark before ordinary export. Undo restores
all changes. The dialog previews how many connected members will be included.
Tools > Reverse joist ends: swap bearings, recorded end values and template
policies while preserving physical bridging points and label positions.
Tools > Place linked bridging rows: select parallel joists and enter stations,
repeat spacing, material, plane, division and explicit scheduled quantity.
Run stations use the first selected joist's start; reversed members are handled.
Tools > Annotations, member dimensions and group bars: edit individual anchors,
copy rows along the members, or detach a row to a free drafting line.
See V15-ASSEMBLIES.md for the complete exercise and implementation boundaries.

SAMPLE DRAWINGS AND WORKBOOKS
Sample-DWG/assembly-workflow-demo.dwg is the new framing/bridging test drawing.
The paired ten-sheet workbook contains linked marks, stations and quantities.
Nine individual native DWGs and four workbook/project examples are included.
Complete-Package contains the two-plan V14 deliverables demo exported by V15.
File > Export > Complete drawing package creates your own separate native DWGs,
full-project Excel BOM, editable source and SHA256 manifest in a new folder.
The DWGs use inches at 1:1 with locked paper-space viewports.
CAD edits do not update the source project or BOM.
Read DWG-COMPATIBILITY.md and V15-ASSEMBLIES.md for adapter limitations and tests.
V15 fixes a metadata page-boundary export issue without truncating user metadata.

EARLIER TOOLS
? > Load V14 deliverables demo: plans, sheet settings, live note/end/joist schedules.
V14-DELIVERABLES.md covers that workflow and multi-plan drawing-package export.
V13-DETAILING.md covers move/copy/offset, beam-to-joist runs, smart-section
revisions, F2 label dragging, column links, dimensions and manual bridging.
V12-WORKFLOWS.md covers reference catalogs, revisions and archived issues.

PROJECT COMPATIBILITY
Schema 5 stores linked bridging stations. V15 reads schemas 1, 2, 3 and 4.
Older builds reject schema 5. Save separate copies when comparing releases.
Issued snapshots stay fixed and survive drafting undo. Recorded end values and
free-text slope descriptions are not structural calculations. Bridging quantity,
material and positions are explicit entries, not engineering recommendations.
No approved production engineering catalog is bundled.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for 50 WPF review captures and workflow checks.
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
The harness has not run on the macOS build host. Check launch, menus, typing,
selection and dragging at 100% and 150% display scaling on Windows.
Review the DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.
Verification/assembly-dwg-geometry.png is an independent geometry render,
not a Windows or AutoCAD screenshot. Build and export checks are recorded there.

REMAINING RELEASE WORK
Approved engineering tables and end/slope/skew/bridging/girder rules; final
fabrication/rounding conventions; customer DWG/XLSX templates; full-job engineer
acceptance; Windows/AutoCAD qualification; installer/signing. Arbitrary-angle
editing, automatic bridging sizing and full structural details remain pending.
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
archive=Path('dist/JoistDetailer-Windows-CAD-v15.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v15.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file(): z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.15.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='9 samples + 2 package drawings + 128 metadata-boundary samples SUCCESS 0x0; diagnostic warnings retained',
    independent_excel_read='4 workbooks; 9/9/10/10 sheets; exact BOM, bridging anchors and metadata reconciliation passed',
    package_consistency='passed; 36 members, 2 plans, all workbook cells and file hashes match',
    windows_ui_execution='pending',autocad_acceptance='pending',archive=str(archive.resolve()),
    archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v15-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
