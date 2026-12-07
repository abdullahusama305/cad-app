import fs from 'node:fs/promises';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
const root='outputs/dwg-v42/',out='outputs/v42-verification/';
const evidenceArg=process.argv.indexOf('--evidence');
const evidence=JSON.parse(await fs.readFile(evidenceArg>=0?process.argv[evidenceArg+1]:out+'v40-video-features-check.json','utf8'));
const cases=[
 ['feedback-bom/reference-joist-list.xlsx','Joist BOM Print','A1:W29','v42-reference-bom'],
 ['feedback-bom/selected-division.xlsx','Division B','A1:W29','v42-selected-bom'],
 ['feedback-bom/separate-notes.xlsx','Division A','A1:W29','v42-overflow-bom'],
 ['feedback-bom/separate-notes.xlsx','Notes','A1:A18','v42-notes-page'],
 ['feedback-bom/charlotte-reference-list.xlsx','Joist BOM Print','A1:W29','v42-charlotte-bom'],
 ['deck-interactions/deck-interactions.xlsx','Deck Zone Sheets','A2:P7','deck-interaction-sheets'],
 ['deck-interactions/deck-interactions.xlsx','Deck Drafting','A2:M5','deck-interaction-eod'],
 ['deck-interactions/deck-interactions.xlsx','Deck Takeoff Links','A2:I4','deck-interaction-bundles'],
 ['deck-schedules/deck-bundle-lists.xlsx','Deck 1','A1:J17','deck-bundle-list'],
 ['deck-schedules/deck-bundle-lists.xlsx','Deck 2 Extra','A1:J11','deck-extra-list'],
 ['deck-zones/deck-zones.xlsx','Deck Zone Sheets','A2:K10','deck-zone-sheets'],
 ['deck-zones/deck-zone-bundles.xlsx','Deck 1','A1:J12','deck-zone-bundles'],
 ['beam-continuations/beam-continuation-demo.xlsx','Beam Continuations','A2:J4','beam-continuations'],
 ['curved-supports/curved-support-demo.xlsx','Curved Supports','A2:J3','curved-supports'],
 ['support-elevations/support-elevation-demo.xlsx','Wall Elevations','A2:N3','wall-elevations'],
 ['support-elevations/support-elevation-demo.xlsx','Column Elevations','A2:H3','column-elevations'],
 ['axis-levels/axis-levels-demo.xlsx','Axis Level Display','A2:H3','axis-levels'],
 ['file-workflows/selected-metric.xlsx','Joist BOM Print','A1:W9','selected-metric'],
];
const hashes=new Map(evidence.workbooks.map(x=>[x.file,x.sha256]));
const files=[...new Set([...evidence.formula_tests.map(x=>x.file),...cases.map(x=>x[0])])];
const formulaResults=[],renders=[];
const workerFile=process.argv[2]==='--workbook'?process.argv[3]:null;
if(workerFile){
 const { FileBlob, SpreadsheetFile }=await import('@oai/artifact-tool');
 const file=workerFile;
 assert(files.includes(file),'Unknown workbook worker input');
 const wb=await SpreadsheetFile.importXlsx(await FileBlob.load(root+file));
 const initial=await wb.inspect({kind:'sheet',include:'id,name',maxChars:6000});
 await fs.writeFile(out+file.replaceAll('/','-')+'-sheet-inspection.json',initial.ndjson);
 wb.recalculate();
 const tests=evidence.formula_tests.filter(x=>x.file===file);
 for(const t of tests){
  const s=wb.worksheets.getItem(t.sheet);const result=()=>s.getRange(t.cell).values[0][0];
  assert.equal(result(),t.expected,`${file}:${t.sheet}!${t.cell}`);
  const input=t.source_range.split(':')[0],original=s.getRange(input).values[0][0];
  assert.equal(typeof original,'number');
  s.getRange(input).values=[[original+1]];wb.recalculate();assert.equal(result(),t.expected+1);
  s.getRange(input).values=[[original]];wb.recalculate();assert.equal(result(),t.expected);
  formulaResults.push({...t,recalculation:'passed',input_change_restore:'passed'});
 }
 for(const [_,sheet,range,name] of cases.filter(x=>x[0]===file)){
  // Combined lists use the export's own sheet name; do not rename any workbook tab.
  const selected=sheet==='Joist BOM Print'&&file.startsWith('file-workflows/')?wb.worksheets.getItemAt(0):wb.worksheets.getItem(sheet);
  const sheetName=selected.name;
  const values=selected.getRange(range).values;
  assert(values.flat().some(x=>x!==null&&x!==''));
  assert(!values.flat().some(x=>typeof x==='string'&&/^#(REF!|DIV\/0!|VALUE!|NAME\?|NUM!|SPILL!|N\/A)$/.test(x)));
  const inspected=await wb.inspect({kind:'table',sheetId:sheetName,range,tableMaxRows:18,tableMaxCols:24,maxChars:10000});
  await fs.writeFile(out+name+'-inspect.json',inspected.ndjson);
  const preview=await wb.render({sheetName,range,scale:1.2,format:'png'});
  await fs.writeFile(out+name+'-preview.png',new Uint8Array(await preview.arrayBuffer()));
  renders.push({file,sheet:sheetName,range,preview:name+'-preview.png'});console.log('Rendered',name);
 }
 assert.equal(crypto.createHash('sha256').update(await fs.readFile(root+file)).digest('hex'),hashes.get(file),'Inspection modified original '+file);
 await fs.writeFile(out+'workbook-worker-'+crypto.createHash('sha256').update(file).digest('hex').slice(0,16)+'.json',JSON.stringify({status:'passed',file,formulas:formulaResults,renders,original_unchanged:true},null,2)+'\n');
}else{
 // Isolate each imported workbook: a stalled artifact renderer cannot retain the entire run indefinitely.
 for(const file of files){
  const result=spawnSync(process.execPath,[fileURLToPath(import.meta.url),'--workbook',file],{cwd:process.cwd(),encoding:'utf8',timeout:180000,killSignal:'SIGKILL',maxBuffer:8*1024*1024});
  if(result.stdout)process.stdout.write(result.stdout);if(result.stderr)process.stderr.write(result.stderr);
  if(result.error||result.status!==0){
   await fs.writeFile(out+'v40-workbook-render-check.json',JSON.stringify({status:'failed',file,error:String(result.error??'Worker exited '+result.status),formulas:formulaResults,renders,visual_inspection:'incomplete'},null,2)+'\n');
   throw result.error??new Error('Workbook worker failed: '+file);
  }
  const part=JSON.parse(await fs.readFile(out+'workbook-worker-'+crypto.createHash('sha256').update(file).digest('hex').slice(0,16)+'.json','utf8'));
  assert.equal(part.status,'passed');assert.equal(part.file,file);formulaResults.push(...part.formulas);renders.push(...part.renders);
 }
await fs.writeFile(out+'v40-workbook-render-check.json',JSON.stringify({status:'passed',formulas:formulaResults,renders,originals_unchanged:true,visual_inspection:'pending'},null,2)+'\n');
console.log(`PASS: ${formulaResults.length} formula change/recalculate/restore checks; ${renders.length} workbook previews; original files unchanged.`);

}
