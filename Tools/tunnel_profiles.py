"""Game tunnel clearance below both terrain LODs, with ramps at network portals."""
import array,functools,heapq,math,struct,sys

def prepare_tunnels(roads,manifest,directory):
 @functools.lru_cache(maxsize=12)
 def tile_data(name):
  with open(directory/name,'rb')as stream:
   size,w,n,e,s=struct.unpack('<i4f',stream.read(20));values=array.array('f');values.frombytes(stream.read(size*size*4))
  if sys.byteorder!='little':values.byteswap()
  return size,w,n,e,s,values
 def ground(x,z,tag='near'):
  tile=next((t for t in manifest['tiles']if t['w']<=x<=t['e']and t['n']<=z<=t['s']),None)
  if tile is None:return None
  size,w,n,e,s,h=tile_data(tile['id']+'-'+tag+'.bin');u=max(0,min(size-1,(x-w)/(e-w)*(size-1)));v=max(0,min(size-1,(z-n)/(s-n)*(size-1)));i=min(size-2,int(u));j=min(size-2,int(v));a=u-i;b=v-j;nw,ne,sw,se=h[j*size+i],h[j*size+i+1],h[(j+1)*size+i],h[(j+1)*size+i+1]
  return nw+a*(ne-nw)+b*(sw-nw) if a+b<=1 else se+(1-a)*(sw-se)+(1-b)*(ne-se)
 tunnels=[r for r in roads.values()if r.get('level',0)<0];graph=[];points=[];keys={};paths={}
 def vertex(p):
  # Shared endpoints with missing/different Z must still connect in the road network.
  key=(round(p[0],2),round(p[2],2))
  if key not in keys:keys[key]=len(points);points.append(p);graph.append({})
  return keys[key]
 for r in tunnels:
  raw=r['points'];known=[(i,p[1])for i,p in enumerate(raw)if p[1]is not None]
  filled=[]
  for i,p in enumerate(raw):
   y=p[1]
   if y is None:y=min(known,key=lambda pair:abs(pair[0]-i))[1]if known else (ground(p[0],p[2])or 0)-7.5
   filled.append([p[0],y,p[2]])
  dense=[]
  for a,b in zip(filled,filled[1:]):
   steps=max(1,math.ceil(math.hypot(b[0]-a[0],b[2]-a[2])/2))
   for i in range(steps):dense.append([a[k]+(b[k]-a[k])*i/steps for k in range(3)])
  dense.append(filled[-1]);ids=[vertex(p)for p in dense];paths[id(r)]=ids
  for a,b in zip(ids,ids[1:]):
   if a==b:continue
   length=math.hypot(points[a][0]-points[b][0],points[a][2]-points[b][2]);graph[a][b]=length;graph[b][a]=length
 portals={i for i,links in enumerate(graph)if len(links)==1};terrain=[math.inf]*len(points)
 for r in tunnels:
  ids=paths[id(r)];half=r['width']*.5+1.8
  for k,i in enumerate(ids):
   x,y,z=points[i];prev=points[ids[max(0,k-1)]];nex=points[ids[min(len(ids)-1,k+1)]];dx=nex[0]-prev[0];dz=nex[2]-prev[2];length=max(.001,math.hypot(dx,dz))
   samples=[ground(x-dz/length*offset,z+dx/length*offset,tag)for offset in [-half,0,half]for tag in ['near','far']];samples=[h for h in samples if h is not None];surface=min(samples)if samples else y+9.0
   terrain[i]=min(terrain[i],surface)
 # Give each connected tunnel network one level floor, safely below its lowest
 # terrain point. The entrances ramp down to that level instead of following bumps.
 flat_floor=[math.inf]*len(points);seen=set()
 for start in range(len(points)):
  if start in seen:continue
  component=[];pending=[start];seen.add(start)
  while pending:
   i=pending.pop();component.append(i)
   for j in graph[i]:
    if j not in seen:seen.add(j);pending.append(j)
  interior=[i for i in component if i not in portals]
  level=min((terrain[i]-9.0 for i in interior),default=min(terrain[i]-9.0 for i in component))
  for i in component:flat_floor[i]=level
 # Maximum ramp grade is 10%; this keeps access long and gentle.
 slope=.10
 accessible=[-math.inf]*len(points);queue=[]
 for i in portals:
  x,_,z=points[i];accessible[i]=ground(x,z)or 0;heapq.heappush(queue,(-accessible[i],i))
 while queue:
  negative,i=heapq.heappop(queue);h=-negative
  if h!=accessible[i]:continue
  for j,length in graph[i].items():
   candidate=h-slope*length
   if candidate>accessible[j]:accessible[j]=candidate;heapq.heappush(queue,(-candidate,j))
 floors=[max(flat_floor[i],accessible[i])for i in range(len(points))]
 for i in portals:
  x,_,z=points[i];floors[i]=ground(x,z)or 0
 # Only exposed approaches connected to real endpoints are opened. All covered
 # sections keep their terrain ceiling; no new hole appears in the middle.
 exposed=set(portals);pending=list(portals)
 while pending:
  i=pending.pop()
  for j in graph[i]:
   if j not in exposed and terrain[j]-floors[j]<6.2:exposed.add(j);pending.append(j)
 for r in tunnels:
  ids=paths[id(r)];r['points']=[[points[i][0],floors[i],points[i][2]]for i in ids];r['portalApproaches']=[i in exposed for i in ids];r['portalEnds']=[i in portals for i in ids];r['portalFrames']=[i not in exposed and any(j in exposed for j in graph[i])for i in ids]
 print(len(tunnels),'underground roads;',len(portals),'connected portal endpoints; flat floor 9m below terrain; maximum ramp slope',slope)
