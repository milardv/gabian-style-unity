"""Prepare all cached public IGN road centerlines; sidewalks are generated game geometry."""
import json,math,pathlib,collections
root=pathlib.Path(__file__).resolve().parents[1];out=root/'ExternalData/Marseille';m=json.loads((out/'manifest.json').read_text());roads={}
for p in sorted((root.parent/'gabian-style/.data/marseille').glob('roads-v2-*.json')):
 for r in json.loads(p.read_text()).get('roads',[]):
  if r.get('nature')!='Bac ou liaison maritime':roads[r['id']]=r
# Keep grade-separated centerlines and their surveyed Z, discarded by the older cache.
source=json.loads((root/'ExternalData/Infrastructure/ign-road-levels.geojson').read_text())
R=6378137;scale=math.cos(math.radians(43.29648));mx=R*math.radians(5.36978);my=R*math.log(math.tan(math.pi/4+math.radians(43.29648)/2))
for feature in source['features']:
 p=feature['properties'];key=p['cleabs'];value=p['position_par_rapport_au_sol']
 if value not in ['-2','-1','1','2']:continue
 level=int(value)
 if p.get('etat_de_l_objet')!='En service' or p.get('prive') or p.get('acces_vehicule_leger') in ['Interdit','Physiquement impossible'] or p.get('nature') in ['Sentier','Escalier','Chemin','Piste cyclable']:continue
 geometry=feature['geometry'];lines=geometry['coordinates'] if geometry['type']=='MultiLineString' else [geometry['coordinates']]
 for part,line in enumerate(lines):
  if len(line)<2:continue
  if level>0 and any(len(c)<3 or c[2] is None or c[2]<-100 or c[2]>3000 for c in line):continue
  points=[[(R*math.radians(c[0])-mx)*scale,c[2] if len(c)>2 and c[2] is not None and -100<c[2]<3000 else None,-(R*math.log(math.tan(math.pi/4+math.radians(c[1])/2))-my)*scale]for c in line]
  name=next((p.get(n) for n in ['nom_voie_ban_gauche','nom_voie_ban_droite','nom_collaboratif_gauche','nom_collaboratif_droite'] if p.get(n)),'')
  width=max(3,min(16,float(p.get('largeur_de_chaussee')or 4.5)))
  if level<0:width=max(width,12.0)
  roads[key if part==0 else key+'-'+str(part)]=dict(id=key,name=name,nature=p['nature'],level=level,width=width,points=points)
from tunnel_profiles import prepare_tunnels
prepare_tunnels(roads,m,out)
nodes=collections.Counter()
for r in roads.values():
 for p in [r['points'][0],r['points'][-1]]:nodes[round(p[0]/3),round(p[2]/3)]+=1
pieces=[]
for r in roads.values():
 points=r['points'];distance=0;lengths=[math.hypot(b[0]-a[0],b[2]-a[2])for a,b in zip(points,points[1:])];total=sum(lengths);sidewalk=max(.8,min(1.6,float(r['width'])*.22))
 for i,(a,b) in enumerate(zip(points,points[1:])):
  length=lengths[i]
  if length<.05:continue
  def normal(k):
   prev=points[max(0,k-1)];cur=points[k];nex=points[min(len(points)-1,k+1)]
   def unit(dx,dz):
    norm=math.hypot(dx,dz);return (-dz/norm,dx/norm) if norm>.001 else None
   incoming=unit(cur[0]-prev[0],cur[2]-prev[2]);outgoing=unit(nex[0]-cur[0],nex[2]-cur[2]);incoming=incoming or outgoing;outgoing=outgoing or incoming
   nx,nz=incoming[0]+outgoing[0],incoming[1]+outgoing[1];norm=math.hypot(nx,nz)
   if norm<.001:return outgoing
   nx,nz=nx/norm,nz/norm;scale=1/max(.5,nx*outgoing[0]+nz*outgoing[1]);return(nx*scale,nz*scale)

  na,nb=normal(i),normal(i+1);junctionA=nodes[round(points[0][0]/3),round(points[0][2]/3)]>=3;junctionB=nodes[round(points[-1][0]/3),round(points[-1][2]/3)]>=3
  ca=.15*min(1,distance/5 if junctionA else 1,(total-distance)/5 if junctionB else 1);cb=.15*min(1,(distance+length)/5 if junctionA else 1,(total-distance-length)/5 if junctionB else 1)
  pieces.append(dict(id=r['id'],name=r.get('name',''),level=r.get('level',0),entrance=bool(r.get('portalApproaches')and any(r['portalApproaches'][i:i+2])),portalStart=bool(r.get('portalEnds')and r['portalEnds'][i]),portalEnd=bool(r.get('portalEnds')and r['portalEnds'][i+1]),mouthStart=bool(r.get('portalFrames')and r['portalFrames'][i]),mouthEnd=bool(r.get('portalFrames')and r['portalFrames'][i+1]),ay=round(a[1] or 0,3),by=round(b[1] or 0,3),ax=round(a[0],3),az=round(a[2],3),bx=round(b[0],3),bz=round(b[2],3),nax=round(na[0],5),naz=round(na[1],5),nbx=round(nb[0],5),nbz=round(nb[1],5),width=float(r['width']),sidewalk=sidewalk,curbA=max(0,ca),curbB=max(0,cb),distance=round(distance,3)));distance+=length
count=0
for tile in m['tiles']:
 selected=[p for p in pieces if max(p['ax'],p['bx'])+p['width']/2+p['sidewalk']>=tile['w'] and min(p['ax'],p['bx'])-p['width']/2-p['sidewalk']<=tile['e'] and max(p['az'],p['bz'])+p['width']/2+p['sidewalk']>=tile['n'] and min(p['az'],p['bz'])-p['width']/2-p['sidewalk']<=tile['s']]
 (out/(tile['id']+'-roads.json')).write_text(json.dumps(dict(source='IGN BD TOPO V3 — Licence Ouverte 2.0 ; chaussées et trottoirs générés, non relevés',pieces=selected),separators=(',',':'),ensure_ascii=False));tile['roads']=bool(selected);count+=len(selected)
m['roadSource']='IGN BD TOPO V3 — Licence Ouverte 2.0 ; trottoirs générés';m['roadCount']=len(roads);m['tunnelProfile']='wide-flat-9m-grade10';(out/'manifest.json').write_text(json.dumps(m,separators=(',',':'),ensure_ascii=False));print(len(roads),'known roads;',len(pieces),'centerline segments;',count,'sector entries')
