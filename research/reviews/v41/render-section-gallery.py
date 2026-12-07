#!/usr/bin/env python3
"""Render the same vector paths used by WPF for a reproducible gallery review."""
import argparse, hashlib, json, subprocess
from pathlib import Path
from PIL import Image, ImageDraw

parser = argparse.ArgumentParser()
parser.add_argument('source', type=Path)
parser.add_argument('destination', type=Path)
args = parser.parse_args()
args.destination.mkdir(parents=True, exist_ok=True)
files = sorted(args.source.glob('*.svg'))
assert len(files) == 66, f'Expected all 66 section pictures, found {len(files)}'
manifest = []
for source in files:
    target = args.destination / (source.stem + '.png')
    subprocess.run(['rsvg-convert', '-w', '528', '-h', '332', str(source), '-o', str(target)], check=True)
    with Image.open(target) as image:
        assert image.size == (528, 332)
    manifest.append({'code': source.stem, 'svg': str(source), 'svg_sha256': hashlib.sha256(source.read_bytes()).hexdigest(), 'png': str(target), 'png_sha256': hashlib.sha256(target.read_bytes()).hexdigest()})
for page, start in enumerate(range(0, len(files), 12), 1):
    canvas = Image.new('RGB', (1620, 832), '#efefef')
    draw = ImageDraw.Draw(canvas)
    draw.text((12, 8), f'V41 section gallery: {start+1}-{min(start+12,len(files))} / 66. Shared vector geometry, not a WPF capture.', fill='#222222')
    for index, source in enumerate(files[start:start+12]):
        with Image.open(args.destination / (source.stem + '.png')) as image:
            image.thumbnail((396, 249), Image.Resampling.LANCZOS)
            x, y = 12+(index%4)*402, 35+(index//4)*262
            canvas.paste(image, (x,y))
            draw.rectangle((x,y,x+396,y+249), outline='#999999')
    canvas.save(args.destination / f'contact-{page:02}.png')
(args.destination / 'render-manifest.json').write_text(json.dumps(manifest, indent=2)+'\n')
print(f'Rendered {len(files)} section pictures and {(len(files)+11)//12} contact sheets.')
