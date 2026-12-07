#!/usr/bin/env python3
"""Independent native bridging geometry/pattern and workbook metadata checks."""
import argparse,hashlib,json,math
from collections import Counter
from pathlib import Path
from openpyxl import load_workbook
from native_style_checks import style_argument,fixed_layers,fixed_text,resolved_lineweight

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v41/bridging'))
parser.add_argument('--output',type=Path,default=Path('outputs/v41-verification/bridging-check.json'))
style_argument(parser)
args=parser.parse_args();folder=args.directory;results=[]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
checks=json.loads((folder/'validation/independent-checks.json').read_text());assert len(checks)==2
for check in checks:
    file=folder/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
    data=json.loads((folder/'validation'/(file.stem+'.json')).read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
    model=[handles[h[-1]] for h in block['entities']]
    def layer(o):return handles[o['layer'][-1]]['name']
    lines=[o for o in model if o.get('entity')=='LINE' and layer(o)=='BRIDGING']
    texts=[o for o in model if o.get('entity')=='MTEXT' and layer(o)=='BRIDGING_LABELS']
    assert len(lines)==10 and len(texts)==4
    assert Counter(handles[o['ltype'][-1]]['name'] if 'ltype' in o else 'Continuous' for o in lines)=={'JD_BRIDGE_HORIZONTAL':3,'JD_BRIDGE_UPLIFT':1,'Continuous':6}
    patterns={o['name']:o for o in objects if o.get('object')=='LTYPE'}
    assert [d['length'] for d in patterns['JD_BRIDGE_HORIZONTAL']['dashes']]==[.16,-.035]
    assert [d['length'] for d in patterns['JD_BRIDGE_UPLIFT']['dashes']]==[.01,-.03]
    assert data['HEADER']['LTSCALE']==96
    assert [(o['start'][:2],o['end'][:2]) for o in lines[:7]]==[
        ([60,240],[660,240]),([60,300],[660,300]),([0,80],[720,80]),
        ([0,248],[60,232]),([0,232],[60,248]),([60,308],[120,292]),([60,292],[120,308])]
    assert lines[7]['start']==[780,0,0] and lines[7]['end']==[780,360,0]
    # Angled free X is symmetric about the entered row, using an 8-inch normal.
    for line,sign in zip(lines[8:],[1,-1]):
        nx=-120/math.hypot(60,120)*8*sign;ny=60/math.hypot(60,120)*8*sign
        for actual,expected in zip(line['start']+line['end'],[840+nx,ny,0,900-nx,120-ny,0]):assert math.isclose(actual,expected,abs_tol=1e-6)
    assert all(t['text']=='H2' and t['text_height']==12 and t['attachment']==8 for t in texts)
    assert [t['ins_pt'] for t in texts]==[[360,243.6,0],[360,303.6,0],[360,83.6,0],[776.4,180,0]]
    assert [t['x_axis_dir'] for t in texts]==[[1,0,0]]*3+[[0,1,0]]
    green=next(o for o in objects if o.get('object')=='LAYER' and o.get('name')=='BRIDGING')
    white=next(o for o in objects if o.get('object')=='LAYER' and o.get('name')=='BRIDGING_LABELS')
    if args.style=='fixed-v41':
        fixed_layers(objects,['BRIDGING','BRIDGING_LABELS']);fixed_text(texts)
        assert all(resolved_lineweight(o,handles)==7 for o in lines), 'Bridging lines must use 0.25 mm.'
    else:assert green['color']['rgb']=='c200ff00' and white['color']['rgb']=='c3000007'
    results.append(dict(file=file.name,sha256=sha(file),status='passed',native_lines=10,native_labels=4,patterns='passed',linked_and_free_coordinates='passed',rotated_labels='passed',colors='passed',style_contract=args.style))

workbook=folder/'bridging-drawing.xlsx';book=load_workbook(workbook,data_only=False)
sheet=book['Bridging Schedule'];rows=list(sheet.iter_rows(values_only=True));headers=rows[1]
assert len(rows)==9 and len(headers)==22
assert 'Manually specified' in rows[0][0]
entries=[dict(zip(headers,r)) for r in rows[2:]]
assert Counter(r['Category'] for r in entries)=={'HorizontalBridging':3,'UpliftBridging':1,'CrossBridging':3}
for row in entries:
    assert row['Material']=="L 1 1/4 x 0.109 (25')" and row['Division']=='01' and row['Qty']=='1'
    assert row['Tag']=='H2' and row['Tag height']=='1\'-0"' and row['Tag offset X']=='0"' and row['Tag offset Y']=='0"'
    if row['Category']=='CrossBridging':assert row['Type code']=='001' and row['Type description']=='X-Welded/Welded-Joist/Joist' and row['Show tag']=='False' and row['Drawing line type']=='Continuous'
    else:assert not row['Type code'] and row['Show tag']=='True'
assert entries[0]['Linked joists']==', '.join('J'+str(n) for n in range(1,12))
assert entries[0]['Stations from start']=='; '.join(['20\'-0"']*11)
assert entries[1]['Stations from start']=='; '.join(['25\'-0"']*11)
assert entries[4]['Linked joists']=='J1, J2' and entries[4]['Stations from start']=='25\'-0"; 25\'-0"'
assert all(c.data_type!='f' for r in sheet.iter_rows() for c in r)
report=dict(status='passed',samples=results,workbooks=[dict(file=workbook.name,sha256=sha(workbook),status='passed',rows=7,type_material_plane_station_metadata='passed')],windows_ui='not run',autocad_acceptance='not run')
args.output.write_text(json.dumps(report,indent=2)+'\n')
print('PASS: 2 native bridging DWGs; 10 lines, 4 labels each; shared patterns, exact linked/free/X geometry, rotation, white text and 7 workbook rows.')
