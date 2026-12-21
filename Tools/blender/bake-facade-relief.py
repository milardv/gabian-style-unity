"""Modules de façade marseillaise modélisés puis cuits en cartes de relief.

À exécuter dans Blender (testé en 5.2) : `blender -b --python Tools/blender/bake-facade-relief.py`
ou via le MCP Blender. Sorties brutes dans ExternalData/Sources/Facade/ ; l'assemblage
final vers Assets/Gabian/Resources est fait par Tools/prepare-vieux-port.py.

Un module = une travée du shader MarseilleFacade : 3,4 m de large, 3,2 m de haut.
Les cotes reprennent celles du shader (fenêtre, encadrement, volets, appui).
"""
import math
import os
import bpy

ROOT = os.environ.get('GABIAN_ROOT') or os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'ExternalData/Sources/Facade')
PLASTER = os.path.join(ROOT, 'ExternalData/Sources/Materiaux/painted_plaster_wall_diff_1k.jpg')
SX, SZ = 3.4, 3.2
# Profondeur codée : 0 = -0,35 m (fond d'embrasure), 1 = +0,25 m (saillie maximale).
DEPTH_MIN, DEPTH_MAX = -.35, .25
SIZE = 512
THIN = {'Main courante', 'Lisse basse', 'Barreau', 'Dormant g', 'Dormant d', 'Dormant h', 'Dormant b', 'Montant',
        'Traverse g', 'Traverse d', 'Poignée', 'Barre de store'}

os.makedirs(OUT, exist_ok=True)


def scene(name):
    old = bpy.data.scenes.get(name)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o)
        bpy.data.scenes.remove(old)
    sc = bpy.data.scenes.new(name)
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 48
    sc.cycles.use_denoising = False
    sc.cycles.device = 'CPU'
    sc.render.resolution_x = sc.render.resolution_y = SIZE
    sc.render.pixel_aspect_x, sc.render.pixel_aspect_y = SX / SZ, 1  # travée non carrée
    sc.render.film_transparent = False
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    sc.display_settings.display_device = 'sRGB'
    sc.view_settings.look = 'None'
    world = bpy.data.worlds.new(name + ' monde')
    world.use_nodes = True
    for node in world.node_tree.nodes:  # nom du nœud traduit selon la langue de Blender
        if node.type == 'BACKGROUND':
            node.inputs[0].default_value = (0, 0, 0, 1)
    sc.world = world
    cam = bpy.data.cameras.new(name + ' caméra')
    cam.type = 'ORTHO'
    cam.ortho_scale = SX
    cam.clip_start, cam.clip_end = .1, 20
    ob = bpy.data.objects.new(name + ' caméra', cam)
    ob.location = (0, -5, 0)
    ob.rotation_euler = (math.radians(90), 0, 0)
    sc.collection.objects.link(ob)
    sc.camera = ob
    return sc


MATERIALS = {}


def material(name, color, mask, image=None):
    """Émission pure : `color` pour la passe couleur, `mask` pour la passe de teinte."""
    key = name
    if key in MATERIALS:
        return MATERIALS[key][0]
    m = bpy.data.materials.new('Façade ' + name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    em = nt.nodes.new('ShaderNodeEmission')
    nt.links.new(em.outputs[0], out.inputs[0])
    mix = nt.nodes.new('ShaderNodeMix')
    mix.data_type = 'RGBA'
    mix.blend_type = 'MULTIPLY'
    mix.inputs[0].default_value = 0
    mix.inputs[6].default_value = (*color, 1)
    mix.inputs[7].default_value = (1, 1, 1, 1)
    if image and os.path.exists(image):
        tex = nt.nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(image, check_existing=True)
        coord = nt.nodes.new('ShaderNodeTexCoord')
        mapping = nt.nodes.new('ShaderNodeMapping')
        # Une répétition par travée : le raccord reste invisible d'une travée à l'autre.
        mapping.inputs['Scale'].default_value = (1 / SX, 1, 1 / SZ)
        mapping.inputs['Location'].default_value = (.5, 0, .5)
        nt.links.new(coord.outputs['Object'], mapping.inputs[0])
        sep = nt.nodes.new('ShaderNodeSeparateXYZ')
        comb = nt.nodes.new('ShaderNodeCombineXYZ')
        nt.links.new(mapping.outputs[0], sep.inputs[0])
        nt.links.new(sep.outputs[0], comb.inputs[0])
        nt.links.new(sep.outputs[2], comb.inputs[1])
        nt.links.new(comb.outputs[0], tex.inputs[0])
        # Détail neutre : l'image est ramenée autour de 1 pour ne garder que ses variations.
        gain = nt.nodes.new('ShaderNodeVectorMath')
        gain.operation = 'SCALE'
        gain.inputs['Scale'].default_value = 1 / .52
        nt.links.new(tex.outputs[0], gain.inputs[0])
        nt.links.new(gain.outputs[0], mix.inputs[7])
        mix.inputs[0].default_value = 1
    nt.links.new(mix.outputs[2], em.inputs[0])
    MATERIALS[key] = (m, color, mask, mix)
    return m


def box(sc, name, x0, x1, z0, z1, front, back, mat, bevel=0, rot_x=0):
    """Pavé ; `front` = saillie vers la rue (m), `back` = enfoncement dans le mur."""
    mesh = bpy.data.meshes.new(name)
    y0, y1 = -front, back
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    f = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)]
    mesh.from_pydata(v, [], f)
    mesh.materials.append(mat)
    ob = bpy.data.objects.new(name, mesh)
    sc.collection.objects.link(ob)
    if rot_x:
        cz, cy = (z0 + z1) / 2, (y0 + y1) / 2
        for vert in mesh.vertices:
            z, y = vert.co.z - cz, vert.co.y - cy
            vert.co.z = cz + z * math.cos(rot_x) - y * math.sin(rot_x)
            vert.co.y = cy + z * math.sin(rot_x) + y * math.cos(rot_x)
    if bevel:
        mod = ob.modifiers.new('Chanfrein', 'BEVEL')
        mod.width = bevel
        mod.segments = 2
    return ob


def storey(sc):
    plaster = material('enduit', (1, 1, 1), (1, 1, 1), PLASTER)
    stone = material('pierre', (1.04, 1.04, 1.04), (1, 1, 1), PLASTER)
    neutral = material('neutre', (1, 1, 1), (1, 1, 1))
    iron = material('ferronnerie', (.22, .22, .22), (1, 1, 1))
    wx, wz = .185 * SX, .295 * SZ
    # Mur percé : quatre pavés autour de la baie, tableau de 22 cm.
    box(sc, 'Mur gauche', -SX / 2, -wx, -SZ / 2, SZ / 2, 0, .5, plaster)
    box(sc, 'Mur droit', wx, SX / 2, -SZ / 2, SZ / 2, 0, .5, plaster)
    box(sc, 'Allège', -wx, wx, -SZ / 2, -wz, 0, .5, plaster)
    box(sc, 'Linteau', -wx, wx, wz, SZ / 2, 0, .5, plaster)
    box(sc, 'Vitrage', -wx, wx, -wz, wz, -.22, .5, neutral)
    # Menuiserie : dormant, montant central et traverse d'imposte.
    for name, x0, x1, z0, z1 in (('Dormant g', -wx, -wx + .06, -wz, wz), ('Dormant d', wx - .06, wx, -wz, wz),
                                 ('Dormant h', -wx + .06, wx - .06, wz - .06, wz), ('Dormant b', -wx + .06, wx - .06, -wz, -wz + .07)):
        box(sc, name, x0, x1, z0, z1, -.17, .3, neutral, .008)
    box(sc, 'Montant', -.035, .035, -wz + .07, wz - .06, -.165, .3, neutral, .008)
    box(sc, 'Traverse g', -wx + .06, -.035, .025 * SZ - .03, .025 * SZ + .03, -.16, .3, neutral, .008)
    box(sc, 'Traverse d', .035, wx - .06, .025 * SZ - .03, .025 * SZ + .03, -.16, .3, neutral, .008)
    # Encadrement en pierre de 13 cm, en saillie de 4,5 cm.
    ex, ez = .225 * SX, .335 * SZ
    for name, x0, x1, z0, z1 in (('Encadrement g', -ex, -wx, -wz, wz), ('Encadrement d', wx, ex, -wz, wz),
                                 ('Encadrement h', -ex, ex, wz, ez), ('Encadrement b', -ex, ex, -ez, -wz)):
        box(sc, name, x0, x1, z0, z1, .045, .1, stone, .012)
    box(sc, 'Clé', -.11, .11, wz + .005, ez + .05, .075, .1, stone, .015)
    # Appui saillant.
    box(sc, 'Appui', -.245 * SX, .245 * SX, -.34 * SZ - .024 * SZ, -.34 * SZ + .024 * SZ, .14, .1, stone, .02)
    box(sc, 'Appui larmier', -.235 * SX, .235 * SX, -.34 * SZ - .024 * SZ - .05, -.34 * SZ - .024 * SZ, .08, .1, stone, .012)
    # Persiennes rabattues contre le mur, lames inclinées (24 lames par étage dans le shader).
    for side in (-1, 1):
        x0, x1 = sorted((side * .24 * SX, side * .34 * SX))
        box(sc, 'Persienne cadre', x0, x1, -wz, wz, .03, .05, neutral, .006)
        step = SZ / 24
        z = -wz + step * .6
        while z < wz - step * .5:
            box(sc, 'Lame', x0 + .035, x1 - .035, z - step * .42, z + step * .42, .058, -.03, neutral, 0, math.radians(-28))
            z += step
        box(sc, 'Persienne traverse', x0, x1, -.04, .04, .05, .05, neutral, .006)
    # Bandeau d'étage, partagé entre le haut et le bas du module.
    for z in (-SZ / 2, SZ / 2):
        box(sc, 'Bandeau', -SX / 2, SX / 2, z - .1, z + .1, .06, .1, stone, .015)
        box(sc, 'Bandeau filet', -SX / 2, SX / 2, z + .1, z + .15, .095, .1, stone, .01)
    # Garde-corps en ferronnerie dans le tableau.
    box(sc, 'Main courante', -wx + .002, wx - .002, -wz + .92, -wz + .96, -.002, .04, iron)
    box(sc, 'Lisse basse', -wx + .002, wx - .002, -wz + .1, -wz + .13, -.002, .03, iron)
    x = -wx + .055
    while x < wx - .03:
        box(sc, 'Barreau', x - .009, x + .009, -wz + .1, -wz + .94, -.005, .023, iron)
        x += .11


def shop(sc):
    stone = material('pierre boutique', (.74, .69, .58), (1, 1, 1), PLASTER)
    wood = material('boiserie', (.10, .17, .15), (0, 0, 0))
    glass = material('vitrine', (.055, .085, .105), (0, 0, 0))
    sign = material('enseigne', (.09, .10, .11), (0, 0, 0))
    panel = material('panneau', (.80, .77, .68), (0, 0, 0))
    awning = material('store', (.92, .92, .92), (.5, .5, .5))
    stripe = material('store rayure', (.70, .70, .70), (.5, .5, .5))
    metal = material('métal', (.28, .29, .30), (0, 0, 0))
    ox, top = 1.25, .85
    # Piédroits en bossage et soubassement.
    for side in (-1, 1):
        x0, x1 = sorted((side * ox, side * SX / 2))
        z = -SZ / 2 + .36
        while z < 1.25:
            box(sc, 'Bossage', x0, x1, z + .012, min(z + .4, 1.25) - .012, .06, .1, stone, .018)
            z += .4
        box(sc, 'Fond piédroit', x0, x1, -SZ / 2, 1.25, .02, .5, stone)
        box(sc, 'Soubassement', x0 - .02 * (side < 0), x1 + .02 * (side > 0), -SZ / 2, -SZ / 2 + .36, .09, .1, stone, .02)
    # Devanture en retrait de 30 cm : allège bois, vitrine, porte à droite.
    box(sc, 'Fond devanture', -ox, ox, -SZ / 2, top, -.30, .5, glass)
    box(sc, 'Allège bois', -ox, .4, -SZ / 2, -1.05, -.24, .4, wood, .01)
    box(sc, 'Panneau allège', -ox + .12, .28, -SZ / 2 + .1, -1.15, -.225, .4, wood, .012)
    for name, x0, x1, z0, z1 in (('Cadre g', -ox, -ox + .07, -1.05, top), ('Meneau', -.45, -.39, -1.05, top),
                                 ('Cadre porte g', .4, .47, -SZ / 2, top), ('Cadre d', ox - .07, ox, -SZ / 2, top),
                                 ('Imposte', -ox, ox, .42, .48), ('Cadre h', -ox, ox, top - .07, top),
                                 ('Seuil', .4, ox, -SZ / 2, -SZ / 2 + .06), ('Plinthe porte', .47, ox - .07, -SZ / 2 + .06, -1.25)):
        box(sc, name, x0, x1, z0, z1, -.22, .4, wood, .008)
    box(sc, 'Poignée', .55, .58, -.55, -.2, -.19, .3, metal)
    # Bandeau d'enseigne et corniche.
    box(sc, 'Enseigne', -ox, ox, top, 1.25, .035, .1, sign, .01)
    box(sc, 'Panneau enseigne', -ox + .35, ox - .35, top + .09, 1.25 - .09, .05, .1, panel, .008)
    box(sc, 'Corniche', -SX / 2, SX / 2, 1.25, 1.43, .09, .1, stone, .02)
    box(sc, 'Corniche haute', -SX / 2, SX / 2, 1.43, SZ / 2, .15, .1, stone, .025)
    box(sc, 'Corniche filet', -SX / 2, SX / 2, 1.22, 1.25, .12, .1, stone, .008)
    # Store banne rayé, incliné vers la rue.
    n = 10
    for k in range(n):
        x0, x1 = -ox + .05 + (2 * ox - .1) * k / n, -ox + .05 + (2 * ox - .1) * (k + 1) / n
        box(sc, 'Store', x0, x1, .52, .84, .16, -.12, stripe if k % 2 else awning, 0, math.radians(-58))
    box(sc, 'Lambrequin', -ox + .05, ox - .05, .44, .56, .23, -.215, awning)
    box(sc, 'Barre de store', -ox + .03, ox - .03, .54, .57, .245, -.22, metal)


def override(name, build):
    m = bpy.data.materials.new('Passe ' + name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    em = nt.nodes.new('ShaderNodeEmission')
    nt.links.new(em.outputs[0], out.inputs[0])
    build(nt, em)
    return m


def normal_pass(nt, em):
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], sep.inputs[0])
    comb = nt.nodes.new('ShaderNodeCombineXYZ')
    for i, (axis, sign) in enumerate(((0, .5), (2, .5), (1, -.5))):  # tangente X, bitangente Z, sortie -Y
        mul = nt.nodes.new('ShaderNodeMath')
        mul.operation = 'MULTIPLY_ADD'
        mul.inputs[1].default_value = sign
        mul.inputs[2].default_value = .5
        nt.links.new(sep.outputs[axis], mul.inputs[0])
        nt.links.new(mul.outputs[0], comb.inputs[i])
    nt.links.new(comb.outputs[0], em.inputs[0])


def height_pass(nt, em):
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Position'], sep.inputs[0])
    rng = nt.nodes.new('ShaderNodeMapRange')
    rng.inputs['From Min'].default_value = -DEPTH_MIN  # y = -saillie
    rng.inputs['From Max'].default_value = -DEPTH_MAX
    rng.inputs['To Min'].default_value = 0
    rng.inputs['To Max'].default_value = 1
    nt.links.new(sep.outputs[1], rng.inputs['Value'])
    nt.links.new(rng.outputs[0], em.inputs[0])


def occlusion_pass(nt, em):
    ao = nt.nodes.new('ShaderNodeAmbientOcclusion')
    ao.samples = 16
    ao.inputs['Distance'].default_value = .45
    nt.links.new(ao.outputs['AO'], em.inputs[0])


def render(sc, layer, name, transform, mat=None):
    layer.material_override = mat
    sc.view_settings.view_transform = transform
    sc.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True, scene=sc.name)


def bake(name, build):
    sc = scene('Façade ' + name)
    build(sc)
    layer = sc.view_layers[0]
    render(sc, layer, name + '-couleur', 'Standard')
    for m, color, mask, mix in MATERIALS.values():
        mix.inputs[6].default_value = (*mask, 1)
        mix.inputs[0].default_value = 0
    render(sc, layer, name + '-teinte', 'Raw')
    for m, color, mask, mix in MATERIALS.values():
        mix.inputs[6].default_value = (*color, 1)
        mix.inputs[0].default_value = 1 if mix.inputs[7].is_linked else 0
    render(sc, layer, name + '-normale', 'Raw', override('normale', normal_pass))
    # Hauteur pour la parallaxe : sans les pièces fines (ferronnerie, menuiserie, poignée),
    # qui restent dans les normales et l'occlusion mais bruiteraient le lancer de rayon.
    thin = [o for o in sc.objects if o.name.split('.')[0] in THIN]
    for o in thin:
        o.hide_render = True
    render(sc, layer, name + '-hauteur', 'Raw', override('hauteur', height_pass))
    for o in thin:
        o.hide_render = False
    render(sc, layer, name + '-occlusion', 'Raw', override('occlusion', occlusion_pass))
    layer.material_override = None
    return sc


scenes = [bake('etage', storey), bake('boutique', shop)]
bpy.data.libraries.write(os.path.join(OUT, 'facade-modules.blend'), set(scenes), fake_user=True)
print('Modules cuits dans', OUT)
