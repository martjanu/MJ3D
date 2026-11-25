# Chapter VIII, the Greyspine kit (2026-10-29, build plan step 4): the mountains' trees, rocks and snow, Emberfall's houses,
# and the abandoned mine. Same style and helpers as the forest kit (forest_kit.py is loaded first: P, box, cyl, lump, disc,
# blade, _crown, _pine, piece, finish, SPEC...). Real sizes in metres; front faces -Y (= Unity +Z); origin at the foot.
#   nature    GK_SnowPine, GK_SnowPineYoung, GK_SnowDeadTree, GK_WitheredTree, GK_WitheredShrub, GK_DeadGrass,
#             GK_SnowRock, GK_SnowBoulder, GK_IceRock, GK_SnowDrift, GK_Pack, GK_StickBundle
#   village   GK_House, GK_HouseSmall, GK_MageTower, GK_Smithy, GK_Stall, GK_Well, GK_LampPost, GK_Brazier, GK_Palisade,
#             GK_Gate, GK_Bench, GK_Woodpile
#   mine      GK_MineMouth, GK_MineSupport, GK_Rail, GK_MineCart, GK_OreIron, GK_OreSilver, GK_OreCrystal, GK_Glowstone,
#             GK_HangingLamp, GK_Bunk, GK_Chains, GK_Crates
# Run headless: blender -b --factory-startup --python greyspine_kit.py -- build render export
import sys
_args = sys.argv[:]
sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\forest_kit.py").read())
sys.argv = _args
PIECES.clear(); HOME.clear()   # the forest kit's own pieces stay in its own file

OUT = ROOT + r"\MJ3D\Assets\_Game\Art\GreyspineKit"

# ---------------------------------------------------------------- the kit's own colours (GreyspineKitSetup reads this table)
GK_SPEC = {
    "snow": ((0.9, 0.93, 0.97), 0.55), "snow_tree": ((0.9, 0.93, 0.97), 0.55), "ice": ((0.62, 0.78, 0.9), 0.12), "frost_bark": ((0.33, 0.3, 0.28), 0.9),
    "wither": ((0.36, 0.32, 0.36), 0.9), "wither_dark": ((0.22, 0.2, 0.23), 0.9), "dead_grass": ((0.52, 0.5, 0.42), 0.95),
    "crystal": ((0.55, 0.22, 0.78), 0.2), "crystal_dust": ((0.42, 0.3, 0.5), 0.9), "glow": ((0.55, 0.85, 0.95), 0.3),
    "slate": ((0.24, 0.26, 0.31), 0.7), "plaster_cold": ((0.74, 0.72, 0.66), 0.9), "stone_grey": ((0.46, 0.46, 0.47), 0.9),
    "timber_dark": ((0.27, 0.2, 0.15), 0.85), "cloth_red": ((0.52, 0.14, 0.12), 0.95), "cloth_violet": ((0.34, 0.2, 0.5), 0.95),
    "leather": ((0.36, 0.24, 0.15), 0.8), "lamp_glass": ((1.0, 0.8, 0.45), 0.2), "rust": ((0.4, 0.24, 0.16), 0.8),
    "silver_ore": ((0.72, 0.74, 0.78), 0.3, 0.7), "iron_ore": ((0.45, 0.3, 0.24), 0.8),
    # the springs (gk_spring.py, 2026-11-16): clean water, and the crystal's runoff
    "spring_water": ((0.3, 0.58, 0.74), 0.08), "spring_water_bad": ((0.46, 0.28, 0.66), 0.08),
    # the caves under the mine (gk_cave.py, 2026-11-24): blue crystal (dull once dug), wet planks, the falls
    "cave_crystal": ((0.36, 0.62, 1.0), 0.12), "cave_crystal_dull": ((0.3, 0.33, 0.38), 0.7), "cave_rock": ((0.2, 0.21, 0.24), 0.85),
    "plank_wet": ((0.23, 0.17, 0.12), 0.65), "falls": ((0.7, 0.84, 0.95), 0.06), "foam": ((0.9, 0.95, 1.0), 0.5),
}
SPEC.update(GK_SPEC)

def snowcap(p, c, r, seed, key="snow"):
    """a soft lump of snow sitting on top of something (on a tree: "snow_tree", which sways with it)"""
    lump(p, c, (r[0], r[1], r[2]), key, seed, 0.18)

# ================================================================ nature

@piece("nature", (0, 0, 0))
def GK_SnowPine():
    p = P("GK_SnowPine"); _pine(p, 13.0, 3.0, 41, 6)
    h, r = 13.0, 3.0
    for i in range(6):   # snow resting on every tier's shoulder
        t = i / 6; z0 = h * (0.18 + t * 0.7); rr = r * (1.0 - t * 0.75)
        snowcap(p, (0, 0, z0 + h * 0.13), (rr * 0.72, rr * 0.72, h * 0.035), 900 + i, "snow_tree")
    snowcap(p, (0, 0, h * 0.97), (0.25, 0.25, 0.3), 907, "snow_tree")
    return finish(p)

@piece("nature", (8, 0, 0))
def GK_SnowPineYoung():
    p = P("GK_SnowPineYoung"); _pine(p, 6.0, 1.7, 42, 4)
    h, r = 6.0, 1.7
    for i in range(4):
        t = i / 4; z0 = h * (0.18 + t * 0.7); rr = r * (1.0 - t * 0.75)
        snowcap(p, (0, 0, z0 + h * 0.13), (rr * 0.7, rr * 0.7, h * 0.04), 910 + i, "snow_tree")
    return finish(p)

@piece("nature", (14, 0, 0))
def GK_SnowDeadTree():
    p = P("GK_SnowDeadTree"); rnd = random.Random(921)
    cyl(p, (0, 0, -0.1), (0.25, 0.15, 6.0), 0.28, "frost_bark", 6, 0.06)
    for i in range(5):
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(2.4, 5.2)
        e = Vector((math.cos(a) * rnd.uniform(1.1, 2.0), math.sin(a) * rnd.uniform(1.1, 2.0), z + rnd.uniform(0.4, 1.4)))
        cyl(p, (0.1, 0.1, z), e, 0.09, "frost_bark", 5, 0.02)
        snowcap(p, (e.x * 0.6 + 0.04, e.y * 0.6 + 0.04, (z + e.z) * 0.5 + 0.08), (0.35, 0.12, 0.05), 930 + i, "snow_tree")
    snowcap(p, (0, 0, 0.12), (0.8, 0.8, 0.22), 939)
    return finish(p)

@piece("nature", (20, 0, 0))
def GK_WitheredTree():
    """a tree the crystal's dust killed: grey-violet, twisted, bark splitting, a violet bloom of dust at its foot"""
    p = P("GK_WitheredTree"); rnd = random.Random(941)
    pts = [Vector((0, 0, -0.1))]
    for i in range(5): pts.append(pts[-1] + Vector((rnd.uniform(-0.35, 0.35), rnd.uniform(-0.35, 0.35), 1.1)))
    for a, b in zip(pts, pts[1:]): cyl(p, a, b, 0.24 - 0.03 * pts.index(a), "wither", 6, 0.2 - 0.03 * pts.index(a))
    for i in range(6):
        base = pts[rnd.randint(2, 5)]
        ang = rnd.uniform(0, 2 * math.pi)
        e = base + Vector((math.cos(ang) * rnd.uniform(0.9, 1.7), math.sin(ang) * rnd.uniform(0.9, 1.7), rnd.uniform(-0.3, 0.6)))
        cyl(p, base, e, 0.07, "wither_dark", 5, 0.015)
        cyl(p, e, e + Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), -0.5)), 0.03, "wither_dark", 4, 0.005)   # drooping tips
    disc(p, (0, 0, 0.0), 1.0, 0.9, "crystal_dust", 949, 12, 0.35, 0.015)
    for i in range(5): lump(p, (rnd.uniform(-0.7, 0.7), rnd.uniform(-0.6, 0.6), 0.05), (0.06, 0.05, 0.1), "crystal", 950 + i, 0.2, 1)
    return finish(p)

@piece("nature", (26, 0, 0))
def GK_WitheredShrub():
    p = P("GK_WitheredShrub"); rnd = random.Random(961)
    for i in range(9):
        a = rnd.uniform(0, 2 * math.pi); l = rnd.uniform(0.5, 1.0)
        cyl(p, (0, 0, 0), (math.cos(a) * l * 0.6, math.sin(a) * l * 0.6, l), 0.025, "wither" if i % 2 else "wither_dark", 4, 0.006)
    disc(p, (0, 0, 0), 0.6, 0.5, "dead_grass", 962, 10, 0.3, 0.01)
    return finish(p)

@piece("nature", (30, 0, 0))
def GK_DeadGrass():
    p = P("GK_DeadGrass"); rnd = random.Random(971)
    for i in range(30):
        a = rnd.uniform(0, 2 * math.pi); r = 0.4 * math.sqrt(rnd.random())
        blade(p, (math.cos(a) * r, math.sin(a) * r, 0), rnd.uniform(0.2, 0.5), 0.05, rnd.uniform(0.1, 0.3), a, "dead_grass" if i % 3 else "wither")
    return finish(p)

@piece("nature", (34, 0, 0))
def GK_SnowRock():
    p = P("GK_SnowRock"); lump(p, (0, 0, 0.35), (0.9, 0.7, 0.55), "stone_grey", 981, 0.25)
    snowcap(p, (0.05, 0.05, 0.78), (0.75, 0.55, 0.16), 982); return finish(p)

@piece("nature", (40, 0, 0))
def GK_SnowBoulder():
    p = P("GK_SnowBoulder"); lump(p, (0, 0, 1.1), (2.0, 1.7, 1.5), "stone_grey", 991, 0.2)
    lump(p, (-0.9, 0.6, 0.5), (0.9, 0.8, 0.7), "stone_dark", 992, 0.22)
    snowcap(p, (0.1, 0.1, 2.35), (1.6, 1.3, 0.4), 993); return finish(p)

@piece("nature", (48, 0, 0))
def GK_IceRock():
    p = P("GK_IceRock"); rnd = random.Random(1001)
    lump(p, (0, 0, 0.3), (0.9, 0.8, 0.4), "stone_grey", 1002, 0.25)
    for i in range(6):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.1, 0.6)
        base = Vector((math.cos(a) * r, math.sin(a) * r, 0.3))
        cyl(p, base, base + Vector((rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), rnd.uniform(0.8, 1.6))), rnd.uniform(0.14, 0.24), "ice", 5, 0.0)
    return finish(p)

@piece("nature", (54, 0, 0))
def GK_SnowDrift():
    p = P("GK_SnowDrift"); lump(p, (0, 0, 0.0), (2.4, 1.3, 0.55), "snow", 1011, 0.12)
    lump(p, (1.2, 0.4, -0.05), (1.3, 0.9, 0.35), "snow", 1012, 0.12); return finish(p)

@piece("nature", (60, 0, 0))
def GK_Pack():
    """a traveller's pack dropped by the trail: the bag, a rolled blanket, a strap, frost on it"""
    p = P("GK_Pack")
    box(p, (0, 0, 0.25), (0.55, 0.35, 0.5), "leather", (math.radians(-12), 0, math.radians(8)))
    cyl(p, (-0.32, 0.05, 0.58), (0.32, 0.05, 0.58), 0.13, "blanket", 8)
    box(p, (0, -0.2, 0.3), (0.42, 0.04, 0.25), "leather")
    cyl(p, (-0.2, 0.18, 0.05), (-0.2, 0.18, 0.5), 0.02, "rope", 4)
    snowcap(p, (0.05, 0.0, 0.52), (0.3, 0.2, 0.05), 1021)
    return finish(p)

@piece("nature", (64, 0, 0))
def GK_StickBundle():
    p = P("GK_StickBundle"); rnd = random.Random(1031)
    for i in range(9):
        a = rnd.uniform(-0.4, 0.4); y = rnd.uniform(-0.25, 0.25); z = 0.05 + (i % 3) * 0.06
        cyl(p, (-0.55, y, z), (0.55, y + math.sin(a) * 0.2, z + rnd.uniform(-0.03, 0.03)), 0.025, "bark" if i % 2 else "bark_grey", 4)
    return finish(p)

# ================================================================ Emberfall

def _roof(p, w, d, h0, rise, key, over=0.35):
    """a steep pitched roof along X, with snow along both slopes"""
    ang = math.atan2(rise, d / 2)
    slope = math.hypot(d / 2, rise) + over
    for s in (-1, 1):
        box(p, (0, s * d / 4, h0 + rise / 2), (w + over * 2, slope, 0.16), key, (s * ang * -1 if False else -s * ang, 0, 0))
        box(p, (0, s * d / 4 * 0.98, h0 + rise / 2 + 0.12), (w + over * 2 - 0.1, slope - 0.15, 0.1), "snow", (-s * ang, 0, 0))
    box(p, (0, 0, h0 + rise + 0.05), (w + over * 2, 0.25, 0.18), "snow")

def _gables(p, w, d, h0, rise, key):
    for x in (-w / 2, w / 2):
        v = [p.bm.verts.new(Vector((x, -d / 2, h0))), p.bm.verts.new(Vector((x, d / 2, h0))), p.bm.verts.new(Vector((x, 0, h0 + rise)))]
        p.bm.faces.new(v); _tag(p, v, key)

def _window(p, x, y, z, face=-1, glow=True):
    box(p, (x, y + face * 0.02, z), (0.6, 0.08, 0.7), "timber_dark")
    box(p, (x, y + face * 0.05, z), (0.46, 0.04, 0.56), "lamp_glass" if glow else "ink")

@piece("village", (0, 30, 0))
def GK_House():
    """a two-storey mountain house, 7 x 5 m: a stone ground floor, timber-framed plaster above, a steep slate roof under
    snow, a chimney; the door at -Y"""
    p = P("GK_House"); W, D = 7.0, 5.0
    box(p, (0, 0, 1.4), (W, D, 2.8), "stone_grey")                          # the ground floor
    box(p, (0, 0, 2.85), (W + 0.25, D + 0.25, 0.18), "timber_dark")        # the beam between floors
    box(p, (0, 0, 4.1), (W + 0.1, D + 0.1, 2.4), "plaster_cold")            # the upper floor
    for x in (-W / 2, -W / 6, W / 6, W / 2):
        for y in (-D / 2 - 0.06, D / 2 + 0.06): box(p, (x, y, 4.1), (0.16, 0.08, 2.4), "timber_dark")
    for y in (-D / 2, D / 2): box(p, (0, y + (0.07 if y > 0 else -0.07), 5.25), (W + 0.12, 0.1, 0.14), "timber_dark")
    _gables(p, W + 0.1, D + 0.1, 5.3, 2.6, "plaster_cold")
    _roof(p, W + 0.1, D + 0.1, 5.3, 2.6, "slate")
    box(p, (0, -D / 2 - 0.05, 1.1), (1.2, 0.12, 2.2), "timber_dark")        # the door
    box(p, (0, -D / 2 - 0.2, 2.35), (1.6, 0.4, 0.15), "slate")             # a little roof over it
    for x in (-2.4, 2.4): _window(p, x, -D / 2 - 0.05, 1.6)
    for x in (-2.2, 0.0, 2.2): _window(p, x, -D / 2 - 0.1, 4.1)
    cyl(p, (2.2, 1.2, 5.0), (2.2, 1.2, 8.6), 0.36, "stone_grey", 6)       # the chimney
    snowcap(p, (2.2, 1.2, 8.65), (0.4, 0.4, 0.1), 1101)
    for i, x in enumerate((-3.2, 3.2)): snowcap(p, (x, -D / 2 - 0.6, 0.05), (0.9, 0.5, 0.35), 1102 + i)
    return finish(p)

@piece("village", (12, 30, 0))
def GK_HouseSmall():
    p = P("GK_HouseSmall"); W, D = 5.0, 4.0
    box(p, (0, 0, 1.35), (W, D, 2.7), "stone_grey")
    _gables(p, W, D, 2.7, 2.2, "stone_grey")
    _roof(p, W, D, 2.7, 2.2, "slate")
    box(p, (0, -D / 2 - 0.05, 1.05), (1.1, 0.12, 2.1), "timber_dark")
    _window(p, 1.6, -D / 2 - 0.05, 1.6); _window(p, -1.6, -D / 2 - 0.05, 1.6, glow=False)
    cyl(p, (-1.5, 1.0, 2.5), (-1.5, 1.0, 5.9), 0.3, "stone_grey", 6)
    snowcap(p, (-1.5, 1.0, 5.95), (0.35, 0.35, 0.08), 1111)
    return finish(p)

@piece("village", (22, 30, 0))
def GK_MageTower():
    """a round stone tower, 4 m across and 11 m to the eaves, a tall slate cone with snow, violet banners, lit windows"""
    p = P("GK_MageTower")
    cyl(p, (0, 0, 0), (0, 0, 11), 2.0, "stone_grey", 12, 1.85)
    for z in (3.5, 7.0, 10.6): cyl(p, (0, 0, z), (0, 0, z + 0.25), 2.05, "stone_dark", 12)
    cyl(p, (0, 0, 10.9), (0, 0, 16.0), 2.5, "slate", 12, 0.05)
    lump(p, (0, 0, 12.0), (2.1, 2.1, 0.5), "snow", 1121, 0.12)
    cyl(p, (0, 0, 15.9), (0, 0, 17.0), 0.05, "brass", 5)
    lump(p, (0, 0, 17.05), (0.14, 0.14, 0.14), "crystal", 1122, 0.1, 1)
    box(p, (0, -1.95, 1.2), (1.1, 0.25, 2.4), "timber_dark")
    for a, z in ((-90, 5.2), (30, 5.2), (150, 8.8), (-90, 8.8)):
        r = math.radians(a); _window(p, math.cos(r) * 1.95, math.sin(r) * 1.95, z, -1 if a == -90 else 1)
    for x in (-0.9, 0.9): box(p, (x, -2.02, 7.6), (0.55, 0.04, 2.2), "cloth_violet")
    return finish(p)

@piece("village", (32, 30, 0))
def GK_Smithy():
    """an open-fronted smithy: a stone back wall with the forge, timber posts, a slate lean-to roof, an anvil"""
    p = P("GK_Smithy"); W, D = 6.0, 4.0
    box(p, (0, D / 2, 1.6), (W, 0.5, 3.2), "stone_grey")
    for x in (-W / 2, W / 2): box(p, (x, 0, 1.6), (0.5, D, 3.2), "stone_grey")
    for x in (-W / 2 + 0.3, W / 2 - 0.3): box(p, (x, -D / 2, 1.4), (0.25, 0.25, 2.8), "timber_dark")
    box(p, (0, 0, 3.35), (W + 0.6, D + 0.8, 0.18), "slate", (math.radians(-10), 0, 0))
    box(p, (0, 0, 3.5), (W + 0.5, D + 0.6, 0.12), "snow", (math.radians(-10), 0, 0))
    box(p, (1.6, D / 2 - 0.7, 0.6), (1.6, 1.0, 1.2), "stone_dark")         # the forge
    box(p, (1.6, D / 2 - 0.7, 1.22), (1.2, 0.7, 0.06), "char")
    lump(p, (1.6, D / 2 - 0.7, 1.3), (0.4, 0.25, 0.06), "lamp_glass", 1131, 0.2, 1)   # coals
    cyl(p, (1.6, D / 2 - 0.4, 1.2), (1.6, D / 2 - 0.4, 5.2), 0.35, "stone_dark", 6)
    cyl(p, (-0.6, -0.3, 0), (-0.6, -0.3, 0.6), 0.28, "bark", 8)            # the anvil on its stump
    box(p, (-0.6, -0.3, 0.72), (0.7, 0.26, 0.22), "iron")
    box(p, (-2.2, D / 2 - 0.4, 1.6), (1.0, 0.08, 1.2), "plank_old")         # tools on the wall
    for i in range(3): box(p, (-2.5 + i * 0.3, D / 2 - 0.45, 1.6), (0.05, 0.05, 0.9), "iron")
    return finish(p)

@piece("village", (42, 30, 0))
def GK_Stall():
    """a craftsperson's stall: a counter under a cloth awning on four posts, furs and goods on it"""
    p = P("GK_Stall")
    for x in (-1.2, 1.2):
        for y in (-0.6, 0.6): box(p, (x, y, 1.1), (0.12, 0.12, 2.2), "timber_dark")
    box(p, (0, -0.5, 0.95), (2.6, 0.7, 0.1), "plank")
    box(p, (0, -0.5, 0.48), (2.5, 0.6, 0.9), "plank_old")
    box(p, (0, 0, 2.3), (2.8, 1.6, 0.06), "cloth_red", (math.radians(-12), 0, 0))
    box(p, (0, 0.05, 2.38), (2.7, 1.5, 0.05), "snow", (math.radians(-12), 0, 0))
    lump(p, (-0.7, -0.5, 1.05), (0.4, 0.25, 0.06), "blanket", 1141, 0.3, 1)
    lump(p, (0.6, -0.5, 1.06), (0.35, 0.22, 0.07), "leather", 1142, 0.3, 1)
    return finish(p)

@piece("village", (48, 30, 0))
def GK_Well():
    p = P("GK_Well")
    cyl(p, (0, 0, 0), (0, 0, 0.9), 1.0, "stone_grey", 12)
    cyl(p, (0, 0, 0.88), (0, 0, 0.92), 0.8, "ink", 12)
    for x in (-0.9, 0.9): box(p, (x, 0, 1.4), (0.14, 0.14, 1.9), "timber_dark")
    cyl(p, (-0.9, 0, 2.1), (0.9, 0, 2.1), 0.07, "timber_dark", 6)
    box(p, (0, 0, 2.55), (2.3, 1.2, 0.1), "slate", (0, 0, 0)); box(p, (0, 0, 2.65), (2.2, 1.1, 0.12), "snow")
    cyl(p, (0.2, 0, 2.05), (0.2, 0, 1.2), 0.012, "rope", 4); cyl(p, (0.2, 0, 1.2), (0.2, 0, 0.95), 0.14, "plank_old", 8, 0.11)
    return finish(p)

@piece("village", (52, 30, 0))
def GK_LampPost():
    p = P("GK_LampPost")
    cyl(p, (0, 0, 0), (0, 0, 2.8), 0.08, "timber_dark", 6)
    cyl(p, (0, 0, 2.7), (0.45, 0, 2.7), 0.04, "iron", 5)
    box(p, (0.45, 0, 2.45), (0.24, 0.24, 0.32), "iron"); box(p, (0.45, 0, 2.45), (0.18, 0.26, 0.24), "lamp_glass")
    box(p, (0.45, 0, 2.43), (0.26, 0.18, 0.24), "lamp_glass")
    snowcap(p, (0.45, 0, 2.66), (0.16, 0.16, 0.05), 1151)
    return finish(p)

@piece("village", (55, 30, 0))
def GK_Brazier():
    p = P("GK_Brazier")
    for i in range(3):
        a = 2 * math.pi * i / 3
        cyl(p, (math.cos(a) * 0.35, math.sin(a) * 0.35, 0), (math.cos(a) * 0.2, math.sin(a) * 0.2, 0.9), 0.04, "iron", 5)
    cyl(p, (0, 0, 0.85), (0, 0, 1.15), 0.42, "iron", 10, 0.5)
    lump(p, (0, 0, 1.12), (0.36, 0.36, 0.08), "lamp_glass", 1161, 0.2, 1)
    return finish(p)

@piece("village", (60, 30, 0))
def GK_Palisade():
    """a 4 m run of the village's sharpened log wall, 2.6 m high, snow along its foot"""
    p = P("GK_Palisade")
    for i in range(10):
        x = -1.8 + i * 0.4
        cyl(p, (x, 0, -0.2), (x, 0, 2.5), 0.19, "bark" if i % 2 else "bark_dark", 6)
        cyl(p, (x, 0, 2.5), (x, 0, 2.85), 0.19, "bark", 6, 0.0)
    box(p, (0, -0.2, 1.6), (4.1, 0.12, 0.18), "timber_dark")
    lump(p, (0, -0.35, 0.0), (2.1, 0.45, 0.3), "snow", 1171, 0.15)
    return finish(p)

@piece("village", (66, 30, 0))
def GK_Gate():
    """the village gate: two log towers and a beam over a 3.2 m opening, a lantern each side, a carved sign"""
    p = P("GK_Gate")
    for x in (-2.2, 2.2):
        for dx in (-0.4, 0.4):
            for dy in (-0.4, 0.4): cyl(p, (x + dx, dy, -0.2), (x + dx, dy, 4.2), 0.2, "bark_dark", 6)
        box(p, (x, 0, 4.3), (1.3, 1.3, 0.18), "plank"); box(p, (x, 0, 4.42), (1.3, 1.3, 0.1), "snow")
        box(p, (x + (0.75 if x < 0 else -0.75), -0.55, 2.4), (0.2, 0.2, 0.3), "lamp_glass")
    box(p, (0, 0, 3.8), (4.8, 0.35, 0.4), "timber_dark")
    box(p, (0, -0.2, 3.25), (1.8, 0.08, 0.55), "plank_old")
    lump(p, (0, -0.25, 3.25), (0.18, 0.02, 0.18), "brass", 1181, 0.0, 1)
    return finish(p)

@piece("village", (72, 30, 0))
def GK_Bench():
    p = P("GK_Bench"); box(p, (0, 0, 0.45), (1.6, 0.4, 0.08), "plank")
    for x in (-0.65, 0.65): box(p, (x, 0, 0.22), (0.1, 0.35, 0.44), "timber_dark")
    box(p, (0, 0, 0.52), (1.5, 0.35, 0.06), "snow"); return finish(p)

@piece("village", (76, 30, 0))
def GK_Woodpile():
    p = P("GK_Woodpile")
    for row in range(3):
        for i in range(6 - row):
            x = -1.0 + i * 0.4 + row * 0.2; z = 0.18 + row * 0.32
            cyl(p, (x, -0.6, z), (x, 0.6, z), 0.17, "bark", 7)
            disc(p, (x, -0.61, z), 0.16, 0.16, "wood_cut", 1190 + row * 10 + i, 7, 0.02, 0.0)
    box(p, (-0.05, 0, 1.3), (2.6, 1.5, 0.08), "plank_old"); box(p, (-0.05, 0, 1.38), (2.5, 1.4, 0.1), "snow")
    return finish(p)

# ================================================================ the mine

@piece("mine", (0, 60, 0))
def GK_MineMouth():
    """the mine's entrance (rebuilt 2026-11-17, the user: "the opening must show: now it's just a rock with no way in,
    the rails run into a wall"): a heavy timber portal in a rock face, and behind it a tunnel you can see into: its
    walls, floor and roof, two more timber frames going back into the dark, the rails running in between them, and
    the black of the deep at the far end. Opening 3 x 3.2 m; the front (-Y) faces the village."""
    p = P("GK_MineMouth"); W, H, D = 3.0, 3.2, 5.0
    # the rock round it, in three masses, so the opening is a real hole
    lump(p, (-4.3, 2.0, 2.2), (2.8, 3.0, 2.6), "stone_grey", 1201, 0.18)
    lump(p, (4.3, 2.0, 2.3), (2.8, 3.0, 2.7), "stone_grey", 1205, 0.18)
    lump(p, (0, 2.4, 4.6), (3.6, 3.0, 1.6), "stone_grey", 1206, 0.18)
    lump(p, (-4.8, 0.2, 0.9), (1.8, 1.4, 1.6), "stone_dark", 1202, 0.2)
    lump(p, (4.9, 0.3, 1.0), (1.9, 1.5, 1.8), "stone_dark", 1203, 0.2)
    # the tunnel: its walls, roof and floor going back into the hill, darker the deeper
    for x in (-W / 2 - 0.15, W / 2 + 0.15):
        box(p, (x, D / 2 - 0.9, H / 2), (0.3, D, H), "stone_dark")
    box(p, (0, D / 2 - 0.9, H + 0.15), (W + 0.6, D, 0.3), "stone_dark")
    box(p, (0, D / 2 - 0.9, 0.02), (W, D, 0.04), "stone_dark")
    box(p, (0, D - 0.9 + 0.05, H / 2), (W, 0.1, H), "ink")                        # the dark at the far end
    box(p, (0, D - 1.9, H / 2), (W - 0.02, 0.05, H), "ink")                       # (and a veil of it before, so the deep reads black)
    # the portal at the mouth, and two frames inside
    for x in (-1.75, 1.75): box(p, (x, -0.9, 1.75), (0.45, 0.45, 3.5), "timber_dark")
    box(p, (0, -0.9, 3.65), (4.4, 0.55, 0.5), "timber_dark")
    box(p, (0, -1.2, 4.2), (2.2, 0.1, 0.6), "plank_old")                        # the sign board
    for y in (0.6, 2.0):
        for x in (-1.32, 1.32): box(p, (x, y, H / 2 - 0.05), (0.28, 0.28, H - 0.1), "timber_dark")
        box(p, (0, y, H - 0.14), (W - 0.1, 0.3, 0.28), "timber_dark")
    # the rails, from the snow outside into the dark
    for x in (-0.45, 0.45): box(p, (x, -1.2, 0.06), (0.08, 6.6, 0.08), "iron")
    for i in range(10): box(p, (0, -4.2 + i * 0.7, 0.03), (1.2, 0.18, 0.06), "timber_dark")
    lump(p, (0, 3.3, 0.25), (0.7, 0.5, 0.25), "stone_dark", 1207, 0.3, 1)          # a heap of spoil just inside
    lump(p, (0, -0.4, 5.6), (5.5, 2.2, 0.6), "snow", 1204, 0.15)
    return finish(p)

@piece("mine", (14, 60, 0))
def GK_MineSupport():
    """a timber frame holding up a 3.2 m tunnel: two posts, a cap beam, braces"""
    p = P("GK_MineSupport")
    for x in (-1.55, 1.55): box(p, (x, 0, 1.6), (0.32, 0.32, 3.2), "timber_dark")
    box(p, (0, 0, 3.3), (3.6, 0.36, 0.36), "timber_dark")
    for s in (-1, 1): cyl(p, (s * 1.55, 0, 2.6), (s * 1.0, 0, 3.15), 0.08, "timber_dark", 5)
    return finish(p)

@piece("mine", (20, 60, 0))
def GK_Rail():
    p = P("GK_Rail")
    for x in (-0.45, 0.45): box(p, (x, 0, 0.06), (0.07, 3.0, 0.07), "rust")
    for i in range(5): box(p, (0, -1.2 + i * 0.6, 0.02), (1.2, 0.18, 0.05), "timber_dark")
    return finish(p)

@piece("mine", (24, 60, 0))
def GK_MineCart():
    p = P("GK_MineCart")
    box(p, (0, 0, 0.75), (1.0, 1.5, 0.75), "rust")
    box(p, (0, 0, 1.1), (0.9, 1.4, 0.06), "ink")
    for x in (-0.5, 0.5):
        for y in (-0.5, 0.5): cyl(p, (x - 0.05 * (1 if x > 0 else -1), y, 0.25), (x + 0.05 * (1 if x > 0 else -1), y, 0.25), 0.22, "iron", 10)
    lump(p, (0, 0, 1.15), (0.4, 0.6, 0.15), "stone_dark", 1211, 0.3, 1)
    return finish(p)

def _vein(p, key, seed, n=6):
    rnd = random.Random(seed)
    lump(p, (0, 0, 0.55), (1.0, 0.7, 0.75), "stone_dark", seed, 0.25)
    for i in range(n):
        a = rnd.uniform(-1.4, 1.4); z = rnd.uniform(0.25, 1.05)
        lump(p, (math.sin(a) * 0.82, -math.cos(a) * 0.55, z), (0.16, 0.1, 0.14), key, seed + 1 + i, 0.3, 1)

@piece("mine", (30, 60, 0))
def GK_OreIron():
    p = P("GK_OreIron"); _vein(p, "iron_ore", 1221); return finish(p)

@piece("mine", (34, 60, 0))
def GK_OreSilver():
    p = P("GK_OreSilver"); _vein(p, "silver_ore", 1231); return finish(p)

@piece("mine", (38, 60, 0))
def GK_OreCrystal():
    p = P("GK_OreCrystal"); rnd = random.Random(1241)
    lump(p, (0, 0, 0.45), (0.9, 0.7, 0.6), "stone_dark", 1241, 0.25)
    for i in range(4):
        a = rnd.uniform(-1.2, 1.2)
        b = Vector((math.sin(a) * 0.6, -math.cos(a) * 0.45, rnd.uniform(0.3, 0.8)))
        cyl(p, b, b + Vector((math.sin(a) * 0.3, -0.35, rnd.uniform(0.35, 0.6))), 0.13, "crystal", 5, 0.0)
    return finish(p)

@piece("mine", (42, 60, 0))
def GK_Glowstone():
    p = P("GK_Glowstone"); rnd = random.Random(1251)
    lump(p, (0, 0, 0.3), (0.6, 0.5, 0.4), "stone_dark", 1251, 0.25)
    for i in range(5): lump(p, (rnd.uniform(-0.45, 0.45), rnd.uniform(-0.4, 0.1), rnd.uniform(0.25, 0.6)), (0.14, 0.1, 0.12), "glow", 1252 + i, 0.25, 1)
    return finish(p)

@piece("mine", (46, 60, 0))
def GK_HangingLamp():
    p = P("GK_HangingLamp")
    cyl(p, (0, 0, 2.4), (0, 0, 1.6), 0.012, "iron", 4)
    box(p, (0, 0, 1.45), (0.22, 0.22, 0.3), "iron"); box(p, (0, 0, 1.45), (0.16, 0.24, 0.22), "lamp_glass"); box(p, (0, 0, 1.45), (0.24, 0.16, 0.22), "lamp_glass")
    return finish(p)

@piece("mine", (50, 60, 0))
def GK_Bunk():
    """a prisoners' double bunk of rough planks, a thin blanket, a tin bowl"""
    p = P("GK_Bunk")
    for x in (-0.48, 0.48):
        for y in (-0.95, 0.95): box(p, (x, y, 0.9), (0.1, 0.1, 1.8), "timber_dark")
    for z in (0.4, 1.4): box(p, (0, 0, z), (1.05, 2.0, 0.08), "plank_old")
    box(p, (0.05, 0.3, 0.46), (0.9, 1.0, 0.04), "canvas")
    cyl(p, (0.3, -0.8, 0.44), (0.3, -0.8, 0.5), 0.1, "iron", 8)
    return finish(p)

@piece("mine", (54, 60, 0))
def GK_Chains():
    p = P("GK_Chains")
    box(p, (0, 0.05, 1.6), (0.4, 0.1, 0.2), "iron")
    for s in (-1, 1):
        for i in range(8): lump(p, (s * (0.1 + i * 0.03), 0, 1.5 - i * 0.14), (0.04, 0.02, 0.06), "rust", 1261 + i, 0.0, 1)
        cyl(p, (s * 0.32, 0, 0.42), (s * 0.32, 0, 0.5), 0.07, "rust", 8)
    return finish(p)

@piece("mine", (58, 60, 0))
def GK_Crates():
    p = P("GK_Crates")
    box(p, (0, 0, 0.35), (0.8, 0.8, 0.7), "plank"); box(p, (0.1, 0.05, 1.0), (0.7, 0.7, 0.6), "plank_old", (0, 0, 0.3))
    box(p, (0.95, 0.1, 0.25), (0.6, 0.5, 0.5), "plank")
    for z in (0.15, 0.55): box(p, (0, -0.41, z), (0.82, 0.03, 0.08), "iron")
    lump(p, (0.95, 0.1, 0.55), (0.18, 0.15, 0.08), "crystal", 1271, 0.2, 1)
    return finish(p)

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("GREYSPINE faces", build())
    if "render" in args:
        setup_render()
        for g in ("nature", "village", "mine"): render_cards(g)
    if "export" in args:
        export_all()
