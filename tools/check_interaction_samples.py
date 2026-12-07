#!/usr/bin/env python3
"""Verify the V25 dimension fixtures using LibreDWG JSON and openpyxl.
Run check_dwg_samples.py first so each parsed file is tied to its DWG hash.
"""
import hashlib
import json
from pathlib import Path
from openpyxl import load_workbook

folder = Path('outputs/dwg-v25')
checks = json.loads((folder / 'validation/independent-checks.json').read_text())
assert len(checks) == 4
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
results = []
geometry = {}
measured_text = {8: '8"', 112: '9\'-4"', 120: '10\'-0"', 500: '41\'-8"'}
for check in checks:
    path = folder / check['file']
    assert check['reader_status'] == 'SUCCESS 0x0' and check['sha256'] == sha(path)
    cad = json.loads((folder / 'validation' / (path.stem + '.json')).read_text())
    objects = cad['OBJECTS']
    handles = {o['handle'][-1]: o for o in objects}
    model_header = next(o for o in objects if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
    model = [handles[h[-1]] for h in model_header['entities']]
    dims = [o for o in model if o.get('entity') == 'DIMENSION_LINEAR']
    assert sorted(d['act_measurement'] for d in dims) == [8, 112, 120, 500]
    custom = path.name.startswith('interaction-custom-')
    expected = {112: '450', 500: 'EQ.'} if custom else {}
    for dim in dims:
        distance = dim['act_measurement']
        assert dim['user_text'] == expected.get(distance, '')
        block = handles[dim['block'][-1]]
        texts = [handles[h[-1]]['text'] for h in block['entities'] if handles[h[-1]].get('entity') == 'MTEXT']
        assert texts == [expected.get(distance, measured_text[distance])], texts
    layer = next(o for o in objects if o.get('object') == 'LAYER' and o.get('name') == 'GRID')
    assert handles[layer['ltype'][-1]]['name'] == 'JD_GRID'
    geometry[path.stem] = sorted([(d['act_measurement'], d['xline1_pt'], d['xline2_pt'], d['def_pt'], d['dim_rotation']) for d in dims])
    results.append({'file': path.name, 'sha256': sha(path), 'status': 'passed',
                    'actual_measurements_inches': [8, 112, 120, 500],
                    'custom_text': expected, 'native_override_and_block_text': 'passed'})
for version in ('AutoCad2013', 'AutoCad2018'):
    assert geometry['interaction-custom-' + version] == geometry['interaction-measured-' + version]

books = []
for variant in ('custom', 'measured'):
    path = folder / ('interaction-' + variant + '.xlsx')
    wb = load_workbook(path, data_only=False)
    rows = list(wb['Detail References'].values)
    header = rows[1]
    for row in rows[2:]:
        data = dict(zip(header, row))
        assert data['Measurements'] == '41\'-8"'
        assert data['Text'] == 'Review dimension'
        assert data['Custom dimension text'] == ('EQ.' if variant == 'custom' else '')
        assert data['Displayed dimension text'] == ('EQ.' if variant == 'custom' else '41\'-8"')
    if variant == 'custom':
        rows = list(wb['Dimension Labels'].values)
        assert len(rows) == 5
        assert [r[4] for r in rows[2:]] == [112, 8, 120]
        assert rows[2][5:] == ('9\'-4"', '450', '450')
        assert wb['Dimension Labels']['E3'].data_type == 'n'
        assert wb['Dimension Labels']['G3'].data_type == 's'
    else:
        assert 'Dimension Labels' not in wb.sheetnames
    assert not any(c.data_type == 'e' for sheet in wb for row in sheet for c in row)
    books.append({'file': path.name, 'sha256': sha(path), 'status': 'passed',
                  'sheets': len(wb.sheetnames), 'measured_and_displayed_values_separate': True})
    wb.close()
report = {'status': 'passed', 'samples': results, 'workbooks': books,
          'dimension_geometry_unchanged_after_clearing': True,
          'windows_ui': 'not run', 'autocad_acceptance': 'not run'}
Path('outputs/v25-verification/interaction-check.json').write_text(json.dumps(report, indent=2) + '\n')
print('PASS: four native DWGs preserve measurements and custom text; clearing preserves geometry.')
print('PASS: two Excel workbooks separate measured dimensions from displayed text.')
