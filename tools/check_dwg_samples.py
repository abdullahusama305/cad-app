#!/usr/bin/env python3
"""Independent DWG checks using an explicitly supplied local LibreDWG reader.
The GPL reader is a verification tool only; it is not distributed with the app.
"""
import argparse, collections, hashlib, json, math, pathlib, struct, subprocess, zlib

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--reader', required=True, type=pathlib.Path)
parser.add_argument('--directory', default='outputs/dwg-v11', type=pathlib.Path)
parser.add_argument('--reports', type=pathlib.Path)
parser.add_argument('--validation-directory', type=pathlib.Path)
args = parser.parse_args()
folder = args.directory
validation = args.validation_directory or folder / 'validation'
validation.mkdir(exist_ok=True, parents=True)
reports = json.loads((args.reports or folder / 'export-reports.json').read_text())
results = []

def near(a, b):
    assert math.isclose(a,b,abs_tol=1e-8), (a,b)

for name, report in reports.items():
    drawing = folder / (name + '.dwg')
    data = drawing.read_bytes()
    assert data[:6].decode() == report['Version']
    encoded = data[128:236]
    header = bytearray(encoded)
    seed = 1
    for i in range(108):
        seed = (seed*0x343fd+0x269ec3) & 0xffffffff
        header[i] ^= (seed >> 16) & 255
    checksum = struct.unpack_from('<I',header,104)[0]
    header[104:108] = bytes(4)
    assert checksum == zlib.crc32(header)
    assert struct.unpack_from('<I',header,64)[0] == struct.unpack_from('<I',header,96)[0]
    repeated = struct.unpack_from('<Q',header,52)[0]
    assert data[repeated:repeated+108] == encoded
    output = validation / (name + '.json')
    run = subprocess.run([str(args.reader.resolve()),'-v2','-O','JSON','-o',str(output),str(drawing)],capture_output=True,text=True)
    log = run.stdout+run.stderr
    (validation / (name+'.log')).write_text(log)
    assert run.returncode == 0 and 'SUCCESS 0x0' in log and 'ERROR' not in log, '\n'.join([str(drawing),str(validation/(name+'.log'))]+[line for line in log.splitlines() if 'ERROR' in line])
    cad = json.loads(output.read_text())
    assert cad['HEADER']['INSUNITS'] == 1
    objects = cad['OBJECTS']
    by_handle = {o['handle'][-1]:o for o in objects}
    block = next(o for o in objects if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
    model = [by_handle[h[-1]] for h in block.get('entities',[])]
    assert len(model) == report['ModelEntities']
    def layer(o): return by_handle[o['layer'][-1]]['name']
    joists = [o for o in model if o.get('entity') == 'LINE' and layer(o) == 'JOISTS']
    assert len(joists) == report['PlacedJoists']
    dims = [o for o in model if o.get('entity') == 'DIMENSION_LINEAR']
    assert len(dims) == report['Dimensions']
    assert all(d['act_measurement'] > 0 and d['block'][-1] in by_handle for d in dims)
    layout = next(o for o in objects if o.get('object') == 'LAYOUT' and o.get('layout_name') == 'Layout1')
    near(layout['plotsettings.paper_width'],report['SheetWidthInches']*25.4)
    near(layout['plotsettings.paper_height'],report['SheetHeightInches']*25.4)
    assert layout['plotsettings.plot_paper_unit'] == 0
    assert layout['plotsettings.plot_type'] == 5
    near(layout['plotsettings.paper_units'],layout['plotsettings.drawing_units'])
    viewports = [o for o in objects if o.get('entity') == 'VIEWPORT' and layer(o) == 'JD_VIEWPORTS']
    if report.get('OutputKind') == 'AdditionalTitleBox':
        assert not model and not viewports, 'Additional title page must not show unrelated model geometry'
    else:
        assert len(viewports)==1
        viewport=viewports[0]
        near(viewport['height']/viewport['VIEWSIZE'],1/report['ScaleDenominator'])
        assert viewport['status_flag'] & 0x4000
    if name.startswith('cad-interaction-demo'):
        beam = next(o for o in model if o.get('entity') == 'LINE' and layer(o) == 'BEAMS')
        near(beam['end'][0]-beam['start'][0],600)
    if name == 'sample2-grid-study': near(sum(d['act_measurement'] for d in dims),796)
    warnings = sorted(set(line for line in log.splitlines() if line.startswith('Warning:')))
    results.append(dict(file=drawing.name,sha256=hashlib.sha256(data).hexdigest(),reader='LibreDWG 0.14',
        reader_status='SUCCESS 0x0',model_entities=len(model),placed_joists=len(joists),dimensions=len(dims),
        header_crc_and_counts='passed',inch_units_layers_media_locked_scale='passed',warnings=warnings,
        autocad_open_edit_save_reopen='pending'))
    print(f'PASS {drawing.name}: {len(model)} model entities, {len(joists)} joists, {len(dims)} dimensions; SUCCESS 0x0')
(validation / 'independent-checks.json').write_text(json.dumps(results,indent=2)+'\n')
