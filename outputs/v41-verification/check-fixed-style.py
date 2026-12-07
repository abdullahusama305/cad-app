"""Check the engineer's physical weights in independent LibreDWG output, not the writer's object model."""
from pathlib import Path
import hashlib,json,sys
root=Path(__file__).resolve().parents[2]
samples=root/'outputs/dwg-v41'
sys.path.insert(0,str(root/'tools'))
from native_style_checks import white
expected={'BEAMS':11,'JOISTS':11,'JOIST_GIRDERS':11,'COLUMNS':11,'JOIST_GRAPHICS':11,'WALLS':10,'BEARING':10,'BRIDGING':7,'DECK':8,'DECK_RIBS':5,'GRID':5,'GRID_MARKS':7,'DIMENSIONS':5,'TEXT':5,'MEMBER_LABELS':5,'LEADERS':5,'DETAILS':9,'SECTION_MARKS':9,'SECTION_CUT':11,'CENTERLINE':5,'HIDDEN':5,'REFERENCE':3,'CONSTRUCTION':3,'REVISION':7,'JD_SHEET':11,'SHEET_INNER':7}
# DWG stores the standard lineweight enumeration index, not a hundredth-mm value.
mm={3:.13,5:.18,7:.25,8:.30,9:.35,10:.40,11:.50}
colors={'BEAMS':'244a9c','JOISTS':'d000a0','JOIST_GIRDERS':'d000a0','COLUMNS':'ffffff','WALLS':'b0b0b0','BRIDGING':'00b050','DECK':'b0b0b0','GRID':'a0a0a0','GRID_MARKS':'ffffff','DIMENSIONS':'ffffff','TEXT':'ffffff','REFERENCE':'606060'}
results=[]
for report in sorted(samples.rglob('validation/independent-checks.json')):
 for row in json.loads(report.read_text()):
  path=report.parent/(Path(row['file']).stem+'.json');data=json.loads(path.read_text());objects=data['OBJECTS'];by={o['handle'][-1]:o for o in objects};layers={o['name']:o for o in objects if o.get('object')=='LAYER'}
  for name,weight in expected.items():assert layers[name]['linewt']==weight,(path,name,layers[name]['linewt'],weight)
  monochrome=white(layers['JOISTS']['color'])
  for name,color in colors.items():
   actual=layers[name]['color'];matches=white(actual) if monochrome or color=='ffffff' else actual.get('rgb','').lower()=='c2'+color
   assert matches,(path,name,actual,monochrome)
  layout=next(o for o in objects if o.get('object')=='LAYOUT' and o.get('layout_name')=='Layout1')
  assert layout['plotsettings.plot_flags']&128,(path,'lineweight plotting disabled')
  fonts={o['name']:o.get('font_file') for o in objects if o.get('object')=='STYLE'}
  assert fonts['JD_TEXT']=='arial.ttf' and fonts['JD_SCHEDULE']=='arial.ttf',(path,fonts)
  # Only this app's tagged model labels; imported template text retains its authored style.
  text=[o for o in objects if o.get('entity') in ('TEXT','MTEXT') and any(e.get('value') for e in o.get('eed',[]))]
  for t in text:assert t['linewt']==5 and white(t['color']),(path,t.get('text_value',t.get('text')),t['linewt'],t['color'])
  results.append({'file':str((report.parent.parent/row['file']).relative_to(samples)),'sha256':row['sha256'],'fixed_layers':len(expected),'tagged_text_checked':len(text),'native_font':'Arial','plot_lineweights':True})
assert len(results)>=95
out={'status':'passed','reader':'GNU LibreDWG 0.14','dwgs':len(results),'physical_mm_by_dwg_index':mm,'checks':results,'windows_autocad_execution':'not run'}
(root/'outputs/v41-verification/fixed-style-check.json').write_text(json.dumps(out,indent=2)+'\n')
print('Passed fixed physical weights, colors, fonts and tagged text in',len(results),'independently read DWGs')
