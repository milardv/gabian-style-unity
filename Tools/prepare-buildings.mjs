import {readFile,writeFile} from 'node:fs/promises';
import {gunzipSync} from 'node:zlib';
import {fileURLToPath,pathToFileURL} from 'node:url';
import path from 'node:path';
const root=path.dirname(path.dirname(fileURLToPath(import.meta.url))),source=path.resolve(root,process.argv[2]||'../gabian-style'),out=path.join(root,'ExternalData/Marseille');
const {buildGeometry}=await import(pathToFileURL(path.join(source,'public/flight/buildings.js')));
const {MARSEILLE_WATER_ZONE}=await import(pathToFileURL(path.join(source,'public/flight/play-area.js')));
const manifest=JSON.parse(await readFile(path.join(out,'manifest.json')));manifest.water={points:MARSEILLE_WATER_ZONE.map(([x,z])=>({x,z}))};
let count=0;const landmarks=new Map();
for(const tile of manifest.tiles){
 const terrain=JSON.parse(gunzipSync(await readFile(path.join(source,'public/geodata/marseille-sud-v3',tile.id+'.json.gz'))));
 let data;try{data=JSON.parse(await readFile(path.join(source,'.data/marseille',`buildings-v4-toponyms-${tile.id}.json`)))}catch{tile.buildings=false;continue;}
 const geo=buildGeometry(data.buildings,terrain,data.structures),chunks=[];
 for(const [positions,uvs] of [[geo.sides,geo.uvs],[geo.roofs,geo.roofUvs],[geo.domes,new Float32Array(geo.domes.length/3*2)],[geo.towers,new Float32Array(geo.towers.length/3*2)],[geo.statues,new Float32Array(geo.statues.length/3*2)]]){
  const head=Buffer.alloc(4);head.writeInt32LE(positions.length/3);chunks.push(head,Buffer.from(positions.buffer),Buffer.from(uvs.buffer));
 }
 await writeFile(path.join(out,tile.id+'.mesh'),Buffer.concat(chunks));tile.buildings=true;count+=data.buildings.length;
 for(const l of data.landmarks||[]){const key=`${l.name}@${Math.round(l.center[0]/20)},${Math.round(l.center[1]/20)}`;landmarks.set(key,{key,name:l.name,x:l.center[0],z:l.center[1],height:l.height||0});}
}
manifest.landmarks=[...landmarks.values()];manifest.buildingCount=count;await writeFile(path.join(out,'manifest.json'),JSON.stringify(manifest));console.log(`${count} buildings, ${landmarks.size} official named landmarks prepared`);
