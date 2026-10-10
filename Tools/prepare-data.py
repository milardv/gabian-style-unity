#!/usr/bin/env python3
"""Convert existing licensed Marseille data. Never contacts a demo service."""
import argparse,array,gzip,json,pathlib,shutil,struct,sys,hashlib
from PIL import Image
p=argparse.ArgumentParser();p.add_argument('--source',default='../gabian-style');a=p.parse_args()
root=pathlib.Path(__file__).resolve().parents[1];src=(root/a.source).resolve();out=root/'ExternalData/Marseille';out.mkdir(parents=True,exist_ok=True)
tiles=[]
for path in sorted((src/'public/geodata/marseille-sud-v3').glob('*.json.gz')):
 d=json.loads(gzip.decompress(path.read_bytes()));stem=path.name[:-8];w,n,e,s=d['bounds'];tiles.append(dict(id=stem,w=w,n=n,e=e,s=s))
 for tag,stride in [('far',16),('near',2)]:
  size=(d['size']-1)//stride+1;ground=[];surface=[]
  for j in range(0,d['size'],stride):
   for i in range(0,d['size'],stride):
    ix=j*d['size']+i;h=d['heights'][ix];ground.append(h if h is not None else 0);v=d.get('surfaceHeights',d['heights'])[ix];surface.append(v if v is not None else ground[-1])
  with open(out/f'{stem}-{tag}.bin','wb') as f:
   f.write(struct.pack('<i4f',size,w,n,e,s)); vals=array.array('f',ground+surface)
   if sys.byteorder!='little': vals.byteswap()
   f.write(vals.tobytes())
  with Image.open(path.with_name(stem+('-2048' if tag=='near' and path.with_name(stem+'-2048.jpg').exists() else '')+'.jpg')) as im:
   im=im.convert('RGB');im.thumbnail((512,512) if tag=='far' else (2048,2048));im.save(out/f'{stem}-{tag}.jpg',quality=87)
for name in ['sources.json','LICENSE.txt']:shutil.copy2(src/'public/geodata/marseille-sud-v3'/name,out/name)
b=json.load(open(src/'.data/marseille/boundary.json'));rings=[]
for polygon in b['polygons']:
 rings.append({'rings':[{'points':[{'x':q[0],'z':q[1]} for q in ring]} for ring in polygon]})
# Retain the original explicitly defined navigable offshore play area, not a made-up rectangular coast.
import math
origin=[5.36978,43.29648];R=6378137;scale=math.cos(math.radians(origin[1]));mx=R*math.radians(origin[0]);my=R*math.log(math.tan(math.pi/4+math.radians(origin[1])/2))
def local(lon,lat):return {'x':(R*math.radians(lon)-mx)*scale,'z':-(R*math.log(math.tan(math.pi/4+math.radians(lat)/2))-my)*scale}
water=[[5.26,43.29],[5.30,43.26],[5.32,43.22],[5.33,43.19],[5.36,43.185],[5.43,43.195],[5.49,43.22],[5.50,43.255],[5.47,43.29],[5.43,43.32],[5.38,43.34],[5.33,43.34],[5.29,43.32],[5.26,43.29]]
# The source array is extracted by Node in prepare-buildings.mjs as authoritative override.
manifest={'version':1,'origin':origin,'tiles':tiles,'polygons':rings,'water':{'points':[local(*q) for q in water]},'bounds':b['bounds'],'source':'IGN LiDAR HD / BD TOPO ; Métropole AMP orthophoto 2022 — Licence Ouverte 2.0','preparedFrom':'gabian-style/public/geodata/marseille-sud-v3'}
(out/'manifest.json').write_text(json.dumps(manifest,separators=(',',':'),ensure_ascii=False))
print(f'{len(tiles)} terrain sectors prepared in {out}')
