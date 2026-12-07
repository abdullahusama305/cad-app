import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const wb=await SpreadsheetFile.importXlsx(await FileBlob.load('outputs/dwg-v38/bridging-reference/bridging-reference.xlsx'));
wb.recalculate();const sheet=wb.worksheets.getItem('Bridging References');assert.equal(sheet.getRange('D3').values[0][0],4);assert.equal(sheet.getRange('N3').values[0][0],2);
const print=wb.worksheets.getItem('Joist BOM Print');assert.equal(print.getRange('E9').values[0][0],3);
print.getRange('E6').values=[[2]];wb.recalculate();assert.equal(print.getRange('E9').values[0][0],4);
print.getRange('E6').values=[[1]];wb.recalculate();assert.equal(print.getRange('E9').values[0][0],3);
for(const [range,name] of [['A1:E6','status'],['L2:S6','values']]){const img=await wb.render({sheetName:'Bridging References',range,scale:1.3,format:'png'});await fs.writeFile(`outputs/v38-verification/bridging-reference-${name}-preview.png`,new Uint8Array(await img.arrayBuffer()));}
console.log('PASS: reference rows render, formula total 3 → 4 → 3 in memory; original unchanged.');
