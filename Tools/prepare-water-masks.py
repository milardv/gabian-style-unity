"""Mask satellite water using the already prepared coastline; keep source images intact."""
import json,pathlib,numpy as np
from PIL import Image
from shapely.geometry import Polygon
from shapely.ops import unary_union
from shapely import contains_xy
root=pathlib.Path(__file__).resolve().parents[1];folder=root/'ExternalData/Marseille';path=folder/'manifest.json';manifest=json.loads(path.read_text())
land=unary_union([Polygon([(p['x'],p['z'])for p in g['rings'][0]['points']], [[(p['x'],p['z'])for p in r['points']]for r in g['rings'][1:]]).buffer(0)for g in manifest['polygons']]);sea=Polygon([(p['x'],p['z'])for p in manifest['water']['points']]).difference(land)
n=512;count=0
for tile in manifest['tiles']:
 x=tile['w']+(np.arange(n)+.5)/n*(tile['e']-tile['w']);z=tile['n']+(np.arange(n)+.5)/n*(tile['s']-tile['n']);xx,zz=np.meshgrid(x,z);mask=contains_xy(sea,xx,zz);tile['waterMask']=bool(mask.any())
 if tile['waterMask']:Image.fromarray((mask*255).astype('uint8')).save(folder/(tile['id']+'-water.png'));count+=1
 else:(folder/(tile['id']+'-water.png')).unlink(missing_ok=True)
manifest['waterRendering']='Continuous world-space sea rendering across ports and offshore; original land orthophotos retained';path.write_text(json.dumps(manifest,ensure_ascii=False,separators=(',',':')));print(count,'coastal masks prepared')
