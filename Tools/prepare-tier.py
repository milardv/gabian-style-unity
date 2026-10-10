"""Convert the user-supplied GLB, preserving textures and original archive."""
import bpy,json,pathlib,math
from mathutils import Vector,Matrix
root=pathlib.Path(__file__).resolve().parents[1];out=root/'ExternalModels/Prepared/Tier';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(root/'ExternalModels/TierScooter/source/Scooter.glb'))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];report=[]
for o in objects:report.append(dict(name=o.name,center=list(o.matrix_world.translation),materials=[m.name for m in o.data.materials],triangles=sum(len(p.vertices)-2 for p in o.data.polygons)))
# The GLB faces +X. Rotate to Blender +Y, subsequently exported as Unity +Z.
markers={'Deck':(-.09,0,.233),'GripLeft':(.282,.167,1.493),'GripRight':(.282,-.167,1.493)}
for name,point in markers.items():
 marker=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(marker);marker.location=Matrix.Rotation(math.pi/2,4,'Z')@Vector(point);marker.select_set(True)
for o in objects:o.matrix_world=Matrix.Rotation(math.pi/2,4,'Z')@o.matrix_world
for image in bpy.data.images:
 if image.type=='IMAGE':
  image.filepath_raw=str(out/(image.name.split('.')[0]+'.png'));image.file_format='PNG';image.save()
for m in bpy.data.materials:
 if not m.use_nodes:continue
 for node in m.node_tree.nodes:
  if node.type=='TEX_IMAGE' and node.image:node.image.filepath=str(out/(node.image.name.split('.')[0]+'.png'))
bpy.ops.object.select_all(action='DESELECT')
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();model=bpy.context.object;model.name='TierScooter'
triangles=sum(len(p.vertices)-2 for p in model.data.polygons);mod=model.modifiers.new('Web simplification','DECIMATE');mod.ratio=min(1,14000/max(1,triangles));bpy.ops.object.modifier_apply(modifier=mod.name)
for name in markers:bpy.data.objects[name].select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'TierScooter.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='COPY',embed_textures=False,apply_scale_options='FBX_SCALE_ALL')
(root/'ExternalModels/TierScooter/import-report.json').write_text(json.dumps(dict(originalTriangles=triangles,preparedTriangles=sum(len(p.vertices)-2 for p in model.data.polygons),objects=report,materials=[dict(name=m.name,color=list(m.diffuse_color),textures=[dict(node=n.name,image=n.image.name,path=n.image.filepath)for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]if m.use_nodes else [])for m in model.data.materials]),indent=2));print('Prepared TierScooter',triangles,flush=True)
