#!/usr/bin/env python3
"""Infer tree candidates from orthophoto colour and IGN canopy height; not a tree survey."""
import json, pathlib, math, struct, array, collections
from PIL import Image
root=pathlib.Path(__file__).resolve().parents[1]; data=root/'ExternalData/Marseille'; manifest=json.loads((data/'manifest.json').read_text()); source=root.parent/'gabian-style/.data/marseille'
roads=collections.defaultdict(list)
for s in json.loads((data/'streets.json').read_text())['segments']:
 ax,az,bx,bz,_,width=s
 for i in range(math.floor(min(ax,bx)/40)-1,math.floor(max(ax,bx)/40)+2):
  for j in range(math.floor(min(az,bz)/40)-1,math.floor(max(az,bz)/40)+2): roads[i,j].append(s)
def distance(x,z,s):
 ax,az,bx,bz=s[:4];dx,dz=bx-ax,bz-az;t=max(0,min(1,((x-ax)*dx+(z-az)*dz)/max(.001,dx*dx+dz*dz)));return math.hypot(x-ax-t*dx,z-az-t*dz)
def inside(x,z,ring):
 hit=False
 for a,b in zip(ring,ring[1:]+ring[:1]):
  if (a[1]>z)!=(b[1]>z) and x<(b[0]-a[0])*(z-a[1])/(b[1]-a[1])+a[0]:hit=not hit
 return hit
count=0
for tile in manifest['tiles']:
 path=data/(tile['id']+'-near.bin'); image=data/(tile['id']+'-near.jpg')
 if not path.exists() or not image.exists():continue
 raw=path.read_bytes(); n,w,north,e,south=struct.unpack_from('<i4f',raw);h=array.array('f');h.frombytes(raw[20:]); grid=collections.defaultdict(list)
 buildings=source/('buildings-v4-toponyms-'+tile['id']+'.json')
 if buildings.exists():
  for b in json.loads(buildings.read_text()).get('buildings',[]):
   rings=b['rings'];coords=rings[0]
   for i in range(math.floor(min(p[0] for p in coords)/40),math.floor(max(p[0] for p in coords)/40)+1):
    for j in range(math.floor(min(p[1] for p in coords)/40),math.floor(max(p[1] for p in coords)/40)+1):grid[i,j].append(rings)
 size=max(1,round((e-w)/7)); rgb=Image.open(image).convert('RGB').resize((size,size));pix=rgb.load();trees=[];occupied=set()
 for j in range(size):
  for i in range(size):
   r,g,b=pix[i,j]
   if g<37 or g<r*1.025 or g<b*1.06 or max(r,g,b)-min(r,g,b)<9:continue
   seed=(i*73856093^j*19349663^int(w)*83492791)&65535;x=w+(i+.25+(seed%100)/200)*(e-w)/size;z=north+(j+.25+((seed//100)%100)/200)*(south-north)/size
   ix=round((x-w)/(e-w)*(n-1));iy=round((z-north)/(south-north)*(n-1));k=iy*n+ix;ground=h[k];height=h[n*n+k]-ground
   if not math.isfinite(height) or not math.isfinite(ground) or ground<.5 or height<2.7 or height>24:continue
   cell=(math.floor(x/40),math.floor(z/40))
   if any(inside(x,z,rings[0]) and not any(inside(x,z,hole) for hole in rings[1:]) for rings in grid[cell]):continue
   if any(distance(x,z,s)<max(1.4,s[5]/2+.8) for s in roads[cell]):continue
   near=(round(x/5),round(z/5))
   if near in occupied:continue
   occupied.add(near);trees.append(dict(x=round(x,2),z=round(z,2),height=round(max(4,min(18,height)),2),variant=seed%2,yaw=seed%360))
 tile['trees']=bool(trees);count+=len(trees);(data/(tile['id']+'-trees.json')).write_text(json.dumps(dict(trees=trees),separators=(',',':')))
manifest['vegetationSource']='Placement estimé depuis orthophotos métropolitaines 2022 / IGN BD ORTHO et hauteurs IGN LiDAR HD ; exclusion bâtiments et routes BD TOPO. Licence Ouverte 2.0. Ce ne sont pas des arbres relevés individuellement.'
manifest['treeCandidates']=count;(data/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,separators=(',',':')));print(count,'tree candidates')
