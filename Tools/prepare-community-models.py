"""Offline Blender conversion, originals preserved. Run with bpy 4.5 LTS."""
import bpy,bmesh,pathlib,math,json,sys
from mathutils import Vector,Matrix,kdtree
root=pathlib.Path(__file__).resolve().parents[1];out=root/'ExternalModels/Prepared';out.mkdir(exist_ok=True);report={}
def clear():bpy.ops.wm.read_factory_settings(use_empty=True)
def bounds(objects):
 pts=[o.matrix_world@Vector(v)for o in objects for v in o.bound_box];return Vector([min(v[i]for v in pts)for i in range(3)]),Vector([max(v[i]for v in pts)for i in range(3)])
def export(name,objects):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0]
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,path_mode='COPY',embed_textures=False,apply_scale_options='FBX_SCALE_ALL')
clear();bpy.ops.import_scene.fbx(filepath=str(next((root/'ExternalModels/AdultMan/original').rglob('*.fbx'))));arm=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');human=next(o for o in bpy.context.scene.objects if o.type=='MESH');arm.data.pose_position='REST';arm.animation_data.action=None;bpy.context.view_layer.update()
# Transfer weights from the supplied rigged human in rest pose to the fitted jersey.
points=[human.matrix_world@v.co for v in human.data.vertices];tree=kdtree.KDTree(len(points))
for i,p in enumerate(points):tree.insert(p,i)
tree.balance();old=set(bpy.context.scene.objects);bpy.ops.import_scene.gltf(filepath=str(root/'ExternalModels/maillot-olympique-de-marseille/unpacked/MaillotOM.gltf'));shirts=[o for o in bpy.context.scene.objects if o not in old and o.type=='MESH' and not o.name.startswith('Stitch') and o.name!='7.001']
for o in shirts:
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 dec=o.modifiers.new('Web garment','DECIMATE');dec.ratio=min(1,1600/max(len(o.data.polygons),1));bpy.ops.object.modifier_apply(modifier=dec.name)
 mat=o.matrix_world.copy()
 for v in o.data.vertices:
  p=mat@v.co;v.co=Vector(((p.y-.52)*1.2-.02,p.x*.46,(p.z-8.48)*.205+2.84))
 o.matrix_world=Matrix.Identity(4)
 shrink=o.modifiers.new('Fit supplied jersey','SHRINKWRAP');shrink.target=human;shrink.wrap_method='NEAREST_SURFACEPOINT';shrink.wrap_mode='OUTSIDE';shrink.offset=.035;bpy.ops.object.modifier_apply(modifier=shrink.name)
 for g in human.vertex_groups:o.vertex_groups.new(name=g.name)
 for v in o.data.vertices:
  weights={};near=tree.find_n(v.co,4);total=sum(1/max(d,.01)**2 for _,_,d in near)
  for _,i,d in near:
   factor=1/max(d,.01)**2/total
   for g in human.data.vertices[i].groups:weights[g.group]=weights.get(g.group,0)+g.weight*factor
  for group,weight in weights.items():o.vertex_groups[human.vertex_groups[group].name].add([v.index],weight,'REPLACE')
 o.parent=arm;o.matrix_parent_inverse=arm.matrix_world.inverted();mod=o.modifiers.new('OM skin','ARMATURE');mod.object=arm
 for m in o.data.materials:
  if m:m.use_nodes=True
# Retain an exact skin-fitted lining under the supplied garment to prevent body poke-through.
lining=human.copy();lining.data=human.data.copy();lining.name='OM fitted lining';bpy.context.collection.objects.link(lining)
texture=bpy.data.images.load(str(root/'Assets/Gabian/Models/Community/HumanPalette.png'));pixels=list(texture.pixels);size=texture.size[:];uv=human.data.uv_layers.active.data
selected=set()
for face in human.data.polygons:
 center=sum((human.matrix_world@human.data.vertices[i].co for i in face.vertices),Vector())/len(face.vertices);t=sum((uv[i].uv for i in face.loop_indices),Vector((0,0)))/len(face.loop_indices);ix=min(size[0]-1,int(t.x*size[0]));iy=min(size[1]-1,int(t.y*size[1]));r,g,b,_=pixels[(iy*size[0]+ix)*4:(iy*size[0]+ix)*4+4]
 if center.z>2.8 and b>r*1.3:selected.add(face.index)
for obj,keep in [(human,False),(lining,True)]:
 bm=bmesh.new();bm.from_mesh(obj.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[f for f in bm.faces if (f.index in selected)!=keep],context='FACES');bm.to_mesh(obj.data);bm.free()
lining.data.materials.clear();lining.data.materials.append(shirts[0].data.materials[0]);layer=lining.data.uv_layers.active
for face in lining.data.polygons:
 normal=lining.matrix_world.to_3x3()@face.normal
 for index in face.loop_indices:
  vertex=lining.data.vertices[lining.data.loops[index].vertex_index];p=lining.matrix_world@vertex.co;u=(.352 if normal.x<0 else .876)+p.y*.185;v=max(.025,min(.34,(p.z-2.78)/1.65*.33));layer.data[index].uv=(u,v)
shirts.append(lining)
for action in bpy.data.actions:
 for slot in action.slots:slot.name_display=arm.name
arm.data.pose_position='POSE';arm.matrix_world=Matrix.Rotation(-math.pi/2,4,'Z')@arm.matrix_world
export('MarseillaisOM',[arm,human]+shirts);report['human']={'author':'Quaternius','license':'CC0-1.0','jerseyMeshes':len(shirts),'jerseyFaces':sum(len(o.data.polygons)for o in shirts)}
if '--human-only' in sys.argv:
 previous=json.loads((root/'ExternalModels/preparation-report.json').read_text());previous.update(report);(root/'ExternalModels/preparation-report.json').write_text(json.dumps(previous,indent=2));print(json.dumps(report),flush=True);sys.exit(0)
for name,p,target in [('VallonDesAuffes',root/'ExternalModels/pont-de-la-vallee-des-auffes-marseille/source/model.glb',28000),('VieilleCharite',root/'ExternalModels/chapelle-la-vieille-charite-marseille/unpacked/hospice.obj',55000)]:
 clear()
 if p.suffix=='.obj':bpy.ops.wm.obj_import(filepath=str(p),up_axis='Z',forward_axis='Y')
 else:bpy.ops.import_scene.gltf(filepath=str(p))
 objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];bpy.context.view_layer.update()
 # The chapel scan is not level. Align the dominant terrace/floor normal with Z.
 correction=None
 if name=='VieilleCharite':
  groups={};normals=[]
  for o in objs:
   matrix=o.matrix_world.to_3x3()
   for face in o.data.polygons:
    n=(matrix@face.normal).normalized()
    if abs(n.z)<.7:continue
    if n.z<0:n=-n
    key=(round(n.x*10),round(n.y*10));area,vector=groups.get(key,(0,Vector()));groups[key]=(area+face.area,vector+n*face.area);normals.append((n,face.area))
  dominant=max(groups.values(),key=lambda x:x[0])[1].normalized();up=sum((n*a for n,a in normals if n.dot(dominant)>.98),Vector()).normalized();correction=list(up);rotation=up.rotation_difference(Vector((0,0,1))).to_matrix().to_4x4()
  for o in objs:o.matrix_world=rotation@o.matrix_world
  bpy.context.view_layer.update()
 lo,hi=bounds(objs);center=(lo+hi)/2;before=sum(len(o.data.polygons)for o in objs)
 for o in objs:
  bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.transform_apply(location=False,rotation=True,scale=True);o.location-=Vector((center.x,center.y,lo.z));d=o.modifiers.new('Web LOD','DECIMATE');d.ratio=min(1,target/before);bpy.ops.object.modifier_apply(modifier=d.name)
 export(name,objs);report[name]={'sourceFaces':before,'faces':sum(len(o.data.polygons)for o in objs),'levelledSourceUp':correction,'sourceBoundsMin':list(lo),'sourceBoundsMax':list(hi)}
(root/'ExternalModels/preparation-report.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report),flush=True)
