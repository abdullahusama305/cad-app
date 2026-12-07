#!/usr/bin/env python3
"""Independent V27 title-block / ATTRIB / unit-conversion and combined BOM checks."""
import argparse,hashlib,json,math
from pathlib import Path
from openpyxl import load_workbook
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--directory',default='outputs/dwg-v27',type=Path);parser.add_argument('--output',default='outputs/v27-verification/transfer-check.json',type=Path);args=parser.parse_args();folder=args.directory
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
near=lambda a,b:math.isclose(a,b,abs_tol=1e-6)
checks=json.loads((folder/'validation/independent-checks.json').read_text());assert len(checks)==6
results=[]
for check in checks:
    path=folder/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(path)
    objects=json.loads((folder/'validation'/(path.stem+'.json')).read_text())['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    paper=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Paper_Space')
    inserts=[handles[h[-1]] for h in paper['entities'] if handles[h[-1]].get('entity')=='INSERT'];assert len(inserts)==1
    insert=inserts[0];block=handles[insert['block_header'][-1]];metric=path.name.startswith('Metric');scale=1/25.4 if metric else 1
    assert block['name']==('AlternateTitle' if path.name.startswith('Alternate') else 'StudyTitle')
    assert all(near(s,scale) for s in insert['scale'])
    assert all(near(s,t) for s,t in zip(insert['ins_pt'],[2,3,0]))
    children=[handles[h[-1]] for h in block['entities']];lines=[o for o in children if o.get('entity')=='LINE'];assert len(lines)==4
    def world(pt):return [(pt[i]-block['base_pt'][i])*scale+insert['ins_pt'][i] for i in range(3)]
    starts=sorted(world(line['start']) for line in lines)
    assert all(all(near(a,b) for a,b in zip(p,q)) for p,q in zip(starts,[[.25,.25,0],[.25,23.75,0],[35.75,.25,0],[35.75,23.75,0]]))
    nested=[o for o in children if o.get('entity')=='INSERT'];assert len(nested)==1
    nested_block=handles[nested[0]['block_header'][-1]];assert nested_block['name']=='JD_TEMPLATE_StudyLogo'
    circle=next(handles[h[-1]] for h in nested_block['entities'] if handles[h[-1]].get('entity')=='CIRCLE');assert near(circle['radius']*scale,.15)
    attributes={handles[h[-1]]['tag']:handles[h[-1]] for h in insert['attribs']};assert len(attributes)==8
    assert attributes['PROJECT']['text_value']=='Combined marking and template study'
    assert attributes['SHEET']['text_value']=='J1' and attributes['CUSTOM']['text_value']=='V27 TEST TEMPLATE'
    assert attributes['TITLE']['text_value']=='JOIST AND GIRDER PLAN'
    for i,tag in enumerate(['PROJECT','TITLE','SHEET','CUSTOM','FOR_APPROVAL','NOT_FOR_FIELD_USE','PAGE','PAGES']):
        a=attributes[tag];assert near(a['ins_pt'][0],.5+4*i) and near(a['ins_pt'][1],.7) and near(a['height'],.1)
        assert a['keep_duplicate_records']==0 and a['style'][-1] in handles
        assert handles[a['style'][-1]]['object']=='STYLE'
    results.append(dict(file=path.name,sha256=sha(path),status='passed',title_block=block['name'],native_attributes=len(attributes),nested_circles=1,unit_conversion='mm to inches' if metric else 'inches',border_inches=[.25,.25,35.75,23.75],attribute_positions_and_styles='passed'))
p=folder/'combined-marked.xlsx';w=load_workbook(p,data_only=False)
joists=list(w['Joist BOM'].values)[3:];girders=list(w['Girder BOM'].values)[2:]
assert sum(r[1] for r in joists)==18 and len(joists)==8
assert len(girders)==1 and girders[0][:3]==('G1',2,'TEST GIRDER')
assert not set(r[0] for r in joists)&set(r[0] for r in girders)
assert not any(c.data_type=='e' for sheet in w for row in sheet for c in row)
book=dict(file=p.name,sha256=sha(p),status='passed',joists=18,joist_groups=8,girders=2,girder_groups=1)
w.close();report=dict(status='passed',samples=results,workbooks=[book],windows_ui='not run',autocad_acceptance='not run')
args.output.write_text(json.dumps(report,indent=2)+'\n')
print('PASS: six native template DWGs, correct nested blocks, eight attributes, styles and inch/mm paper geometry.')
print('PASS: combined workbook has 18 joists in eight groups and two girders in one group, with distinct marks.')
