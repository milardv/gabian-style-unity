// Cloudflare static bundle. Files must stay under 25 MiB and the edge ignores a stored Content-Encoding,
// so Unity gzip files are split into raw parts and decompressed in the browser (pages-boot.js).
import fs from 'node:fs/promises';import path from 'node:path';import {fileURLToPath} from 'node:url';import {stampWeb} from './stamp-web.mjs';
const root=path.dirname(path.dirname(fileURLToPath(import.meta.url))),web=path.join(root,'Builds/Web'),dist=path.join(root,'dist'),PART=4*1024*1024;
await stampWeb(root);
await fs.rm(dist,{recursive:true,force:true});
await fs.cp(web,dist,{recursive:true,filter:src=>!src.endsWith('.gz')&&path.basename(src)!=='build-report.json'});
await fs.cp(path.join(root,'ExternalData/Marseille'),path.join(dist,'StreamingAssets/Marseille'),{recursive:true});
const parts={};let total=0;
for(const name of await fs.readdir(path.join(web,'Build'))){if(!name.endsWith('.gz'))continue;const bytes=await fs.readFile(path.join(web,'Build',name));let count=0;total+=bytes.length;
  for(let start=0;start<bytes.length;start+=PART)await fs.writeFile(path.join(dist,'Build',`${name}.${count++}`),bytes.subarray(start,start+PART));
  parts['Build/'+name]=count;}
await fs.writeFile(path.join(dist,'pages-boot.js'),`'use strict';
const gabianParts=${JSON.stringify(parts)},gabianTypes={codeUrl:'application/wasm',frameworkUrl:'text/javascript',dataUrl:'application/octet-stream'};
const unityBoot=window.bootUnity;
window.bootUnity=async config=>{const text=document.getElementById('load-text'),urls=Object.keys(gabianTypes).filter(k=>gabianParts[config[k].split('?')[0]]);const total=${total};let loaded=0;
  // Morceaux courts et relancés : certains réseaux coupent les longs transferts HTTP/3 en cours de route.
  const part=async url=>{for(let attempt=1;;attempt++){let got=0;try{const r=await fetch(url,attempt>1?{cache:'reload'}:{});if(!r.ok)throw Error(url.split('?')[0]+' : HTTP '+r.status);const reader=r.body.getReader(),out=[];
    for(;;){const {done,value}=await reader.read();if(done)break;out.push(value);got+=value.length;loaded+=value.length;text.textContent='Téléchargement du jeu · '+Math.min(99,Math.round(loaded/total*100))+' %';}return new Blob(out);}
    catch(e){loaded-=got;if(attempt>=4)throw e;await new Promise(done=>setTimeout(done,500*attempt));}}};
  try{const chunks=await Promise.all(urls.flatMap(k=>{const [file,query='']=config[k].split('?');return [...Array(gabianParts[file]).keys()].map(i=>part(file+'.'+i+(query&&'?'+query)));}));
    let index=0;for(const k of urls){const count=gabianParts[config[k].split('?')[0]],gz=new Blob(chunks.slice(index,index+=count));
      config[k]=URL.createObjectURL(await new Response(gz.stream().pipeThrough(new DecompressionStream('gzip')),{headers:{'Content-Type':gabianTypes[k]}}).blob());}
  }catch(e){text.textContent='Le chargement a échoué : '+e.message;return;}
  return unityBoot({...config,cacheControl:url=>url.startsWith('blob:')?'no-store':'must-revalidate'});};
`);
const index=path.join(dist,'index.html');await fs.writeFile(index,(await fs.readFile(index,'utf8')).replace('<script src="app.js"></script>','<script src="app.js"></script><script src="pages-boot.js"></script>'));
if(!(await fs.readFile(index,'utf8')).includes('pages-boot.js'))throw Error('index.html : balise app.js introuvable');
console.log('dist prêt :',parts);
