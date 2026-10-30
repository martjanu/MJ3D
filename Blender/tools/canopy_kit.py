# Chapter X, the canopy kit (2026-10-30, build plan step 11): the camp a kilometre up in the jungle, and the Keep's War
# floor for Chapter IX's War Council. Stylized low-poly, flat shaded (the art rules), real sizes in metres. Built on the
# Wildwood kit's helpers (forest_kit.py). Blender: X right, Y back (front faces -Y = Unity +Z), Z up; origins at the foot.
#   tree       CK_Trunk (a 10 m length of giant trunk, radius 1: scaled to each tree), CK_Crown, CK_CrownDark, CK_Branch
#              (a walkable 10 m branch, flat on top), CK_BranchBurnt, CK_Vines, CK_GlowFungus, CK_Web
#   camp       CK_Deck (a round plank deck, radius 10), CK_Rail (3 m of posts and rope), CK_Bridge (4 m of rope bridge),
#              CK_Ladder (5 m), CK_LiftBasket, CK_HutRound, CK_HutSquare, CK_MessHall, CK_Lookout, CK_Brazier, CK_Thatch
#   props      CK_PlansTable, CK_Hammock, CK_KitchenFire, CK_ArmouryRack, CK_HealerShelf, CK_BoatHull, CK_RopeCoil,
#              CK_ResinPot, CK_RainBarrel, CK_Lantern
#   ways       CK_StairStep (one tread of the spiral stairs round a trunk), CK_ZipAnchor (a zip line's top post)
#   keep       KW_Floor (4 x 4 m flagstones), KW_Column, KW_Banner, KW_Table (the round war table and its map), KW_Stool,
#              KW_WeaponRack, KW_RingLamp, KW_WallMap
# Run: blender -b --factory-startup --python canopy_kit.py -- build render   (after the user's approval: -- export)
import bpy, math, os, random, sys
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forest_kit as fk
from forest_kit import P, box, cyl, lump, disc, finish

ROOT = fk.ROOT
OUT_CANOPY = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Canopy"
OUT_KEEP = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Keep"
BLEND = ROOT + r"\Blender\CanopyKit.blend"

fk.SPEC.update({
    "bark_jungle": ((0.34, 0.26, 0.19), 0.9), "bark_pale": ((0.46, 0.39, 0.3), 0.9), "liana": ((0.22, 0.32, 0.14), 0.9),
    "jungle_leaf": ((0.18, 0.45, 0.16), 0.85), "jungle_light": ((0.36, 0.6, 0.2), 0.85), "jungle_dark": ((0.08, 0.2, 0.1), 0.85),
    "glow_cap": ((0.35, 1.0, 0.7), 0.4), "web": ((0.88, 0.88, 0.84), 0.6), "ember": ((1.0, 0.45, 0.1), 0.5),
    "stone_keep": ((0.62, 0.58, 0.52), 0.85), "stone_keep_dark": ((0.42, 0.39, 0.35), 0.85), "banner_red": ((0.55, 0.09, 0.07), 0.9),
    "gold": ((0.85, 0.65, 0.25), 0.3, 0.9), "map_paper": ((0.84, 0.76, 0.58), 0.9), "glass": ((1.0, 0.8, 0.45), 0.2),
    "bottle_green": ((0.25, 0.5, 0.35), 0.2), "bottle_red": ((0.6, 0.15, 0.12), 0.2), "pot": ((0.5, 0.3, 0.18), 0.8),
})
NAMES = []

def piece(group, at):
    def deco(fn):
        fk.PIECES[fn.__name__] = (group, fn); fk.HOME[fn.__name__] = Vector(at); NAMES.append(fn.__name__); return fn
    return deco

def ring(r, n):
    return [(math.cos(2 * math.pi * i / n) * r, math.sin(2 * math.pi * i / n) * r) for i in range(n)]

# ================================================================ the tree

@piece("canopy_tree", (0, 0, 0))
def CK_Trunk():
    p = P("CK_Trunk"); rnd = random.Random(1)
    cyl(p, (0, 0, 0), (0, 0, 10), 1.0, "bark_jungle", 12, 0.97)
    for i in range(8):   # ridges of bark running up the trunk
        a = 2 * math.pi * i / 8 + 0.2
        box(p, (math.cos(a) * 0.98, math.sin(a) * 0.98, 5), (0.16, 0.16, 10.02), "bark_pale" if i % 3 == 0 else "bark_jungle", (0, 0, a))
    for i in range(5):   # moss and a hanging liana
        a = rnd.uniform(0, 6.28); z = rnd.uniform(1, 9)
        lump(p, (math.cos(a) * 1.0, math.sin(a) * 1.0, z), (0.45, 0.45, 0.8), "moss", 10 + i, 0.25)
    cyl(p, (1.02, 0, 9.8), (1.15, 0.1, 0.4), 0.06, "liana", 5)
    return finish(p)

def _cluster(p, c, r, keys, seed, n=6):
    fk._crown(p, c, r, keys, seed, n)

@piece("canopy_tree", (6, 0, 0))
def CK_Crown():
    p = P("CK_Crown"); _cluster(p, (0, 0, 3), (8, 8, 3.2), ("jungle_leaf", "jungle_light", "jungle_leaf"), 21, 7); return finish(p)

@piece("canopy_tree", (26, 0, 0))
def CK_CrownDark():
    p = P("CK_CrownDark"); _cluster(p, (0, 0, 2.5), (7, 7, 2.8), ("jungle_dark", "jungle_leaf", "jungle_dark"), 22, 6); return finish(p)

def _branch(name, burnt):
    p = P(name); rnd = random.Random(31 if not burnt else 32)
    key = "char" if burnt else "bark_jungle"
    box(p, (0, 5, -0.35), (2.6, 10, 0.7), key)            # flat walking top, 10 m along +Y... (front -Y = Unity +Z: runs along Unity -Z)
    cyl(p, (0, 0, -0.6), (0, 10, -0.5), 1.1, key, 8, 0.8)  # the round underside
    for i in range(4):
        y = rnd.uniform(1.5, 9); s = rnd.choice((-1, 1))
        cyl(p, (s * 1.1, y, -0.3), (s * 3.2, y + 1.2, 1.2), 0.12, key, 5, 0.04)
        if not burnt: lump(p, (s * 3.3, y + 1.3, 1.5), (1.0, 1.0, 0.7), "jungle_leaf", 40 + i, 0.2)
    if burnt:
        for i in range(3): lump(p, (rnd.uniform(-0.8, 0.8), rnd.uniform(1, 9), 0.1), (0.35, 0.35, 0.18), "ember", 50 + i, 0.3)
    else:
        for i in range(3): lump(p, (rnd.uniform(-1, 1), rnd.uniform(1, 9), -0.95), (0.6, 0.6, 0.35), "moss", 60 + i, 0.25)
    return finish(p)

@piece("canopy_tree", (46, 0, 0))
def CK_Branch(): return _branch("CK_Branch", False)

@piece("canopy_tree", (52, 0, 0))
def CK_BranchBurnt(): return _branch("CK_BranchBurnt", True)

@piece("canopy_tree", (58, 0, 0))
def CK_Vines():
    p = P("CK_Vines"); rnd = random.Random(70)
    for i in range(5):
        x = rnd.uniform(-0.6, 0.6); cyl(p, (x, 0, 0), (x + rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), 8), 0.07, "liana", 5)
        for k in range(4): lump(p, (x, 0, 1 + k * 1.8 + rnd.uniform(0, 0.8)), (0.25, 0.1, 0.18), "jungle_leaf", 71 + i * 4 + k, 0.2)
    return finish(p)

@piece("canopy_tree", (62, 0, 0))
def CK_GlowFungus():
    p = P("CK_GlowFungus"); rnd = random.Random(80)
    for i in range(5):
        x, y = rnd.uniform(-0.4, 0.4), rnd.uniform(-0.3, 0.3); h = rnd.uniform(0.12, 0.35)
        cyl(p, (x, y, 0), (x, y, h), 0.035, "mush_stem", 5)
        lump(p, (x, y, h), (rnd.uniform(0.1, 0.18),) * 2 + (0.06,), "glow_cap", 81 + i, 0.15)
    return finish(p)

@piece("canopy_tree", (66, 0, 0))
def CK_Web():
    p = P("CK_Web")
    for (x, y) in ring(1.6, 8): cyl(p, (0, 0, 1.6), (x, 0, 1.6 + y), 0.012, "web", 3)
    for r in (0.4, 0.8, 1.2, 1.55):
        pts = ring(r, 8)
        for i in range(8):
            a, b = pts[i], pts[(i + 1) % 8]; cyl(p, (a[0], 0, 1.6 + a[1]), (b[0], 0, 1.6 + b[1]), 0.01, "web", 3)
    return finish(p)

# ================================================================ the camp

@piece("canopy_camp", (0, 30, 0))
def CK_Deck():
    p = P("CK_Deck")
    cyl(p, (0, 0, -0.3), (0, 0, -0.05), 10, "beam", 24)
    for i in range(24):   # radial planks
        a = 2 * math.pi * i / 24
        box(p, (math.cos(a) * 5.6, math.sin(a) * 5.6, 0), (8.6, 2.45, 0.1), "plank" if i % 2 else "plank_old", (0, 0, a))
    for (x, y) in ring(9.3, 12): cyl(p, (x * 0.98, y * 0.98, -0.3), (x * 0.6, y * 0.6, -2.6), 0.18, "beam", 6)   # struts to the trunk
    return finish(p)

@piece("canopy_camp", (24, 30, 0))
def CK_Rail():
    p = P("CK_Rail")
    for x in (-1.5, 0, 1.5): cyl(p, (x, 0, 0), (x, 0, 1.05), 0.07, "beam", 6)
    cyl(p, (-1.5, 0, 1.0), (1.5, 0, 1.0), 0.035, "rope", 5); cyl(p, (-1.5, 0, 0.55), (1.5, 0, 0.55), 0.03, "rope", 5)
    return finish(p)

@piece("canopy_camp", (30, 30, 0))
def CK_Bridge():
    p = P("CK_Bridge")
    for i in range(10): box(p, (0, -1.8 + i * 0.4, 0), (2.2, 0.32, 0.07), "plank" if i % 2 else "plank_old")
    for s in (-1, 1):
        cyl(p, (s * 1.0, -2, -0.06), (s * 1.0, 2, -0.06), 0.04, "rope", 5)
        cyl(p, (s * 1.15, -2, 1.0), (s * 1.15, 2, 1.0), 0.04, "rope", 5)
        for y in (-1.6, 0, 1.6): cyl(p, (s * 1.0, y, -0.05), (s * 1.15, y, 1.0), 0.02, "rope", 4)
    return finish(p)

@piece("canopy_camp", (36, 30, 0))
def CK_Ladder():
    p = P("CK_Ladder")
    for s in (-0.3, 0.3): cyl(p, (s, 0, 0), (s, 0, 5), 0.05, "beam", 6)
    for k in range(13): cyl(p, (-0.3, 0, 0.3 + k * 0.37), (0.3, 0, 0.3 + k * 0.37), 0.03, "plank", 5)
    return finish(p)

@piece("canopy_camp", (40, 30, 0))
def CK_LiftBasket():
    p = P("CK_LiftBasket")
    box(p, (0, 0, 0.05), (1.4, 1.4, 0.1), "plank")
    for (x, y) in ((-0.65, -0.65), (0.65, -0.65), (0.65, 0.65), (-0.65, 0.65)): cyl(p, (x, y, 0), (x, y, 1.0), 0.05, "beam", 5)
    for z in (0.5, 1.0):
        for (a, b) in (((-0.65, -0.65), (0.65, -0.65)), ((0.65, -0.65), (0.65, 0.65)), ((0.65, 0.65), (-0.65, 0.65)), ((-0.65, 0.65), (-0.65, -0.65))):
            cyl(p, (a[0], a[1], z), (b[0], b[1], z), 0.03, "rope", 4)
    for (x, y) in ((-0.65, -0.65), (0.65, 0.65)): cyl(p, (x, y, 1.0), (0, 0, 2.6), 0.025, "rope", 4)
    cyl(p, (0, 0, 2.6), (0, 0, 8), 0.04, "rope", 5)
    return finish(p)

def _thatch_cone(p, c, r, h, key="thatch", n=10):
    cyl(p, c, (c[0], c[1], c[2] + h), r, key, n, 0.05)

@piece("canopy_camp", (46, 30, 0))
def CK_HutRound():
    p = P("CK_HutRound")
    cyl(p, (0, 0, 0), (0, 0, 2.2), 2.0, "plank_old", 12)
    box(p, (0, -1.95, 0.95), (0.9, 0.2, 1.9), "char")       # the doorway (dark) on the -Y side
    _thatch_cone(p, (0, 0, 2.1), 2.6, 1.8)
    cyl(p, (0, 0, 3.8), (0, 0, 4.2), 0.08, "beam", 5)
    return finish(p)

@piece("canopy_camp", (54, 30, 0))
def CK_HutSquare():
    p = P("CK_HutSquare")
    box(p, (0, 1.4, 1.1), (3.6, 0.15, 2.2), "plank"); box(p, (-1.75, 0, 1.1), (0.15, 2.8, 2.2), "plank"); box(p, (1.75, 0, 1.1), (0.15, 2.8, 2.2), "plank")
    box(p, (-1.1, -1.4, 1.1), (1.4, 0.15, 2.2), "plank"); box(p, (1.1, -1.4, 1.1), (1.4, 0.15, 2.2), "plank")
    box(p, (0, -0.2, 2.6), (4.4, 3.8, 0.25), "thatch", (math.radians(8), 0, 0))
    return finish(p)

@piece("canopy_camp", (62, 30, 0))
def CK_MessHall():
    p = P("CK_MessHall")
    for (x, y) in ((-3, -2.2), (3, -2.2), (3, 2.2), (-3, 2.2)): cyl(p, (x, y, 0), (x, y, 3.2), 0.12, "beam", 6)
    box(p, (0, 0, 3.4), (7.2, 5.4, 0.3), "thatch")
    box(p, (0, 0, 0.75), (4.2, 1.2, 0.1), "plank"); box(p, (0, 0, 0.37), (0.2, 0.8, 0.74), "beam")
    for s in (-1, 1): box(p, (0, s * 1.0, 0.42), (4.0, 0.35, 0.08), "plank_old")
    for i in range(4): cyl(p, (-1.5 + i, 0, 0.8), (-1.5 + i, 0, 0.95), 0.08, "clay", 6)   # bowls
    return finish(p)

@piece("canopy_camp", (72, 30, 0))
def CK_Lookout():
    p = P("CK_Lookout")
    for (x, y) in ring(4.6, 8): cyl(p, (x, y, 0), (x, y, 2.6), 0.08, "beam", 5)
    box(p, (0, 0, 2.7), (7, 7, 0.2), "thatch", (0, 0, math.radians(22)))
    for i in range(8):
        a, b = ring(4.6, 8)[i], ring(4.6, 8)[(i + 1) % 8]; cyl(p, (a[0], a[1], 1.0), (b[0], b[1], 1.0), 0.04, "rope", 4)
    return finish(p)

@piece("canopy_camp", (80, 30, 0))
def CK_Brazier():
    p = P("CK_Brazier")
    for (x, y) in ring(0.4, 3): cyl(p, (x, y, 0), (x * 0.4, y * 0.4, 0.8), 0.04, "iron", 4)
    cyl(p, (0, 0, 0.75), (0, 0, 1.05), 0.55, "iron", 10, 0.6)
    for i in range(4): lump(p, (0, 0, 1.05), (0.4, 0.4, 0.15), "char", 90 + i, 0.3)
    lump(p, (0, 0, 1.15), (0.3, 0.3, 0.12), "ember", 95, 0.3)
    return finish(p)

@piece("canopy_camp", (84, 30, 0))
def CK_Thatch():
    p = P("CK_Thatch")
    for (x, y) in ((-2, -1.6), (2, -1.6), (2, 1.6), (-2, 1.6)): cyl(p, (x, y, 0), (x, y, 3), 0.1, "beam", 5)
    box(p, (0, 0, 3.15), (5, 4, 0.3), "thatch")
    return finish(p)

@piece("canopy_ways", (0, 120, 0))
def CK_StairStep():
    """one tread of the spiral stairs round a trunk: a plank 1.6 m wide on a bracket, a post and rope on the outer edge"""
    p = P("CK_StairStep")
    box(p, (0, 0, -0.05), (1.6, 0.55, 0.1), "plank")
    cyl(p, (-0.75, 0, -0.1), (-0.75, 0.0, -0.7), 0.06, "beam", 5)
    cyl(p, (-0.75, 0, -0.7), (0.6, 0, -0.12), 0.05, "beam", 5)
    cyl(p, (0.75, 0, 0), (0.75, 0, 1.0), 0.05, "beam", 5)
    cyl(p, (0.75, -0.3, 0.98), (0.75, 0.3, 0.98), 0.03, "rope", 4)
    return finish(p)

@piece("canopy_ways", (4, 120, 0))
def CK_ZipAnchor():
    """the top of a zip line: a stout post lashed to the deck edge, a pulley and a wooden handle on the rope"""
    p = P("CK_ZipAnchor")
    cyl(p, (0, 0, 0), (0, 0, 2.6), 0.16, "beam", 8)
    for z in (0.6, 1.6): cyl(p, (0, 0, z), (0, 0, z + 0.12), 0.19, "rope", 8)
    cyl(p, (0, -0.25, 2.3), (0, 0.25, 2.3), 0.18, "iron", 10)          # the pulley wheel
    cyl(p, (0, 0, 2.3), (0, -0.6, 2.05), 0.03, "rope", 4)
    cyl(p, (-0.3, -0.6, 1.95), (0.3, -0.6, 1.95), 0.04, "plank", 6)     # the handle
    return finish(p)

# ================================================================ camp props

@piece("canopy_props", (0, 60, 0))
def CK_PlansTable():
    p = P("CK_PlansTable"); rnd = random.Random(100)
    box(p, (0, 0, 0.85), (3.2, 1.8, 0.1), "plank")
    for (x, y) in ((-1.4, -0.75), (1.4, -0.75), (1.4, 0.75), (-1.4, 0.75)): box(p, (x, y, 0.4), (0.12, 0.12, 0.8), "beam")
    for i in range(5):
        box(p, (rnd.uniform(-1.1, 1.1), rnd.uniform(-0.5, 0.5), 0.91 + i * 0.004), (rnd.uniform(0.6, 0.9), rnd.uniform(0.45, 0.6), 0.005), "map_paper", (0, 0, rnd.uniform(-0.3, 0.3)))
    cyl(p, (1.25, 0.6, 0.9), (1.25, 0.6, 1.05), 0.05, "wax_red", 6)    # a candle stub
    for (x, y) in ((-1.3, -0.6), (1.2, -0.5)): lump(p, (x, y, 0.95), (0.08, 0.08, 0.06), "stone", 101 + int(x * 10), 0.2)   # stones on the corners
    return finish(p)

@piece("canopy_props", (5, 60, 0))
def CK_Hammock():
    p = P("CK_Hammock")
    for s in (-1, 1): cyl(p, (0, s * 1.4, 0), (0, s * 1.4, 1.5), 0.08, "beam", 5)
    pts = [(0, -1.3 + i * 0.26, 0.75 - 0.35 * math.sin(math.pi * i / 10)) for i in range(11)]
    for i in range(10): box(p, ((pts[i][0]), (pts[i][1] + pts[i + 1][1]) / 2, (pts[i][2] + pts[i + 1][2]) / 2), (0.8, 0.27, 0.04), "canvas")
    for s in (-1, 1): cyl(p, (0, s * 1.3, 0.75), (0, s * 1.4, 1.3), 0.02, "rope", 4)
    return finish(p)

@piece("canopy_props", (9, 60, 0))
def CK_KitchenFire():
    p = P("CK_KitchenFire")
    for (x, y) in ring(0.7, 9): lump(p, (x, y, 0.12), (0.2, 0.2, 0.15), "stone", int(x * 100 + y * 10), 0.25)
    for i in range(3): cyl(p, (-0.4, -0.3 + i * 0.3, 0.1), (0.4, 0.3 - i * 0.3, 0.15), 0.07, "char", 5)
    lump(p, (0, 0, 0.2), (0.25, 0.25, 0.12), "ember", 110, 0.3)
    for (a, b) in (((-0.8, 0), (0, 0)), ((0.8, 0), (0, 0))): cyl(p, (a[0], a[1], 0), (b[0] * 0.2, b[1], 1.3), 0.04, "beam", 4)
    cyl(p, (0, 0, 0.7), (0, 0, 1.1), 0.35, "iron", 10, 0.3)    # the pot
    return finish(p)

@piece("canopy_props", (13, 60, 0))
def CK_ArmouryRack():
    p = P("CK_ArmouryRack")
    box(p, (0, 0, 0.1), (2.4, 0.5, 0.2), "beam"); box(p, (0, 0.15, 1.6), (2.4, 0.1, 0.1), "beam")
    for x in (-1.15, 1.15): box(p, (x, 0, 0.9), (0.1, 0.4, 1.8), "beam")
    for i in range(5):
        x = -0.9 + i * 0.45
        cyl(p, (x, 0.05, 0.2), (x, 0.12, 1.65), 0.025, "iron", 5); box(p, (x, 0.1, 1.45), (0.18, 0.04, 0.05), "brass")
    return finish(p)

@piece("canopy_props", (17, 60, 0))
def CK_HealerShelf():
    p = P("CK_HealerShelf"); rnd = random.Random(120)
    for z in (0.05, 0.7, 1.35): box(p, (0, 0, z), (2.0, 0.45, 0.06), "plank")
    for x in (-0.97, 0.97): box(p, (x, 0, 0.85), (0.06, 0.45, 1.7), "beam")
    for z in (0.08, 0.73, 1.38):
        for i in range(5):
            x = -0.8 + i * 0.4 + rnd.uniform(-0.05, 0.05)
            cyl(p, (x, 0, z), (x, 0, z + 0.25), 0.07, rnd.choice(("bottle_green", "bottle_red", "clay")), 6, 0.04)
    return finish(p)

@piece("canopy_props", (21, 60, 0))
def CK_BoatHull():
    p = P("CK_BoatHull")
    for i in range(7):
        y = -2.1 + i * 0.7; w = 0.55 + 0.5 * math.sin(math.pi * (i + 0.5) / 7)
        box(p, (0, y, 0.12), (w * 2, 0.6, 0.06), "plank")
        for s in (-1, 1): box(p, (s * w, y, 0.4), (0.06, 0.6, 0.55), "plank_old", (0, s * math.radians(-12), 0))
    for (x, y) in ((-0.9, -2.6), (0.9, -2.6), (-0.9, 2.6), (0.9, 2.6)): box(p, (x, y, 0.25), (0.25, 0.25, 0.5), "beam")   # trestles
    return finish(p)

@piece("canopy_props", (26, 60, 0))
def CK_RopeCoil():
    p = P("CK_RopeCoil")
    for k in range(4): cyl(p, (0, 0, k * 0.06), (0, 0, k * 0.06 + 0.06), 0.35 - k * 0.03, "rope", 12)
    return finish(p)

@piece("canopy_props", (29, 60, 0))
def CK_ResinPot():
    p = P("CK_ResinPot")
    cyl(p, (0, 0, 0), (0, 0, 0.45), 0.25, "pot", 10, 0.18); disc(p, (0, 0, 0.44), 0.17, 0.17, "ember", 130, 10, 0.05)
    return finish(p)

@piece("canopy_props", (32, 60, 0))
def CK_RainBarrel():
    p = P("CK_RainBarrel")
    cyl(p, (0, 0, 0), (0, 0, 1.0), 0.45, "plank_old", 12, 0.42)
    for z in (0.15, 0.85): cyl(p, (0, 0, z), (0, 0, z + 0.06), 0.47, "iron", 12)
    disc(p, (0, 0, 0.95), 0.4, 0.4, "water", 131, 12, 0.0)
    return finish(p)

@piece("canopy_props", (35, 60, 0))
def CK_Lantern():
    p = P("CK_Lantern")
    cyl(p, (0, 0, 0), (0, 0, 2.0), 0.06, "beam", 5); cyl(p, (0, 0, 2.0), (0.35, 0, 2.0), 0.03, "beam", 4)
    box(p, (0.35, 0, 1.75), (0.18, 0.18, 0.26), "glass"); box(p, (0.35, 0, 1.9), (0.22, 0.22, 0.04), "iron")
    return finish(p)

# ================================================================ the Keep's War floor (Chapter IX's War Council)

@piece("keep", (0, 90, 0))
def KW_Floor():
    p = P("KW_Floor")
    for i in range(4):
        for j in range(4): box(p, (-1.5 + i, -1.5 + j, -0.05), (0.97, 0.97, 0.1), "stone_keep" if (i + j) % 2 else "stone_keep_dark")
    return finish(p)

@piece("keep", (5, 90, 0))
def KW_Column():
    p = P("KW_Column")
    box(p, (0, 0, 0.2), (1.2, 1.2, 0.4), "stone_keep_dark"); cyl(p, (0, 0, 0.4), (0, 0, 6.6), 0.42, "stone_keep", 12)
    box(p, (0, 0, 6.8), (1.2, 1.2, 0.4), "stone_keep_dark")
    return finish(p)

@piece("keep", (8, 90, 0))
def KW_Banner():
    p = P("KW_Banner")
    cyl(p, (-0.65, 0, 2.6), (0.65, 0, 2.6), 0.04, "gold", 6)
    box(p, (0, 0, 1.4), (1.1, 0.03, 2.3), "banner_red")
    for s in (-1, 1): box(p, (s * 0.27, 0, 0.15), (0.55, 0.03, 0.4), "banner_red", (0, s * math.radians(-40), 0))   # the swallowtail
    lump(p, (0, -0.03, 1.8), (0.22, 0.02, 0.22), "gold", 140, 0.05)     # Vane's eye in gold
    return finish(p)

@piece("keep", (11, 90, 0))
def KW_Table():
    p = P("KW_Table")
    cyl(p, (0, 0, 0.78), (0, 0, 0.88), 2.3, "beam", 24); cyl(p, (0, 0, 0), (0, 0, 0.78), 0.5, "beam", 10, 0.35)
    disc(p, (0, 0, 0.885), 1.8, 1.8, "map_paper", 141, 24, 0.02)
    for i in range(6):   # red campaign lines on the map
        a = i * 1.05; box(p, (math.cos(a) * 0.7, math.sin(a) * 0.7, 0.895), (0.9, 0.025, 0.004), "banner_red", (0, 0, a + 0.4))
    return finish(p)

@piece("keep", (16, 90, 0))
def KW_Stool():
    p = P("KW_Stool")
    box(p, (0, 0, 0.42), (0.5, 0.5, 0.08), "plank")
    for (x, y) in ((-0.2, -0.2), (0.2, -0.2), (0.2, 0.2), (-0.2, 0.2)): box(p, (x, y, 0.2), (0.07, 0.07, 0.4), "beam")
    return finish(p)

@piece("keep", (18, 90, 0))
def KW_WeaponRack():
    p = P("KW_WeaponRack")
    box(p, (0, 0, 0.1), (2.2, 0.5, 0.2), "beam"); box(p, (0, 0.18, 1.7), (2.2, 0.1, 0.1), "beam")
    for i in range(5):
        x = -0.85 + i * 0.42
        cyl(p, (x, 0.05, 0.2), (x, 0.15, 2.1), 0.03, "iron", 5)
        if i % 2: box(p, (x, 0.1, 2.15), (0.28, 0.04, 0.3), "iron")     # a halberd's head
    return finish(p)

@piece("keep", (22, 90, 0))
def KW_RingLamp():
    p = P("KW_RingLamp")
    n = 16; pts = ring(1.6, n)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]; cyl(p, (a[0], a[1], 0), (b[0], b[1], 0), 0.06, "iron", 5)
    for (x, y) in pts[::2]: cyl(p, (x, y, 0.04), (x, y, 0.2), 0.05, "glass", 5)
    for (x, y) in pts[::4]: cyl(p, (x, y, 0), (0, 0, 2.5), 0.015, "iron", 4)
    cyl(p, (0, 0, 2.5), (0, 0, 6), 0.03, "iron", 4)
    return finish(p)

@piece("keep", (26, 90, 0))
def KW_WallMap():
    p = P("KW_WallMap")
    box(p, (0, 0, 1.3), (5.0, 0.06, 2.6), "map_paper"); box(p, (0, 0.03, 2.65), (5.2, 0.1, 0.12), "beam"); box(p, (0, 0.03, -0.05), (5.2, 0.1, 0.12), "beam")
    for i in range(7):
        box(p, (-2 + i * 0.7, -0.04, 1.3 + math.sin(i) * 0.6), (0.6, 0.01, 0.03), "ink", (0, math.radians(20 * math.sin(i * 2)), 0))
    return finish(p)

# ================================================================ run

def build_mine():
    fk.clear(); return fk.build(NAMES)

def render_mine():
    fk.setup_render()
    for g in ("canopy_tree", "canopy_camp", "canopy_props", "keep", "canopy_ways"): fk.render_cards(g)
    # one dressed deck, as the game's camera sees it
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    made = []
    def put(name, loc, rz=0.0, s=(1, 1, 1)):
        o = bpy.data.objects[name].copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(loc); o.rotation_euler = (0, 0, rz); o.scale = s; o.hide_render = False; made.append(o); return o
    c = Vector((0, -300, 0))
    put("CK_Trunk", c + Vector((0, 0, -10)), 0, (3, 3, 4)); put("CK_Deck", c)
    put("CK_PlansTable", c + Vector((0, -5.5, 0)), 0.2); put("CK_MessHall", c + Vector((5.5, 2, 0)), 1.2); put("CK_HutRound", c + Vector((-6, 2, 0)), 2.2)
    put("CK_Hammock", c + Vector((-3, -7, 0)), 0.8); put("CK_KitchenFire", c + Vector((4, -5, 0))); put("CK_RainBarrel", c + Vector((7, -3, 0)))
    put("CK_Lantern", c + Vector((-1.5, -7.5, 0))); put("CK_RopeCoil", c + Vector((2, 7, 0))); put("CK_Bridge", c + Vector((0, -12, -0.05)))
    put("CK_Bridge", c + Vector((0, -16, -0.3))); put("CK_Crown", c + Vector((0, 4, 18)), 0, (1.4, 1.4, 1.4)); put("CK_CrownDark", c + Vector((14, 6, -14)))
    for k in range(12): a = k * math.tau / 12; put("CK_Rail", c + Vector((math.cos(a) * 9.6, math.sin(a) * 9.6, 0)), a + math.pi / 2)
    fk._shoot("canopy_deck", (22, -330, 22), tuple(c + Vector((0, 0, 1))))
    for o in made: bpy.data.objects.remove(o, do_unlink=True)

def export_mine():
    os.makedirs(OUT_CANOPY, exist_ok=True); os.makedirs(OUT_KEEP, exist_ok=True)
    for n in NAMES:
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        out = OUT_KEEP if n.startswith("KW_") else OUT_CANOPY
        bpy.ops.export_scene.fbx(filepath=os.path.join(out, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    import json
    if "build" in args:
        faces = build_mine(); bpy.ops.wm.save_as_mainfile(filepath=BLEND); print("CANOPYKIT faces", json.dumps(faces))
    if "render" in args: render_mine()
    if "ways" in args: fk.setup_render(); fk.render_cards("canopy_ways", cols=2)
    if "export" in args: export_mine()
