#!/usr/bin/env python3
"""Render schedule entities from an independent LibreDWG JSON read, for visual QA.
This is a geometry/font approximation, not an AutoCAD or WPF screenshot.
"""
from pathlib import Path
import argparse, json, math
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--source',type=Path,default=Path('outputs/dwg-v14/validation/deliverables-lower-roof.json'))
parser.add_argument('--output',type=Path,default=Path('outputs/v14-verification'))
parser.add_argument('--font',type=Path,default=Path('/System/Library/Fonts/Supplemental/Courier New.ttf'))
args=parser.parse_args()
objects=json.loads(args.source.read_text())['OBJECTS']
args.output.mkdir(exist_ok=True,parents=True)
scale,padding=3,24
for kind,filename in [('NoteSchedule','note-schedule'),('EndDetailSchedule','end-detail-schedule'),('JoistSchedule','joist-schedule')]:
    selected=[o for o in objects if any(e.get('value')==kind for e in o.get('eed',[]))]
    lines=[o for o in selected if o.get('entity')=='LINE']
    labels=[o for o in selected if o.get('entity')=='TEXT']
    assert lines and labels,kind
    points=[o[p] for o in lines for p in ('start','end')]
    left,right=min(p[0] for p in points),max(p[0] for p in points)
    bottom,top=min(p[1] for p in points),max(p[1] for p in points)
    def xy(p): return ((p[0]-left)*scale+padding,(top-p[1])*scale+padding)
    im=Image.new('RGB',(math.ceil((right-left)*scale)+padding*2,math.ceil((top-bottom)*scale)+padding*2),'white')
    draw=ImageDraw.Draw(im)
    for o in lines: draw.line([xy(o['start']),xy(o['end'])],fill='#404040',width=1)
    for o in labels:
        # CAD text height is capital height, while FreeType's size is an em size.
        probe=ImageFont.truetype(str(args.font),1000)
        cap=probe.getbbox('H',anchor='ls')
        em=o['height']*scale*1000/(cap[3]-cap[1])
        font=ImageFont.truetype(str(args.font),round(em))
        draw.text(xy(o['ins_pt']),o['text_value'],font=font,fill='#101010',anchor='ls')
    path=args.output/(filename+'.png');im.save(path)
    print(path,im.size,len(labels),'text entities')
