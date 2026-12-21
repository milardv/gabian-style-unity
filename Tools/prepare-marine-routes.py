"""Fictional traffic over prepared measured coast polygons; no AIS data or real schedules."""
import pathlib,json,heapq,math,random,argparse
parser=argparse.ArgumentParser();parser.add_argument("--output",type=pathlib.Path);args=parser.parse_args()
from shapely.geometry import Polygon,Point,LineString,box
from shapely.ops import unary_union
from shapely import affinity
from shapely.prepared import prep
root=pathlib.Path(__file__).resolve().parents[1];manifest=json.loads((root/'ExternalData/Marseille/manifest.json').read_text());land=unary_union([Polygon([(p['x'],p['z'])for p in g['rings'][0]['points']], [[(p['x'],p['z'])for p in ring['points']]for ring in g['rings'][1:]]).buffer(0) for g in manifest['polygons']]);sea=Polygon([(p['x'],p['z'])for p in manifest['water']['points']]).difference(land);rng=random.Random(684)
bounds=json.loads((root/'ExternalModels/Harbor/unity-bounds.json').read_text());sizes={r['id']:(r['length'],r['width']) for r in bounds};sizes['historic-sloop']=(6,2.5)
water=prep(sea);occupied=[];boat_shapes=[];berths=[];trips=[];pontoons=[]
def footprint(x,z,heading,length,width):
 shape=box(-width/2-1,-length/2-1,width/2+1,length/2+1);shape=affinity.rotate(shape,heading,use_radians=True);return affinity.translate(shape,xoff=x,yoff=z)
def berth(model,port,x,z,heading,region=None):
 length,width=sizes[model];best=None
 for dx in (range(-150,151,10) if region is None else [0]):
  for dz in (range(-150,151,10) if region is None else [0]):
   shape=footprint(x+dx,z+dz,heading,length,width)
   if water.contains(shape) and (region is None or (region.covers(shape) and not shape.intersects(channels[port]))) and not any(shape.intersects(other)for other in occupied):
    rank=dx*dx+dz*dz
    if best is None or rank<best[0]:best=(rank,x+dx,z+dz,shape)
 if best:
  _,x,z,shape=best;occupied.append(shape);boat_shapes.append(shape);berths.append(dict(id='berth-'+str(len(berths)),model=model,port=port,x=x,z=z,heading=heading));return x,z
 return None
# Basin envelopes follow the prepared coast, not an arbitrary offshore circle.
# Keep a navigation corridor free of moored hulls in every basin.
port_specs={
 'Vieux-Port':((-630,0,260,460),(-120,215),(-650,240),140,45),
 'Frioul':((-5410,1970,-4840,2250),(-5030,2110),(-4760,2080),90,35),
 'Pointe-Rouge':((-535,5770,-130,6065),(-260,5870),(-560,6070),110,30),
 'Les Goudes':((-2070,8860,-1880,9070),(-1940,8970),(-2070,9060),24,12),
 'Vallon des Auffes':((-1690,1165,-1490,1305),(-1525,1235),(-1730,1200),18,9),
 'Madrague de Montredon':((-1540,7040,-1330,7190),(-1380,7090),(-1580,7210),28,12),
 'Callelongue':((-1390,9340,-1200,9700),(-1270,9420),(-1370,9730),18,8),
}
ports={name:spec[1] for name,spec in port_specs.items()}
channels={name:LineString([spec[1],spec[2]]).buffer(spec[4]) for name,spec in port_specs.items()}
small=[k for k in sizes if k not in ['titanic','type-054a-class-frigate','boat-03b']]
pleasure=['boat-a','historic-sloop','bateau-riva-boat','boat-4d','boat','fishing-boat','rowing-boat']
# Vieux-Port: paired stern-to pontoon berths, closely spaced like a marina.
vp=port_specs['Vieux-Port'];vp_region=box(*vp[0]);pontoon_shapes=[]
def pontoon(a,b,width=2.2):
 shape=LineString([a,b]).buffer(width/2,cap_style=2)
 if not water.contains(shape) or shape.intersects(channels['Vieux-Port']) or any(shape.intersects(hull)for hull in boat_shapes):return False
 pontoon_shapes.append(shape);occupied.append(shape);pontoons.append(dict(port='Vieux-Port',ax=a[0],az=a[1],bx=b[0],bz=b[1],width=width));return True
spines={0:[],1:[]}
for x in range(-540,231,28):
 rows=[z for z in range(25,450)if water.contains(Point(x,z))]
 if not rows:continue
 lo,hi=min(rows),max(rows);mid=215+(x+120)*(-25/330)
 for bank,start,end in [(0,lo+5,min(lo+105,mid-53)),(1,hi-5,max(hi-140,mid+53))]:
  if abs(end-start)<15:continue
  a,b=(x,start),(x,end)
  if not pontoon(a,b):continue
  spines[bank].append(a)
  for z in range(math.ceil((min(start,end)+4)/5)*5,int(max(start,end)-4),5):
   for side in [-1,1]:
    model=rng.choice(['boat-a','boat-a','bateau-riva-boat','rowing-boat','historic-sloop'])
    length,width=sizes[model];bx=x+side*(length*.5+2.5)
    berth(model,'Vieux-Port',bx,z,math.pi/2*side,vp_region)
for points in spines.values():
 for a,b in zip(points,points[1:]):
  if abs(b[0]-a[0])<=30:pontoon(a,b,2.8)
print('Vieux-Port pontons',len(pontoons),'amarrages',len(berths),flush=True)
for port,(envelope,inside,mouth,target,clearance) in port_specs.items():
 if port=='Vieux-Port':continue
 region=box(*envelope);narrow=clearance<=12
 models=['boat','rowing-boat','historic-sloop','boat-a'] if narrow else pleasure
 grid=[(x,z)for x in range(math.ceil(envelope[0]/12)*12,int(envelope[2]),12)for z in range(math.ceil(envelope[1]/18)*18,int(envelope[3]),18)]
 rng.shuffle(grid)
 # Populate both quays first, then the pontoon rows further into the basin.
 grid.sort(key=lambda p:Point(*p).distance(land))
 before=len(berths)
 for x,z in grid:
  if len(berths)-before>=target:break
  model=rng.choice(models);heading=math.pi/2 if port=='Vieux-Port' else 0
  berth(model,port,x,z,heading,region)
 print(port,len(berths)-before,'amarrages',flush=True)
# Titanic is now underway rather than duplicated in its berth.
berth('type-054a-class-frigate','Grand Port maritime',-630,-900,-.2)
berth('boat-03b','Grand Port maritime',-660,-650,-.2)
berth('tow-boat','Grand Port maritime',-720,-470,-.2)
# Access ramps are part of the marina footprint and kept out of future boat routes.
from connect_pontoons import connect
pontoons=connect(pontoons,manifest,json.loads((root/'Assets/Gabian/Resources/TrafficRoads.json').read_text())['roads'])
for d in pontoons:
 if d.get('access'):occupied.append(LineString([(d['ax'],d['az']),(d['bx'],d['bz'])]).buffer(d['width']/2,cap_style=2))
obstacle_union=unary_union(occupied);geometry_cache={}
# Clearance protects the beam and shoreline. Large ships use the much wider northern channel.
def route(start,end,clearance,cell=15):
 if clearance not in geometry_cache:geometry_cache[clearance]=sea.buffer(-clearance).difference(obstacle_union.buffer(clearance))
 geometry=geometry_cache[clearance];valid=prep(geometry);cache={}
 def inside(k):
  if k not in cache:cache[k]=valid.contains(Point(k[0]*cell,k[1]*cell))
  return cache[k]
 def snap(p):
  center=(round(p[0]/cell),round(p[1]/cell));choices=[(center[0]+x,center[1]+y)for x in range(-max(14,math.ceil(350/cell)),max(14,math.ceil(350/cell))+1)for y in range(-max(14,math.ceil(350/cell)),max(14,math.ceil(350/cell))+1)];choices.sort(key=lambda q:(q[0]*cell-p[0])**2+(q[1]*cell-p[1])**2)
  return next((q for q in choices if inside(q)),None)
 t=snap(end)
 if t is None:return None
 # The measured shoreline can close tiny inlets. Use the reachable water component,
 # rather than trapping a route in a disconnected pocket or crossing the quay.
 components=list(geometry.geoms) if hasattr(geometry,'geoms') else [geometry]
 component=next((g for g in components if g.contains(Point(t[0]*cell,t[1]*cell))),None)
 if component is None:return None
 valid=prep(component);cache.clear();s=snap(start)
 if s is None:return None
 queue=[(0,s)];cost={s:0};parent={};directions=[(a,b)for a in [-1,0,1]for b in [-1,0,1]if a or b]
 for _ in range(180000):
  if not queue:return None
  _,p=heapq.heappop(queue)
  if p==t:break
  for dx,dz in directions:
   q=(p[0]+dx,p[1]+dz)
   if not inside(q) or (dx and dz and (not inside((p[0]+dx,p[1]))or not inside((p[0],p[1]+dz)))):continue
   c=cost[p]+math.hypot(dx,dz)
   if c<cost.get(q,math.inf):cost[q]=c;parent[q]=p;heapq.heappush(queue,(c+math.hypot(q[0]-t[0],q[1]-t[1]),q))
 else:return None
 points=[t]
 while points[-1]!=s:points.append(parent[points[-1]])
 points=[(p[0]*cell,p[1]*cell)for p in reversed(points)];simple=[points[0]];at=0
 while at<len(points)-1:
  end=at+1
  for n in range(at+2,len(points)):
   if valid.contains(LineString([points[at],points[n]])):end=n
   else:break
  simple.append(points[end]);at=end
 return simple
# Busy arrivals and departures, with staggered phases; no berth blocks the channel.
destinations={'Vieux-Port':(-2700,2000),'Frioul':(-3700,2500),'Pointe-Rouge':(-1600,6400),'Les Goudes':(-2600,8400),'Vallon des Auffes':(-2400,2600),'Madrague de Montredon':(-2100,7600),'Callelongue':(-2300,10100)}
for port,spec in port_specs.items():
 narrow=spec[4]<=12
 models=['boat','historic-sloop','boat-a','rowing-boat'] if narrow else small
 path=route(spec[1],destinations[port],3 if narrow else 9,cell=5 if narrow else 15)
 if not path and narrow:path=route(spec[1],destinations[port],2,cell=2)
 if not path:
  print('Aucun trajet navigable',port,flush=True);continue
 for i in range(20 if not narrow else 10):
  model=models[i%len(models)];speed=1.6 if model=='rowing-boat' else 2.4 if model in ['historic-sloop','boat-4d','boat-a','viking-drakkar-long-boat-low-poly'] else 4.5
  # Half the traffic stays near the harbor initially, the rest is spread along the coast.
  phase=(i*.019 if i%2==0 else .3+i*.071)%1.95
  trips.append(dict(id='trip-'+str(len(trips)),model=model,port=port,speed=speed*(.85+(i%4)*.1),phase=phase,pause=12+(i%5)*4,points=[dict(x=x,z=z)for x,z in path]))
 print(port,'navigation',len(path),'points',flush=True)
# Additional coast passages join the harbor routes; boats circulate in both directions.
for start,end in [((-1000,700),(-2400,2600)),((-2400,2600),(-1600,6400)),((-1600,6400),(-2600,8400)),((-4000,1800),(-3000,3900))]:
 path=route(start,end,10)
 if not path:continue
 for i in range(8):
  model=pleasure[i%len(pleasure)];trips.append(dict(id='coast-'+str(len(trips)),model=model,port='Rade de Marseille',speed=3+(i%4)*.7,phase=i*.247,pause=5,points=[dict(x=x,z=z)for x,z in path]))
# Departure from the Joliette channel, through the opening north of its southern breakwater.
path=route((-710,-1100),(-1800,-1900),28)
if path:trips.append(dict(id='frigate-departure',model='type-054a-class-frigate',port='Grand Port maritime',speed=3.5,phase=.3,pause=90,points=[dict(x=x,z=z)for x,z in path]))
# Ocean-going traffic: hull-length clearance keeps turns clear of the coast.
large_legs=[('titanic',(-2150,1000),(-1000,2700),1,2.4),('type-054a-class-frigate',(-2300,950),(-1100,2850),3,3.0),('boat-03b',(-1950,1100),(-900,2700),3,2.5)]
for model,start,end,count,speed in large_legs:
 clearance=max(60,sizes[model][0]*.56)
 approach=route(start,(-1250,2400),clearance,cell=30);passage=route((-1250,2400),end,clearance,cell=30)
 path=approach+passage[1:] if approach and passage else None
 if not path:print('No large route',model,flush=True);continue
 for i in range(count):trips.append(dict(id='ocean-'+model+'-'+str(i),model=model,port='Grand Port et côte marseillaise',speed=speed,phase=.83 if model=='titanic' else .17+i*.47,pause=45,points=[dict(x=x,z=z)for x,z in path]))
out=args.output or root/'Assets/Gabian/Resources/MarineRoutes.json';out.write_text(json.dumps(dict(berths=berths,trips=trips,pontoons=pontoons),ensure_ascii=False,separators=(',',':')));print(len(berths),'berths',len(trips),'trips')
(root/'ExternalModels/Harbor/routes-report.json').write_text(json.dumps(dict(berths=berths,trips=trips,pontoons=pontoons,source=manifest['source'],navigation='Fictional routes, prepared coast polygons and measured model bounds'),indent=2))
