#!/usr/bin/env python3
"""Independent V32 DWG geometry and raw/resolved condition workbook checks."""
import argparse, hashlib, json, math
from pathlib import Path
from openpyxl import load_workbook

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory', type=Path, default=Path('outputs/dwg-v32/conditions'))
parser.add_argument('--output', type=Path, default=Path('outputs/v32-verification/condition-attachment-check.json'))
a = parser.parse_args(); folder = a.directory
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
checks = json.loads((folder/'validation/independent-checks.json').read_text()); assert len(checks) == 2
results = []
for check in checks:
    file = folder/check['file']; assert check['reader_status'] == 'SUCCESS 0x0' and check['sha256'] == sha(file)
    objects = json.loads((folder/'validation'/(file.stem+'.json')).read_text())['OBJECTS']
    handles = {o['handle'][-1]: o for o in objects}
    block = next(o for o in objects if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
    model = [handles[h[-1]] for h in block['entities']]
    def role(o, name): return any(x.get('value') == name for x in o.get('eed', []))
    labels = [o for o in model if role(o, 'SmartSectionEndLabel')]
    assert len(labels) == 6 and all(o['entity'] == 'TEXT' for o in labels)
    assert [o['text_value'] for o in labels] == ['1', 'W-PEN', '1', 'G-SEAT', '1', 'C-TOP']
    assert [o['ins_pt'] for o in labels] == [[94,18], [94,582], [294,18], [294,702], [494,18], [494,582]]
    assert all(math.isclose(o['rotation'], math.pi/2, abs_tol=1e-8) and o['height'] == 6 for o in labels)
    assert all(handles[o['layer'][-1]]['name'] == 'MEMBER_LABELS' for o in labels)
    lines = [o for o in model if role(o, 'JoistReferenceLine')]; assert len(lines) == 3
    assert [o['start'] for o in lines] == [[100,0,0], [300,0,0], [500,0,0]]
    assert [o['end'] for o in lines] == [[100,600,0], [300,720,0], [500,600,0]]
    results.append(dict(file=file.name, sha256=sha(file), status='passed', native_section_labels=6,
                        exact_positions_rotation_height='passed', reattached_full_size_reference_lines=3))

bookfile = folder/'conditions-attachments.xlsx'; book = load_workbook(bookfile, data_only=False)
def entries(name):
    rows = list(book[name].values); return [dict(zip(rows[1], r)) for r in rows[2:]]
profiles = entries('Smart Sections'); assignments = entries('Smart Section Assignments')
assert len(profiles) == 14 and len(assignments) == 6
for name, code, bearing in [('W-PEN','604a','ConcreteWall'), ('G-SEAT','603b','JoistGirder'), ('OPPOSED','601a','Beam'), ('C-TOP','607a','Column'), ('SPECIAL','SP-JOIST','Beam')]:
    rows = [r for r in profiles if r['Library'] == name]
    assert len(rows) == 2 and {r['Family'] for r in rows} == {'K','LH'}
    for r in rows:
        assert r['Picture'] == code and r['Bearing'] == bearing and r['EXT input'] == '2"'
        assert r['BD'] == ('2 1/2"' if r['Family'] == 'K' else '5"') and r['BCX input'] == '1 1/2"'
        assert r['SH input'] == ('' if name in ('W-PEN','OPPOSED') else '1 1/2"')
        assert r['Current'] == 'True' and r['Revision'] == 'r1'
        if name == 'W-PEN': assert r['Reference'] == 'Near face: EXT = input − distance; SH/BCX add distance'
        if name == 'C-TOP': assert r['Reference'] == 'Near face: EXT = −(distance + gap); SH/BCX add distance'
expected = {'W-PEN': ('K','5"','-3"','', '6 1/2"', '49\'-10 1/2"'),
            'G-SEAT': ('LH','','2"','1 1/2"','1 1/2"', '60\'-3 1/2"'),
            'C-TOP': ('K','3"','-5"','4 1/2"','4 1/2"', '49\'-8 1/2"')}
bom = list(book['Joist BOM'].values); assert len(bom) == 6 and sum(r[1] for r in bom[3:]) == 3
for name, (family, face, ext, sh, bcx, oal) in expected.items():
    r = next(r for r in assignments if r['Library'] == name)
    assert (r['Family'], r['Face distance'], r['EXT resolved'], r['SH resolved'], r['BCX resolved']) == (family,face,ext,sh,bcx)
    assert r['End'] == 'Right' and r['Plan'] == 'Demo' and r['Follow updates'] == 'True'
    b = next(b for b in bom[3:] if b[0] == r['Mark']); assert b[6] == oal and b[1] == 1
assert all(c.data_type != 'f' for name in ('Smart Sections','Smart Section Assignments') for row in book[name] for c in row)
report = dict(status='passed', samples=results, workbooks=[dict(file=bookfile.name,sha256=sha(bookfile),status='passed',
              family_rows=14,assigned_ends=6,bom_rows=3,raw_resolved_values_quantity_lengths='passed')],
              windows_ui='not run',autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n')
print('PASS: 2 native DWGs with 6 exact end labels and 3 reattached reference lines; 14 family rows, 6 assigned ends, 3 BOM lengths and quantities independently checked.')
