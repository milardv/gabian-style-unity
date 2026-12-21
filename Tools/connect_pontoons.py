"""Connect generated pontoon roots to the prepared IGN quay roads."""
import json, math, pathlib

ROOT = pathlib.Path(__file__).resolve().parents[1]

def inside_ring(x, z, ring):
    points = ring['points']; inside = False
    for a, b in zip(points, points[1:] + points[:1]):
        if (a['z'] > z) != (b['z'] > z) and x < (b['x']-a['x'])*(z-a['z'])/(b['z']-a['z'])+a['x']:
            inside = not inside
    return inside

def on_land(x, z, manifest):
    return any(inside_ring(x, z, p['rings'][0]) and not any(inside_ring(x, z, r) for r in p['rings'][1:]) for p in manifest['polygons'])

def connect(pontoons, manifest, roads):
    base = [p for p in pontoons if not p.get('access')]
    links = []
    for dock in base:
        # The 2.8 m transverse walkways already join the finger-pontoon roots.
        if dock['width'] != 2.2:
            continue
        ax, az = dock['ax'], dock['az']
        dx, dz = ax-dock['bx'], az-dock['bz']; length = math.hypot(dx, dz)
        candidates = []
        for road in roads:
            for a, b in zip(road['points'], road['points'][1:]):
                vx, vz = b['x']-a['x'], b['z']-a['z']; squared = vx*vx+vz*vz
                if squared == 0:
                    continue
                t = max(0, min(1, ((ax-a['x'])*vx+(az-a['z'])*vz)/squared))
                x, z = a['x']+vx*t, a['z']+vz*t
                distance = math.hypot(x-ax, z-az)
                if not 1 < distance < 100 or ((x-ax)*dx+(z-az)*dz)/(distance*length) < .15 or not on_land(x, z, manifest):
                    continue
                candidates.append((distance, x, z, road['id']))
        candidates.sort()
        for distance, x, z, road in candidates:
            # Once on the quay, the access must stay on that same bank.
            reached = False; valid = True
            for i in range(1, math.ceil(distance)+1):
                t = i/math.ceil(distance); land = on_land(ax+(x-ax)*t, az+(z-az)*t, manifest)
                if reached and not land:
                    valid = False; break
                reached |= land
            if valid:
                links.append(dict(port=dock['port'],ax=ax,az=az,bx=round(x,4),bz=round(z,4),width=dock['width'],access=True,road=road))
                break
        else:
            raise ValueError(f'No continuous quay-road access for pontoon {ax}, {az}')
    return base + links

if __name__ == '__main__':
    path = ROOT/'Assets/Gabian/Resources/MarineRoutes.json'
    plan = json.loads(path.read_text())
    plan['pontoons'] = connect(plan['pontoons'], json.loads((ROOT/'ExternalData/Marseille/manifest.json').read_text()), json.loads((ROOT/'Assets/Gabian/Resources/TrafficRoads.json').read_text())['roads'])
    path.write_text(json.dumps(plan, ensure_ascii=False, separators=(',', ':')))
    print(f"{sum(p.get('access', False) for p in plan['pontoons'])} quay-road accesses; existing boats and routes preserved")
