# Chapter VII, the Wildwood kit (2026-10-29, build plan step C7): every piece the four forest regions and the huts are
# dressed from. Stylized low-poly, flat shaded, clean colours (the art rules), real sizes in metres.
# Blender: X right, Y back (the front faces -Y = Unity +Z), Z up; each piece's origin is on the ground at its foot.
#   trees      FK_Oak, FK_OakB (the road's broadleaves), FK_Birch, FK_Pine, FK_PineYoung (the pinewood), FK_DeadTree (the fen),
#              FK_AncientTree (the old wood: a huge trunk on roots), FK_Stump, FK_FallenLog
#   under      FK_Bush, FK_BushThick (big enough to lie in), FK_TallGrass, FK_Fern, FK_Reeds, FK_Flowers, FK_Mushrooms
#   rocks      FK_Rock, FK_RockB, FK_Boulder, FK_Stones
#   hiding     FK_HollowRock (a hollow under a slab of rock), FK_HollowLog, FK_OverturnedCart
#   road       FK_Bridge (timber, 10 m over the river), FK_Culvert (a stone tunnel under the road), FK_GuardPost, FK_Poster
#              (the wanted poster on its board), FK_Signpost, FK_Fence (a 3 m rail)
#   marsh      FK_Boardwalk (a 3 m run of planks on stakes), FK_Lilypads, FK_MarshPool (dark water, flat), FK_Cattails
#   camp       FK_CampRing (stones round charred logs), FK_LogPile, FK_Chopblock, FK_Tent
#   hut        FK_Hut (a one-room cabin, 5 x 4 m, door gap at -Y), FK_HutBed, FK_HutTable, FK_HutShelf, FK_HutChest, FK_Hearth
# Run headless: blender -b --factory-startup --python forest_kit.py -- build render   (then, after approval: -- export)
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Euler

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\ForestKit"
PREV = ROOT + r"\Blender\previews"
BLEND = ROOT + r"\Blender\ForestKit.blend"

# ---------------------------------------------------------------- materials (Unity: ForestKitSetup reads this table's colours)

SPEC = {
    "bark": ((0.3, 0.21, 0.13), 0.9), "bark_dark": ((0.2, 0.15, 0.11), 0.9), "bark_grey": ((0.38, 0.36, 0.33), 0.9),
    "birch": ((0.86, 0.84, 0.78), 0.8), "birch_mark": ((0.12, 0.11, 0.1), 0.8), "wood_cut": ((0.72, 0.56, 0.36), 0.85),
    "leaf": ((0.24, 0.42, 0.16), 0.85), "leaf_light": ((0.4, 0.55, 0.2), 0.85), "leaf_dark": ((0.14, 0.27, 0.12), 0.85),
    "leaf_old": ((0.17, 0.3, 0.16), 0.85), "pine": ((0.1, 0.25, 0.15), 0.85), "pine_light": ((0.17, 0.34, 0.18), 0.85),
    "grass": ((0.32, 0.47, 0.17), 0.9), "grass_dry": ((0.55, 0.52, 0.27), 0.9), "fern": ((0.2, 0.42, 0.15), 0.85),
    "reed": ((0.45, 0.48, 0.24), 0.9), "cattail": ((0.32, 0.2, 0.1), 0.85), "moss": ((0.2, 0.33, 0.12), 0.95),
    "stone": ((0.43, 0.42, 0.39), 0.9), "stone_dark": ((0.3, 0.29, 0.27), 0.9), "stone_moss": ((0.32, 0.37, 0.24), 0.9),
    "plank": ((0.47, 0.34, 0.21), 0.85), "plank_old": ((0.38, 0.33, 0.26), 0.9), "beam": ((0.33, 0.23, 0.14), 0.85),
    "thatch": ((0.55, 0.45, 0.25), 0.95), "iron": ((0.18, 0.17, 0.17), 0.5, 0.6), "rope": ((0.55, 0.45, 0.3), 0.9),
    "paper": ((0.86, 0.8, 0.64), 0.9), "ink": ((0.12, 0.08, 0.06), 0.9), "wax_red": ((0.6, 0.1, 0.08), 0.6),
    "canvas": ((0.62, 0.56, 0.42), 0.95), "blanket": ((0.45, 0.2, 0.15), 0.95), "straw": ((0.72, 0.6, 0.32), 0.95),
    "char": ((0.07, 0.06, 0.05), 0.95), "ash": ((0.4, 0.38, 0.35), 0.95), "water": ((0.04, 0.07, 0.07), 0.08),
    "lily": ((0.22, 0.42, 0.18), 0.6), "lily_flower": ((0.92, 0.88, 0.92), 0.7), "flower_y": ((0.95, 0.8, 0.2), 0.8),
    "flower_b": ((0.4, 0.45, 0.9), 0.8), "flower_w": ((0.92, 0.92, 0.88), 0.8), "mush_cap": ((0.62, 0.22, 0.14), 0.7),
    "mush_stem": ((0.85, 0.8, 0.68), 0.8), "brass": ((0.7, 0.55, 0.25), 0.35, 0.8), "clay": ((0.55, 0.33, 0.2), 0.85),
    "wheel": ((0.36, 0.25, 0.15), 0.85), "mud": ((0.25, 0.2, 0.13), 0.9),
    # the ground's growth (2026-10-29)
    "berry": ((0.72, 0.07, 0.1), 0.5), "heather": ((0.55, 0.28, 0.55), 0.85), "blueberry": ((0.16, 0.2, 0.45), 0.6),
    "clover": ((0.28, 0.5, 0.2), 0.85), "sedge": ((0.42, 0.46, 0.22), 0.9), "moss_light": ((0.3, 0.43, 0.15), 0.95),
    # the tasks' pieces (2026-11-10)
    "rag_red": ((0.8, 0.1, 0.07), 0.9), "band_yellow": ((0.82, 0.66, 0.14), 0.8), "rope_tar": ((0.2, 0.16, 0.12), 0.85),
    "honey": ((0.86, 0.52, 0.08), 0.3), "comb": ((0.9, 0.72, 0.3), 0.7), "fenwort": ((0.47, 0.58, 0.5), 0.85),
    "fenwort_dark": ((0.33, 0.44, 0.38), 0.85), "fenwort_flower": ((0.86, 0.84, 0.62), 0.8),
    # (felled timber: the bark colours again, on materials that do not sway in the wind)
    "log": ((0.3, 0.21, 0.13), 0.9), "log_dark": ((0.2, 0.15, 0.11), 0.9), "log_grey": ((0.38, 0.36, 0.33), 0.9),
}
MATS = {}
def M(key):
    if key in MATS: return MATS[key]
    s = SPEC[key]; name = "FK_" + key.title().replace("_", "")
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(s[0]) + (1,); b.inputs["Roughness"].default_value = s[1]
    b.inputs["Metallic"].default_value = s[2] if len(s) > 2 else 0.0
    m.diffuse_color = tuple(s[0]) + (1,)
    MATS[key] = m
    return m

# ---------------------------------------------------------------- building helpers (as the Pit kit)

class P:
    def __init__(s, name): s.name = name; s.bm = bmesh.new(); s.keys = []
    def mi(s, key):
        if key not in s.keys: s.keys.append(key)
        return s.keys.index(key)

def _tag(p, vs, key):
    i = p.mi(key)
    for f in {f for v in vs for f in v.link_faces}: f.material_index = i

def box(p, c, s, key, rot=(0, 0, 0)):
    vs = bmesh.ops.create_cube(p.bm, size=1.0)["verts"]
    bmesh.ops.scale(p.bm, vec=Vector(s), verts=vs)
    if any(rot): bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=Euler(rot).to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=Vector(c), verts=vs); _tag(p, vs, key)
    return vs

def cyl(p, a, b, r, key, n=8, r2=None):
    a, b = Vector(a), Vector(b); d = b - a
    vs = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=d.length)["verts"]
    bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=(a + b) / 2, verts=vs); _tag(p, vs, key)
    return vs

def lump(p, c, r, key, seed, rough=0.22, sub=1, rot=(0, 0, 0)):
    rnd = random.Random(seed)
    vs = bmesh.ops.create_icosphere(p.bm, subdivisions=sub, radius=1.0)["verts"]
    for v in vs:
        k = 1 + rnd.uniform(-rough, rough)
        v.co = Vector((v.co.x * r[0] * k, v.co.y * r[1] * k, v.co.z * r[2] * k))
    if any(rot): bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=Euler(rot).to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=Vector(c), verts=vs); _tag(p, vs, key)
    return vs

def disc(p, c, rx, ry, key, seed, n=14, rough=0.15, h=0.01):
    rnd = random.Random(seed); c = Vector(c)
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n; k = 1 + rnd.uniform(-rough, rough)
        ring.append(p.bm.verts.new(c + Vector((math.cos(a) * rx * k, math.sin(a) * ry * k, h))))
    mid = p.bm.verts.new(c + Vector((0, 0, h)))
    for i in range(n): p.bm.faces.new((mid, ring[i], ring[(i + 1) % n]))
    _tag(p, ring + [mid], key)
    return ring

def blade(p, base, h, w, lean, yaw, key):
    """one flat blade of grass / reed: a thin tapered quad pair, leaning"""
    base = Vector(base)
    d = Vector((math.cos(yaw), math.sin(yaw), 0))
    side = Vector((-d.y, d.x, 0)) * (w / 2)
    tip = base + Vector((0, 0, h)) + d * lean
    mid = base + Vector((0, 0, h * 0.55)) + d * (lean * 0.35)
    v = [p.bm.verts.new(base - side), p.bm.verts.new(base + side), p.bm.verts.new(mid + side * 0.6), p.bm.verts.new(mid - side * 0.6), p.bm.verts.new(tip)]
    p.bm.faces.new((v[0], v[1], v[2], v[3])); p.bm.faces.new((v[3], v[2], v[4]))
    _tag(p, v, key)

PIECES = {}
HOME = {}
def piece(group, at):
    def deco(fn):
        PIECES[fn.__name__] = (group, fn); HOME[fn.__name__] = Vector(at); return fn
    return deco

def finish(p):
    old = bpy.data.objects.get(p.name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(p.name + "_Mesh")
    bmesh.ops.recalc_face_normals(p.bm, faces=p.bm.faces[:])
    p.bm.to_mesh(me); p.bm.free()
    for k in p.keys: me.materials.append(M(k))
    for f in me.polygons: f.use_smooth = False
    ob = bpy.data.objects.new(p.name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

# ================================================================ trees

def _crown(p, c, r, keys, seed, n=5):
    rnd = random.Random(seed); c = Vector(c)
    lump(p, c, r, keys[0], seed, 0.18)
    for i in range(n):
        a = 2 * math.pi * i / n + rnd.uniform(-0.3, 0.3)
        o = Vector((math.cos(a) * r[0] * 0.65, math.sin(a) * r[1] * 0.65, rnd.uniform(-0.25, 0.35) * r[2]))
        s = rnd.uniform(0.5, 0.7)
        lump(p, c + o, (r[0] * s, r[1] * s, r[2] * s * 0.85), keys[i % len(keys)], seed + i + 1, 0.2)

def _trunk(p, h, r, key, seed, branches=2, top=0.55):
    rnd = random.Random(seed)
    cyl(p, (0, 0, -0.1), (0, 0, h), r, key, 7, r * top)
    for i in range(3):   # root flares
        a = 2 * math.pi * i / 3 + rnd.uniform(0, 1)
        cyl(p, (0, 0, 0.35), (math.cos(a) * r * 2.2, math.sin(a) * r * 2.2, -0.05), r * 0.45, key, 5, r * 0.15)
    for i in range(branches):
        a = rnd.uniform(0, 2 * math.pi); z = h * rnd.uniform(0.55, 0.8)
        cyl(p, (0, 0, z), (math.cos(a) * h * 0.22, math.sin(a) * h * 0.22, z + h * 0.18), r * 0.35, key, 5, r * 0.12)

@piece("trees", (0, 0, 0))
def FK_Oak():
    p = P("FK_Oak"); _trunk(p, 4.2, 0.32, "bark", 11)
    _crown(p, (0, 0, 6.0), (3.0, 3.0, 2.4), ("leaf", "leaf_light", "leaf"), 12, 6); return finish(p)

@piece("trees", (9, 0, 0))
def FK_OakB():
    p = P("FK_OakB"); _trunk(p, 3.4, 0.28, "bark", 21, 3)
    _crown(p, (0.3, 0.2, 5.0), (2.6, 2.3, 2.0), ("leaf_light", "leaf", "leaf_dark"), 22, 5); return finish(p)

@piece("trees", (18, 0, 0))
def FK_Birch():
    p = P("FK_Birch"); rnd = random.Random(31)
    cyl(p, (0, 0, -0.1), (0.15, 0, 7.5), 0.16, "birch", 6, 0.08)
    for i in range(9):
        z = 0.6 + i * 0.75 + rnd.uniform(-0.2, 0.2)
        box(p, (0.02 * i / 9, 0, z), (0.34 - 0.02 * i, 0.34 - 0.02 * i, 0.07), "birch_mark", (0, 0, rnd.uniform(0, 3)))
    _crown(p, (0.15, 0, 7.0), (1.5, 1.4, 2.6), ("leaf_light", "leaf"), 32, 4); return finish(p)

def _pine(p, h, r, seed, tiers=5):
    rnd = random.Random(seed)
    cyl(p, (0, 0, -0.1), (0, 0, h * 0.95), r * 0.09, "bark_dark", 6, r * 0.04)
    for i in range(tiers):
        t = i / tiers
        z0 = h * (0.18 + t * 0.7); rr = r * (1.0 - t * 0.75)
        cyl(p, (0, 0, z0), (0, 0, z0 + h * 0.3), rr, "pine" if i % 2 == 0 else "pine_light", 8, 0.0)

@piece("trees", (27, 0, 0))
def FK_Pine():
    p = P("FK_Pine"); _pine(p, 13.0, 3.0, 41, 6); return finish(p)

@piece("trees", (34, 0, 0))
def FK_PineYoung():
    p = P("FK_PineYoung"); _pine(p, 6.0, 1.7, 42, 4); return finish(p)

@piece("trees", (41, 0, 0))
def FK_DeadTree():
    p = P("FK_DeadTree"); rnd = random.Random(51)
    cyl(p, (0, 0, -0.1), (0.3, 0.2, 6.5), 0.3, "bark_grey", 6, 0.06)
    for i in range(5):
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(2.5, 5.5)
        e = Vector((math.cos(a) * rnd.uniform(1.2, 2.2), math.sin(a) * rnd.uniform(1.2, 2.2), z + rnd.uniform(0.5, 1.6)))
        cyl(p, (0.1, 0.1, z), e, 0.1, "bark_grey", 5, 0.02)
    lump(p, (0, 0, 0.1), (0.7, 0.7, 0.25), "moss", 52, 0.3); return finish(p)

@piece("trees", (50, 0, 0))
def FK_AncientTree():
    p = P("FK_AncientTree"); rnd = random.Random(61)
    cyl(p, (0, 0, -0.2), (0, 0, 9.0), 1.25, "bark_dark", 9, 0.75)
    for i in range(6):   # great roots climbing out of the ground
        a = 2 * math.pi * i / 6 + rnd.uniform(-0.2, 0.2)
        cyl(p, (math.cos(a) * 0.6, math.sin(a) * 0.6, 1.4), (math.cos(a) * 3.4, math.sin(a) * 3.4, -0.15), 0.42, "bark_dark", 6, 0.12)
    for i in range(4):
        a = 2 * math.pi * i / 4 + 0.5; z = 7.5 + i * 0.5
        cyl(p, (0, 0, z), (math.cos(a) * 4.5, math.sin(a) * 4.5, z + 2.2), 0.4, "bark_dark", 6, 0.15)
    lump(p, (0.9, -0.6, 1.0), (0.6, 0.4, 0.8), "moss", 62, 0.3)
    _crown(p, (0, 0, 12.5), (6.0, 6.0, 3.6), ("leaf_old", "leaf_dark", "leaf_old"), 63, 7); return finish(p)

@piece("trees", (60, 0, 0))
def FK_Stump():
    p = P("FK_Stump"); cyl(p, (0, 0, -0.1), (0, 0, 0.55), 0.45, "bark", 8, 0.4)
    disc(p, (0, 0, 0.55), 0.4, 0.4, "wood_cut", 71, 8, 0.02, 0.0); return finish(p)

@piece("trees", (66, 0, 0))
def FK_FallenLog():
    p = P("FK_FallenLog"); cyl(p, (-2.4, 0, 0.35), (2.4, 0.2, 0.32), 0.38, "bark", 8, 0.33)
    disc(p, (-2.42, 0, 0.35), 0.36, 0.36, "wood_cut", 81, 8, 0.02, 0.0)
    lump(p, (0.6, -0.1, 0.62), (0.7, 0.3, 0.12), "moss", 82, 0.3); return finish(p)

# ================================================================ undergrowth

@piece("under", (0, 20, 0))
def FK_Bush():
    p = P("FK_Bush"); _crown(p, (0, 0, 0.6), (0.9, 0.9, 0.7), ("leaf", "leaf_light"), 91, 4); return finish(p)

@piece("under", (6, 20, 0))
def FK_BushThick():
    p = P("FK_BushThick")
    _crown(p, (0, 0, 0.9), (1.8, 1.6, 1.0), ("leaf_dark", "leaf", "leaf_dark"), 101, 6)
    _crown(p, (1.2, 0.6, 0.7), (1.0, 1.0, 0.7), ("leaf", "leaf_dark"), 102, 3); return finish(p)

@piece("under", (12, 20, 0))
def FK_TallGrass():
    p = P("FK_TallGrass"); rnd = random.Random(111)
    for i in range(34):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0, 0.9)
        blade(p, (math.cos(a) * r, math.sin(a) * r, 0), rnd.uniform(0.7, 1.3), 0.09, rnd.uniform(0.1, 0.35), rnd.uniform(0, 6.3), "grass" if i % 4 else "grass_dry")
    return finish(p)

@piece("under", (17, 20, 0))
def FK_Fern():
    p = P("FK_Fern"); rnd = random.Random(121)
    for i in range(9):
        a = 2 * math.pi * i / 9 + rnd.uniform(-0.15, 0.15)
        blade(p, (0, 0, 0.02), 0.45, 0.26, 0.75, a, "fern")
    return finish(p)

@piece("under", (22, 20, 0))
def FK_Reeds():
    p = P("FK_Reeds"); rnd = random.Random(131)
    for i in range(26):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0, 0.7)
        blade(p, (math.cos(a) * r, math.sin(a) * r, 0), rnd.uniform(1.2, 1.9), 0.05, rnd.uniform(0.05, 0.2), rnd.uniform(0, 6.3), "reed")
    return finish(p)

@piece("under", (27, 20, 0))
def FK_Flowers():
    p = P("FK_Flowers"); rnd = random.Random(141)
    for i in range(14):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0, 0.6); x, y = math.cos(a) * r, math.sin(a) * r
        h = rnd.uniform(0.25, 0.45)
        cyl(p, (x, y, 0), (x, y, h), 0.012, "grass", 4)
        lump(p, (x, y, h), (0.05, 0.05, 0.03), ("flower_y", "flower_b", "flower_w")[i % 3], 142 + i, 0.1, 1)
    return finish(p)

@piece("under", (32, 20, 0))
def FK_Mushrooms():
    p = P("FK_Mushrooms"); rnd = random.Random(151)
    for i in range(5):
        x, y = rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3); h = rnd.uniform(0.08, 0.18)
        cyl(p, (x, y, 0), (x, y, h), 0.025, "mush_stem", 5)
        cyl(p, (x, y, h - 0.01), (x, y, h + 0.05), 0.07 + h * 0.2, "mush_cap", 7, 0.01)
    return finish(p)

# ================================================================ the ground's growth (2026-10-29: "lots of green on the ground")
# Scattered by the thousand (the builder merges them into chunks): grass of three heights, clover, shrubs, berries, heather,
# bracken, the fen's sedge, moss, saplings. Decoration only: they hide nobody and stop nothing.

def _blades(p, n, r, h0, h1, w, lean, keys, seed, arch=0.0):
    rnd = random.Random(seed)
    for i in range(n):
        a = rnd.uniform(0, 2 * math.pi); rr = r * math.sqrt(rnd.random())
        blade(p, (math.cos(a) * rr, math.sin(a) * rr, 0), rnd.uniform(h0, h1), w, rnd.uniform(lean * 0.4, lean) + arch * rr / max(r, 0.01),
              a + rnd.uniform(-0.6, 0.6), keys[i % len(keys)])

@piece("ground", (0, 200, 0))
def FK_GrassTuft():
    p = P("FK_GrassTuft"); _blades(p, 40, 0.35, 0.22, 0.5, 0.05, 0.18, ("grass", "grass", "clover", "grass_dry"), 601); return finish(p)

@piece("ground", (4, 200, 0))
def FK_GrassWild():
    p = P("FK_GrassWild"); rnd = random.Random(611)
    _blades(p, 56, 0.6, 0.4, 0.95, 0.055, 0.3, ("grass", "grass_dry", "grass", "clover"), 612)
    for i in range(7):   # seed heads nodding on long stems
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.1, 0.5); x, y = math.cos(a) * r, math.sin(a) * r; h = rnd.uniform(0.85, 1.15)
        cyl(p, (x, y, 0), (x + 0.08, y, h), 0.008, "grass_dry", 4)
        lump(p, (x + 0.09, y, h + 0.04), (0.025, 0.025, 0.07), "grass_dry", 613 + i, 0.1, 1)   # grass_dry, so the heads sway with their stems
    return finish(p)

@piece("ground", (8, 200, 0))
def FK_GrassPatch():
    p = P("FK_GrassPatch"); _blades(p, 110, 1.2, 0.1, 0.28, 0.045, 0.12, ("grass", "clover", "grass", "moss_light"), 621); return finish(p)

@piece("ground", (12, 200, 0))
def FK_Clover():
    p = P("FK_Clover"); rnd = random.Random(631)
    for i in range(28):
        a = rnd.uniform(0, 2 * math.pi); r = 0.8 * math.sqrt(rnd.random()); x, y = math.cos(a) * r, math.sin(a) * r; h = rnd.uniform(0.04, 0.1)
        for k in range(3):   # three round leaflets, flat
            b = a + k * 2.09
            disc(p, (x + math.cos(b) * 0.035, y + math.sin(b) * 0.035, 0), 0.04, 0.035, "clover", 632 + i * 3 + k, 4, 0.1, h)
        if i % 4 == 0:
            cyl(p, (x, y, 0), (x, y, h + 0.06), 0.005, "clover", 3)
            lump(p, (x, y, h + 0.07), (0.022, 0.022, 0.025), "flower_w", 700 + i, 0.15, 1)
    return finish(p)

@piece("ground", (16, 200, 0))
def FK_Shrub():
    p = P("FK_Shrub")
    for k in range(4): cyl(p, (0, 0, 0), ((k % 2 - 0.5) * 0.4, (k // 2 - 0.5) * 0.4, 0.45), 0.02, "bark", 4)
    _crown(p, (0, 0, 0.5), (0.45, 0.42, 0.32), ("leaf_light", "leaf", "leaf_light"), 641, 4); return finish(p)

@piece("ground", (20, 200, 0))
def FK_ShrubLow():
    p = P("FK_ShrubLow")
    _crown(p, (0, 0, 0.3), (0.75, 0.55, 0.26), ("leaf_dark", "leaf_old", "leaf"), 651, 5); return finish(p)

@piece("ground", (24, 200, 0))
def FK_BerryBush():
    p = P("FK_BerryBush"); rnd = random.Random(661)
    _crown(p, (0, 0, 0.45), (0.5, 0.48, 0.36), ("leaf", "leaf_dark"), 662, 4)
    for i in range(10):   # red berries on the outside of the crown
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(0.25, 0.75); rr = 0.5 * math.sqrt(max(0.0, 1 - ((z - 0.45) / 0.4) ** 2)) + 0.02
        lump(p, (math.cos(a) * rr, math.sin(a) * rr, z), (0.035, 0.035, 0.035), "berry", 663 + i, 0.05, 1)
    return finish(p)

@piece("ground", (28, 200, 0))
def FK_Blueberry():
    p = P("FK_Blueberry"); rnd = random.Random(681)
    for i in range(5): lump(p, (rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 0.16), (0.22, 0.22, 0.14), ("leaf_dark", "leaf")[i % 2], 682 + i, 0.25, 1)
    for i in range(9): lump(p, (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), rnd.uniform(0.12, 0.28)), (0.025, 0.025, 0.025), "blueberry", 690 + i, 0.05, 1)
    return finish(p)

@piece("ground", (32, 200, 0))
def FK_Heather():
    p = P("FK_Heather"); rnd = random.Random(711)
    for i in range(4):   # a low dark mound of needles
        lump(p, (rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), 0.1), (0.3, 0.28, 0.14), ("leaf_dark", "leaf_old")[i % 2], 711 + i, 0.25, 1)
    for i in range(20):  # little purple flower heads crowding its top
        a = rnd.uniform(0, 2 * math.pi); r = 0.42 * math.sqrt(rnd.random()); x, y = math.cos(a) * r, math.sin(a) * r
        z = 0.2 * (1 - (r / 0.5) ** 2) + 0.06
        lump(p, (x, y, z), (0.035, 0.035, 0.07), "heather", 720 + i, 0.2, 1, (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), 0))
    return finish(p)

@piece("ground", (36, 200, 0))
def FK_Bracken():
    p = P("FK_Bracken"); rnd = random.Random(731)
    for i in range(11):   # fronds arching out, the inner ones taller
        a = 2 * math.pi * i / 11 + rnd.uniform(-0.2, 0.2); inner = i % 2 == 0
        blade(p, (0, 0, 0.02), rnd.uniform(0.85, 1.05) if inner else rnd.uniform(0.5, 0.7), 0.24, rnd.uniform(0.5, 0.75), a,
              "fern" if i % 3 else "grass")
    return finish(p)

@piece("ground", (40, 200, 0))
def FK_Sedge():
    p = P("FK_Sedge")
    lump(p, (0, 0, 0.06), (0.32, 0.32, 0.12), "mud", 741, 0.25, 1)
    _blades(p, 48, 0.3, 0.45, 0.85, 0.04, 0.2, ("sedge", "sedge", "grass_dry"), 742, arch=0.45); return finish(p)

@piece("ground", (44, 200, 0))
def FK_MossPatch():
    p = P("FK_MossPatch"); rnd = random.Random(751)
    disc(p, (0, 0, 0.0), 0.9, 0.7, "moss", 752, 14, 0.3, 0.02)
    for i in range(8): lump(p, (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.45, 0.45), 0.04), (0.16, 0.14, 0.06), ("moss_light", "moss")[i % 2], 753 + i, 0.3, 1)
    return finish(p)

@piece("ground", (48, 200, 0))
def FK_Sapling():
    p = P("FK_Sapling")
    cyl(p, (0, 0, -0.05), (0.03, 0, 1.25), 0.035, "bark", 5, 0.015)
    for k, z in enumerate((0.6, 0.85)): cyl(p, (0.01, 0, z), (0.25 * (1 if k else -1), 0.1, z + 0.25), 0.012, "bark", 4)
    _crown(p, (0.03, 0, 1.25), (0.3, 0.3, 0.32), ("leaf_light", "leaf"), 761, 3); return finish(p)

# ================================================================ rocks

@piece("rocks", (0, 40, 0))
def FK_Rock():
    p = P("FK_Rock"); lump(p, (0, 0, 0.35), (0.9, 0.7, 0.55), "stone", 161, 0.25)
    lump(p, (0.2, 0.1, 0.75), (0.5, 0.4, 0.15), "stone_moss", 162, 0.2); return finish(p)

@piece("rocks", (5, 40, 0))
def FK_RockB():
    p = P("FK_RockB"); lump(p, (0, 0, 0.5), (0.7, 0.8, 0.9), "stone_dark", 171, 0.28)
    lump(p, (0.8, 0.3, 0.25), (0.45, 0.4, 0.3), "stone", 172, 0.25); return finish(p)

@piece("rocks", (11, 40, 0))
def FK_Boulder():
    p = P("FK_Boulder"); lump(p, (0, 0, 1.1), (2.0, 1.7, 1.5), "stone", 181, 0.2)
    lump(p, (0.3, 0.2, 2.4), (1.4, 1.1, 0.35), "stone_moss", 182, 0.2); return finish(p)

@piece("rocks", (18, 40, 0))
def FK_Stones():
    p = P("FK_Stones"); rnd = random.Random(191)
    for i in range(6): lump(p, (rnd.uniform(-0.8, 0.8), rnd.uniform(-0.8, 0.8), 0.1), (0.22, 0.18, 0.14), "stone", 192 + i, 0.3)
    return finish(p)

# ================================================================ hiding places

@piece("hiding", (0, 60, 0))
def FK_HollowRock():
    """a slab of rock propped on two boulders: a dark hollow under it to crawl into (opening at -Y)"""
    p = P("FK_HollowRock")
    lump(p, (-1.3, 0.2, 0.55), (0.8, 1.2, 0.7), "stone_dark", 201, 0.2)
    lump(p, (1.3, 0.3, 0.55), (0.8, 1.2, 0.7), "stone_dark", 202, 0.2)
    lump(p, (0, 0.6, 0.6), (1.2, 0.5, 0.65), "stone_dark", 203, 0.2)   # the back
    lump(p, (0, 0.2, 1.35), (2.3, 1.6, 0.45), "stone", 204, 0.15)        # the slab
    lump(p, (0.3, 0.3, 1.75), (1.6, 1.1, 0.12), "stone_moss", 205, 0.2)
    disc(p, (0, 0, 0.0), 1.0, 0.8, "char", 206, 10, 0.1, 0.005)          # the dark under it
    return finish(p)

@piece("hiding", (7, 60, 0))
def FK_HollowLog():
    """a fallen giant, hollow: the open end at -X, big enough to crawl into"""
    p = P("FK_HollowLog")
    n = 10; R, r = 0.85, 0.62; L = 4.2
    outer, inner = [], []
    for end in (0, 1):
        x = -L / 2 + end * L
        outer.append([p.bm.verts.new(Vector((x, math.cos(2 * math.pi * i / n) * R, 0.82 + math.sin(2 * math.pi * i / n) * R))) for i in range(n)])
        inner.append([p.bm.verts.new(Vector((x, math.cos(2 * math.pi * i / n) * r, 0.82 + math.sin(2 * math.pi * i / n) * r))) for i in range(n)])
    for i in range(n):
        j = (i + 1) % n
        p.bm.faces.new((outer[0][i], outer[0][j], outer[1][j], outer[1][i]))
        p.bm.faces.new((inner[0][j], inner[0][i], inner[1][i], inner[1][j]))
        p.bm.faces.new((outer[0][j], outer[0][i], inner[0][i], inner[0][j]))
    _tag(p, [v for ring in outer for v in ring], "bark_dark")
    _tag(p, [v for ring in inner for v in ring], "wood_cut")
    cyl(p, (L / 2 - 0.25, 0, 0.82), (L / 2 - 0.02, 0, 0.82), r * 1.02, "wood_cut", n)   # the far end, closed by rot
    lump(p, (0.4, 0.2, 1.62), (1.4, 0.5, 0.1), "moss", 212, 0.3)
    return finish(p)

@piece("hiding", (14, 60, 0))
def FK_OverturnedCart():
    """a farm cart tipped onto its side in the ditch: its floor a plank wall (at +Y), its low sides sticking out toward
    -Y over a dark gap to crawl into, the axle standing up with one wheel on the ground and one in the air"""
    p = P("FK_OverturnedCart"); L, Hh = 3.2, 1.5
    box(p, (0, 0.9, Hh / 2 + 0.02), (L, 0.1, Hh), "plank_old")                     # the floor, standing
    for z in (0.06, Hh - 0.02): box(p, (0, 0.62, z), (L, 0.56, 0.08), "plank_old")  # the long sides
    for x in (-L / 2 + 0.04, L / 2 - 0.04): box(p, (x, 0.62, Hh / 2), (0.08, 0.56, Hh), "plank")   # the ends
    for x in (-0.9, 0.0, 0.9): box(p, (x, 0.97, Hh / 2), (0.1, 0.06, Hh), "beam")   # battens on the floor's underside
    cyl(p, (-0.4, 1.12, 0.0), (-0.4, 1.12, Hh + 0.15), 0.07, "beam", 6)              # the axle, standing up
    cyl(p, (-0.4, 1.12, 0.02), (-0.4, 1.12, 0.14), 0.62, "wheel", 10)                # a wheel on the ground
    cyl(p, (-0.4, 1.12, Hh + 0.02), (-0.4, 1.12, Hh + 0.14), 0.62, "wheel", 10)      # one in the air
    for k in range(4):
        a = k * math.pi / 4
        box(p, (-0.4, 1.12, Hh + 0.16), (1.1, 0.06, 0.05), "beam", (0, 0, a))          # its spokes
    box(p, (L / 2 + 0.9, 0.9, 0.12), (1.9, 0.1, 0.1), "beam", (0, 0, math.radians(6)))   # a shaft on the ground
    disc(p, (0, 0.3, 0.0), 1.5, 0.45, "char", 221, 10, 0.1, 0.004)                  # the dark under it
    disc(p, (0.5, -0.5, 0.0), 1.8, 0.7, "mud", 222, 12, 0.15, 0.003)
    return finish(p)

# ================================================================ the road

@piece("road", (0, 80, 0))
def FK_Bridge():
    """a timber bridge 10 m long (along Y), 4 m wide, on two stone piers each side of the river"""
    p = P("FK_Bridge"); L, W = 10.0, 4.0
    for y in (-L / 2 + 0.6, L / 2 - 0.6):
        box(p, (0, y, 0.2), (W + 0.8, 1.4, 1.2), "stone")
    for i in range(int(L / 0.5)):
        y = -L / 2 + 0.25 + i * 0.5
        box(p, (0, y, 0.85), (W, 0.46, 0.1), "plank" if i % 3 else "plank_old")
    for x in (-W / 2 + 0.3, W / 2 - 0.3): box(p, (x, 0, 0.7), (0.3, L, 0.25), "beam")
    for x in (-W / 2, W / 2):
        for y in (-4.5, -1.5, 1.5, 4.5): cyl(p, (x, y, 0.8), (x, y, 1.9), 0.09, "beam", 6)
        box(p, (x, 0, 1.85), (0.12, L, 0.14), "beam")
    return finish(p)

@piece("road", (12, 80, 0))
def FK_Culvert():
    """a stone tunnel under the road (along Y, 7 m), 1.3 m high: crawl through it, unseen from the road"""
    p = P("FK_Culvert"); L = 7.0
    for x in (-1.0, 1.0): box(p, (x, 0, 0.5), (0.5, L, 1.3), "stone_dark")
    for i in range(7):
        a0 = math.pi * i / 7; a1 = math.pi * (i + 1) / 7
        c = Vector(((math.cos(a0) + math.cos(a1)) / 2 * 1.0, 0, 1.15 + (math.sin(a0) + math.sin(a1)) / 2 * 0.55))
        box(p, c, (0.48, L, 0.3), "stone", (0, -(a0 + a1) / 2 + math.pi / 2, 0))
    for y in (-L / 2, L / 2): box(p, (0, y, 1.9), (3.4, 0.4, 0.5), "stone_moss")
    disc(p, (0, 0, 0.0), 0.7, L / 2, "water", 231, 8, 0.0, 0.02)
    return finish(p)

@piece("road", (20, 80, 0))
def FK_GuardPost():
    """the watch's post at a crossroads: a lean-to roof on posts, a bench, a brazier, a pike rack"""
    p = P("FK_GuardPost")
    for x, y in ((-1.5, -1.0), (1.5, -1.0), (-1.5, 1.0), (1.5, 1.0)):
        cyl(p, (x, y, 0), (x, y, 2.6 if y > 0 else 2.2), 0.1, "beam", 6)
    box(p, (0, 0, 2.45), (3.6, 2.6, 0.12), "thatch", (math.radians(-9), 0, 0))
    box(p, (0, 0.8, 0.45), (2.4, 0.4, 0.08), "plank")
    for x in (-1.0, 1.0): box(p, (x, 0.8, 0.22), (0.1, 0.35, 0.44), "beam")
    cyl(p, (2.3, -1.4, 0), (2.3, -1.4, 0.8), 0.06, "iron", 5)
    cyl(p, (2.3, -1.4, 0.8), (2.3, -1.4, 1.05), 0.35, "iron", 8, 0.42)
    lump(p, (2.3, -1.4, 1.02), (0.28, 0.28, 0.12), "char", 241, 0.2)
    box(p, (-1.4, 0.0, 1.2), (0.1, 1.6, 0.08), "beam")
    for y in (-0.5, 0.0, 0.5): cyl(p, (-1.4, y, 0.1), (-1.4, y, 2.4), 0.03, "beam", 4)
    return finish(p)

@piece("road", (28, 80, 0))
def FK_Poster():
    """the notice board by the road, the hero's wanted poster nailed to it (the face, a price in red)"""
    p = P("FK_Poster")
    for x in (-0.6, 0.6): cyl(p, (x, 0, 0), (x, 0, 2.0), 0.07, "beam", 6)
    box(p, (0, 0, 1.45), (1.5, 0.08, 1.0), "plank_old")
    box(p, (0, -0.06, 2.02), (1.7, 0.4, 0.08), "thatch", (math.radians(18), 0, 0))
    box(p, (-0.15, -0.05, 1.45), (0.7, 0.01, 0.85), "paper")
    lump(p, (-0.15, -0.065, 1.6), (0.15, 0.01, 0.2), "ink", 251, 0.15)    # the face
    box(p, (-0.15, -0.065, 1.27), (0.45, 0.01, 0.08), "wax_red")           # the price
    box(p, (-0.15, -0.065, 1.16), (0.5, 0.01, 0.04), "ink")
    box(p, (0.45, -0.05, 1.5), (0.35, 0.01, 0.45), "paper", (0, math.radians(8), 0))
    return finish(p)

@piece("road", (34, 80, 0))
def FK_Signpost():
    p = P("FK_Signpost"); cyl(p, (0, 0, 0), (0, 0, 2.4), 0.07, "beam", 6)
    box(p, (0.45, 0, 2.05), (0.9, 0.05, 0.2), "plank", (0, 0, math.radians(8)))
    box(p, (-0.4, 0, 1.75), (0.8, 0.05, 0.2), "plank", (0, 0, math.radians(-12)))
    return finish(p)

@piece("road", (40, 80, 0))
def FK_Fence():
    p = P("FK_Fence")
    for x in (-1.5, 0.0, 1.5): cyl(p, (x, 0, 0), (x, 0, 1.1), 0.06, "beam", 5)
    for z in (0.5, 0.95): box(p, (0, 0, z), (3.1, 0.07, 0.09), "plank_old", (0, math.radians(2), 0))
    return finish(p)

# ================================================================ the marsh

@piece("marsh", (0, 100, 0))
def FK_Boardwalk():
    """a 3 m run of planks across the fen (along Y) on stakes, its top 0.3 m above the water"""
    p = P("FK_Boardwalk"); rnd = random.Random(261)
    for i in range(10):
        y = -1.35 + i * 0.3
        box(p, (rnd.uniform(-0.04, 0.04), y, 0.3), (1.2, 0.26, 0.06), "plank_old", (0, 0, rnd.uniform(-0.05, 0.05)))
    for x in (-0.55, 0.55): box(p, (x, 0, 0.22), (0.1, 3.0, 0.1), "beam")
    for x in (-0.55, 0.55):
        for y in (-1.3, 1.3): cyl(p, (x, y, -0.4), (x, y, 0.35), 0.06, "beam", 5)
    return finish(p)

@piece("marsh", (5, 100, 0))
def FK_Lilypads():
    p = P("FK_Lilypads"); rnd = random.Random(271)
    for i in range(7):
        x, y = rnd.uniform(-1.2, 1.2), rnd.uniform(-1.2, 1.2)
        disc(p, (x, y, 0.03), rnd.uniform(0.18, 0.3), rnd.uniform(0.18, 0.3), "lily", 272 + i, 9, 0.08, 0.0)
    lump(p, (0.3, 0.2, 0.08), (0.08, 0.08, 0.05), "lily_flower", 281, 0.2)
    return finish(p)

@piece("marsh", (11, 100, 0))
def FK_MarshPool():
    """dark still water with a muddy rim, flat (laid over the fen's low ground)"""
    p = P("FK_MarshPool")
    disc(p, (0, 0, 0.0), 4.6, 3.4, "mud", 291, 18, 0.12, 0.01)
    disc(p, (0, 0, 0.0), 4.0, 2.9, "water", 292, 18, 0.12, 0.025)
    return finish(p)

@piece("marsh", (22, 100, 0))
def FK_Cattails():
    p = P("FK_Cattails"); rnd = random.Random(301)
    for i in range(9):
        x, y = rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4); h = rnd.uniform(1.2, 1.7)
        cyl(p, (x, y, 0), (x, y, h), 0.015, "reed", 4)
        cyl(p, (x, y, h - 0.25), (x, y, h - 0.02), 0.045, "cattail", 6)
        blade(p, (x, y, 0), h * 0.8, 0.06, 0.25, rnd.uniform(0, 6.3), "reed")
    return finish(p)

# ================================================================ camps

@piece("camp", (0, 120, 0))
def FK_CampRing():
    p = P("FK_CampRing"); rnd = random.Random(311)
    for i in range(8):
        a = 2 * math.pi * i / 8
        lump(p, (math.cos(a) * 0.65, math.sin(a) * 0.65, 0.1), (0.17, 0.14, 0.13), "stone", 312 + i, 0.25)
    disc(p, (0, 0, 0), 0.5, 0.5, "ash", 321, 10, 0.1, 0.01)
    for i in range(4):
        a = i * 0.8
        cyl(p, (math.cos(a) * 0.35, math.sin(a) * 0.35, 0.06), (-math.cos(a) * 0.2, -math.sin(a) * 0.2, 0.18), 0.05, "char", 5)
    return finish(p)

@piece("camp", (5, 120, 0))
def FK_LogPile():
    p = P("FK_LogPile")
    rows = ((-0.6, 0.0, 0.2), (0.0, 0.0, 0.2), (0.6, 0.0, 0.2), (-0.3, 0.0, 0.55), (0.3, 0.0, 0.55), (0.0, 0.0, 0.9))
    for x, y, z in rows:
        cyl(p, (x, -1.2, z), (x, 1.2, z), 0.2, "bark", 7)
        disc(p, (x, -1.21, z), 0.19, 0.19, "wood_cut", int(x * 100 + z * 10) + 400, 7, 0.02, 0.0)
    for x in (-1.0, 1.0): cyl(p, (x, 0, 0), (x, 0, 1.1), 0.06, "beam", 5)
    return finish(p)

@piece("camp", (11, 120, 0))
def FK_Chopblock():
    p = P("FK_Chopblock"); cyl(p, (0, 0, 0), (0, 0, 0.6), 0.36, "bark", 8)
    disc(p, (0, 0, 0.6), 0.34, 0.34, "wood_cut", 331, 8, 0.02, 0.0)
    cyl(p, (0.05, 0, 0.62), (0.45, 0.05, 1.05), 0.025, "beam", 5)      # the axe handle
    box(p, (0.0, 0.0, 0.66), (0.18, 0.04, 0.12), "iron", (0, math.radians(-40), 0))
    for i in range(4): box(p, (0.5 + i * 0.12, 0.4, 0.06), (0.1, 0.35, 0.1), "wood_cut", (0, 0, i * 0.7))
    return finish(p)

@piece("camp", (16, 120, 0))
def FK_Tent():
    """a hunters' ridge tent, 2.4 m long, open at -Y"""
    p = P("FK_Tent")
    lean = math.atan2(1.0, 1.3); slope = math.hypot(1.0, 1.3)
    for s in (-1, 1): box(p, (s * 0.5, 0, 0.65), (0.05, 2.4, slope), "canvas", (0, -s * lean, 0))
    cyl(p, (0, -1.25, 0), (0, -1.25, 1.3), 0.04, "beam", 5); cyl(p, (0, 1.25, 0), (0, 1.25, 1.3), 0.04, "beam", 5)
    box(p, (0, 1.2, 0.6), (1.6, 0.05, 1.1), "canvas")
    box(p, (0, 0.2, 0.05), (0.9, 1.8, 0.08), "blanket")
    return finish(p)

# ================================================================ the hut

@piece("hut", (0, 140, 0))
def FK_Hut():
    """a one-room log cabin, inside 5 x 4 m, walls 2.4 m, the door gap (1.1 m) in the -Y wall, a thatched roof"""
    p = P("FK_Hut"); W, D, H, T = 5.0, 4.0, 2.4, 0.22
    box(p, (0, 0, 0.05), (W, D, 0.1), "plank")
    def logs(c, along_x, length):
        for i in range(8):
            z = 0.15 + i * 0.3
            if along_x: cyl(p, (c[0] - length / 2, c[1], z), (c[0] + length / 2, c[1], z), 0.15, "bark" if i % 2 else "bark_dark", 6)
            else: cyl(p, (c[0], c[1] - length / 2, z), (c[0], c[1] + length / 2, z), 0.15, "bark" if i % 2 else "bark_dark", 6)
    logs((0, D / 2), True, W + 0.5)
    logs((-W / 2, 0), False, D + 0.5); logs((W / 2, 0), False, D + 0.5)
    gap = 1.1; side = (W + 0.5 - gap) / 2
    logs((-(gap / 2 + side / 2), -D / 2), True, side); logs(((gap / 2 + side / 2), -D / 2), True, side)
    box(p, (0, -D / 2, 2.15), (gap + 0.3, 0.3, 0.3), "beam")               # the lintel
    # gables and the roof
    for y in (-D / 2, D / 2):
        v = [p.bm.verts.new(Vector((-W / 2 - 0.2, y, H + 0.05))), p.bm.verts.new(Vector((W / 2 + 0.2, y, H + 0.05))), p.bm.verts.new(Vector((0, y, H + 1.5)))]
        p.bm.faces.new(v); _tag(p, v, "plank_old")
    for s in (-1, 1):
        box(p, (s * (W / 4 + 0.15), 0, H + 0.82), (W / 2 + 0.9, D + 0.9, 0.18), "thatch", (0, math.radians(s * 31), 0))
    box(p, (0, 0, H + 1.55), (0.3, D + 0.9, 0.2), "thatch")
    cyl(p, (1.6, 1.2, H), (1.6, 1.2, H + 2.0), 0.25, "stone_dark", 6)   # the chimney
    return finish(p)

@piece("hut", (8, 140, 0))
def FK_HutBed():
    p = P("FK_HutBed"); box(p, (0, 0, 0.25), (0.95, 2.0, 0.12), "plank")
    for x in (-0.42, 0.42):
        for y in (-0.92, 0.92): box(p, (x, y, 0.12), (0.1, 0.1, 0.25), "beam")
    box(p, (0, 0.05, 0.38), (0.85, 1.8, 0.14), "straw"); box(p, (0, -0.25, 0.47), (0.86, 1.1, 0.05), "blanket")
    return finish(p)

@piece("hut", (12, 140, 0))
def FK_HutTable():
    p = P("FK_HutTable"); box(p, (0, 0, 0.75), (1.3, 0.8, 0.07), "plank")
    for x in (-0.55, 0.55):
        for y in (-0.32, 0.32): box(p, (x, y, 0.37), (0.08, 0.08, 0.74), "beam")
    for x in (-0.9, 0.9): box(p, (x, 0, 0.45), (0.35, 0.35, 0.06), "plank_old"); cyl(p, (x, 0, 0), (x, 0, 0.44), 0.05, "beam", 5)
    cyl(p, (0.2, 0.1, 0.78), (0.2, 0.1, 0.86), 0.09, "clay", 8)
    return finish(p)

@piece("hut", (16, 140, 0))
def FK_HutShelf():
    p = P("FK_HutShelf")
    for x in (-0.6, 0.6): box(p, (x, 0, 0.9), (0.06, 0.3, 1.8), "beam")
    for z in (0.4, 0.9, 1.4): box(p, (0, 0, z), (1.25, 0.3, 0.05), "plank")
    for i, x in enumerate((-0.4, -0.1, 0.25)): cyl(p, (x, 0, 0.93), (x, 0, 1.08 + i * 0.03), 0.07, "clay", 7)
    box(p, (0.35, 0, 1.5), (0.3, 0.22, 0.15), "canvas")
    return finish(p)

@piece("hut", (20, 140, 0))
def FK_HutChest():
    p = P("FK_HutChest"); box(p, (0, 0, 0.27), (0.9, 0.55, 0.5), "plank")
    box(p, (0, 0, 0.56), (0.92, 0.57, 0.1), "plank_old")
    for x in (-0.3, 0.3): box(p, (x, 0, 0.3), (0.05, 0.58, 0.55), "iron")
    box(p, (0, -0.29, 0.42), (0.1, 0.03, 0.12), "brass")
    return finish(p)

@piece("hut", (24, 140, 0))
def FK_Hearth():
    p = P("FK_Hearth"); rnd = random.Random(341)
    for i in range(10):
        a = math.pi * i / 9
        lump(p, (math.cos(a) * 0.7, math.sin(a) * 0.4 + 0.15, 0.3), (0.2, 0.18, 0.3), "stone_dark", 342 + i, 0.2)
    box(p, (0, 0.45, 1.2), (1.5, 0.4, 2.4), "stone_dark")
    disc(p, (0, 0, 0.0), 0.5, 0.35, "ash", 351, 9, 0.1, 0.01)
    for i in range(3): cyl(p, (-0.3 + i * 0.3, -0.1, 0.07), (0.1 + i * 0.1, 0.25, 0.12), 0.05, "char", 5)
    return finish(p)

# ================================================================ the fen fire (2026-10-29): what the fen's trees are after it
# Each is its live tree burnt through: the same trunk, charred black, the leaves gone, the twigs burnt to stubs, a top
# snapped off here and there, and grey ash round the foot. The game shows one in place of its tree when that ground has
# burnt out (FenFireLook; the builder puts each as an inactive "Charred" child of its tree).

def _ash(p, r, seed):
    disc(p, (0, 0, 0.0), r, r * 0.85, "ash", seed, 12, 0.25, 0.015)

@piece("burnt", (0, 180, 0))
def FK_CharredDeadTree():
    p = P("FK_CharredDeadTree"); rnd = random.Random(51)
    cyl(p, (0, 0, -0.1), (0.3, 0.2, 6.2), 0.3, "char", 6, 0.06)
    for i in range(5):
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(2.5, 5.5)
        k = rnd.uniform(0.35, 0.6)   # burnt back to a stub
        e = Vector((math.cos(a) * rnd.uniform(1.2, 2.2) * k, math.sin(a) * rnd.uniform(1.2, 2.2) * k, z + rnd.uniform(0.5, 1.6) * k))
        cyl(p, (0.1, 0.1, z), e, 0.09, "char", 5, 0.03)
    _ash(p, 0.9, 52); return finish(p)

@piece("burnt", (8, 180, 0))
def FK_CharredBirch():
    p = P("FK_CharredBirch"); rnd = random.Random(31)
    cyl(p, (0, 0, -0.1), (0.1, 0, 4.9), 0.16, "char", 6, 0.1)
    # the top snapped off: a jagged break, the broken piece lying at the foot
    for i in range(4):
        a = i * math.pi / 2 + rnd.uniform(-0.3, 0.3)
        cyl(p, (0.1, 0, 4.8), (0.1 + math.cos(a) * 0.08, math.sin(a) * 0.08, 5.15 + rnd.uniform(0, 0.25)), 0.05, "char", 4, 0.0)
    cyl(p, (0.6, 0.2, 0.12), (2.6, 1.0, 0.18), 0.12, "char", 6, 0.08)
    for i in range(4):   # pale bark left in strips under the soot
        z = 0.8 + i * 0.9 + rnd.uniform(-0.2, 0.2)
        box(p, (0.02 * i, -0.13, z), (0.12, 0.06, 0.22), "birch", (0, 0, rnd.uniform(-0.4, 0.4)))
    for i in range(3):
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(2.6, 4.4)
        cyl(p, (0.05, 0, z), (math.cos(a) * 0.6, math.sin(a) * 0.6, z + 0.4), 0.04, "char", 4, 0.01)
    _ash(p, 0.7, 33); return finish(p)

@piece("burnt", (16, 180, 0))
def FK_CharredPineYoung():
    p = P("FK_CharredPineYoung"); rnd = random.Random(42)
    cyl(p, (0, 0, -0.1), (0, 0, 5.6), 0.15, "char", 6, 0.03)
    for t in range(4):   # each tier's whorl burnt to bare twigs
        z = 6.0 * (0.18 + t / 4 * 0.7); rr = 1.7 * (1.0 - t / 4 * 0.75) * 0.7
        for k in range(6):
            a = 2 * math.pi * k / 6 + rnd.uniform(-0.2, 0.2)
            cyl(p, (0, 0, z + 0.3), (math.cos(a) * rr, math.sin(a) * rr, z + 0.05), 0.035, "char", 4, 0.008)
    _ash(p, 0.9, 43); return finish(p)

@piece("burnt", (24, 180, 0))
def FK_CharredOakB():
    p = P("FK_CharredOakB"); rnd = random.Random(21)
    cyl(p, (0, 0, -0.1), (0, 0, 3.4), 0.28, "char", 7, 0.28 * 0.55)
    for i in range(3):   # the root flares, as the live tree's
        a = 2 * math.pi * i / 3 + rnd.uniform(0, 1)
        cyl(p, (0, 0, 0.35), (math.cos(a) * 0.62, math.sin(a) * 0.62, -0.05), 0.13, "char", 5, 0.04)
    for i in range(6):   # the crown's limbs, bare and black
        a = 2 * math.pi * i / 6 + rnd.uniform(-0.3, 0.3); z = rnd.uniform(2.6, 3.4)
        e = Vector((math.cos(a) * rnd.uniform(1.4, 2.3), math.sin(a) * rnd.uniform(1.4, 2.3), z + rnd.uniform(1.0, 2.0)))
        cyl(p, (0, 0, z), e, 0.11, "char", 5, 0.03)
        for j in range(2):
            b2 = rnd.uniform(0, 2 * math.pi); m = Vector((0, 0, z)).lerp(e, 0.65)
            cyl(p, m, m + Vector((math.cos(b2) * 0.6, math.sin(b2) * 0.6, 0.5)), 0.04, "char", 4, 0.01)
    _ash(p, 1.2, 23); return finish(p)

# ================================================================ the hidden door (step C13)

@piece("door", (0, 160, 0))
def FK_RockHill():
    """the hamlet's hill: a heap of rock 14 m wide, 6 m high, a cave mouth 2.6 m wide at its front (-Y) for the boulder"""
    p = P("FK_RockHill"); rnd = random.Random(401)
    for i in range(9):
        a = math.pi * (0.15 + 0.7 * i / 8)
        x = math.cos(a) * 5.5; y = 1.0 + math.sin(a) * 3.0
        lump(p, (x, y, 2.0 + rnd.uniform(0, 1.2)), (2.4, 2.2, 2.6), "stone_dark" if i % 2 else "stone", 402 + i, 0.18)
    lump(p, (0, 3.2, 4.2), (4.5, 3.4, 2.2), "stone_moss", 420, 0.15)
    for x in (-2.4, 2.4): lump(p, (x, 0.2, 1.5), (1.3, 1.4, 1.7), "stone_dark", 421 + int(x), 0.15)   # the jambs of the mouth
    lump(p, (0, 0.4, 3.3), (2.6, 1.3, 0.8), "stone", 425, 0.12)                                      # the lintel rock
    box(p, (0, 1.4, 1.3), (2.6, 2.4, 2.6), "char")                                                   # the dark inside
    for i in range(10): lump(p, (rnd.uniform(-6, 6), rnd.uniform(1, 5), 5.3 + rnd.uniform(0, 0.8)), (0.6, 0.5, 0.3), "moss", 430 + i, 0.3)
    return finish(p)

@piece("door", (16, 160, 0))
def FK_DoorBoulder():
    """the round boulder that shuts the mouth (2.8 m across): it rolls aside when the marks are right"""
    p = P("FK_DoorBoulder")
    lump(p, (0, 0, 1.4), (1.5, 1.1, 1.45), "stone", 441, 0.1)
    lump(p, (0.3, -0.4, 2.3), (0.8, 0.5, 0.25), "stone_moss", 442, 0.2)
    for k, (x, z) in enumerate(((-0.7, 1.9), (0.6, 1.1), (-0.3, 0.7), (0.5, 2.0))):   # the four marks scratched on its face, faint
        q = 1 - (x / 1.5) ** 2 - ((z - 1.4) / 1.45) ** 2
        y = -1.1 * math.sqrt(max(0.0, q)) + 0.03            # on the face of the stone, sunk a little
        box(p, (x, y, z), (0.18, 0.05, 0.18), "ink", (0, math.radians(45), 0))
    return finish(p)

@piece("door", (22, 160, 0))
def FK_MarkPost():
    """an old post with a pin for the turning plate (its face at -Y, 1.2 m up) and a notch on top that marks the reading"""
    p = P("FK_MarkPost")
    cyl(p, (0, 0, -0.1), (0, 0, 1.75), 0.16, "bark_grey", 8, 0.13)
    cyl(p, (0, -0.1, 1.2), (0, -0.28, 1.2), 0.05, "iron", 6)
    box(p, (0, -0.18, 1.83), (0.12, 0.06, 0.16), "iron")                     # the notch's pointer, over the plate
    lump(p, (0, 0, 0.1), (0.35, 0.35, 0.15), "moss", 451, 0.3)
    return finish(p)

def _glyph(p, kind, c, r):
    """a raised sign at c on a plate facing -Y (x across, z up), about r across"""
    c = Vector(c); key = "char" if r > 0.4 else "ink"
    if kind == "wolf":       # a wolf's head: two ears, a long snout to the right
        lump(p, c, (r * 0.35, 0.02, r * 0.3), key, 461, 0.0)
        for s_ in (-1, 1): cyl(p, c + Vector((s_ * r * 0.18, 0, r * 0.2)), c + Vector((s_ * r * 0.24, 0, r * 0.5)), r * 0.09, key, 4, 0.0)
        cyl(p, c + Vector((r * 0.25, 0, -r * 0.05)), c + Vector((r * 0.62, 0, -r * 0.12)), r * 0.12, key, 4, r * 0.04)
    elif kind == "moon":     # a crescent: an arc of little blocks
        for k in range(9):
            a = math.radians(-120 + k * 30)
            box(p, c + Vector((math.cos(a) * r * 0.4, 0, math.sin(a) * r * 0.4)), (r * 0.16, 0.03, r * 0.16), key, (0, -a, 0))
    elif kind == "raven":    # a bird in flight: a body, two swept wings, a beak
        lump(p, c, (r * 0.28, 0.02, r * 0.12), key, 471, 0.0)
        for s_ in (-1, 1): cyl(p, c + Vector((s_ * r * 0.05, 0, r * 0.05)), c + Vector((s_ * r * 0.55, 0, r * 0.35)), r * 0.1, key, 4, r * 0.02)
        cyl(p, c + Vector((r * 0.28, 0, 0)), c + Vector((r * 0.45, 0, -r * 0.03)), r * 0.06, key, 4, 0.0)
    else:                    # an eye: an almond and its pupil
        for s_ in (-1, 1):
            for k in range(7):
                t = k / 6 - 0.5
                box(p, c + Vector((t * r * 0.9, 0, s_ * r * 0.25 * (1 - (2 * t) ** 2))), (r * 0.15, 0.03, r * 0.07), key)
        lump(p, c, (r * 0.13, 0.02, r * 0.13), key, 481, 0.0)

@piece("door", (26, 160, 0))
def FK_MarkRing():
    """the turning plate (0.8 m across, its pivot at the origin, facing -Y): the four signs round its rim, read at the top
    under the post's pointer: wolf (top), moon (right), raven (bottom), eye (left) at rest"""
    p = P("FK_MarkRing")
    cyl(p, (0, 0.03, 0), (0, -0.06, 0), 0.42, "wood_cut", 12)
    cyl(p, (0, -0.06, 0), (0, -0.07, 0), 0.12, "iron", 8)
    for kind, a in (("wolf", 90), ("moon", 0), ("raven", 270), ("eye", 180)):
        r_ = math.radians(a)
        _glyph(p, kind, (math.cos(r_) * 0.27, -0.075, math.sin(r_) * 0.27), 0.24)
    return finish(p)

# ================================================================ the mandatory tasks' pieces (2026-11-10, the rebuild)
#   tasks      FK_Raft (a log raft, its origin on the water), FK_GatePosts + FK_GateBar (the bridge post's bar: the bar's
#              origin is its pivot, it runs along -X = Unity +X), FK_RopeBridge / FK_RopeBridgeBroken (13.2 m between the
#              posts along Y, the deck's top at z = 0), FK_Barricade (a 5.4 m run of palisade), FK_BarricadeGate (its
#              leaf: origin at the hinge, along -X), FK_Beehive (a wild hive in a hollow trunk), FK_PlankStack,
#              FK_RopeCoil (hangs from its origin), FK_Fenwort, FK_RagStake (a stake with the eel-catcher's red rags),
#              FK_BellPost + FK_BellCord (a 2 m run of cord with a bell, origin at its middle), FK_MarkStone_Wolf /
#              _Moon / _Raven / _Eye (Nyx's marks: the sign and its strokes cut in a standing stone's -Y face),
#              FK_Snare / FK_SnareSprung (Varek's snares in the dell: the noose at the origin, the sapling at +X)

def _rope(p, a, b, r, key="rope", sag=0.0, n=1):
    """a rope from a to b hanging sag metres at its middle, in n straight runs"""
    a, b = Vector(a), Vector(b); prev = a
    for i in range(1, n + 1):
        t = i / n
        q = a.lerp(b, t) - Vector((0, 0, sag * 4 * t * (1 - t)))
        cyl(p, prev, q, r, key, 5); prev = q

def _ring(p, c, r, thick, key, n=12, axis='Y', tilt=0.0, squash=1.0):
    """a ring of rope round c (in the XZ plane for axis Y, the XY plane for axis Z), leaning tilt about X"""
    c = Vector(c); pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        v = Vector((math.cos(a) * r, 0, math.sin(a) * r * squash)) if axis == 'Y' else Vector((math.cos(a) * r, math.sin(a) * r * squash, 0))
        if tilt: v = Euler((tilt, 0, 0)).to_matrix() @ v
        pts.append(c + v)
    for i in range(n): cyl(p, pts[i], pts[(i + 1) % n], thick, key, 5)

@piece("tasks", (0, 220, 0))
def FK_Raft():
    """a raft of six logs lashed over two cross-poles, 3.3 m long (along Y), its pole lying on it; origin on the water"""
    p = P("FK_Raft"); rnd = random.Random(601)
    for i in range(6):
        x = -0.85 + i * 0.34; a = -1.6 + rnd.uniform(-0.12, 0.12); b = 1.6 + rnd.uniform(-0.15, 0.15)
        cyl(p, (x, a, 0.02), (x, b, 0.02), 0.17, "log" if i % 2 else "log_dark", 7)
        for y in (a - 0.004, b + 0.004): cyl(p, (x, y, 0.02), (x, y + (0.002 if y > 0 else -0.002), 0.02), 0.14, "wood_cut", 7)   # the end grain
    for y in (-1.15, 1.15):
        cyl(p, (-1.12, y, 0.22), (1.12, y, 0.22), 0.055, "beam", 6)
        for i in range(6):
            x = -0.85 + i * 0.34
            box(p, (x, y, 0.2), (0.07, 0.16, 0.09), "rope")
    cyl(p, (-0.55, -1.9, 0.26), (0.5, 1.7, 0.3), 0.035, "wood_cut", 6)            # the pole
    _ring(p, (0.62, -0.2, 0.2), 0.2, 0.025, "rope", 10, 'Z')                       # a coil of its mooring rope
    _ring(p, (0.62, -0.2, 0.235), 0.16, 0.025, "rope", 10, 'Z')
    return finish(p)

@piece("tasks", (6, 220, 0))
def FK_GatePosts():
    """the bar's two posts, the gate's middle at the origin: the pivot's pair at Unity x = -1.9 (the pin 1 m up), the
    forked rest and its chain at the other end; a wardens' yellow board on the pivot's side"""
    p = P("FK_GatePosts")
    for y in (-0.16, 0.16):
        cyl(p, (1.9, y, -0.2), (1.9, y, 1.4), 0.085, "beam", 7)
    cyl(p, (1.9, -0.26, 1.0), (1.9, 0.26, 1.0), 0.03, "iron", 6)
    box(p, (1.9, 0, 0.12), (0.3, 0.55, 0.12), "beam")
    cyl(p, (-2.05, 0, -0.2), (-2.05, 0, 0.9), 0.1, "beam", 7)
    for y in (-0.12, 0.12): box(p, (-2.05, y, 1.05), (0.12, 0.06, 0.4), "beam")
    box(p, (-2.05, 0, 0.88), (0.16, 0.32, 0.06), "iron")
    for k in range(5): _ring(p, (-2.05, -0.2, 0.8 - k * 0.07), 0.03, 0.01, "iron", 6, 'Y' if k % 2 else 'Z')    # the chain
    box(p, (-2.05, -0.2, 0.42), (0.09, 0.04, 0.11), "iron")                                                    # and its lock
    cyl(p, (1.9, -0.2, 1.35), (1.9, -0.2, 1.8), 0.03, "beam", 5)
    box(p, (1.9, -0.26, 1.62), (0.5, 0.04, 0.3), "plank"); box(p, (1.9, -0.285, 1.62), (0.42, 0.012, 0.09), "band_yellow")
    for x in (1.9, -2.05): lump(p, (x, 0, 0.03), (0.32, 0.36, 0.1), "mud", 611 + int(x), 0.25)
    return finish(p)

@piece("tasks", (12, 220, 0))
def FK_GateBar():
    """the bar: 4.2 m of pole in the wardens' yellow bands, a stone lashed on as its counterweight; origin at its pivot"""
    p = P("FK_GateBar")
    cyl(p, (0.75, 0, 0), (-4.15, 0, 0), 0.07, "plank", 8, 0.055)
    for k in range(5): cyl(p, (-0.55 - k * 0.85, 0, 0), (-0.85 - k * 0.85, 0, 0), 0.076, "band_yellow", 8)
    lump(p, (0.62, 0, -0.16), (0.2, 0.17, 0.17), "stone", 615, 0.2)
    for x in (0.52, 0.72): _ring(p, (x, 0, -0.1), 0.2, 0.015, "rope", 8, 'Y', math.radians(90))
    cyl(p, (0, -0.085, 0), (0, 0.085, 0), 0.11, "iron", 8)
    _ring(p, (-4.0, 0, -0.1), 0.04, 0.012, "iron", 6, 'Y')
    return finish(p)

def _bridge_ends(p, L=13.2):
    """the rope bridge's four posts, their stays and anchor stakes (shared by the whole and the broken bridge)"""
    for sy in (-1, 1):
        y = sy * (L / 2 + 0.5)
        for sx in (-1, 1):
            x = sx * 0.85
            cyl(p, (x, y, -0.5), (x, y, 1.5), 0.11, "log", 7, 0.09)
            cyl(p, (x, y, 1.5), (x, y, 1.505), 0.08, "wood_cut", 7)
            box(p, (x, y, 1.3), (0.26, 0.26, 0.09), "rope")
            cyl(p, (x * 1.5, y + sy * 1.5, -0.2), (x * 1.42, y + sy * 1.35, 0.45), 0.06, "log_dark", 6)      # the anchor stake
            _rope(p, (x, y, 1.3), (x * 1.44, y + sy * 1.4, 0.3), 0.022)
        box(p, (0, y, -0.06), (2.0, 0.24, 0.16), "beam")                                                    # the sill the deck hangs from

@piece("tasks", (18, 220, 0))
def FK_RopeBridge():
    """the rope bridge over Splitrock, mended: 13.2 m of planks on two ropes between four posts, hand ropes each side"""
    p = P("FK_RopeBridge"); L = 13.2; rnd = random.Random(631)
    _bridge_ends(p, L)
    n = int((L + 1.0) / 0.36)
    for i in range(n):
        y = -(L + 1.0) / 2 + 0.18 + i * 0.36
        new = 10 < i < n - 12 and i % 2 == 0          # the fresh planks he laid, among the old
        box(p, (rnd.uniform(-0.03, 0.03), y, -0.028), (1.5 + rnd.uniform(-0.08, 0.08), 0.31, 0.05), "wood_cut" if new else ("plank_old" if i % 3 else "plank"), (0, 0, rnd.uniform(-0.03, 0.03)))
    for sx in (-1, 1):
        x = sx * 0.62
        cyl(p, (x, -L / 2 - 0.5, -0.075), (x, L / 2 + 0.5, -0.075), 0.03, "rope", 5)
        a = Vector((sx * 0.85, -L / 2 - 0.5, 1.3)); b = Vector((sx * 0.85, L / 2 + 0.5, 1.3))
        _rope(p, a, b, 0.024, "rope", 0.4, 12)
        for k in range(1, 9):
            t = k / 9; top = a.lerp(b, t) - Vector((0, 0, 0.4 * 4 * t * (1 - t)))
            cyl(p, top, (sx * 0.72, top.y, -0.03), 0.012, "rope", 4)
    return finish(p)

@piece("tasks", (24, 220, 0))
def FK_RopeBridgeBroken():
    """the same bridge as he finds it: the foot ropes parted, the deck hanging down the south wall, a hand rope left"""
    p = P("FK_RopeBridgeBroken"); L = 13.2; rnd = random.Random(641)
    _bridge_ends(p, L)
    for i in range(4):                                                             # a few boards still lie at each end
        for sy in (-1, 1):
            if sy > 0 and i > 2: continue
            y = sy * ((L + 1.0) / 2 - 0.18 - i * 0.36)
            box(p, (rnd.uniform(-0.04, 0.04), y, -0.028 - i * 0.012), (1.5, 0.31, 0.05), "plank_old" if i % 2 else "plank", (rnd.uniform(-0.05, 0.05) - sy * i * 0.03, 0, rnd.uniform(-0.05, 0.05)))
    y0 = -L / 2 + 0.75                                                             # the deck's hanging end, down the south wall
    for i in range(11):
        z = -0.25 - i * 0.37
        if i in (3, 4, 8): continue
        box(p, (rnd.uniform(-0.05, 0.05), y0 + 0.06 + rnd.uniform(-0.03, 0.03), z), (1.5, 0.05, 0.31), "plank_old" if i % 3 else "plank", (rnd.uniform(-0.06, 0.06), rnd.uniform(-0.08, 0.08), 0))
    for sx in (-1, 1):
        cyl(p, (sx * 0.62, y0, -0.07), (sx * 0.62 + rnd.uniform(-0.1, 0.1), y0 + 0.05, -4.6), 0.03, "rope", 5)
    cyl(p, (0.62, L / 2 + 0.5, -0.075), (0.62, L / 2 - 0.9, -0.12), 0.03, "rope", 5)       # the parted foot ropes' stumps
    cyl(p, (0.62, L / 2 - 0.9, -0.12), (0.6, L / 2 - 1.3, -1.5), 0.03, "rope", 5)
    cyl(p, (-0.62, L / 2 + 0.5, -0.075), (-0.62, L / 2 - 0.8, -0.14), 0.03, "rope", 5)
    cyl(p, (-0.62, L / 2 - 0.8, -0.14), (-0.64, L / 2 - 1.1, -1.1), 0.03, "rope", 5)
    _rope(p, (-0.85, -L / 2 - 0.5, 1.3), (-0.85, L / 2 + 0.5, 1.3), 0.024, "rope", 1.1, 12)  # the one hand rope left, slack
    cyl(p, (0.85, -L / 2 - 0.5, 1.3), (0.9, -L / 2 + 0.3, -0.9), 0.024, "rope", 5)           # the other hangs from each post
    cyl(p, (0.85, L / 2 + 0.5, 1.3), (0.88, L / 2 - 0.2, -0.6), 0.024, "rope", 5)
    return finish(p)

@piece("tasks", (30, 220, 0))
def FK_Barricade():
    """a 5.4 m run of the woodcutters' palisade (along X): sharpened logs to the height of two men, two rails lashed
    across and two props behind (the camp's side, +Y)"""
    p = P("FK_Barricade"); rnd = random.Random(651)
    n = 14
    for i in range(n):
        x = -2.7 + 0.193 + i * 0.386; h = 3.2 + rnd.uniform(-0.15, 0.3); r = 0.185 + rnd.uniform(-0.02, 0.015)
        cyl(p, (x, rnd.uniform(-0.04, 0.04), -0.3), (x, rnd.uniform(-0.03, 0.03), h), r, ("log", "log_dark", "log")[i % 3], 7)
        cyl(p, (x, 0, h), (x + rnd.uniform(-0.03, 0.03), 0, h + 0.5), r, "wood_cut", 7, 0.02)
    for z in (1.0, 2.5):
        cyl(p, (-2.7, 0.24, z), (2.7, 0.24, z + 0.05), 0.085, "beam", 6)
        for i in range(0, n, 3): box(p, (-2.7 + 0.193 + i * 0.386, 0.2, z + 0.02), (0.09, 0.22, 0.24), "rope")
    for x in (-1.5, 1.5):
        cyl(p, (x, 0.25, 2.3), (x + 0.1, 1.9, -0.1), 0.1, "log_dark", 6)
    lump(p, (-0.4, -0.35, 0.1), (0.45, 0.25, 0.2), "stone", 655, 0.25); lump(p, (1.7, -0.3, 0.08), (0.3, 0.22, 0.16), "stone_moss", 656, 0.25)
    return finish(p)

@piece("tasks", (37, 220, 0))
def FK_BarricadeGate():
    """the barricade's gate leaf, 4.8 m wide and 2.9 m high: split planks on three rails and a brace, iron straps at
    its hinge; origin at the hinge's foot, the leaf along -X (Unity +X)"""
    p = P("FK_BarricadeGate"); rnd = random.Random(661)
    W = 4.8; n = 16
    for i in range(n):
        x = -(i + 0.5) * W / n; h = 2.75 + rnd.uniform(-0.08, 0.15)
        box(p, (x, 0, 0.1 + h / 2), (W / n - 0.025, 0.07, h), ("plank", "plank_old", "plank", "beam")[i % 4])
    for z in (0.5, 1.5, 2.5):
        box(p, (-W / 2, -0.07, z), (W, 0.08, 0.2), "beam")
        box(p, (-0.3, -0.115, z), (0.6, 0.02, 0.1), "iron")
    box(p, (-W / 2, -0.075, 1.5), (W * 1.02, 0.07, 0.18), "beam", (0, math.atan2(2.0, W), 0))
    cyl(p, (0, 0, 0), (0, 0, 2.95), 0.1, "beam", 7)
    box(p, (-W + 0.5, 0.09, 1.25), (0.9, 0.08, 0.14), "beam")                      # the bar's bracket, on the camp's side
    for x in (-W + 0.15, -W + 0.85): box(p, (x, 0.07, 1.25), (0.08, 0.1, 0.3), "iron")
    return finish(p)

@piece("tasks", (44, 220, 0))
def FK_Beehive():
    """a wild hive: a hollow dead trunk split open down its front (-Y), the combs hanging in the dark, honey running out"""
    p = P("FK_Beehive"); rnd = random.Random(671)
    n = 11; R = 0.42
    for i in range(n):
        a = math.radians(-90) + 2 * math.pi * i / n
        if i in (0, 1, n - 1): continue                                            # the split
        h = 1.55 + rnd.uniform(-0.25, 0.3); c = Vector((math.cos(a) * R, math.sin(a) * R, 0))
        box(p, c + Vector((0, 0, h / 2 - 0.1)), (0.27, 0.11, h), "log_grey" if i % 2 else "log", (0, 0, a + math.pi / 2))
        cyl(p, c + Vector((0, 0, h - 0.1)), c * 0.92 + Vector((0, 0, h + 0.22)), 0.09, "log_grey", 4, 0.0)
    cyl(p, (0, 0.03, -0.1), (0, 0.03, 1.45), 0.36, "char", 9)                      # the dark inside
    for k, (x, z, w, h) in enumerate(((-0.13, 0.95, 0.2, 0.42), (0.06, 1.02, 0.22, 0.5), (0.2, 0.9, 0.14, 0.34), (-0.03, 0.62, 0.2, 0.3))):
        lump(p, (x, -0.3 - k * 0.012, z), (w / 2, 0.035, h / 2), "comb", 672 + k, 0.08, 1)
    lump(p, (0.0, -0.4, 0.34), (0.1, 0.05, 0.16), "honey", 678, 0.1); lump(p, (0.05, -0.47, 0.06), (0.16, 0.12, 0.035), "honey", 679, 0.15)
    for i in range(4):
        a = i * 1.7 + 0.3
        cyl(p, (math.cos(a) * 0.38, math.sin(a) * 0.38, 0.0), (math.cos(a) * 0.75, math.sin(a) * 0.75, -0.08), 0.1, "log", 5, 0.04)
    lump(p, (0.3, 0.25, 0.05), (0.3, 0.28, 0.12), "moss", 680, 0.3)
    for i in range(7):                                                             # the bees about its mouth
        box(p, (rnd.uniform(-0.3, 0.3), -0.5 - rnd.uniform(0, 0.3), 0.6 + rnd.uniform(0, 0.8)), (0.03, 0.045, 0.03), "flower_y" if i % 2 else "ink", (rnd.uniform(0, 1), 0, rnd.uniform(0, 3)))
    return finish(p)

@piece("tasks", (48, 220, 0))
def FK_PlankStack():
    """a stack of sawn planks 2.4 m long on two bearers, the top bundle tied ready for the cart"""
    p = P("FK_PlankStack"); rnd = random.Random(681)
    for x in (-0.75, 0.75): box(p, (x, 0, 0.06), (0.12, 1.0, 0.12), "beam")
    for layer in range(8):
        for k in range(4):
            if layer == 7 and k in (0, 3): continue
            box(p, ((rnd.uniform(-0.04, 0.04)), -0.36 + k * 0.24, 0.15 + layer * 0.062), (2.4 + rnd.uniform(-0.1, 0.1), 0.22, 0.05), ("wood_cut", "plank", "wood_cut")[(layer + k) % 3], (0, 0, rnd.uniform(-0.012, 0.012)))
    for x in (-0.55, 0.55):
        box(p, (x, 0, 0.6), (0.06, 0.54, 0.14), "rope_tar")
    box(p, (0.3, -0.75, 0.3), (1.6, 0.2, 0.05), "wood_cut", (math.radians(62), 0, 0.1))      # one stood against the stack
    lump(p, (-0.9, 0.7, 0.03), (0.3, 0.25, 0.05), "straw", 685, 0.3)                        # sawdust
    return finish(p)

@piece("tasks", (52, 220, 0))
def FK_RopeCoil():
    """a coil of tarred rope hanging from a peg (the origin is the peg), bound round at its top"""
    p = P("FK_RopeCoil")
    for k in range(5):
        _ring(p, (0.0, -0.03 - k * 0.018 + (k % 2) * 0.01, -0.26), 0.2 + (k % 3) * 0.012, 0.022, "rope" if k % 2 else "rope_tar", 12, 'Y', 0.0, 1.25)
    box(p, (0, -0.06, -0.03), (0.09, 0.14, 0.13), "rope_tar")
    cyl(p, (0, 0.06, 0.0), (0, -0.14, 0.02), 0.022, "beam", 6)                      # the peg
    cyl(p, (0.03, -0.07, -0.08), (0.1, -0.09, -0.36), 0.02, "rope", 5)              # its loose end
    return finish(p)

@piece("tasks", (55, 220, 0))
def FK_Fenwort():
    """fenwort: a rosette of broad grey-green leaves and three pale flower spikes, knee high"""
    p = P("FK_Fenwort"); rnd = random.Random(691)
    for i in range(9):
        a = 2 * math.pi * i / 9 + rnd.uniform(-0.2, 0.2)
        blade(p, (math.cos(a) * 0.04, math.sin(a) * 0.04, 0), 0.26 + rnd.uniform(0, 0.12), 0.15, 0.24 + rnd.uniform(0, 0.1), a, "fenwort" if i % 3 else "fenwort_dark")
    for i in range(3):
        a = i * 2.1 + 0.5; b = Vector((math.cos(a) * 0.05, math.sin(a) * 0.05, 0)); t = b + Vector((math.cos(a) * 0.07, math.sin(a) * 0.07, 0.46 + i * 0.06))
        cyl(p, b, t, 0.012, "fenwort_dark", 4)
        for k in range(5): lump(p, b.lerp(t, 0.62 + k * 0.095), (0.035 - k * 0.004, 0.035 - k * 0.004, 0.03), "fenwort_flower", 692 + i * 5 + k, 0.15, 1)
    return finish(p)

@piece("tasks", (57, 220, 0))
def FK_RagStake():
    """one of the eel-catcher's old stakes in the bog, her red rag tied at eye height: a knot and two tails in the wind"""
    p = P("FK_RagStake")
    cyl(p, (0, 0, -0.4), (0.07, 0.03, 1.85), 0.055, "log_grey", 6, 0.035)
    lump(p, (0.055, 0.02, 1.55), (0.085, 0.085, 0.06), "rag_red", 701, 0.12)
    box(p, (0.2, 0.02, 1.43), (0.36, 0.012, 0.13), "rag_red", (0, math.radians(38), 0))
    box(p, (0.36, 0.03, 1.25), (0.2, 0.012, 0.11), "rag_red", (0, math.radians(62), 0.2))
    box(p, (0.0, -0.08, 1.38), (0.11, 0.012, 0.34), "rag_red", (math.radians(-14), 0, 0.3))
    for k in range(3): blade(p, (0.1 * math.cos(k * 2.1), 0.1 * math.sin(k * 2.1), 0), 0.5, 0.03, 0.12, k * 2.1, "sedge")
    lump(p, (0, 0, 0.0), (0.2, 0.2, 0.06), "mud", 702, 0.25)
    return finish(p)

@piece("tasks", (59, 220, 0))
def FK_BellPost():
    """a short stake of Varek's bell line, the cord made fast 0.42 m up"""
    p = P("FK_BellPost")
    cyl(p, (0, 0, -0.25), (0.02, 0.03, 0.62), 0.045, "log_dark", 6, 0.035)
    box(p, (0.008, 0.012, 0.42), (0.1, 0.1, 0.045), "rope")
    lump(p, (0, 0, 0.0), (0.14, 0.14, 0.05), "moss", 705, 0.3)
    return finish(p)

@piece("tasks", (61, 220, 0))
def FK_BellCord():
    """a 2 m run of the bell line (along X, origin at its middle, the cord at z = 0): a thin cord and one small brass bell"""
    p = P("FK_BellCord")
    _rope(p, (-1, 0, 0), (1, 0, 0), 0.008, "rope", 0.03, 4)
    cyl(p, (0, 0, -0.03), (0, 0, -0.06), 0.004, "rope", 4)
    cyl(p, (0, 0, -0.055), (0, 0, -0.115), 0.016, "brass", 7, 0.036)
    lump(p, (0, 0, -0.125), (0.012, 0.012, 0.012), "iron", 707, 0.0)
    return finish(p)

def _sapling(p, pts, r0=0.035, r1=0.012):
    """a thin young trunk through pts, tapering, a few leaves at its top"""
    n = len(pts) - 1
    for i in range(n):
        cyl(p, pts[i], pts[i + 1], r0 + (r1 - r0) * i / n, "log", 5, r0 + (r1 - r0) * (i + 1) / n)
    tip = Vector(pts[-1]); back = (Vector(pts[-1]) - Vector(pts[-2])).normalized()
    for k in range(4):
        q = tip - back * (0.08 + 0.1 * k)
        lump(p, q + Vector((0, (0.07 if k % 2 else -0.07), 0.03)), (0.09, 0.06, 0.035), "leaf" if k % 2 else "leaf_light", 760 + k, 0.2)

@piece("tasks", (75, 220, 0))
def FK_Snare():
    """one of Varek's snares, set (its noose at the origin): a sapling bent right over and held by a notched peg, the
    cord down to a noose laid flat on the path, dead leaves half over it"""
    p = P("FK_Snare"); rnd = random.Random(751)
    pts = [(1.0, 0, -0.1), (0.98, 0, 0.45), (0.86, 0, 0.9), (0.62, 0, 1.18), (0.36, 0, 1.12), (0.2, 0, 0.9)]
    _sapling(p, pts)
    cyl(p, (0.2, 0, 0.9), (0.24, 0.0, 0.16), 0.008, "rope", 4)                     # the cord, taut
    cyl(p, (0.26, 0.02, -0.1), (0.24, 0.0, 0.22), 0.022, "log_dark", 5)            # the notched peg that holds it
    box(p, (0.235, 0.0, 0.16), (0.07, 0.03, 0.03), "log_dark")
    _ring(p, (0, 0, 0.012), 0.27, 0.009, "rope", 14, 'Z')                          # the noose
    cyl(p, (0.24, 0.0, 0.16), (0.26, 0.0, 0.015), 0.008, "rope", 4)
    for k in range(6):                                                             # dead leaves scattered over it
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0.1, 0.36)
        disc(p, (math.cos(a) * r, math.sin(a) * r, 0.016 + k * 0.002), 0.07, 0.045, "grass_dry" if k % 2 else "leaf_old", 752 + k, 6, 0.2, 0.0)
    return finish(p)

@piece("tasks", (78, 220, 0))
def FK_SnareSprung():
    """the same snare sprung or cut loose: the sapling stands up again, the cord and its empty noose swinging from it"""
    p = P("FK_SnareSprung")
    pts = [(1.0, 0, -0.1), (0.98, 0, 0.5), (0.95, 0, 1.0), (0.9, 0, 1.5), (0.84, 0, 1.95), (0.78, 0, 2.3)]
    _sapling(p, pts)
    cyl(p, (0.78, 0, 2.3), (0.7, 0.02, 1.25), 0.008, "rope", 4)
    _ring(p, (0.7, 0.02, 1.1), 0.15, 0.009, "rope", 10, 'Y')
    cyl(p, (0.26, 0.02, -0.1), (0.24, 0.0, 0.22), 0.022, "log_dark", 5)
    box(p, (0.235, 0.0, 0.16), (0.07, 0.03, 0.03), "log_dark")
    return finish(p)

def _mark_stone(kind, strokes, seed):
    """a standing stone man-high, mossed at its foot; on its smoothed -Y face Nyx's sign, and under it its strokes"""
    p = P("FK_MarkStone_" + kind.title())
    lump(p, (0, 0.08, 0.85), (0.62, 0.42, 1.12), "stone", seed, 0.13, 2, (0.06, 0.04, seed % 5 * 0.1))
    lump(p, (0.45, 0.25, 0.2), (0.4, 0.38, 0.3), "stone_dark", seed + 1, 0.25); lump(p, (-0.5, 0.1, 0.12), (0.3, 0.3, 0.2), "stone_moss", seed + 2, 0.25)
    box(p, (0, -0.31, 1.02), (0.74, 0.1, 1.0), "stone_dark", (math.radians(-3), 0, 0))    # the dressed face
    _glyph(p, kind, (0, -0.37, 1.2), 0.56)
    for k in range(strokes): box(p, ((k - (strokes - 1) / 2) * 0.12, -0.368, 0.74), (0.045, 0.025, 0.17), "char")
    lump(p, (-0.2, -0.3, 0.1), (0.4, 0.2, 0.14), "moss", seed + 3, 0.3); lump(p, (0.3, -0.05, 1.86), (0.25, 0.2, 0.08), "moss_light", seed + 4, 0.3)
    for k in range(4): blade(p, (-0.5 + k * 0.33, -0.45 - (k % 2) * 0.08, 0), 0.4, 0.05, 0.1, k * 1.3, "fern")
    return finish(p)

@piece("tasks", (63, 220, 0))
def FK_MarkStone_Wolf(): return _mark_stone("wolf", 1, 711)
@piece("tasks", (66, 220, 0))
def FK_MarkStone_Moon(): return _mark_stone("moon", 2, 721)
@piece("tasks", (69, 220, 0))
def FK_MarkStone_Raven(): return _mark_stone("raven", 3, 731)
@piece("tasks", (72, 220, 0))
def FK_MarkStone_Eye(): return _mark_stone("eye", 4, 741)


# ================================================================ build, render, export

# ================================================================ the eel-catcher's house (2026-11-14): the user can go
# in at no stars; a door that keeps him out otherwise, and the rain-water butt by her hearth

EEL_W, EEL_D = 10.0, 8.0   # her house inside (the huts are 5 x 4: "two people with furniture won't fit": the user, 2026-11-14)

@piece("eel", (14, 240, 0))
def FK_EelHouse():
    """the eel-catcher's house: a log house, inside 10 x 8 m, walls 2.4 m, the door gap (1.1 m) in the -Y wall, a
    thatched roof and a stone chimney at the back; a rack of eels drying under the eaves and two eel pots by the door"""
    p = P("FK_EelHouse"); W, D, H = EEL_W, EEL_D, 2.4
    box(p, (0, 0, 0.05), (W, D, 0.1), "plank")
    def logs(c, along_x, length):
        for i in range(8):
            z = 0.15 + i * 0.3
            if along_x: cyl(p, (c[0] - length / 2, c[1], z), (c[0] + length / 2, c[1], z), 0.15, "log" if i % 2 else "log_dark", 6)
            else: cyl(p, (c[0], c[1] - length / 2, z), (c[0], c[1] + length / 2, z), 0.15, "log" if i % 2 else "log_dark", 6)
    logs((0, D / 2), True, W + 0.5)
    logs((-W / 2, 0), False, D + 0.5); logs((W / 2, 0), False, D + 0.5)
    gap = 1.1; side = (W + 0.5 - gap) / 2
    logs((-(gap / 2 + side / 2), -D / 2), True, side); logs(((gap / 2 + side / 2), -D / 2), True, side)
    box(p, (0, -D / 2, 2.15), (gap + 0.3, 0.3, 0.3), "beam")               # the lintel
    for s_ in (-1, 1): box(p, (s_ * (gap / 2 + 0.08), -D / 2, 1.05), (0.14, 0.34, 2.0), "beam")   # the door posts
    rise = 2.8; half = W / 2 + 0.2; ang = math.atan2(rise, half)
    for y in (-D / 2, D / 2):
        v = [p.bm.verts.new(Vector((-half, y, H + 0.05))), p.bm.verts.new(Vector((half, y, H + 0.05))), p.bm.verts.new(Vector((0, y, H + rise)))]
        p.bm.faces.new(v); _tag(p, v, "plank_old")
    for s_ in (-1, 1):
        box(p, (s_ * (half / 2 + 0.12), 0, H + rise / 2 + 0.02), (math.hypot(half, rise) + 0.6, D + 1.0, 0.2), "thatch", (0, s_ * ang, 0))
    box(p, (0, 0, H + rise + 0.08), (0.36, D + 1.0, 0.22), "thatch")
    cyl(p, (-W / 2 + 1.3, D / 2 - 0.9, H), (-W / 2 + 1.3, D / 2 - 0.9, H + rise + 0.9), 0.32, "stone_dark", 6)   # the chimney, over her hearth
    # under the eaves by the door: a pole of eels drying, and two eel pots
    cyl(p, (1.0, -D / 2 - 0.35, 1.95), (3.2, -D / 2 - 0.35, 1.95), 0.03, "beam", 5)
    for x in (1.0, 3.2): cyl(p, (x, -D / 2 - 0.35, 1.95), (x, -D / 2 - 0.12, 2.2), 0.025, "beam", 5)
    rnd = random.Random(911)
    for i in range(7):
        x = 1.2 + i * 0.3; L = 0.55 + rnd.uniform(0, 0.3)
        cyl(p, (x, -D / 2 - 0.35, 1.93), (x + rnd.uniform(-0.04, 0.04), -D / 2 - 0.35, 1.93 - L), 0.028, "log_dark" if i % 2 else "log_grey", 5, 0.01)
    for k, x in enumerate((-1.5, -2.2)):
        cyl(p, (x, -D / 2 - 0.55, 0.0), (x, -D / 2 - 0.55, 0.62 - k * 0.1), 0.2, "straw", 8, 0.11)
        _ring(p, (x, -D / 2 - 0.55, 0.2), 0.19, 0.014, "rope", 8, 'Z'); _ring(p, (x, -D / 2 - 0.55, 0.42 - k * 0.06), 0.15, 0.014, "rope", 8, 'Z')
    return finish(p)

@piece("eel", (8, 240, 0))
def FK_DoorLantern():
    """the lantern by her door (the user, 2026-11-14: "a lamp or a torch by the entrance door, lit only by night"): an
    iron bracket spiked into the wall logs (origin at the wall, the arm out along -Y), and a horn lantern hanging from
    its hook: an iron cap and base, four corner bars, four amber horn panes, a tallow stub inside"""
    p = P("FK_DoorLantern")
    box(p, (0, -0.012, 0.0), (0.07, 0.024, 0.22), "iron")                                   # the wall plate
    cyl(p, (0, 0, 0.07), (0, -0.4, 0.07), 0.014, "iron", 6)                                  # the arm
    cyl(p, (0, -0.02, -0.09), (0, -0.27, 0.06), 0.011, "iron", 6)                            # its brace
    cyl(p, (0, -0.4, 0.07), (0, -0.43, 0.1), 0.012, "iron", 6)                               # the curled end
    cx, cy, top = 0.0, -0.36, -0.03                                                          # the lantern hangs here
    cyl(p, (cx, cy, 0.07), (cx, cy, top - 0.01), 0.008, "iron", 5)                           # the link it hangs by
    cyl(p, (cx, cy, top - 0.06), (cx, cy, top), 0.105, "iron", 4, 0.03)                      # the cap (a four-sided hood)
    box(p, (cx, cy, top - 0.068), (0.19, 0.19, 0.016), "iron")
    h = 0.24; w = 0.075
    for sx in (-1, 1):
        for sy in (-1, 1): box(p, (cx + sx * w, cy + sy * w, top - 0.075 - h / 2), (0.014, 0.014, h), "iron")
    for (dx, dy, sz) in ((0, w, (2 * w, 0.006, h)), (0, -w, (2 * w, 0.006, h)), (w, 0, (0.006, 2 * w, h)), (-w, 0, (0.006, 2 * w, h))):
        box(p, (cx + dx, cy + dy, top - 0.075 - h / 2), sz, "honey")                         # the horn panes
    box(p, (cx, cy, top - 0.075 - h - 0.01), (0.19, 0.19, 0.02), "iron")                     # the base
    cyl(p, (cx, cy, top - 0.075 - h), (cx, cy, top - 0.075 - h + 0.07), 0.022, "paper", 6)   # the tallow stub
    return finish(p)

@piece("eel", (0, 240, 0))
def FK_HutDoor():
    """her door: five upright boards on two ledges and a brace, strap hinges on its left edge (the origin: it swings
    there), an iron ring to pull it by. 1.06 m wide, 1.95 m high, its face to -Y (outside)"""
    p = P("FK_HutDoor"); W, H = 1.06, 1.95; bw = (W - 0.04) / 5
    for i in range(5):
        x = 0.03 + (i + 0.5) * bw
        box(p, (x, 0, H / 2 + 0.02 - (0.012 if i % 2 else 0.0)), (bw - 0.012, 0.045, H - (0.03 if i % 2 else 0.0)), "plank" if i % 2 else "plank_old")
    for z in (0.35, 1.6): box(p, (W / 2 + 0.01, -0.04, z), (W - 0.1, 0.035, 0.13), "beam")                 # the ledges
    run, rise = W - 0.22, 1.25 - 0.14
    box(p, (W / 2 + 0.01, -0.04, 0.975), (math.hypot(run, rise), 0.03, 0.11), "beam", (0, -math.atan2(rise, run), 0))   # the brace
    for z in (0.35, 1.6):                                                                                  # strap hinges
        box(p, (0.24, -0.066, z), (0.5, 0.012, 0.05), "iron"); cyl(p, (0.0, -0.05, z - 0.08), (0.0, -0.05, z + 0.08), 0.03, "iron", 6)
        for x in (0.1, 0.28, 0.44): cyl(p, (x, -0.066, z), (x, -0.082, z), 0.014, "iron", 5)               # nail heads
    _ring(p, (W - 0.14, -0.08, 1.0), 0.06, 0.012, "iron", 10, 'Y')                                         # the pull ring
    box(p, (W - 0.14, -0.064, 1.075), (0.05, 0.022, 0.05), "iron")
    box(p, (W - 0.16, 0.04, 1.18), (0.34, 0.035, 0.075), "beam")                                           # the bar inside
    box(p, (W - 0.3, 0.04, 1.18), (0.05, 0.05, 0.14), "iron")
    return finish(p)

@piece("eel", (3, 240, 0))
def FK_WaterButt():
    """her rain-water butt: a tall stave barrel on two bearers, three iron hoops, its lid pushed half off, dark water to
    the brim, a dipper hooked over the rim, a wooden tap low on its front (-Y), and a pail beside it"""
    p = P("FK_WaterButt"); R, H, n, z0 = 0.42, 1.15, 12, 0.12
    for y in (-0.2, 0.2): box(p, (0, y, 0.06), (0.95, 0.12, 0.12), "beam")
    for i in range(n):
        a = 2 * math.pi * i / n; key = "plank" if i % 2 else "plank_old"
        for (za, zb, ra, rb) in ((z0, z0 + H / 2, R * 0.9, R), (z0 + H / 2, z0 + H, R, R * 0.9)):
            rm = (ra + rb) / 2
            box(p, (math.cos(a) * rm, math.sin(a) * rm, (za + zb) / 2), (0.045, 2 * rm * math.tan(math.pi / n) + 0.014, (zb - za) + 0.012), key,
                (0, math.atan2(rb - ra, zb - za), a))
    cyl(p, (0, 0, z0 + 0.02), (0, 0, z0 + H - 0.08), R * 0.84, "char", n)                                   # the dark inside
    disc(p, (0, 0, z0 + H - 0.075), R * 0.82, R * 0.82, "water", 901, n, 0.0, 0.01)
    for z, r in ((z0 + 0.13, R * 0.93), (z0 + H / 2, R + 0.012), (z0 + H - 0.13, R * 0.93)):
        _ring(p, (0, 0, z), r + 0.028, 0.017, "iron", n, 'Z')
    # the lid, pushed half off and leaning on the rim
    for k, x in enumerate((-0.27, -0.09, 0.09, 0.27)):
        box(p, (0.3 + x * 0.92, 0.14, z0 + H + 0.05 + (x + 0.27) * 0.16), (0.17, 0.74 - abs(x) * 0.7, 0.035), "plank_old" if k % 2 else "plank", (0, -0.17, 0.25))
    box(p, (0.3, 0.14, z0 + H + 0.115), (0.62, 0.09, 0.04), "beam", (0, -0.17, 0.25))
    # the dipper, hooked over the rim
    cyl(p, (-0.3, -0.27, z0 + H + 0.06), (-0.42, -0.36, z0 + H - 0.36), 0.016, "beam", 5)
    cyl(p, (-0.42, -0.36, z0 + H - 0.48), (-0.42, -0.36, z0 + H - 0.36), 0.075, "plank", 8, 0.085)
    cyl(p, (-0.27, -0.25, z0 + H + 0.06), (-0.33, -0.3, z0 + H + 0.075), 0.02, "beam", 5)
    # the tap
    cyl(p, (0, -R * 0.9, z0 + 0.2), (0, -R - 0.15, z0 + 0.2), 0.032, "beam", 6)
    box(p, (0, -R - 0.09, z0 + 0.275), (0.035, 0.035, 0.12), "beam"); box(p, (0, -R - 0.09, z0 + 0.33), (0.14, 0.035, 0.03), "beam")
    # the pail
    cyl(p, (0.68, -0.22, 0.0), (0.68, -0.22, 0.3), 0.15, "plank_old", 9, 0.19)
    cyl(p, (0.68, -0.22, 0.02), (0.68, -0.22, 0.28), 0.13, "char", 9, 0.165)
    _ring(p, (0.68, -0.22, 0.09), 0.17, 0.012, "iron", 9, 'Z'); _ring(p, (0.68, -0.22, 0.24), 0.19, 0.012, "iron", 9, 'Z')
    _rope(p, (0.5, -0.22, 0.3), (0.86, -0.22, 0.3), 0.012, "rope", -0.18, 4)
    return finish(p)

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

def build(names=None):
    for n in (names or PIECES):
        ob = PIECES[n][1](); ob.location = HOME[n]
    return {n: len(bpy.data.objects[n].data.polygons) for n in (names or PIECES)}

def setup_render():
    sc = bpy.context.scene
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.58, 0.62, 1)
    sun = bpy.data.objects.get("PrevSun")
    if sun is None: sun = bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 3.2
    try: sc.view_settings.view_transform = 'AgX'
    except Exception: pass

def _shoot(tag, cam_loc, cam_tgt, res=(1600, 1000), lens=30):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = res
    cam = bpy.data.objects.get("PrevCam")
    if cam is None: cam = bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam")); sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.lens = lens; cam.data.clip_end = 500
    cam.location = cam_loc; cam.rotation_euler = (Vector(cam_tgt) - Vector(cam_loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, "forestkit_" + tag + ".png")
    bpy.ops.render.render(write_still=True)

def render_cards(group, cols=5, w=420, h=340):
    """each piece of a group alone, framed on its bounds, its name under it; then one sheet (forestkit_<group>.png)"""
    import numpy as np
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = w, h
    cam = bpy.data.objects.get("PrevCam")
    if cam is None: cam = bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam")); sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.lens = 50; cam.data.clip_end = 500
    lab = bpy.data.objects.get("CardLabel")
    if lab is None:
        cu = bpy.data.curves.new("CardLabel", 'FONT'); lab = bpy.data.objects.new("CardLabel", cu); sc.collection.objects.link(lab)
        wm = bpy.data.materials.new("CardLabelMat"); wm.use_nodes = True
        bb = wm.node_tree.nodes["Principled BSDF"]; bb.inputs["Emission Color"].default_value = (1, 1, 1, 1); bb.inputs["Emission Strength"].default_value = 1.0
        bb.inputs["Base Color"].default_value = (1, 1, 1, 1); cu.materials.append(wm)
    lab.hide_render = False; lab.parent = cam; lab.location = (-0.33, -0.235, -1.0); lab.rotation_euler = (0, 0, 0); lab.data.size = 0.042
    names = [n for n in PIECES if PIECES[n][0] == group]
    files = []
    for n in names:
        for o in bpy.data.objects:
            if o.type == 'MESH': o.hide_render = o.name != n
        ob = bpy.data.objects[n]
        cs = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        c = (mn + mx) / 2; r = max((mx - mn).length / 2, 0.08)
        d = Vector((0.55, -0.85, 0.5)).normalized()
        cam.location = c + d * (r * 3.0); cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        lab.data.body = n.replace("FK_", "")
        sc.render.filepath = os.path.join(PREV, "fk_card_" + n + ".png")
        bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
    rows = (len(files) + cols - 1) // cols
    big = np.zeros((rows * h, cols * w, 4), dtype=np.float32); big[..., :3] = 0.18; big[..., 3] = 1
    for k, f in enumerate(files):
        img = bpy.data.images.load(f, check_existing=False)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4); bpy.data.images.remove(img)
        r_, c_ = divmod(k, cols); y0 = (rows - 1 - r_) * h
        big[y0:y0 + h, c_ * w:(c_ + 1) * w] = px
        os.remove(f)
    out = bpy.data.images.new("FKSheet", cols * w, rows * h); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "forestkit_" + group + ".png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    lab.hide_render = True

def _ground(at, size, key, name):
    p = P(name); disc(p, (0, 0, 0), size, size, key, 900, 24, 0.05, 0.0)
    ob = finish(p); ob.location = at; return ob

def render_scenes():
    """two dressed glades, as the game's camera sees them: the road with its bridge, post and poster; a hut in the pines"""
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    made = []
    def put(name, loc, rz=0.0, s=1.0):
        o = bpy.data.objects[name].copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(loc); o.rotation_euler = (0, 0, rz); o.scale = (s, s, s); o.hide_render = False; made.append(o); return o
    # the road glade
    g = _ground((0, -200, 0), 26, "grass", "GroundRoad"); g.hide_render = False; made.append(g)
    rd = P("RoadStrip"); box(rd, (0, 0, 0.012), (40, 5, 0.02), "mud"); r = finish(rd); r.location = (0, -200, 0); r.hide_render = False; made.append(r)
    rv = P("RiverStrip"); box(rv, (0, 0, 0.01), (7, 40, 0.02), "water"); rv_ = finish(rv); rv_.location = (-9, -200, 0.004); rv_.hide_render = False; made.append(rv_)
    put("FK_Bridge", (-9, -200, -0.35), math.radians(90))
    put("FK_GuardPost", (5, -194.5, 0), 0.0); put("FK_Poster", (2, -197, 0), 0.2); put("FK_Signpost", (11, -197.5, 0), 0.4)
    put("FK_Fence", (6, -203.2, 0)); put("FK_Fence", (9.1, -203.2, 0))
    for k, (n, x, y, rz) in enumerate((("FK_Oak", 14, -190, 0), ("FK_OakB", -16, -190, 1), ("FK_Birch", 18, -206, 2), ("FK_Oak", -3, -186, 3),
                                        ("FK_Bush", 9, -192, 0), ("FK_BushThick", 15, -210, 0.5), ("FK_TallGrass", 3, -207, 0), ("FK_TallGrass", 4.5, -208, 1),
                                        ("FK_Fern", -4, -192, 0), ("FK_Flowers", 1, -192, 0), ("FK_Rock", 13, -199, 0.4), ("FK_Stones", -5, -205, 0),
                                        ("FK_OverturnedCart", 17, -213, 2.6), ("FK_Stump", -2, -210, 0))):
        put(n, (x, y, 0), rz)
    for o in made: o.hide_render = False
    _shoot("scene_road", (24, -230, 22), (2, -198, 0))
    for o in made: o.hide_render = True
    made.clear()
    # the pines with a hut, a camp and the old wood's giant
    g = _ground((0, -300, 0), 26, "moss", "GroundPines"); made.append(g)
    put("FK_Hut", (0, -300, 0), 0.3); put("FK_HutBed", (-1.4, -299.6, 0.1), 0.3); put("FK_HutTable", (1.0, -300.6, 0.1), 0.3); put("FK_Hearth", (1.4, -298.8, 0.1), 0.3)
    put("FK_CampRing", (6, -306, 0)); put("FK_LogPile", (-6, -306, 0), 0.4); put("FK_Chopblock", (-4, -304, 0)); put("FK_Tent", (8.5, -309, 0), 2.6)
    for (n, x, y, rz) in (("FK_Pine", -10, -292, 0), ("FK_Pine", 10, -290, 1), ("FK_PineYoung", 12, -300, 0), ("FK_PineYoung", -12, -302, 2),
                          ("FK_AncientTree", -16, -280, 0.5), ("FK_DeadTree", 16, -312, 0), ("FK_HollowLog", -9, -313, 0.6), ("FK_HollowRock", 3, -316, 0.2),
                          ("FK_Mushrooms", -7, -297, 0), ("FK_Reeds", 13, -315, 0), ("FK_Cattails", 14.5, -316, 0), ("FK_MarshPool", 16, -318, 0),
                          ("FK_Lilypads", 16, -318, 0), ("FK_Boardwalk", 10, -318, 1.57), ("FK_FallenLog", -2, -292, 0.3), ("FK_Boulder", 9, -296, 0)):
        put(n, (x, y, 0), rz)
    for o in made: o.hide_render = False
    _shoot("scene_pines", (24, -336, 24), (0, -302, 0))
    for o in made: o.hide_render = True

def render_all(only=None):
    setup_render()
    groups = ("trees", "under", "rocks", "hiding", "road", "marsh", "camp", "hut", "door", "tasks", "eel")
    for g in (only or groups): render_cards(g)
    if only: return
    render_scenes()

def export_all(names=None):
    os.makedirs(OUT, exist_ok=True)
    for n in (names or PIECES):
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    import json
    if "build" in args:
        clear(); faces = build(); bpy.ops.wm.save_as_mainfile(filepath=BLEND)
        print("FORESTKIT faces", json.dumps(faces))
    only = [x[6:] for x in args if x.startswith("group=")]      # e.g. group=tasks: just that group's sheet / export
    if "render" in args: render_all(only or None)
    if "export" in args: export_all([n for n in PIECES if PIECES[n][0] in only] if only else None)
