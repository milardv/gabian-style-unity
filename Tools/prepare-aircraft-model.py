"""Convert the supplied P-38 OBJ to a bounded, articulated Unity FBX (run with bpy)."""
from pathlib import Path
import bpy,json,math,sys,zipfile,io
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
source_folder=root/'ExternalModels/Aircraft/Source'
source=next(source_folder.rglob('*.obj'),None)
if source is None:
 with zipfile.ZipFile(root/'ExternalModels/lockheed-p-38-lightning.zip') as archive:
  nested=next(name for name in archive.namelist() if name.lower().endswith('_obj.zip'))
  with zipfile.ZipFile(io.BytesIO(archive.read(nested))) as models:
   for entry in models.infolist():
    target=(source_folder/entry.filename.replace('\\','/')).resolve()
    if not target.is_relative_to(source_folder.resolve()):raise ValueError('Invalid archive path')
   models.extractall(source_folder)
 source=next(source_folder.rglob('*.obj'))
out=Path(sys.argv[1]) if len(sys.argv)>1 else root/'Assets/Gabian/Models/SaintExupery';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath=str(source),use_split_groups=True)
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
allpoints=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
lo=Vector([min(p[i] for p in allpoints) for i in range(3)]);hi=Vector([max(p[i] for p in allpoints) for i in range(3)])
scale=15.85/(hi.x-lo.x);center=Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,2300))
for o in objects:
 world=o.matrix_world.copy()
 for v in o.data.vertices:v.co=(world@v.co-center)*scale
 o.matrix_world.identity()
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS');o.select_set(False)
# Rotation centres come from the spinner hubs, not the asymmetric blade bounds.
for suffix in ('G','D'):
 prop=next(o for o in objects if o.name=='helice'+suffix)
 hub=next(o for o in objects if o.name=='bol'+suffix)
 pivot=Vector((hub.location.x,prop.location.y,hub.location.z))
 points=[prop.matrix_world@v.co for v in prop.data.vertices]
 prop.matrix_world.translation=pivot
 for v,point in zip(prop.data.vertices,points):v.co=point-pivot
animated={'heliceG','heliceD','roueG','roueD','roueA','profondeur','directionG','directionD','aileronG','aileronD','voletG1','voletG2','voletD1','voletD2','canope','vitrecanope','intcanope','intvitrecanope','inttourcanope','axeGH','axeGB','axeDH','axeDB','axeAH','axeAB','porteGI','porteGE','porteDI','porteDE','porteA','porteairGG','porteairGD','porteairDG','porteairDD'}
static=[o for o in objects if o.name not in animated]
for o in static:o.select_set(True)
bpy.context.view_layer.objects.active=static[0];bpy.ops.object.join();cell=bpy.context.object;cell.name='Cellule_et_cockpit'
original=sum(len(p.vertices)-2 for p in cell.data.polygons)
modifier=cell.modifiers.new('Web static budget','DECIMATE');modifier.ratio=min(1,24000/max(1,original));bpy.ops.object.modifier_apply(modifier=modifier.name)
bpy.ops.object.select_all(action='SELECT')
materials=[];images={}
for index,mat in enumerate(list(bpy.data.materials)):
 if mat.users==0:continue
 color=list(mat.diffuse_color);texture=None
 if mat.use_nodes:
  shader=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
  if shader:
   color=list(shader.inputs['Base Color'].default_value);color[3]=shader.inputs['Alpha'].default_value
   links=shader.inputs['Base Color'].links
   node=links[0].from_node if links else None
   if node and node.type=='TEX_IMAGE' and node.image:
    image=node.image
    if image.name not in images:
     if not image.size[0]:
      name=Path(image.filepath.replace('\\','/')).name
      path=source.parent/'maps'/name
      if path.exists():image.filepath=str(path);image.reload()
     if image.size[0]:
      maximum=1024 if 'texture' in image.name.lower() else 512
      ratio=min(1,maximum/max(image.size));image.scale(max(1,int(image.size[0]*ratio)),max(1,int(image.size[1]*ratio)))
      dest=out/f'Texture_{len(images)}.png';image.filepath_raw=str(dest);image.file_format='PNG';image.save();images[image.name]=dest.name
    texture=images.get(image.name)
 mat.name=f'AircraftMaterial_{index}';materials.append(dict(name=mat.name,color=color,texture=texture))
# Deduplicate identical appearances and compact material slots on the static mesh.
canonical={};replacements={};kept=[]
for item in materials:
 key=(tuple(item['color']),item['texture'])
 mat=bpy.data.materials[item['name']]
 if key in canonical:replacements[mat]=canonical[key]
 else:canonical[key]=mat;replacements[mat]=mat;kept.append(item)
for obj in bpy.context.scene.objects:
 if obj.type!='MESH':continue
 old=list(obj.data.materials);unique=[];mapping={}
 for i,mat in enumerate(old):
  mat=replacements.get(mat,mat)
  if mat not in unique:unique.append(mat)
  mapping[i]=unique.index(mat)
 indices=[mapping[p.material_index] for p in obj.data.polygons]
 obj.data.materials.clear()
 for mat in unique:obj.data.materials.append(mat)
 for poly,index in zip(obj.data.polygons,indices):poly.material_index=index
materials=kept
bpy.ops.export_scene.fbx(filepath=str(out/'SaintExupery.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
(out/'materials.json').write_text(json.dumps(dict(materials=materials),indent=2))
report=dict(source=str(source),span=15.85,originalStaticTriangles=original,triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type=='MESH'),meshes=len([o for o in bpy.context.scene.objects if o.type=='MESH']),textures=len(images),animatedGroups=sorted(animated))
(out/'preparation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
