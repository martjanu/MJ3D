# Chapter XII, the Keep's own kit (the interiors audit, the user, 2026-11-09): the Keep's inside stops borrowing.
# Before this the rooms were plane floors and Vellmark's city-kit stone boxes, the braziers Chapter X's, the stairs,
# chest and cart Kenney's, and the furniture Ashvale's (Chapter I). The user chose new pieces that are the Keep's alone,
# in the palette of the Crown Council Hall's CK_ set (crown_hall.py), so the hall and the Keep read as one building:
# pale granite in ashlar courses over a dark dado, polished marble floors, black oak, crimson and gold.
# Stylized low-poly, flat shaded (the art rules), real sizes in metres, built on forest_kit.py's helpers.
# Blender: X right, Y back (the front faces -Y = Unity +Z), Z up; origins at the foot.
#   shell      KW_WallBay (4 m of wall, 5 m high, 0.7 thick, both faces dressed: the builder tiles and scales it along
#              each wall run), KW_WallPier (a fluted pier at corners and door jambs), KW_DoorArch (over a 3 m door gap),
#              KW_FloorHall (4 x 4 m of marble), KW_FloorDark (4 x 4 m of dark granite flags), KW_CaveFloor (4 x 4 m
#              of rock, the history mine), KW_LawnTile (10 x 10 m, mown in stripes), KW_MeadowTile (10 x 10 m of rough
#              grass, the history village), KW_GravelTile (the avenue: 12 m
#              wide, 4 m long, granite kerbs), KW_LaneTile (4 x 4 m of rutted dirt, the history village),
#              KW_Runner (4 m wide, 2 m long: the crimson carpet), KW_Hedge (2 m of clipped hedge), KW_CityGround
#              (40 x 40 m of paving, Ring II beyond the Golden Wall)
#   props      KW_Brazier, KW_Stairs (a flight up to a dark stairwell arch; foot at the origin, rising to +Z in
#              Unity), KW_GrandStair (the Great Hall's), KW_Chest (the Crown's chest in the Vault), KW_Cart (the
#              village's tax cart, her past), KW_WardCrystal, KW_CrystalShards, KW_Dais (8 x 8, under the throne),
#              KW_Balcony (the facade's), KW_GardenUrn (a plinth with an urn and a clipped ball)
#   furniture  KW_ArchiveShelf, KW_ArchiveShelfB (double-sided), KW_ClerkDesk, KW_ArmourStand, KW_GoldHoard,
#              KW_PayCounter, KW_RuneTable, KW_SanctumDesk, KW_JudgeBench, KW_CourtPew
# Unity: CanopyKitSetup reads this file's colour table (the "keep_*" keys) and remaps the models.
# Run: blender -b --factory-startup --python ch12_keep_kit.py -- build render export
import bpy, math, os, random, sys
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forest_kit as fk
from forest_kit import P, box, cyl, lump, disc, finish

ROOT = fk.ROOT
OUT_KEEP = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Keep"
BLEND = ROOT + r"\Blender\Ch12_KeepKit.blend"

fk.SPEC.update({
    "keep_granite": ((0.62, 0.62, 0.6), 0.85), "keep_granite_light": ((0.74, 0.73, 0.7), 0.85),
    "keep_granite_dark": ((0.36, 0.36, 0.37), 0.85), "keep_dado": ((0.22, 0.2, 0.22), 0.8),
    "keep_marble": ((0.82, 0.8, 0.76), 0.4), "keep_marble_dark": ((0.3, 0.29, 0.3), 0.4),
    "keep_crimson": ((0.5, 0.08, 0.1), 0.9), "keep_velvet": ((0.32, 0.05, 0.08), 0.95),
    "keep_gold": ((0.84, 0.66, 0.26), 0.3, 0.85), "keep_oak": ((0.13, 0.09, 0.07), 0.7),
    "keep_iron": ((0.1, 0.1, 0.11), 0.5, 0.6), "keep_steel": ((0.6, 0.62, 0.65), 0.35, 0.8),
    "keep_void": ((0.02, 0.02, 0.025), 0.95), "keep_violet": ((0.62, 0.36, 1.0), 0.2),
    "keep_crystal": ((0.55, 0.32, 0.9), 0.15), "keep_black_wax": ((0.08, 0.07, 0.08), 0.6),
    "keep_leather": ((0.35, 0.2, 0.12), 0.8), "keep_book_green": ((0.18, 0.3, 0.2), 0.8),
    "keep_book_blue": ((0.16, 0.2, 0.36), 0.8), "keep_lawn": ((0.3, 0.48, 0.2), 0.95),
    "keep_lawn_light": ((0.38, 0.56, 0.24), 0.95), "keep_hedge": ((0.13, 0.27, 0.12), 0.9),
    "keep_hedge_light": ((0.2, 0.36, 0.15), 0.9), "keep_gravel": ((0.72, 0.68, 0.6), 0.95),
    "keep_paving": ((0.56, 0.54, 0.5), 0.9), "keep_flame": ((1.0, 0.7, 0.3), 0.5), "keep_ember": ((1.0, 0.45, 0.1), 0.5),
})
NAMES = []

def piece(group, at):
    def deco(fn):
        fk.PIECES[fn.__name__] = (group, fn); fk.HOME[fn.__name__] = Vector(at); NAMES.append(fn.__name__); return fn
    return deco

def ring(r, n, ph=0.0):
    return [(math.cos(ph + 2 * math.pi * i / n) * r, math.sin(ph + 2 * math.pi * i / n) * r) for i in range(n)]

def hoop(p, z, r, t, key, n=16):
    """a thin flat ring (a band round a bowl or a post)"""
    pts = ring(r, n)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]; cyl(p, (a[0], a[1], z), (b[0], b[1], z), t, key, 4)

def crown_mark(p, c, s, key="keep_gold", face=-1):
    """the Crown's mark: a band and three points, flat on a face (face -1: the front, -Y; +1: the back)"""
    x, y, z = c
    box(p, (x, y, z), (0.36 * s, 0.03, 0.1 * s), key)
    for dx in (-0.13, 0.0, 0.13):
        box(p, (x + dx * s, y, z + 0.1 * s), (0.08 * s, 0.03, 0.08 * s), key, (0, math.radians(45), 0))

def books(p, x0, x1, y, z, depth, seed, face=-1):
    """a row of books on a shelf from x0 to x1, spines to the given face"""
    rnd = random.Random(seed); x = x0
    keys = ("keep_crimson", "keep_leather", "keep_book_green", "keep_book_blue", "keep_leather", "keep_velvet")
    while x < x1 - 0.05:
        w = rnd.uniform(0.05, 0.11); h = rnd.uniform(0.24, 0.36)
        if x + w > x1: break
        lean = math.radians(rnd.uniform(-6, 6)) if rnd.random() < 0.1 else 0.0
        box(p, (x + w / 2, y, z + h / 2), (w * 0.94, depth, h), rnd.choice(keys), (0, lean, 0))
        if rnd.random() < 0.25: box(p, (x + w / 2, y + face * depth / 2, z + h * 0.8), (w * 0.95, 0.005, 0.02), "keep_gold")
        x += w

# ================================================================ the shell

@piece("keep12_shell", (0, 400, 0))
def KW_WallBay():
    p = P("KW_WallBay")
    box(p, (0, 0, 2.5), (4.0, 0.62, 5.0), "keep_granite_dark")               # the core, seen as the joints
    box(p, (0, 0, 0.15), (4.0, 0.84, 0.3), "keep_dado")                       # the plinth
    box(p, (0, 0, 0.75), (4.0, 0.7, 0.9), "keep_dado")                        # the dado
    box(p, (0, 0, 1.24), (4.0, 0.76, 0.08), "keep_granite_light")             # its moulding
    rnd = random.Random(12); z = 1.3; r = 0
    while z + 0.5 <= 4.45:                                                     # six ashlar courses, joints staggered
        row = [(-1.5, 1.0), (-0.5, 1.0), (0.5, 1.0), (1.5, 1.0)] if r % 2 == 0 else [(-1.75, 0.5), (-1.0, 1.0), (0.0, 1.0), (1.0, 1.0), (1.75, 0.5)]
        for (cx, w) in row:
            for s in (-1, 1):
                box(p, (cx, s * 0.325, z + 0.25), (w - 0.04, 0.03, 0.48), "keep_granite_light" if rnd.random() < 0.35 else "keep_granite")
        z += 0.52; r += 1
    box(p, (0, 0, 4.52), (4.0, 0.72, 0.14), "keep_granite_light")            # the cornice, a gold line in it
    box(p, (0, 0, 4.62), (4.0, 0.74, 0.05), "keep_gold")
    box(p, (0, 0, 4.76), (4.0, 0.86, 0.22), "keep_granite")
    box(p, (0, 0, 4.94), (4.0, 0.78, 0.12), "keep_granite_light")
    return finish(p)

@piece("keep12_shell", (6, 400, 0))
def KW_WallPier():
    p = P("KW_WallPier")
    box(p, (0, 0, 0.2), (1.12, 1.02, 0.4), "keep_dado"); box(p, (0, 0, 0.46), (1.02, 0.96, 0.12), "keep_granite_light")
    box(p, (0, 0, 2.66), (0.92, 0.9, 4.3), "keep_granite_light")
    for s in (-1, 1):
        for dx in (-0.24, 0.0, 0.24):                                          # the fluting on all four faces
            box(p, (dx, s * 0.451, 2.66), (0.07, 0.01, 3.8), "keep_granite_dark")
            box(p, (s * 0.461, dx, 2.66), (0.01, 0.07, 3.8), "keep_granite_dark")
    box(p, (0, 0, 4.86), (1.0, 0.98, 0.1), "keep_gold")
    box(p, (0, 0, 5.04), (1.16, 1.12, 0.26), "keep_granite"); box(p, (0, 0, 5.22), (1.04, 1.0, 0.1), "keep_granite_light")
    return finish(p)

@piece("keep12_shell", (10, 400, 0))
def KW_DoorArch():
    p = P("KW_DoorArch")
    n, span = 9, 3.2; top = 4.45
    for i in range(n):
        x0 = -span / 2 + i * span / n; cx = x0 + span / n / 2
        t = max(-1.0, min(1.0, cx / 1.5)); zb = 3.3 + 0.75 * math.sqrt(max(0.0, 1 - t * t))
        key = "keep_granite_light" if i % 2 else "keep_granite"
        if i == n // 2: zb -= 0.16; key = "keep_granite_light"                # the keystone hangs lower
        box(p, (cx, 0, (zb + top) / 2), (span / n, 0.62, top - zb), "keep_granite_dark")
        box(p, (cx, 0, (zb + top) / 2), (span / n - 0.03, 0.7, top - zb), key)
    for s in (-1, 1): crown_mark(p, (0, s * 0.36, 4.12), 1.0)
    box(p, (0, 0, 4.52), (span, 0.72, 0.14), "keep_granite_light"); box(p, (0, 0, 4.62), (span, 0.74, 0.05), "keep_gold")
    box(p, (0, 0, 4.76), (span, 0.86, 0.22), "keep_granite"); box(p, (0, 0, 4.94), (span, 0.78, 0.12), "keep_granite_light")
    return finish(p)

@piece("keep12_shell", (16, 400, 0))
def KW_FloorHall():
    p = P("KW_FloorHall")
    box(p, (0, 0, -0.06), (4.0, 4.0, 0.1), "keep_marble_dark")
    for (x, y) in ((-1, -1), (1, -1), (1, 1), (-1, 1)): box(p, (x, y, -0.04), (1.95, 1.95, 0.08), "keep_marble")
    box(p, (0, 0, -0.037), (0.62, 0.62, 0.08), "keep_marble_dark", (0, 0, math.radians(45)))
    box(p, (0, 0, -0.036), (0.26, 0.26, 0.08), "keep_gold", (0, 0, math.radians(45)))
    return finish(p)

@piece("keep12_shell", (22, 400, 0))
def KW_FloorDark():
    p = P("KW_FloorDark")
    box(p, (0, 0, -0.06), (4.0, 4.0, 0.1), "keep_dado")
    rnd = random.Random(31); y = -2.0
    for row, h in enumerate((1.3, 1.4, 1.3)):
        cuts = [-2.0, -0.6 + row * 0.5, 0.9 - row * 0.3, 2.0] if row != 1 else [-2.0, -0.2, 2.0]
        for a, b in zip(cuts, cuts[1:]):
            box(p, ((a + b) / 2, y + h / 2, -0.04 + rnd.uniform(-0.004, 0.0)), (b - a - 0.05, h - 0.05, 0.08), "keep_granite_dark" if rnd.random() < 0.6 else "keep_granite")
        y += h
    return finish(p)

@piece("keep12_shell", (28, 400, 0))
def KW_CaveFloor():
    p = P("KW_CaveFloor")
    box(p, (0, 0, -0.08), (4.0, 4.0, 0.12), "stone_dark")
    rnd = random.Random(41)
    for i in range(7):
        lump(p, (rnd.uniform(-1.6, 1.6), rnd.uniform(-1.6, 1.6), -0.04), (rnd.uniform(0.4, 0.8), rnd.uniform(0.4, 0.8), 0.06), "stone" if i % 2 else "stone_dark", 400 + i, 0.25)
    return finish(p)

@piece("keep12_shell", (36, 400, 0))
def KW_LawnTile():
    p = P("KW_LawnTile")
    box(p, (0, 0, -0.055), (10.0, 10.0, 0.1), "keep_lawn")
    for x in (-2.5, 2.5): box(p, (x, 0, -0.05), (2.5, 10.0, 0.1), "keep_lawn_light")   # mown stripes, 2.5 m
    return finish(p)

@piece("keep12_shell", (36, 412, 0))
def KW_MeadowTile():
    p = P("KW_MeadowTile")                                                      # the village's rough grass (her past), never mown
    box(p, (0, 0, -0.055), (10.0, 10.0, 0.1), "keep_lawn")
    rnd = random.Random(37)
    for i in range(9):
        disc(p, (rnd.uniform(-4, 4), rnd.uniform(-4, 4), -0.004), rnd.uniform(0.8, 1.8), rnd.uniform(0.6, 1.4),
             "keep_lawn_light" if i % 3 else "grass_dry", 370 + i, 9, 0.25, 0.0)
    return finish(p)

@piece("keep12_shell", (50, 400, 0))
def KW_GravelTile():
    p = P("KW_GravelTile")
    box(p, (0, 0, -0.05), (12.0, 4.0, 0.1), "keep_gravel")
    for s in (-1, 1): box(p, (s * 5.85, 0, -0.01), (0.3, 4.0, 0.18), "keep_granite_light")
    rnd = random.Random(52)
    for i in range(10): disc(p, (rnd.uniform(-5, 5), rnd.uniform(-1.8, 1.8), 0.0), rnd.uniform(0.2, 0.5), rnd.uniform(0.15, 0.35), "keep_paving", 520 + i, 7, 0.2, 0.004)
    return finish(p)

@piece("keep12_shell", (60, 400, 0))
def KW_LaneTile():
    p = P("KW_LaneTile")
    box(p, (0, 0, -0.05), (4.0, 4.0, 0.1), "mud")
    for x in (-0.75, 0.75): box(p, (x, 0, -0.003), (0.22, 4.0, 0.01), "wheel")
    for s in (-1, 1): box(p, (s * 1.85, 0, -0.002), (0.3, 4.0, 0.01), "grass_dry")
    return finish(p)

@piece("keep12_shell", (66, 400, 0))
def KW_Runner():
    p = P("KW_Runner")
    box(p, (0, 0, 0.01), (4.0, 2.0, 0.02), "keep_crimson")
    for s in (-1, 1):
        box(p, (s * 1.78, 0, 0.012), (0.12, 2.0, 0.02), "keep_gold"); box(p, (s * 1.92, 0, 0.011), (0.16, 2.0, 0.02), "keep_velvet")
    box(p, (0, 0, 0.012), (0.5, 0.5, 0.02), "keep_gold", (0, 0, math.radians(45)))
    box(p, (0, 0, 0.013), (0.34, 0.34, 0.02), "keep_crimson", (0, 0, math.radians(45)))
    return finish(p)

@piece("keep12_shell", (72, 400, 0))
def KW_Hedge():
    p = P("KW_Hedge")
    box(p, (0, 0, 1.15), (2.0, 1.1, 2.3), "keep_hedge")
    rnd = random.Random(70)
    for s in (-1, 1):
        for i in range(4):
            for k in range(4):                                                  # leafy swells, overlapping, irregular
                lump(p, (-0.75 + i * 0.5 + rnd.uniform(-0.1, 0.1), s * 0.5, 0.35 + k * 0.56 + rnd.uniform(-0.08, 0.08)),
                     (rnd.uniform(0.3, 0.42), 0.1, rnd.uniform(0.28, 0.38)), "keep_hedge_light" if rnd.random() < 0.35 else "keep_hedge",
                     700 + i * 7 + k + (s > 0) * 50, 0.3, 1, (0, rnd.uniform(-0.6, 0.6), 0))
    for i in range(4): lump(p, (-0.75 + i * 0.5, 0, 2.28), (0.34, 0.5, 0.08), "keep_hedge_light", 760 + i, 0.25)
    return finish(p)

@piece("keep12_shell", (80, 400, 0))
def KW_CityGround():
    p = P("KW_CityGround")
    box(p, (0, 0, -0.06), (40.0, 40.0, 0.1), "keep_paving")
    for (c, s) in (((0, 0), (6.0, 40.0)), ((0, 0), (40.0, 6.0))): box(p, (c[0], c[1], -0.055), (s[0], s[1], 0.1), "keep_gravel")
    for (x, y) in ((-11, -11), (11, -11), (11, 11), (-11, 11)): box(p, (x, y, -0.05), (12.0, 12.0, 0.1), "keep_granite")
    return finish(p)

# ================================================================ props

@piece("keep12_props", (0, 440, 0))
def KW_Brazier():
    p = P("KW_Brazier")
    box(p, (0, 0, 0.08), (0.7, 0.7, 0.16), "keep_dado"); box(p, (0, 0, 0.2), (0.56, 0.56, 0.1), "keep_granite_light")
    cyl(p, (0, 0, 0.25), (0, 0, 0.78), 0.17, "keep_granite", 8, 0.13)
    hoop(p, 0.8, 0.16, 0.035, "keep_gold", 8)
    cyl(p, (0, 0, 0.82), (0, 0, 1.08), 0.2, "keep_iron", 12, 0.5)
    hoop(p, 1.08, 0.52, 0.035, "keep_gold", 14)
    for (x, y) in ring(0.36, 4, math.radians(45)):
        cyl(p, (x * 0.5, y * 0.5, 0.86), (x * 1.25, y * 1.25, 1.14), 0.025, "keep_gold", 4)    # four claws round the bowl
    for i in range(4): lump(p, (0, 0, 1.05), (0.38, 0.38, 0.1), "char", 90 + i, 0.3)
    lump(p, (0, 0, 1.1), (0.26, 0.26, 0.08), "keep_ember", 95, 0.3)
    return finish(p)

def _flight(p, w, n, run, rise, runner_w):
    """n steps up toward -Y from the origin, w wide: solid granite, a crimson runner held by gold rods"""
    for i in range(n):
        y = -(i + 0.5) * run; h = (i + 1) * rise
        box(p, (0, y, h / 2), (w, run, h), "keep_granite")
        box(p, (0, y + run / 2 - 0.03, h - 0.015), (w, 0.06, 0.03), "keep_granite_light")    # the nosing
        box(p, (0, y, h + 0.005), (runner_w, run, 0.012), "keep_crimson")
        box(p, (0, y + run / 2 + 0.006, h - rise / 2), (runner_w, 0.012, rise), "keep_crimson")                  # and over the riser
        box(p, (0, y + run / 2 - 0.05, h + 0.02), (runner_w + 0.12, 0.025, 0.025), "keep_gold")

def _portal(p, y, z, w, h, depth):
    """the dark stairwell the flight climbs into: a framed arch in the stair tower, dressed like the walls all round"""
    W, D, H = w + 2.0, 1.6, z + h + 1.0; yc = y - depth / 2 - D / 2
    box(p, (0, yc, H / 2), (W, D, H), "keep_granite_dark")
    box(p, (0, yc, 0.6), (W + 0.12, D + 0.12, 1.2), "keep_dado")
    rnd = random.Random(int(w * 10)); zz = 1.3; r = 0
    while zz + 0.5 <= H - 0.5:                                                 # ashlar on the back and the sides
        off = 0.0 if r % 2 == 0 else 0.5
        x = -W / 2 + off
        while x < W / 2 - 0.05:
            x1 = min(W / 2, x + 1.0); cx = (max(x, -W / 2) + x1) / 2; bw = x1 - max(x, -W / 2)
            box(p, (cx, yc - D / 2 - 0.015, zz + 0.25), (bw - 0.04, 0.03, 0.48), "keep_granite_light" if rnd.random() < 0.35 else "keep_granite")
            x = x1
        for s in (-1, 1):
            box(p, (s * (W / 2 + 0.015), yc, zz + 0.25), (0.03, D - 0.04 - (0.5 if r % 2 else 0), 0.48), "keep_granite")
        zz += 0.52; r += 1
    box(p, (0, yc, H - 0.2), (W + 0.16, D + 0.16, 0.22), "keep_granite"); box(p, (0, yc, H - 0.31), (W + 0.1, D + 0.1, 0.05), "keep_gold")
    box(p, (0, yc, H - 0.04), (W + 0.06, D + 0.06, 0.1), "keep_granite_light")
    box(p, (0, y - depth / 2, z + h / 2), (w, depth, h), "keep_void")
    for s in (-1, 1): box(p, (s * (w / 2 + 0.25), y, z + h / 2), (0.5, depth + 0.1, h), "keep_granite_light")
    box(p, (0, y, z + h + 0.25), (w + 1.0, depth + 0.1, 0.5), "keep_granite_light")
    crown_mark(p, (0, y + depth / 2 + 0.06, z + h + 0.2), 1.2)

@piece("keep12_props", (4, 440, 0))
def KW_Stairs():
    p = P("KW_Stairs")
    n, run, rise, w = 10, 0.32, 0.24, 3.0
    _flight(p, w, n, run, rise, 1.6)
    top, depth = n * rise, n * run
    ang = math.atan2(top, depth); L = math.hypot(top, depth)
    for s in (-1, 1):
        box(p, (s * 1.65, -depth / 2, top / 2 + 0.35), (0.3, L, 0.9), "keep_granite_light", (-ang, 0, 0))   # the cheek walls
        box(p, (s * 1.65, 0.1, 0.65), (0.42, 0.42, 1.3), "keep_granite"); lump(p, (s * 1.65, 0.1, 1.42), (0.14, 0.14, 0.14), "keep_gold", 110 + s, 0.05)
    box(p, (0, -depth - 0.6, top / 2), (w + 0.6, 1.2, top), "keep_granite")                                     # the landing
    box(p, (0, -depth - 0.6, top + 0.005), (1.6, 1.2, 0.012), "keep_crimson")
    _portal(p, -depth - 1.35, top, 2.4, 3.0, 0.3)
    return finish(p)

@piece("keep12_props", (12, 440, 0))
def KW_GrandStair():
    p = P("KW_GrandStair")
    n, run, rise, w = 12, 0.4, 0.25, 6.0
    _flight(p, w, n, run, rise, 2.6)
    top, depth = n * rise, n * run
    ang = math.atan2(top, depth); L = math.hypot(top, depth)
    for s in (-1, 1):
        box(p, (s * 3.15, -depth / 2, top / 2 - 0.1), (0.3, L, 0.5), "keep_granite", (-ang, 0, 0))             # the string
        box(p, (s * 3.15, -depth / 2, top / 2 + 0.95), (0.26, L, 0.12), "keep_granite_light", (-ang, 0, 0))    # the rail
        for k in range(11):                                                                                      # balusters
            y = -0.3 - k * (depth - 0.6) / 10; z = -y * top / depth
            cyl(p, (s * 3.15, y, z + 0.1), (s * 3.15, y, z + 0.85), 0.06, "keep_granite_light", 6, 0.04)
        box(p, (s * 3.15, 0.15, 0.7), (0.5, 0.5, 1.4), "keep_granite"); lump(p, (s * 3.15, 0.15, 1.55), (0.18, 0.18, 0.18), "keep_gold", 120 + s, 0.05)
    box(p, (0, -depth - 0.6, top / 2), (w + 0.6, 1.2, top), "keep_granite")
    box(p, (0, -depth - 0.6, top + 0.005), (2.6, 1.2, 0.012), "keep_crimson")
    _portal(p, -depth - 1.35, top, 3.6, 3.6, 0.3)
    for s in (-1, 1):                                                                                            # banners by the arch
        box(p, (s * 2.9, -depth - 1.25, top + 2.0), (0.9, 0.03, 2.4), "keep_crimson")
        box(p, (s * 2.9, -depth - 1.24, top + 3.22), (1.0, 0.05, 0.06), "keep_gold")
        crown_mark(p, (s * 2.9, -depth - 1.22, top + 2.3), 1.0)
    return finish(p)

@piece("keep12_props", (22, 440, 0))
def KW_Chest():
    p = P("KW_Chest")
    box(p, (0, 0, 0.3), (1.2, 0.78, 0.6), "keep_oak")
    vs = cyl(p, (-0.6, 0, 0.6), (0.6, 0, 0.6), 0.39, "keep_oak", 12)
    for v in vs:
        if v.co.z < 0.6: v.co.z = 0.6                                           # the lid: a half drum on the box
    for x in (-0.45, 0.0, 0.45):
        box(p, (x, 0, 0.3), (0.08, 0.82, 0.62), "keep_gold")
        vs = cyl(p, (x - 0.04, 0, 0.6), (x + 0.04, 0, 0.6), 0.415, "keep_gold", 12)
        for v in vs:
            if v.co.z < 0.6: v.co.z = 0.6
    for (x, y) in ((-0.58, -0.37), (0.58, -0.37), (0.58, 0.37), (-0.58, 0.37)): box(p, (x, y, 0.08), (0.1, 0.1, 0.16), "keep_gold")
    box(p, (0, -0.4, 0.5), (0.26, 0.03, 0.3), "keep_gold"); box(p, (0, -0.42, 0.45), (0.06, 0.02, 0.1), "keep_iron")   # the lock
    crown_mark(p, (0, -0.42, 0.3), 0.9, "keep_gold")
    return finish(p)

@piece("keep12_props", (26, 440, 0))
def KW_Cart():
    p = P("KW_Cart")
    box(p, (0, 0, 0.82), (1.5, 2.2, 0.1), "plank_old")
    for s in (-1, 1):
        box(p, (s * 0.72, 0, 1.05), (0.06, 2.2, 0.4), "plank_old"); box(p, (0, s * 1.08, 1.05), (1.5, 0.06, 0.4), "plank_old")
        cyl(p, (s * 0.84, 0.2, 0.55), (s * 0.94, 0.2, 0.55), 0.55, "wheel", 12)                                  # wheels
        for k in range(6):
            a = k * math.pi / 3; cyl(p, (s * 0.89, 0.2, 0.55), (s * 0.89, 0.2 + math.cos(a) * 0.5, 0.55 + math.sin(a) * 0.5), 0.025, "beam", 4)
        cyl(p, (s * 0.5, -1.1, 0.78), (s * 0.4, -2.7, 0.45), 0.05, "beam", 5)                                    # the shafts
    cyl(p, (-0.95, 0.2, 0.55), (0.95, 0.2, 0.55), 0.05, "iron", 6)
    rnd = random.Random(26)
    for i in range(6):                                                                                            # the winter's grain, sacked
        lump(p, (rnd.uniform(-0.45, 0.45), -0.7 + i * 0.3, 1.12 + (i % 2) * 0.12), (0.3, 0.24, 0.22), "canvas", 260 + i, 0.15)
    return finish(p)

@piece("keep12_props", (30, 440, 0))
def KW_WardCrystal():
    p = P("KW_WardCrystal")
    box(p, (0, 0, 0.12), (0.9, 0.9, 0.24), "keep_granite_dark"); cyl(p, (0, 0, 0.24), (0, 0, 0.42), 0.4, "keep_granite", 8, 0.34)
    hoop(p, 0.42, 0.35, 0.03, "keep_gold", 8)
    cyl(p, (0, 0, 0.4), (0, 0, 1.5), 0.2, "keep_crystal", 6); cyl(p, (0, 0, 1.5), (0, 0, 1.95), 0.2, "keep_violet", 6, 0.0)
    for k, (x, y) in enumerate(ring(0.2, 4, 0.5)):
        h = 0.7 + 0.15 * (k % 2); tip = Vector((x * 2.2, y * 2.2, 0.4 + h))
        cyl(p, (x, y, 0.38), tuple(tip), 0.09, "keep_crystal", 6); cyl(p, tuple(tip), tuple(tip + (tip - Vector((x, y, 0.38))).normalized() * 0.25), 0.09, "keep_violet", 6, 0.0)
    return finish(p)

@piece("keep12_props", (34, 440, 0))
def KW_CrystalShards():
    p = P("KW_CrystalShards")
    rnd = random.Random(35)
    lump(p, (0, 0, 0.05), (0.5, 0.45, 0.12), "keep_granite_dark", 350, 0.3)
    for k in range(5):
        a = rnd.uniform(0, math.tau); r = rnd.uniform(0.0, 0.3); h = rnd.uniform(0.35, 0.8)
        b = Vector((math.cos(a) * r, math.sin(a) * r, 0.05)); t = b + Vector((math.cos(a) * r * 0.8, math.sin(a) * r * 0.8, h))
        cyl(p, tuple(b), tuple(t), rnd.uniform(0.06, 0.1), "keep_crystal", 6)
        cyl(p, tuple(t), tuple(t + (t - b).normalized() * 0.18), 0.08, "keep_violet", 6, 0.0)
    return finish(p)

@piece("keep12_props", (38, 440, 0))
def KW_Dais():
    p = P("KW_Dais")
    box(p, (0, 0.9, 0.3), (8.0, 6.2, 0.6), "keep_marble"); box(p, (0, 0.9, 0.04), (8.3, 6.5, 0.08), "keep_marble_dark")
    box(p, (0, -2.6, 0.2), (8.0, 0.8, 0.4), "keep_marble"); box(p, (0, -3.5, 0.1), (8.0, 1.0, 0.2), "keep_marble")    # two steps, front
    for z, y, d in ((0.6, 0.9, 6.2), (0.4, -2.6, 0.8), (0.2, -3.5, 1.0)):
        box(p, (0, y - d / 2 + 0.02, z - 0.02), (8.02, 0.05, 0.05), "keep_gold")
    for (z, y, d) in ((0.6, -2.0, 0.4), (0.4, -2.6, 0.8), (0.2, -3.5, 1.0)):                                     # the carpet up the steps
        box(p, (0, y, z + 0.006), (2.6, d, 0.012), "keep_crimson")
        for s in (-1, 1): box(p, (s * 1.36, y, z + 0.008), (0.1, d, 0.012), "keep_gold")
        box(p, (0, y - d / 2 + 0.01, z - 0.1), (2.6, 0.02, 0.2), "keep_crimson")                                    # over the riser
    box(p, (0, 0.9, 0.605), (5.0, 5.4, 0.012), "keep_crimson")
    return finish(p)

@piece("keep12_props", (48, 440, 0))
def KW_Balcony():
    p = P("KW_Balcony")
    box(p, (0, -0.7, 0.15), (3.6, 1.6, 0.3), "keep_granite"); box(p, (0, -0.7, 0.33), (3.7, 1.7, 0.06), "keep_granite_light")
    for x in (-1.3, 0.0, 1.3): box(p, (x, -0.4, -0.35), (0.3, 1.0, 0.7), "keep_granite_dark", (math.radians(-20), 0, 0))   # corbels
    for k in range(9):
        x = -1.6 + k * 0.4; cyl(p, (x, -1.45, 0.36), (x, -1.45, 1.2), 0.07, "keep_granite_light", 6, 0.05)
    for s in (-1, 1):
        for k in range(3): y = -0.2 - k * 0.42; cyl(p, (s * 1.7, y, 0.36), (s * 1.7, y, 1.2), 0.07, "keep_granite_light", 6, 0.05)
    box(p, (0, -1.45, 1.26), (3.6, 0.2, 0.12), "keep_granite"); box(p, (0, -1.45, 1.33), (3.62, 0.22, 0.03), "keep_gold")
    for s in (-1, 1): box(p, (s * 1.7, -0.7, 1.26), (0.2, 1.6, 0.12), "keep_granite")
    box(p, (0, -1.56, 0.75), (1.0, 0.03, 1.1), "keep_crimson"); crown_mark(p, (0, -1.58, 0.9), 1.0)
    return finish(p)

@piece("keep12_props", (54, 440, 0))
def KW_GardenUrn():
    p = P("KW_GardenUrn")
    box(p, (0, 0, 0.15), (2.2, 2.2, 0.3), "keep_granite_dark"); box(p, (0, 0, 0.36), (1.9, 1.9, 0.12), "keep_granite_light")
    box(p, (0, 0, 1.3), (1.6, 1.6, 1.8), "keep_granite"); box(p, (0, 0, 2.28), (1.8, 1.8, 0.16), "keep_granite_light")
    for s in (-1, 1): box(p, (0, s * 0.81, 1.4), (0.8, 0.02, 0.5), "keep_gold")                                     # the plaques
    cyl(p, (0, 0, 2.36), (0, 0, 2.5), 0.32, "keep_granite_light", 10)
    cyl(p, (0, 0, 2.5), (0, 0, 2.7), 0.14, "keep_granite", 8)
    cyl(p, (0, 0, 2.7), (0, 0, 3.15), 0.28, "keep_granite_light", 10, 0.52)                                         # the urn
    cyl(p, (0, 0, 3.15), (0, 0, 3.25), 0.56, "keep_granite", 10)
    lump(p, (0, 0, 3.7), (0.55, 0.55, 0.55), "keep_hedge", 541, 0.12, 2)                                             # a clipped ball
    return finish(p)

# ================================================================ furniture

def _shelf_frame(p, w, d, h, shelves):
    for s in (-1, 1): box(p, (s * (w / 2 - 0.05), 0, h / 2), (0.1, d, h), "keep_oak")
    box(p, (0, 0, h - 0.06), (w + 0.12, d + 0.08, 0.12), "keep_oak"); box(p, (0, 0, h + 0.03), (w + 0.2, d + 0.12, 0.06), "keep_gold")
    box(p, (0, 0, 0.06), (w, d, 0.12), "keep_oak"); box(p, (0, 0, h / 2), (w - 0.1, 0.04, h - 0.1), "keep_oak")      # the spine down the middle
    for z in shelves: box(p, (0, 0, z), (w - 0.1, d, 0.04), "keep_oak")

@piece("keep12_furniture", (0, 480, 0))
def KW_ArchiveShelf():
    p = P("KW_ArchiveShelf")
    w, d, h = 3.0, 0.8, 3.4; zs = [0.14 + i * 0.52 for i in range(6)]
    _shelf_frame(p, w, d, h, zs)
    for k, z in enumerate(zs):
        for s in (-1, 1): books(p, -1.4, 1.4, s * 0.2, z + 0.02, 0.34, 1000 + k * 2 + (s > 0), s)
    for s in (-1, 1): box(p, (0, s * (d / 2 + 0.01), h - 0.3), (0.5, 0.02, 0.16), "keep_gold")                       # the brass label
    return finish(p)

@piece("keep12_furniture", (5, 480, 0))
def KW_ArchiveShelfB():
    p = P("KW_ArchiveShelfB")
    w, d, h = 3.0, 0.8, 3.4; zs = [0.14 + i * 0.52 for i in range(6)]
    _shelf_frame(p, w, d, h, zs)
    for k, z in enumerate(zs):
        for s in (-1, 1):
            if k < 3: books(p, -1.4, 1.4, s * 0.2, z + 0.02, 0.34, 2000 + k * 2 + (s > 0), s)
            else:
                for c in range(7):                                                                                      # pigeonholes of rolled writs
                    x = -1.25 + c * 0.42; box(p, (x + 0.21, s * 0.2, z + 0.25), (0.03, 0.36, 0.48), "keep_oak")
                    for (dx, dz) in ((-0.07, 0.08), (0.07, 0.08), (0.0, 0.2)):
                        cyl(p, (x + dx, s * 0.02, z + 0.02 + dz), (x + dx, s * 0.36, z + 0.02 + dz), 0.05, "paper", 6)
                        if (c + k) % 3 == 0: cyl(p, (x + dx, s * 0.25, z + 0.02 + dz), (x + dx, s * 0.29, z + 0.02 + dz), 0.055, "wax_red", 6)
    return finish(p)

@piece("keep12_furniture", (10, 480, 0))
def KW_ClerkDesk():
    p = P("KW_ClerkDesk")
    box(p, (0, 0, 0.76), (1.8, 0.9, 0.06), "keep_oak"); box(p, (0, 0, 0.79), (1.6, 0.7, 0.01), "keep_leather")
    for s in (-1, 1): box(p, (s * 0.65, 0, 0.37), (0.5, 0.86, 0.74), "keep_oak")                                    # two drawer stacks
    for s in (-1, 1):
        for k in range(3): box(p, (s * 0.65, -0.44, 0.15 + k * 0.22), (0.4, 0.02, 0.16), "keep_oak"); box(p, (s * 0.65, -0.46, 0.18 + k * 0.22), (0.08, 0.02, 0.03), "keep_gold")
    box(p, (0, 0.3, 1.0), (1.8, 0.1, 0.4), "keep_oak")                                                              # the back rail with pigeonholes
    for k in range(6): box(p, (-0.75 + k * 0.3, 0.26, 0.98), (0.2, 0.02, 0.28), "paper")
    box(p, (-0.2, -0.1, 0.81), (0.6, 0.42, 0.03), "keep_leather"); box(p, (-0.2, -0.1, 0.83), (0.56, 0.38, 0.02), "paper")   # the open ledger
    box(p, (-0.2, -0.1, 0.835), (0.01, 0.38, 0.02), "keep_leather")
    for k in range(3): box(p, (0.55, 0.05, 0.82 + k * 0.05), (0.34, 0.26, 0.05), ("keep_crimson", "keep_leather", "keep_book_green")[k], (0, 0, 0.1 * k))
    cyl(p, (0.2, 0.0, 0.79), (0.2, 0.0, 0.85), 0.04, "keep_iron", 8); cyl(p, (0.2, 0.0, 0.85), (0.26, 0.05, 1.05), 0.008, "paper", 4)   # ink and quill
    cyl(p, (-0.75, 0.1, 0.79), (-0.75, 0.1, 0.82), 0.07, "keep_gold", 8); cyl(p, (-0.75, 0.1, 0.82), (-0.75, 0.1, 0.98), 0.025, "paper", 6)
    lump(p, (-0.75, 0.1, 1.02), (0.02, 0.02, 0.04), "keep_flame", 99, 0.1)
    return finish(p)

@piece("keep12_furniture", (15, 480, 0))
def KW_ArmourStand():
    p = P("KW_ArmourStand")
    box(p, (0, 0, 0.06), (0.8, 0.8, 0.12), "keep_oak"); cyl(p, (0, 0, 0.12), (0, 0, 1.55), 0.04, "keep_oak", 6)
    box(p, (0, 0, 1.48), (0.62, 0.06, 0.06), "keep_oak")
    lump(p, (0, -0.02, 1.25), (0.24, 0.16, 0.3), "keep_steel", 150, 0.05)                                           # breastplate
    for s in (-1, 1): lump(p, (s * 0.26, 0, 1.48), (0.13, 0.13, 0.08), "keep_steel", 151 + s, 0.08)              # pauldrons
    box(p, (0, -0.15, 0.9), (0.42, 0.03, 0.62), "keep_crimson"); crown_mark(p, (0, -0.17, 1.02), 0.7)               # the Royal Guard's tabard
    box(p, (0, -0.16, 0.6), (0.44, 0.03, 0.04), "keep_gold")
    cyl(p, (0, 0, 1.55), (0, 0, 1.78), 0.12, "keep_steel", 8); lump(p, (0, 0, 1.78), (0.12, 0.12, 0.08), "keep_steel", 155, 0.05)   # helm
    box(p, (0, -0.115, 1.66), (0.14, 0.02, 0.03), "keep_void")
    cyl(p, (0, 0.02, 1.85), (0, 0.18, 2.0), 0.035, "keep_crimson", 5, 0.015)                                         # plume
    cyl(p, (0.42, 0.1, 0.0), (0.38, 0.05, 2.2), 0.025, "keep_oak", 5); box(p, (0.38, 0.05, 2.15), (0.03, 0.26, 0.3), "keep_steel")   # halberd beside
    return finish(p)

@piece("keep12_furniture", (19, 480, 0))
def KW_GoldHoard():
    p = P("KW_GoldHoard")
    rnd = random.Random(19)
    for k in range(5): lump(p, (rnd.uniform(-0.7, 0.7), rnd.uniform(-0.4, 0.4), 0.0), (rnd.uniform(0.25, 0.45), rnd.uniform(0.25, 0.4), rnd.uniform(0.1, 0.2)), "keep_gold", 190 + k, 0.2)
    for i in range(3):                                                                                                   # bars, stacked
        for j in range(3 - i): box(p, (0.6 + (j - (2 - i) / 2) * 0.24, 0.35, 0.05 + i * 0.09), (0.2, 0.42, 0.08), "keep_gold")
    for k in range(3):
        x, y = -0.6 + k * 0.2, 0.42; cyl(p, (x, y, 0), (x, y, 0.04), 0.06, "keep_gold", 8); cyl(p, (x, y, 0.04), (x, y, 0.16), 0.015, "keep_gold", 5)
        cyl(p, (x, y, 0.16), (x, y, 0.26), 0.04, "keep_gold", 8, 0.07)
    for k in range(8):
        x, y = rnd.uniform(-0.9, 0.9), rnd.uniform(-0.7, -0.45); cyl(p, (x, y, 0.0), (x, y, 0.02 + 0.02 * (k % 3)), 0.06, "keep_gold", 8)
    return finish(p)

@piece("keep12_furniture", (23, 480, 0))
def KW_PayCounter():
    p = P("KW_PayCounter")
    box(p, (0, 0, 0.5), (2.2, 0.8, 1.0), "keep_oak"); box(p, (0, 0, 1.03), (2.3, 0.9, 0.06), "keep_granite_light")
    for x in (-0.75, 0.0, 0.75): box(p, (x, -0.41, 0.5), (0.6, 0.02, 0.7), "keep_oak"); box(p, (x, -0.42, 0.5), (0.5, 0.02, 0.6), "keep_crimson")
    crown_mark(p, (0, -0.44, 0.55), 1.0)
    cyl(p, (0.3, 0, 1.06), (0.3, 0, 1.12), 0.12, "brass", 8); cyl(p, (0.3, 0, 1.12), (0.3, 0, 1.6), 0.02, "brass", 6)   # the scales
    box(p, (0.3, 0, 1.6), (0.7, 0.03, 0.03), "brass")
    for s in (-1, 1):
        cyl(p, (0.3 + s * 0.34, 0, 1.6), (0.3 + s * 0.34, 0, 1.3), 0.005, "brass", 3)
        cyl(p, (0.3 + s * 0.34, 0, 1.28), (0.3 + s * 0.34, 0, 1.3), 0.12, "brass", 10)
    for k in range(4): x = -0.5 + k * 0.12; cyl(p, (x, -0.1, 1.06), (x, -0.1, 1.08 + 0.03 * k), 0.04, "keep_gold", 8)
    box(p, (-0.75, 0.05, 1.08), (0.45, 0.32, 0.04), "keep_leather"); box(p, (-0.75, 0.05, 1.1), (0.42, 0.3, 0.01), "paper")
    return finish(p)

@piece("keep12_furniture", (27, 480, 0))
def KW_RuneTable():
    p = P("KW_RuneTable")
    cyl(p, (0, 0, 0), (0, 0, 0.2), 0.95, "keep_granite_dark", 12); cyl(p, (0, 0, 0.2), (0, 0, 0.85), 0.6, "keep_granite", 12, 0.5)
    cyl(p, (0, 0, 0.85), (0, 0, 1.0), 0.85, "keep_granite_light", 12)
    hoop(p, 1.005, 0.6, 0.02, "keep_violet", 16)
    for (x, y) in ring(0.72, 8): box(p, (x, y, 1.005), (0.12, 0.03, 0.01), "keep_violet", (0, 0, math.atan2(y, x)))
    for (x, y) in ring(0.18, 3): cyl(p, (x, y, 1.0), (x * 0.4, y * 0.4, 1.3), 0.015, "keep_gold", 4)
    lump(p, (0, 0, 1.42), (0.15, 0.15, 0.15), "keep_crystal", 270, 0.02, 2)
    for k in range(24):                                                                                                  # the summoning circle on the floor
        a = k * math.tau / 24; b = (k + 0.7) * math.tau / 24
        box(p, ((math.cos(a) + math.cos(b)) * 1.25, (math.sin(a) + math.sin(b)) * 1.25, 0.004), (0.06, 0.48, 0.008), "keep_violet", (0, 0, (a + b) / 2))
    return finish(p)

@piece("keep12_furniture", (32, 480, 0))
def KW_SanctumDesk():
    p = P("KW_SanctumDesk")
    box(p, (0, 0, 0.74), (2.0, 1.0, 0.08), "keep_oak"); box(p, (0, 0, 0.79), (1.8, 0.8, 0.01), "keep_velvet")
    box(p, (0, 0, 0.785), (2.04, 1.04, 0.03), "keep_gold")
    for (x, y) in ((-0.9, -0.42), (0.9, -0.42), (0.9, 0.42), (-0.9, 0.42)): cyl(p, (x, y, 0), (x, y, 0.7), 0.06, "keep_oak", 6, 0.08)
    box(p, (0, 0.45, 0.4), (1.8, 0.04, 0.5), "keep_oak")
    for k in range(4): box(p, (-0.5 + k * 0.14, -0.1 + (k % 2) * 0.05, 0.81 + k * 0.004), (0.3, 0.4, 0.004), "paper", (0, 0, 0.2 * k - 0.3))
    box(p, (0.35, -0.05, 0.82), (0.5, 0.34, 0.03), "keep_void"); box(p, (0.35, -0.05, 0.84), (0.46, 0.3, 0.01), "paper")   # her black book
    cyl(p, (-0.75, 0.25, 0.8), (-0.75, 0.25, 0.84), 0.09, "keep_gold", 8); cyl(p, (-0.75, 0.25, 0.84), (-0.75, 0.25, 1.1), 0.02, "keep_gold", 5)
    box(p, (-0.75, 0.25, 1.1), (0.4, 0.03, 0.03), "keep_gold")
    for dx in (-0.18, 0.0, 0.18):                                                                                         # black candles, violet flames
        cyl(p, (-0.75 + dx, 0.25, 1.11), (-0.75 + dx, 0.25, 1.28 + (0.04 if dx == 0 else 0)), 0.025, "keep_black_wax", 6)
        lump(p, (-0.75 + dx, 0.25, 1.33 + (0.04 if dx == 0 else 0)), (0.02, 0.02, 0.045), "keep_violet", 330, 0.1)
    return finish(p)

@piece("keep12_furniture", (37, 480, 0))
def KW_JudgeBench():
    p = P("KW_JudgeBench")
    box(p, (0, 0, 0.7), (8.0, 1.0, 1.4), "keep_oak"); box(p, (0, 0, 1.43), (8.2, 1.2, 0.06), "keep_gold")
    for k in range(7):
        x = -3.4 + k * 1.13; box(p, (x, -0.51, 0.7), (0.9, 0.02, 1.0), "keep_oak"); box(p, (x, -0.52, 0.7), (0.76, 0.02, 0.86), "keep_crimson")
    crown_mark(p, (0, -0.55, 0.95), 1.6)
    box(p, (0, 3.1, 2.6), (6.0, 0.08, 5.0), "keep_crimson")                                                               # the drape behind the judge
    for s in (-1, 1): box(p, (s * 3.0, 3.06, 2.6), (0.1, 0.08, 5.0), "keep_gold")
    box(p, (0, 3.06, 5.1), (6.2, 0.12, 0.12), "keep_gold"); crown_mark(p, (0, 3.04, 3.6), 3.0)
    for k in range(3): box(p, (-1.0 + k * 1.0, 0.1, 1.48), (0.5, 0.36, 0.04), "keep_leather")                           # the court's books
    return finish(p)

@piece("keep12_furniture", (48, 480, 0))
def KW_CourtPew():
    p = P("KW_CourtPew")
    box(p, (0, 0, 0.45), (1.8, 0.48, 0.07), "keep_oak"); box(p, (0, 0.24, 0.9), (1.8, 0.07, 0.9), "keep_oak")
    for s in (-1, 1):
        box(p, (s * 0.88, 0.02, 0.6), (0.07, 0.56, 1.2), "keep_oak"); lump(p, (s * 0.88, 0.24, 1.25), (0.06, 0.06, 0.06), "keep_gold", 480 + s, 0.05)
    box(p, (0, 0.28, 1.32), (1.82, 0.1, 0.06), "keep_oak")
    return finish(p)

# ================================================================ run

def build_mine():
    fk.clear(); return fk.build(NAMES)

def _rename(group, out):
    src = os.path.join(fk.PREV, "forestkit_" + group + ".png"); dst = os.path.join(fk.PREV, out)
    if os.path.exists(dst): os.remove(dst)
    os.replace(src, dst)

def render_mine():
    fk.setup_render()
    for g in ("keep12_shell", "keep12_props", "keep12_furniture"):
        fk.render_cards(g); _rename(g, "ch12_keep_" + g.split("_")[1] + ".png")
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    made = []
    def put(name, loc, rz=0.0, s=(1, 1, 1)):
        o = bpy.data.objects[name].copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(loc); o.rotation_euler = (0, 0, rz); o.scale = s; o.hide_render = False; made.append(o); return o
    # a corner of a hall, as the game's camera sees it: floor, walls, piers, a door arch, braziers, the furniture
    c = Vector((0, -300, 0))
    for i in range(6):
        for j in range(5): put("KW_FloorHall" if j < 4 else "KW_FloorDark", c + Vector((-10 + i * 4, -8 + j * 4, 0)))
    for i in range(6):
        if i != 3: put("KW_WallBay", c + Vector((-10 + i * 4, 10.35, 0)))
    put("KW_DoorArch", c + Vector((2, 10.35, 0))); put("KW_WallPier", c + Vector((-0.1, 10.35, 0))); put("KW_WallPier", c + Vector((4.1, 10.35, 0)))
    for j in range(5): put("KW_WallBay", c + Vector((-12.35, -8 + j * 4, 0)), math.pi / 2)
    put("KW_WallPier", c + Vector((-12.35, 10.35, 0)))
    for k in range(3): put("KW_Runner", c + Vector((2, -4 + k * 2, 0)))
    put("KW_Brazier", c + Vector((-1.5, 4, 0))); put("KW_Brazier", c + Vector((5.5, 4, 0)))
    put("KW_ArchiveShelf", c + Vector((-9, 6, 0)), math.pi / 2); put("KW_ArchiveShelfB", c + Vector((-9, 1.5, 0)), math.pi / 2)
    put("KW_ClerkDesk", c + Vector((-5, 7.5, 0)), math.pi); put("KW_ArmourStand", c + Vector((8, 8.5, 0)))
    put("KW_Chest", c + Vector((10, 4, 0)), 0.4); put("KW_GoldHoard", c + Vector((9.5, 1.5, 0)))
    put("KW_PayCounter", c + Vector((6, -3, 0)), 0.3); put("KW_CourtPew", c + Vector((-4, -2, 0)), math.pi); put("KW_CourtPew", c + Vector((-4, 0, 0)), math.pi)
    fk._shoot("ch12_keep_hall", tuple(c + Vector((10, -26, 18))), tuple(c + Vector((-1, 2, 0))))
    for o in made: bpy.data.objects.remove(o, do_unlink=True)
    made.clear()
    # the throne end and the stairs
    c = Vector((0, -400, 0))
    for i in range(5):
        for j in range(4): put("KW_FloorHall", c + Vector((-8 + i * 4, -6 + j * 4, 0)))
    put("KW_Dais", c + Vector((-4, 4, 0))); put("KW_GrandStair", c + Vector((8, -8, 0)), math.pi)
    put("KW_RuneTable", c + Vector((-6, -4, 0))); put("KW_SanctumDesk", c + Vector((-1, -5, 0)), 0.3)
    put("KW_WardCrystal", c + Vector((3, -5, 0))); put("KW_CrystalShards", c + Vector((4.5, -4, 0))); put("KW_CrystalShards", c + Vector((1.6, -6.2, 0)), 1.0)
    put("KW_JudgeBench", c + Vector((-2, 14, 0)), math.pi); put("KW_Stairs", c + Vector((13, 2, 0)), math.pi)
    fk._shoot("ch12_keep_throne", tuple(c + Vector((14, -28, 20))), tuple(c + Vector((0, 2, 1))))
    for o in made: bpy.data.objects.remove(o, do_unlink=True)
    made.clear()
    # the gardens: lawn, the avenue, the hedges, an urn, a balcony; the village cart and lane
    c = Vector((0, -520, 0))
    for i in range(3):
        for j in range(3): put("KW_LawnTile", c + Vector((-10 + i * 10, -10 + j * 10, 0)))
    for j in range(7): put("KW_GravelTile", c + Vector((0, -12 + j * 4, 0.01)))
    for k in range(6): put("KW_Hedge", c + Vector((-12 + k * 2, 2, 0)))
    for k in range(4): put("KW_Hedge", c + Vector((-12 + k * 2, 8, 0)))
    put("KW_GardenUrn", c + Vector((9, 4, 0))); put("KW_Balcony", c + Vector((0, 14, 5)))
    for k in range(3): put("KW_LaneTile", c + Vector((14 + k * 4, -8, 0.01)), math.pi / 2)
    put("KW_Cart", c + Vector((18, -5, 0)), 1.2); put("KW_CaveFloor", c + Vector((-14, -12, 0.01)))
    fk._shoot("ch12_keep_gardens", tuple(c + Vector((16, -32, 20))), tuple(c + Vector((2, 0, 0))))
    for o in made: bpy.data.objects.remove(o, do_unlink=True)
    for tag in ("ch12_keep_hall", "ch12_keep_throne", "ch12_keep_gardens"): _rename_shot(tag)

def _rename_shot(tag):
    src = os.path.join(fk.PREV, "forestkit_" + tag + ".png"); dst = os.path.join(fk.PREV, tag + ".png")
    if os.path.exists(dst): os.remove(dst)
    os.replace(src, dst)

def export_mine():
    os.makedirs(OUT_KEEP, exist_ok=True)
    for n in NAMES:
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_KEEP, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    import json
    if "build" in args:
        faces = build_mine(); bpy.ops.wm.save_as_mainfile(filepath=BLEND); print("KEEPKIT faces", json.dumps(faces))
    if "render" in args: render_mine()
    if "export" in args: export_mine()
