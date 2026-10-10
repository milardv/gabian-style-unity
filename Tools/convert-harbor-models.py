import bpy,json,math,re,pathlib,sys
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1];rows=json.loads((root/'ExternalModels/Harbor/sources.json').read_text());reports=[]
for row in rows:
 name=row['id'];
 if len(sys.argv)>1 and name not in sys.argv[1:]:continue
 directory=root/'ExternalModels/Harbor'/name
 if name=='boat':source=directory/'Boat.glb'
 elif name=='titanic':source=directory/'Titanic.obj'
 elif name=='boat-03b':source=min(directory.rglob('*.obj'),key=lambda p:len(p.parts))
 else:source=pathlib.Path(row['source'])
 out=root/'Assets/Gabian/Models/Harbor'/name;out.mkdir(parents=True,exist_ok=True)
 bpy.ops.wm.read_factory_settings(use_empty=True)
 suffix=source.suffix.lower()
 if suffix=='.obj':bpy.ops.wm.obj_import(filepath=str(source))
 elif suffix=='.fbx':bpy.ops.import_scene.fbx(filepath=str(source))
 elif suffix=='.glb':bpy.ops.import_scene.gltf(filepath=str(source))
 elif suffix=='.dae':bpy.ops.wm.collada_import(filepath=str(source))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 if not meshes:raise RuntimeError('Empty '+name)
 for o in meshes:
  world=o.matrix_world.copy();o.parent=None;o.matrix_world=world
 bpy.ops.object.select_all(action='DESELECT')
 for o in meshes:o.select_set(True)
 bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join();obj=bpy.context.object;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bounds=[obj.matrix_world@Vector(v) for v in obj.bound_box];lo=Vector([min(p[i] for p in bounds) for i in range(3)]);hi=Vector([max(p[i] for p in bounds) for i in range(3)]);size=hi-lo
 # Blender Z is vertical. Put the longitudinal horizontal axis along Y before FBX export.
 if size.x>size.y:obj.rotation_euler.z=math.pi/2;bpy.ops.object.transform_apply(location=False,rotation=True,scale=False)
 # Weld duplicated geometry before reducing it; otherwise old 3DS triangle soup cannot collapse.
 original=sum(len(p.vertices)-2 for p in obj.data.polygons);obj.name='Boat_'+name
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=max(size)*.000001);bpy.ops.object.mode_set(mode='OBJECT')
 if name=='viking-drakkar-long-boat-low-poly':
  verts=obj.data.vertices;mx=sum(v.co.x for v in verts)/len(verts);my=sum(v.co.y for v in verts)/len(verts);xx=sum((v.co.x-mx)**2 for v in verts);yy=sum((v.co.y-my)**2 for v in verts);xy=sum((v.co.x-mx)*(v.co.y-my) for v in verts);angle=.5*math.atan2(2*xy,xx-yy);obj.rotation_euler.z=math.pi/2-angle;bpy.ops.object.transform_apply(location=False,rotation=True,scale=False)
 files={p.name.casefold():p for p in directory.rglob('*') if p.is_file()};materials=[];imagePaths={}
 for image in bpy.data.images:
  image.name=image.name.encode('utf-8','replace').decode('utf-8')
  try:image.filepath=image.filepath.encode('utf-8','surrogateescape').decode('utf-8')
  except UnicodeDecodeError:image.filepath=image.filepath.encode('utf-8','surrogateescape').decode('latin1')
 for i,mat in enumerate(obj.data.materials):
  if not mat:continue
  color=list(mat.diffuse_color);texture=None;normal=None
  if mat.use_nodes:
   bsdf=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
   if bsdf:
    color=list(bsdf.inputs['Base Color'].default_value)
    for socket,field in [('Base Color','color'),('Normal','normal')]:
     links=bsdf.inputs[socket].links
     node=links[0].from_node if links else None
     if node and node.type=='NORMAL_MAP':node=node.inputs['Color'].links[0].from_node if node.inputs['Color'].links else None
     if node and node.type=='TEX_IMAGE' and node.image:
      image=node.image
      if image.name not in imagePaths:
       if image.size[0]==0 or image.size[1]==0:
        candidate=files.get(pathlib.Path(image.filepath.replace('\\','/')).name.casefold()) or files.get(image.name.casefold())
        if candidate:image.filepath=str(candidate);image.reload()
       if image.size[0]>0:
        maximum=1024 if name in ['titanic','type-054a-class-frigate'] else 512
        ratio=min(1,maximum/max(image.size));image.scale(max(1,int(image.size[0]*ratio)),max(1,int(image.size[1]*ratio)))
        destination=out/('Texture_'+str(len(imagePaths))+'.png');image.filepath_raw=str(destination);image.file_format='PNG';image.save();imagePaths[image.name]=destination.name
      if field=='color':texture=imagePaths.get(image.name)
      else:normal=imagePaths.get(image.name)
  mat.name='BoatMaterial_'+str(i)
  materials.append(dict(name=mat.name,color=color,texture=texture,normal=normal))
 budget=30000 if name in ['titanic','type-054a-class-frigate'] else 18000
 modifier=obj.modifiers.new('Web near','DECIMATE');modifier.ratio=min(1,budget/max(1,original));bpy.ops.object.modifier_apply(modifier=modifier.name)
 near=sum(len(p.vertices)-2 for p in obj.data.polygons)
 bpy.ops.export_scene.fbx(filepath=str(out/'Boat.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
 modifier=obj.modifiers.new('Web distant','DECIMATE');modifier.ratio=min(1,3000/max(1,near));bpy.ops.object.modifier_apply(modifier=modifier.name)
 far=sum(len(p.vertices)-2 for p in obj.data.polygons)
 bpy.ops.export_scene.fbx(filepath=str(out/'BoatFar.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
 (out/'materials.json').write_text(json.dumps(dict(materials=materials)))
 reports.append(dict(id=name,source=str(source),size=list(size),originalTriangles=original,nearTriangles=near,farTriangles=far,materials=len(materials),textures=len(imagePaths)))
 (out/'preparation.json').write_text(json.dumps(reports[-1],indent=2));(root/'ExternalModels/Harbor/preparation.json').write_text(json.dumps(reports,indent=2));print(reports[-1],flush=True)
