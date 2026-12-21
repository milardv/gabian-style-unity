#!/usr/bin/env python3
"""Prepare bounded Quai du Port textures from an IGN Panoramax photograph.

Requires Pillow. No city rebuild, generated imagery or runtime API dependency.
"""
import json
import math
from pathlib import Path
from urllib.request import urlopen, urlretrieve
from PIL import Image, ImageEnhance, ImageStat

ROOT = Path(__file__).resolve().parents[1]
PHOTO = '61bbf402-2201-40ea-a11c-3b769706bac6'
SEARCH = 'https://api.panoramax.xyz/api/collections/cd0b48d7-d718-4ed2-b704-ae8bc73a8487/items/' + PHOTO
SOURCE = ROOT / 'ExternalData/Sources/Panoramax'
OUTPUT = ROOT / 'Assets/Gabian/Resources'


def perspective(image, size=(900, 700)):
    """Rectilinear reference, pitched toward the north-facing camera view."""
    width, height = image.size
    nx, ny = size
    yaw, pitch = (.24 - .5) * 2 * math.pi, .2
    source = image.load()
    result = Image.new('RGB', size)
    pixels = result.load()
    for j in range(ny):
        for i in range(nx):
            x, y = (i / (nx - 1) - .5) * 1.6, (.5 - j / (ny - 1)) * 1.4
            vy, vz = y * math.cos(pitch) + math.sin(pitch), -y * math.sin(pitch) + math.cos(pitch)
            u = (math.atan2(x, vz) + yaw) / (2 * math.pi) + .5
            v = .5 - math.asin(vy / math.sqrt(x*x + vy*vy + vz*vz)) / math.pi
            pixels[i, j] = source[int(u * width) % width, max(0, min(height-1, int(v * height)))]
    return result


def main():
    SOURCE.mkdir(parents=True, exist_ok=True)
    OUTPUT.mkdir(parents=True, exist_ok=True)
    with urlopen(SEARCH, timeout=30) as response:
        item = json.load(response)
    license_url = next(p['href'] for p in item['links'] if p['rel'] == 'license')
    if 'licence-ouverte' not in license_url and item['properties'].get('license') != 'etalab-2.0':
        raise ValueError('Expected the selected IGN Open Licence photograph')
    original = SOURCE / (PHOTO + '.jpg')
    if not original.exists():
        urlretrieve(item['assets']['hd']['href'], original)
    with Image.open(original) as image:
        reference = perspective(image)
        reference.save(SOURCE / 'quai-port-reference.jpg', quality=92)
        # A storey module containing one wide loggia, one narrow bay and limestone
        # piers. Upper floors only: no people, cars, shop lettering or sky.
        facade = reference.transform((512, 256), Image.Transform.QUAD,
            (361, 137, 365, 251, 678, 197, 671, 83), Image.Resampling.BICUBIC)
        facade = ImageEnhance.Brightness(facade).enhance(1.3)
        facade.save(OUTPUT / 'QuaiPortFacade.png')
        # Asphalt and reddish mineral walkway palettes sampled from clear ground.
        # Generate tileable fine grain instead of repeating photographed objects.
        colors = {
            'QuaiPortAsphalt': ImageStat.Stat(image.crop((int(image.width*.34), int(image.height*.70), int(image.width*.42), int(image.height*.76)))) .median,
            'QuaiPortPaving': ImageStat.Stat(image.crop((int(image.width*.60), int(image.height*.64), int(image.width*.64), int(image.height*.68)))) .median,
        }
    import random
    rng = random.Random(13002)
    for name, color in colors.items():
        texture = Image.new('RGB', (256, 256))
        pixels = texture.load()
        for y in range(256):
            for x in range(256):
                grain = rng.randrange(-8, 9)
                # One metre paving module, fine joints rather than giant cobbles.
                joint = name.endswith('Paving') and (y % 128 < 2 or (x + (128 if y < 128 else 0)) % 256 < 2)
                pixels[x, y] = tuple(max(0, min(255, int(c * 1.2 + grain - (14 if joint else 0)))) for c in color)
        texture.save(OUTPUT / (name + '.png'))
    provenance = {
        'api': SEARCH, 'id': PHOTO, 'date': item['properties']['datetime'],
        'coordinates': item['geometry']['coordinates'], 'providers': item.get('providers', []),
        'license': license_url, 'original': item['assets']['hd']['href'],
        'outputs': ['QuaiPortFacade.png', 'QuaiPortAsphalt.png', 'QuaiPortPaving.png'],
        'edits': 'Rectilinear projection, rectified upper-storey crop, exposure x1.3; procedural ground textures using sampled palettes.',
        'scope': 'Quai du Port game interpretation; repeated facade module, not a surveyed reconstruction of each building.',
    }
    (SOURCE / 'provenance.json').write_text(json.dumps(provenance, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps(provenance, ensure_ascii=False))


if __name__ == '__main__':
    main()
