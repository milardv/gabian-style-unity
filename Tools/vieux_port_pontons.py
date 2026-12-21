"""Pontons et amarrages réels du Vieux-Port dans Resources/MarineRoutes.json.

Remplace les pontons générés du bassin (orientation et espacement inventés) par les pontons OpenStreetMap
(man_made=pier, ODbL ; tracés conformes à l'orthophoto 2022), replace les bateaux perpendiculairement de part et
d'autre (longueur limitée par la place jusqu'au ponton voisin et au quai), et ajoute les navettes :
Ferry Boat (hôtel de ville <-> place aux Huiles), Frioul If Express (quai des Belges <-> Frioul), vedettes des Calanques.

    python3 Tools/vieux_port_pontons.py      (lit ../vieux-port-3d/donnees/osm-port.json et perimetre-mnt.tif)
"""
import json
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
VP3D = ROOT.parent / 'vieux-port-3d'
sys.path.insert(0, str(VP3D / 'scripts'))
import geo  # noqa: E402

ROUTES = ROOT / 'Assets/Gabian/Resources/MarineRoutes.json'
plan = json.loads(ROUTES.read_text())
M = np.array(json.loads((VP3D / 'georeferencement.json').read_text())['vers_gabian_style_unity']['matrice_3x2'])
mnt = np.array(Image.open(VP3D / 'donnees/perimetre-mnt.tif'), np.float32)
E = json.loads((VP3D / 'donnees/perimetre-emprise.json').read_text())['bbox_scene']
PAS = (E[2] - E[0]) / mnt.shape[1]
osm = json.loads((VP3D / 'donnees/osm-port.json').read_text())
sizes = {r['id']: (r['length'], r['width']) for r in json.loads((ROOT / 'ExternalModels/Harbor/unity-bounds.json').read_text())}
sizes['historic-sloop'] = (6.0, 2.5)
for f in (ROOT / 'Assets/Gabian/Models/Navettes').glob('*.json'):
    d = json.loads(f.read_text())
    sizes[d['id']] = (d['longueur'], d['largeur'])


def jeu(p):
    return np.array([p[0], p[1], 1.0]) @ M


_eau = []
for _f in json.loads((VP3D / 'donnees/bdtopo-surface_hydrographique.geojson').read_text())['features']:
    _g = _f['geometry']
    for _po in (_g['coordinates'] if _g['type'] == 'MultiPolygon' else [_g['coordinates']]):
        _eau.append([np.array([geo.l93_vers_scene(*q[:2]) if q[0] > 1000 else q[:2] for q in r]) for r in _po])


def _dans(p, r):
    x, y, c = p[0], p[1], False
    for (x1, y1), (x2, y2) in zip(r, np.roll(r, 1, 0)):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            c = not c
    return c


def sol(p):
    """0 sur le plan d'eau (BD TOPO, bassin portuaire), 9 à terre (le MNT est interpolé sur l'eau)."""
    for po in _eau:
        if _dans(p, po[0]) and not any(_dans(p, h) for h in po[1:]):
            return 0.0
    return 9.0


def bassin(p):                                   # repère scène : bassin du Vieux-Port
    return -600 <= p[0] <= 420 and -320 <= p[1] <= 130


def heading(f):                                  # avant du bateau (x, z jeu) -> cap Unity (rad)
    return math.atan2(f[0], -f[1])


# 1. Pontons OSM (lignes ouvertes) dans le bassin.
piers = []
for e in osm['elements']:
    t = e.get('tags', {})
    if e['type'] != 'way' or t.get('man_made') != 'pier':
        continue
    g = [np.array(geo.scene(p['lon'], p['lat'])) for p in e['geometry']]
    if np.allclose(g[0], g[-1]) or not all(bassin(p) for p in g):
        continue
    largeur = 3.2 if t.get('ferry') == 'yes' or 'Frioul' in t.get('name', '') else 2.4
    for a, b in zip(g, g[1:]):
        if np.linalg.norm(b - a) > 1.5:
            piers.append((a, b, largeur, t.get('name', '')))
print(len(piers), 'segments de pontons OSM')


def dist_seg(p, a, b):
    ab = b - a
    t = np.clip((p - a) @ ab / (ab @ ab), 0, 1)
    return float(np.linalg.norm(p - (a + t * ab)))


# Plateformes flottantes modélisées (O_*.json) : pas de bateau dessus.
obstacles = [((85.0, 66.5), 8.5), ((128.0, 75.5), 9.5), ((170.5, 86.5), 9.5), ((213.0, 91.5), 9.5), ((316.0, -88.5), 15.5)]

old_vp = lambda x, z: -640 <= x <= 430 and -40 <= z <= 470
keep_p = [p for p in plan['pontoons'] if not (p['port'] == 'Vieux-Port' and old_vp(p['ax'], p['az']))]
keep_b = [b for b in plan['berths'] if not (b['port'] == 'Vieux-Port' and old_vp(b['x'], b['z']))]
print('pontons retirés', len(plan['pontoons']) - len(keep_p), 'amarrages retirés', len(plan['berths']) - len(keep_b))

pontoons, berths = [], []
for a, b, w, nom in piers:
    ga, gb = jeu(a), jeu(b)
    pontoons.append(dict(port='Vieux-Port', ax=round(float(ga[0]), 2), az=round(float(ga[1]), 2), bx=round(float(gb[0]), 2), bz=round(float(gb[1]), 2), width=w))
    # Passerelle d'accès si l'extrémité touche le quai.
    d = (b - a) / np.linalg.norm(b - a)
    for p, s in ((a, -1), (b, 1)):
        if sol(p + d * s * 3) > .9 and sol(p) < .9:
            q = p + d * s * 3.5
            gp, gq = jeu(p), jeu(q)
            pontoons.append(dict(port='Vieux-Port', ax=round(float(gp[0]), 2), az=round(float(gp[1]), 2), bx=round(float(gq[0]), 2), bz=round(float(gq[1]), 2), width=1.6, access=True))

# 2. Amarrages perpendiculaires des deux côtés.
rng = random.Random(13)
POIDS = [('vedette-plaisance', 40), ('boat-a', 30), ('bateau-riva-boat', 14), ('boat', 10), ('rowing-boat', 3)]
coques = []


def libre(p0, n, maxi=12.5):
    """Place libre (m) depuis p0 dans la direction n : quai, autres pontons, plateformes."""
    for k in np.arange(.5, maxi + .5, .5):
        q = p0 + n * k
        if sol(q) > .6 or any(np.hypot(q[0] - c[0], q[1] - c[1]) < r for c, r in obstacles):
            return k - 1.0
        for a2, b2, w2, _ in piers:
            if dist_seg(q, a2, b2) < w2 / 2 + .4 and dist_seg(p0 - n * .3, a2, b2) > 1.0:
                return (k - 1.0) / 2 - .4          # partage de l'espace avec le ponton voisin
    return maxi


for a, b, w, nom in piers:
    if w > 3 or 'Frioul' in nom:
        continue
    L = float(np.linalg.norm(b - a))
    d = (b - a) / L
    n = np.array([-d[1], d[0]])
    for s in (-1, 1):
        u = 1.5
        while u < L - 1.5:
            model = rng.choices([m for m, _ in POIDS], [p for _, p in POIDS])[0]
            lg, wd = sizes[model]
            pas_ = max(wd, 2.6) + .5
            racine = a + d * (u + pas_ / 2) + n * s * (w / 2 + .6)
            place = libre(racine, n * s)
            if place < lg:
                cands = [m for m, _ in POIDS if sizes[m][0] <= place and m not in ('rowing-boat',)]
                if not cands:
                    u += 2.0
                    continue
                model = rng.choice(cands)
                lg, wd = sizes[model]
                pas_ = max(wd, 2.6) + .5
            c = racine + n * s * (lg / 2)
            if any(np.hypot(*(c - o)) < 2.2 for o in coques):
                u += pas_
                continue
            coques.append(c)
            g = jeu(c)
            f = jeu(c + n * s) - g                  # proue vers l'eau libre
            berths.append(dict(id='vp-' + str(len(berths)), model=model, port='Vieux-Port', x=round(float(g[0]), 2), z=round(float(g[1]), 2), heading=round(heading(f), 4)))
            u += pas_
print(len(pontoons), 'pontons', len(berths), 'amarrages')

# 3. Navettes à quai : Frioul If Express et vedettes au ponton du quai des Belges, 
quai = [((296.0, -46.0), (-.79, .61), 'frioul-if-express'), ((314.5, -48.5), (.79, -.61), 'frioul-if-express'), ((319.0, -65.5), (.79, -.61), 'vedette-calanques')]
for p, f, model in quai:
    g = jeu(np.array(p))
    berths.append(dict(id='navette-' + str(len(berths)), model=model, port='Vieux-Port', x=round(float(g[0]), 2), z=round(float(g[1]), 2),
                       heading=round(heading(jeu(np.array(p) + np.array(f)) - g), 4)))

# 4. Trajets : Ferry Boat (tracé OSM), navette du Frioul (quai des Belges -> chenal -> Frioul).
trips = [t for t in plan['trips'] if not t['id'].startswith(('ferry-boat', 'frioul-if', 'calanques'))]
fb = next(e for e in osm['elements'] if e['type'] == 'way' and e.get('tags', {}).get('name') == 'Ferry Boat')
pts = [jeu(geo.scene(p['lon'], p['lat'])) for p in fb['geometry']]
trips.append(dict(id='ferry-boat', model='ferry-boat', port='Vieux-Port', speed=1.6, phase=.1, pause=40, points=[dict(x=round(float(p[0]), 1), z=round(float(p[1]), 1)) for p in pts]))
vp = next(t for t in plan['trips'] if t['id'] == 'trip-0')['points']
fr = next(t for t in plan['trips'] if t['port'] == 'Frioul')['points']
chenal = [jeu(np.array(p)) for p in ((300.0, -58.0), (250.0, -45.0), (120.0, -38.0), (0.0, -40.0), (-150.0, -42.0))]
route = [dict(x=round(float(p[0]), 1), z=round(float(p[1]), 1)) for p in chenal] + vp[1:] + list(reversed(fr))
for i, (ph, model) in enumerate(((.05, 'frioul-if-express'), (.55, 'frioul-if-express'))):
    trips.append(dict(id=f'frioul-if-{i}', model=model, port='Frioul', speed=6.0, phase=ph, pause=120, points=route))
cal = [dict(x=round(float(p[0]), 1), z=round(float(p[1]), 1)) for p in chenal[1:]] + vp[1:]
trips.append(dict(id='calanques-0', model='vedette-calanques', port='Vieux-Port', speed=5.0, phase=.3, pause=90, points=cal))

plan['pontoons'] = keep_p + pontoons
plan['berths'] = keep_b + berths
plan['trips'] = trips
ROUTES.write_text(json.dumps(plan, ensure_ascii=False, separators=(',', ':')))
print('écrit', ROUTES.name, len(plan['berths']), 'amarrages au total')
