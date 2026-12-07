#!/usr/bin/env python3
"""Create source-hash-bound preview contact sheets; does not claim visual review occurred."""
import hashlib,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
OUT=Path(__file__).resolve().parent
SAMPLES=OUT.parent/'dwg-v40'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def font(size):
    try:return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',size)
    except OSError:return ImageFont.load_default()
features=json.loads((OUT/'v40-video-features-check.json').read_text())
books={r['file']:r['sha256'] for r in features['workbooks']}
items=[];contacts=[]
for group,path,key in [('native','native-preview-check.json','previews'),('workbook','v40-workbook-render-check.json','renders')]:
    report=json.loads((OUT/path).read_text());assert report['status']=='passed',path
    rows=[]
    for row in report[key]:
        source=SAMPLES/row['file'];preview=OUT/row['preview'];expected=row.get('sha256',books.get(row['file']))
        assert sha(source)==expected,(source,'changed after checks')
        rows.append({'kind':group,'source_file':row['file'],'source_sha256':expected,'preview':row['preview'],'preview_sha256':sha(preview),'sheet':row.get('sheet'),'range':row.get('range')})
    items.extend(rows)
    for first in range(0,len(rows),4):
        part=rows[first:first+4];image=Image.new('RGB',(2000,1420),'#eef1f4');draw=ImageDraw.Draw(image)
        draw.text((24,15),'V40 '+group+' previews — inspect full-size originals where necessary',font=font(23),fill='#1d2d3b')
        for index,row in enumerate(part):
            x=16+(index%2)*990;y=60+(index//2)*675
            preview=Image.open(OUT/row['preview']).convert('RGB');preview.thumbnail((960,610));image.paste(preview,(x+(970-preview.width)//2,y+(620-preview.height)//2))
            draw.text((x,y+625),row['preview'],font=font(17),fill='#1d2d3b')
        name=f'v40-final-{group}-contact-{first//4+1:02}.png';image.save(OUT/name)
        contacts.append({'file':name,'sha256':sha(OUT/name),'previews':[r['preview'] for r in part]})
(OUT/'visual-review-candidates.json').write_text(json.dumps({'status':'awaiting_visual_inspection','items':items,'contacts':contacts,'scope':'Independent reader geometry and workbook previews; native fonts/line patterns approximate, not AutoCAD or Windows UI execution.'},indent=2)+'\n')
print(f'Created {len(contacts)} contact sheets covering {len(items)} source-bound previews; review remains pending.')
