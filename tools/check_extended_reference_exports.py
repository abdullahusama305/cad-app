#!/usr/bin/env python3
"""Independently recalculate the V38 KCS/DLH sample and inspect its saved/exported evidence."""
import argparse,csv,hashlib,json
from decimal import Decimal as D
from pathlib import Path
import openpyxl
p=argparse.ArgumentParser();p.add_argument('--directory',type=Path,required=True);p.add_argument('--report',type=Path,required=True);a=p.parse_args()
folder=a.directory;stem='extended-reference-demo';base=Path(__file__).resolve().parents[1]/'src/JoistDetailer.Core/ReferenceData'
project=json.loads((folder/(stem+'.joist.json')).read_text(),parse_float=D)
checks=json.loads((folder/'extended-reference-checks.json').read_text(),parse_float=D)
kcs={r['designation']:r for r in csv.DictReader((base/'sji-2020-kcs-asd.csv').open())}
short={r['designation']:r for r in csv.DictReader((base/'sji-2020-dlh-short-spans.csv').open())}
table={}
for r in csv.DictReader((base/'sji-2020-dlh-asd.csv').open()):table.setdefault(r['designation'],{})[D(r['span_inches'])]=r
wb=openpyxl.load_workbook(folder/(stem+'.xlsx'),data_only=False);values=list(wb['SJI Table Inputs'].values)
rows={r[0]:dict(zip(values[1],r)) for r in values[2:]};results={r['PieceMark']:r['Evaluation'] for r in checks}
assert project['SchemaVersion']==24 and project['Catalog']['SchemaVersion']==3
assert len(project['Catalog']['KcsRows'])==40 and len(project['Catalog']['DlhRules'])==78
assert len(rows)==len(checks)==len(project['Joists'])==5
counts=dict(kcs=0,dlh_exact=0,dlh_interpolated=0,dlh_short_span=0)
def near(actual,expected):assert abs(D(str(actual))-expected)<D('.000000001'),(actual,str(expected))
for j in project['Joists']:
 d=j['Definition'];name=d['Designation'];i=d['TableInputs'];span=D(d['ReferenceLength']['Inches'])+D(i['SpanAdjustment']['Inches']);feet=span/12
 entered=D(d['Loads']['TotalPlf']);live=D(d['Loads']['LivePlf']);ratio=D(i['LiveDeflectionRatio']);between=False;shortened=False
 if name in kcs:
  r=kcs[name];weight=D(r['weight_plf']);moment=D(r['moment_kip_inches']);shear=D(r['shear_pounds']);inertia=D(r['gross_inertia_in4'])
  total=entered+(0 if i['TotalIncludesSelfWeight'] else weight)
  # Independent feet-based strength expressions and unit-load deflection calculation.
  capacity=min(D(550),moment*1000/12*8/feet**2,shear*2/feet)
  deflection_per_plf=D('1.15')*5*(D(1)/12)*span**4/(384*D(29000000)*inertia)
  raw_live=span/360/deflection_per_plf;red=min(capacity,raw_live);allowed=min(capacity,span/ratio/deflection_per_plf)
  e=results[j['PieceMark']]['Kcs'];near(e['MomentDemandKipInches'],total*feet**2/8*12/1000);near(e['ShearDemandPounds'],total*feet/2)
  near(e['LiveDeflectionInches'],live*deflection_per_plf);near(e['GrossInertiaIn4'],inertia);counts['kcs']+=1
 else:
  source=table[name];spans=sorted(source);weight=D(source[spans[0]]['weight_plf'])
  total=entered+(0 if i['TotalIncludesSelfWeight'] else weight)
  if span<spans[0]:
   r=short[name];capacity=D(r['maximum_load_plf']) if span<D(r['safe_load_starts_inches']) else D(r['safe_load_pounds'])/feet
   red=min(capacity,D(r['first_table_live_plf'])*((D(r['first_table_span_inches'])/12-D('.33'))/(feet-D('.33')))**2)
   shortened=True;counts['dlh_short_span']+=1
  else:
   lo=max(s for s in spans if s<=span);hi=min(s for s in spans if s>=span);between=lo!=hi
   if between:assert D(source[lo]['next_span_inches'])==hi
   t=D(0) if lo==hi else (span-lo)/(hi-lo)
   def value(key):return D(source[lo][key])+(D(source[hi][key])-D(source[lo][key]))*t
   capacity=value('total_plf');red=value('deflection_l360_plf');counts['dlh_interpolated' if between else 'dlh_exact']+=1
  allowed=min(capacity,red*360/ratio)
 assert total<=capacity and live<=allowed,name
 e=results[j['PieceMark']];near(e['Capacity']['TotalCapacityPlf'],capacity);near(e['Capacity']['LiveCapacityPlf'],red);near(e['AllowedLivePlf'],allowed)
 assert e['Interpolated']==between and e['ShortSpanCalculated']==shortened
 row=rows[j['PieceMark']]
 for key,value in [('Published span inches',span),('Checked TL plf',total),('Table TL capacity plf',capacity),('Table L360 load plf',red),('Allowed LL plf',allowed),('Approx weight plf',weight)]:near(row[key],value)
 assert row['Status']=='Valid' and row['Interpolated']==str(between)
 assert row['Source PDF SHA256']==project['Catalog']['SourceSha256'] and len(row['Catalog fingerprint'])==64
 assert j['ReferenceSelection'] and j['AutomaticMark'] and not j['IsTemporaryMark']
 assert row['Designation']==name and row['Source row']
assert counts==dict(kcs=1,dlh_exact=1,dlh_interpolated=1,dlh_short_span=2),counts
assert (folder/(stem+'.dwg')).read_bytes()[:6] in (b'AC1027',b'AC1032')
geometry='DWG format signature checked; use independent CAD reader acceptance for geometry'
cad=folder/'validation'/(stem+'.json')
if cad.exists():
 data=json.loads(cad.read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
 model=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
 entities=[handles[h[-1]] for h in model['entities']]
 assert sum(o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']=='JOISTS' for o in entities)==5
 geometry='Independent DWG model-space reader verified five JOISTS lines'
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
report=dict(status='passed',members=5,calculations=counts,workbook_sheets=len(wb.sheetnames),cad_check=geometry,
 checks=['Independent feet-based KCS moment/shear and unit-load deflection','DLH CSV interpolation/short-span rules','No pound-total versus plf confusion','XLSX numeric/source cells','Saved catalog schema and reference selection stamps'],
 hashes={f.name:sha(f) for f in [folder/(stem+'.joist.json'),folder/(stem+'.xlsx'),folder/(stem+'.dwg'),folder/'extended-reference-checks.json']})
a.report.parent.mkdir(parents=True,exist_ok=True);a.report.write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
