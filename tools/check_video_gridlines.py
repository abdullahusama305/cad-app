#!/usr/bin/env python3
"""Check the focused grid samples against independent LibreDWG JSON, not the writer API."""
import argparse
import hashlib
import json
import math
from pathlib import Path

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory', type=Path, default=Path('outputs/dwg-v24'))
p.add_argument('--report', type=Path, default=Path('outputs/v24-verification/gridline-check.json'))
a = p.parse_args()
results = []
for source in sorted(a.directory.glob('video-grid-*.joist.json')):
    name = source.name.removesuffix('.joist.json')
    cad = json.loads((a.directory / 'validation' / (name + '.json')).read_text())
    project = json.loads(source.read_text())
    by_handle = {o['handle'][-1]: o for o in cad['OBJECTS']}
    layer = next(o for o in cad['OBJECTS'] if o.get('object') == 'LAYER' and o.get('name') == 'GRID')
    pattern = by_handle[layer['ltype'][-1]]
    assert pattern['name'] == 'JD_GRID'
    assert [s['length'] for s in pattern['dashes']] == [.625, -.125, .125, -.125]
    assert cad['HEADER']['LTSCALE'] == project['Settings']['DrawingScaleDenominator']
    model_block = next(o for o in cad['OBJECTS'] if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
    model = [by_handle[h[-1]] for h in model_block['entities']]
    lines = [o for o in model if o.get('entity') == 'LINE' and o['layer'][-1] == layer['handle'][-1]]
    axes = [o for o in lines if o.get('eed')]
    leaders = [o for o in lines if not o.get('eed')]
    assert len(axes) == 10 and len(leaders) == 3
    assert all(o['ltype_flags'] == 0 and o['ltype_scale'] == 1 for o in axes)  # ByLayer
    assert all(o['ltype_flags'] == 2 for o in leaders)  # Continuous
    for axis in project['ReferenceSystems'][0]['Axes']:
        line = next(o for o in axes if any(e.get('value') == axis['Id'] for e in o['eed']))
        coordinate = axis['Coordinate']['Inches']
        for which in ('Start', 'End'):
            expected = [coordinate, axis[which]['Inches'], 0] if axis['Family'] == 0 else [axis[which]['Inches'], coordinate, 0]
            assert line[which.lower()] == expected
    circles = [o for o in model if o.get('entity') == 'CIRCLE']
    assert circles and all(by_handle[by_handle[o['layer'][-1]]['ltype'][-1]]['name'] == 'Continuous' for o in circles)
    dimensions = [o for o in model if o.get('entity') == 'DIMENSION_LINEAR']
    assert len(dimensions) == 8 and math.isclose(sum(d['act_measurement'] for d in dimensions), 796)
    drawing = a.directory / (name + '.dwg')
    results.append({'file': drawing.name, 'sha256': hashlib.sha256(drawing.read_bytes()).hexdigest(),
                    'status': 'passed', 'scale': cad['HEADER']['LTSCALE'], 'pattern': [.625, -.125, .125, -.125],
                    'axes': len(axes), 'solid_jog_segments': len(leaders), 'dimension_chain_inches': 796,
                    'coordinates_match_source': True})
assert len(results) == 4
a.report.parent.mkdir(parents=True, exist_ok=True)
a.report.write_text(json.dumps({'status': 'passed', 'samples': results, 'windows_rendering': 'not run',
                                'autocad_acceptance': 'not run'}, indent=2) + '\n')
print('PASS: four grid drawings; pattern, scales, solid jogs, coordinates and dimensions verified independently.')
