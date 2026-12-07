#!/usr/bin/env python3
"""Independent V34 DWG metadata and sample-style BOM reconciliation. No engineering approval."""
import argparse, hashlib, json, re
from pathlib import Path
from openpyxl import load_workbook
from check_sample_benchmark import inches
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v34/phase1'))
p.add_argument('--output',type=Path,default=Path('outputs/v34-verification/phase1-check.json'))
a=p.parse_args(); folder=a.directory
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
results=[]
for check in json.loads((folder/'validation/independent-checks.json').read_text()):
    f=folder/check['file']; assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(f)
    objects=json.loads((folder/'validation'/(f.stem+'.json')).read_text())['OBJECTS']
    beams=[o for o in objects if any(e.get('value')=='JD_BEAM_DETAIL' for e in o.get('eed',[]))]
    assert len(beams)==1 and beams[0]['entity']=='LINE'
    values=[e['value'] for e in beams[0]['eed'] if e.get('code')==0]
    detail=json.loads(''.join(values[values.index('JD_BEAM_DETAIL')+1:]))
    assert detail==dict(Gauge={'Inches':3.5},Studs=12,Orientation=1,LeftLevel={'Inches':144},RightLevel={'Inches':150},InvertHssDimensions=False,StudSpacing={'Inches':12},StudSymbol='S1')
    results.append(dict(file=f.name,sha256=sha(f),status='passed',beam_metadata='native XData independently decoded'))
assert len(results)==2
books=[]
f=folder/'phase1-workflows.xlsx'; w=load_workbook(f,data_only=False)
def entries(name):
    rows=list(w[name].values);return [dict(zip(rows[1],r)) for r in rows[2:]]
assert entries('Section Rules')==[dict(Library='G-WALL',Revision='r2',Field='EXT',Formula='EXT + OFFSET',Rounding='Down',Increment='0 1/8"')]
beam=entries('Beam Details');assert len(beam)==1
assert tuple(beam[0].values())==('Demo','B1','3 1/2"',12,'Near','False','1\'-0"','S1','12\'-0"','12\'-6"','Legacy','')
g=entries('Girder BOM');assert [r['Qty'] for r in g]==[1,1]
assert [(r['Mark'],r['Horizontal OAL'],r['Left EXT']) for r in g]==[('G1','82\'-6 1/2"','-4 1/2"'),('G2','82\'-7"','-4"')]
left=[r for r in entries('Girder Section Assignments') if r['End']=='Left']
assert [(r['Revision'],r['Follow updates'],r['EXT resolved']) for r in left]==[('r2','True','-4 1/2"'),('r1','False','-4"')]
assert w.sheetnames[0]=='Joist BOM Print' and w['Joist BOM Print']['E9'].value=='=SUM(E6:E8)'
assert load_workbook(f,data_only=True)['Joist BOM Print']['E9'].value==3
books.append(dict(file=f.name,sha256=sha(f),status='passed',checks='exact rules, beam fields, following/fixed revision and split girder quantities/OAL, cached joist SUM'))
f=folder/'charlotte-sample-bom.xlsx';w=load_workbook(f,data_only=False);s=w['Joist BOM Print'];cached=load_workbook(f,data_only=True)
source=Path('research/benchmarks/charlotte-observed.json');fixture=json.loads(source.read_text())
assert s.max_row==24 and s.max_column==23 and s.freeze_panes=='A6'
assert s.page_setup.orientation=='landscape' and s.page_setup.fitToWidth==1
assert s['A5'].value=='01' and s['A5'].data_type=='s'
assert [s.cell(i,6).value for i in range(6,24)]==[r['mark'] for r in fixture['rows']]
for i,r in enumerate(fixture['rows'],6):
    assert s.cell(i,1).value==s.cell(i,5).value==r['quantity']
    assert s.cell(i,7).value==r['designation']
    for col,key in [(9,'extension_left'),(10,'reference_length'),(11,'extension_right'),(22,'overall_length')]:
        assert inches(s.cell(i,col).value)==inches(r[key]),(i,col)
    for side,cols in [('left_detail',[12,13,16,18,20]),('right_detail',[14,15,17,19,21])]:
        for col,key in zip(cols,['type','clearance','bearing_depth','shoe_hole','bottom_chord_extension']):
            actual=s.cell(i,col).value;want=r[side][key]
            if want is None:assert actual=='----'
            elif key=='type':assert actual==want
            else:assert inches(actual)==inches(want),(i,col,actual,want)
    actual=s.cell(i,23).value.replace('(','').replace(')','').split(', ')
    assert actual==r['note_codes']
assert s['E24'].value=='=SUM(E6:E23)' and cached['Joist BOM Print']['E24'].value==91
notes={r[0]:r[3] for r in list(w['Note Library'].values)[1:]}
assert notes==fixture['note_definitions'] and len(notes)==14 and 'DT' not in notes
books.append(dict(file=f.name,sha256=sha(f),status='passed',rows=18,quantity=91,note_definitions=14,benchmark_sha256=sha(source),checks='all printed end columns, signed lengths, note codes, natural mark order, numeric quantities, unknowns and cached SUM'))
report=dict(status='passed',samples=results,workbooks=books,windows_ui='not run',autocad_acceptance='not run',engineering_approval='not claimed')
a.output.write_text(json.dumps(report,indent=2)+'\n');print('PASS: 2 native DWGs and 2 workbooks; exact beam metadata/rules and all 18 Charlotte BOM rows (91 joists), end fields and 14 note definitions.')
