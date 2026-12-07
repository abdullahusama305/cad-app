#!/usr/bin/env python3
"""Independent decimal slope/skew reconciliation and decoded DWG detail rendering."""
import argparse, hashlib, json, math, re
from decimal import Decimal as D, localcontext, ROUND_HALF_UP
from pathlib import Path
import openpyxl
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
a=parser.parse_args(); folder=a.directory; output=a.output; output.mkdir(parents=True,exist_ok=True)
stem='slope-skew-workflow-demo'
p=json.loads((folder/(stem+'.joist.json')).read_text(),parse_float=D)
cad=json.loads((folder/'validation'/(stem+'.json')).read_text()); objects=cad['OBJECTS']; handles={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space'); model=[handles[h[-1]] for h in block['entities']]
supports={s['Id']:s for s in p['Supports']}
def pt(p):return tuple(D(p[k]['Inches']) for k in ('X','Y'))
def near(a,b):assert math.isclose(float(a),float(b),abs_tol=1e-8),(a,b)
def q(v,n=6):return v.quantize(D(10)**-n,rounding=ROUND_HALF_UP)
def bearing(at):
    s=supports[at['SupportId']]; start,end=pt(s['Start']),pt(s['End']); dx,dy=(e-c for c,e in zip(start,end))
    if at.get('DistanceFromStart') is not None:
        station=D(at['DistanceFromStart']['Inches']); length=q((dx*dx+dy*dy).sqrt())
        if station==0:return start
        if station==length:return end
        return tuple(c+q((e-c)*station/length) for c,e in zip(start,end))
    return tuple(c+(e-c)*D(at['Position']) for c,e in zip(start,end))
def tagged(o,id):return any(e.get('value')==id for e in o.get('eed',[]))
w=openpyxl.load_workbook(folder/(stem+'.xlsx')); data=list(w['Slope and Skew'].values)
rows={r[0]:dict(zip(data[1],r)) for r in data[2:]}; assert len(rows)==len(p['Joists'])==8
results=[]
with localcontext() as ctx:
    ctx.prec=60
    for j in p['Joists']:
        d=j['Definition']; g=d['SlopeGeometry']; row=rows[j['Id']]; start,end=map(bearing,(j['Placement']['Start'],j['Placement']['End']))
        dx,dy=(e-c for c,e in zip(start,end)); plan=q((dx*dx+dy*dy).sqrt()); assert plan==D(d['ReferenceLength']['Inches'])
        rise=D(g['Rise']['Inches']); ext1=D(d['Left']['TopExtension']['Inches']); ext2=D(d['Right']['TopExtension']['Inches']); overall=plan+ext1+ext2
        ratio=rise/plan; true=(plan*plan+rise*rise).sqrt()
        expected={'Plan reference inches':plan,'Plan overall inches':overall,'Rise inches':rise,'Slope in per ft':q(rise*12/plan,12),'Sloped reference inches':q(true),'Sloped overall inches':q(overall*true/plan),'Start tip elevation inches':q(-ext1*ratio),'End tip elevation inches':q(rise+ext2*ratio)}
        for label,side,at in [('Start','Left',j['Placement']['Start']),('End','Right',j['Placement']['End'])]:
            s=supports[at['SupportId']]; a1,a2=pt(s['Start']),pt(s['End']); sx,sy=(e-c for c,e in zip(a1,a2)); skew=q((dx*sx+dy*sy)/(dx*sy-dy*sx),12)
            assert skew==D(d['EndSkew'][side+'Ratio'])
            run=g.get(side+'SeatRun'); width=g.get(side+'SeatWidth')
            expected.update({label+' skew ratio':skew,label+' seat run inches':D(run['Inches']) if run else None,label+' seat width inches':D(width['Inches']) if width else None,label+' seat fall inches':q(D(run['Inches'])*ratio) if run else None,label+' skew offset inches':q(D(width['Inches'])*skew) if width else None})
        for key,value in expected.items():
            if value is None:assert row[key] in (None,''),(key,row[key])
            else:assert D(str(row[key]))==value,(j['PieceMark'],key,row[key],value)
        lines=[o for o in model if tagged(o,j['Id']) and o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']=='JOISTS']; assert len(lines)==1
        for key,point in [('start',start),('end',end)]:
            for i in range(2):near(lines[0][key][i],point[i])
        assert any(tagged(o,j['Id']) and o.get('entity')=='TEXT' and o['text_value'].startswith('RISE ') for o in model)
        results.append({'mark':j['PieceMark'],'plan_inches':str(plan),'rise_inches':str(rise),'sloped_inches':str(q(true))})
    markups=[t for t in p['Annotations'] if t['Kind']==18]; assert len(markups)==2
    for t in markups:
        j=next(j for j in p['Joists'] if j['Id']==t['Members'][0]); d=j['Definition']; row=rows[j['Id']]
        exported=[o for o in model if tagged(o,t['Id'])]; line=next(o for o in exported if o.get('entity')=='LINE')
        x,y=pt(t['Start']); ext1=D(d['Left']['TopExtension']['Inches']); ext2=D(d['Right']['TopExtension']['Inches']); plan=D(row['Plan reference inches'])
        for key,expected in [('start',(x-ext1,y+D(str(row['Start tip elevation inches'])))),('end',(x+plan+ext2,y+D(str(row['End tip elevation inches']))))]:
            for i in range(2):near(line[key][i],expected[i])
        dims=[o['act_measurement'] for o in exported if o.get('entity')=='DIMENSION_LINEAR']; assert len(dims)==2
        for actual,expected in zip(dims,(plan,plan+ext1+ext2)):near(actual,expected)
        assert any(o.get('entity')=='TEXT' and 'Sloped REF' in o['text_value'] for o in exported)
sha=lambda suffix:hashlib.sha256((folder/(stem+suffix)).read_bytes()).hexdigest()
report=dict(status='passed',members=len(results),diagrams=2,workbook_sheets=len(w.sheetnames),rows=results,project_sha256=sha('.joist.json'),workbook_sha256=sha('.xlsx'),dwg_sha256=sha('.dwg'),checks=['60-digit decimal plan/sloped lengths','signed rise, extensions and tip elevations','seat run fall and bearing skew offsets','native plan endpoints and labels','native sloped diagram endpoints and projected dimensions'])
(output/'independent-slope-skew-check.json').write_text(json.dumps(report,indent=2)+'\n')
# Render the two details directly from independently decoded DWG entities.
for index,a in enumerate(markups,1):
    selected=[o for o in model if tagged(o,a['Id'])]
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
    im.save(output/f'slope-skew-{index}.png')
print('PASS: 8 members and 2 slope/skew diagrams reconcile against independent decimal calculations and native DWG entities')
