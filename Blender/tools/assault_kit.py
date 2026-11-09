# Chapter XI, the Assault kit (2026-11-09, the user via the interiors audit): Chapter XI's own pieces, in place of the
# Wildwood kit (Chapter VII), the canopy kit (Chapter X), the Keep's column and the primitive stand-ins in the Jungle, the
# Shore and the Capital. Stylized low-poly, flat shaded (the art rules), real sizes in metres. Built on forest_kit.py's
# helpers. Blender: X right, Y back (front faces -Y = Unity +Z), Z up; origins at the foot.
#   ak_trees   AK_GiantTrunk (10 m of kapok trunk on buttress roots, radius 1: scaled to each tree), AK_GiantCrown,
#              AK_GiantCrownDark, AK_Lianas, AK_StranglerFig (the old giant), AK_RubberTree, AK_Cecropia, AK_Palm
#   ak_under   AK_Monstera, AK_BananaPlant, AK_ElephantEar, AK_Heliconia, AK_Papyrus, AK_Rushes, AK_LotusPads, AK_RotLog,
#              AK_FallenTrunk, AK_BracketFungus, AK_MossRock
#   ak_growth  (drawn instanced: one mesh each) AK_GroundFern, AK_SwampGrass, AK_JungleGrass, AK_LeafLitter, AK_Seedling,
#              AK_PalmSapling, AK_Tuft
#   ak_camp    AK_RuinPillar, AK_RuinStones, AK_RuinBlock, AK_MossMound, AK_RidgeRock, AK_CampRing, AK_SeatLog,
#              AK_Firewood, AK_Cache, AK_FeverLeaf
#   ak_shore   AK_ColdCamp, AK_Shelter, AK_DriftLog, AK_ShoreRock, AK_ShoreLog, AK_Outfall, AK_OldPier
#   ak_ground  AK_MudPatch, AK_RiverReach (40 m of the river, 36 m wide), AK_Sandbank, AK_SwampPool (radius 1: scaled),
#              AK_Island (radius 1: scaled; its shore drops 1.5 m)
#   ak_sewer   AK_SewerTunnel (4 m of the tunnel; the legs overlap at the bends), AK_SewerShaft,
#              AK_SewerEnd, AK_SewerGrate, AK_Valve, AK_PowderKeg, AK_FloodWater (10 x 10 m), AK_StreetDrain
#   ak_capital AK_WaterGate (the portcullis), AK_WardVeil (the Iron Gate's ward), AK_ManaCrystal, AK_WardStone, AK_Winch
# Run: blender -b --factory-startup --python assault_kit.py -- build render   (then: -- export)
import bpy, math, os, random, sys
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forest_kit as fk
from forest_kit import P, box, cyl, lump, disc, blade, finish

ROOT = fk.ROOT
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Assault"
BLEND = ROOT + r"\Blender\AssaultKit.blend"

# (Unity: AssaultKitSetup reads this table's colours)
fk.SPEC.update({
    "kapok": ((0.44, 0.39, 0.32), 0.9), "kapok_dark": ((0.33, 0.29, 0.23), 0.9), "fig": ((0.42, 0.36, 0.28), 0.9),
    "palm_bark": ((0.45, 0.36, 0.25), 0.9), "liana": ((0.24, 0.3, 0.14), 0.9),
    "jleaf": ((0.13, 0.4, 0.15), 0.8), "jleaf_light": ((0.3, 0.56, 0.17), 0.8), "jleaf_dark": ((0.06, 0.22, 0.1), 0.8),
    "jleaf_blue": ((0.1, 0.33, 0.24), 0.8), "palm_leaf": ((0.22, 0.47, 0.16), 0.8), "banana_leaf": ((0.36, 0.6, 0.22), 0.8),
    "heli_red": ((0.85, 0.16, 0.08), 0.6), "heli_gold": ((0.95, 0.72, 0.12), 0.6), "lotus": ((0.95, 0.6, 0.72), 0.7),
    "jgrass": ((0.26, 0.48, 0.15), 0.9), "jsedge": ((0.36, 0.44, 0.18), 0.9), "papyrus": ((0.34, 0.5, 0.16), 0.9),
    "litter": ((0.4, 0.27, 0.13), 0.95), "litter_dark": ((0.25, 0.18, 0.1), 0.95), "jmoss": ((0.16, 0.38, 0.12), 0.95),
    "fungus": ((0.82, 0.6, 0.32), 0.7), "fungus_rim": ((0.95, 0.88, 0.7), 0.7), "rot": ((0.2, 0.14, 0.09), 0.95),
    "ruin": ((0.52, 0.53, 0.45), 0.9), "ruin_dark": ((0.34, 0.36, 0.3), 0.9), "ruin_moss": ((0.27, 0.37, 0.18), 0.9),
    "river_stone": ((0.45, 0.43, 0.38), 0.85), "basalt": ((0.25, 0.25, 0.26), 0.9), "jmud": ((0.24, 0.18, 0.11), 0.85),
    "jmud_wet": ((0.15, 0.11, 0.07), 0.4), "sand": ((0.72, 0.62, 0.42), 0.95), "sand_wet": ((0.5, 0.42, 0.28), 0.8),
    "jwater": ((0.1, 0.17, 0.12), 0.1), "jwater_deep": ((0.05, 0.11, 0.09), 0.08), "foam": ((0.75, 0.78, 0.72), 0.6),
    "oilcloth": ((0.33, 0.36, 0.25), 0.7), "cord": ((0.5, 0.42, 0.3), 0.9), "drift": ((0.52, 0.49, 0.42), 0.95),
    "pier": ((0.3, 0.26, 0.2), 0.9), "teak": ((0.42, 0.26, 0.14), 0.8),
    "brick": ((0.4, 0.24, 0.17), 0.9), "brick_dark": ((0.26, 0.18, 0.14), 0.9), "sewer_stone": ((0.38, 0.37, 0.33), 0.9),
    "slime": ((0.24, 0.3, 0.14), 0.4), "sewer_water": ((0.12, 0.15, 0.09), 0.08), "rust": ((0.38, 0.2, 0.11), 0.7, 0.5),
    "wrought": ((0.17, 0.17, 0.18), 0.5, 0.7), "keg": ((0.45, 0.3, 0.16), 0.85), "powder": ((0.12, 0.12, 0.12), 0.95),
    "cap_stone": ((0.78, 0.72, 0.6), 0.85), "cap_gold": ((0.85, 0.66, 0.28), 0.35, 0.85),
    "ward_rune": ((0.75, 0.5, 1.0), 0.3), "ward_veil": ((0.6, 0.4, 1.0), 0.2), "crystal": ((0.62, 0.38, 0.95), 0.2),
    "ward_stone": ((0.3, 0.28, 0.36), 0.85),
})
NAMES = []

def piece(group, at):
    def deco(fn):
        fk.PIECES[fn.__name__] = (group, fn); fk.HOME[fn.__name__] = Vector(at); NAMES.append(fn.__name__); return fn
    return deco

def leaf(p, base, length, width, yaw, pitch, key, droop=0.25, split=False):
    """a broad leaf: a flat blade out from its stalk, the tip drooping; a split (monstera) leaf comes as two halves"""
    base = Vector(base); d = Vector((math.cos(yaw) * math.cos(pitch), math.sin(yaw) * math.cos(pitch), math.sin(pitch)))
    side = Vector((-math.sin(yaw), math.cos(yaw), 0)) * (width / 2)
    mid = base + d * (length * 0.5); tip = base + d * length + Vector((0, 0, -length * droop))
    mid2 = mid + Vector((0, 0, -length * droop * 0.25))
    if split:
        for s in (-1, 1):
            v = [p.bm.verts.new(base), p.bm.verts.new(mid2 + side * s * 1.0), p.bm.verts.new(mid2 + side * s * 0.25), p.bm.verts.new(tip)]
            p.bm.faces.new((v[0], v[1], v[2])); p.bm.faces.new((v[2], v[1], v[3]))
            fk._tag(p, v, key)
    else:
        v = [p.bm.verts.new(base), p.bm.verts.new(mid2 + side), p.bm.verts.new(tip), p.bm.verts.new(mid2 - side)]
        p.bm.faces.new((v[0], v[1], v[2], v[3])); fk._tag(p, v, key)

def frond(p, base, length, yaw, pitch, key, n=7, w=0.35, droop=0.5):
    """a palm frond: a curving rib with leaflets both sides"""
    base = Vector(base); pts = []
    for i in range(n + 1):
        t = i / n
        pts.append(base + Vector((math.cos(yaw) * length * t, math.sin(yaw) * length * t, math.sin(pitch) * length * t - droop * length * t * t)))
    for i in range(n):
        a, b = pts[i], pts[i + 1]; side = Vector((-math.sin(yaw), math.cos(yaw), 0)) * (w * (1 - i / n * 0.6))
        for s in (-1, 1):
            v = [p.bm.verts.new(a), p.bm.verts.new(b), p.bm.verts.new(b + side * s + Vector((0, 0, -0.12)))]
            p.bm.faces.new(v); fk._tag(p, v, key)

def ring(r, n, off=0.0):
    return [(math.cos(2 * math.pi * i / n + off) * r, math.sin(2 * math.pi * i / n + off) * r) for i in range(n)]

def sheet(p, w, l, key, seed, ripple=0.0, n=6, z=0.0, edge=0.0, cx=0.0):
    """a flat sheet w x l (X x Y), centred, a little rippled; its long edges wavy by 'edge' metres"""
    rnd = random.Random(seed); vs = []
    nx, ny = n, max(2, int(n * l / max(w, 0.1)))
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            x = cx - w / 2 + w * i / nx; y = -l / 2 + l * j / ny
            if i in (0, nx) and edge: x += (1 if i else -1) * rnd.uniform(-edge, edge * 0.3)
            row.append(p.bm.verts.new(Vector((x, y, z + rnd.uniform(-ripple, ripple)))))
        vs.append(row)
    for j in range(ny):
        for i in range(nx): p.bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    fk._tag(p, [v for r in vs for v in r], key)
    return vs

def blob(p, rx, ry, keys, seed, n=20, rough=0.12, rim=(0.0, 0.0), z=0.0):
    """an irregular flat oval (keys[0]) with an optional sloping rim ring (keys[1]): rim = (width, drop)"""
    rnd = random.Random(seed); ks = [1 + rnd.uniform(-rough, rough) for _ in range(n)]
    inner = [p.bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * rx * ks[i], math.sin(2 * math.pi * i / n) * ry * ks[i], z))) for i in range(n)]
    mid = p.bm.verts.new(Vector((0, 0, z)))
    for i in range(n): p.bm.faces.new((mid, inner[i], inner[(i + 1) % n]))
    fk._tag(p, inner + [mid], keys[0])
    if rim[0] > 0:
        outer = [p.bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * (rx * ks[i] + rim[0]), math.sin(2 * math.pi * i / n) * (ry * ks[i] + rim[0]), z - rim[1]))) for i in range(n)]
        for i in range(n):
            j = (i + 1) % n; f = p.bm.faces.new((inner[i], outer[i], outer[j], inner[j])); f.material_index = p.mi(keys[1])

# ================================================================ trees

@piece("ak_trees", (0, 0, 0))
def AK_GiantTrunk():
    p = P("AK_GiantTrunk"); rnd = random.Random(1001)
    cyl(p, (0, 0, -0.1), (0, 0, 10), 1.0, "kapok", 10, 0.9)
    for i in range(6):   # buttress roots: thin tall fins out from the foot
        a = 2 * math.pi * i / 6 + rnd.uniform(-0.2, 0.2); L = rnd.uniform(1.8, 2.5); H = rnd.uniform(0.65, 0.95)   # (the trunk is scaled up about 3x)
        d = Vector((math.cos(a), math.sin(a), 0)); n = Vector((-d.y, d.x, 0)) * 0.12
        a0, a1, a2 = d * 0.8, d * (0.8 + L), d * 0.8 + Vector((0, 0, H))
        v = [p.bm.verts.new(a0 + n), p.bm.verts.new(a1 + n), p.bm.verts.new(a2 + n), p.bm.verts.new(a0 - n), p.bm.verts.new(a1 - n), p.bm.verts.new(a2 - n)]
        p.bm.faces.new((v[0], v[1], v[2])); p.bm.faces.new((v[5], v[4], v[3])); p.bm.faces.new((v[0], v[3], v[4], v[1])); p.bm.faces.new((v[1], v[4], v[5], v[2]))
        fk._tag(p, v, "kapok_dark" if i % 2 else "kapok")
    for i in range(6):   # pale bark bands and moss
        z = rnd.uniform(2, 9); a = rnd.uniform(0, 6.28)
        lump(p, (math.cos(a) * 0.95, math.sin(a) * 0.95, z), (0.35, 0.35, 0.7), "jmoss", 1010 + i, 0.25)
    cyl(p, (0.9, 0.2, 9.6), (1.4, 0.4, 3.0), 0.05, "liana", 4)
    return finish(p)

def _jcrown(p, c, r, keys, seed, n=7):
    rnd = random.Random(seed); c = Vector(c)
    lump(p, c, r, keys[0], seed, 0.15)
    for i in range(n):   # flat-topped layers, like the canopy seen from below
        a = 2 * math.pi * i / n + rnd.uniform(-0.3, 0.3)
        o = Vector((math.cos(a) * r[0] * 0.7, math.sin(a) * r[1] * 0.7, rnd.uniform(-0.3, 0.2) * r[2]))
        s = rnd.uniform(0.45, 0.65)
        lump(p, c + o, (r[0] * s, r[1] * s, r[2] * s * 0.6), keys[i % len(keys)], seed + i + 1, 0.2)

@piece("ak_trees", (6, 0, 0))
def AK_GiantCrown():
    p = P("AK_GiantCrown"); _jcrown(p, (0, 0, 2.5), (8.5, 8.5, 2.6), ("jleaf", "jleaf_light", "jleaf_blue"), 1021, 8)
    for i in range(6): a = i * 1.05; cyl(p, (0, 0, 0), (math.cos(a) * 5, math.sin(a) * 5, 2.2), 0.3, "kapok", 5, 0.1)
    return finish(p)

@piece("ak_trees", (26, 0, 0))
def AK_GiantCrownDark():
    p = P("AK_GiantCrownDark"); _jcrown(p, (0, 0, 2.2), (7.5, 7.5, 2.4), ("jleaf_dark", "jleaf", "jleaf_dark"), 1031, 7)
    for i in range(5): a = i * 1.25; cyl(p, (0, 0, 0), (math.cos(a) * 4.5, math.sin(a) * 4.5, 2.0), 0.28, "kapok_dark", 5, 0.1)
    return finish(p)

@piece("ak_trees", (46, 0, 0))
def AK_Lianas():
    p = P("AK_Lianas"); rnd = random.Random(1041)
    for i in range(4):   # ropes looping down, a few leaves and a flower on each
        x = rnd.uniform(-0.7, 0.7); pts = [(x + math.sin(k * 0.9 + i) * 0.25, rnd.uniform(-0.15, 0.15), 8 - k * 1.6) for k in range(6)]
        for a, b in zip(pts, pts[1:]): cyl(p, a, b, 0.055, "liana", 4)
        for k in range(1, 6): leaf(p, pts[k], 0.35, 0.18, rnd.uniform(0, 6.3), -0.3, "jleaf_light", 0.2)
        lump(p, pts[3], (0.08, 0.08, 0.1), "heli_red", 1050 + i, 0.2)
    return finish(p)

@piece("ak_trees", (52, 0, 0))
def AK_StranglerFig():
    p = P("AK_StranglerFig"); rnd = random.Random(1061)
    for i in range(7):   # a lattice of roots wound round the dead host, a hollow at its heart
        a = 2 * math.pi * i / 7
        b = (math.cos(a) * 2.6, math.sin(a) * 2.6, -0.1); m = (math.cos(a + 0.6) * 1.2, math.sin(a + 0.6) * 1.2, 4.0); t = (math.cos(a + 1.1) * 0.8, math.sin(a + 1.1) * 0.8, 10.0)
        cyl(p, b, m, 0.32, "fig", 6, 0.26); cyl(p, m, t, 0.26, "fig", 6, 0.2)
    cyl(p, (0, 0, 9), (0, 0, 11.5), 1.1, "fig", 8, 0.7)
    for i in range(4):
        a = 2 * math.pi * i / 4 + 0.4; cyl(p, (0, 0, 10.5), (math.cos(a) * 4.5, math.sin(a) * 4.5, 12.6), 0.35, "fig", 5, 0.15)
    for i in range(3): lump(p, (rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(1, 6)), (0.5, 0.5, 0.6), "jmoss", 1070 + i, 0.3)
    _jcrown(p, (0, 0, 12.6), (5.8, 5.8, 2.8), ("jleaf_dark", "jleaf", "jleaf_blue"), 1080, 7)
    return finish(p)

@piece("ak_trees", (62, 0, 0))
def AK_RubberTree():
    p = P("AK_RubberTree"); rnd = random.Random(1091)
    cyl(p, (0, 0, -0.1), (0, 0, 4.6), 0.34, "fig", 7, 0.22)
    for i in range(3): a = 2 * math.pi * i / 3; cyl(p, (0, 0, 0.5), (math.cos(a) * 0.9, math.sin(a) * 0.9, -0.05), 0.16, "fig", 5, 0.06)
    for i in range(3): a = rnd.uniform(0, 6.28); cyl(p, (0, 0, 3.4), (math.cos(a) * 1.8, math.sin(a) * 1.8, 5.4), 0.12, "fig", 5, 0.05)
    _jcrown(p, (0, 0, 6.0), (3.0, 3.0, 1.9), ("jleaf_blue", "jleaf", "jleaf_dark"), 1095, 6)
    return finish(p)

@piece("ak_trees", (70, 0, 0))
def AK_Cecropia():
    p = P("AK_Cecropia"); rnd = random.Random(1101)
    cyl(p, (0, 0, -0.1), (0.1, 0, 5.4), 0.18, "kapok", 6, 0.12)
    for z in (1.2, 2.4, 3.6, 4.6): cyl(p, (0, 0, z), (0, 0, z + 0.06), 0.2, "kapok_dark", 6)   # its ringed stem
    for i in range(5):   # an umbrella of big hand-shaped leaves
        a = 2 * math.pi * i / 5 + 0.2
        cyl(p, (0.1, 0, 5.2), (math.cos(a) * 1.6, math.sin(a) * 1.6, 5.6), 0.06, "kapok", 4, 0.03)
        for k in range(5): leaf(p, (math.cos(a) * 1.6, math.sin(a) * 1.6, 5.6), 1.0, 0.36, a + (k - 2) * 0.45, -0.1, "jleaf_light" if k % 2 else "jleaf", 0.25)
    lump(p, (0.1, 0, 5.4), (0.9, 0.9, 0.35), "jleaf", 1110, 0.2)
    return finish(p)

@piece("ak_trees", (78, 0, 0))
def AK_Palm():
    p = P("AK_Palm"); rnd = random.Random(1121); pts = []
    for k in range(7): t = k / 6; pts.append((math.sin(t * 1.7) * 0.9, 0, t * 8.6))   # a leaning, curving stem
    for k in range(6): cyl(p, pts[k], pts[k + 1], 0.24 - k * 0.015, "palm_bark", 7, 0.24 - (k + 1) * 0.015)
    for k in range(1, 6): cyl(p, pts[k], (pts[k][0], 0, pts[k][2] + 0.08), 0.26 - k * 0.015, "kapok_dark", 7)
    top = pts[-1]
    for i in range(9): frond(p, top, rnd.uniform(3.0, 3.8), 2 * math.pi * i / 9 + rnd.uniform(-0.15, 0.15), 0.5, "palm_leaf" if i % 3 else "jleaf_light", 7, 0.4, 0.35)
    for i in range(4): lump(p, (top[0] + math.cos(i * 1.6) * 0.2, math.sin(i * 1.6) * 0.2, top[2] - 0.25), (0.13, 0.13, 0.15), "palm_bark", 1130 + i, 0.15)
    return finish(p)

# ================================================================ undergrowth

@piece("ak_under", (0, 24, 0))
def AK_Monstera():
    p = P("AK_Monstera"); rnd = random.Random(1201)
    for i in range(7):
        a = 2 * math.pi * i / 7 + rnd.uniform(-0.2, 0.2); L = rnd.uniform(0.35, 0.55)
        e = (math.cos(a) * L, math.sin(a) * L, rnd.uniform(0.35, 0.6))
        cyl(p, (0, 0, 0), e, 0.018, "jleaf", 4)
        leaf(p, e, rnd.uniform(0.45, 0.6), 0.5, a, -0.15, "jleaf" if i % 2 else "jleaf_dark", 0.3, split=True)
    return finish(p)

@piece("ak_under", (5, 24, 0))
def AK_BananaPlant():
    p = P("AK_BananaPlant"); rnd = random.Random(1211)
    for s, (x, y, h) in enumerate(((0, 0, 2.2), (0.9, 0.5, 1.6), (-0.7, 0.6, 1.3))):   # a clump of stems
        cyl(p, (x, y, 0), (x, y, h), 0.13, "banana_leaf", 7, 0.09)
        for i in range(6):
            a = 2 * math.pi * i / 6 + s; leaf(p, (x, y, h), rnd.uniform(1.4, 1.9), 0.55, a, 0.5, "banana_leaf" if i % 2 else "jleaf_light", 0.55)
    return finish(p)

@piece("ak_under", (11, 24, 0))
def AK_ElephantEar():
    p = P("AK_ElephantEar"); rnd = random.Random(1221)
    for i in range(6):
        a = 2 * math.pi * i / 6 + rnd.uniform(-0.2, 0.2); h = rnd.uniform(0.6, 1.0)
        e = (math.cos(a) * 0.35, math.sin(a) * 0.35, h); cyl(p, (0, 0, 0), e, 0.025, "jleaf_light", 4)
        leaf(p, e, rnd.uniform(0.6, 0.85), 0.7, a, -0.05, "jleaf" if i % 2 else "jleaf_blue", 0.35)
    return finish(p)

@piece("ak_under", (16, 24, 0))
def AK_Heliconia():
    p = P("AK_Heliconia"); rnd = random.Random(1231)
    for i in range(7):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 0.4); x, y = math.cos(a) * r, math.sin(a) * r; h = rnd.uniform(0.9, 1.5)
        cyl(p, (x, y, 0), (x, y, h), 0.02, "jleaf", 4)
        leaf(p, (x, y, h * 0.5), 0.7, 0.22, rnd.uniform(0, 6.3), 0.7, "jleaf_light", 0.4)
        if i % 2 == 0:   # the lobster-claw flowers, red and gold, hanging in a zigzag
            for k in range(4): box(p, (x + (0.06 if k % 2 else -0.06), y, h - 0.12 * k), (0.14, 0.05, 0.08), "heli_red" if k < 3 else "heli_gold", (0, (0.5 if k % 2 else -0.5), 0))
    return finish(p)

@piece("ak_under", (21, 24, 0))
def AK_Papyrus():
    p = P("AK_Papyrus"); rnd = random.Random(1241)
    for i in range(14):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 0.55); x, y = math.cos(a) * r, math.sin(a) * r; h = rnd.uniform(1.3, 2.1)
        tx, ty = x + rnd.uniform(-0.2, 0.2), y + rnd.uniform(-0.2, 0.2)
        cyl(p, (x, y, 0), (tx, ty, h), 0.016, "papyrus", 4)
        for k in range(6): blade(p, (tx, ty, h), 0.32, 0.03, 0.3, 2 * math.pi * k / 6, "papyrus")   # the starburst head
    return finish(p)

@piece("ak_under", (26, 24, 0))
def AK_Rushes():
    p = P("AK_Rushes"); rnd = random.Random(1251)
    for i in range(30):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 0.5)
        blade(p, (math.cos(a) * r, math.sin(a) * r, 0), rnd.uniform(0.9, 1.4), 0.05, rnd.uniform(0.15, 0.4), rnd.uniform(0, 6.3), "jsedge" if i % 3 else "papyrus")
    for i in range(4):   # brown seed tufts
        a = rnd.uniform(0, 6.28); x, y = math.cos(a) * 0.3, math.sin(a) * 0.3
        cyl(p, (x, y, 0), (x, y, 1.3), 0.012, "jsedge", 4); lump(p, (x, y, 1.33), (0.05, 0.05, 0.08), "litter", 1260 + i, 0.2)
    return finish(p)

@piece("ak_under", (31, 24, 0))
def AK_LotusPads():
    p = P("AK_LotusPads"); rnd = random.Random(1271)
    for i in range(8):
        x, y = rnd.uniform(-1.3, 1.3), rnd.uniform(-1.3, 1.3)
        disc(p, (x, y, 0.03), rnd.uniform(0.25, 0.42), rnd.uniform(0.25, 0.42), "jleaf_blue" if i % 2 else "jleaf", 1272 + i, 10, 0.06, 0.0)
    for k, (x, y) in enumerate(((0.3, 0.2), (-0.6, -0.4))):
        cyl(p, (x, y, 0), (x, y, 0.25), 0.015, "jleaf", 4)
        for j in range(6): blade(p, (x, y, 0.22), 0.16, 0.08, 0.1, 2 * math.pi * j / 6, "lotus")
        lump(p, (x, y, 0.27), (0.04, 0.04, 0.04), "heli_gold", 1290 + k, 0.1)
    return finish(p)

@piece("ak_under", (36, 24, 0))
def AK_RotLog():
    """a fallen trunk gone soft, hollow: the open end at -X"""
    p = P("AK_RotLog"); rnd = random.Random(1301)
    n = 10; R, r = 0.9, 0.6; L = 4.4; outer, inner = [], []
    for end in (0, 1):
        x = -L / 2 + end * L
        outer.append([p.bm.verts.new(Vector((x, math.cos(2 * math.pi * i / n) * R * (1 + rnd.uniform(-0.06, 0.06)), 0.85 + math.sin(2 * math.pi * i / n) * R))) for i in range(n)])
        inner.append([p.bm.verts.new(Vector((x, math.cos(2 * math.pi * i / n) * r, 0.85 + math.sin(2 * math.pi * i / n) * r))) for i in range(n)])
    for i in range(n):
        j = (i + 1) % n
        p.bm.faces.new((outer[0][i], outer[0][j], outer[1][j], outer[1][i])); p.bm.faces.new((inner[0][j], inner[0][i], inner[1][i], inner[1][j]))
        p.bm.faces.new((outer[0][j], outer[0][i], inner[0][i], inner[0][j]))
    fk._tag(p, [v for rg in outer for v in rg], "kapok_dark"); fk._tag(p, [v for rg in inner for v in rg], "rot")
    cyl(p, (L / 2 - 0.25, 0, 0.85), (L / 2 - 0.02, 0, 0.85), r * 1.02, "rot", n)
    for i in range(4): lump(p, (rnd.uniform(-1.6, 1.6), rnd.uniform(-0.3, 0.3), 1.65), (0.5, 0.35, 0.1), "jmoss", 1310 + i, 0.3)
    for i in range(3): box(p, (rnd.uniform(-1.5, 1.5), -0.9, rnd.uniform(0.6, 1.2)), (0.28, 0.2, 0.04), "fungus", (0, 0, rnd.uniform(-0.3, 0.3)))
    leaf(p, (1.2, 0, 1.7), 0.5, 0.4, 0.5, 0.3, "jleaf", 0.3, split=True)
    return finish(p)

@piece("ak_under", (42, 24, 0))
def AK_FallenTrunk():
    p = P("AK_FallenTrunk"); rnd = random.Random(1321)
    cyl(p, (-2.6, 0, 0.42), (2.6, 0.25, 0.36), 0.44, "kapok", 8, 0.36)
    disc(p, (-2.62, 0, 0.42), 0.42, 0.42, "rot", 1322, 8, 0.03, 0.0)
    for i in range(2): a = rnd.uniform(-0.6, 0.6); cyl(p, (2.4, 0.2, 0.5), (3.4, 0.2 + a, 1.2), 0.1, "kapok_dark", 5, 0.03)
    for i in range(4): lump(p, (rnd.uniform(-2, 2), rnd.uniform(-0.15, 0.25), 0.78), (0.45, 0.32, 0.1), "jmoss", 1330 + i, 0.3)
    leaf(p, (0.4, 0, 0.8), 0.45, 0.3, 1.2, 0.4, "jleaf_light", 0.3); leaf(p, (-1.2, 0.1, 0.8), 0.4, 0.3, 2.4, 0.4, "jleaf", 0.3)
    return finish(p)

@piece("ak_under", (49, 24, 0))
def AK_BracketFungus():
    p = P("AK_BracketFungus"); rnd = random.Random(1341)
    cyl(p, (0, 0, -0.05), (0, 0, 0.4), 0.28, "rot", 8, 0.25)
    disc(p, (0, 0, 0.4), 0.26, 0.26, "litter_dark", 1342, 8, 0.05, 0.0)
    for i in range(6):   # shelf fungi round the rotten stump
        a = rnd.uniform(0, 6.28); z = rnd.uniform(0.06, 0.34)
        cyl(p, (math.cos(a) * 0.28, math.sin(a) * 0.28, z), (math.cos(a) * 0.28, math.sin(a) * 0.28, z + 0.03), rnd.uniform(0.09, 0.15), "fungus" if i % 2 else "fungus_rim", 7)
    return finish(p)

@piece("ak_under", (53, 24, 0))
def AK_MossRock():
    p = P("AK_MossRock"); lump(p, (0, 0, 0.35), (0.85, 0.7, 0.5), "basalt", 1351, 0.22)
    lump(p, (0.1, 0.05, 0.72), (0.65, 0.5, 0.16), "jmoss", 1352, 0.25)
    leaf(p, (-0.6, -0.3, 0.1), 0.4, 0.25, 3.6, 0.5, "jleaf", 0.3)
    return finish(p)

# ================================================================ the ground's growth (instanced)

@piece("ak_growth", (0, 48, 0))
def AK_GroundFern():
    p = P("AK_GroundFern"); rnd = random.Random(1401)
    for i in range(10):
        a = 2 * math.pi * i / 10 + rnd.uniform(-0.2, 0.2)
        blade(p, (0, 0, 0.02), rnd.uniform(0.6, 1.0), 0.28, rnd.uniform(0.55, 0.8), a, "jleaf" if i % 3 else "jleaf_light")
    return finish(p)

@piece("ak_growth", (4, 48, 0))
def AK_SwampGrass():
    p = P("AK_SwampGrass"); lump(p, (0, 0, 0.05), (0.32, 0.32, 0.1), "jmud", 1411, 0.25, 1)
    fk._blades(p, 40, 0.32, 0.5, 0.95, 0.045, 0.25, ("jsedge", "jsedge", "jgrass"), 1412, arch=0.5); return finish(p)

@piece("ak_growth", (8, 48, 0))
def AK_JungleGrass():
    p = P("AK_JungleGrass"); fk._blades(p, 44, 0.6, 0.5, 1.1, 0.07, 0.35, ("jgrass", "jleaf_light", "jgrass"), 1421, arch=0.3); return finish(p)

@piece("ak_growth", (12, 48, 0))
def AK_LeafLitter():
    p = P("AK_LeafLitter"); rnd = random.Random(1431)
    disc(p, (0, 0, 0.0), 1.0, 0.8, "litter_dark", 1432, 14, 0.3, 0.015)
    for i in range(12):
        x, y = rnd.uniform(-0.75, 0.75), rnd.uniform(-0.6, 0.6)
        disc(p, (x, y, 0.025), 0.1, 0.05, ("litter", "jmoss", "litter_dark")[i % 3], 1433 + i, 5, 0.1, 0.0)
    return finish(p)

@piece("ak_growth", (16, 48, 0))
def AK_Seedling():
    p = P("AK_Seedling"); rnd = random.Random(1451)
    cyl(p, (0, 0, -0.02), (0, 0, 0.45), 0.015, "jleaf", 4)
    for i in range(5): leaf(p, (0, 0, 0.2 + i * 0.06), 0.28, 0.16, 2 * math.pi * i / 5 + rnd.uniform(-0.2, 0.2), 0.2, "jleaf_blue" if i % 2 else "jleaf", 0.25)
    return finish(p)

@piece("ak_growth", (20, 48, 0))
def AK_PalmSapling():
    p = P("AK_PalmSapling"); rnd = random.Random(1461)
    cyl(p, (0, 0, -0.05), (0.04, 0, 0.7), 0.04, "palm_bark", 5, 0.03)
    for i in range(6): frond(p, (0.04, 0, 0.7), rnd.uniform(0.7, 0.9), 2 * math.pi * i / 6, 0.6, "palm_leaf", 4, 0.13, 0.5)
    return finish(p)

@piece("ak_growth", (24, 48, 0))
def AK_Tuft():
    p = P("AK_Tuft"); fk._blades(p, 32, 0.35, 0.25, 0.55, 0.05, 0.2, ("jgrass", "jgrass", "jsedge"), 1471); return finish(p)

# ================================================================ ruins and camps

@piece("ak_camp", (0, 72, 0))
def AK_RuinPillar():
    """a carved pillar of the old people (4.6 m): a stepped base, faces cut in its shaft, a cracked capital"""
    p = P("AK_RuinPillar"); rnd = random.Random(1501)
    box(p, (0, 0, 0.2), (1.3, 1.3, 0.4), "ruin_dark"); box(p, (0, 0, 0.5), (1.05, 1.05, 0.2), "ruin")
    for k in range(5):
        z = 0.6 + k * 0.72; box(p, (rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03), z + 0.36), (0.8, 0.8, 0.7), "ruin" if k % 2 else "ruin_dark", (0, 0, rnd.uniform(-0.06, 0.06)))
    for s in range(4):   # a face on each side of the third drum
        a = s * math.pi / 2; d = Vector((math.cos(a), math.sin(a), 0)) * 0.41
        box(p, (d.x, d.y, 2.3), (0.36 if s % 2 == 0 else 0.05, 0.05 if s % 2 == 0 else 0.36, 0.08), "ruin_dark")
        box(p, (d.x * 1.01, d.y * 1.01, 2.1), (0.12 if s % 2 == 0 else 0.05, 0.05 if s % 2 == 0 else 0.12, 0.18), "ruin_dark")
    box(p, (0, 0, 4.35), (1.2, 1.2, 0.35), "ruin"); box(p, (0.15, 0.1, 4.6), (0.9, 0.9, 0.15), "ruin_dark", (0, 0.08, 0.2))
    for i in range(3): lump(p, (rnd.uniform(-0.4, 0.4), -0.42, rnd.uniform(0.6, 3.8)), (0.28, 0.08, 0.35), "ruin_moss", 1510 + i, 0.3)
    cyl(p, (0.42, 0.3, 4.5), (0.5, 0.35, 1.0), 0.04, "liana", 4)
    return finish(p)

@piece("ak_camp", (5, 72, 0))
def AK_RuinStones():
    p = P("AK_RuinStones"); rnd = random.Random(1521)
    for i in range(6):   # fallen blocks, square-cut but worn
        box(p, (rnd.uniform(-0.8, 0.8), rnd.uniform(-0.8, 0.8), 0.12), (rnd.uniform(0.3, 0.5), rnd.uniform(0.25, 0.4), 0.24), "ruin" if i % 2 else "ruin_dark", (rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), rnd.uniform(0, 3)))
    lump(p, (0.2, -0.3, 0.26), (0.2, 0.15, 0.05), "ruin_moss", 1530, 0.3)
    return finish(p)

@piece("ak_camp", (10, 72, 0))
def AK_RuinBlock():
    p = P("AK_RuinBlock"); rnd = random.Random(1541)
    box(p, (0, 0, 0.9), (3.4, 2.6, 1.8), "ruin", (0, 0.06, 0.1)); box(p, (0.3, 0.2, 2.0), (2.6, 2.0, 0.5), "ruin_dark", (0.05, 0, 0.3))
    for k in range(3): box(p, (-0.8 + k * 0.8, -1.32, 1.0), (0.5, 0.06, 0.9), "ruin_dark")   # glyph panels
    lump(p, (0.3, 0.2, 2.35), (1.5, 1.1, 0.3), "ruin_moss", 1542, 0.2)
    cyl(p, (1.6, -1.2, 1.9), (1.8, -1.4, 0.2), 0.05, "liana", 4)
    return finish(p)

@piece("ak_camp", (16, 72, 0))
def AK_MossMound():
    p = P("AK_MossMound"); rnd = random.Random(1551)
    disc(p, (0, 0, 0.0), 1.0, 0.8, "jmoss", 1552, 14, 0.3, 0.02)
    for i in range(6): lump(p, (rnd.uniform(-0.7, 0.7), rnd.uniform(-0.5, 0.5), 0.05), (0.2, 0.16, 0.08), ("jmoss", "ruin_moss")[i % 2], 1553 + i, 0.3, 1)
    for i in range(2): box(p, (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.4, 0.4), 0.08), (0.3, 0.2, 0.14), "ruin_dark", (0, 0, rnd.uniform(0, 3)))
    return finish(p)

@piece("ak_camp", (22, 72, 0))
def AK_RidgeRock():
    """the ridge's outcrop of dark basalt, 14 m wide, 7 m high, ferns in its ledges"""
    p = P("AK_RidgeRock"); rnd = random.Random(1561)
    for i in range(8):   # columns of basalt, stepped
        a = math.pi * (0.1 + 0.8 * i / 7); x = math.cos(a) * 5.5; y = 1.5 + math.sin(a) * 2.5; h = rnd.uniform(3.5, 7.0)
        cyl(p, (x, y, -0.2), (x, y, h), 1.3, "basalt", 6)
        cyl(p, (x, y, h), (x, y, h + 0.15), 1.3, "jmoss", 6)
    lump(p, (0, 2.6, 2.4), (4.5, 2.8, 2.6), "basalt", 1570, 0.15)
    for i in range(6): leaf(p, (rnd.uniform(-5, 5), rnd.uniform(0.2, 1.0), rnd.uniform(1, 4)), 0.6, 0.35, -1.57 + rnd.uniform(-0.6, 0.6), 0.3, "jleaf", 0.3)
    return finish(p)

@piece("ak_camp", (32, 72, 0))
def AK_CampRing():
    """river stones round a cook fire's ashes, a forked spit over it"""
    p = P("AK_CampRing"); rnd = random.Random(1581)
    for i in range(9):
        a = 2 * math.pi * i / 9; lump(p, (math.cos(a) * 0.7, math.sin(a) * 0.7, 0.1), (0.2, 0.15, 0.12), "river_stone", 1582 + i, 0.2)
    disc(p, (0, 0, 0), 0.55, 0.55, "ash", 1595, 10, 0.1, 0.01)
    for i in range(3): a = i * 2.1; cyl(p, (math.cos(a) * 0.4, math.sin(a) * 0.4, 0.05), (-math.cos(a) * 0.15, -math.sin(a) * 0.15, 0.2), 0.05, "char", 5)
    for s in (-1, 1): cyl(p, (s * 0.85, 0, 0), (s * 0.8, 0, 0.75), 0.03, "palm_bark", 4); cyl(p, (s * 0.8, 0, 0.75), (s * 0.9, 0, 0.88), 0.02, "palm_bark", 4)
    cyl(p, (-0.95, 0, 0.78), (0.95, 0, 0.78), 0.02, "palm_bark", 4)
    leaf(p, (1.1, 0.4, 0.02), 0.6, 0.35, 0.6, 0.0, "banana_leaf", 0.0)   # a leaf for a plate
    return finish(p)

@piece("ak_camp", (37, 72, 0))
def AK_SeatLog():
    p = P("AK_SeatLog"); rnd = random.Random(1601)
    cyl(p, (-1.4, 0, 0.3), (1.4, 0.1, 0.28), 0.3, "palm_bark", 8, 0.27)
    box(p, (0, 0.05, 0.56), (2.4, 0.3, 0.05), "teak")   # the top cut flat to sit on
    for x in (-1.42, 1.42): disc(p, (x, 0.05 * (x > 0), 0.3), 0.28, 0.28, "rot", 1602 + int(x), 8, 0.02, 0.0)
    return finish(p)

@piece("ak_camp", (42, 72, 0))
def AK_Firewood():
    p = P("AK_Firewood"); rnd = random.Random(1611)
    for i in range(7):   # split wood leant in a cone, bound with a cord, a palm leaf over it against the rain
        a = 2 * math.pi * i / 7; cyl(p, (math.cos(a) * 0.5, math.sin(a) * 0.5, 0), (math.cos(a) * 0.08, math.sin(a) * 0.08, 1.0), 0.06, "kapok_dark" if i % 2 else "teak", 5)
    cyl(p, (0, 0, 0.55), (0, 0, 0.62), 0.3, "cord", 8)
    frond(p, (0, 0, 1.0), 1.2, 0.4, 0.3, "palm_leaf", 5, 0.3, 0.6)
    return finish(p)

@piece("ak_camp", (47, 72, 0))
def AK_Cache():
    """an old teak chest bound in green copper, its lid rotted at one corner"""
    p = P("AK_Cache")
    box(p, (0, 0, 0.27), (0.95, 0.6, 0.5), "teak"); box(p, (0.05, 0, 0.57), (0.85, 0.62, 0.1), "rot", (0, 0.05, 0))
    for x in (-0.35, 0.35): box(p, (x, 0, 0.3), (0.06, 0.63, 0.56), "liana")
    box(p, (0, -0.31, 0.42), (0.12, 0.03, 0.14), "cap_gold")
    lump(p, (-0.3, 0.1, 0.62), (0.25, 0.2, 0.05), "jmoss", 1621, 0.3)
    return finish(p)

@piece("ak_camp", (51, 72, 0))
def AK_FeverLeaf():
    """the furred fever leaf Nyx showed them: grey-green, velvety, with a pale vein"""
    p = P("AK_FeverLeaf"); rnd = random.Random(1631)
    for i in range(6):
        a = 2 * math.pi * i / 6 + rnd.uniform(-0.2, 0.2); leaf(p, (0, 0, 0.12), rnd.uniform(0.3, 0.42), 0.2, a, 0.35, "jsedge", 0.35)
        cyl(p, (0, 0, 0.12), (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.2), 0.008, "fungus_rim", 3)
    cyl(p, (0, 0, 0), (0, 0, 0.14), 0.02, "jleaf", 4)
    return finish(p)

# ================================================================ the shore

@piece("ak_shore", (0, 96, 0))
def AK_ColdCamp():
    """no fire: a ring of flat shore stones, a tarp to sit on, the packs"""
    p = P("AK_ColdCamp"); rnd = random.Random(1701)
    for i in range(7): a = 2 * math.pi * i / 7; lump(p, (math.cos(a) * 0.8, math.sin(a) * 0.8, 0.07), (0.25, 0.2, 0.09), "river_stone", 1702 + i, 0.2)
    box(p, (0, 0, 0.02), (1.1, 0.9, 0.03), "oilcloth", (0, 0, 0.3))
    for i, (x, y) in enumerate(((0.3, 0.2), (-0.3, -0.15))): box(p, (x, y, 0.2), (0.35, 0.25, 0.36), "canvas", (0, 0, i)); box(p, (x, y, 0.4), (0.3, 0.2, 0.05), "cord", (0, 0, i))
    return finish(p)

@piece("ak_shore", (5, 96, 0))
def AK_Shelter():
    """a lean-to of oilcloth on a pole and two stakes, open at -Y, reeds piled on top for cover"""
    p = P("AK_Shelter"); rnd = random.Random(1711)
    for x in (-1.3, 1.3): cyl(p, (x, 0.9, 0), (x, 0.9, 1.2), 0.05, "palm_bark", 5)
    cyl(p, (-1.5, 0.9, 1.2), (1.5, 0.9, 1.2), 0.045, "palm_bark", 5)
    box(p, (0, 0.25, 0.6), (2.8, 0.04, 1.8), "oilcloth", (math.radians(-47), 0, 0))
    for i in range(8): blade(p, (rnd.uniform(-1.3, 1.3), rnd.uniform(-0.3, 0.6), rnd.uniform(0.4, 1.1)), 0.9, 0.05, 0.6, rnd.uniform(-2, -1), "papyrus")
    box(p, (0, 0.5, 0.04), (1.8, 0.8, 0.06), "blanket")
    for x in (-1.4, 1.4): cyl(p, (x, -0.5, 0.0), (x, 0.1, 0.62), 0.008, "cord", 3)
    return finish(p)

@piece("ak_shore", (10, 96, 0))
def AK_DriftLog():
    p = P("AK_DriftLog"); rnd = random.Random(1721)
    cyl(p, (-2.0, 0, 0.3), (2.0, 0.2, 0.26), 0.32, "drift", 7, 0.26)
    for i in range(3): a = rnd.uniform(-1, 1); cyl(p, (-1.9, 0, 0.35), (-2.6, a * 0.6, 0.2 + abs(a) * 0.4), 0.08, "drift", 4, 0.03)   # a root plate
    cyl(p, (1.0, 0.1, 0.5), (1.5, -0.5, 1.1), 0.05, "drift", 4, 0.02)
    return finish(p)

@piece("ak_shore", (16, 96, 0))
def AK_ShoreRock():
    p = P("AK_ShoreRock"); lump(p, (0, 0, 0.9), (1.9, 1.5, 1.2), "river_stone", 1731, 0.18)
    lump(p, (0.4, 0.2, 1.9), (1.0, 0.8, 0.3), "basalt", 1732, 0.2)
    lump(p, (-1.4, -0.6, 0.15), (0.8, 0.6, 0.2), "sand_wet", 1733, 0.2)
    return finish(p)

@piece("ak_shore", (22, 96, 0))
def AK_ShoreLog():
    p = P("AK_ShoreLog"); cyl(p, (-2.4, 0, 0.36), (2.4, 0.15, 0.32), 0.38, "drift", 8, 0.32)
    disc(p, (-2.42, 0, 0.36), 0.36, 0.36, "pier", 1741, 8, 0.02, 0.0)
    for i in range(5): blade(p, (random.Random(1742 + i).uniform(-2, 2), -0.45, 0), 0.7, 0.05, 0.2, -1.2, "papyrus")
    return finish(p)

@piece("ak_shore", (28, 96, 0))
def AK_Outfall():
    """where the Capital's drains come out under the lake: a dressed-stone arch on the mud (along Y), a rusted grille"""
    p = P("AK_Outfall"); L = 3.0
    for x in (-1.1, 1.1): box(p, (x, 0, 0.55), (0.55, L, 1.4), "cap_stone")
    _vault(p, -1.35, 1.35, 1.25, 0.65, L, "cap_stone", 7, 0.32, 0.0, "sewer_stone")
    box(p, (0, -L / 2 - 0.05, 2.05), (3.0, 0.35, 0.35), "cap_gold")   # the Crown's gilt string course, even down here
    for i in range(5): cyl(p, (-0.6 + i * 0.3, -L / 2 + 0.1, 0.0), (-0.6 + i * 0.3, -L / 2 + 0.1, 1.6), 0.035, "rust", 5)
    disc(p, (0, 0, 0.0), 0.75, L / 2, "sewer_water", 1751, 8, 0.0, 0.03)
    lump(p, (0.5, -1.2, 0.5), (0.5, 0.1, 0.4), "slime", 1752, 0.3)
    return finish(p)

@piece("ak_shore", (34, 96, 0))
def AK_OldPier():
    """3 m of a rotting fishermen's pier (along Y), on crooked piles"""
    p = P("AK_OldPier"); rnd = random.Random(1761)
    for i in range(9):
        if i == 5: continue   # a plank gone
        box(p, (rnd.uniform(-0.05, 0.05), -1.33 + i * 0.33, 0.45), (1.6, 0.28, 0.06), "pier" if i % 2 else "drift", (0, rnd.uniform(-0.04, 0.04), rnd.uniform(-0.05, 0.05)))
    for x in (-0.7, 0.7): box(p, (x, 0, 0.38), (0.12, 3.0, 0.12), "pier")
    for x in (-0.75, 0.75):
        for y in (-1.3, 1.3): cyl(p, (x, y, -0.6), (x + rnd.uniform(-0.08, 0.08), y, 0.55), 0.09, "pier", 6)
    cyl(p, (0.75, 1.3, 0.3), (0.75, 1.3, 0.42), 0.12, "cord", 6)
    return finish(p)

# ================================================================ ground surfaces

@piece("ak_ground", (0, 120, 0))
def AK_MudPatch():
    """5 x 3.5 m of trodden mud with puddles: laid along trails, overlapping"""
    p = P("AK_MudPatch"); rnd = random.Random(1801)
    blob(p, 2.6, 1.8, ("jmud", "jmud"), 1802, 18, 0.18, (0.0, 0.0), 0.0)
    for i in range(3): disc(p, (rnd.uniform(-1.4, 1.4), rnd.uniform(-0.8, 0.8), 0.0), rnd.uniform(0.3, 0.6), rnd.uniform(0.2, 0.4), "jmud_wet", 1803 + i, 9, 0.2, 0.012)
    for i in range(4): box(p, (rnd.uniform(-1.8, 1.8), rnd.uniform(-1, 1), 0.01), (0.12, 0.25, 0.02), "litter_dark", (0, 0, rnd.uniform(0, 3)))   # prints
    return finish(p)

@piece("ak_ground", (8, 120, 0))
def AK_RiverReach():
    """40 m of the river (along Y), 36 m wide: brown slow water, its banks of wet mud, a few snags"""
    p = P("AK_RiverReach"); rnd = random.Random(1811)
    sheet(p, 33, 40, "jwater_deep", 1812, 0.03, 8, 0.0, 1.0)
    for s in (-1, 1): sheet(p, 3.6, 40, "jmud_wet", 1813 + s, 0.04, 2, 0.05, 0.0, s * 16.4)   # the banks
    for i in range(3):   # snags: a branch or two of a drowned tree
        x, y = rnd.uniform(-13, 13), rnd.uniform(-17, 17); cyl(p, (x, y, -0.2), (x + rnd.uniform(-1.5, 1.5), y + rnd.uniform(-1.5, 1.5), 0.9), 0.1, "drift", 5, 0.04)
    for i in range(6): disc(p, (rnd.uniform(-15, 15), rnd.uniform(-19, 19), 0.0), rnd.uniform(0.6, 1.4), 0.15, "foam", 1820 + i, 7, 0.3, 0.02)
    return finish(p)

@piece("ak_ground", (52, 120, 0))
def AK_Sandbank():
    """the river's sandbank (16 x 22 m), wet at the water side"""
    p = P("AK_Sandbank"); rnd = random.Random(1831)
    blob(p, 8, 11, ("sand", "sand_wet"), 1832, 22, 0.12, (2.0, 0.08), 0.03)
    for i in range(5): lump(p, (rnd.uniform(-5, 5), rnd.uniform(-8, 8), 0.05), (0.3, 0.22, 0.12), "river_stone", 1833 + i, 0.25)
    cyl(p, (-3, 4, 0.1), (2, 6, 0.3), 0.18, "drift", 6, 0.12)
    for i in range(4): box(p, (rnd.uniform(-4, 4), rnd.uniform(-6, 6), 0.035), (0.12, 0.3, 0.01), "sand_wet", (0, 0, rnd.uniform(0, 3)))   # tracks
    return finish(p)

@piece("ak_ground", (72, 120, 0))
def AK_SwampPool():
    """a swamp pool, radius 1 (scaled to each pool): dark water, a soft muddy rim"""
    p = P("AK_SwampPool")
    blob(p, 1.0, 1.0, ("jwater", "jmud_wet"), 1841, 22, 0.08, (0.12, 0.02), 0.0)
    for i in range(5):
        a = i * 1.3; disc(p, (math.cos(a) * 0.6, math.sin(a) * 0.6, 0.005), 0.08, 0.05, "foam", 1842 + i, 6, 0.3, 0.0)
    return finish(p)

@piece("ak_ground", (78, 120, 0))
def AK_Island():
    """the Capital's island, radius 1 (scaled): its top flat, a shore of rock dropping 1.5 m into the lake"""
    p = P("AK_Island")
    blob(p, 1.0, 1.0, ("jgrass", "basalt"), 1851, 48, 0.02, (0.025, 1.5), 0.0)
    return finish(p)

# ================================================================ the sewer

def _vault(p, x0, x1, z0, rise, L, key, seg=8, thick=0.35, y=0.0, alt="brick_dark"):
    """a barrel vault from x0 to x1 springing at z0, along Y"""
    cx = (x0 + x1) / 2; r = (x1 - x0) / 2
    for i in range(seg):
        a0 = math.pi * i / seg; a1 = math.pi * (i + 1) / seg
        c = Vector((cx + (math.cos(a0) + math.cos(a1)) / 2 * r, y, z0 + (math.sin(a0) + math.sin(a1)) / 2 * rise))
        w = math.hypot((math.cos(a0) - math.cos(a1)) * r, (math.sin(a0) - math.sin(a1)) * rise) + 0.02
        ang = math.atan2((math.sin(a1) - math.sin(a0)) * rise, (math.cos(a1) - math.cos(a0)) * r)
        box(p, c, (w, L, thick), key if i % 2 else alt, (0, -ang, 0))

def face_in(p, pts, toward, key):
    """one flat face (3 or 4 corners) turned to face the point 'toward': the sewer's walls and vault are single-sided,
    seen only from inside, so the game's camera above looks through the roof and the near wall (a cutaway)"""
    pts = [Vector(v) for v in pts]; c = sum(pts, Vector()) / len(pts)
    n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
    if n.dot(Vector(toward) - c) < 0: pts.reverse()
    vs = [p.bm.verts.new(v) for v in pts]; p.bm.faces.new(vs); fk._tag(p, vs, key)

def arch_in(p, r, z0, rise, y0, y1, key, alt, seg=8, inset=0.0):
    """the barrel vault (along Y, from x = -r to r, springing at z0) as inward-facing strips"""
    pts = [(math.cos(math.pi * i / seg) * (r - inset), z0 + math.sin(math.pi * i / seg) * (rise - inset)) for i in range(seg + 1)]
    for i in range(seg):
        (ax, az), (bx, bz) = pts[i], pts[i + 1]
        face_in(p, [(ax, y0, az), (bx, y0, bz), (bx, y1, bz), (ax, y1, az)], (0, (y0 + y1) / 2, z0), key if i % 2 else alt)

def finish_open(p):
    """finish() for a piece with single-sided faces: their windings are kept as made (no normals recalculation)"""
    old = bpy.data.objects.get(p.name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(p.name + "_Mesh"); p.bm.to_mesh(me); p.bm.free()
    for k in p.keys: me.materials.append(fk.M(k))
    for f in me.polygons: f.use_smooth = False
    ob = bpy.data.objects.new(p.name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

@piece("ak_sewer", (0, 150, 0))
def AK_SewerTunnel():
    """4 m of the sewer (along Y): brick walls 3.5 m out under a barrel vault (both single-sided, seen from inside),
    two stone walkways and the channel between"""
    p = P("AK_SewerTunnel"); rnd = random.Random(1901); L = 4.0; h = L / 2
    for s in (-1, 1):
        box(p, (s * 2.25, 0, -0.25), (2.3, L, 0.5), "sewer_stone")                        # the walkway
        box(p, (s * 1.15, 0, 0.03), (0.16, L, 0.12), "cap_stone")                          # its kerb
        x = s * 3.5
        face_in(p, [(x, -h, -0.5), (x, h, -0.5), (x, h, 3.2), (x, -h, 3.2)], (0, 0, 1.6), "brick")              # the wall
        xi = s * 3.48
        for k in range(4):                                                                 # coursing
            y = -1.5 + k; z = 0.4 + (k % 2) * 0.3
            face_in(p, [(xi, y - 0.45, z - 0.04), (xi, y + 0.45, z - 0.04), (xi, y + 0.45, z + 0.04), (xi, y - 0.45, z + 0.04)], (0, y, z), "brick_dark")
        xs = s * 3.47
        face_in(p, [(xs, -h, 0.0), (xs, h, 0.0), (xs, h, 0.35), (xs, -h, 0.35)], (0, 0, 0.2), "slime")   # the wet line
    arch_in(p, 3.5, 3.2, 1.25, -h, h, "brick", "brick_dark", 8)
    arch_in(p, 3.5, 3.2, 1.25, -2.0, -1.7, "brick_dark", "brick_dark", 8, 0.06)              # an arched rib at the seam
    box(p, (0, 0, -0.3), (2.2, L, 0.4), "sewer_stone")                                     # the channel's bed
    box(p, (0, 0, -0.08), (2.16, L, 0.02), "sewer_water")                                  # the water in it
    cyl(p, (2.9, -h, 2.5), (2.9, h, 2.5), 0.12, "rust", 7)                                 # an iron pipe along one wall
    for y in (-1.4, 1.4): box(p, (3.2, y, 2.5), (0.6, 0.06, 0.06), "wrought")
    y = rnd.uniform(-1, 1)
    face_in(p, [(-3.46, y - 0.3, 1.9), (-3.46, y + 0.3, 1.9), (-3.46, y + 0.2, 2.9), (-3.46, y - 0.2, 2.9)], (0, y, 2.4), "slime")   # a streak down the wall
    return finish_open(p)

@piece("ak_sewer", (26, 150, 0))
def AK_SewerShaft():
    """the shaft the hero climbs down: a round brick well 3.6 m across rising from above the tunnel's vault to the street
    (12 m, single-sided, seen from inside), iron rungs down its front (-Y) to the floor, slime where the drips land"""
    p = P("AK_SewerShaft"); n = 12
    pts = ring(1.8, n)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        face_in(p, [(a[0], a[1], 4.4), (b[0], b[1], 4.4), (b[0], b[1], 12.0), (a[0], a[1], 12.0)], (0, 0, 8.0), "brick" if i % 2 else "brick_dark")
    for k in range(23): box(p, (0, -1.05, 0.5 + k * 0.5), (0.5, 0.08, 0.04), "rust")
    for s_ in (-1, 1): cyl(p, (s_ * 0.25, -1.1, 0.0), (s_ * 0.25, -1.1, 11.8), 0.025, "rust", 4)
    disc(p, (0, -0.6, 0.01), 1.6, 1.2, "slime", 1911, 12, 0.2, 0.0)
    return finish_open(p)

@piece("ak_sewer", (36, 150, 0))
def AK_SewerEnd():
    """a brick end wall across the tunnel (8 m wide, single-sided, facing -Y) with a culvert's black mouth and its grille"""
    p = P("AK_SewerEnd")
    face_in(p, [(-4.2, 0, -0.5), (4.2, 0, -0.5), (4.2, 0, 4.4), (-4.2, 0, 4.4)], (0, -1, 2), "brick")
    face_in(p, [(-0.7, -0.02, 0.0), (0.7, -0.02, 0.0), (0.7, -0.02, 1.2), (-0.7, -0.02, 1.2)], (0, -1, 0.6), "powder")
    for i in range(5): cyl(p, (-0.5 + i * 0.25, -0.08, 0.0), (-0.5 + i * 0.25, -0.08, 1.2), 0.03, "rust", 4)
    box(p, (0, -0.07, 1.3), (1.6, 0.12, 0.2), "cap_stone")
    face_in(p, [(0.6, -0.03, 0.0), (1.3, -0.03, 0.0), (1.1, -0.03, 0.7), (0.7, -0.03, 0.6)], (0, -1, 0.3), "slime")
    return finish_open(p)

@piece("ak_sewer", (46, 150, 0))
def AK_SewerGrate():
    """the rusted grate (3.6 x 3.2 m) across the tunnel: six bars in a riveted frame"""
    p = P("AK_SewerGrate")
    for i in range(6): cyl(p, (-1.5 + i * 0.6, 0, 0.0), (-1.5 + i * 0.6, 0, 3.2), 0.07, "rust", 6)
    for z in (0.3, 1.6, 2.95): box(p, (0, 0, z), (3.5, 0.12, 0.12), "wrought")
    for x in (-1.75, 1.75): box(p, (x, 0, 1.6), (0.14, 0.18, 3.25), "wrought")
    for i in range(6):
        for z in (0.3, 1.6, 2.95): cyl(p, (-1.5 + i * 0.6, -0.08, z), (-1.5 + i * 0.6, 0.08, z), 0.045, "rust", 6)   # rivets
    lump(p, (-0.9, -0.05, 0.25), (0.3, 0.08, 0.25), "slime", 1931, 0.3)
    return finish(p)

@piece("ak_sewer", (52, 150, 0))
def AK_Valve():
    """a sluice valve: a pipe out of the wall, its gate box, the iron wheel to turn (1.5 m high)"""
    p = P("AK_Valve")
    cyl(p, (0, 0.6, 0.9), (0, -0.2, 0.9), 0.18, "rust", 8); box(p, (0, -0.2, 0.9), (0.55, 0.4, 0.55), "wrought")
    cyl(p, (0, -0.2, 1.15), (0, -0.2, 1.5), 0.04, "wrought", 6)
    pts = ring(0.32, 10)
    for i in range(10):
        a, b = pts[i], pts[(i + 1) % 10]; cyl(p, (a[0], -0.2 + a[1], 1.5), (b[0], -0.2 + b[1], 1.5), 0.03, "rust", 4)
    for k in range(4): a = k * math.pi / 2; cyl(p, (0, -0.2, 1.5), (math.cos(a) * 0.32, -0.2 + math.sin(a) * 0.32, 1.5), 0.02, "rust", 4)
    cyl(p, (0, -0.2, 0), (0, -0.2, 0.65), 0.08, "wrought", 6)
    return finish(p)

@piece("ak_sewer", (56, 150, 0))
def AK_PowderKeg():
    p = P("AK_PowderKeg")
    for k in range(4): z0 = k * 0.2; r0 = 0.3 + 0.06 * math.sin((k + 0.5) / 4 * math.pi); cyl(p, (0, 0, z0), (0, 0, z0 + 0.2), r0, "keg", 12)
    for z in (0.1, 0.4, 0.7): cyl(p, (0, 0, z - 0.02), (0, 0, z + 0.02), 0.355, "wrought", 12)
    disc(p, (0, 0, 0.8), 0.28, 0.28, "keg", 1941, 12, 0.0, 0.0)
    cyl(p, (0.1, 0, 0.8), (0.3, -0.1, 0.95), 0.012, "cord", 4)   # the fuse
    box(p, (0, -0.33, 0.45), (0.25, 0.02, 0.18), "paper")
    return finish(p)

@piece("ak_sewer", (60, 150, 0))
def AK_FloodWater():
    """10 x 10 m of black flood water, choppy, foam streaks (scaled to the flooding tunnel)"""
    p = P("AK_FloodWater"); rnd = random.Random(1951)
    sheet(p, 10, 10, "sewer_water", 1952, 0.06, 10, 0.0)
    for i in range(8): disc(p, (rnd.uniform(-4.5, 4.5), rnd.uniform(-4.5, 4.5), 0.07), rnd.uniform(0.4, 1.0), 0.08, "foam", 1953 + i, 6, 0.3, 0.0)
    return finish(p)

@piece("ak_sewer", (72, 150, 0))
def AK_StreetDrain():
    """a Ring II street drain: a stone kerb box with an iron grating, the dark under it"""
    p = P("AK_StreetDrain")
    for s in (-1, 1): box(p, (s * 0.75, 0, 0.05), (0.2, 1.7, 0.12), "cap_stone"); box(p, (0, s * 0.75, 0.05), (1.7, 0.2, 0.12), "cap_stone")
    box(p, (0, 0, -0.1), (1.3, 1.3, 0.1), "powder")
    for i in range(7): box(p, (-0.54 + i * 0.18, 0, 0.06), (0.05, 1.3, 0.04), "wrought")
    box(p, (0, 0, 0.06), (1.3, 0.06, 0.05), "wrought")
    return finish(p)

# ================================================================ the Capital

@piece("ak_capital", (0, 180, 0))
def AK_WaterGate():
    """the Water Gate's portcullis, 6.2 x 8 m: seven bars with spiked feet, three cross rails, rivets, chains up"""
    p = P("AK_WaterGate")
    for i in range(7):
        x = -2.7 + i * 0.9
        cyl(p, (x, 0, 0.3), (x, 0, 8.0), 0.1, "wrought", 6); cyl(p, (x, 0, 0.0), (x, 0, 0.32), 0.0, "wrought", 6, 0.1)
    for z in (1.4, 4.0, 6.6): box(p, (0, 0, z), (6.0, 0.2, 0.2), "rust")
    for i in range(7):
        for z in (1.4, 4.0, 6.6): cyl(p, (-2.7 + i * 0.9, -0.13, z), (-2.7 + i * 0.9, 0.13, z), 0.06, "wrought", 6)
    box(p, (0, 0, 7.9), (6.2, 0.3, 0.25), "rust")
    for x in (-2.4, 2.4): cyl(p, (x, 0, 8.0), (x, 0, 9.5), 0.05, "wrought", 4)
    lump(p, (1.0, -0.1, 0.4), (0.6, 0.1, 0.3), "slime", 2001, 0.3)   # weed off the lake on its foot
    return finish(p)

@piece("ak_capital", (10, 180, 0))
def AK_WardVeil():
    """the Iron Gate's ward, 7 x 10 m: a bowed violet veil in a lattice of runes (the veil gets the ward's see-through material)"""
    p = P("AK_WardVeil"); W, H, n = 7.0, 10.0, 7
    vs = []
    for j in range(n + 1):
        row = []
        for i in range(n + 1):
            x = -W / 2 + W * i / n; z = H * j / n; y = -0.5 * math.sin(math.pi * i / n) * math.sin(math.pi * j / n)
            row.append(p.bm.verts.new(Vector((x, y, z))))
        vs.append(row)
    for j in range(n):
        for i in range(n): p.bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    fk._tag(p, [v for r in vs for v in r], "ward_veil")
    for j in range(n + 1):   # the rune lattice: thin struts on the veil's lines, glyphs at the crossings
        for i in range(n):
            a, b = vs[j][i].co.copy(), vs[j][i + 1].co.copy(); cyl(p, a, b, 0.03, "ward_rune", 4)
            a, b = vs[i][j].co.copy(), vs[i + 1][j].co.copy(); cyl(p, a, b, 0.03, "ward_rune", 4)
    for j in range(1, n):
        for i in range(1, n):
            if (i + j) % 2: c = vs[j][i].co; box(p, (c.x, c.y - 0.03, c.z), (0.28, 0.02, 0.28), "ward_rune", (0, math.pi / 4, 0))
    return finish(p)

@piece("ak_capital", (20, 180, 0))
def AK_ManaCrystal():
    """a cluster of violet mana crystal grown out of a roof's leading (about 1 m)"""
    p = P("AK_ManaCrystal"); rnd = random.Random(2021)
    lump(p, (0, 0, 0.08), (0.4, 0.35, 0.12), "ward_stone", 2022, 0.25)
    for i in range(6):
        a = rnd.uniform(0, 6.28); lean = rnd.uniform(0.1, 0.5); h = rnd.uniform(0.4, 1.0); r = rnd.uniform(0.07, 0.14)
        b = (math.cos(a) * 0.12, math.sin(a) * 0.12, 0.05); t = (b[0] + math.cos(a) * lean * h, b[1] + math.sin(a) * lean * h, h)
        cyl(p, b, t, r, "crystal", 6, r * 0.9); cyl(p, t, (t[0] + math.cos(a) * 0.05, t[1] + math.sin(a) * 0.05, t[2] + r * 1.6), r * 0.9, "crystal", 6, 0.0)
    return finish(p)

@piece("ak_capital", (24, 180, 0))
def AK_WardStone():
    """one of the three stones that feed the ward: a dark obelisk (2.4 m) on a stepped plinth, its runes lit violet"""
    p = P("AK_WardStone")
    box(p, (0, 0, 0.15), (1.6, 1.6, 0.3), "cap_stone"); box(p, (0, 0, 0.4), (1.2, 1.2, 0.2), "ward_stone")
    cyl(p, (0, 0, 0.5), (0, 0, 2.4), 0.42, "ward_stone", 4, 0.22)
    cyl(p, (0, 0, 2.4), (0, 0, 2.75), 0.22, "ward_stone", 4, 0.0)
    for s in range(4):
        a = s * math.pi / 2 + math.pi / 4
        for k in range(3): box(p, (math.cos(a) * (0.33 - k * 0.04), math.sin(a) * (0.33 - k * 0.04), 0.9 + k * 0.45), (0.16, 0.02, 0.22), "ward_rune", (0, 0, a + math.pi / 2))
    box(p, (0, 0, 0.32), (1.62, 0.05, 0.03), "cap_gold")
    return finish(p)

@piece("ak_capital", (30, 180, 0))
def AK_Winch():
    """the Iron Gate's winch: a drum of chain between two oak cheeks, a great spoked wheel to turn it (3 m)"""
    p = P("AK_Winch")
    for x in (-1.0, 1.0): box(p, (x, 0, 1.0), (0.25, 1.4, 2.0), "teak"); box(p, (x, 0, 0.1), (0.35, 1.8, 0.2), "beam")
    cyl(p, (-1.1, 0, 1.4), (1.1, 0, 1.4), 0.38, "beam", 10)
    for k in range(6): cyl(p, (-0.8 + k * 0.32, 0, 1.4), (-0.8 + k * 0.32 + 0.02, 0, 1.4), 0.42, "wrought", 10)   # wound chain
    cyl(p, (1.15, 0, 1.4), (1.35, 0, 1.4), 0.14, "wrought", 8)
    pts = ring(1.2, 16)
    for i in range(16):
        a, b = pts[i], pts[(i + 1) % 16]; cyl(p, (1.3, a[0], 1.4 + a[1]), (1.3, b[0], 1.4 + b[1]), 0.06, "teak", 5)
    for k in range(8):
        a = k * math.pi / 4; cyl(p, (1.3, 0, 1.4), (1.3, math.cos(a) * 1.2, 1.4 + math.sin(a) * 1.2), 0.045, "beam", 5)
        cyl(p, (1.3, math.cos(a) * 1.2, 1.4 + math.sin(a) * 1.2), (1.55, math.cos(a) * 1.35, 1.4 + math.sin(a) * 1.35), 0.04, "teak", 4)
    cyl(p, (0, 0, 1.4), (0, 0, 5.0), 0.05, "wrought", 4)   # the chain up to the gate
    return finish(p)

# ================================================================ run

GROUPS = ("ak_trees", "ak_under", "ak_growth", "ak_camp", "ak_shore", "ak_ground", "ak_sewer", "ak_capital")

def build_mine():
    fk.clear(); return fk.build(NAMES)

def render_mine():
    fk.setup_render()
    for g in GROUPS:
        fk.render_cards(g, cols=4 if g in ("ak_ground", "ak_capital") else 5)
        src = os.path.join(fk.PREV, "forestkit_" + g + ".png"); dst = os.path.join(fk.PREV, "ch11kit_" + g[3:] + ".png")
        if os.path.exists(dst): os.remove(dst)
        os.replace(src, dst)
    # two dressed views, as the game's camera sees them: a jungle trail with a camp, and a length of the sewer
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    made = []
    def put(name, loc, rz=0.0, s=(1, 1, 1)):
        o = bpy.data.objects[name].copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(loc); o.rotation_euler = (0, 0, rz); o.scale = s; o.hide_render = False; made.append(o); return o
    c = Vector((0, -400, 0)); rnd = random.Random(9)
    g = fk._ground(c, 40, "jmud", "AKPrevGround"); g.data.materials[0] = fk.M("jgrass"); made.append(g)
    for k in range(6): put("AK_MudPatch", c + Vector((-12 + k * 4.4, rnd.uniform(-0.6, 0.6), 0.01)), rnd.uniform(-0.2, 0.2))
    put("AK_CampRing", c + Vector((2, 6, 0))); put("AK_SeatLog", c + Vector((4.4, 6.4, 0)), 1.4); put("AK_Firewood", c + Vector((0, 8.6, 0)))
    put("AK_GiantTrunk", c + Vector((-8, 14, 0)), 0, (1.4, 1.4, 3.0)); put("AK_GiantCrown", c + Vector((-8, 14, 28.5)))
    put("AK_StranglerFig", c + Vector((11, 13, 0))); put("AK_Palm", c + Vector((-14, 4, 0)), 0.8); put("AK_Cecropia", c + Vector((7, -6, 0)))
    put("AK_RubberTree", c + Vector((-6, -8, 0)), 2.0); put("AK_BananaPlant", c + Vector((-3, 4, 0))); put("AK_Heliconia", c + Vector((5, 3, 0)))
    for k in range(10): put(("AK_Monstera", "AK_ElephantEar", "AK_GroundFern", "AK_JungleGrass", "AK_Seedling")[k % 5], c + Vector((rnd.uniform(-14, 14), rnd.uniform(-8, 10), 0)), rnd.uniform(0, 6))
    put("AK_RuinPillar", c + Vector((-2, 12, 0)), 0.3); put("AK_RotLog", c + Vector((8, 2, 0)), 0.6)
    fk._shoot("ak_jungle_view", c + Vector((6, -24, 13)), c + Vector((0, 4, 3)))
    s = Vector((0, -600, 0))
    for k in range(5): put("AK_SewerTunnel", s + Vector((0, k * 4, 0)))
    put("AK_SewerGrate", s + Vector((0, 12, 0))); put("AK_Valve", s + Vector((-3.3, 6, 0)), -1.57)
    put("AK_PowderKeg", s + Vector((2, 4, 0))); put("AK_SewerEnd", s + Vector((0, -2.2, 0)), math.pi)
    fk._shoot("ak_sewer_view", s + Vector((1.2, 22, 2.2)), s + Vector((0, 4, 1.4)), lens=22)
    for k in ("ak_jungle_view", "ak_sewer_view"):
        src = os.path.join(fk.PREV, "forestkit_" + k + ".png"); dst = os.path.join(fk.PREV, "ch11kit_" + k[3:] + ".png")
        if os.path.exists(dst): os.remove(dst)
        os.replace(src, dst)
    for o in made: bpy.data.objects.remove(o, do_unlink=True)

def export_mine():
    os.makedirs(OUT, exist_ok=True)
    for n in NAMES:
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
        faces = build_mine(); bpy.ops.wm.save_as_mainfile(filepath=BLEND); print("ASSAULTKIT faces", json.dumps(faces))
    if "render" in args: render_mine()
    if "export" in args: export_mine()
