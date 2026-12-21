// Complete the existing IGN cache for every prepared terrain sector; resumable.
import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const root=path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const source=path.resolve(root,process.argv[2]||'../gabian-style');
const {marseilleBuildings}=await import(pathToFileURL(path.join(source,'lib/marseille-data.js')));
const manifest=JSON.parse(await fs.readFile(path.join(root,'ExternalData/Marseille/manifest.json')));
const queue=[];
for(const tile of manifest.tiles){try{await fs.access(path.join(source,'.data/marseille',`buildings-v4-toponyms-${tile.id}.json`));}catch{queue.push(tile);}}
let done=0;const failures=[];
console.log(`${queue.length} missing IGN sectors`);
async function worker(){for(;;){const tile=queue.shift();if(!tile)return;const [x,y]=tile.id.split('-').map(Number);try{let data;for(let attempt=0;attempt<3;attempt++){try{data=await marseilleBuildings(x,y);break;}catch(error){if(attempt===2)throw error;await new Promise(resolve=>setTimeout(resolve,1000*(attempt+1)));}}done++;if(done%10===0||data.buildings.length>3000)console.log(`${done} completed; ${tile.id}: ${data.buildings.length} buildings`);}catch(error){failures.push(tile.id);console.error(`${tile.id}: ${error.message}`);}}}
await Promise.all([worker(),worker(),worker()]);
console.log(JSON.stringify({completed:done,failed:failures}));
if(failures.length)process.exitCode=1;
