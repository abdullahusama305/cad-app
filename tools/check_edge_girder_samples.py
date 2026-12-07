#!/usr/bin/env python3
"""Independent V33 native labels and raw/resolved girder workbook checks."""
import argparse, hashlib, json
from pathlib import Path
from openpyxl import load_workbook

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory', type=Path, default=Path('outputs/dwg-v33/edge-girder'))
p.add_argument('--output', type=Path, default=Path('outputs/v33-verification/edge-girder-check.json'))
a = p.parse_args(); folder = a.directory
sha = lambda f: hashlib.sha256(f.read_bytes()).hexdigest()
checks = json.loads((folder/'validation/independent-checks.json').read_text())
assert len(checks) == 2
results = []
for check in checks:
    file = folder/check['file']
    assert check['reader_status'] == 'SUCCESS 0x0' and check['sha256'] == sha(file)
    objects = json.loads((folder/'validation'/(file.stem+'.json')).read_text())['OBJECTS']
    handles = {o['handle'][-1]: o for o in objects}
    block = next(o for o in objects if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
    model = [handles[h[-1]] for h in block['entities']]
    def role(o, name): return any(x.get('value') == name for x in o.get('eed', []))
    labels = [o for o in model if role(o, 'GirderSectionEndLabel')]
    assert [o['text_value'] for o in labels] == ['G-WALL', 'G-COLUMN', 'G-WALL', 'G-COLUMN']
    assert [o['ins_pt'] for o in labels] == [[18,726], [982,726], [18,906], [982,906]]
    assert all(o['entity'] == 'TEXT' and o['height'] == 6 and o.get('rotation', 0) == 0 for o in labels)
    assert all(handles[o['layer'][-1]]['name'] == 'MEMBER_LABELS' for o in labels)
    joist = [o for o in model if role(o, 'SmartSectionEndLabel')]
    assert [o['text_value'] for o in joist] == ['1','W-PEN','1','G-SEAT','1','EDGE']
    texts = [o.get('text_value', '') for o in model]
    assert any('TH type Entered-A' in t for t in texts)
    assert any('Edge 1 1/4"' in t for t in texts)
    results.append(dict(file=file.name, sha256=sha(file), status='passed', girder_labels=4,
                        joist_labels=6, exact_positions_height_rotation='passed', recorded_parameters='passed'))

bookfile = folder/'edge-girder-sections.xlsx'; book = load_workbook(bookfile, data_only=False)
def entries(name):
    rows = list(book[name].values); return [dict(zip(rows[1], r)) for r in rows[2:]]
assignments = entries('Girder Section Assignments'); profiles = entries('Smart Sections')
parameters = entries('Section Parameters')
assert len(assignments) == 4 and len(profiles) == 19 and len(parameters) == 5
for row in assignments:
    assert row['Mark'] == 'G1' and row['Revision'] == 'r1' and row['Status'] == 'Resolved'
    assert row['Follow updates'] == ('True' if row['Support'] == 'G1' else 'False')
    assert row['BD'] == '5"' and row['Min Clear'] == '4"'
    expected = ('G-WALL','700a','ConcreteWall','6"','-4"','','8"') if row['End'] == 'Left' else ('G-COLUMN','707','Column','3"','-5"','4 1/2"','5"')
    assert tuple(row[k] for k in ('Library','Picture','Bearing','Face distance','EXT resolved','SH resolved','BCX resolved')) == expected
for row in parameters:
    assert row['Edge'] == '1 1/4"' and row['Offset'] == '-0 1/2"'
    if row['Member kind'] == 'Girder':
        assert tuple(row[k] for k in ('TH','TH Type','Side','TH2')) == ('6"','Entered-A','Near','4"')
    else:
        assert row['Mark'] == 'J2' and row['End'] == 'Right' and row['TH'] == ''
for name, code in [('G-WALL','700a'), ('G-COLUMN','707'), ('G-SPECIAL','SP-GIRDER')]:
    rows = [r for r in profiles if r['Library'] == name]
    assert len(rows) == 1
    row = rows[0]
    assert row['Family'] == 'Girder' and row['Picture'] == code and row['EXT input'] == '2"'
    assert row['Edge input'] == '1 1/4"' and row['TH Type'] == 'Entered-A' and row['BCX input'] == '2"'
bom = list(book['Girder BOM'].values)
assert len(bom) == 3 and bom[2][0:6] == ('G1',2,'TEST GIRDER', '83\'-4"','82\'-7"','3\'-0"')
assert bom[2][6:8] == ('-4"','-5"')
assert all(c.data_type != 'f' for name in ('Smart Sections','Girder Section Assignments','Section Parameters') for row in book[name] for c in row)
report = dict(status='passed', samples=results, workbooks=[dict(file=bookfile.name, sha256=sha(bookfile), status='passed',
              profiles=19, assigned_girder_ends=4, parameter_rows=5, grouped_girder_quantity=2,
              raw_resolved_values_quantity_lengths='passed')], windows_ui='not run', autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n')
print('PASS: 2 native DWGs, 4 exact girder labels, 6 joist labels, recorded diagram values; 19 profiles, 4 girder assignments, 5 parameter rows and grouped girder BOM independently checked.')
