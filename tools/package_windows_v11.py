#!/usr/bin/env python3
"""Package the already-published V11 Windows preview and verified DWG samples."""
from pathlib import Path
import hashlib, json, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v11')
for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/17-sample-2-features.md','SAMPLE-2-FEATURES.md'),
    ('docs/19-automatic-piece-marking.md','V10-MARKING.md'),
    ('docs/20-native-dwg-export.md','V11-DWG-AND-REMAINING-WORK.md'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
source = Path('outputs/dwg-v11')
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 4
for result in independent:
    data = (source/result['file']).read_bytes()
    assert result['sha256'] == hashlib.sha256(data).hexdigest()
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert data[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
shutil.copyfile('docs/20-native-dwg-export.md',drawings/'AUTOCAD-REVIEW.md')

(folder/'BUILD-STATUS.txt').write_text('''Build: V11 (0.11.0), self-contained single-file win-x64
Build date: 2026-10-16
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: 165 passed, 0 failed (14 DWG cases)
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: 4 samples SUCCESS 0x0; diagnostics retained in report
Recording citations: 354 resolve across 51 sessions
Windows execution / pointer / keyboard / visual review: pending
Target AutoCAD open/edit/save/reopen and AUDIT: pending
SJI validation, full engineering rules and complete job acceptance: unfinished
See V11-DWG-AND-REMAINING-WORK.md for scope, SDK limitations and estimate
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS DEVELOPMENT PREVIEW V11 (0.11.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v11.zip to a normal folder.
2. Open windows-cad-preview-v11 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
The .NET 10 Windows Desktop runtime is included. This is an unsigned portable
preview. A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

TEST DWGS IMMEDIATELY
Open Sample-DWG/cad-interaction-demo.dwg in AutoCAD.
There are also a 2018-format copy, an eight-dimension grid study and a marked
18-joist example. Read Sample-DWG/AUTOCAD-REVIEW.md for expected values and checks.
These are drafting fixtures, not approved construction deliverables.

EXPORT FROM THE APP
1. Choose ? > Load CAD demo.
2. File > Export > Native DWG drawing, or Drawings transfer to CAD software.
3. Choose plan_1, the matching reference system and 2013 or 2018 format.
4. Review the counts and warnings; choose a .dwg file and save.
5. Open in AutoCAD. Model geometry is full-size inches. Layout1 defaults to
   24x36 inches with a locked 1:96 viewport. Choose your printer/media there.
6. Edit a line/text/dimension, save as another DWG, close and reopen.
The exporter writes native DWG locally; no AutoCAD installation/converter is
required to save. Exported standard entities are editable without an app plug-in.

EXPORT SAFEGUARDS
Pending/temporary/conflicting marks, unplaced joists and a clipped sheet block
ordinary export. Re-mark/place members/change sheet or scale first, or explicitly
choose Draft for review. Draft sheets state the omissions/pending counts.
No positions are inferred for unplaced members. Charlotte's list fixture is not
a complete placed drawing. DWG changes do not return to the source model/BOM.
Beams/joists are reference lines and columns are schematic symbols. Native grid
dimensions have independent definition points, not CAD grid associations.

MARKING TEST
? > Load marking workflow demo. Tools > Joist piece marker > Preview > Apply.
Expect 18 pieces / 8 groups: J1=2, J2=3, TJ3=1, J4=5, J5=2, J6=2, J7=1, J8=2.
Export DWG. Change one member's note; final export should require re-marking.
Use V10-MARKING.md for the complete note-split and undo exercise.

VERIFICATION AND REMAINING WORK
165 regression checks pass. Release build and Windows x64 publish succeeded.
Four sample drawings decode successfully in a second DWG reader. Its warnings
and known SDK limits are documented; actual AutoCAD acceptance is still pending.
Run Review-Windows-UI.cmd for the Windows capture/export harness. It has not run
on this macOS build host. Results go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
Estimated Phase 1 implementation: 55-60% present; 40-45% remains. This is a planning
estimate, not production readiness. Remaining: approved SJI/AISC and end rules,
remaining detailing tools and issued revisions, customer DWG/Excel templates,
full-job reconciliation and Windows/AutoCAD qualification. Deck is Phase 2.
Full details: V11-DWG-AND-REMAINING-WORK.md.
''')

exe=folder/'JoistDetailer.exe'
data=exe.read_bytes()
offset=struct.unpack_from('<I',data,0x3c)[0]
assert data[:2]==b'MZ' and data[offset:offset+4]==b'PE\0\0'
assert struct.unpack_from('<H',data,offset+4)[0]==0x8664
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes()==(Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes()==(Path('third-party')/name).read_bytes()
sums=''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.relative_to(folder).as_posix()+'\n'
    for p in sorted(folder.rglob('*')) if p.is_file() and p.name!='SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive=Path('dist/JoistDetailer-Windows-CAD-v11.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file():z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest()==expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v11.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(drawings.iterdir()): z.write(p,p.name)
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.11.0',architecture='PE AMD64',regressions_passed=165,regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='4 SUCCESS 0x0; see diagnostics',windows_ui_execution='pending',autocad_acceptance='pending',
    archive=str(archive.resolve()),archive_bytes=archive.stat().st_size,archive_sha256=hashlib.sha256(archive.read_bytes()).hexdigest(),
    exe_sha256=hashlib.sha256(data).hexdigest(),dwg_sample_zip=str(samplezip.resolve()),
    dwg_sample_zip_sha256=hashlib.sha256(samplezip.read_bytes()).hexdigest())
Path('dist/v11-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
