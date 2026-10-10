#!/usr/bin/env python3
"""Destination labels from licensed IGN roads; heights from existing terrain, no invented street numbers."""
import json, math, pathlib, struct
root=pathlib.Path(__file__).resolve().parents[1]
data=root/'ExternalData/Marseille'
manifest=json.loads((data/'manifest.json').read_text())
streets=json.loads((data/'streets.json').read_text())
tiles={}
def distance(s,x,z):
 ax,az,bx,bz=s[:4];dx=bx-ax;dz=bz-az
 t=max(0,min(1,((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz))) if dx*dx+dz*dz else 0
 return math.hypot(x-ax-t*dx,z-az-t*dz)
def height(x,z):
 for tile in manifest['tiles']:
  if tile['w']<=x<=tile['e'] and tile['n']<=z<=tile['s']:
   key=tile['id']
   if key not in tiles:
    raw=(data/f'{key}-near.bin').read_bytes();n,w,nn,e,s=struct.unpack_from('<i4f',raw)
    tiles[key]=(n,w,nn,e,s,struct.unpack_from(f'<{n*n}f',raw,20))
   n,w,nn,e,s,h=tiles[key];u=max(0,min(n-1,(x-w)/(e-w)*(n-1)));v=max(0,min(n-1,(z-nn)/(s-nn)*(n-1)))
   i=min(n-2,int(u));j=min(n-2,int(v));a=u-i;b=v-j
   return round((h[j*n+i]*(1-a)+h[j*n+i+1]*a)*(1-b)+(h[(j+1)*n+i]*(1-a)+h[(j+1)*n+i+1]*a)*b,2)
 return 0
named=[s for s in streets['segments'] if streets['names'][s[4]]]
targets=[]
for p in manifest['landmarks']:
 best=min(named,key=lambda s:distance(s,p['x'],p['z']),default=None)
 street=streets['names'][best[4]] if best and distance(best,p['x'],p['z'])<=150 else ''
 name=p['name'];address=name+(f' · près de {street}' if street and street.casefold()!=name.casefold() else '')+' · Marseille'
 targets.append(dict(key=p['key'],address=address,ground=height(p['x'],p['z'])))
out=root/'Assets/Gabian/Resources/DeliveryTargets.json'
out.write_text(json.dumps(dict(source=streets['source'],targets=targets),ensure_ascii=False,separators=(',',':')))
print(f'{len(targets)} destinations préparées')
