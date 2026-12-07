#!/usr/bin/env python3
"""Build exact-name reference index from captured approved-source records; no name generation."""
import csv,hashlib,json,re
from pathlib import Path
from aisc_published_properties import properties
root=Path(__file__).resolve().parents[1]
source=root/'research/references/review-v22'
ais=source/'aisc-tool-records.json'; a=json.loads(ais.read_text()); s=json.loads((source/'sji-designations.json').read_text())
propfile=source/'aisc-properties.json'
captured=json.loads(propfile.read_text())['records']
published={(r['url'],r['name']):r for r in captured}
assert len(published)==len(captured)==sum(len(p['names']) for p in a['pages']), 'Complete property capture required'
assert set(published)=={(p['url'],n) for p in a['pages'] for n in p['names']}
records=[]
rows=list(csv.DictReader((root/'src/JoistDetailer.Core/ReferenceData/sji-2020-asd.csv').open()))
for r in s['Records']:
 name=r['Designation']; props=[dict(Name='Nominal depth',Value=r['NominalDepthInches'],Unit='in',Origin='Published designation nominal depth; not a fabrication dimension',SourceRecord=r['SourceRecord'])]
 for row in rows:
  if row['designation']==name:
   props.append(dict(Name='Approximate weight',Value=float(row['weight_plf']),Unit='lb/ft',Origin='Published table; excludes accessories',SourceRecord='SJI ASD p.'+row['page']));break
 records.append(dict(Id='SJI45:'+name,Designation=name,Category=r['Category'],Series=r['Category'],NominalDepthInches=r['NominalDepthInches'],Source=s['Source'],Edition=s['Edition'],SourceRecord=r['SourceRecord'],SourceSha256=s['Sha256'],CheckedOn='2026-10-26',Properties=props))
for page in a['pages']:
 assert page['names'],page['url']
 for name in page['names']:
  family=re.match(r'[A-Za-z]+',name).group()
  records.append(dict(Id='AISC:'+page['url'].rsplit('/',1)[1]+':'+name,Designation=name,Category='AISC '+family,Series=family,NominalDepthInches=None,Source=a['approvedSource'],Edition='Online dimensioning tool snapshot 2026-10-26; edition not stated on tool',SourceRecord=page['url']+' — exact selection option '+name,SourceSha256=hashlib.sha256(propfile.read_bytes()).hexdigest(),CheckedOn='2026-10-26',Properties=properties(published[(page['url'],name)])))
assert len({r['Id'] for r in records})==len(records)
assert len([r for r in records if r['Category'] in ('K','LH')])==228
assert {r['Designation'] for r in records if r['Category'] in ('K','LH')}=={r['designation'] for r in rows}
out=root/'src/JoistDetailer.Core/ReferenceData/approved-designations.json';out.write_text(json.dumps(records,indent=2)+'\n')
print(len(records),'exact source records; SJI categories:',{k:sum(r['Category']==k for r in records)for k in ['K','KCS','LH','DLH']})
