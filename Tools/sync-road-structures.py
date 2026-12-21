"""Cache grade separation and toll footprints from the public IGN WFS, Licence Ouverte 2.0."""
import json,pathlib,urllib.request,urllib.parse
root=pathlib.Path(__file__).resolve().parents[1];out=root/'ExternalData/Infrastructure';out.mkdir(parents=True,exist_ok=True)
def fetch(layer,where,filename,properties=None):
 query=dict(service='WFS',version='2.0.0',request='GetFeature',typeNames='BDTOPO_V3:'+layer,outputFormat='application/json',srsName='EPSG:4326',count='5000',CQL_FILTER="BBOX(geometrie,5.22,43.16,5.56,43.43,'EPSG:4326') AND "+where)
 if properties:query['propertyName']=properties
 features=[];matched=None
 while matched is None or len(features)<matched:
  query['startIndex']=str(len(features));url='https://data.geopf.fr/wfs/ows?'+urllib.parse.urlencode(query)
  with urllib.request.urlopen(url,timeout=60)as response:data=json.load(response)
  page=data.get('features',[]);matched=int(data['numberMatched'])
  if not page and len(features)<matched:raise RuntimeError('IGN response is incomplete')
  features.extend(page)
 result=dict(type='FeatureCollection',source='IGN BD TOPO V3 — Licence Ouverte 2.0',numberMatched=matched,numberReturned=len(features),features=features)
 (out/filename).write_text(json.dumps(result,ensure_ascii=False,separators=(',',':')));print(filename,len(features))
fetch('troncon_de_route',"position_par_rapport_au_sol <> '0'",'ign-road-levels.geojson','geometrie,cleabs,nature,largeur_de_chaussee,position_par_rapport_au_sol,nom_collaboratif_gauche,nom_collaboratif_droite,nom_voie_ban_gauche,nom_voie_ban_droite,etat_de_l_objet,prive,acces_vehicule_leger')
fetch('equipement_de_transport',"nature = 'Péage' AND etat_de_l_objet = 'En service'",'ign-transport.geojson')
