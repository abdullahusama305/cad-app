import concurrent.futures,subprocess
from pathlib import Path
python='/Users/abdullahusama/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/bin/python3'
subs=['AutoCad2013','AutoCad2018','AutoCad2013-ReferencesOnly','AutoCad2018-ReferencesOnly','baseline-v27','baseline-v27/drafting','text-bars','bridging','smart-sections','conditions','edge-girder','phase1','beam-workflows','connected-workflows','bridging-reference','bridging-orientations','beam-symbols','customer-replay','customer-replay/Package','extended-reference']
def native(sub):
 with open('outputs/v38-verification/'+sub.replace('/','-')+'-dwg-check.log','w') as f:r=subprocess.run([python,'tools/check_dwg_samples.py','--reader','/tmp/libredwg-0.14/programs/dwgread','--directory','outputs/dwg-v38/'+sub]+(['--reports','outputs/dwg-v38/customer-replay/package-export-reports.json'] if sub=='customer-replay/Package' else []),stdout=f,stderr=subprocess.STDOUT)
 return sub,r.returncode
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:results=list(pool.map(native,subs))
print(results);assert all(code==0 for _,code in results)
jobs=[('page',''),('transfer','baseline-v27'),('text_bar','text-bars'),('bridging','bridging'),('smart_section','smart-sections'),('condition_attachment','conditions'),('edge_girder','edge-girder'),('phase1','phase1'),('beam_workflow','beam-workflows'),('connected_workflow','connected-workflows'),('bridging_reference','bridging-reference'),('bridging_orientation','bridging-orientations'),('beam_symbol','beam-symbols')]
def check(job):
 name,sub=job;log='outputs/v38-verification/'+name.replace('_','-')+'-check'
 with open(log+'.log','w') as f:r=subprocess.run([python,'tools/check_'+name+'_samples.py','--directory','outputs/dwg-v38/'+sub,'--output',log+'.json'],stdout=f,stderr=subprocess.STDOUT)
 return name,r.returncode
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:results=list(pool.map(check,jobs))
print(results);assert all(code==0 for _,code in results)
node='/Users/abdullahusama/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/bin/node'
jobs=[('inspect-workbook','workbook-render'),('inspect-beam-workbook','beam-workbook-render'),('inspect-connected-workbook','connected-workbook-render'),('inspect-bridging-reference','bridging-reference-render'),('inspect-v38-workbooks','v38-workbook-render')]
def render(job):
 script,log=job
 with open('outputs/v38-verification/'+log+'.log','w') as f:r=subprocess.run([node,'outputs/v38-verification/'+script+'.mjs'],stdout=f,stderr=subprocess.STDOUT)
 return script,r.returncode
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:results=list(pool.map(render,jobs))
print(results);assert all(code==0 for _,code in results)
