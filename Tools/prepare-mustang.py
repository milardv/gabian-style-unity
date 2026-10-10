"""Convert supplied OBJ, keep source, simplify meshes and separate actual wheel islands."""
import bpy,pathlib,json,collections,math
root=pathlib.Path(__file__).resolve().parents[1];source=next((root/'ExternalModels/Mustang').rglob('Mesh.obj'));out=root/'Assets/Gabian/Models/Mustang';out.mkdir(parents=True,exist_ok=True)
source.with_suffix('.mtl').write_text('\n'.join('newmtl '+name+'\nKd 1 1 1\n' for name in ['surfaceShader9SG','surfaceShader10SG','surfaceShader11SG','surfaceShader12SG']))
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.wm.obj_import(filepath=str(source));objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];bpy.ops.object.select_all(action='DESELECT')
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();obj=bpy.context.object;obj.name='MustangBody';bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
# Recover disconnected wheel components in Blender coordinates (Z up).
parents=list(range(len(obj.data.vertices)))
def find(a):
 while parents[a]!=a:parents[a]=parents[parents[a]];a=parents[a]
 return a
for edge in obj.data.edges:
 a,b=map(find,edge.vertices);parents[b]=a
parts=collections.defaultdict(list)
for v in obj.data.vertices:parts[find(v.index)].append(v.index)
report=[];wheel_groups=collections.defaultdict(set)
for ids in parts.values():
 pts=[obj.data.vertices[i].co for i in ids];lo=[min(p[i]for p in pts)for i in range(3)];hi=[max(p[i]for p in pts)for i in range(3)];center=[(a+b)/2 for a,b in zip(lo,hi)];size=[b-a for a,b in zip(lo,hi)]
 if len(ids)>80:report.append(dict(vertices=len(ids),center=center,size=size))
 if abs(center[0])>11 and center[2]<10 and size[0]<7 and size[1]<16 and size[2]<16 and len(ids)>15:
  # Wheels occupy the four lower outer corners; separate intact islands, never slice fenders.
  if abs(center[1])>18 and abs(center[1])<34:wheel_groups[('L' if center[0]<0 else 'R')+('F' if center[1]<0 else 'B')].update(ids)
for name,ids in wheel_groups.items():obj.vertex_groups.new(name=name).add(list(ids),1,'REPLACE')
for name in wheel_groups:
 bpy.context.view_layer.objects.active=obj;bpy.ops.object.select_all(action='DESELECT');obj.select_set(True)
 obj.vertex_groups.active_index=obj.vertex_groups[name].index
 before=set(bpy.context.scene.objects);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='DESELECT');bpy.ops.object.vertex_group_select();bpy.ops.mesh.separate(type='SELECTED');bpy.ops.object.mode_set(mode='OBJECT')
 for new in set(bpy.context.scene.objects)-before:new.name='Wheel_'+name
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];total=sum(sum(len(p.vertices)-2 for p in o.data.polygons)for o in meshes)
for i,o in enumerate(meshes):
 o.name='MustangBody' if o==obj else o.name;bpy.context.view_layer.objects.active=o
 mod=o.modifiers.new('Web LOD','DECIMATE');mod.ratio=min(1,32000/max(total,1));bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(out/'Mustang.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
# Dedicated reduced model for ambient traffic.
for o in meshes:
 bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Traffic LOD','DECIMATE');mod.ratio=.25;bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.export_scene.fbx(filepath=str(out/'MustangTraffic.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
(root/'ExternalModels/Mustang/preparation.json').write_text(json.dumps(dict(originalTriangles=total,trafficTriangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons)for o in meshes),components=report),indent=2));print('Mustang source triangles:',total,'; traffic:',sum(sum(len(p.vertices)-2 for p in o.data.polygons)for o in meshes))
