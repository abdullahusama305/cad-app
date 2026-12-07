#!/usr/bin/env python3
"""Package V21 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v21')
logs = Path('outputs/v21-verification')
source = Path('outputs/dwg-v21')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 390 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v21' in publish
assert '<Version>0.21.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('docs/23-plans-schedules-packages.md','V14-DELIVERABLES.md'),
    ('docs/24-assemblies-and-linked-bridging.md','V15-ASSEMBLIES.md'),
    ('docs/25-girder-detailing.md','V16-GIRDERS.md'),
    ('docs/26-detail-annotations.md','V17-DETAILS.md'),
    ('docs/27-canvas-detailing.md','V18-CANVAS-DETAILS.md'),
    ('docs/28-reference-backed-detailing.md','V19-REFERENCE-CHECKS.md'),
    ('docs/29-slope-skew-detailing.md','V20-SLOPE-SKEW.md'),
    ('docs/30-seat-connection-detailing.md','V21-SEAT-CONNECTIONS.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 15
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables','assembly','girder','markup','canvas-detail','reference','slope-skew','connection'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 10 and sorted(r['sheets'] for r in excel) == [9,9,10,10,10,11,12,13,13,19]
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
girdercheck=json.loads((logs/'independent-girder-check.json').read_text())
assert girdercheck['status']=='passed' and girdercheck['panel_records']==36 and girdercheck['girders']==2
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert girdercheck[key]==sha(source/('girder-workflow-demo'+suffix))
markupcheck=json.loads((logs/'independent-markup-check.json').read_text())
assert markupcheck['status']=='passed' and markupcheck['annotations']==5 and markupcheck['anchors']==6
assert markupcheck['workbook_sheets']==13
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert markupcheck[key]==sha(source/('markup-workflow-demo'+suffix))
canvascheck=json.loads((logs/'independent-canvas-detail-check.json').read_text())
assert canvascheck['status']=='passed' and canvascheck['annotations']==5 and canvascheck['anchors']==6
assert canvascheck['projected_measurements']==['480','275.250'] or canvascheck['projected_measurements']==['480','275.25']
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert canvascheck[key]==sha(source/('canvas-detail-workflow-demo'+suffix))
referencecheck=json.loads((logs/'independent-reference-check.json').read_text())
assert referencecheck['status']=='passed' and referencecheck['source_rows']==6158
assert (referencecheck['interpolated'],referencecheck['self_weight_added'],referencecheck['stricter_deflection'])==(3,15,3)
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert referencecheck[key]==sha(source/('reference-workflow-demo'+suffix))
assert referencecheck['csv_sha256']==sha(Path('src/JoistDetailer.Core/ReferenceData/sji-2020-asd.csv'))
slopecheck=json.loads((logs/'independent-slope-skew-check.json').read_text())
assert slopecheck['status']=='passed' and slopecheck['members']==8 and slopecheck['diagrams']==2 and slopecheck['workbook_sheets']==11
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert slopecheck[key]==sha(source/('slope-skew-workflow-demo'+suffix))
connectioncheck=json.loads((logs/'independent-connection-check.json').read_text())
assert connectioncheck['status']=='passed' and connectioncheck['connection_ends']==8 and connectioncheck['bolt_holes']==32
assert connectioncheck['weld_inches']==32 and connectioncheck['depth_references']==8 and connectioncheck['diagrams']==4 and connectioncheck['workbook_sheets']==19
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert connectioncheck[key]==sha(source/('connection-workflow-demo'+suffix))
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','assembly-dwg-geometry.png','independent-assembly-check.json','metadata-summary-check.json','independent-girder-check.json','girder-reference-diagrams.png','girder-schedule.png','independent-markup-check.json','markup-1.png','markup-2.png','markup-3.png','markup-4.png','markup-5.png','independent-canvas-detail-check.json','canvas-detail-1.png','canvas-detail-2.png','canvas-detail-3.png','canvas-detail-4.png','canvas-detail-5.png','independent-reference-check.json','independent-slope-skew-check.json','slope-skew-1.png','slope-skew-2.png','independent-connection-check.json','connection-1.png','connection-2.png','connection-3.png','connection-4.png'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile('research/references/sji-2020-extraction.json',verification/'sji-2020-extraction.json')
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')
shutil.copyfile(metadata/'validation/independent-checks.json',verification/'metadata-boundary-checks.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V21 (0.21.0), self-contained single-file win-x64
Build date: 2026-10-23
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: 15 samples, 2 package drawings and 128 metadata-boundary samples SUCCESS 0x0
Reader diagnostic warnings retained in verification reports
Independent Excel reconciliation: 10 workbooks, plus all package workbook cells
Independent slope/skew calculation: 8 members, 2 native end diagrams, 60-digit Decimal checks
Independent connections: 8 ends, 32 bolts, 32 inches weld, 8 depth references, 4 diagrams
SJI reference: 6158 ASD K/LH rows, 228 designations
Package source/manifest/file hashes: passed
Recording citations: 405 resolve across 51 sessions
Independent geometry renders are not AutoCAD or WPF captures
Windows launch / pointer / keyboard / DPI review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Complete structural rules, manufacturer fabrication details and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V21 (0.21.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v21.zip to a normal folder.
2. Open windows-cad-preview-v21 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
The .NET 10 Windows Desktop runtime is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V21 SEAT AND CONNECTION DEMO
Four synthetic joists, one detailed girder, eight connection ends, four local diagrams.
Open a member's end editor > Seat / connection to edit plate size, round holes or
slots, bolt patterns, and fillet welds. Tools > Seat / connection details applies a
record to multiple members/ends with preview and Undo. Re-mark after changes.
Tools > Seat connection diagram adds an upright native local detail linked to an end.
Zoom in to inspect true-size seat geometry. Delete its diagram before clearing a record.

Libraries > Engineering reference catalog > Preview published seat-depth conditions
provides limited SJI 2020 special-reaction and standard K sloped-seat reference depths.
Enter numeric rise (including zero for level), confirm the actual end condition and
review the preview. Geometry changes flag stored references stale; reapply after review.
The reference is not a connection-strength or manufacturer fabrication approval.

Read V21-SEAT-CONNECTIONS.md for the detailed Windows exercise, formulas and boundaries.
Geometry checks cover fit and overlap; bolt/weld strength, code edge distances,
combined conditions and support compatibility require engineering design.
Unknown dimensions remain blank. Demo dimensions and grades are synthetic test data.

SAMPLE OUTPUTS
Sample-DWG/connection-workflow-demo.dwg and its 19-sheet XLSX/project are new.
Connection schedules reconcile 32 bolts, 32 inches of entered weld, 8 depth references.
15 native DWGs and 10 paired workbook/project examples are included.
Complete-Package contains the two-plan deliverables example from this build.
File > Export > Complete drawing package saves DWGs, Excel BOM, project and manifest.
DWGs use inches at 1:1. CAD edits do not update the app.

PREVIOUS WORKFLOWS
V20-SLOPE-SKEW.md covers rise, skew and separate-station repeated placement.
V19-REFERENCE-CHECKS.md covers the published SJI 2020 ASD K/LH load tables.
V18-CANVAS-DETAILS.md and V17-DETAILS.md cover annotations and drawing gestures.
V16-GIRDERS.md covers recorded girder panels, ends, marks and schedules.
V15-ASSEMBLIES.md, V14-DELIVERABLES.md, V13-DETAILING.md and V12-WORKFLOWS.md
cover earlier assembly, plan, reference-import, editing and issue workflows.

PROJECT COMPATIBILITY
V21 reads schemas 1-10. Connection records/reference depths save as schema 10.
Older builds reject schema 10. Keep separate copies when comparing builds.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for the capture suite plus V21 stages 77-80.
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
The harness has not run on the macOS build host. Check launch, menus, typing,
selection, scrolling, dragging, and 100%/150% display scaling on Windows.
Review DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.
Verification includes build logs and independent DWG/Excel checks/renders.
Those renders are not Windows or AutoCAD captures.

REMAINING RELEASE WORK
Manufacturer fabrication and combined seat/end rules, full structural/connection
checks, customer templates, full sample-job review, Windows/AutoCAD qualification,
performance, installer and signing. Deck remains the separately scoped Phase 2.
This is a development review build, not a completed engineering release.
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
archive=Path('dist/JoistDetailer-Windows-CAD-v21.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v21.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file(): z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.21.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='15 samples + 2 package drawings + 128 metadata-boundary samples SUCCESS 0x0; diagnostic warnings retained',
    independent_excel_read='10 workbooks; 9/9/10/10/10/11/12/13/13/19 sheets; exact BOM, detail anchors, girder panels/ends, bridging anchors and metadata reconciliation passed',
    package_consistency='passed; 36 members, 2 plans, all workbook cells and file hashes match',
    independent_connections='passed; 8 ends, 32 bolts, 32 inches weld, 8 depth references, 4 diagrams',
    independent_slope_skew='passed; 8 members, 2 diagrams',sji_reference_rows=6158,sji_designations=228,independent_reference_demo='passed, 18 members',windows_ui_execution='pending',autocad_acceptance='pending',archive=str(archive.resolve()),
    archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v21-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
