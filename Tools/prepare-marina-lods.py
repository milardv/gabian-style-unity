"""Additional low-detail shared meshes for dense moorings; originals and near LODs preserved."""
import bpy,pathlib,json
root=pathlib.Path(__file__).resolve().parents[1]
for name in ['bateau-riva-boat','boat-a','rowing-boat']:
 p=root/'Assets/Gabian/Models/Harbor'/name;bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p/'BoatFar.fbx'));objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];before=sum(len(f.vertices)-2 for o in objects for f in o.data.polygons)
 for o in objects:
  bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Marina LOD','DECIMATE');mod.ratio=min(1,600/max(1,before));bpy.ops.object.modifier_apply(modifier=mod.name)
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(p/'BoatMarina.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP');print(name,'triangles',sum(len(f.vertices)-2 for o in objects for f in o.data.polygons),flush=True)
