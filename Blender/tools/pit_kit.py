# Chapter VI, the Pit kit (2026-10-28, build plan step G): every piece the runtime floors are dressed from, built to the
# sizes PitRoom / PitPlatform use (Unity: floor surface y = 0, the room 22.8 x 22.8 m since 2026-11-06 (was 14), the hole
# 4.4 x 6 m, a floor 5.5 m).
# Blender: X right, Y back (the front faces -Y = Unity +Z), Z up; each piece's origin is where the game puts it.
#   structure  PK_Floor (flagstones round the hole, the worn rim), PK_FloorSolid (the Bottom), PK_Wall (one side, inner
#              face at y = 0), PK_Platform (the slab, six sector stones, an iron band, four eye bolts), PK_Chain (6 m,
#              tiled up the shaft), PK_Sconce, PK_LampDying, PK_Candles
#   everywhere straw and rag beds, a blanket heap, a bucket, a bowl and spoon, a broken jug, bones, a skull, a bone pile,
#              shackles, a ring in the wall, a crate, a chest, boxes, a puddle, moss, mushrooms
#   zones      Ledge: game board, pebble altar, rag doll. Drip: lime drips, a line of wet rags. Rot: a rotting heap, a rat
#              hole, a rat nest, a junk barricade. Hungry: stakes, blood, drag marks, a body under a sheet. The Bottom: a
#              black pool, the great chain's end, resting stones, glowing fungus, the dead's belongings, Nyx's nest
#   floor 0    oven, kitchen table, guard table, the chain machine, the drain grate, sacks, barrels, hanging meat, a shelf
#              of pots, the keys board
#   dishes     stew, bread, meat, fruit, a water jug, green and red vials, a scroll; the shiv, the bone club, the chain
# Run headless: blender -b --factory-startup --python pit_kit.py -- build render   (then, after approval: -- export)
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix, Euler

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\PitKit"
PREV = ROOT + r"\Blender\previews"
BLEND = ROOT + r"\Blender\PitKit.blend"

# ---------------------------------------------------------------- materials

SPEC = {
    "stone": ((0.34, 0.32, 0.3), 0.9), "stone_dark": ((0.21, 0.2, 0.19), 0.9), "mortar": ((0.12, 0.115, 0.11), 0.95),
    "flag": ((0.3, 0.29, 0.27), 0.85), "rim": ((0.11, 0.105, 0.1), 0.45), "iron": ((0.16, 0.15, 0.15), 0.5, 0.6),
    "rust": ((0.3, 0.2, 0.14), 0.7, 0.3), "wood": ((0.42, 0.3, 0.18), 0.8), "wood_dark": ((0.27, 0.18, 0.1), 0.8),
    "wood_old": ((0.33, 0.29, 0.23), 0.9), "straw": ((0.7, 0.58, 0.3), 0.95), "rag": ((0.4, 0.35, 0.27), 0.95),
    "rag_grey": ((0.33, 0.33, 0.31), 0.95), "blanket": ((0.3, 0.22, 0.15), 0.95), "bone": ((0.8, 0.75, 0.62), 0.8),
    "clay": ((0.55, 0.33, 0.2), 0.85), "wax": ((0.86, 0.8, 0.64), 0.6), "water": ((0.015, 0.02, 0.03), 0.05),
    "moss": ((0.12, 0.19, 0.07), 0.95), "mush_stem": ((0.78, 0.72, 0.6), 0.8), "mush_cap": ((0.48, 0.33, 0.2), 0.8),
    "lime": ((0.78, 0.78, 0.72), 0.4), "slime": ((0.3, 0.42, 0.14), 0.25), "rot": ((0.24, 0.21, 0.11), 0.9),
    "blood": ((0.28, 0.04, 0.03), 0.6), "sheet": ((0.58, 0.56, 0.5), 0.95), "brick": ((0.5, 0.25, 0.17), 0.9),
    "paper": ((0.85, 0.8, 0.65), 0.9), "stew": ((0.45, 0.28, 0.14), 0.4), "bread": ((0.72, 0.5, 0.25), 0.85),
    "meat": ((0.55, 0.2, 0.17), 0.6), "fat": ((0.85, 0.75, 0.62), 0.6), "apple": ((0.62, 0.55, 0.18), 0.6),
    "glass_green": ((0.3, 0.7, 0.28), 0.15), "glass_red": ((0.78, 0.15, 0.13), 0.15), "cork": ((0.55, 0.4, 0.25), 0.9),
    "glass_gold": ((0.95, 0.75, 0.25), 0.12, 0.0, (1.0, 0.8, 0.3), 0.6), "moss_bitter": ((0.2, 0.24, 0.08), 0.95), "moss_tip": ((0.72, 0.68, 0.38), 0.85),
    "chalk": ((0.85, 0.85, 0.8), 0.95), "pebble": ((0.5, 0.49, 0.46), 0.8), "rope": ((0.55, 0.45, 0.3), 0.9),
    "mud": ((0.27, 0.21, 0.15), 0.95), "grass_dry": ((0.32, 0.34, 0.17), 0.95), "slate": ((0.19, 0.2, 0.22), 0.8), "bark": ((0.23, 0.19, 0.15), 0.95),
    "sack": ((0.62, 0.53, 0.37), 0.95), "card": ((0.88, 0.85, 0.78), 0.8), "card_red": ((0.6, 0.12, 0.1), 0.8),
    "leather": ((0.32, 0.22, 0.14), 0.75), "brass": ((0.7, 0.55, 0.25), 0.35, 0.8), "onion": ((0.75, 0.6, 0.4), 0.6),
    "cheese": ((0.92, 0.76, 0.36), 0.6), "cheese_rind": ((0.72, 0.48, 0.2), 0.7), "fish_skin": ((0.6, 0.6, 0.56), 0.45),
    "salt": ((0.9, 0.9, 0.86), 0.9), "porridge": ((0.8, 0.72, 0.56), 0.55),
    "glass_shard": ((0.62, 0.74, 0.7), 0.08, 0.1), "stone_head": ((0.4, 0.38, 0.35), 0.85),
    "flood": ((0.13, 0.17, 0.15), 0.07), "scratch": ((0.62, 0.6, 0.55), 0.95),
    "flame": ((1.0, 0.6, 0.2), 0.5, 0.0, (1.0, 0.55, 0.18), 6.0), "ember": ((0.9, 0.3, 0.08), 0.6, 0.0, (1.0, 0.35, 0.08), 4.0),
    "glow_fungus": ((0.35, 0.8, 0.65), 0.5, 0.0, (0.25, 0.85, 0.65), 1.6), "soot": ((0.06, 0.055, 0.05), 0.95),
}
MATS = {}
def M(key):
    if key in MATS: return MATS[key]
    s = SPEC[key]; name = "PK_" + key.title().replace("_", "")
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(s[0]) + (1,); b.inputs["Roughness"].default_value = s[1]
    b.inputs["Metallic"].default_value = s[2] if len(s) > 2 else 0.0
    if len(s) > 3: b.inputs["Emission Color"].default_value = tuple(s[3]) + (1,); b.inputs["Emission Strength"].default_value = s[4]
    m.diffuse_color = tuple(s[0]) + (1,)
    MATS[key] = m
    return m

# ---------------------------------------------------------------- building helpers

class P:
    """one piece: a bmesh and the materials it asked for (index by key)"""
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

def cyl(p, a, b, r, key, n=10, r2=None):
    a, b = Vector(a), Vector(b); d = b - a
    vs = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=d.length)["verts"]
    bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=(a + b) / 2, verts=vs); _tag(p, vs, key)
    return vs

def lump(p, c, r, key, seed, rough=0.25, sub=2, rot=(0, 0, 0)):
    rnd = random.Random(seed)
    vs = bmesh.ops.create_icosphere(p.bm, subdivisions=sub, radius=1.0)["verts"]
    for v in vs:
        k = 1 + rnd.uniform(-rough, rough)
        v.co = Vector((v.co.x * r[0] * k, v.co.y * r[1] * k, v.co.z * r[2] * k))
    if any(rot): bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=Euler(rot).to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=Vector(c), verts=vs); _tag(p, vs, key)
    return vs

def torus(p, c, R, r, key, n=10, m=5, rot=(0, 0, 0), sz=1.0):
    """a ring round the Z axis (stretched along Z by sz before rotating)"""
    rows = []
    for i in range(n):
        a = 2 * math.pi * i / n; row = []
        for j in range(m):
            b = 2 * math.pi * j / m
            q = Vector(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b)))
            row.append(p.bm.verts.new(q))
        rows.append(row)
    vs = [v for row in rows for v in row]
    for i in range(n):
        for j in range(m):
            p.bm.faces.new((rows[i][j], rows[(i + 1) % n][j], rows[(i + 1) % n][(j + 1) % m], rows[i][(j + 1) % m]))
    if sz != 1.0: bmesh.ops.scale(p.bm, vec=Vector((1, sz, 1)), verts=vs)
    if any(rot): bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=Euler(rot).to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(p.bm, vec=Vector(c), verts=vs); _tag(p, vs, key)
    return vs

def disc(p, c, rx, ry, key, seed, n=16, rough=0.18, h=0.006):
    """a flat irregular patch lying on the floor (puddle, stain, moss)"""
    rnd = random.Random(seed); c = Vector(c)
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n; k = 1 + rnd.uniform(-rough, rough)
        ring.append(p.bm.verts.new(c + Vector((math.cos(a) * rx * k, math.sin(a) * ry * k, h))))
    mid = p.bm.verts.new(c + Vector((0, 0, h)))
    for i in range(n): p.bm.faces.new((mid, ring[i], ring[(i + 1) % n]))
    _tag(p, ring + [mid], key)
    return ring

def link_chain(p, a, b, key, size=0.07, wire=0.017, n=6, m=4):
    """chain links from a to b, alternating 90 degrees"""
    a, b = Vector(a), Vector(b); d = b - a; L = d.length; step = size * 2.1
    q = d.normalized().to_track_quat('Z', 'Y')
    k = 0; t = 0.0
    while t <= L:
        c = a + d.normalized() * t
        vs = torus(p, (0, 0, 0), size, wire, key, n, m, rot=(math.radians(90), 0, math.radians(90 if k % 2 else 0)), sz=1.0)
        bmesh.ops.scale(p.bm, vec=Vector((1, 1, 1.45)), verts=vs)
        bmesh.ops.rotate(p.bm, cent=Vector((0, 0, 0)), matrix=q.to_matrix().to_4x4(), verts=vs)
        bmesh.ops.translate(p.bm, vec=c, verts=vs)
        k += 1; t += step

def _flame(p, base, hgt):
    """a small teardrop of flame standing on base"""
    base = Vector(base)
    lump(p, base + Vector((0, 0, hgt * 0.35)), (hgt * 0.3, hgt * 0.3, hgt * 0.35), "flame", 1, 0.0, 1)
    cyl(p, base + Vector((0, 0, hgt * 0.55)), base + Vector((0, 0, hgt)), hgt * 0.22, "flame", 6, 0.0)

PIECES = {}
HOME = {}
def piece(group, at):
    def deco(fn):
        PIECES[fn.__name__] = (group, fn); HOME[fn.__name__] = Vector(at); return fn
    return deco

def finish(p, bevel=0.0):
    old = bpy.data.objects.get(p.name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(p.name + "_Mesh")
    bmesh.ops.recalc_face_normals(p.bm, faces=p.bm.faces[:])
    p.bm.to_mesh(me); p.bm.free()
    for k in p.keys: me.materials.append(M(k))
    for f in me.polygons: f.use_smooth = False
    ob = bpy.data.objects.new(p.name, me); bpy.context.scene.collection.objects.link(ob)
    if bevel:
        md = ob.modifiers.new("Bevel", 'BEVEL'); md.width = bevel; md.segments = 1; md.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.object.modifier_apply(modifier="Bevel")
    return ob

# room sizes (PitRoom)
# 2026-11-06, the user: the walls twice as far from the hole (RH 7 -> 11.4; the gap 4.8 / 4 m -> 9.2 / 8.4 m)
RH, HX, HZ, SLAB, WT, FH = 11.4, 2.2, 3.0, 0.5, 0.6, 5.5

def _lines(inner, step):
    """grid lines: the given ones round the hole, then every `step` out to the walls (a last sliver joins its neighbour)"""
    out = list(inner); x = inner[-1]
    while RH - x > step * 1.5: x = round(x + step, 3); out.append(x)
    out.append(RH)
    return sorted(set([-v for v in out] + out))

# ================================================================ structure

def _flags(p, seed, hole):
    """flagstones on a grid that meets the hole's edges, each a little tilted and sunk differently"""
    rnd = random.Random(seed)
    xs = _lines([0, 1.1, 2.2], 1.2)          # meets the hole's sides at +-2.2
    ys = [y for y in _lines([0.6, 1.8, 3.0], 1.0)]   # and its ends at +-3
    for i in range(len(xs) - 1):
        for j in range(len(ys) - 1):
            cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
            if hole and abs(cx) < HX and abs(cy) < HZ: continue
            w, d = xs[i + 1] - xs[i] - 0.05, ys[j + 1] - ys[j] - 0.05
            top = -rnd.uniform(0.0, 0.025)
            box(p, (cx + rnd.uniform(-0.02, 0.02), cy + rnd.uniform(-0.02, 0.02), top - 0.05), (w, d, 0.1),
                "flag" if rnd.random() > 0.2 else "stone_dark", rot=(rnd.uniform(-0.01, 0.01), rnd.uniform(-0.01, 0.01), rnd.uniform(-0.02, 0.02)))
    # the bed under them
    if hole:
        sw, ed = RH - HX, RH - HZ
        box(p, (-(HX + sw / 2), 0, -0.3), (sw, RH * 2, 0.42), "stone_dark"); box(p, (HX + sw / 2, 0, -0.3), (sw, RH * 2, 0.42), "stone_dark")
        box(p, (0, -(HZ + ed / 2), -0.3), (HX * 2, ed, 0.42), "stone_dark"); box(p, (0, HZ + ed / 2, -0.3), (HX * 2, ed, 0.42), "stone_dark")
    else:
        box(p, (0, 0, -0.3), (RH * 2, RH * 2, 0.42), "stone_dark")

@piece("structure", (0, 0, 0))
def PK_Floor():
    p = P("PK_Floor"); _flags(p, 11, True)
    # the hole's rim, worn smooth by hands and the platform's passing; scuffs round it
    lw, lh = 0.18, 0.12
    box(p, (-HX - lw / 2, 0, lh / 2), (lw, HZ * 2 + lw * 2, lh), "rim"); box(p, (HX + lw / 2, 0, lh / 2), (lw, HZ * 2 + lw * 2, lh), "rim")
    box(p, (0, -HZ - lw / 2, lh / 2), (HX * 2, lw, lh), "rim"); box(p, (0, HZ + lw / 2, lh / 2), (HX * 2, lw, lh), "rim")
    rnd = random.Random(4)
    for k in range(10):
        side = rnd.choice((-1, 1)); along = rnd.uniform(-2.6, 2.6)
        box(p, (side * (HX + 0.35 + rnd.uniform(0, 0.4)), along, 0.004), (rnd.uniform(0.15, 0.45), 0.02, 0.004), "rim", rot=(0, 0, rnd.uniform(-0.6, 0.6)))
    return finish(p, 0.03)

@piece("structure", (16, 0, 0))
def PK_FloorSolid():
    p = P("PK_FloorSolid"); _flags(p, 12, False)
    return finish(p, 0.03)

@piece("structure", (0, 9, 0))
def PK_Wall():
    """one side wall, RH * 2 + WT * 2 wide (it covers the corners), from the slab's underside to the next floor's: courses of
    rough blocks, some cracked or pushed out, on a dark mortar bed; the inner face at y = 0"""
    p = P("PK_Wall"); rnd = random.Random(21)
    W = RH * 2 + WT * 2; z0 = -SLAB; course = 0.5
    box(p, (0, WT / 2 + 0.03, z0 + FH / 2), (W, WT - 0.06, FH), "mortar")
    row = 0; z = z0
    while z < z0 + FH - 0.01:
        h = min(rnd.uniform(0.36, 0.62), z0 + FH - z); x = -W / 2 - rnd.uniform(0.0, 0.6)
        while x < W / 2:
            w = rnd.uniform(0.45, 1.35); x1 = min(x + w, W / 2); x0 = max(x, -W / 2)
            if x1 - x0 > 0.12 and rnd.random() > 0.02:
                out = rnd.uniform(0.0, 0.06) + (0.07 if rnd.random() < 0.05 else 0.0)
                key = "stone_dark" if rnd.random() < 0.22 else "stone"
                hh = h - rnd.uniform(0.03, 0.07); ww = x1 - x0 - rnd.uniform(0.03, 0.07)
                box(p, ((x0 + x1) / 2 + rnd.uniform(-0.015, 0.015), 0.15 - out, z + h / 2 + rnd.uniform(-0.015, 0.015)), (ww, 0.3, hh), key,
                    rot=(rnd.uniform(-0.03, 0.03), rnd.uniform(-0.025, 0.025), rnd.uniform(-0.02, 0.02)))
            x += w
        z += h; row += 1
    return finish(p, 0.02)

@piece("structure", (8, -10, 0))
def PK_Platform():
    """the slab the food comes down on: 4.2 x 5.8 m, 0.6 thick, its top (z = 0) six sector stones with grooves between,
    an iron band round the top edge, an eye bolt at each corner for the chains"""
    p = P("PK_Platform"); X, Y, T = HX * 2 - 0.2, HZ * 2 - 0.2, 0.6
    box(p, (0, 0, -T / 2 - 0.04), (X, Y, T - 0.08), "stone_dark")
    for i in range(6):
        cx = (-1 if i % 2 == 0 else 1) * X / 4; cy = ((i // 2) - 1) * Y / 3
        box(p, (cx, cy, -0.05), (X / 2 - 0.07, Y / 3 - 0.07, 0.1), "flag")
    t = 0.05
    for sx in (-1, 1): box(p, (sx * (X / 2 + t / 2), 0, -0.1), (t, Y + t * 2, 0.16), "iron")
    for sy in (-1, 1): box(p, (0, sy * (Y / 2 + t / 2), -0.1), (X, t, 0.16), "iron")
    for sx in (-1, 1):
        for sy in (-1, 1):
            c = Vector((sx * (X / 2 - 0.15), sy * (Y / 2 - 0.15), 0))
            box(p, c + Vector((0, 0, 0.02)), (0.22, 0.22, 0.04), "iron")
            torus(p, c + Vector((0, 0, 0.12)), 0.07, 0.022, "iron", 10, 5, rot=(math.radians(90), 0, 0))
    return finish(p, 0.02)

@piece("structure", (14, -10, 0))
def PK_Chain():
    """6 m of chain from the origin up (the game tiles it up the shaft)"""
    p = P("PK_Chain"); link_chain(p, (0, 0, 0.07), (0, 0, 6.0), "iron", size=0.075, wire=0.02)
    return finish(p)

@piece("structure", (-4, -10, 0))
def PK_Sconce():
    """an iron bracket on the wall holding a clay oil lamp; origin on the wall (the lamp sticks out toward -Y)"""
    p = P("PK_Sconce")
    box(p, (0, -0.02, 0), (0.14, 0.04, 0.34), "iron")
    cyl(p, (0, -0.04, -0.08), (0, -0.32, 0.0), 0.02, "iron", 6)
    torus(p, (0, -0.36, 0.0), 0.09, 0.012, "iron", 12, 4)
    lump(p, (0, -0.36, 0.03), (0.09, 0.09, 0.045), "clay", 3, 0.05, 2)
    cyl(p, (0, -0.44, 0.04), (0, -0.48, 0.06), 0.02, "clay", 6)
    _flame(p, (0, -0.47, 0.055), 0.1)
    return finish(p)

@piece("structure", (-6, -10, 0))
def PK_LampDying():
    """a cracked clay lamp on the floor, its flame nearly out"""
    p = P("PK_LampDying")
    lump(p, (0, 0, 0.04), (0.11, 0.08, 0.04), "clay", 5, 0.08, 2)
    cyl(p, (0.1, 0, 0.05), (0.15, 0, 0.06), 0.018, "clay", 6)
    _flame(p, (0.15, 0, 0.06), 0.04)
    box(p, (-0.02, 0.06, 0.05), (0.06, 0.01, 0.03), "soot", rot=(0, 0, 0.5))
    return finish(p)

@piece("structure", (-8, -10, 0))
def PK_Candles():
    """candle stubs and their wax drips"""
    p = P("PK_Candles"); rnd = random.Random(8)
    disc(p, (0, 0, 0), 0.13, 0.1, "wax", 3, 12, 0.3, 0.004)
    for k, (x, y, h) in enumerate(((0, 0, 0.12), (0.1, 0.06, 0.07), (-0.09, 0.05, 0.05), (0.04, -0.09, 0.09))):
        cyl(p, (x * 0.7, y * 0.7, 0), (x * 0.7, y * 0.7, h), 0.016 + rnd.uniform(0, 0.006), "wax", 8)
        lump(p, (x * 0.7 + 0.014, y * 0.7, h * 0.6), (0.008, 0.008, h * 0.3), "wax", k, 0.2, 1)
        if k == 0: _flame(p, (x * 0.7, y * 0.7, h), 0.03)
    return finish(p)

# ================================================================ everywhere

@piece("decor", (0, 0, 0))
def PK_StrawBed():
    p = P("PK_StrawBed"); rnd = random.Random(1)
    lump(p, (0, 0, 0.05), (0.95, 0.45, 0.07), "straw", 1, 0.2, 2)
    for k in range(26):
        a = rnd.uniform(0, math.pi); x, y = rnd.uniform(-0.9, 0.9), rnd.uniform(-0.45, 0.45)
        box(p, (x, y, 0.1 + rnd.uniform(0, 0.03)), (0.35, 0.012, 0.012), "straw", rot=(0, 0, a))
    lump(p, (-0.7, 0.05, 0.13), (0.22, 0.3, 0.07), "rag", 2, 0.15, 2)
    return finish(p)

@piece("decor", (2.6, 0, 0))
def PK_RagBed():
    p = P("PK_RagBed")
    lump(p, (0, 0, 0.07), (0.9, 0.42, 0.08), "rag_grey", 3, 0.22, 2)
    lump(p, (0.15, 0.05, 0.13), (0.65, 0.4, 0.06), "blanket", 4, 0.25, 2, rot=(0, 0, 0.2))
    lump(p, (-0.72, 0, 0.14), (0.2, 0.28, 0.07), "rag", 5, 0.15, 2)
    return finish(p)

@piece("decor", (5, 0, 0))
def PK_BlanketHeap():
    p = P("PK_BlanketHeap")
    lump(p, (0, 0, 0.12), (0.45, 0.38, 0.14), "blanket", 6, 0.3, 2)
    lump(p, (0.15, -0.1, 0.22), (0.3, 0.25, 0.1), "rag", 7, 0.3, 2)
    return finish(p)

@piece("decor", (7, 0, 0))
def PK_Bucket():
    p = P("PK_Bucket")
    cyl(p, (0, 0, 0), (0, 0, 0.36), 0.15, "wood_old", 12, 0.18)
    cyl(p, (0, 0, 0.31), (0, 0, 0.32), 0.17, "water", 12)
    for z in (0.06, 0.28): torus(p, (0, 0, z), 0.16 + z * 0.08, 0.012, "rust", 14, 4)
    cyl(p, (-0.18, 0, 0.34), (0, 0, 0.55), 0.008, "rust", 4); cyl(p, (0, 0, 0.55), (0.18, 0, 0.34), 0.008, "rust", 4)
    return finish(p)

@piece("decor", (8.5, 0, 0))
def PK_BowlSpoon():
    p = P("PK_BowlSpoon")
    cyl(p, (0, 0, 0), (0, 0, 0.07), 0.07, "wood", 12, 0.11)
    cyl(p, (0, 0, 0.055), (0, 0, 0.06), 0.1, "stew", 12)
    box(p, (0.17, 0.05, 0.01), (0.16, 0.022, 0.01), "wood", rot=(0, 0, 0.4)); lump(p, (0.25, 0.085, 0.012), (0.035, 0.025, 0.012), "wood", 2, 0.05, 1)
    box(p, (-0.13, -0.04, 0.03), (0.05, 0.03, 0.02), "clay", rot=(0.3, 0.2, 0.5))   # the chip
    return finish(p)

@piece("decor", (10, 0, 0))
def PK_JugBroken():
    p = P("PK_JugBroken"); rnd = random.Random(9)
    cyl(p, (0, 0, 0), (0, 0, 0.16), 0.11, "clay", 12, 0.09)
    for k in range(5):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0.18, 0.35)
        box(p, (math.cos(a) * r, math.sin(a) * r, 0.015), (rnd.uniform(0.06, 0.12), rnd.uniform(0.04, 0.08), 0.015), "clay", rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), a))
    cyl(p, (0.25, 0.1, 0.06), (0.25, 0.1, 0.13), 0.04, "clay", 8, 0.03)   # the neck
    return finish(p)

def _bone(p, a, b, r=0.022):
    a, b = Vector(a), Vector(b)
    cyl(p, a, b, r, "bone", 6)
    for e in (a, b): lump(p, e, (r * 1.7, r * 1.7, r * 1.4), "bone", int(e.x * 100) % 7, 0.15, 1)

def _skull(p, c, rz=0.0, s=1.0):
    c = Vector(c)
    lump(p, c + Vector((0, 0, 0.085 * s)), (0.085 * s, 0.1 * s, 0.085 * s), "bone", 3, 0.04, 2, rot=(0, 0, rz))
    q = Matrix.Rotation(rz, 3, 'Z')
    lump(p, c + q @ Vector((0, -0.07 * s, 0.045 * s)), (0.06 * s, 0.05 * s, 0.04 * s), "bone", 4, 0.05, 1, rot=(0, 0, rz))
    for sx in (-1, 1): lump(p, c + q @ Vector((sx * 0.032 * s, -0.088 * s, 0.09 * s)), (0.02 * s, 0.006 * s, 0.017 * s), "soot", 5, 0.0, 1, rot=(0, 0, rz))
    lump(p, c + q @ Vector((0, -0.1 * s, 0.06 * s)), (0.008 * s, 0.004 * s, 0.012 * s), "soot", 6, 0.0, 1, rot=(0, 0, rz))

@piece("decor", (0, 2.5, 0))
def PK_Bones():
    p = P("PK_Bones"); rnd = random.Random(10)
    for k in range(6):
        a = rnd.uniform(0, 3.14); c = Vector((rnd.uniform(-0.45, 0.45), rnd.uniform(-0.3, 0.3), 0.025)); L = rnd.uniform(0.18, 0.42)
        d = Vector((math.cos(a), math.sin(a), 0)) * L / 2
        _bone(p, c - d, c + d, rnd.uniform(0.015, 0.025))
    for k in range(4):   # ribs
        c = Vector((0.3 + k * 0.05, -0.25, 0.02)); torus(p, c, 0.13, 0.01, "bone", 10, 4, rot=(0, 0, 0.3))
    return finish(p)

@piece("decor", (1.6, 2.5, 0))
def PK_Skull():
    p = P("PK_Skull"); _skull(p, (0, 0, 0), 0.3)
    return finish(p)

@piece("decor", (3.2, 2.5, 0))
def PK_BonePile():
    p = P("PK_BonePile"); rnd = random.Random(12)
    lump(p, (0, 0, 0.06), (0.45, 0.4, 0.1), "rot", 2, 0.3, 2)
    for k in range(18):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 0.38); z = 0.08 + (0.38 - r) * 0.4
        c = Vector((math.cos(a) * r, math.sin(a) * r, z)); b = rnd.uniform(0, 3.14); L = rnd.uniform(0.15, 0.4)
        d = Vector((math.cos(b), math.sin(b), rnd.uniform(-0.3, 0.3))) * L / 2
        _bone(p, c - d, c + d, rnd.uniform(0.014, 0.022))
    _skull(p, (0.05, -0.05, 0.2), 0.6); _skull(p, (-0.3, 0.2, 0.05), -1.0, 0.9)
    return finish(p)

@piece("decor", (5, 2.5, 0))
def PK_Shackles():
    p = P("PK_Shackles")
    for x in (-0.3, 0.3): torus(p, (x, 0, 0.03), 0.065, 0.016, "rust", 12, 5, rot=(0, math.radians(75), 0))
    link_chain(p, (-0.24, 0, 0.02), (0.24, 0.05, 0.02), "rust", size=0.03, wire=0.008)
    return finish(p)

@piece("decor", (6.5, 2.5, 0))
def PK_WallRing():
    """an iron ring set in the wall with a short chain hanging; origin on the wall, 1.4 m up is the game's job"""
    p = P("PK_WallRing")
    box(p, (0, -0.02, 0), (0.12, 0.04, 0.12), "iron")
    torus(p, (0, -0.06, -0.06), 0.07, 0.014, "rust", 12, 5, rot=(0, math.radians(90), 0))
    link_chain(p, (0, -0.06, -0.14), (0, -0.07, -0.75), "rust", size=0.035, wire=0.01)
    torus(p, (0, -0.07, -0.82), 0.06, 0.015, "rust", 12, 5, rot=(math.radians(80), 0, 0))
    return finish(p)

@piece("decor", (6.5, 4.5, 0))
def PK_Tap():
    """a rusted pipe out of the wall with a valve wheel and a spout, a thin stream running into a stone trough on the
    floor (2026-11-06, the user: taps on some floors, water that quenches thirst but poisons); origin on the wall at
    the floor, the front facing -Y into the room"""
    p = P("PK_Tap"); rnd = random.Random(31)
    box(p, (0, -0.07, 1.15), (0.26, 0.05, 0.26), "rust")                       # the flange plate on the wall
    for sx in (-1, 1):
        for sz in (-1, 1): cyl(p, (sx * 0.09, -0.09, 1.15 + sz * 0.09), (sx * 0.09, -0.11, 1.15 + sz * 0.09), 0.016, "iron", 6)
    cyl(p, (0, -0.09, 1.15), (0, -0.4, 1.15), 0.045, "rust", 12)              # the pipe out
    cyl(p, (0, -0.4, 1.15), (0, -0.42, 1.06), 0.045, "rust", 12)              # the bend
    cyl(p, (0, -0.42, 1.06), (0, -0.42, 0.96), 0.04, "iron", 12, r2=0.032)      # the spout
    cyl(p, (0, -0.27, 1.19), (0, -0.27, 1.29), 0.012, "iron", 6)                # the valve's stem
    torus(p, (0, -0.27, 1.3), 0.07, 0.012, "rust", 14, 5)                        # its wheel
    for k in range(3):
        a = k * math.pi / 3
        box(p, (0, -0.27, 1.3), (0.13, 0.012, 0.012), "rust", rot=(0, 0, a))
    cyl(p, (0, -0.42, 0.95), (0, -0.43, 0.36), 0.011, "lime", 8, r2=0.017)      # the stream, pale with air in it
    # the trough: rough stone, water standing in it, a slick of rust where it spills
    box(p, (0, -0.44, 0.17), (0.75, 0.48, 0.34), "stone_dark")
    box(p, (0, -0.44, 0.31), (0.63, 0.36, 0.06), "water")
    disc(p, (0.05, -0.75, 0.004), 0.32, 0.18, "rust", 7)
    for k in range(4):
        lump(p, (rnd.uniform(-0.3, 0.3), -0.07, rnd.uniform(0.4, 1.0)), (0.06, 0.03, 0.05), "moss", 40 + k, 0.3, 1)
    return finish(p, 0.01)

def _grapple(p, at=(0, 0, 0), s=1.4):
    """three iron prongs curled over the hole's rim (it stands 0.12 high), the shank sloping back from them to its eye
    on the floor (origin: the rim's inner edge, on the floor)"""
    at = Vector(at)
    def V(x, y, z): return at + Vector((x, y, z)) * s
    cyl(p, V(0, 0.02, 0.13), V(0, 0.34, 0.025), 0.018 * s, "iron", 8)
    torus(p, V(0, 0.37, 0.025), 0.035 * s, 0.01 * s, "iron", 10, 5, rot=(0, math.radians(90), 0))
    for ax in (-0.06, 0.0, 0.06):
        pts = [V(0, 0.02, 0.13), V(ax, -0.06, 0.13), V(ax * 1.2, -0.1, 0.03), V(ax, -0.06, -0.07)]
        for k in range(3): cyl(p, pts[k], pts[k + 1], (0.016 - 0.004 * k) * s, "iron", 7)

@piece("decor", (6.5, 6.5, 0))
def PK_Grapple():
    """Corvin's hook, bitten over the hole's rim (2026-11-06, the user: a rope to climb down a floor); origin on the rim,
    the prongs curling down into the hole (-Y), the shank and its eye lying back on the floor"""
    p = P("PK_Grapple"); _grapple(p)
    torus(p, (0, 0.37 * 1.4, 0.035), 0.035, 0.02, "rope", 8, 4, rot=(0, math.radians(90), 0))   # the rope's knot on the eye
    return finish(p)

@piece("decor", (7.5, 6.5, 0))
def PK_RopeHang():
    """the rope hanging from the hook to the floor below: 5.8 m down from the origin, a climbing knot every 0.6 m"""
    p = P("PK_RopeHang"); rnd = random.Random(33)
    z, prev = 0.0, Vector((0, 0, 0))
    while z > -5.8:
        z2 = max(-5.8, z - 0.3)
        nxt = Vector((rnd.uniform(-0.012, 0.012), rnd.uniform(-0.012, 0.012), z2))
        cyl(p, prev, nxt, 0.026, "rope", 7)
        prev = nxt; z = z2
        if int(-z / 0.3) % 2 == 0 and z > -5.6: lump(p, nxt, (0.045, 0.045, 0.05), "rope", int(-z * 10), 0.15, 1)
    return finish(p)

@piece("decor", (8.5, 6.5, 0))
def PK_RopeCoil():
    """the rope coiled on the floor with the hook on top (lying where it was put down)"""
    p = P("PK_RopeCoil"); rnd = random.Random(34)
    for k in range(4):
        torus(p, (rnd.uniform(-0.02, 0.02), rnd.uniform(-0.02, 0.02), 0.03 + k * 0.045), 0.26 - k * 0.015, 0.03, "rope", 18, 5)
    _grapple(p, (0.05, -0.05, 0.08), 1.1)
    return finish(p)

@piece("decor", (10, 6.5, 0))
def PK_Bed():
    """a real bed, on a few floors (2026-11-06, the user: somewhere to sleep): a rough wooden frame on four legs, a straw
    mattress, a grey blanket thrown back, a rag pillow; 2.0 x 0.95 m, origin under its middle, its head at +Y (the
    game stands that end against a wall)"""
    p = P("PK_Bed"); rnd = random.Random(35)
    L, W, H = 2.0, 0.95, 0.38
    for sx in (-1, 1):
        for sy in (-1, 1): box(p, (sx * (W / 2 - 0.05), sy * (L / 2 - 0.05), H / 2), (0.08, 0.08, H), "wood_dark")
    for sx in (-1, 1): box(p, (sx * (W / 2 - 0.04), 0, H - 0.06), (0.06, L, 0.1), "wood")              # the side rails
    for sy in (-1, 1): box(p, (0, sy * (L / 2 - 0.04), H - 0.06), (W, 0.06, 0.1), "wood")
    box(p, (0, L / 2 - 0.03, H + 0.18), (W, 0.06, 0.36), "wood_old")                                     # the headboard
    for k in range(5): box(p, (-W / 2 + 0.12 + k * 0.18, 0, H - 0.1), (0.12, L - 0.1, 0.03), "wood_old")  # the slats
    lump(p, (0, 0, H + 0.04), (W / 2 - 0.06, L / 2 - 0.08, 0.09), "straw", 51, 0.08, 2)                  # the mattress
    lump(p, (0, L / 2 - 0.28, H + 0.15), (0.3, 0.14, 0.07), "rag", 52, 0.15, 2)                          # the pillow
    lump(p, (0.02, -0.3, H + 0.13), (W / 2 - 0.02, 0.62, 0.07), "blanket", 53, 0.12, 2)                  # the blanket, thrown back
    lump(p, (0.0, 0.18, H + 0.16), (W / 2 - 0.05, 0.14, 0.08), "blanket", 54, 0.2, 1)                     # its fold
    return finish(p, 0.01)

@piece("decor", (8, 2.5, 0))
def PK_Crate():
    """an old crate (they sit on it)"""
    p = P("PK_Crate"); s = 0.5
    box(p, (0, 0, s / 2), (s - 0.02, s - 0.02, s - 0.02), "wood_old")
    for z in (0.04, s - 0.04):
        for sy in (-1, 1): box(p, (0, sy * s / 2, z), (s, 0.03, 0.07), "wood_dark")
    for sx in (-1, 1):
        for sy in (-1, 1): box(p, (sx * (s / 2 - 0.02), sy * s / 2, s / 2), (0.06, 0.035, s), "wood_dark")
    box(p, (0.0, -s / 2 - 0.005, s / 2), (s * 1.15, 0.03, 0.06), "wood_dark", rot=(0, math.radians(45), 0))
    return finish(p, 0.008)

@piece("decor", (9.5, 2.5, 0))
def PK_Chest():
    p = P("PK_Chest")
    box(p, (0, 0, 0.2), (0.8, 0.5, 0.4), "wood_dark")
    lump(p, (0, 0, 0.42), (0.4, 0.25, 0.1), "wood_dark", 1, 0.0, 2); box(p, (0, 0, 0.4), (0.8, 0.5, 0.02), "wood_dark")
    for x in (-0.3, 0.3): box(p, (x, 0, 0.26), (0.05, 0.52, 0.5), "rust")
    box(p, (0, -0.26, 0.36), (0.08, 0.02, 0.1), "iron")
    return finish(p, 0.01)

@piece("decor", (11, 2.5, 0))
def PK_Boxes():
    p = P("PK_Boxes"); rnd = random.Random(14)
    for c, s, r in (((0, 0, 0.2), (0.45, 0.4, 0.4), 0.1), ((0.42, 0.05, 0.15), (0.35, 0.35, 0.3), -0.2), ((0.1, 0.02, 0.55), (0.32, 0.3, 0.3), 0.35)):
        box(p, c, s, "wood_old", rot=(0, 0, r))
        box(p, (c[0], c[1], c[2] + s[2] / 2), (s[0] * 1.02, 0.03, 0.02), "wood_dark", rot=(0, 0, r))
    return finish(p, 0.008)

@piece("decor", (0, 5, 0))
def PK_Puddle():
    p = P("PK_Puddle"); disc(p, (0, 0, 0), 0.7, 0.45, "water", 15, 18, 0.25, 0.005)
    return finish(p)

@piece("decor", (2, 5, 0))
def PK_Moss():
    """moss in a corner and up both walls a little (origin the corner's foot; the room lies toward -X, -Y)"""
    p = P("PK_Moss"); rnd = random.Random(16)
    for k in range(12):
        lump(p, (rnd.uniform(-0.6, 0), rnd.uniform(-0.6, 0), 0.0), (rnd.uniform(0.12, 0.26), rnd.uniform(0.12, 0.26), 0.025), "moss", k, 0.2, 2)
    for k in range(6):
        lump(p, (rnd.uniform(-0.55, -0.05), -0.01, rnd.uniform(0.15, 0.8)), (rnd.uniform(0.1, 0.2), 0.012, rnd.uniform(0.08, 0.2)), "moss", 20 + k, 0.2, 2)
        lump(p, (-0.01, rnd.uniform(-0.55, -0.05), rnd.uniform(0.15, 0.8)), (0.012, rnd.uniform(0.1, 0.2), rnd.uniform(0.08, 0.2)), "moss", 30 + k, 0.2, 2)
    return finish(p)

@piece("decor", (3.6, 5, 0))
def PK_Mushrooms():
    p = P("PK_Mushrooms"); rnd = random.Random(17)
    for k in range(7):
        x, y = rnd.uniform(-0.2, 0.2), rnd.uniform(-0.15, 0.15); h = rnd.uniform(0.05, 0.14)
        cyl(p, (x, y, 0), (x, y, h), 0.012, "mush_stem", 6)
        lump(p, (x, y, h), (0.04 + h * 0.2, 0.04 + h * 0.2, 0.022), "mush_cap", k, 0.1, 1)
    return finish(p)

# ================================================================ the zones

@piece("zones", (0, 0, 0))
def PK_GameBoard():
    """the Ledge: a game board chalked on a loose flag, pebbles for pieces, a die"""
    p = P("PK_GameBoard"); rnd = random.Random(18)
    box(p, (0, 0, 0.02), (0.6, 0.6, 0.04), "flag")
    for k in range(5):
        t = -0.24 + k * 0.12
        box(p, (t, 0, 0.042), (0.012, 0.5, 0.003), "chalk"); box(p, (0, t, 0.042), (0.5, 0.012, 0.003), "chalk")
    for k in range(6): lump(p, (rnd.choice((-0.18, -0.06, 0.06, 0.18)), rnd.choice((-0.18, -0.06, 0.06, 0.18)), 0.055), (0.022, 0.022, 0.014), "pebble" if k % 2 else "bone", k, 0.1, 1)
    box(p, (0.42, 0.1, 0.02), (0.04, 0.04, 0.04), "bone", rot=(0, 0, 0.4))
    return finish(p)

@piece("zones", (1.6, 0, 0))
def PK_PebbleAltar():
    p = P("PK_PebbleAltar"); rnd = random.Random(19)
    z = 0.0
    for k, r in enumerate((0.11, 0.09, 0.075, 0.06, 0.045)):
        lump(p, (rnd.uniform(-0.01, 0.01), 0, z + r * 0.55), (r, r * 0.9, r * 0.55), "pebble", k, 0.12, 1); z += r * 1.05
    for k in range(8):
        a = k / 8 * 6.28; lump(p, (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.02), (0.03, 0.03, 0.02), "pebble", 30 + k, 0.2, 1)
    cyl(p, (0.08, -0.1, 0), (0.08, -0.1, 0.05), 0.015, "wax", 6)
    return finish(p)

@piece("zones", (3, 0, 0))
def PK_RagDoll():
    """a doll sewn from rags, lying on its back: a sack body, a round head with two stitched eyes, floppy limbs"""
    p = P("PK_RagDoll")
    lump(p, (0, 0.02, 0.035), (0.07, 0.1, 0.035), "rag", 1, 0.08, 2)
    lump(p, (0, -0.13, 0.045), (0.055, 0.055, 0.045), "sheet", 2, 0.05, 2)
    for sx in (-1, 1):
        box(p, (sx * 0.02, -0.18, 0.07), (0.014, 0.006, 0.014), "soot")
        cyl(p, (sx * 0.06, -0.04, 0.035), (sx * 0.15, -0.09, 0.025), 0.022, "rag", 6, 0.018)
        cyl(p, (sx * 0.035, 0.1, 0.03), (sx * 0.06, 0.22, 0.02), 0.024, "rag", 6, 0.02)
    torus(p, (0, -0.075, 0.04), 0.035, 0.008, "rope", 10, 4, rot=(math.radians(90), 0, 0))
    lump(p, (0, -0.15, 0.09), (0.06, 0.05, 0.015), "straw", 3, 0.3, 1)
    return finish(p)

@piece("zones", (4.6, 0, 0))
def PK_DripStone():
    """the Drip: lime icicles under the slab above (origin at the ceiling; they hang down), a wet stain round them"""
    p = P("PK_DripStone"); rnd = random.Random(20)
    disc(p, (0, 0, -0.012), 0.5, 0.35, "lime", 4, 14, 0.3, 0.0)
    for k in range(8):
        x, y = rnd.uniform(-0.35, 0.35), rnd.uniform(-0.22, 0.22); L = rnd.uniform(0.08, 0.35)
        cyl(p, (x, y, -0.01), (x, y, -0.01 - L), 0.03 + L * 0.06, "lime", 6, 0.003)
    return finish(p)

@piece("zones", (6.2, 0, 0))
def PK_RagLine():
    """wet rags drying on a string between two pegs, 2.4 m (origin at the left peg, the string along +X)"""
    p = P("PK_RagLine"); rnd = random.Random(22)
    for x in (0, 2.4): box(p, (x, 0.04, 0), (0.05, 0.08, 0.05), "wood_dark")
    n = 12
    for k in range(n):
        x0, x1 = 2.4 * k / n, 2.4 * (k + 1) / n
        sag = lambda x: -0.18 * math.sin(math.pi * x / 2.4)
        cyl(p, (x0, 0, sag(x0)), (x1, 0, sag(x1)), 0.005, "rope", 4)
    for k, x in enumerate((0.45, 0.95, 1.5, 1.95)):
        z = -0.18 * math.sin(math.pi * x / 2.4); h = rnd.uniform(0.3, 0.5)
        box(p, (x, 0, z - h / 2), (rnd.uniform(0.2, 0.32), 0.015, h), "rag_grey" if k % 2 else "rag", rot=(rnd.uniform(-0.1, 0.1), 0, rnd.uniform(-0.08, 0.08)))
    return finish(p)

@piece("zones", (0, 2.5, 0))
def PK_FoodHeap():
    """the Rot: a heap of hoarded food gone bad, green with mould"""
    p = P("PK_FoodHeap"); rnd = random.Random(23)
    lump(p, (0, 0, 0.08), (0.4, 0.32, 0.1), "rot", 1, 0.35, 2)
    for k in range(6): lump(p, (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.22, 0.22), 0.13), (0.07, 0.05, 0.04), rnd.choice(("bread", "meat", "apple")), k, 0.25, 1)
    for k in range(5): lump(p, (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.2, 0.2), 0.16), (0.06, 0.06, 0.02), "slime", 10 + k, 0.3, 1)
    return finish(p)

@piece("zones", (1.6, 2.5, 0))
def PK_RatHole():
    """a hole gnawed at the foot of the wall (origin on the wall's face at the floor)"""
    p = P("PK_RatHole"); rnd = random.Random(24)
    lump(p, (0, 0.02, 0.07), (0.13, 0.05, 0.09), "soot", 1, 0.15, 2)
    for k in range(6): lump(p, (rnd.uniform(-0.25, 0.25), -rnd.uniform(0.05, 0.25), 0.012), (0.03, 0.025, 0.012), "stone_dark", k, 0.3, 1)
    return finish(p)

@piece("zones", (3, 2.5, 0))
def PK_RatNest():
    p = P("PK_RatNest"); rnd = random.Random(25)
    lump(p, (0, 0, 0.07), (0.3, 0.26, 0.08), "straw", 1, 0.3, 2)
    lump(p, (0.05, 0, 0.1), (0.14, 0.12, 0.05), "soot", 2, 0.2, 1)
    for k in range(6): lump(p, (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.25, 0.25), 0.04), (0.08, 0.04, 0.02), rnd.choice(("rag", "rag_grey", "paper")), 3 + k, 0.3, 1)
    for k in range(4):
        c = Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.35, 0.35), 0.015)); _bone(p, c, c + Vector((0.12, 0.04, 0)), 0.01)
    return finish(p)

@piece("zones", (4.8, 2.5, 0))
def PK_Barricade():
    """the Rot: junk piled into a wall round someone's corner (1.6 m long)"""
    p = P("PK_Barricade"); rnd = random.Random(26)
    for k in range(4): box(p, (-0.6 + k * 0.4, 0, 0.2), (0.38, 0.4, 0.4), "wood_old", rot=(0, 0, rnd.uniform(-0.15, 0.15)))
    box(p, (0, 0.05, 0.5), (1.6, 0.06, 0.18), "wood_dark", rot=(0, 0.08, 0))
    for k in range(3): cyl(p, (-0.7 + k * 0.6, -0.1, 0.4), (-0.4 + k * 0.6, 0.15, 0.8), 0.03, "wood_dark", 6)
    lump(p, (0.4, -0.1, 0.5), (0.25, 0.2, 0.1), "rag_grey", 1, 0.3, 2)
    cyl(p, (-0.4, -0.1, 0.4), (-0.4, -0.1, 0.7), 0.13, "wood_old", 10, 0.15)
    return finish(p, 0.006)

@piece("zones", (0, 5, 0))
def PK_Stakes():
    """the Hungry: sharpened stakes, bound and leaning, a few loose"""
    p = P("PK_Stakes"); rnd = random.Random(27)
    for k in range(5):
        x = -0.2 + k * 0.1; top = Vector((x + rnd.uniform(-0.05, 0.05), 0.25, 1.2 + rnd.uniform(-0.1, 0.1)))
        cyl(p, (x, 0, 0), top - Vector((0, 0.02, 0.12)), 0.03, "wood_old", 6); cyl(p, top - Vector((0, 0.02, 0.12)), top, 0.03, "wood", 6, 0.002)
    torus(p, (0, 0.08, 0.5), 0.27, 0.015, "rope", 14, 4, rot=(0.25, 0, 0))
    for k in range(2): cyl(p, (0.3 + k * 0.15, -0.3, 0.03), (0.9 + k * 0.1, 0.0, 0.03), 0.03, "wood_old", 6, 0.004)
    return finish(p)

@piece("zones", (1.6, 5, 0))
def PK_BloodStain():
    p = P("PK_BloodStain"); rnd = random.Random(28)
    disc(p, (0, 0, 0), 0.45, 0.35, "blood", 28, 16, 0.35, 0.004)
    for k in range(5): disc(p, (rnd.uniform(-0.7, 0.7), rnd.uniform(-0.5, 0.5), 0), rnd.uniform(0.04, 0.1), rnd.uniform(0.04, 0.08), "blood", 40 + k, 8, 0.2, 0.004)
    return finish(p)

@piece("zones", (3.2, 5, 0))
def PK_DragMarks():
    """two dark smears dragged 2 m along +X"""
    p = P("PK_DragMarks"); rnd = random.Random(29)
    for sy in (-0.12, 0.12):
        for k in range(8):
            x = k * 0.26; disc(p, (x, sy + rnd.uniform(-0.03, 0.03), 0), 0.18, 0.05 - k * 0.004, "blood", 50 + k + int(sy * 100), 10, 0.2, 0.004)
    return finish(p)

@piece("zones", (5.4, 5, 0))
def PK_SheetBody():
    """the Hungry: a body under a sheet, the feet showing"""
    p = P("PK_SheetBody")
    lump(p, (0, 0, 0.13), (0.85, 0.27, 0.13), "sheet", 1, 0.08, 2)
    lump(p, (-0.78, 0, 0.16), (0.14, 0.13, 0.12), "sheet", 2, 0.08, 2)
    lump(p, (0.1, 0, 0.2), (0.32, 0.25, 0.08), "sheet", 3, 0.1, 2)
    for sy in (-0.09, 0.09): lump(p, (0.93, sy, 0.07), (0.05, 0.045, 0.07), "bone", 4, 0.1, 1)
    disc(p, (0.3, 0.2, 0), 0.25, 0.15, "blood", 5, 12, 0.3, 0.004)
    return finish(p)

@piece("zones", (0, 8, 0))
def PK_BlackPool():
    """the Bottom: black still water in a shallow stone basin"""
    p = P("PK_BlackPool"); rnd = random.Random(30)
    disc(p, (0, 0, 0), 1.0, 0.75, "water", 31, 20, 0.2, 0.01)
    for k in range(14):
        a = k / 14 * 6.28; r = 1.05 + rnd.uniform(-0.05, 0.1)
        lump(p, (math.cos(a) * r, math.sin(a) * r * 0.75, 0.02), (0.14, 0.1, 0.05), "stone_dark", k, 0.3, 1)
    return finish(p)

@piece("zones", (2.6, 8, 0))
def PK_ChainEnd():
    """the Bottom: the last links of a great chain lying coiled where it ends"""
    p = P("PK_ChainEnd")
    pts = [Vector((math.cos(t) * (0.5 - t * 0.04), math.sin(t) * (0.5 - t * 0.04), 0.06 + t * 0.012)) for t in [k * 0.6 for k in range(12)]]
    for a, b in zip(pts, pts[1:]): link_chain(p, a, b, "rust", size=0.12, wire=0.035)
    return finish(p)

@piece("zones", (4.6, 8, 0))
def PK_RestStones():
    """the Bottom: the platform comes to rest on these four blocks (they stand at the hole's corners above)"""
    p = P("PK_RestStones"); rnd = random.Random(32)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(p, (sx * 1.6, sy * 2.3, 0.1), (0.6, 0.6, 0.2), "stone_dark", rot=(0, 0, rnd.uniform(-0.1, 0.1)))
            box(p, (sx * 1.6, sy * 2.3, 0.21), (0.5, 0.5, 0.03), "iron")
    return finish(p, 0.02)

@piece("zones", (8, 8, 0))
def PK_GlowFungus():
    p = P("PK_GlowFungus"); rnd = random.Random(33)
    for k in range(9):
        x, y = rnd.uniform(-0.3, 0.3), rnd.uniform(-0.25, 0.25); h = rnd.uniform(0.04, 0.16)
        cyl(p, (x, y, 0), (x, y, h), 0.01, "mush_stem", 5)
        lump(p, (x, y, h), (0.03 + h * 0.25, 0.03 + h * 0.25, 0.018), "glow_fungus", k, 0.1, 1)
    return finish(p)

@piece("zones", (9.6, 8, 0))
def PK_Belongings():
    """the Bottom: what the dead left: a boot, a bag, a cup, a comb, a wooden toy horse"""
    p = P("PK_Belongings")
    lump(p, (0, 0, 0.08), (0.06, 0.12, 0.08), "leather", 1, 0.1, 1); lump(p, (0, -0.1, 0.03), (0.06, 0.08, 0.03), "leather", 2, 0.1, 1)
    lump(p, (0.3, 0.1, 0.1), (0.16, 0.12, 0.1), "sack", 3, 0.2, 2); torus(p, (0.3, 0.1, 0.2), 0.04, 0.008, "rope", 8, 4)
    cyl(p, (-0.25, 0.15, 0), (-0.25, 0.15, 0.09), 0.04, "brass", 10, 0.045)
    box(p, (-0.2, -0.15, 0.008), (0.1, 0.03, 0.012), "bone", rot=(0, 0, 0.5))
    box(p, (0.1, -0.25, 0.05), (0.12, 0.03, 0.04), "wood"); cyl(p, (0.16, -0.25, 0.06), (0.2, -0.25, 0.1), 0.02, "wood", 6)
    return finish(p)

@piece("zones", (11.4, 8, 0))
def PK_Nest():
    """Nyx's nest at the Bottom: rags, a torn cloak, straw, in a ring against the wall"""
    p = P("PK_Nest"); rnd = random.Random(34)
    for k in range(10):
        a = k / 10 * 6.28; lump(p, (math.cos(a) * 0.7, math.sin(a) * 0.55, 0.12), (0.3, 0.2, 0.13), rnd.choice(("rag", "rag_grey", "blanket")), k, 0.3, 2, rot=(0, 0, a))
    lump(p, (0, 0, 0.04), (0.7, 0.55, 0.05), "straw", 40, 0.2, 2)
    lump(p, (0.1, -0.05, 0.08), (0.4, 0.3, 0.04), "blanket", 41, 0.3, 2)
    return finish(p)

# ================================================================ floor 0

@piece("floor0", (0, 0, 0))
def PK_Oven():
    """a brick oven 1.6 x 1.8 x 1.8, embers glowing in its mouth (front -Y), a flue going up"""
    p = P("PK_Oven"); rnd = random.Random(35)
    box(p, (0, 0, 0.4), (1.6, 1.8, 0.8), "brick")
    lump(p, (0, 0.05, 0.8), (0.78, 0.86, 0.75), "brick", 1, 0.03, 2)
    box(p, (0, -0.85, 0.82), (0.7, 0.2, 0.5), "soot")
    for k in range(8): lump(p, (rnd.uniform(-0.25, 0.25), -0.7, 0.6 + rnd.uniform(0, 0.05)), (0.08, 0.06, 0.04), "ember", k, 0.2, 1)
    box(p, (0, -0.92, 0.6), (0.9, 0.06, 0.08), "stone_dark")
    cyl(p, (0, 0.3, 1.45), (0, 0.3, 2.6), 0.16, "iron", 10)
    for z in (0.12, 0.28, 0.44, 0.6):
        for k in range(4): box(p, (-0.6 + k * 0.4 + (0.2 if int(z * 10) % 2 else 0), -0.905, z), (0.36, 0.02, 0.13), "brick")
    return finish(p, 0.01)

@piece("floor0", (2.4, 0, 0))
def PK_KitchenTable():
    p = P("PK_KitchenTable")
    box(p, (0, 0, 0.86), (2.6, 1.2, 0.08), "wood")
    for sx in (-1, 1):
        for sy in (-1, 1): box(p, (sx * 1.15, sy * 0.48, 0.41), (0.1, 0.1, 0.82), "wood_dark")
    box(p, (0, 0, 0.2), (2.3, 0.08, 0.06), "wood_dark")
    cyl(p, (-0.7, 0.1, 0.9), (-0.7, 0.1, 1.15), 0.22, "iron", 14, 0.2); cyl(p, (-0.7, 0.1, 1.1), (-0.7, 0.1, 1.12), 0.2, "stew", 14)
    box(p, (0.3, -0.1, 0.915), (0.5, 0.32, 0.03), "wood_old"); box(p, (0.35, -0.12, 0.935), (0.24, 0.025, 0.006), "iron", rot=(0, 0, 0.3))
    box(p, (0.23, -0.12, 0.94), (0.1, 0.03, 0.02), "wood_dark", rot=(0, 0, 0.3))
    for k in range(3): lump(p, (0.9 + k * 0.1, 0.25, 0.94), (0.045, 0.045, 0.04), "onion", k, 0.1, 1)
    cyl(p, (-0.2, 0.35, 0.9), (0.15, 0.35, 0.93), 0.015, "wood", 6); lump(p, (0.18, 0.35, 0.95), (0.05, 0.05, 0.025), "wood", 2, 0.05, 1)
    return finish(p, 0.01)

@piece("floor0", (5.4, 0, 0))
def PK_GuardTable():
    """the guard post: a table with cards, two mugs, the duty ledger, a candle; two stools"""
    p = P("PK_GuardTable"); rnd = random.Random(36)
    box(p, (0, 0, 0.86), (1.8, 1.2, 0.07), "wood_dark")
    for sx in (-1, 1):
        for sy in (-1, 1): box(p, (sx * 0.78, sy * 0.5, 0.41), (0.09, 0.09, 0.82), "wood_dark")
    for k in range(7): box(p, (rnd.uniform(-0.4, 0.2), rnd.uniform(-0.3, 0.3), 0.9 + k * 0.002), (0.08, 0.12, 0.003), "card" if k % 3 else "card_red", rot=(0, 0, rnd.uniform(0, 3)))
    for x, y in ((0.45, -0.3), (-0.6, 0.35)):
        cyl(p, (x, y, 0.895), (x, y, 1.02), 0.05, "wood_old", 10); torus(p, (x + 0.065, y, 0.96), 0.035, 0.01, "wood_old", 8, 4, rot=(math.radians(90), 0, 0))
    box(p, (0.5, 0.25, 0.92), (0.3, 0.4, 0.05), "leather"); box(p, (0.5, 0.25, 0.947), (0.28, 0.38, 0.006), "paper")
    cyl(p, (-0.1, 0.42, 0.895), (-0.1, 0.42, 0.98), 0.025, "wax", 8); _flame(p, (-0.1, 0.42, 0.98), 0.045)
    for sy in (-1, 1):
        cyl(p, (0, sy * 0.95, 0.45), (0, sy * 0.95, 0.5), 0.2, "wood", 10)
        for k in range(3):
            a = k / 3 * 6.28; cyl(p, (math.cos(a) * 0.14, sy * 0.95 + math.sin(a) * 0.14, 0), (math.cos(a) * 0.1, sy * 0.95 + math.sin(a) * 0.1, 0.45), 0.025, "wood_dark", 6)
    return finish(p, 0.008)

@piece("floor0", (0, -6, 0))
def PK_ChainMachine():
    """the drum the platform's chains wind on, over the hole (origin at the drum's middle, 3.6 m up in the game): a
    great wooden drum banded in iron, its axle on two timber A-frames standing past the hole's ends, a gear pair and a
    crank on one end, a stone counterweight hanging"""
    p = P("PK_ChainMachine"); L = 6.4
    cyl(p, (0, -L / 2 + 0.3, 0), (0, L / 2 - 0.3, 0), 0.6, "wood_dark", 18)
    for t in (-2.6, -1.3, 0, 1.3, 2.6): cyl(p, (0, t - 0.06, 0), (0, t + 0.06, 0), 0.63, "iron", 18)
    cyl(p, (0, -L / 2 - 0.4, 0), (0, L / 2 + 0.4, 0), 0.09, "iron", 10)
    for sy in (-1, 1):
        y = sy * (L / 2 + 0.2)
        for sx in (-1, 1): cyl(p, (sx * 1.1, y, -3.6), (0, y, 0.15), 0.12, "wood", 8)
        box(p, (0, y, -1.7), (1.5, 0.18, 0.18), "wood")
        box(p, (0, y, 0.0), (0.4, 0.3, 0.3), "iron")
    gy = -(L / 2 + 0.55)
    for r, x, n in ((1.0, 0, 20), (0.45, 1.35, 10)):
        cyl(p, (x, gy - 0.08, 0 if x == 0 else -0.55), (x, gy + 0.08, 0 if x == 0 else -0.55), r, "iron", n * 2)
        for k in range(n):
            a = k / n * 6.28; c = Vector((x + math.cos(a) * (r + 0.07), gy, (0 if x == 0 else -0.55) + math.sin(a) * (r + 0.07)))
            box(p, c, (0.12, 0.16, 0.1), "iron", rot=(0, -a, 0))
    cyl(p, (1.35, gy - 0.1, -0.55), (1.35, gy - 0.5, -0.55), 0.05, "iron", 8); cyl(p, (1.35, gy - 0.5, -0.55), (1.35, gy - 0.5, -1.0), 0.04, "iron", 8)
    cyl(p, (1.35, gy - 0.5, -1.0), (1.35, gy - 0.75, -1.0), 0.05, "wood", 8)
    link_chain(p, (-0.9, gy + 0.3, 0), (-0.9, gy + 0.3, -2.4), "iron", size=0.07, wire=0.02)
    box(p, (-0.9, gy + 0.3, -2.75), (0.6, 0.6, 0.6), "stone_dark")
    return finish(p, 0.01)

@piece("floor0", (8.4, 0, 0))
def PK_DrainGrate():
    """the way out: an iron grate in a stone frame (1.2 m square, origin its top middle at the floor)"""
    p = P("PK_DrainGrate")
    for sx in (-1, 1): box(p, (sx * 0.55, 0, -0.02), (0.14, 1.24, 0.1), "stone_dark")
    for sy in (-1, 1): box(p, (0, sy * 0.55, -0.02), (0.96, 0.14, 0.1), "stone_dark")
    box(p, (0, 0, -0.4), (0.96, 0.96, 0.05), "soot")
    for k in range(7): box(p, (-0.36 + k * 0.12, 0, 0.01), (0.04, 0.98, 0.04), "iron")
    for k in range(2): box(p, (0, -0.25 + k * 0.5, 0.0), (0.98, 0.04, 0.035), "iron")
    torus(p, (0.3, -0.3, 0.04), 0.05, 0.012, "rust", 10, 4, rot=(math.radians(90), 0, 0))
    return finish(p, 0.006)

@piece("floor0", (19, 0, 0))
def PK_StaffDoor():
    """the staff's way in and out of floor 0 (the user, 2026-10-28: Nyx kicks it open): a stone porch built out from
    the wall, 2 m wide and 1.3 m deep, the doorway in its front (1.2 x 2.2 m), black beyond. Origin on the wall's face;
    the porch comes out toward -Y. The door itself is PK_StaffDoorLeaf, hung in the front."""
    p = P("PK_StaffDoor"); rnd = random.Random(40)
    D, W, H = 1.3, 2.0, 2.8
    for sx in (-1, 1): box(p, (sx * 0.8, -D / 2, 1.25), (0.4, D, 2.5), "stone")
    box(p, (0, -D / 2, 2.62), (W + 0.1, D + 0.05, 0.36), "stone_dark")
    box(p, (0, -0.06, 1.15), (1.25, 0.1, 2.3), "soot")                         # the dark beyond
    box(p, (0, -D / 2, 0.02), (1.2, D, 0.04), "flag")
    # the doorway's face: dressed blocks round the opening, a heavier lintel stone
    for k in range(5):
        for sx in (-1, 1): box(p, (sx * (0.7 + rnd.uniform(0, 0.03)), -D - 0.04, 0.22 + k * 0.45), (0.22, 0.1, 0.42), "stone_dark" if k % 2 else "stone")
    box(p, (0, -D - 0.05, 2.3), (1.7, 0.12, 0.25), "stone_dark")
    for z in (0.45, 1.85): box(p, (0.62, -D - 0.08, z), (0.08, 0.06, 0.12), "iron")   # the hinge pins
    box(p, (0, -D - 0.12, 2.7), (0.5, 0.04, 0.14), "iron")                           # a plate over the door
    return finish(p, 0.015)

@piece("floor0", (21.2, 0, 0))
def PK_StaffDoorLeaf():
    """the door: oak planks, three iron straps, a ring pull, a little barred window. Origin on its hinge side, bottom;
    the leaf runs toward -X (1.2 m wide, 2.2 m tall), its face toward -Y."""
    p = P("PK_StaffDoorLeaf"); rnd = random.Random(41)
    for k in range(6):
        x = -0.1 - k * 0.2
        box(p, (x, 0, 1.1), (0.19, 0.08, 2.18 - rnd.uniform(0, 0.03)), "wood_dark" if k % 2 else "wood")
    for z in (0.35, 1.1, 1.85): box(p, (-0.6, -0.045, z), (1.18, 0.02, 0.09), "iron")
    for z in (0.35, 1.1, 1.85):
        for k in range(5): lump(p, (-0.1 - k * 0.24, -0.06, z), (0.015, 0.015, 0.015), "iron", k, 0.0, 1)
    torus(p, (-1.02, -0.09, 1.0), 0.06, 0.012, "iron", 12, 4, rot=(math.radians(90), 0, 0))
    box(p, (-1.02, -0.055, 1.06), (0.05, 0.03, 0.05), "iron")
    box(p, (-0.6, -0.042, 1.62), (0.34, 0.01, 0.22), "soot")
    for k in range(3): box(p, (-0.72 + k * 0.12, -0.05, 1.62), (0.018, 0.02, 0.22), "iron")
    return finish(p, 0.01)

@piece("floor0", (10, 0, 0))
def PK_Sacks():
    p = P("PK_Sacks")
    for c, r in (((0, 0, 0.3), 0.0), ((0.5, 0.1, 0.3), 0.3), ((0.25, 0.05, 0.75), 1.2)):
        lump(p, c, (0.25, 0.22, 0.32), "sack", int(c[0] * 10), 0.1, 2, rot=(0, 0, r))
        cyl(p, (c[0], c[1], c[2] + 0.3), (c[0], c[1], c[2] + 0.42), 0.06, "sack", 8, 0.1)
    return finish(p)

@piece("floor0", (11.6, 0, 0))
def PK_Barrels():
    p = P("PK_Barrels")
    for x in (0, 0.62):
        cyl(p, (x, 0, 0), (x, 0, 0.45), 0.25, "wood", 14, 0.29); cyl(p, (x, 0, 0.45), (x, 0, 0.9), 0.29, "wood", 14, 0.25)
        for z in (0.1, 0.45, 0.8): torus(p, (x, 0, z), 0.26 + (0.03 if z == 0.45 else 0.0), 0.014, "iron", 16, 4)
    return finish(p)

@piece("floor0", (13.2, 0, 0))
def PK_HangingMeat():
    """a rack with hooks and cuts of meat (origin at its feet's middle, 1.6 m long along X)"""
    p = P("PK_HangingMeat"); rnd = random.Random(37)
    for x in (-0.8, 0.8): cyl(p, (x, 0, 0), (x, 0, 2.0), 0.05, "wood_dark", 8)
    cyl(p, (-0.85, 0, 1.95), (0.85, 0, 1.95), 0.04, "wood_dark", 8)
    for k, x in enumerate((-0.5, -0.15, 0.2, 0.55)):
        cyl(p, (x, 0, 1.93), (x, 0, 1.75), 0.008, "iron", 4)
        lump(p, (x, 0, 1.5), (0.11, 0.08, 0.24), "meat", k, 0.15, 2); lump(p, (x + 0.04, -0.03, 1.55), (0.06, 0.04, 0.12), "fat", 10 + k, 0.2, 1)
    return finish(p)

@piece("floor0", (15, 0, 0))
def PK_PotsShelf():
    """a wall shelf with pots and ladles (origin on the wall, the shelf 1.5 m up toward -Y)"""
    p = P("PK_PotsShelf")
    for z in (1.0, 1.6): box(p, (0, -0.18, z), (1.6, 0.36, 0.04), "wood")
    for x in (-0.75, 0.75): box(p, (x, -0.02, 1.3), (0.06, 0.04, 0.8), "wood_dark")
    for k, x in enumerate((-0.5, 0.0, 0.5)):
        cyl(p, (x, -0.18, 1.02), (x, -0.18, 1.02 + 0.15 + k * 0.03), 0.12 - k * 0.015, "iron" if k != 1 else "clay", 12)
    for k, x in enumerate((-0.4, 0.1)): cyl(p, (x, -0.2, 1.62), (x, -0.2, 1.8), 0.07, "clay", 10, 0.05)
    cyl(p, (0.6, -0.05, 1.5), (0.6, -0.05, 1.1), 0.01, "wood", 5); lump(p, (0.6, -0.08, 1.07), (0.05, 0.05, 0.03), "wood", 1, 0.05, 1)
    return finish(p, 0.006)

@piece("floor0", (17, 0, 0))
def PK_KeysBoard():
    """the keys on their hooks on a board (origin on the wall)"""
    p = P("PK_KeysBoard")
    box(p, (0, -0.02, 0), (0.7, 0.04, 0.35), "wood_dark")
    for k, x in enumerate((-0.25, -0.08, 0.09, 0.26)):
        cyl(p, (x, -0.04, 0.08), (x, -0.1, 0.08), 0.008, "iron", 4)
        if k != 2:
            torus(p, (x, -0.09, 0.0), 0.035, 0.007, "brass", 10, 4, rot=(math.radians(90), 0, 0))
            box(p, (x, -0.09, -0.1), (0.015, 0.012, 0.12), "brass"); box(p, (x + 0.02, -0.09, -0.15), (0.03, 0.012, 0.02), "brass")
    return finish(p, 0.004)

# ================================================================ the dishes and the Pit's weapons

@piece("dishes", (0, 0, 0))
def PK_Dish_Stew():
    p = P("PK_Dish_Stew")
    cyl(p, (0, 0, 0), (0, 0, 0.08), 0.09, "clay", 14, 0.15); cyl(p, (0, 0, 0.065), (0, 0, 0.07), 0.145, "stew", 14)
    for k in range(3): lump(p, (math.cos(k * 2) * 0.06, math.sin(k * 2) * 0.06, 0.075), (0.025, 0.025, 0.012), "meat" if k else "onion", k, 0.1, 1)
    return finish(p)

@piece("dishes", (0.6, 0, 0))
def PK_Dish_Bread():
    p = P("PK_Dish_Bread")
    lump(p, (0, 0, 0.06), (0.15, 0.09, 0.06), "bread", 1, 0.05, 2)
    for k in range(3): box(p, (-0.06 + k * 0.06, 0, 0.115), (0.012, 0.11, 0.006), "wood", rot=(0, 0, 0.4))
    return finish(p)

@piece("dishes", (1.2, 0, 0))
def PK_Dish_Meat():
    p = P("PK_Dish_Meat")
    cyl(p, (0, 0, 0), (0, 0, 0.02), 0.16, "wood", 14)
    lump(p, (0, 0, 0.07), (0.1, 0.07, 0.05), "meat", 1, 0.12, 2); _bone(p, (0.06, 0.02, 0.06), (0.17, 0.05, 0.05), 0.012)
    return finish(p)

@piece("dishes", (1.8, 0, 0))
def PK_Dish_Fruit():
    p = P("PK_Dish_Fruit")
    for k, (x, y) in enumerate(((0, 0), (0.08, 0.05), (-0.06, 0.07))):
        lump(p, (x, y, 0.045), (0.045, 0.045, 0.042), "apple", k, 0.05, 2); cyl(p, (x, y, 0.085), (x, y, 0.1), 0.004, "wood_dark", 4)
    return finish(p)

@piece("dishes", (2.4, 0, 0))
def PK_Jug():
    p = P("PK_Jug")
    cyl(p, (0, 0, 0), (0, 0, 0.14), 0.08, "clay", 12, 0.11); cyl(p, (0, 0, 0.14), (0, 0, 0.24), 0.11, "clay", 12, 0.05)
    cyl(p, (0, 0, 0.24), (0, 0, 0.27), 0.05, "clay", 12, 0.055)
    torus(p, (0.1, 0, 0.17), 0.055, 0.012, "clay", 10, 4, rot=(math.radians(90), 0, 0))
    return finish(p)

def _vial(p, key):
    cyl(p, (0, 0, 0), (0, 0, 0.07), 0.035, key, 10); cyl(p, (0, 0, 0.07), (0, 0, 0.1), 0.035, key, 10, 0.012)
    cyl(p, (0, 0, 0.1), (0, 0, 0.125), 0.013, key, 8); cyl(p, (0, 0, 0.12), (0, 0, 0.14), 0.016, "cork", 8)

@piece("dishes", (3.0, 0, 0))
def PK_Vial_Green():
    p = P("PK_Vial_Green"); _vial(p, "glass_green"); return finish(p)

@piece("dishes", (3.4, 0, 0))
def PK_Vial_Red():
    p = P("PK_Vial_Red"); _vial(p, "glass_red"); return finish(p)

@piece("dishes", (4.4, 0, 0))
def PK_Vial_Gold():
    """the pure antidote (2026-11-07): the same little vial, the glass gold and faintly lit"""
    p = P("PK_Vial_Gold"); _vial(p, "glass_gold"); return finish(p)

@piece("dishes", (4.8, 0, 0))
def PK_MossBunch():
    """a fistful of bitter moss torn off a wall, pale tips (2026-11-07)"""
    p = P("PK_MossBunch"); rnd = random.Random(91)
    for k in range(6):
        x, y = rnd.uniform(-0.04, 0.04), rnd.uniform(-0.03, 0.03)
        lump(p, (x, y, 0.025), (0.035, 0.03, 0.025), "moss_bitter", k, 0.3, 1)
        cyl(p, (x, y, 0.035), (x + rnd.uniform(-0.02, 0.02), y + rnd.uniform(-0.02, 0.02), 0.075), 0.004, "moss_tip", 4)
    return finish(p)

@piece("dishes", (3.9, 0, 0))
def PK_Scroll():
    p = P("PK_Scroll")
    cyl(p, (-0.12, 0, 0.025), (0.12, 0, 0.025), 0.025, "paper", 10)
    for x in (-0.125, 0.125): cyl(p, (x - 0.008, 0, 0.025), (x + 0.008, 0, 0.025), 0.03, "wood_dark", 10)
    torus(p, (0.02, 0, 0.025), 0.027, 0.005, "rope", 10, 4, rot=(0, math.radians(90), 0))
    return finish(p)

@piece("dishes", (7.0, 0, 0))
def PK_Dish_Cheese():
    """a wedge of hard cheese, its rind, a few holes"""
    p = P("PK_Dish_Cheese")
    bm = p.bm
    vs = [bm.verts.new(v) for v in ((0, 0, 0), (0.2, -0.07, 0), (0.2, 0.07, 0), (0, 0, 0.09), (0.2, -0.07, 0.09), (0.2, 0.07, 0.09))]
    for f in ((0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)): bm.faces.new([vs[i] for i in f])
    _tag(p, vs, "cheese")
    box(p, (0.205, 0, 0.045), (0.015, 0.15, 0.095), "cheese_rind")
    for k, (x, y, z) in enumerate(((0.08, -0.02, 0.092), (0.14, 0.03, 0.092), (0.12, -0.045, 0.05))):
        lump(p, (x, y, z), (0.012, 0.012, 0.006), "cheese_rind", k, 0.0, 1)
    return finish(p)

@piece("dishes", (7.6, 0, 0))
def PK_Dish_Fish():
    """a salted fish on a board: silver-grey, dry, a crust of salt"""
    p = P("PK_Dish_Fish")
    box(p, (0, 0, 0.01), (0.34, 0.14, 0.02), "wood")
    lump(p, (0, 0, 0.045), (0.12, 0.04, 0.028), "fish_skin", 1, 0.05, 2)
    bm = p.bm
    vs = [bm.verts.new(v) for v in ((-0.11, 0, 0.045), (-0.17, -0.04, 0.05), (-0.17, 0.04, 0.05))]
    bm.faces.new(vs); _tag(p, vs, "fish_skin")
    lump(p, (0.11, 0, 0.045), (0.035, 0.03, 0.024), "fish_skin", 2, 0.05, 1)
    for k in range(9): lump(p, (-0.09 + k * 0.024, ((k * 37) % 5 - 2) * 0.006, 0.068), (0.012, 0.012, 0.004), "salt", 10 + k, 0.15, 1)
    return finish(p)

@piece("dishes", (8.2, 0, 0))
def PK_Dish_Porridge():
    """a wooden bowl of grey porridge, a spoon stood in it"""
    p = P("PK_Dish_Porridge")
    cyl(p, (0, 0, 0), (0, 0, 0.08), 0.08, "wood", 14, 0.14); cyl(p, (0, 0, 0.079), (0, 0, 0.086), 0.133, "porridge", 14)
    lump(p, (0.02, 0.01, 0.088), (0.07, 0.06, 0.014), "porridge", 1, 0.2, 2)
    cyl(p, (0.03, 0.02, 0.06), (0.09, 0.07, 0.2), 0.008, "wood_dark", 5)
    return finish(p)

@piece("dishes", (4.6, 0, 0))
def PK_Shiv():
    """a sliver of iron filed to a point, its grip wrapped in rag (lying along +X)"""
    p = P("PK_Shiv")
    cyl(p, (0, 0, 0.02), (0.12, 0, 0.02), 0.016, "rag", 6)
    cyl(p, (0.12, 0, 0.02), (0.3, 0, 0.02), 0.012, "iron", 4, 0.001)
    return finish(p)

@piece("dishes", (5.2, 0, 0))
def PK_BoneClub():
    p = P("PK_BoneClub")
    cyl(p, (0, 0, 0.03), (0.5, 0, 0.04), 0.022, "bone", 6, 0.032)
    lump(p, (0.52, 0, 0.045), (0.06, 0.05, 0.045), "bone", 1, 0.15, 1); lump(p, (-0.01, 0, 0.03), (0.035, 0.035, 0.03), "bone", 2, 0.1, 1)
    cyl(p, (0.03, 0, 0.03), (0.15, 0, 0.032), 0.028, "rag_grey", 6)
    return finish(p)

@piece("dishes", (6.0, 0, 0))
def PK_ChainWeapon():
    p = P("PK_ChainWeapon")
    cyl(p, (0, 0, 0.025), (0.14, 0, 0.025), 0.022, "rag", 6)
    link_chain(p, (0.16, 0, 0.025), (0.7, 0.08, 0.025), "rust", size=0.03, wire=0.009)
    return finish(p)

# ---------------------------------------------------------------- arms made in the Pit (2026-11-07, the user)

@piece("arms", (0, 6, 0))
def PK_BoneSpear():
    """two long bones lashed end to end, a split bone ground to a point at the tip (lying along +X, ~1.3 m)"""
    p = P("PK_BoneSpear")
    cyl(p, (0, 0, 0.03), (0.68, 0, 0.03), 0.02, "bone", 6, 0.024)
    cyl(p, (0.6, 0, 0.03), (1.12, 0, 0.03), 0.024, "bone", 6, 0.019)
    lump(p, (0.0, 0, 0.03), (0.032, 0.03, 0.03), "bone", 3, 0.12, 1); lump(p, (0.64, 0, 0.03), (0.036, 0.033, 0.033), "bone", 4, 0.12, 1)
    cyl(p, (1.1, 0, 0.03), (1.32, 0, 0.03), 0.026, "bone", 4, 0.002)               # the point
    for x in (0.56, 0.6, 0.64, 0.68, 1.06, 1.1): torus(p, (x, 0, 0.03), 0.027, 0.006, "rope", 8, 4, rot=(0, math.radians(90), 0))
    cyl(p, (0.12, 0, 0.03), (0.34, 0, 0.03), 0.027, "rag", 6)                       # the grip
    return finish(p)

@piece("arms", (1.8, 6, 0))
def PK_ChainFlail():
    """a rag-wrapped stick, a length of chain, a stone tied in rope at its end"""
    p = P("PK_ChainFlail")
    cyl(p, (0, 0, 0.03), (0.32, 0, 0.03), 0.022, "wood_old", 6, 0.02)
    cyl(p, (0.02, 0, 0.03), (0.18, 0, 0.03), 0.027, "rag_grey", 6)
    link_chain(p, (0.34, 0, 0.03), (0.72, 0.06, 0.03), "rust", size=0.028, wire=0.008)
    lump(p, (0.82, 0.08, 0.075), (0.085, 0.075, 0.07), "stone_head", 5, 0.22, 1)
    for r in (0.0, 1.1): torus(p, (0.82, 0.08, 0.075), 0.086, 0.007, "rope", 10, 4, rot=(math.radians(90), r, 0))
    return finish(p)

@piece("arms", (3.0, 6, 0))
def PK_GlassKnife():
    """a long shard of a broken jug's glass, its broad end bound in rag for a grip"""
    p = P("PK_GlassKnife")
    cyl(p, (0, 0, 0.022), (0.12, 0, 0.022), 0.019, "rag", 6)
    vs = []
    pts = [(0.11, -0.03), (0.2, -0.034), (0.29, -0.02), (0.36, 0.0), (0.27, 0.026), (0.16, 0.03), (0.11, 0.028)]
    top = [p.bm.verts.new(Vector((x, y, 0.03))) for x, y in pts]; bot = [p.bm.verts.new(Vector((x, y, 0.014))) for x, y in pts]
    p.bm.faces.new(top); p.bm.faces.new(list(reversed(bot)))
    for i in range(len(pts)): j = (i + 1) % len(pts); p.bm.faces.new((top[i], bot[i], bot[j], top[j]))
    _tag(p, top + bot, "glass_shard")
    return finish(p)

@piece("arms", (4.2, 6, 0))
def PK_PotLid():
    """the dented iron lid of a cook pot, held by its knob: a shield of sorts (lying face up)"""
    p = P("PK_PotLid")
    rnd = random.Random(7); R = 0.2; n = 14
    rim = [p.bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * R, math.sin(2 * math.pi * i / n) * R, 0.012 + rnd.uniform(-0.004, 0.004)))) for i in range(n)]
    mid = [p.bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * R * 0.6, math.sin(2 * math.pi * i / n) * R * 0.6, 0.045 + rnd.uniform(-0.008, 0.004)))) for i in range(n)]
    top = p.bm.verts.new(Vector((0, 0, 0.06)))
    low = [p.bm.verts.new(Vector((v.co.x, v.co.y, 0.0))) for v in rim]
    for i in range(n):
        j = (i + 1) % n
        p.bm.faces.new((rim[i], rim[j], mid[j], mid[i])); p.bm.faces.new((mid[i], mid[j], top))
        p.bm.faces.new((low[j], low[i], rim[i], rim[j]))
    p.bm.faces.new(list(reversed(low)))
    _tag(p, rim + mid + low + [top], "rust")
    lump(p, (0, 0, 0.085), (0.03, 0.03, 0.025), "iron", 6, 0.1, 1)                # the knob
    cyl(p, (0, 0, 0.055), (0, 0, 0.075), 0.014, "iron", 6)
    torus(p, (0, 0, 0.0), 0.14, 0.01, "rag", 12, 4, sz=1.0)                          # a rag strap underneath
    return finish(p)

# ---------------------------------------------------------------- special floors (2026-11-07, the user: about one floor in eight)

@piece("floors", (0, 12, 0))
def PK_FloodWater():
    """knee-deep water over the whole floor round the hole (origin: the floor's middle, the surface 0.32 m up),
    with a gentle swell and straw and splinters floating in it"""
    p = P("PK_FloodWater"); rnd = random.Random(21)
    H = 0.32; edge = 0.25
    xs = [-RH + 0.05 + k * (2 * RH - 0.1) / 24 for k in range(25)]
    def wavy(x, y): return H + 0.02 * math.sin(x * 1.3 + y * 0.7) + 0.012 * math.sin(x * 0.4 - y * 1.9)
    grid = {}
    for i, x in enumerate(xs):
        for j, y in enumerate(xs):
            grid[i, j] = p.bm.verts.new(Vector((x, y, wavy(x, y))))
    for i in range(24):
        for j in range(24):
            cx = (xs[i] + xs[i + 1]) / 2; cy = (xs[j] + xs[j + 1]) / 2
            if abs(cx) < HX + edge and abs(cy) < HZ + edge: continue   # the hole stays open
            p.bm.faces.new((grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]))
    for v in [v for v in grid.values() if not v.link_faces]: p.bm.verts.remove(v)
    _tag(p, [v for v in p.bm.verts], "flood")
    for k in range(14):
        x = rnd.uniform(-RH + 1, RH - 1); y = rnd.uniform(-RH + 1, RH - 1)
        if abs(x) < HX + 1 and abs(y) < HZ + 1: continue
        if k % 2: box(p, (x, y, H + 0.01), (rnd.uniform(0.3, 0.7), 0.06, 0.02), "wood_old", rot=(0, 0, rnd.uniform(0, 3.1)))
        else: lump(p, (x, y, H + 0.01), (0.18, 0.12, 0.015), "straw", k, 0.4, 1, rot=(0, 0, rnd.uniform(0, 3.1)))
    wi = p.keys.index("flood")
    ob = finish(p)
    # an open sheet: the normals recalculated may point down (seen from above it'd vanish), so every water face up
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.material_index == wi and f.normal.z < 0])
    bm.to_mesh(ob.data); bm.free()
    return ob

@piece("floors", (6, 12, 0))
def PK_Rubble():
    """a heap of fallen stone: broken flags and blocks from the ceiling, ~2.6 x 2 m, up to 1.1 m high"""
    p = P("PK_Rubble"); rnd = random.Random(31)
    lump(p, (0, 0, 0.25), (1.2, 0.9, 0.35), "stone_dark", 3, 0.3, 2)
    for k in range(16):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 1.0)
        c = Vector((math.cos(a) * r * 1.2, math.sin(a) * r * 0.9, 0.2 + (1 - r) * 0.55))
        s_ = rnd.uniform(0.18, 0.42)
        box(p, c, (s_ * rnd.uniform(0.8, 1.6), s_, s_ * rnd.uniform(0.5, 0.9)), "stone" if k % 3 else "flag", rot=(rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), rnd.uniform(0, 3.1)))
    for k in range(10):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(1.0, 1.6)
        lump(p, (math.cos(a) * r, math.sin(a) * r * 0.8, 0.04), (0.08, 0.07, 0.05), "stone", 40 + k, 0.3, 1)
    return finish(p)

@piece("floors", (9, 12, 0))
def PK_FallenBlock():
    """one great block come down from the ceiling, cracked, a smaller piece broken off beside it"""
    p = P("PK_FallenBlock")
    box(p, (0, 0, 0.5), (1.6, 1.0, 1.0), "stone", rot=(0.12, -0.08, 0.3))
    box(p, (0.9, 0.5, 0.18), (0.5, 0.4, 0.36), "stone_dark", rot=(0.3, 0.2, 0.8))
    for k in range(5): lump(p, (-0.9 + k * 0.4, -0.7, 0.04), (0.09, 0.08, 0.05), "stone", 50 + k, 0.3, 1)
    return finish(p)

@piece("floors", (12, 12, 0))
def PK_WallCrack():
    """a split in the wall with rubble spilled at its foot (origin on the wall's face at the floor; front -Y)"""
    p = P("PK_WallCrack"); rnd = random.Random(41)
    pts = [(0.0, 0.0), (0.15, 0.6), (-0.1, 1.2), (0.12, 1.9), (-0.05, 2.6), (0.1, 3.3)]
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        cyl(p, (x0, -0.01, z0), (x1, -0.01, z1), 0.07, "soot", 4)
    lump(p, (0, -0.35, 0.12), (0.7, 0.35, 0.2), "stone_dark", 6, 0.35, 2)
    for k in range(7): box(p, (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.7, -0.2), 0.12), (0.2, 0.16, 0.12), "stone", rot=(rnd.uniform(-0.6, 0.6), 0.2, rnd.uniform(0, 3)))
    return finish(p)

@piece("floors", (15, 12, 0))
def PK_Shrine():
    """the prisoners' shrine: flat stones stacked into a table, candles, bones laid as offerings, a figure of rag and
    stick, a cloth hung behind on a bent rod, a mat to kneel on (~1.4 m wide; front -Y)"""
    p = P("PK_Shrine"); rnd = random.Random(51)
    for k, (w, z) in enumerate(((1.4, 0.12), (1.2, 0.36), (1.0, 0.58))):
        box(p, (0, 0, z), (w, 0.6, 0.22), "stone" if k % 2 == 0 else "stone_dark", rot=(0, 0, rnd.uniform(-0.05, 0.05)))
    box(p, (0, 0.05, 0.72), (1.05, 0.55, 0.05), "rag")
    for x in (-0.38, -0.2, 0.32, 0.42):
        h = rnd.uniform(0.07, 0.15); cyl(p, (x, -0.12, 0.74), (x, -0.12, 0.74 + h), 0.018, "wax", 8); _flame(p, (x, -0.12, 0.74 + h), 0.035)
    _bone(p, (-0.15, -0.15, 0.76), (0.12, -0.2, 0.76), 0.016); _skull(p, (0.05, 0.08, 0.745), 0.0, 0.8)
    cyl(p, (0, 0.12, 0.74), (0, 0.12, 1.25), 0.02, "wood_old", 6)
    cyl(p, (-0.14, 0.12, 1.08), (0.14, 0.12, 1.08), 0.016, "wood_old", 6)
    lump(p, (0, 0.12, 1.3), (0.06, 0.06, 0.07), "rag", 2, 0.15, 1)
    cyl(p, (0, 0.12, 0.9), (0, 0.12, 1.15), 0.06, "rag_grey", 6, 0.03)
    cyl(p, (-0.6, 0.32, 0), (-0.6, 0.32, 1.9), 0.02, "rust", 6); cyl(p, (0.6, 0.32, 0), (0.6, 0.32, 1.9), 0.02, "rust", 6)
    cyl(p, (-0.62, 0.32, 1.9), (0.62, 0.32, 1.9), 0.02, "rust", 6)
    box(p, (0, 0.33, 1.35), (1.1, 0.02, 1.05), "blanket")
    for k in range(5): disc(p, (rnd.uniform(-0.7, 0.7), -0.55 + rnd.uniform(-0.1, 0.1), 0), 0.07, 0.05, "wax", 60 + k, 10, 0.3, 0.004)
    lump(p, (0, -0.65, 0.03), (0.45, 0.25, 0.03), "rag", 9, 0.2, 1)
    return finish(p)

def _cage(p, at, hang, door_open=False, bones=True):
    """an iron cage for a man: a ring floor, bars, a domed top on a chain up to `hang` m above its top"""
    at = Vector(at); R = 0.55; Hh = 1.6; n = 12
    torus(p, at + Vector((0, 0, 0.03)), R, 0.025, "rust", 16, 4)
    torus(p, at + Vector((0, 0, Hh)), R, 0.022, "rust", 16, 4)
    disc(p, at + Vector((0, 0, 0.0)), R * 0.95, R * 0.95, "iron", 3, 14, 0.02, 0.02)
    for i in range(n):
        a = 2 * math.pi * i / n
        if door_open and 0 <= i < 3: continue
        b = Vector((math.cos(a) * R, math.sin(a) * R, 0))
        cyl(p, at + b + Vector((0, 0, 0.02)), at + b + Vector((0, 0, Hh)), 0.016, "rust", 4)
        cyl(p, at + b + Vector((0, 0, Hh)), at + Vector((0, 0, Hh + 0.35)), 0.014, "rust", 4)
    torus(p, at + Vector((0, 0, Hh + 0.38)), 0.06, 0.016, "iron", 10, 4, rot=(math.radians(90), 0, 0))
    link_chain(p, at + Vector((0, 0, Hh + 0.45)), at + Vector((0, 0, Hh + 0.4 + hang)), "iron", size=0.05, wire=0.014)
    if door_open:
        for k in range(3):
            a = 2 * math.pi * (k - 0.5) / n + 0.9
            b = Vector((math.cos(a) * R * 1.5, math.sin(a) * R * 1.5, 0))
            cyl(p, at + b + Vector((0, 0, 0.05)), at + b + Vector((0, 0, Hh - 0.05)), 0.016, "rust", 4)
    if bones:
        _skull(p, at + Vector((0.1, -0.1, 0.03)), 0.7, 0.9); _bone(p, at + Vector((-0.3, 0.1, 0.05)), at + Vector((0.2, 0.25, 0.05)), 0.018)
        _bone(p, at + Vector((-0.2, -0.25, 0.05)), at + Vector((0.25, -0.05, 0.06)), 0.016)

@piece("floors", (18, 12, 0))
def PK_HangCage():
    """a hanging cage with what's left of its last tenant; its floor 1.2 m up (origin under it, on the ground)"""
    p = P("PK_HangCage"); _cage(p, (0, 0, 1.2), 2.6)
    return finish(p)

@piece("floors", (20, 12, 0))
def PK_HangCageEmpty():
    """the same cage, empty: a living prisoner stands in it"""
    p = P("PK_HangCageEmpty"); _cage(p, (0, 0, 1.2), 2.6, bones=False)
    return finish(p)

@piece("floors", (22, 12, 0))
def PK_HangCageOpen():
    """the cage once he's let the prisoner out: its door bent wide"""
    p = P("PK_HangCageOpen"); _cage(p, (0, 0, 1.2), 2.6, door_open=True, bones=False)
    return finish(p)

@piece("floors", (24, 12, 0))
def PK_DiaryScratches():
    """the first prisoner's marks in the wall: tallies, lines of crabbed writing and a little stair going down with a
    figure on it (origin on the wall's face; the game puts it 1.2 m up; front -Y; ~1.2 x 0.9 m)"""
    p = P("PK_DiaryScratches"); rnd = random.Random(71)
    for k in range(9):
        x = -0.55 + k * 0.05 + (k // 5) * 0.06
        if k % 5 == 4: cyl(p, (x - 0.22, -0.006, 0.36), (x + 0.02, -0.006, 0.5), 0.006, "scratch", 4)
        else: cyl(p, (x, -0.006, 0.34), (x, -0.006, 0.52), 0.006, "scratch", 4)
    for row in range(5):
        z = 0.22 - row * 0.1; x = -0.55; end = 0.42 - (0.25 if row == 4 else 0.0)
        while x < end:
            w = rnd.uniform(0.02, 0.05); cyl(p, (x, -0.006, z + rnd.uniform(-0.01, 0.01)), (x + w, -0.006, z + rnd.uniform(-0.015, 0.015)), 0.005, "scratch", 4)
            x += w + rnd.uniform(0.01, 0.04)
    for k in range(4):
        cyl(p, (0.36 + k * 0.05, -0.006, 0.5 - k * 0.06), (0.41 + k * 0.05, -0.006, 0.5 - k * 0.06), 0.005, "scratch", 4)
        cyl(p, (0.41 + k * 0.05, -0.006, 0.5 - k * 0.06), (0.41 + k * 0.05, -0.006, 0.44 - k * 0.06), 0.005, "scratch", 4)
    torus(p, (0.38, -0.006, 0.58), 0.02, 0.005, "scratch", 8, 3, rot=(math.radians(90), 0, 0))
    cyl(p, (0.38, -0.006, 0.56), (0.38, -0.006, 0.5), 0.005, "scratch", 4)
    return finish(p)

# ---------------------------------------------------------------- lights in the dark (2026-11-07, the user: "very dark, but
# there could be light on the walls or with the prisoners")

def _clay_lamp(p, at, s=1.0):
    """a pinched clay oil lamp: a squat bowl, a spout, a ring handle at the back, the flame on the spout"""
    at = Vector(at)
    lump(p, at + Vector((0, 0, 0.03 * s)), (0.07 * s, 0.055 * s, 0.03 * s), "clay", 3, 0.08, 2)
    cyl(p, at + Vector((0, -0.05 * s, 0.035 * s)), at + Vector((0, -0.1 * s, 0.045 * s)), 0.016 * s, "clay", 6, 0.012 * s)
    torus(p, at + Vector((0, 0.07 * s, 0.04 * s)), 0.02 * s, 0.006 * s, "clay", 8, 3, rot=(0, math.radians(90), 0))
    disc(p, at + Vector((0, 0, 0.058 * s)), 0.04 * s, 0.03 * s, "soot", 5, 10, 0.2, 0.003)
    _flame(p, (at.x, at.y - 0.1 * s, at.z + 0.045 * s), 0.06 * s)

@piece("lights", (0, 16, 0))
def PK_WallLamp():
    """an iron bracket hammered into the wall with a clay oil lamp on its little shelf, and the soot it has laid on the
    stone above (origin on the wall's face at the bracket's height; the game puts it ~1.7 m up; front -Y)"""
    p = P("PK_WallLamp")
    box(p, (0, -0.01, 0.0), (0.06, 0.02, 0.16), "rust")                                   # the plate on the wall
    for z in (-0.05, 0.05): lump(p, (0, -0.025, z), (0.012, 0.01, 0.012), "iron", 2, 0.1, 1)   # its two spikes
    cyl(p, (0, -0.02, -0.02), (0, -0.2, -0.02), 0.012, "rust", 6)                         # the arm out
    cyl(p, (0, -0.02, 0.06), (0, -0.17, -0.01), 0.008, "rust", 5)                         # its brace
    disc(p, (0, -0.2, -0.015), 0.07, 0.07, "rust", 9, 12, 0.08, 0.01)                     # the shelf
    _clay_lamp(p, (0, -0.19, -0.008), 0.9)
    for k in range(4): lump(p, (0.0, -0.002, 0.12 + k * 0.06), (0.03 + k * 0.012, 0.002, 0.04), "soot", 20 + k, 0.3, 1)   # soot up the stone
    return finish(p)

@piece("lights", (1.5, 16, 0))
def PK_WallFungus():
    """pale shelf fungus growing out of a wet crack in the wall, glowing faintly green-blue (origin on the wall's face
    at the cluster's middle; the game puts it 0.6–1.6 m up; front -Y)"""
    p = P("PK_WallFungus"); rnd = random.Random(81)
    cyl(p, (-0.05, 0.004, -0.25), (0.06, 0.004, 0.28), 0.012, "soot", 4)                # the crack
    for k in range(9):
        x, z = rnd.uniform(-0.18, 0.18), rnd.uniform(-0.22, 0.22); r = rnd.uniform(0.035, 0.075)
        lump(p, (x, -r * 0.7, z), (r, r * 0.8, r * 0.28), "glow_fungus", k, 0.12, 1)
        if rnd.random() < 0.5: lump(p, (x + rnd.uniform(-0.03, 0.03), -0.02, z - 0.04), (0.012, 0.012, 0.03), "moss", 40 + k, 0.2, 1)
    return finish(p)

@piece("lights", (6, 16, 0))
def PK_PlatformLamp():
    """the slab's own lamp (2026-11-07, the user: so you can see what's on it): two iron bars crossed between the four
    chains 3 m up, a ring where they cross, and from it on a short chain an iron cage lantern burning over the food
    (origin: the slab's top middle; the chains stand at x ±1.95, y ±2.75)"""
    p = P("PK_PlatformLamp")
    Z = 3.0; cx, cy = HX - 0.25, HZ - 0.25
    for sx in (-1, 1):
        cyl(p, (-sx * cx, -cy, Z), (sx * cx, cy, Z), 0.028, "rust", 6)                     # a bar, corner to corner
    for sx in (-1, 1):
        for sy in (-1, 1): torus(p, (sx * cx, sy * cy, Z), 0.07, 0.02, "iron", 10, 4)       # its hook round the chain
    torus(p, (0, 0, Z), 0.12, 0.025, "iron", 12, 4)                                          # the ring where they cross
    link_chain(p, (0, 0, Z - 0.05), (0, 0, 2.45), "iron", size=0.06, wire=0.014)            # the lantern's chain
    # the lantern: a cone cap, four bars, a dish at the foot, the flame inside
    cyl(p, (0, 0, 2.42), (0, 0, 2.3), 0.03, "iron", 8, 0.16)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        cyl(p, (math.cos(a) * 0.13, math.sin(a) * 0.13, 2.3), (math.cos(a) * 0.13, math.sin(a) * 0.13, 2.02), 0.012, "iron", 5)
    torus(p, (0, 0, 2.3), 0.13, 0.012, "iron", 12, 4)
    disc(p, (0, 0, 2.0), 0.15, 0.15, "iron", 7, 12, 0.05, 0.02)
    lump(p, (0, 0, 2.05), (0.07, 0.07, 0.03), "clay", 4, 0.08, 2)
    _flame(p, (0, 0, 2.08), 0.13)
    return finish(p)

# ---------------------------------------------------------------- outside the Pit (backlog 57, 2026-11-08: the ride in)

@piece("outside", (0, 30, 0))
def PK_PrisonHouse():
    """the Pit from outside: a squat stone house on a bare hill, nothing more — the shaft is under it (front -Y; ~6 x 5 m,
    3.4 m to the ridge): heavy door banded in iron, one barred window, a slate roof, a short chimney, a lamp bracket,
    the Crown's plaque over the door"""
    p = P("PK_PrisonHouse"); rnd = random.Random(101)
    W, D, H = 6.0, 5.0, 2.6
    box(p, (0, 0, H / 2), (W, D, H), "stone")
    for k in range(18):   # proud stones in the walls
        side = rnd.choice((-1, 1)); along = rnd.uniform(-W / 2 + 0.4, W / 2 - 0.4); z = rnd.uniform(0.3, H - 0.3)
        box(p, (along, side * (D / 2 + 0.03), z), (rnd.uniform(0.4, 0.8), 0.08, rnd.uniform(0.25, 0.4)), "stone_dark")
    box(p, (0, 0, 0.1), (W + 0.3, D + 0.3, 0.2), "stone_dark")   # the plinth
    # the roof: two slate slopes and a ridge
    for sgn in (-1, 1):
        cyl_r = 0.0
        box(p, (0, sgn * D / 4, H + 0.42), (W + 0.5, D / 2 + 0.35, 0.14), "slate", rot=(sgn * -0.32, 0, 0))
    box(p, (0, 0, H + 0.82), (W + 0.5, 0.18, 0.14), "slate")
    box(p, (0, 0, H + 0.38), (W - 0.1, D - 0.4, 0.7), "stone")   # the gable fill
    # the chimney
    box(p, (W / 2 - 1.0, D / 4, H + 0.9), (0.6, 0.6, 1.2), "stone_dark")
    # the door: planks, two iron bands, a ring
    box(p, (0, -D / 2 - 0.02, 1.05), (1.3, 0.12, 2.1), "wood_dark")
    for z in (0.5, 1.6): box(p, (0, -D / 2 - 0.09, z), (1.34, 0.04, 0.12), "iron")
    torus(p, (0.38, -D / 2 - 0.12, 1.05), 0.08, 0.015, "iron", 10, 4, rot=(math.radians(90), 0, 0))
    box(p, (0, -D / 2 - 0.05, 2.2), (1.6, 0.16, 0.18), "stone_dark")   # the lintel
    # the plaque: the Crown's mark
    box(p, (0, -D / 2 - 0.06, 2.45), (0.5, 0.05, 0.3), "brass")
    # one barred window
    box(p, (-1.8, -D / 2 - 0.01, 1.6), (0.7, 0.06, 0.5), "mortar")
    for i in range(4): cyl(p, (-2.07 + i * 0.18, -D / 2 - 0.06, 1.36), (-2.07 + i * 0.18, -D / 2 - 0.06, 1.84), 0.018, "iron", 5)
    # the lamp bracket by the door
    cyl(p, (0.95, -D / 2 - 0.02, 2.0), (0.95, -D / 2 - 0.35, 2.0), 0.02, "iron", 5)
    lump(p, (0.95, -D / 2 - 0.38, 1.88), (0.07, 0.07, 0.1), "iron", 3, 0.1, 1)
    _flame(p, (0.95, -D / 2 - 0.38, 1.86), 0.08)
    # a worn step
    box(p, (0, -D / 2 - 0.45, 0.08), (1.8, 0.7, 0.16), "flag")
    return finish(p)

@piece("outside", (10, 30, 0))
def PK_RoadDirt():
    """a stretch of rutted dirt road, 4 m wide and 12 m long (along Y, tiles end to end), the ruts darker, stones at
    its edges"""
    p = P("PK_RoadDirt"); rnd = random.Random(103)
    box(p, (0, 0, -0.05), (4.0, 12.0, 0.1), "mud")
    for x in (-0.8, 0.8): box(p, (x, 0, 0.002), (0.32, 12.0, 0.02), "soot")
    for k in range(16):
        side = rnd.choice((-1, 1))
        lump(p, (side * rnd.uniform(1.9, 2.3), rnd.uniform(-5.8, 5.8), 0.05), (rnd.uniform(0.12, 0.25), rnd.uniform(0.1, 0.22), 0.08), "stone", k, 0.3, 1)
    return finish(p)

@piece("outside", (16, 30, 0))
def PK_GroundPatch():
    """dry, bare ground round the road, 20 x 20 m, gently uneven"""
    p = P("PK_GroundPatch"); rnd = random.Random(105)
    box(p, (0, 0, -0.08), (20.0, 20.0, 0.1), "grass_dry")
    for k in range(26):
        lump(p, (rnd.uniform(-9, 9), rnd.uniform(-9, 9), 0.0), (rnd.uniform(0.6, 1.6), rnd.uniform(0.6, 1.6), rnd.uniform(0.05, 0.18)), "grass_dry" if k % 3 else "mud", 200 + k, 0.35, 1)
    return finish(p)

@piece("outside", (38, 30, 0))
def PK_Hillock():
    """a low bare hill, ~8 x 6 m, 1.4 m high"""
    p = P("PK_Hillock"); rnd = random.Random(107)
    lump(p, (0, 0, 0.0), (4.0, 3.0, 1.4), "grass_dry", 7, 0.25, 2)
    for k in range(5): lump(p, (rnd.uniform(-2.5, 2.5), rnd.uniform(-1.8, 1.8), rnd.uniform(0.6, 1.0)), (0.3, 0.25, 0.2), "stone", 40 + k, 0.3, 1)
    return finish(p)

@piece("outside", (48, 30, 0))
def PK_DeadTree():
    """a dead tree, bare, ~4 m, a few crooked branches"""
    p = P("PK_DeadTree"); rnd = random.Random(109)
    cyl(p, (0, 0, 0), (0.15, 0.1, 2.6), 0.18, "bark", 7, 0.1)
    cyl(p, (0.15, 0.1, 2.6), (0.05, 0.25, 3.9), 0.1, "bark", 6, 0.04)
    for k in range(6):
        z = rnd.uniform(1.4, 3.4); a = rnd.uniform(0, 6.28); l = rnd.uniform(0.7, 1.4)
        cyl(p, (0.08, 0.1, z), (0.08 + math.cos(a) * l, 0.1 + math.sin(a) * l, z + rnd.uniform(0.3, 0.8)), 0.05, "bark", 5, 0.015)
    lump(p, (0, 0, 0.1), (0.35, 0.35, 0.2), "bark", 3, 0.3, 1)   # the root flare
    return finish(p)

@piece("lights", (9, 16, 0))
def PK_BitterMoss():
    """bitter moss in a wet seam of the wall, the deep floors' cure (2026-11-07): a dark mat with pale seed-tips (origin
    on the wall's face at its middle; the game puts it ~1 m up; front -Y; ~0.8 x 0.6 m)"""
    p = P("PK_BitterMoss"); rnd = random.Random(93)
    cyl(p, (-0.3, 0.004, -0.05), (0.32, 0.004, 0.08), 0.014, "soot", 4)   # the wet seam
    for k in range(30):
        x = rnd.uniform(-0.34, 0.34); z = rnd.uniform(-0.2, 0.2) * (1.0 - abs(x) * 1.2)
        lump(p, (x, -0.03, z), (rnd.uniform(0.07, 0.11), 0.035, rnd.uniform(0.05, 0.08)), "moss_bitter", k, 0.35, 1)
        if k % 2 == 0: cyl(p, (x, -0.05, z), (x + rnd.uniform(-0.03, 0.03), -0.11, z + rnd.uniform(0.0, 0.05)), 0.005, "moss_tip", 4)
    return finish(p)

@piece("lights", (3, 16, 0))
def PK_HandLamp():
    """a prisoner's own little clay lamp, carried by its ring (~0.2 m long)"""
    p = P("PK_HandLamp")
    _clay_lamp(p, (0, 0, 0), 1.25)
    return finish(p)

# ================================================================ build, preview, export

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

def build(names=None):
    for n in (names or PIECES):
        ob = PIECES[n][1](); ob.location = HOME[n]
    return {n: len(bpy.data.objects[n].data.polygons) for n in (names or PIECES)}

def _room(at, solid=False, decor=(), lamp=True, light=(1.0, 0.7, 0.4)):
    """a dressed floor for the review renders (copies placed as the game would)"""
    made = []
    def put(name, loc, rz=0.0):
        src = bpy.data.objects[name]; o = src.copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(at) + Vector(loc); o.rotation_euler = (0, 0, rz); made.append(o); return o
    put("PK_FloorSolid" if solid else "PK_Floor", (0, 0, 0))
    for loc, rz in (((0, RH, 0), 0.0), ((RH, 0, 0), math.radians(90)), ((-RH, 0, 0), math.radians(-90))):
        put("PK_Wall", loc, rz)
    if lamp:
        put("PK_Sconce", (-RH, 1.5, 2.6), math.radians(-90))
        l = bpy.data.objects.new("RoomLamp", bpy.data.lights.new("RoomLamp", 'POINT')); bpy.context.scene.collection.objects.link(l)
        l.location = Vector(at) + Vector((-RH + 0.6, 1.5, 2.7)); l.data.energy = 350; l.data.color = light; made.append(l)
    for name, loc, rz in decor: put(name, loc, rz)
    return made

def render_sheet(group, tag, cam_loc, cam_tgt, res=(1600, 900)):
    sc = bpy.context.scene
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = not (o.name in PIECES and PIECES[o.name][0] == group)
    _shoot(tag, cam_loc, cam_tgt, res)

def _shoot(tag, cam_loc, cam_tgt, res=(1600, 900), lens=32):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = res
    cam = bpy.data.objects.get("PrevCam")
    if cam is None: cam = bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam")); sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.lens = lens; cam.data.clip_end = 400
    cam.location = cam_loc; cam.rotation_euler = (Vector(cam_tgt) - Vector(cam_loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, "pitkit_" + tag + ".png")
    bpy.ops.render.render(write_still=True)

def setup_render():
    sc = bpy.context.scene
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.45, 0.5, 1)
    sun = bpy.data.objects.get("PrevSun")
    if sun is None: sun = bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 3.5
    try: sc.view_settings.view_transform = 'AgX'
    except Exception: pass

def render_cards(group, cols=5, w=420, h=320):
    """each piece of a group alone, framed on its bounds, its name under it; then one sheet (pitkit_<group>.png)"""
    import numpy as np
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = w, h
    cam = bpy.data.objects.get("PrevCam")
    if cam is None: cam = bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam")); sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.lens = 50; cam.data.clip_end = 400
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
        cam.location = c + d * (r * 3.1); cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        lab.data.body = n.replace("PK_", "")
        sc.render.filepath = os.path.join(PREV, "pk_card_" + n + ".png")
        bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
    rows = (len(files) + cols - 1) // cols
    big = np.zeros((rows * h, cols * w, 4), dtype=np.float32); big[..., :3] = 0.18; big[..., 3] = 1
    for k, f in enumerate(files):
        img = bpy.data.images.load(f, check_existing=False)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4); bpy.data.images.remove(img)
        r_, c_ = divmod(k, cols); y0 = (rows - 1 - r_) * h
        big[y0:y0 + h, c_ * w:(c_ + 1) * w] = px
        os.remove(f)
    out = bpy.data.images.new("PKSheet", cols * w, rows * h); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "pitkit_" + group + ".png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    lab.hide_render = True

def render_all():
    setup_render()
    sc = bpy.context.scene
    for g in ("structure", "decor", "zones", "floor0", "dishes"): render_cards(g)
    # two dressed floors, seen as the game's camera sees one (from above, into the room)
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    sun = bpy.data.objects["PrevSun"]; sun.data.energy = 0.25
    sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.03, 0.035, 0.045, 1)
    ledge = _room((0, -60, 0), decor=(("PK_StrawBed", (-5, 4.5, 0), 0.2), ("PK_Bucket", (-5.8, 6.2, 0), 0), ("PK_GameBoard", (4.2, 4.6, 0), 0.3),
                                      ("PK_PebbleAltar", (6.2, 6.2, 0), 0), ("PK_Crate", (3.4, 5.6, 0), 0.4), ("PK_BowlSpoon", (-3.6, 3.8, 0), 1),
                                      ("PK_Candles", (6.3, 3.0, 0), 0), ("PK_Moss", (RH, RH, 0), 0), ("PK_RagBed", (5.0, -1.0, 0), 1.4),
                                      ("PK_WallRing", (-RH, -2.5, 1.5), math.radians(-90)), ("PK_Shackles", (-6.2, -2.4, 0), 0.5),
                                      ("PK_Platform", (0, 0, 0), 0), ("PK_Dish_Stew", (-1, -1.8, 0), 0), ("PK_Dish_Bread", (1, -1.6, 0), 0),
                                      ("PK_Jug", (-1.1, 0.2, 0), 0), ("PK_Vial_Green", (1.0, 0.3, 0), 0), ("PK_Scroll", (0.9, 1.9, 0), 0.4)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o = bpy.data.objects["PK_Chain"].copy(); bpy.context.scene.collection.objects.link(o)
            o.location = Vector((0, -60, 0)) + Vector((sx * 1.95, sy * 2.75, 0.12)); ledge.append(o)
    for o in ledge: o.hide_render = False
    _shoot("room_ledge", (0, -60 - 13.5, 12), (0, -60 + 1.5, 0), (1600, 1000), 26)
    for o in ledge: o.hide_render = True
    hungry = _room((0, -90, 0), lamp=False, decor=(("PK_SheetBody", (-4.6, 4.8, 0), 0.1), ("PK_BloodStain", (-3.6, 3.2, 0), 0), ("PK_DragMarks", (-3.0, 1.0, 0), 0.6),
                                                ("PK_Stakes", (5.6, 6.0, 0), 0), ("PK_BonePile", (5.6, -3.5, 0), 0), ("PK_Bones", (3.6, 3.6, 0), 0.4),
                                                ("PK_LampDying", (4.0, 5.2, 0), 0), ("PK_FoodHeap", (-5.5, -4.6, 0), 0), ("PK_RatHole", (-RH, -1.0, 0), math.radians(-90)),
                                                ("PK_RatNest", (-5.8, -2.0, 0), 0), ("PK_Barricade", (4.8, -5.6, 0), 0.0), ("PK_Skull", (-1.0, 4.4, 0), 2)))
    l = bpy.data.objects.new("DyingLamp", bpy.data.lights.new("DyingLamp", 'POINT')); bpy.context.scene.collection.objects.link(l)
    l.location = (4.15, -90 + 5.2, 0.3); l.data.energy = 25; l.data.color = (1.0, 0.55, 0.25); hungry.append(l)
    for o in hungry: o.hide_render = False
    _shoot("room_hungry", (0, -90 - 13.5, 12), (0, -90 + 1.5, 0), (1600, 1000), 26)
    for o in hungry: o.hide_render = True
    bottom = _room((0, -120, 0), solid=True, lamp=False, decor=(("PK_BlackPool", (-3.5, 3.0, 0), 0.3), ("PK_BlackPool", (3.8, -3.8, 0), 1.2), ("PK_ChainEnd", (-4.5, -4.2, 0), 0),
                                                              ("PK_RestStones", (0, 0, 0), 0), ("PK_GlowFungus", (-6.0, 6.0, 0), 0), ("PK_GlowFungus", (2.0, -5.8, 0), 1),
                                                              ("PK_Belongings", (-1.8, 5.6, 0), 0.3), ("PK_Nest", (4.5, 4.5, 0), 0.5), ("PK_Mushrooms", (6.2, 0.5, 0), 0),
                                                              ("PK_Puddle", (1.0, 3.6, 0), 0)))
    for k, at in enumerate(((-6.0, 6.0, 0.4), (2.0, -5.8, 0.4))):
        l = bpy.data.objects.new("Glow%d" % k, bpy.data.lights.new("Glow%d" % k, 'POINT')); bpy.context.scene.collection.objects.link(l)
        l.location = Vector((0, -120, 0)) + Vector(at); l.data.energy = 30; l.data.color = (0.3, 0.9, 0.7); bottom.append(l)
    for o in bottom: o.hide_render = False
    _shoot("room_bottom", (0, -120 - 13.5, 12), (0, -120 + 1.5, 0), (1600, 1000), 26)
    for o in bottom: o.hide_render = True
    f0 = _room((0, -150, 0), light=(1.0, 0.6, 0.35), decor=(("PK_Oven", (-5.6, -2.4, 0), math.radians(90)), ("PK_Oven", (-5.6, 0.0, 0), math.radians(90)), ("PK_Oven", (-5.6, 2.4, 0), math.radians(90)),
                                                         ("PK_KitchenTable", (-2.6, 5.0, 0), 0), ("PK_GuardTable", (4.6, -4.6, 0), 0), ("PK_ChainMachine", (0, 0, 3.6), 0),
                                                         ("PK_StaffDoor", (3.5, RH - 0.1, 0), 0), ("PK_StaffDoorLeaf", (4.1, RH - 0.1 - 1.3, 0), 0), ("PK_Sacks", (-6.0, 5.6, 0), 0), ("PK_Barrels", (-0.8, 6.2, 0), 0),
                                                         ("PK_HangingMeat", (2.6, 6.2, 0), 0), ("PK_PotsShelf", (-1.0, RH, 0), 0), ("PK_KeysBoard", (RH, -2.0, 1.6), math.radians(90)),
                                                         ("PK_Platform", (0, 0, 0), 0)))
    for o in f0: o.hide_render = False
    _shoot("room_floor0", (0, -150 - 13.5, 12), (0, -150 + 1.5, 0), (1600, 1000), 26)

def export_all():
    os.makedirs(OUT, exist_ok=True)
    for n in PIECES:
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
        print("PITKIT faces", json.dumps(faces))
    if "render" in args: render_all()
    if "export" in args: export_all()
