#!/usr/bin/env python3
"""Verify Unicode metadata from the independent DWG decoder, including boundary lengths."""
import argparse,json,re
from pathlib import Path
ap=argparse.ArgumentParser();ap.add_argument('--directory',type=Path,required=True);ap.add_argument('--report',type=Path,required=True);a=ap.parse_args()
files=sorted(a.directory.glob('metadata-*.json'));assert len(files)==128
for f in files:
    n=int(f.stem.removeprefix('metadata-'));c=json.loads(f.read_text());s=c['SummaryInfo']
    assert s['TITLE']=='Unicode 工程 '+'x'*n and s['AUTHOR']==''
    assert re.fullmatch(r'ACadSharp 3\.8\.0\.{0,5}',dict((p['tag'],p['value']) for p in s['props'])['JoistDetailerWriter'])
a.report.write_text(json.dumps(dict(status='passed',samples=128,checks=['exact Unicode title and boundary length','empty author','writer provenance']),indent=2)+'\n')
print('PASS 128 exact Unicode metadata boundary records')
