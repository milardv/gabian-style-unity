#!/usr/bin/env python3
"""Textures de réalisme du Vieux-Port : orthophoto 22 cm, sols PBR, relief de façade.

Requiert Pillow. Sources :
- orthophoto 2022 de la Métropole Aix-Marseille-Provence (WMS DataSud, couche MAMP) ;
- matériaux CC0 Poly Haven dans ExternalData/Sources/Materiaux (asphalt_02,
  concrete_pavement_02, cobblestone_pavement, painted_plaster_wall, cartes 1k) ;
- passes cuites par Tools/blender/bake-facade-relief.py dans ExternalData/Sources/Facade ;
- palettes relevées sur la photo Panoramax f88c1204-0c47-4b72-b4a1-470431ec4143
  (quai de Rive Neuve, IGN / Région Sud, Licence Ouverte 2.0).

Usage : python3 Tools/prepare-vieux-port.py [--ortho] [--sols] [--facades]
Sans option, tout est régénéré (l'orthophoto demande le réseau).
"""
import io
import json
import math
import sys
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen
from PIL import Image, ImageChops, ImageFilter, ImageStat

ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / 'ExternalData/Sources'
OUTPUT = ROOT / 'Assets/Gabian/Resources'
SECTOR = (15, 16872, 12003)  # tuile du Vieux-Port, identifiant 16872-12003
RIVE_NEUVE = 'f88c1204-0c47-4b72-b4a1-470431ec4143'
# Médianes relevées sur la photo (ciel couvert), remontées de 1,5 pour un plein jour.
RIVE_NEUVE_PLASTER = (121, 113, 102)
RIVE_NEUVE_SETTS = (76, 76, 76)
EXPOSURE = 1.5


def ortho():
    z, x, y = SECTOR
    full = 2 * math.pi * 6378137
    side = full / 2 ** z
    west, north = -full / 2 + x * side, full / 2 - y * side
    half, pixels = side / 2, 2048
    image = Image.new('RGB', (2 * pixels, 2 * pixels))
    for j in range(2):
        for i in range(2):
            bbox = (west + i * half, north - (j + 1) * half, west + (i + 1) * half, north - j * half)
            query = urlencode({'SERVICE': 'WMS', 'VERSION': '1.3.0', 'REQUEST': 'GetMap', 'LAYERS': 'MAMP', 'STYLES': '',
                               'CRS': 'EPSG:3857', 'BBOX': ','.join(map(str, bbox)), 'WIDTH': pixels, 'HEIGHT': pixels,
                               'FORMAT': 'image/jpeg'})
            request = Request('https://imageries.datasud.fr/orthothr?' + query, headers={'User-Agent': 'Mozilla/5.0'})
            with urlopen(request, timeout=180) as response:
                image.paste(Image.open(io.BytesIO(response.read())).convert('RGB'), (i * pixels, j * pixels))
    target = ROOT / 'ExternalData/Marseille/16872-12003-hd.jpg'
    image.save(target, quality=88, optimize=True)
    return {'file': target.name, 'metres_per_pixel': round(side * math.cos(math.radians(43.29648)) / (2 * pixels), 3)}


def matched(image, target):
    """Ramène la moyenne de l'image sur la palette visée en gardant son détail."""
    mean = ImageStat.Stat(image).mean
    return Image.merge('RGB', [band.point(lambda v, k=target[c] / max(1, mean[c]): min(255, int(v * k + .5)))
                               for c, band in enumerate(image.split())])


def ground(name, material, target, size=1024):
    folder = SOURCES / 'Materiaux'
    color = matched(Image.open(folder / f'{material}_diff_1k.jpg').convert('RGB'), target)
    occlusion = Image.open(folder / f'{material}_ao_1k.jpg').convert('L')
    color = ImageChops.multiply(color, Image.merge('RGB', [occlusion.point(lambda v: 128 + v // 2)] * 3))
    color = matched(color, target)
    rough = Image.open(folder / f'{material}_rough_1k.jpg').convert('L')
    color.putalpha(rough)
    color.resize((size, size), Image.Resampling.LANCZOS).save(OUTPUT / f'{name}.png')
    Image.open(folder / f'{material}_nor_gl_1k.jpg').convert('RGB').resize((size, size), Image.Resampling.LANCZOS).save(OUTPUT / f'{name}Normal.png')
    return {'material': material, 'mean': [round(v) for v in target]}


def grounds():
    mean = lambda name: ImageStat.Stat(Image.open(OUTPUT / f'{name}.png').convert('RGB')).mean
    setts = [min(255, v * EXPOSURE) for v in RIVE_NEUVE_SETTS]
    return {
        'GroundAsphalt': ground('GroundAsphalt', 'asphalt_02', mean('RoadAsphalt')),
        'GroundPaving': ground('GroundPaving', 'concrete_pavement_02', mean('SidewalkPaving')),
        'GroundSetts': ground('GroundSetts', 'cobblestone_pavement', setts),
        # Teintes appliquées par les matériaux du Quai du Port sur les textures partagées.
        'tints': {'QuaiPortAsphalt': [round(a / b, 3) for a, b in zip(mean('QuaiPortAsphalt'), mean('RoadAsphalt'))],
                  'QuaiPortPaving': [round(a / b, 3) for a, b in zip(mean('QuaiPortPaving'), mean('SidewalkPaving'))]},
    }


def relief(module, detail):
    folder = SOURCES / 'Facade'
    normal = Image.open(folder / f'{module}-normale.png').convert('RGB')
    # Léger flou : adoucit les marches de la parallaxe sur les arêtes vives.
    height = Image.open(folder / f'{module}-hauteur.png').convert('L').filter(ImageFilter.GaussianBlur(1.2))
    occlusion = Image.open(folder / f'{module}-occlusion.png').convert('L')
    color = Image.open(folder / f'{module}-couleur.png').convert('L')
    size = normal.size
    nx, ny, _ = normal.split()
    if detail:
        # Grain de l'enduit ajouté aux normales du mur nu (zones planes du module).
        grain = Image.open(SOURCES / 'Materiaux/painted_plaster_wall_nor_gl_1k.jpg').convert('RGB').resize(size, Image.Resampling.LANCZOS)
        gx, gy, _ = grain.split()
        flat = ImageChops.multiply(nx.point(lambda v: 255 if abs(v - 128) < 3 else 0), ny.point(lambda v: 255 if abs(v - 128) < 3 else 0))
        nx = Image.composite(ImageChops.add(nx, gx, 1, -128), nx, flat)
        ny = Image.composite(ImageChops.add(ny, gy, 1, -128), ny, flat)
    # A : occlusion x détail de matière, 204 = neutre (laisse de la marge aux rehauts).
    shade = ImageChops.multiply(occlusion, color.point(lambda v: min(255, int(v * 1.02)))) if module == 'etage' else occlusion
    shade = shade.point(lambda v: int(v * .8))
    Image.merge('RGBA', (nx, ny, height, shade)).save(OUTPUT / f'Facade{module.capitalize()}Relief.png')


def facades():
    relief('etage', True)
    relief('boutique', False)
    folder = SOURCES / 'Facade'
    color = Image.open(folder / 'boutique-couleur.png').convert('RGB')
    color.putalpha(Image.open(folder / 'boutique-teinte.png').convert('L'))
    color.save(OUTPUT / 'FacadeBoutiqueCouleur.png')
    plaster = [round(min(255, v * EXPOSURE) / 255, 3) for v in RIVE_NEUVE_PLASTER]
    return {'modules': ['FacadeEtageRelief.png', 'FacadeBoutiqueRelief.png', 'FacadeBoutiqueCouleur.png'],
            'rive_neuve_plaster': plaster, 'panoramax': RIVE_NEUVE}


def main():
    steps = {'--ortho': ortho, '--sols': grounds, '--facades': facades}
    chosen = [a for a in sys.argv[1:] if a in steps] or list(steps)
    report = {name.strip('-'): steps[name]() for name in chosen}
    target = SOURCES / 'vieux-port-realisme.json'
    previous = json.loads(target.read_text()) if target.exists() else {}
    previous.update(report)
    target.write_text(json.dumps(previous, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps(report, ensure_ascii=False))


if __name__ == '__main__':
    main()
