"""Generate sampled chronology sheets; execution alone does not imply review."""
import json,subprocess,math
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1];out=root/'tmp/video-v23';out.mkdir(exist_ok=True)
videos=sum([json.loads((root/'research/references'/m).read_text())['videos'] for m in ['video-manifest.json','sample2-video-manifest.json']],[])

import hashlib
f=json.loads((root/'research/sessions/V01-sample/frames.json').read_text())
videos.append(dict(tag='V01-sample',path=f['video'],duration_seconds=f['info']['duration'],sha256=hashlib.sha256(Path(f['video']).read_bytes()).hexdigest()))
font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',16)
for v in videos:
 path=Path(v['path']);path=path if path.is_absolute() else root/path
 times=list(range(0,int(v['duration_seconds']),15))+[max(0,v['duration_seconds']-.5)]
 folder=out/v['tag'];folder.mkdir(exist_ok=True)
 def capture(t):
  f=folder/f'{t:07.2f}.jpg'
  if not f.exists():subprocess.run(['ffmpeg','-v','error','-ss',str(t),'-i',str(path),'-frames:v','1','-vf','scale=480:-1','-q:v','3','-y',str(f)],check=True)
  return f
 with ThreadPoolExecutor(max_workers=4) as pool:frames=list(pool.map(capture,times))
 sheet=Image.new('RGB',(1440,math.ceil(len(times)/3)*300),'#ededed');d=ImageDraw.Draw(sheet)
 for i,(t,f) in enumerate(zip(times,frames)):
  x,y=i%3*480,i//3*300;d.text((x+4,y+5),f"{v['tag']} {int(t)//60}:{t%60:05.2f}",font=font,fill='black');im=Image.open(f);sheet.paste(im,(x,y+27))
 sheet.save(out/(v['tag']+'.jpg'),quality=92)
 (folder/'capture.json').write_text(json.dumps({'tag':v['tag'],'video':str(path),'video_sha256':v['sha256'],'times_seconds':times,'method':'15-second chronology and final frame; sampled visual workflow review, not continuous audiovisual viewing'},indent=2))
 print(v['tag'],len(times),'frames',flush=True)
