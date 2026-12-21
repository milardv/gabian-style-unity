"""Shared distant Web marina geometry; keep the original playable sloop intact.

Run with the project's existing Python environment containing bpy.
"""
import json
from pathlib import Path
import bpy

folder = Path(__file__).resolve().parents[1] / "Assets/Gabian/Models/HistoricSloop"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(folder / "LowPolySloop.fbx"))
objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
wood = [obj for obj in objects if obj.name.lower() != "sails"]
cloth = [obj for obj in objects if obj.name.lower() == "sails"]
report = {}
for name, budget in [("WebMarinaWood", 1000), ("WebMarinaCloth", 150)]:
    selected = cloth if name == "WebMarinaCloth" else wood
    bpy.ops.object.select_all(action="DESELECT")
    for obj in selected:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = selected[0]
    bpy.ops.object.join()
    model = bpy.context.object
    model.name = name
    before = sum(len(face.vertices) - 2 for face in model.data.polygons)
    modifier = model.modifiers.new("Distant marina", "DECIMATE")
    modifier.ratio = min(1, budget / max(1, before))
    modifier.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    after = sum(len(face.vertices) - 2 for face in model.data.polygons)
    report[name] = {"before": before, "after": after}

bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(
    filepath=str(folder / "WebMarina.fbx"), use_selection=True,
    object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
    bake_anim=False, add_leaf_bones=False, path_mode="STRIP",
)
print(json.dumps(report, indent=2))
