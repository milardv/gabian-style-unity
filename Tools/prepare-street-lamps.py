#!/usr/bin/env python3
"""Generated roadside scenery from existing IGN roads, not surveyed street furniture."""
import json,math,pathlib
root=pathlib.Path(__file__).resolve().parents[1];roads={}
for p in sorted((root/'../gabian-style/.data/marseille').glob('roads-v2-*.json')):
 for r in json.loads(p.read_text()).get('roads',[]):roads[r['id']]=r
bounds=json.loads((root/'ExternalData/Marseille/manifest.json').read_text())['bounds'];cells=set();lamps=[]
for key,r in sorted(roads.items()):
 if r.get('nature') not in ('Route à 1 chaussée','Route à 2 chaussées','Rond-point'):continue
 distance=0;next_at=12;index=0
 for a,b in zip(r['points'],r['points'][1:]):
  dx,dz=b[0]-a[0],b[2]-a[2];length=math.hypot(dx,dz)
  if length<.1:continue
  while next_at<=distance+length:
   t=max(0,min(1,(next_at-distance)/length));side=1 if index%2==0 else -1
   offset=max(2.8,float(r.get('width')or 4)*.5+.8);x=a[0]+dx*t+side*dz/length*offset;z=a[2]+dz*t-side*dx/length*offset
   cell=(round(x/24),round(z/24))
   if cell not in cells and bounds[0]<=x<=bounds[2] and bounds[1]<=z<=bounds[3]:
    cells.add(cell);lamps.append(dict(id=key+':'+str(int(next_at)),x=round(x,3),z=round(z,3),heading=round(math.degrees(math.atan2(-side*dz,-side*dx)),3)))
   index+=1;next_at+=45
  distance+=length
out=root/'Assets/Gabian/Resources/StreetLamps.json'
out.write_text(json.dumps(dict(source='IGN BD TOPO — Licence Ouverte 2.0 ; positions de lampadaires générées, non relevées',lamps=lamps),ensure_ascii=False,separators=(',',':')))
print(len(lamps),'emplacements de lampadaires générés')
