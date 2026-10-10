"""Build a connected ambient traffic graph from existing IGN roads, no live traffic data."""
import pathlib,json,math,collections
root=pathlib.Path(__file__).resolve().parents[1];roads={};manifest=json.loads((root/'ExternalData/Marseille/manifest.json').read_text());bounds=manifest['bounds']
for p in sorted((root.parent/'gabian-style/.data/marseille').glob('roads-v2-*.json')):
 for r in json.loads(p.read_text()).get('roads',[]):
  if r.get('nature')=='Route à 1 chaussée':roads[r['id']]=r
nodes=[];grid=collections.defaultdict(list)
def node(p):
 x,y,z=p;y=y or 0;cell=(round(x/6),round(z/6))
 for i in range(cell[0]-1,cell[0]+2):
  for j in range(cell[1]-1,cell[1]+2):
   for k in grid[i,j]:
    n=nodes[k]
    if math.hypot(x-n['x'],z-n['z'])<5 and abs(y-n['y'])<3:return k
 k=len(nodes);nodes.append(dict(x=round(x,2),y=round(y,2),z=round(z,2)));grid[cell].append(k);return k
edges=[]
for key,r in sorted(roads.items()):
 pts=r['points'];width=float(r.get('width') or 4)
 if len(pts)<2 or width<2.5:continue
 if not any(bounds[0]<=p[0]<=bounds[2] and bounds[1]<=p[2]<=bounds[3] for p in pts):continue
 length=sum(math.hypot(b[0]-a[0],b[2]-a[2])for a,b in zip(pts,pts[1:]))
 if length<12:continue
 a,b=node(pts[0]),node(pts[-1])
 edges.append(dict(id=key,a=a,b=b,width=width,length=round(length,2),points=[dict(x=round(p[0],2),z=round(p[2],2),y=round(p[1] or 0,2))for p in pts]))
out=root/'Assets/Gabian/Resources/TrafficRoads.json';out.write_text(json.dumps(dict(source='Voirie IGN BD TOPO déjà préparée, Licence Ouverte 2.0. Sens de circulation et signalisation non disponibles : trafic fictif bidirectionnel.',nodes=nodes,roads=edges),ensure_ascii=False,separators=(',',':')));print(len(edges),'roads;',len(nodes),'junctions; widths:',collections.Counter(round(r['width'])for r in edges))
