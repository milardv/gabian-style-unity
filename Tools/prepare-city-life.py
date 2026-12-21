"""OSM sport geometry and fictional dive spots derived from the prepared IGN coast."""
import pathlib,json,math,struct,numpy as np
from shapely.geometry import Polygon,Point,LineString
from shapely.ops import unary_union,nearest_points
root=pathlib.Path(__file__).resolve().parents[1];folder=root/'ExternalData/Marseille';m=json.loads((folder/'manifest.json').read_text());tiles=m['tiles'];cache={}
def height(x,z,roof=False):
 s=next((t for t in tiles if t['w']<=x<=t['e'] and t['n']<=z<=t['s']),None)
 if not s:return None
 if s['id']not in cache:
  raw=(folder/(s['id']+'-near.bin')).read_bytes();n=struct.unpack('<i',raw[:4])[0];cache[s['id']]=(n,np.frombuffer(raw[20:],dtype='<f4').reshape(2,n,n))
 n,h=cache[s['id']];u=(x-s['w'])/(s['e']-s['w'])*(n-1);v=(z-s['n'])/(s['s']-s['n'])*(n-1);i=min(n-2,int(u));j=min(n-2,int(v));a=u-i;b=v-j;h=h[int(roof)];nw,ne,sw,se=h[j,i],h[j,i+1],h[j+1,i],h[j+1,i+1];return float(nw+a*(ne-nw)+b*(sw-nw)if a+b<=1 else se+(1-a)*(sw-se)+(1-b)*(ne-se))
land=unary_union([Polygon([(p['x'],p['z'])for p in g['rings'][0]['points']], [[(p['x'],p['z'])for p in r['points']]for r in g['rings'][1:]]).buffer(0)for g in m['polygons']]);sea=Polygon([(p['x'],p['z'])for p in m['water']['points']]).difference(land)
R=6378137;scale=math.cos(math.radians(43.29648));mx=R*math.radians(5.36978);my=R*math.log(math.tan(math.pi/4+math.radians(43.29648)/2))
def local(p):return ((R*math.radians(p['lon'])-mx)*scale,-(R*math.log(math.tan(math.pi/4+math.radians(p['lat'])/2))-my)*scale)
pitches=[]
raw=json.loads((root/'ExternalData/Sources/marseille-sports-osm.json').read_text())
for e in raw['elements']:
 sport=e.get('tags',{}).get('sport','');kind='tennis'if 'tennis'in sport else 'football'if 'soccer'in sport else None
 if not kind or len(e.get('geometry',[]))<4:continue
 polygon=Polygon([local(p)for p in e['geometry']]).buffer(0)
 if polygon.is_empty or polygon.geom_type!='Polygon':continue
 c=polygon.centroid;y=height(c.x,c.y)
 if y is None:continue
 rect=list(polygon.minimum_rotated_rectangle.exterior.coords);edges=[(math.dist(a,b),b[0]-a[0],b[1]-a[1])for a,b in zip(rect,rect[1:])];length,dx,dz=max(edges);width=min(a[0]for a in edges)
 if kind=='tennis'and(width>20 or length>40):continue
 if width<5 or length<12:continue
 stadium=kind=='football'and math.hypot(c.x-2116.24,c.y-2969.35)<130
 pitches.append(dict(id=str(e['id']),name=e.get('tags',{}).get('name',kind),kind=kind,x=round(c.x,3),z=round(c.y,3),y=round(y,3),width=round(width,2),length=round(length,2),yaw=round(math.degrees(math.atan2(dx,-dz)),3),stadium=stadium,osm='https://www.openstreetmap.org/way/'+str(e['id'])))
dives=[]
boundaries=list(land.boundary.geoms)if hasattr(land.boundary,'geoms')else[land.boundary]
for line in boundaries:
 for distance in np.arange(0,line.length,85):
  edge=line.interpolate(float(distance));chosen=None
  for angle in np.arange(0,2*math.pi,math.pi/8):
   dx,dz=math.sin(angle),math.cos(angle);p=Point(edge.x+dx*4,edge.y+dz*4);w=Point(edge.x-dx*6,edge.y-dz*6)
   if not land.contains(p)or not sea.contains(w.buffer(2)):continue
   y=height(p.x,p.y);top=height(p.x,p.y,True)
   if y is None or not 2.5<=y<=22 or top-y>1.6 or height(w.x,w.y)is None:continue
   if any(math.hypot(p.x-d['x'],p.y-d['z'])<70 for d in dives):continue
   chosen=dict(id='dive-'+str(len(dives)),x=round(p.x,3),z=round(p.y,3),y=round(y,3),wx=round(w.x,3),wz=round(w.y,3),bridge=False);break
  if chosen:dives.append(chosen)
# Hero scene on the supplied Vallon des Auffes bridge, not a surveyed diving platform.
bx,bz=-1564.0867,1235.5848;water=nearest_points(Point(bx,bz),sea.buffer(-3))[1];h=height(bx,bz)or 0
for angle in np.arange(0,2*math.pi,math.pi/8):
 w=Point(bx+math.sin(angle)*9,bz+math.cos(angle)*9)
 if sea.contains(w.buffer(2)):water=w;break
dives.insert(0,dict(id='vallon-bridge',x=bx,z=bz,y=round(h+9.25,3),wx=round(water.x,3),wz=round(water.y,3),bridge=True))
(folder/'sports-osm.json').write_text(json.dumps(dict(source='OpenStreetMap contributors',license='ODbL 1.0',date='2026-10-11',attribution='https://www.openstreetmap.org/copyright',pitches=pitches),ensure_ascii=False,separators=(',',':')))
(folder/'dive-scenes.json').write_text(json.dumps(dict(source='Fictional scenes derived from prepared IGN coast and height data, not real diving locations',spots=dives),separators=(',',':')))
print('Sports:',len(pitches),'football:',sum(p['kind']=='football'for p in pitches),'tennis:',sum(p['kind']=='tennis'for p in pitches),'stadium:',sum(p['stadium']for p in pitches),'dive scenes:',len(dives))
