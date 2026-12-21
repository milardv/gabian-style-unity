"""Place fictional automatic tolls inside the prepared, covered tunnel network.
Uses the same floor/width as the game, never the altitude of surface IGN toll areas.
"""
import json, math, pathlib
from collections import defaultdict
root = pathlib.Path(__file__).resolve().parents[1]
pieces = {}
for path in sorted((root / 'ExternalData/Marseille').glob('*-roads.json')):
    for p in json.loads(path.read_text())['pieces']:
        if p.get('level', 0) < 0:
            key = (p['id'], p['ax'], p['az'], p['bx'], p['bz'])
            pieces[key] = p

def endpoint(p, end):
    return round(p[end+'x'], 2), round(p[end+'z'], 2)

def midpoint(p):
    return (p['ax']+p['bx'])/2, (p['az']+p['bz'])/2

links = defaultdict(list)
for i, p in enumerate(pieces.values()):
    links[endpoint(p, 'a')].append(i)
    links[endpoint(p, 'b')].append(i)
items = list(pieces.values())
seen, gates = set(), []
for start in range(len(items)):
    if start in seen:
        continue
    pending, component = [start], []
    seen.add(start)
    while pending:
        i = pending.pop()
        component.append(items[i])
        for end in ('a', 'b'):
            for j in links[endpoint(items[i], end)]:
                if j not in seen:
                    seen.add(j)
                    pending.append(j)
    # Keep clear of open approaches and junctions; no gate in a short underpass.
    hazards = [midpoint(p) for p in component if p.get('entrance')]
    hazards += [endpoint(p, e) for p in component for e in ('a','b') if len(links[endpoint(p,e)]) != 2]
    candidates = []
    for p in component:
        if p.get('entrance') or abs(p['by']-p['ay']) > .03:
            continue
        x,z = midpoint(p)
        clearance = min((math.hypot(x-hx,z-hz) for hx,hz in hazards), default=100)
        if clearance < 45:
            continue
        candidates.append((clearance,p))
    if not candidates:
        continue
    _, p = max(candidates,key=lambda pair:pair[0])
    x,z = midpoint(p)
    gates.append(dict(id='interior-'+p['id'], name='Péage du tunnel', x=x,z=z,
                      y=(p['ay']+p['by'])/2+.035, heading=math.atan2(p['bx']-p['ax'],p['az']-p['bz']),
                      width=p['width']+2*p.get('sidewalk',0)))
out = root/'Assets/Gabian/Resources/RoadTolls.json'
out.write_text(json.dumps(dict(source='Péages fictifs de jeu, placés dans les tunnels préparés depuis IGN BD TOPO (Licence Ouverte 2.0)',gates=gates),ensure_ascii=False,separators=(',',':')))
print(f'{len(gates)} interior tolls; all >=45m from approaches and junctions')
