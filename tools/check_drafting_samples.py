#!/usr/bin/env python3
"""Check V26 native drawing fixtures independently through LibreDWG JSON and openpyxl."""
import collections
import hashlib
import json
import math
from pathlib import Path
from openpyxl import load_workbook

folder=Path('outputs/dwg-v26')
checks=json.loads((folder/'validation/independent-checks.json').read_text())
assert len(checks)==4
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
results=[]
for check in checks:
    path=folder/check['file']; assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(path)
    cad=json.loads((folder/'validation'/(path.stem+'.json')).read_text());objects=cad['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
    model=[handles[h[-1]] for h in block['entities']]
    def tagged(o,tag):return any(e.get('value')==tag for e in o.get('eed',[]))
    ellipses=[o for o in model if o.get('entity')=='ELLIPSE'];assert len(ellipses)==2
    assert [(e['center'],e['sm_axis'],e['axis_ratio']) for e in ellipses]==[([240,110,0],[60,0,0],.5),([345,130,0],[0,50,0],.3)]
    assert all(e['start_angle']==0 and math.isclose(e['end_angle'],2*math.pi) for e in ellipses)
    dots=[o for o in model if tagged(o,'DraftPoint')];assert len(dots)==4
    assert all(o['entity']=='LWPOLYLINE' and o['flag']&512 and o['const_width']==3 and o['bulges']==[1,1] for o in dots)
    centers=sorted([(sum(p[0] for p in d['points'])/2,sum(p[1] for p in d['points'])/2) for d in dots]);assert centers==[(40,80),(40,140),(100,80),(100,140)]
    rectangle=[o for o in model if tagged(o,'DraftRectangle')];assert len(rectangle)==4 and all(o['entity']=='LINE' for o in rectangle)
    assert len([o for o in model if tagged(o,'DraftLine')])==1
    dims=[o for o in model if o.get('entity')=='DIMENSION_LINEAR'];assert len(dims)==2 and all(o['act_measurement']==120 for o in dims)
    aligned='-aligned-' in path.name; custom=next(d for d in dims if d['user_text']=='EQ.')
    assert custom['def_pt'][1]==(740 if aligned else 700)
    expected_y=712.64 if aligned else 672.64
    assert custom['text_midpt']==[68,expected_y]
    text=[handles[h[-1]] for h in handles[custom['block'][-1]]['entities'] if handles[h[-1]].get('entity')=='MTEXT']
    assert len(text)==1 and text[0]['text']=='EQ.'
    grid=next(o for o in objects if o.get('object')=='LAYER' and o.get('name')=='GRID');assert handles[grid['ltype'][-1]]['name']=='JD_GRID'
    details=next(o for o in objects if o.get('object')=='LAYER' and o.get('name')=='DETAILS');assert (int(details['color']['rgb'],16) & 0xffffff)==0xffff00
    results.append(dict(file=path.name,sha256=sha(path),status='passed',ellipses=2,filled_dots=4,rectangle_edges=4,lines=1,measurements_inches=[120,120],custom_text_position=custom['text_midpt']))
books=[]
for variant in ('before','aligned'):
    path=folder/('drafting-'+variant+'.xlsx');w=load_workbook(path,data_only=False)
    rows=list(w['Drawing Annotations'].values)[2:];counts=collections.Counter(r[1] for r in rows)
    assert counts=={'DraftLine':1,'DraftRectangle':1,'DraftEllipse':2,'DraftPoint':4}
    assert all(r[7]=='' and r[8]=='' for r in rows)
    assert all(r[10]=='6"' for r in rows if r[1]=='DraftPoint')
    dims=list(w['Dimension Labels'].values)[2:];assert [r[4] for r in dims]==[120,120]
    assert dims[0][6:] == ('EQ.','EQ.','8"','-3\'-0"')
    assert not any(c.data_type=='e' for sheet in w for row in sheet for c in row)
    books.append(dict(file=path.name,sha256=sha(path),status='passed',sheets=len(w.sheetnames),primitives=dict(counts)))
    w.close()
report=dict(status='passed',samples=results,workbooks=books,windows_ui='not run',autocad_acceptance='not run')
Path('outputs/v26-verification/drafting-check.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: four DWGs retain exact native ellipses, filled dots, line work and aligned/displaced dimensions.')
print('PASS: two workbooks retain independent drawing coordinates and measured/displayed dimension values.')
