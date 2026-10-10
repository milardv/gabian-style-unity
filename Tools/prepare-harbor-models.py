"""Preserve user archives, inspect nested sources and prepare bounded web meshes/textures."""
from pathlib import Path
from zipfile import ZipFile
import json,shutil
root=Path(__file__).resolve().parents[1]
names=['bateau-riva-boat','boat-03b','boat-4d','boat-a','boat-fishing','boat','fishing-boat','rowing-boat','titanic','tow-boat','type-054a-class-frigate','viking-drakkar-long-boat-low-poly']
rows=[]
for name in names:
 d=root/'ExternalModels/Harbor'/name;d.mkdir(parents=True,exist_ok=True);archive=Path('/home/valm/Downloads')/(name+'.zip');shutil.copy2(archive,d/archive.name)
 queue=[d/archive.name]
 while queue:
  zpath=queue.pop(0);dest=zpath.parent/(zpath.stem+'-unpacked');dest.mkdir(exist_ok=True)
  with ZipFile(zpath) as z:
   for entry in z.infolist():
    target=(dest/entry.filename).resolve()
    if not target.is_relative_to(dest.resolve()):raise ValueError('Unsafe archive path')
   z.extractall(dest)
  queue.extend(dest.rglob('*.zip'))
 candidates=[p for p in d.rglob('*') if p.suffix.lower() in ('.fbx','.glb','.gltf','.obj')]
 candidates.sort(key=lambda p:(['.glb','.fbx','.gltf','.obj'].index(p.suffix.lower()),-p.stat().st_size))
 print(name,[(str(p.relative_to(d)),p.stat().st_size) for p in candidates])
 rows.append(dict(id=name,source=str(candidates[0]) if candidates else None))
(root/'ExternalModels/Harbor/sources.json').write_text(json.dumps(rows,indent=2))
