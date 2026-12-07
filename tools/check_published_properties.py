#!/usr/bin/env python3
"""Independently reconcile every numeric AISC DOM field with the embedded catalog."""
import argparse, hashlib, json, re
from collections import Counter
from decimal import Decimal
from fractions import Fraction
from html.parser import HTMLParser
from pathlib import Path

ap=argparse.ArgumentParser();ap.add_argument('--report',type=Path,required=True);args=ap.parse_args()
source=Path('research/references/review-v22/aisc-properties.json')
snapshot=json.loads(source.read_text());records=json.loads(Path('src/JoistDetailer.Core/ReferenceData/approved-designations.json').read_text(),parse_float=Decimal)
catalog={r['Id']:r for r in records if r['Category'].startswith('AISC ')}
inventory=json.loads(Path('research/references/review-v22/aisc-tool-records.json').read_text())
assert Counter((p['url'],n) for p in inventory['pages'] for n in p['names'])==Counter((r['url'],r['name']) for r in snapshot['records'])
assert len(catalog)==len(snapshot['records'])==1904
digest=hashlib.sha256(source.read_bytes()).hexdigest()

class Fields(HTMLParser):
    def __init__(self):super().__init__();self.fields=[];self.active=None;self.value=''
    def handle_starttag(self,tag,attrs):
        cls=dict(attrs).get('class','')
        if set(cls.split()) & {'labelcommon','area','weight'}:
            assert self.active is None
            self.active=cls;self.value=''
    def handle_data(self,text):
        if self.active is not None:self.value+=text
    def handle_endtag(self,tag):
        if self.active is not None:
            self.fields.append(dict(field=self.active,value=self.value.strip()));self.active=None

count=0;unavailable=[];nonscalar=[];headings=[]
for captured in snapshot['records']:
    html=Fields();html.feed(captured['html']);assert html.fields==captured['fields'],captured['name']
    r=catalog['AISC:'+captured['url'].rsplit('/',1)[1]+':'+captured['name']]
    assert r['SourceSha256']==digest and r['NominalDepthInches'] is None
    assert captured['unit'].strip()=='All dimensions in inches'
    numeric=[]
    for field in captured['fields']:
        raw=field['value'];key=field['field'].split()[0]
        if raw=='-':unavailable.append(dict(record=r['Id'],field=key));continue
        tokens=raw.replace('-',' ').split()
        if not (len(tokens)==1 and re.fullmatch(r'\d+(?:\.\d+)?|\d+/\d+',tokens[0]) or len(tokens)==2 and tokens[0].isdigit() and re.fullmatch(r'\d+/\d+',tokens[1])):
            assert not any(p['SourceRecord'].endswith('; field '+key) for p in r['Properties'])
            nonscalar.append(dict(record=r['Id'],field=key,raw=raw));continue
        assert re.fullmatch(r'[0-9 .\-/]+',raw),raw
        value=sum((Fraction(t) for t in raw.replace('-',' ').split()),Fraction(0))
        if value.denominator not in (1,2,4,5,8,10,16,20,25,32,40,50,64,100,125,200,250,500,1000,10000):
            assert not any(p['SourceRecord'].endswith('; field '+key) for p in r['Properties'])
            nonscalar.append(dict(record=r['Id'],field=key,raw=raw,reason='non-terminating decimal; retained raw for review'));continue
        prop=next(p for p in r['Properties'] if p['SourceRecord'].endswith('; field '+key))
        assert Fraction(prop['Value'])==value and 'raw value '+raw in prop['Origin'],(r['Id'],key,raw,value,prop)
        assert captured['url'] in prop['SourceRecord'] and captured['name'] in prop['SourceRecord']
        assert prop['Unit']==('in²' if key=='area' else 'lb/ft' if key=='weight' else 'in')
        numeric.append(key);count+=1
    assert len(r['Properties'])==len(numeric)==len(set(numeric))
    assert not any('capacity' in p['Name'].lower() for p in r['Properties'])
    heading=captured.get('displayName',captured['name'])
    if heading!=captured['name']:headings.append(dict(url=captured['url'],selection=captured['name'],heading=heading))

def value(name,context,field):
    r=next(r for r in catalog.values() if r['Designation']==name and context in r['SourceRecord'])
    return next(p['Value'] for p in r['Properties'] if p['Name']==field)
assert value('W24x55','W24.aspx','Flange width (detailing)')==7
assert value('W24x55','W24.aspx','Depth (detailing)')==Decimal('23.625')
assert value('HSS20x12x3/4','HSS500','Design wall thickness')==Decimal('0.698')
assert value('HSS24x12x3/4','HSS1085','Design wall thickness')==Decimal('0.75')
assert value('L10x10x1 1/8','L10','Leg width (detailing)')==10
report=dict(status='passed',aisc_records=len(catalog),numeric_properties=count,source_sha256=digest,
    unavailable_fields=unavailable,non_scalar_or_ambiguous_fields=nonscalar,source_heading_differences=headings,
    checks=['all 1904 source selections, including material contexts','all captured DOM fields match retained HTML','every numeric property matches exact raw fraction or decimal','missing source values remain absent','no inferred nominal depth or capacities'])
args.report.write_text(json.dumps(report,indent=2)+'\n');print(f'PASS {len(catalog)} records; {count} numeric properties; {len(unavailable)} unavailable fields; {len(headings)} source heading differences')
