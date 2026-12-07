#!/usr/bin/env python3
"""Independently check V31 native section labels and raw/resolved workbook fields."""
import argparse,hashlib,json,math
from pathlib import Path
from collections import Counter
from openpyxl import load_workbook
from native_style_checks import style_argument,fixed_layers,fixed_text,resolved_lineweight
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v41/smart-sections'))
parser.add_argument('--output',type=Path,default=Path('outputs/v41-verification/smart-section-check.json'))
style_argument(parser)
a=parser.parse_args();folder=a.directory;sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest();results=[]
checks=json.loads((folder/'validation/independent-checks.json').read_text());assert len(checks)==2
for check in checks:
    file=folder/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
    data=json.loads((folder/'validation'/(file.stem+'.json')).read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[handles[h[-1]] for h in block['entities']]
    def role(o,name):return any(x.get('value')==name for x in o.get('eed',[]))
    labels=[o for o in model if role(o,'SmartSectionEndLabel')]
    assert len(labels)==6 and all(o['entity']=='TEXT' for o in labels)
    assert [o['text_value'] for o in labels]==['1']*5+['2']
    assert [o['ins_pt'] for o in labels]==[[94,18],[94,462],[294,18],[294,462],[494,18],[494,462]]
    assert all(math.isclose(o['rotation'],math.pi/2,abs_tol=1e-8) and o['height']==6 for o in labels)
    assert all(handles[o['layer'][-1]]['name']=='MEMBER_LABELS' for o in labels)
    if a.style=='fixed-v41':fixed_layers(objects,['MEMBER_LABELS','JOISTS']);fixed_text(labels)
    else:assert handles[labels[0]['layer'][-1]]['color']['rgb']=='c3000007'
    lines=[o for o in model if role(o,'JoistReferenceLine')];assert len(lines)==3
    assert [o['start'] for o in lines]==[[100,0,0],[300,0,0],[500,0,0]]
    assert [o['end'] for o in lines]==[[100,480,0],[300,480,0],[500,480,0]]
    if a.style=='fixed-v41':assert all(resolved_lineweight(o,handles)==11 for o in lines), 'Joists must use 0.50 mm.'
    results.append(dict(file=file.name,sha256=sha(file),status='passed',native_section_labels=6,exact_positions_rotation_height_color='passed',full_size_reference_lines=3,style_contract=a.style))
bookfile=folder/'smart-sections.xlsx';book=load_workbook(bookfile,data_only=False)
def entries(name):
    rows=list(book[name].values);return [dict(zip(rows[1],r)) for r in rows[2:]]
profiles=entries('Smart Sections');assignments=entries('Smart Section Assignments');assert len(profiles)==4 and len(assignments)==6
assert Counter((r['Library'],r['Family']) for r in profiles)=={('1','K'):1,('1','LH'):1,('2','K'):1,('2','LH'):1}
for r in profiles:
    assert r['Revision']=='r1' and r['Current']=='True' and r['Type']=='F'
    assert r['BD']==('2 1/2"' if r['Family']=='K' else '5"')
    if r['Library']=='1':assert r['Picture']=='600' and r['Bearing']=='Beam' and r['EXT input']=='1 1/2"' and r['SH input']=='1 1/2"' and not r['BCX input'] and r['Min Clear']==('4"' if r['Family']=='K' else '5"')
    else:assert r['Picture']=='607' and r['Bearing']=='Column' and r['EXT input']=='0 1/2"' and r['BCX input']=='1 1/2"' and r['SH input']==('2 1/2"' if r['Family']=='K' else '3 1/2"') and r['Min Clear']==('4"' if r['Family']=='K' else '6"')
for r in assignments:
    assert r['Plan']=='Demo' and r['Revision']=='r1' and r['Family']==('LH' if r['Mark']=='J2' else 'K')
    assert r['BD']==('5"' if r['Mark']=='J2' else '2 1/2"') and r['Follow updates']==('False' if r['Mark']=='J3' else 'True')
    if r['Mark']=='J3' and r['End']=='Right':assert r['Library']=='2' and r['Picture']=='607' and r['Face distance']=='3"' and r['EXT resolved']=='-3 1/2"' and r['SH resolved']=='5 1/2"' and r['BCX resolved']=='4 1/2"'
    else:assert r['Library']=='1' and r['Picture']=='600' and not r['Face distance'] and r['EXT resolved']=='1 1/2"' and r['SH resolved']=='1 1/2"' and not r['BCX resolved']
bom=list(book['Joist BOM'].values);assert len(bom)==6
assert [r[0] for r in bom[3:]]==['J1','J2','J3'] and sum(r[1] for r in bom[3:])==3
assert [r[6] for r in bom[3:]]==['40\'-3"','40\'-3"','39\'-10"']
assert all(c.data_type!='f' for name in ('Smart Sections','Smart Section Assignments') for row in book[name] for c in row)
report=dict(status='passed',samples=results,workbooks=[dict(file=bookfile.name,sha256=sha(bookfile),status='passed',family_rows=4,assigned_ends=6,bom_rows=3,raw_resolved_values_quantity_lengths='passed')],windows_ui='not run',autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n');print('PASS: 2 native DWGs, 6 exact section labels each; 4 family rows, 6 assigned ends and 3 BOM lengths/quantities independently checked.')
