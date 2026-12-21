"""Export street segments from the existing licensed IGN road data."""
import pathlib,json,math
root=pathlib.Path(__file__).resolve().parents[1];roads={}
for p in sorted((root/'../gabian-style/.data/marseille').glob('roads-v2-*.json')):
 for r in json.loads(p.read_text()).get('roads',[]):roads[r['id']]=r
bounds=json.loads((root/'ExternalData/Marseille/manifest.json').read_text())['bounds'];names=[''];ids={'':0};segments=[]
for r in roads.values():
 if r.get('nature')=='Bac ou liaison maritime':continue
 name=(r.get('name')or '').strip()
 if name not in ids:ids[name]=len(names);names.append(name)
 for a,b in zip(r['points'],r['points'][1:]):
  if max(a[0],b[0])<bounds[0] or min(a[0],b[0])>bounds[2] or max(a[2],b[2])<bounds[1] or min(a[2],b[2])>bounds[3]:continue
  length=math.hypot(b[0]-a[0],b[2]-a[2]);n=max(1,math.ceil(length/70))
  for i in range(n):
   t=i/n;u=(i+1)/n;segments.append([round(a[0]+(b[0]-a[0])*t,2),round(a[2]+(b[2]-a[2])*t,2),round(a[0]+(b[0]-a[0])*u,2),round(a[2]+(b[2]-a[2])*u,2),ids[name],float(r.get('width')or 4)])
p=root/'ExternalData/Marseille/streets.json';p.write_text(json.dumps(dict(source='IGN BD TOPO — Licence Ouverte 2.0 ; voirie préparée dans gabian-style',names=names,segments=segments),ensure_ascii=False,separators=(',',':')));print(len(segments),'segments,',len(names)-1,'street names')

# Flat numeric arrays are supported by Unity JsonUtility, unlike the web's nested arrays.
native=root/'Assets/Gabian/Resources/StreetNames.json'
native.write_text(json.dumps(dict(names=names,segments=[value for segment in segments for value in segment]),ensure_ascii=False,separators=(',',':')))
