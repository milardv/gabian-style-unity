"""Sample existing IGN BD TOPO road lines, excluding ferries and motorways."""
import json,pathlib,math
root=pathlib.Path(__file__).resolve().parents[1];roads={}
for p in sorted((root/'../gabian-style/.data/marseille').glob('roads-v2-*.json')):
 for r in json.loads(p.read_text()).get('roads',[]):roads[r['id']]=r
stations=[];cells=set();bounds=json.loads((root/'ExternalData/Marseille/manifest.json').read_text())['bounds']
for key,r in sorted(roads.items()):
 if r.get('nature')!='Route à 1 chaussée':continue
 distance=0;next_at=50
 for a,b in zip(r['points'],r['points'][1:]):
  dx,dz=b[0]-a[0],b[2]-a[2];length=math.hypot(dx,dz)
  if length<.1:continue
  while next_at<=distance+length:
   t=max(0,min(1,(next_at-distance)/length));offset=min(4,max(1,float(r.get('width')or 4)*.5+.4));x=a[0]+dx*t+-dz/length*offset;z=a[2]+dz*t+dx/length*offset;cell=(round(x/55),round(z/55))
   if cell not in cells and bounds[0]<=x<=bounds[2] and bounds[1]<=z<=bounds[3]:
    cells.add(cell);stations.append(dict(id=key+':'+str(int(next_at)),x=round(x,3),z=round(z,3),heading=round(math.atan2(dx,-dz),5)))
   next_at+=130
  distance+=length
out=root/'Assets/Gabian/Resources';out.mkdir(exist_ok=True);(out/'VespaStations.json').write_text(json.dumps(dict(source='IGN BD TOPO, données de voirie déjà préparées — Licence Ouverte 2.0',stations=stations),ensure_ascii=False,separators=(',',':')));print(len(stations),'station candidates')
