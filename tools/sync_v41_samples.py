"""Copy verified V41 studies to the exact filenames used by the Windows menus."""
from pathlib import Path
import hashlib,json,shutil
root=Path('outputs/dwg-v41');destination=Path('samples')
files={
'charlotte-car-wash-replay':'customer-replay/charlotte-car-wash-replay',
'extended-reference-demo':'extended-reference/extended-reference-demo',
'beam-symbols-demo':'beam-symbols/beam-symbols-demo',
'bridging-orientations-demo':'bridging-orientations/bridging-orientations-demo',
'bridging-reference-demo':'bridging-reference/bridging-reference-demo',
'connected-workflows-demo':'connected-workflows/connected-workflows-demo',
'beam-workflows-demo':'beam-workflows/beam-workflows-demo',
'phase1-workflows-demo':'phase1/phase1-workflows-demo',
'edge-girder-sections-demo':'edge-girder/edge-girder-sections-demo',
'conditions-attachments-demo':'conditions/conditions-attachments-demo',
'smart-sections-demo':'smart-sections/smart-sections-demo',
'bridging-drawing-demo':'bridging/bridging-drawing-demo',
'drawn-length-demo':'drawn-length/drawn-length-demo',
'combined-marking-demo':'baseline-v27/combined-before',
'additional-pages-demo':'additional-pages-demo',
'text-bars-demo':'text-bars/text-bars-demo',
'drafting-extensions-demo':'drafting-extensions/drafting-extensions-demo',
'draft-shapes-demo':'draft-shapes/draft-shapes-demo',
'video-drafting-demo':'video-drafting/video-drafting-demo',
'video-detailing-demo':'video-detailing/video-detailing-demo',
'angular-offset-demo':'angular-offset/angular-offset-demo',
'linked-dimensions-demo':'linked-dimensions/linked-dimensions-demo',
'personalized-offset-demo':'personalized-offset/personalized-dimension-demo',
'continuous-leader-demo':'continuous-leader/continuous-leader-demo',
'manual-deck-labels-demo':'manual-deck-labels/manual-deck-labels-demo',
'deck-schedules-demo':'deck-schedules/entered-deck-schedule',
'bridging-materials-demo':'bridging-materials/bridging-material-library-demo',
'assembly-rotation-demo':'arbitrary-assembly/arbitrary-assembly-demo',
'file-workflows-demo':'file-workflows/native-import-study',
'circular-arcs-demo':'circular-arcs/circular-arcs-demo',
'curved-supports-demo':'curved-supports/curved-support-demo',
'beam-continuations-demo':'beam-continuations/beam-continuation-demo',
'support-elevations-demo':'support-elevations/support-elevation-demo',
'dimension-preferences-demo':'dimension-preferences/dimension-preferences',
'deck-zones-demo':'deck-zones/deck-zones-demo',
'deck-interactions-demo':'deck-interactions/deck-interactions-demo',
'deck-drafting-demo':'deck-drafting/deck-drafting-demo',
'split-beam-demo':'split-beam/split-beam',
'axis-levels-demo':'axis-levels/axis-levels-demo',
'tie-joists-demo':'tie-joists/tie-joists-demo',
'drawn-length-demo':'drawn-length/drawn-length-demo'}
shutil.copyfile(root/'synthetic-title-block.dwg',destination/'synthetic-title-block.dwg')
result=[]
for name,source in files.items():
 source=root/(source+'.joist.json');target=destination/(name+'.joist.json');assert source.is_file(),source
 shutil.copyfile(source,target);result.append({'target':str(target),'source':str(source),'sha256':hashlib.sha256(target.read_bytes()).hexdigest()})
Path('outputs/v41-verification/sample-aliases.json').write_text(json.dumps(result,indent=2)+'\n')
print(f'Synchronized {len(result)} V41 studies')
