import bpy,pathlib,bmesh,json
p=pathlib.Path(__file__).resolve().parents[1]/'Assets/Gabian/Models/Harbor/titanic';bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p/'Boat.fbx'));obj=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.context.view_layer.objects.active=obj;bpy.ops.object.select_all(action='DESELECT');obj.select_set(True)
mesh=obj.data;bm=bmesh.new();bm.from_mesh(mesh);print('Before',len(bm.verts),len(bm.faces),flush=True);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=max(obj.dimensions)*.0005);bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=max(obj.dimensions)*.00001);bm.to_mesh(mesh);bm.free();mesh.update();print('After',len(mesh.vertices),len(mesh.polygons),flush=True)
counts=[]
for budget,path in [(40000,'Boat.fbx'),(6000,'BoatFar.fbx')]:
 total=sum(len(f.vertices)-2 for f in obj.data.polygons);dec=obj.modifiers.new('Web budget','DECIMATE');dec.ratio=min(1,budget/max(1,total));bpy.ops.object.modifier_apply(modifier=dec.name);count=sum(len(f.vertices)-2 for f in obj.data.polygons);counts.append(count)
 bpy.ops.export_scene.fbx(filepath=str(p/path),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP');print(path,count,flush=True)
report=json.loads((p/'preparation.json').read_text());report.update(nearTriangles=counts[0],farTriangles=counts[1],weldToleranceFraction=.0005);(p/'preparation.json').write_text(json.dumps(report,indent=2))
