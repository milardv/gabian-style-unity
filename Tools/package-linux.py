#!/usr/bin/env python3
"""Package a complete Linux player, preserving its executable bit and libraries."""
import json, pathlib, shutil, tarfile, hashlib, os
root = pathlib.Path(__file__).resolve().parent.parent
build = root / 'Builds/Linux'
exe = build / 'GabianStyle.x86_64'
if not exe.is_file() or not (build / 'GabianStyle_Data/StreamingAssets/NativeTerrain/horizon').is_file():
    raise SystemExit('Build the Linux player and native terrain first')
exe.chmod(exe.stat().st_mode | 0o111)
launcher = build / 'Jouer.sh'
launcher.write_text('#!/bin/sh\nset -eu\ncd -- "$(dirname -- "$0")"\nexec ./GabianStyle.x86_64 -force-glcore "$@"\n')
launcher.chmod(0o755)
(build / 'README.txt').write_text('Gabian Style — Linux x86_64\n\nExtraire toute cette archive puis lancer Jouer.sh.\nConserver GabianStyle_Data, UnityPlayer.so et les bibliothèques à côté du jeu.\nLe décor est embarqué ; Internet sert uniquement au multijoueur.\n\nEntrée : commencer · F1 : commandes / véhicules / destinations\nFlèches ou ZQSD : piloter · V : vue · R : repartir · E : monter / descendre\nN : nitro · Maj : courir / déraper · Espace : planer / sauter / frein avion\nG : graffer / train avion · F : volets avion · T : relevage moteur\nClic droit glissé : viser à pied.\nÀ plusieurs : salons de 8 joueurs, QR / lien / code, compatibles avec le site.\n\nUn chargement initial reste nécessaire. Les quartiers proches sont anticipés\net les quartiers récents restent en mémoire.\n\nCrédits et licences : dossier Licences.\n', encoding='utf-8')
licenses = build / 'Licences'
licenses.mkdir(exist_ok=True)
for filename in ['licences-sources.md','avion-saint-exupery.md','bonne-mere.md','linux-export.md','multijoueur.md']:
    src = root / 'Docs' / filename
    if src.exists(): shutil.copy2(src, licenses / filename)
for filename in ['LICENSE.txt','sources.json']:
    src = root / 'ExternalData/Marseille' / filename
    if src.exists(): shutil.copy2(src, licenses / ('geographie-' + filename))
if (root / 'Assets/Gabian/Plugins/QR-LICENSE.txt').exists():
    shutil.copy2(root / 'Assets/Gabian/Plugins/QR-LICENSE.txt', licenses / 'QR-LICENSE.txt')
if (root / 'Docs/package-licenses').exists():
    shutil.copytree(root / 'Docs/package-licenses', licenses / 'unity-packages', dirs_exist_ok=True)
archive = root / 'Builds/GabianStyle-linux-x86_64.tar.gz'
with tarfile.open(archive, 'w:gz', compresslevel=1) as tar:
    tar.add(build, arcname='GabianStyle-Linux', filter=lambda info: None if info.name.endswith('build-report.json') else info)
checksum = hashlib.sha256()
with archive.open('rb') as file:
    for block in iter(lambda: file.read(1024 * 1024), b''): checksum.update(block)
(archive.with_suffix(archive.suffix + '.sha256')).write_text(checksum.hexdigest() + '  ' + archive.name + '\n')
print(json.dumps({'archive': str(archive), 'bytes': archive.stat().st_size, 'sha256': checksum.hexdigest()}))
