#!/usr/bin/env python3
"""Run independent V39 baseline and V40 output checks. Never invokes dotnet or edits exports."""
import concurrent.futures
import datetime
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'outputs/v42-verification'
SAMPLES = ROOT / 'outputs/dwg-v42'
PYTHON = '/Users/abdullahusama/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/bin/python3'
NODE = '/Users/abdullahusama/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/bin/node'
READER = str(ROOT / '.tools/libredwg-build/libredwg-0.14/programs/dwgread')
BASELINE = [('page',''),('transfer','baseline-v27'),('text_bar','text-bars'),('bridging','bridging'),('smart_section','smart-sections'),('condition_attachment','conditions'),('edge_girder','edge-girder'),('phase1','phase1'),('beam_workflow','beam-workflows'),('connected_workflow','connected-workflows'),('bridging_reference','bridging-reference'),('bridging_orientation','bridging-orientations'),('beam_symbol','beam-symbols')]
RENDERS = [('inspect-workbook','workbook-render'),('inspect-beam-workbook','beam-workbook-render'),('inspect-connected-workbook','connected-workbook-render'),('inspect-bridging-reference','bridging-reference-render'),('inspect-v39-workbooks','v39-workbook-render'),('inspect-v40-workbooks','v40-workbook-render')]

def job(name, command):
    with (OUT / (name+'.log')).open('w') as log:
        try:
            result = subprocess.run(command, cwd=ROOT, stdout=log, stderr=subprocess.STDOUT, timeout=2400 if name=='v40-workbook-render' else 900)
        except subprocess.TimeoutExpired:
            log.write('\nFAILED: verification command exceeded its bounded execution time.\n')
            result = subprocess.CompletedProcess(command, 124)
    print(name, 'passed' if result.returncode == 0 else 'FAILED', flush=True)
    return {'name':name,'returncode':result.returncode,'log':str((OUT/(name+'.log')).relative_to(ROOT))}

def batch(items, workers=4):
    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as pool:
        results=list(pool.map(lambda x:job(*x),items))
    all_jobs.extend(results)
    assert all(r['returncode']==0 for r in results), [r for r in results if r['returncode']]

if __name__ == '__main__':
    OUT.mkdir(exist_ok=True,parents=True)
    summary={'status':'running','version':'0.42.0','started_utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
             'windows_execution':'not available; not run','autocad_execution':'not available; not run',
             'visual_review':'pending human/agent inspection of generated previews','jobs':[]}
    all_jobs=[]
    try:
        assert SAMPLES.is_dir(), 'Samples must be generated before this runner is started.'
        regression=(OUT/'regression-results.log').read_text()
        tests=re.search(r'\n(\d+) passed; (\d+) failed\.',regression)
        assert tests and tests[2]=='0' and 'Unhandled exception' not in regression,'Regression/sample generation did not finish cleanly'
        build=(OUT/'release-build.log').read_text();assert 'Build succeeded.' in build
        warnings=re.search(r'(\d+) Warning\(s\)',build);errors=re.search(r'(\d+) Error\(s\)',build)
        assert warnings and errors and errors[1]=='0'
        summary['regression']={'passed':int(tests[1]),'failed':int(tests[2])}
        summary['build']={'warnings':int(warnings[1]),'errors':int(errors[1])}
        report_files=sorted(SAMPLES.rglob('export-reports.json'))
        assert len(report_files)>=20, 'Baseline report folders missing.'
        native_jobs=[]
        covered=set()
        for report in report_files:
            folder=report.parent
            names=json.loads(report.read_text())
            assert names, report
            covered.update(folder/(name+'.dwg') for name in names)
            native_jobs.append((str(folder.relative_to(SAMPLES)).replace('/','-')+'-dwg-check',[PYTHON,'tools/check_dwg_samples.py','--reader',READER,'--directory',str(folder)]))
        package=SAMPLES/'customer-replay/Package'
        package_report=SAMPLES/'customer-replay/package-export-reports.json'
        assert package_report.exists()
        covered.update(package/(name+'.dwg') for name in json.loads(package_report.read_text()))
        native_jobs.append(('customer-replay-Package-dwg-check',[PYTHON,'tools/check_dwg_samples.py','--reader',READER,'--directory',str(package),'--reports',str(package_report)]))
        # This file intentionally contains unsupported entities to test import omission review.
        input_fixtures={SAMPLES/x for x in ['file-workflows/synthetic-import-source.dwg','synthetic-title-block.dwg','baseline-v27/synthetic-title-block.dwg','baseline-v27/synthetic-title-block-mm.dwg','source-reference.dwg']}
        reference_copies={SAMPLES/x/'References/01-source-reference.dwg' for x in ['AutoCad2013','AutoCad2018','AutoCad2013-ReferencesOnly','AutoCad2018-ReferencesOnly']}
        source_reference=hashlib.sha256((SAMPLES/'source-reference.dwg').read_bytes()).hexdigest()
        assert all(hashlib.sha256(x.read_bytes()).hexdigest()==source_reference for x in reference_copies),'Copied external reference differs from source fixture'
        input_fixtures.update(reference_copies)
        unreported=set(SAMPLES.rglob('*.dwg'))-covered-input_fixtures
        assert not unreported, 'Generated DWGs missing reader reports: '+str(sorted(map(str,unreported)))
        batch(native_jobs)
        jobs=[]
        for name,sub in BASELINE:
            stem=name.replace('_','-')+'-check'
            jobs.append((stem,[PYTHON,'tools/check_'+name+'_samples.py','--directory',str(SAMPLES/sub),'--output',str(OUT/(stem+'.json'))]))
        jobs += [('customer-replay-check',[PYTHON,'tools/check_charlotte_replay.py','--directory',str(SAMPLES/'customer-replay'),'--reader',READER,'--report',str(OUT/'customer-replay-check.json')]),
                 ('extended-reference-check',[PYTHON,'tools/check_extended_reference_exports.py','--directory',str(SAMPLES/'extended-reference'),'--report',str(OUT/'extended-reference-check.json')]),
                 ('v40-video-features-check',[PYTHON,str(OUT/'check-video-features.py'),'--directory',str(SAMPLES),'--output',str(OUT/'v40-video-features-check.json')]),
                 ('deck-zone-check',[PYTHON,'tools/check_deck_zone_samples.py','--directory',str(SAMPLES/'deck-zones'),'--drafting-directory',str(SAMPLES/'deck-drafting'),'--output',str(OUT/'deck-zone-check.json')])]
        jobs += [('engineer-feedback-check',[PYTHON,'tools/check_reference_bom_feedback.py','--directory',str(SAMPLES/'feedback-bom'),'--output',str(OUT/'engineer-feedback-check.json')]),('fixed-style-check',[PYTHON,str(OUT/'check-fixed-style.py')])]
        batch(jobs)
        batch([(log,[NODE,str(OUT/(script+'.mjs'))]) for script,log in RENDERS],2)
        batch([('v40-native-previews',[PYTHON,str(OUT/'render-native-previews.py'),'--directory',str(SAMPLES),'--output',str(OUT)])],1)
        native={str(f):row for report in SAMPLES.rglob('validation/independent-checks.json') for row in json.loads(report.read_text()) for f in [report.parent.parent/row['file']]}
        for f,row in native.items():
            assert hashlib.sha256(Path(f).read_bytes()).hexdigest()==row['sha256'], f
        features=json.loads((OUT/'v40-video-features-check.json').read_text())
        summary.update(status='passed',independent_native_dwgs=len(native),independent_workbooks=len(features['workbooks']),independent_distinct_workbook_sha256=len({w['sha256'] for w in features['workbooks']}),
            focused_checks={name.replace('_','-'):'passed' for name,_ in BASELINE}|{'customer-replay':'passed','extended-reference':'passed','v40-video-features':'passed'},
            render_checks=f'{len(RENDERS)} workbook render/recalculation scripts passed; independent native previews generated',
            input_fixtures_excluded=[str(x.relative_to(SAMPLES)) for x in sorted(input_fixtures)])
    except Exception as exc:
        summary.update(status='failed',error=repr(exc))
        raise
    finally:
        summary['jobs']=all_jobs
        summary['finished_utc']=datetime.datetime.now(datetime.timezone.utc).isoformat()
        (OUT/'final-verification-summary.json').write_text(json.dumps(summary,indent=2)+'\n')
