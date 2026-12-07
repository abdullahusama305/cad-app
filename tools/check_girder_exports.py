#!/usr/bin/env python3
"""Reconcile V16 girder records against openpyxl and independent LibreDWG output."""
import argparse, hashlib, json, math
from collections import Counter
from decimal import Decimal
from fractions import Fraction
from pathlib import Path
import openpyxl
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v16'))
parser.add_argument('--output',type=Path,default=Path('outputs/v16-verification'))
args=parser.parse_args(); folder=args.directory; output=args.output
stem='girder-workflow-demo'
p=json.loads((folder/(stem+'.joist.json')).read_text(),parse_float=Decimal)
cad=json.loads((folder/'validation'/(stem+'.json')).read_text())
objects=cad['OBJECTS']; handles={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
model=[handles[h[-1]] for h in block['entities']]
def eed(o,value): return any(e.get('value')==value for e in o.get('eed',[]))
def near(a,b): assert math.isclose(float(a),float(b),abs_tol=1e-8),(a,b)
def coord(v): return tuple(Decimal(v[k]['Inches']) for k in ('X','Y'))
def inches(text):
    text=str(text).strip(); sign=-1 if text.startswith('-') else 1; text=text.lstrip('-'); feet=Fraction(0)
    if "'" in text:
        a,text=text.split("'",1); feet=Fraction(a)*12; text=text.lstrip('- ')
    return sign*(feet+sum((Fraction(v) for v in text.rstrip('"').split()),Fraction(0)))
def rows(sheet):
    data=list(sheet.values); return [dict(zip(data[1],row)) for row in data[2:] if any(v is not None for v in row)]
wb=openpyxl.load_workbook(folder/(stem+'.xlsx'),data_only=False)
bom=rows(wb['Girder BOM']); panels=rows(wb['Girder Panels'])
girders=[s for s in p['Supports'] if s.get('GirderDetail')]
assert {r['Mark']:r['Qty'] for r in bom}==Counter(s['GirderMark']['PieceMark'] for s in girders)
assert all(isinstance(r['Qty'],int) for r in bom)
count=0
for s in girders:
    d=s['GirderDetail']; mark=s['GirderMark']['PieceMark']; r=next(r for r in bom if r['Mark']==mark)
    start,end=coord(s['Start']),coord(s['End']); span=sum(abs(b-a) for a,b in zip(start,end))
    assert r['Designation']==s['Section'] and inches(r['Depth'])==Fraction(d['Depth']['Inches'])
    assert inches(r['Reference span'])==span
    assert inches(r['Horizontal OAL'])==span+Decimal(d['Left']['TopExtension']['Inches'])+Decimal(d['Right']['TopExtension']['Inches'])
    for side in ('Left','Right'):
        assert r[side+' type']==d[side]['SeatType']
        for col,key in [('EXT','TopExtension'),('C','Clearance'),('BD','BearingDepth'),('SH','SeatHole'),('BCX','BottomChordExtension')]:
            value=d[side].get(key); cell=r[side+' '+col]
            assert inches(cell)==Fraction(value['Inches']) if value else cell in (None,'')
    ticks=[o for o in model if o.get('entity')=='LINE' and eed(o,s['Id']) and eed(o,'GirderPanel')]
    assert len(ticks)==len(d['Panels'])
    for t in d['Panels']:
        dist=Decimal(t['Station']['Inches']); expected=tuple(a+dist*(1 if b>a else -1 if b<a else 0) for a,b in zip(start,end))
        matches=[o for o in ticks if all(abs(float(v)-(o['start'][i]+o['end'][i])/2)<1e-8 for i,v in enumerate(expected))]
        assert len(matches)==1
        row=next(r for r in panels if (r['Plan'],r['Support'],r['Panel'])==(s['PlanId'],s['Name'],t['Tag']))
        assert row['Mark']==mark and inches(row['Station from start'])==dist
        assert (inches(row['Plan X']),inches(row['Plan Y']))==expected
        for col,key in [('Total kips','TotalKips'),('Live kips','LiveKips')]:
            assert Decimal(str(row[col]))==Decimal(t[key]) if t[key] is not None else row[col] in (None,'')
        count+=1
    diagram=next(a for a in p['Annotations'] if a['Kind']==14 and a['Members']==[s['Id']])
    labels=[o['text_value'] for o in model if o.get('entity')=='TEXT' and eed(o,diagram['Id'])]
    assert any(mark+' — '+s['Section'] in t for t in labels)
    assert any('START: EXT ' in t for t in labels) and any('END: EXT ' in t for t in labels)
    for t in d['Panels']:
        assert t['Tag'] in labels
        assert 'TL '+(str(t['TotalKips']) if t['TotalKips'] is not None else '—') in labels
assert count==len(panels)==36
history=rows(wb['Issue History'])
for issue in p['Issues']:
    archived=json.loads(issue['SnapshotJson'],parse_float=Decimal)
    for s in archived['Supports']:
        r=next(r for r in history if r['Revision']==issue['Revision'] and r['Member ID']==s['Id'])
        assert r['Issued mark']==s['GirderMark']['PieceMark'] and r['Signature']==s['GirderMark']['Signature']
assert cad['SummaryInfo']['TITLE']==p['ProjectName']
def sha(suffix): return hashlib.sha256((folder/(stem+suffix)).read_bytes()).hexdigest()
result=dict(status='passed',girders=len(girders),panel_records=count,reference_diagrams=2,workbook_sheets=len(wb.sheetnames),project_sha256=sha('.joist.json'),dwg_sha256=sha('.dwg'),workbook_sha256=sha('.xlsx'),checks=['mark quantities and exact end values','blank versus numeric loads','all plan panel stations','live diagram marks and load labels','archived girder signatures','original summary title'])
(output/'independent-girder-check.json').write_text(json.dumps(result,indent=2)+'\n')

# Geometry/text approximation from independent CAD entities, not an AutoCAD screenshot.
selected=[o for o in model if eed(o,'GirderElevation') or eed(o,'GirderSchedule')]
lines=[o for o in selected if o.get('entity')=='LINE']; labels=[o for o in selected if o.get('entity')=='TEXT']
for kind,name in [('GirderElevation','girder-reference-diagrams'),('GirderSchedule','girder-schedule')]:
    a=[o for o in lines if eed(o,kind)]; b=[o for o in labels if eed(o,kind)]
    points=[o[k] for o in a for k in ('start','end')]+[o['ins_pt'] for o in b]
    left,right=min(v[0] for v in points),max(v[0] for v in points); bottom,top=min(v[1] for v in points),max(v[1] for v in points)+8
    scale=2; margin=24
    im=Image.new('RGB',(int((right-left)*scale)+margin*2+180,int((top-bottom)*scale)+margin*2),'white'); draw=ImageDraw.Draw(im)
    def xy(v): return (margin+(v[0]-left)*scale,margin+(top-v[1])*scale)
    for o in a: draw.line([xy(o['start']),xy(o['end'])],fill='#444444',width=1)
    for o in b:
        font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Courier New.ttf',round(o['height']*scale/0.6))
        draw.text(xy(o['ins_pt']),o['text_value'],font=font,fill='#202020',anchor='ls')
    im.save(output/(name+'.png'))
print('PASS: 2 girders, 36 exact panel stations, end details, recorded loads, issued history and DWG/Excel reconcile')
