"""Adapt the supplied Notre-Dame model to IGN dimensions; originals are preserved."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector
from PIL import Image
root=Path(__file__).resolve().parents[1];source=next((root/'ExternalModels/BonneMere').glob('*.fbx'));out=root/'Assets/Gabian/Models/BonneMere';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(source.resolve()));obj=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.context.view_layer.objects.active=obj;obj.select_set(True);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
original=len(obj.data.polygons);top=max(v.co.z for v in obj.data.vertices)
# Fort footprint 67.30 x 81.64 m from the local BD TOPO polygons. Statue 11.20 m.
for v in obj.data.vertices:
 x,y,z=v.co;v.co.x=(x-.024)*67.300793/.928619474;v.co.y=(y+.104)*81.639152
 v.co.z=z/.30*17.5 if z<.30 else 17.5+(z-.30)/.50*44 if z<.80 else 61.5+(z-.80)/(top-.80)*11.2
obj.name='NotreDameProche';obj.data.materials.clear();mat=bpy.data.materials.new('BonneMere');obj.data.materials.append(mat)
far=obj.copy();far.data=obj.data.copy();bpy.context.collection.objects.link(far);far.name='NotreDameLointaine'
reports=[]
for o,limit,name in [(obj,80000,'BonneMere'),(far,12000,'BonneMereFar')]:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;dec=o.modifiers.new('Web detail budget','DECIMATE');dec.ratio=min(1,limit/len(o.data.polygons));bpy.ops.object.modifier_apply(modifier=dec.name);bpy.ops.export_scene.fbx(filepath=str((out/(name+'.fbx')).resolve()),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='STRIP');reports.append(dict(name=name,triangles=sum(len(p.vertices)-2 for p in o.data.polygons)))
for stem,size in [('basecolor',2048),('normal',1024),('roughness',1024),('metallic',1024)]:
 src=next((root/'ExternalModels/BonneMere/textures').glob('*_'+stem+'.*'));im=Image.open(src).convert('RGB');im.thumbnail((size,size));im.save(out/(stem+('.png' if stem=='normal' else '.jpg')),quality=91)
(out/'preparation.json').write_text(json.dumps(dict(source=str(source),originalTriangles=original,models=reports,footprint=[67.300793,81.639152],height=72.7,statueHeight=11.2,towerAnchorSource=[.024,-.104],statueSourceBottom=.8,churchFloorSource=.3,groundAltitude=138,towerTopAltitude=210.7,clocher=[101.292803,1379.621085],yaw=-48.9943),indent=2));print(json.dumps(reports))
