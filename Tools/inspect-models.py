import bpy,json,pathlib
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1];result={}
paths={'human':next((root/'ExternalModels/AdultMan/original').rglob('*.fbx')),'shirt':root/'ExternalModels/maillot-olympique-de-marseille/unpacked/MaillotOM.gltf','bridge':root/'ExternalModels/pont-de-la-vallee-des-auffes-marseille/source/model.glb','chapel':root/'ExternalModels/chapelle-la-vieille-charite-marseille/unpacked/hospice.obj'}
for name,p in paths.items():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 if p.suffix=='.fbx':bpy.ops.import_scene.fbx(filepath=str(p))
 elif p.suffix=='.obj':bpy.ops.wm.obj_import(filepath=str(p))
 else:bpy.ops.import_scene.gltf(filepath=str(p))
 objs=[]
 for o in bpy.context.scene.objects:
  d={'name':o.name,'type':o.type,'rotation':list(o.rotation_euler),'scale':list(o.scale)}
  if o.type=='MESH':
   points=[o.matrix_world@Vector(v)for v in o.bound_box];d.update(vertices=len(o.data.vertices),faces=len(o.data.polygons),min=[min(v[i]for v in points)for i in range(3)],max=[max(v[i]for v in points)for i in range(3)],materials=[m.name for m in o.data.materials if m])
  if o.type=='ARMATURE':d.update(bones=[{'name':b.name,'head':list(b.head_local),'tail':list(b.tail_local)}for b in o.data.bones])
  objs.append(d)
 result[name]={'objects':objs,'actions':[{'name':a.name,'frames':list(a.frame_range)}for a in bpy.data.actions]}
 (root/'ExternalModels/model-inspection.json').write_text(json.dumps(result,indent=2))
 print(name,json.dumps(result[name])[:1500],flush=True)
