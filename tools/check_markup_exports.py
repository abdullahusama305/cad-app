#!/usr/bin/env python3
"""Reconcile V17 detail anchors/dimensions and render independent DWG entities."""
import argparse, hashlib, json, math, re
from decimal import Decimal
from fractions import Fraction
from pathlib import Path
import openpyxl
from PIL import Image,ImageDraw,ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v17'))
parser.add_argument('--output',type=Path,default=Path('outputs/v17-verification'))
parser.add_argument('--stem',default='markup-workflow-demo')
parser.add_argument('--prefix',default='markup')
args=parser.parse_args(); folder=args.directory; output=args.output; stem=args.stem
p=json.loads((folder/(stem+'.joist.json')).read_text(),parse_float=Decimal)
cad=json.loads((folder/'validation'/(stem+'.json')).read_text()); objects=cad['OBJECTS']; handles={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space'); model=[handles[h[-1]] for h in block['entities']]
members={s['Id']:s for s in p['Supports']}; joists={j['Id']:j for j in p['Joists']}
def pt(p): return tuple(Decimal(p[k]['Inches']) for k in ('X','Y'))
def bearing(a):
    s=members[a['SupportId']]; x,y=pt(s['Start']),pt(s['End'])
    if a.get('DistanceFromStart') is not None:
        d=Decimal(a['DistanceFromStart']['Inches']); return tuple(c+d*(1 if e>c else -1 if e<c else 0) for c,e in zip(x,y))
    return tuple(c+(e-c)*Decimal(a['Position']) for c,e in zip(x,y))
def anchor(a):
    off=pt(a['Position']); id=a.get('MemberId')
    if id is None: return off
    if id in members: start,end=pt(members[id]['Start']),pt(members[id]['End'])
    else: start,end=bearing(joists[id]['Placement']['Start']),bearing(joists[id]['Placement']['End'])
    at=start if a['Location']==0 else end if a['Location']==2 else tuple((s+e)/2 for s,e in zip(start,end))
    return tuple(v+d for v,d in zip(at,off))
def eed(o,id): return any(e.get('value')==id for e in o.get('eed',[]))
def near(a,b): assert math.isclose(float(a),float(b),abs_tol=1e-8),(a,b)
def inches(text):
    text=str(text).strip(); sign=-1 if text.startswith('-') else 1; text=text.lstrip('-'); feet=Fraction(0)
    if "'" in text: a,text=text.split("'",1); feet=Fraction(a)*12; text=text.lstrip('- ')
    return sign*(feet+sum((Fraction(v) for v in text.rstrip('"').split()),Fraction(0)))
wb=openpyxl.load_workbook(folder/(stem+'.xlsx'),data_only=False)
data=list(wb['Detail References'].values); rows=[dict(zip(data[1],r)) for r in data[2:] if any(v is not None for v in r)]
count=0; measurements=[]; markups=[a for a in p['Annotations'] if a['IsDetailMarkup']]
assert len(markups)==5 and len(wb.sheetnames)==14
for a in markups:
    exported=[o for o in model if eed(o,a['Id'])]; excel=[r for r in rows if r['Annotation ID']==a['Id']]
    assert len(excel)==max(1,len(a['DetailAnchors']))
    for i,t in enumerate(a['DetailAnchors']):
        expected=anchor(t); r=excel[i]
        assert (inches(r['Resolved X']),inches(r['Resolved Y']))==expected
        assert (inches(r['Input X / offset']),inches(r['Input Y / offset']))==pt(t['Position'])
        if t.get('MemberId') in joists: assert joists[t['MemberId']]['PieceMark'] in r['Linked member']
        count+=1
    if a['Kind']==17:
        first,second=map(anchor,a['DetailAnchors']); axis=a['DimensionDirection']; expected=abs(second[axis]-first[axis]); d=next(o for o in exported if o.get('entity')=='DIMENSION_LINEAR')
        near(d['act_measurement'],expected)
        for i in range(2): near(d['xline1_pt'][i],first[i]); near(d['xline2_pt'][i],second[i])
        line=pt(a['Start']); near(d['def_pt'][1-axis],line[1-axis]); assert inches(excel[0]['Measurements'])==expected; measurements.append(str(expected))
    elif a['Kind']==16:
        assert len([o for o in exported if o.get('entity')=='ARC'])==2
        assert {a['DetailNumber'],a['SheetReference']}=={o['text_value'] for o in exported if o.get('entity')=='TEXT'}
    elif a['Kind']==15:
        texts=[o['text_value'] for o in exported if o.get('entity')=='TEXT']; assert a['Text'].splitlines()[0] in texts and a['Text'].splitlines()[1] in texts
        assert any(joists[a['Members'][0]]['PieceMark'] in t for t in texts)
    elif a['Kind']==18:
        j=joists[a['Members'][0]]; d=j['Definition']; span=Decimal(d['ReferenceLength']['Inches']); oal=span+Decimal(d['Left']['TopExtension']['Inches'])+Decimal(d['Right']['TopExtension']['Inches'])
        native=[o for o in exported if o.get('entity')=='DIMENSION_LINEAR']; assert len(native)==2
        near(native[0]['act_measurement'],span); near(native[1]['act_measurement'],oal)
assert count==6 and len(rows)==7
# Check the stored styles and generated blocks, independently of app read-back.
scale=json.loads((folder/'export-reports.json').read_text())[stem]['ScaleDenominator']
for d in (o for o in model if o.get('entity')=='DIMENSION_LINEAR'):
    style=handles[d['dimstyle'][-1]]; near(style['DIMSCALE'],1); near(style['DIMTXT'],.1*scale)
    entities=[handles[h[-1]] for h in handles[d['block'][-1]]['entities']]
    texts=[o for o in entities if o.get('entity')=='MTEXT']; assert texts
    for t in texts:
        near(t['text_height'],.1*scale)
        near(t['x_axis_dir'][0],math.cos(d['dim_rotation'])); near(t['x_axis_dir'][1],math.sin(d['dim_rotation']))
        clearance=t['ins_pt'][1]-d['def_pt'][1] if d['dim_rotation']==0 else d['def_pt'][0]-t['ins_pt'][0]
        near(clearance,style['DIMGAP']+t['text_height']/2)
    if style['name']=='JD_DETAIL':
        assert style['DIMSE1']==style['DIMSE2']==0
        assert sum(o.get('entity')=='LINE' for o in entities)>=3
def sha(suffix): return hashlib.sha256((folder/(stem+suffix)).read_bytes()).hexdigest()
result=dict(status='passed',annotations=5,anchors=count,projected_measurements=measurements,workbook_sheets=14,project_sha256=sha('.joist.json'),dwg_sha256=sha('.dwg'),workbook_sha256=sha('.xlsx'),checks=['exact resolved anchors and offsets','actual dimension extension origins and projected measurements','detail bubble arcs and sheet references','separate multiline leader entities','live joist end dimensions and marks','model-sized dimension block text and extension visibility'])
(output/('independent-'+args.prefix+'-check.json')).write_text(json.dumps(result,indent=2)+'\n')

# Render each new annotation from independently decoded entities and dimension blocks.
for index,a in enumerate(markups,1):
    selected=[o for o in model if eed(o,a['Id'])]
    for d in list(selected):
        if d.get('entity')=='DIMENSION_LINEAR':
            selected.extend(handles[h[-1]] for h in handles[d['block'][-1]].get('entities',[]))
    lines=[o for o in selected if o.get('entity')=='LINE']; labels=[o for o in selected if o.get('entity')=='TEXT']+[dict(o,text_value=o['text'],height=o['text_height']) for o in selected if o.get('entity')=='MTEXT']; arcs=[o for o in selected if o.get('entity')=='ARC']; solids=[o for o in selected if o.get('entity')=='SOLID']
    points=[o[k] for o in lines for k in ('start','end')]+[o['ins_pt'] for o in labels]
    for o in arcs: points.extend([[o['center'][0]-o['radius'],o['center'][1]-o['radius']],[o['center'][0]+o['radius'],o['center'][1]+o['radius']]])
    # Include text width and height using the chosen render font for a readable crop.
    fontpath='/System/Library/Fonts/Supplemental/Courier New.ttf'; scale=2
    fonts={id(o):ImageFont.truetype(fontpath,max(1,round(o['height']*scale/.6))) for o in labels}
    tiles={}
    for o in labels:
        if o.get('entity')=='MTEXT':
            # Display stacked fractions inline; honor native text direction. This
            # is a geometry preview, not an AutoCAD font/MTEXT layout engine.
            text=re.sub(r'\\S([^;]+);',r' \1',o['text_value'])
            text=re.sub(r'\\[AH][^;]*;','',text).replace('{','').replace('}','')
            box=fonts[id(o)].getbbox(text); tile=Image.new('RGBA',(box[2]-box[0]+4,box[3]-box[1]+4))
            ImageDraw.Draw(tile).text((2-box[0],2-box[1]),text,font=fonts[id(o)],fill='#202020')
            direction=o['x_axis_dir']; tile=tile.rotate(math.degrees(math.atan2(direction[1],direction[0])),expand=True,resample=Image.Resampling.BICUBIC)
            tiles[id(o)]=tile; x,y=o['ins_pt'][:2]
            points.extend([[x-tile.width/(2*scale),y-tile.height/(2*scale)],[x+tile.width/(2*scale),y+tile.height/(2*scale)]])
        else: points.append([o['ins_pt'][0]+fonts[id(o)].getlength(o['text_value'])/scale,o['ins_pt'][1]+o['height']*2])
    left,right=min(v[0] for v in points),max(v[0] for v in points); bottom,top=min(v[1] for v in points)-12,max(v[1] for v in points)+12
    margin=24; im=Image.new('RGB',(int((right-left)*scale)+2*margin,int((top-bottom)*scale)+2*margin),'white'); draw=ImageDraw.Draw(im)
    def xy(v): return (margin+(v[0]-left)*scale,margin+(top-v[1])*scale)
    for o in lines: draw.line([xy(o['start']),xy(o['end'])],fill='#444444',width=1)
    for o in arcs:
        angles=[o['start_angle']+(o['end_angle']-o['start_angle'] if o['end_angle']>o['start_angle'] else o['end_angle']-o['start_angle']+2*math.pi)*n/60 for n in range(61)]
        draw.line([xy([o['center'][0]+o['radius']*math.cos(t),o['center'][1]+o['radius']*math.sin(t)]) for t in angles],fill='#444444',width=1)
    for o in solids: draw.polygon([xy(o['corner'+str(i)]) for i in range(1,5)],fill='#444444')
    for o in labels:
        if id(o) in tiles:
            tile=tiles[id(o)]; x,y=xy(o['ins_pt']); im.paste(tile,(round(x-tile.width/2),round(y-tile.height/2)),tile)
        else: draw.text(xy(o['ins_pt']),o['text_value'],font=fonts[id(o)],fill='#202020',anchor='ls')
    im.save(output/f'{args.prefix}-{index}.png')
print('PASS: five detail annotations, six exact anchors, native dimensions, callout arcs and 14-sheet workbook reconcile')
