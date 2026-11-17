# Emberfall, made bigger and northern (Chapter VIII; the user, 2026-11-17: "the village's houses should be bigger";
# "inside the design is its own, a northern one"; a guest house to sleep in for a price, with a hearth; "not stalls but
# tents or awnings they stand in, because it's cold out"). The Greyspine kit's own pieces:
#   GK_Longhouse        a big northern house, 11 x 6.5 m: a fieldstone footing, log walls, a very steep roof under snow,
#                       crossed gable beams with carved heads, a porch over the door (-Y), a smoke hole
#   GK_Hall             its smaller neighbour, 8.5 x 6 m, the same build with a side lean-to for wood
#   GK_TraderTent       a hide tent on an A-frame, open at the front (-Y): a plank counter across the mouth, furs on the
#                       ground, wares hung inside; the brazier inside it is the kit's GK_Brazier, set by the builder
# The guest house, walk-in (inside 9 x 6 m, walls 2.7 m; the door gap, 1.3 m, in the -Y wall = Unity +Z), in parts so the
# game can lift its roof and the walls toward the camera (World.BuildingInterior):
#   GK_Guest_Base       the stone footing and plank floor, the long central hearth (a stone-lined fire pit with a spit),
#                       four carved posts carrying the roof
#   GK_Guest_WallBack / WallFront / WallLeft / WallRight   log walls, each with what hangs on it (shields, antlers, a
#                       hanging fur, shelves, the door's frame)
#   GK_Guest_Roof       the steep roof, its gables, crossed carved beams, snow, the smoke hole's hood
#   GK_Guest_Bed        a box bed against the wall: plank sides, straw, furs, a carved head-board
#   GK_Guest_Table      a long table with two benches, bowls and a jug
#   GK_Guest_Chest      an iron-bound sea-chest with a fur thrown over it
# Loads greyspine_kit.py. Run headless: blender -b --factory-startup --python gk_emberfall2.py -- build render export
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()

def _logwall(p, c, along_x, length, h0, h1, t=0.34, key="log_dark", gap=None, seed=1):
    """a wall of horizontal logs from h0 to h1, centred at c (x, y); gap = (from, to) along it left open (a door)"""
    rnd = random.Random(seed); z = h0 + 0.15
    segs = [(-length / 2, length / 2)] if gap is None else [(-length / 2, gap[0]), (gap[1], length / 2)]
    while z < h1:
        for a, b in segs:
            if b - a < 0.05: continue
            k = rnd.choice((key, key, "log", "log_grey"))
            if along_x: cyl(p, (c[0] + a - 0.12, c[1], z), (c[0] + b + 0.12, c[1], z), t / 2, k, 6)
            else: cyl(p, (c[0], c[1] + a - 0.12, z), (c[0], c[1] + b + 0.12, z), t / 2, k, 6)
        z += t * 0.86

def _steep_roof(p, w, d, h0, rise, over=0.5, key="slate"):
    """a very steep roof, ridge along X, snow lying on both slopes and the ridge"""
    ang = math.atan2(rise, d / 2); slope = math.hypot(d / 2, rise) + over
    for s in (-1, 1):
        box(p, (0, s * (d / 4 + over * 0.2), h0 + rise / 2 - over * 0.25), (w + over * 2, slope, 0.18), key, (-s * ang, 0, 0))
        box(p, (0, s * (d / 4 + over * 0.2) * 0.97, h0 + rise / 2 - over * 0.25 + 0.14), (w + over * 2 - 0.2, slope * 0.8, 0.12), "snow", (-s * ang, 0, 0))
    box(p, (0, 0, h0 + rise + 0.06), (w + over * 2, 0.3, 0.2), "snow")

def _gable_ends(p, w, d, h0, rise, key="plank_old"):
    for x in (-w / 2, w / 2):
        v = [p.bm.verts.new(Vector((x, -d / 2, h0))), p.bm.verts.new(Vector((x, d / 2, h0))), p.bm.verts.new(Vector((x, 0, h0 + rise)))]
        p.bm.faces.new(v); _tag(p, v, key)

def _crossed_beams(p, x, d, h0, rise, over=0.5):
    """the bargeboards crossing above the ridge, each ending in a carved beast's head looking out"""
    ang = math.atan2(rise, d / 2); ln = math.hypot(d / 2, rise) + over + 0.9
    for s in (-1, 1):
        box(p, (x, s * (d / 4 + over * 0.2 - 0.2), h0 + rise / 2 + 0.12), (0.12, ln, 0.22), "timber_dark", (-s * ang, 0, 0))
        hy, hz = -s * 0.42, h0 + rise + 0.62                                       # its head, past the ridge on the far side
        box(p, (x, hy, hz), (0.14, 0.34, 0.24), "timber_dark", (-s * ang * 0.5, 0, 0))
        box(p, (x, hy - s * 0.2, hz + 0.14), (0.1, 0.16, 0.12), "timber_dark")      # the snout
        box(p, (x, hy + s * 0.08, hz + 0.2), (0.06, 0.1, 0.14), "timber_dark")      # an ear

def _big_house(name, W, D, wall_h, rise, lean_to):
    p = P(name)
    box(p, (0, 0, 0.3), (W + 0.5, D + 0.5, 0.6), "stone_grey")                                   # the fieldstone footing
    rnd = random.Random(int(W * 100))
    for i in range(int(W * 2.2)):                                                                 # proud stones along the front and back
        x = rnd.uniform(-W / 2, W / 2)
        for y in (-D / 2 - 0.27, D / 2 + 0.27): box(p, (x, y, rnd.uniform(0.15, 0.45)), (rnd.uniform(0.3, 0.55), 0.06, rnd.uniform(0.18, 0.3)), rnd.choice(("stone", "stone_dark")))
    box(p, (0, 0, 0.6 + wall_h / 2), (W - 0.3, D - 0.3, wall_h), "log")                            # the core behind the logs
    _logwall(p, (0, -D / 2), True, W, 0.6, 0.6 + wall_h, seed=11); _logwall(p, (0, D / 2), True, W, 0.6, 0.6 + wall_h, seed=12)
    _logwall(p, (-W / 2, 0), False, D, 0.6, 0.6 + wall_h, seed=13); _logwall(p, (W / 2, 0), False, D, 0.6, 0.6 + wall_h, seed=14)
    for x in (-W / 2, W / 2):                                                                     # corner posts
        for y in (-D / 2, D / 2): box(p, (x, y, 0.6 + wall_h / 2), (0.34, 0.34, wall_h + 0.1), "timber_dark")
    top = 0.6 + wall_h
    _gable_ends(p, W, D, top, rise); _steep_roof(p, W, D, top, rise)
    for x in (-W / 2 - 0.5, W / 2 + 0.5): _crossed_beams(p, x, D, top, rise)
    # the door under its porch, and the windows either side
    box(p, (0, -D / 2 - 0.2, 1.65), (1.3, 0.14, 2.1), "timber_dark"); box(p, (0, -D / 2 - 0.28, 1.65), (0.9, 0.04, 1.8), "plank_old")
    box(p, (0.3, -D / 2 - 0.31, 1.6), (0.06, 0.05, 0.3), "iron")
    for x in (-0.95, 0.95): box(p, (x, -D / 2 - 1.1, 1.7), (0.18, 0.18, 2.3), "timber_dark")       # porch posts
    box(p, (0, -D / 2 - 0.65, 2.95), (2.4, 1.5, 0.14), "slate", (math.radians(18), 0, 0)); box(p, (0, -D / 2 - 0.65, 3.06), (2.3, 1.4, 0.1), "snow", (math.radians(18), 0, 0))
    box(p, (0, -D / 2 - 0.9, 0.42), (2.2, 1.3, 0.24), "stone_dark")                               # the step
    for x in (-W / 2 + 1.7, W / 2 - 1.7):
        box(p, (x, -D / 2 - 0.2, 2.0), (0.9, 0.1, 0.9), "timber_dark"); box(p, (x, -D / 2 - 0.26, 2.0), (0.66, 0.05, 0.66), "lamp_glass")
        box(p, (x, -D / 2 - 0.28, 2.0), (0.06, 0.05, 0.66), "timber_dark"); box(p, (x, -D / 2 - 0.28, 2.0), (0.66, 0.05, 0.06), "timber_dark")
    # the smoke hole's hood on the ridge
    box(p, (W * 0.18, 0, top + rise + 0.25), (1.0, 0.7, 0.3), "timber_dark"); box(p, (W * 0.18, 0, top + rise + 0.45), (1.2, 0.9, 0.1), "slate")
    box(p, (W * 0.18, 0, top + rise + 0.53), (1.1, 0.8, 0.08), "snow")
    if lean_to:                                                                                  # a lean-to for the winter's wood
        box(p, (W / 2 + 0.9, 0.4, 1.9), (1.8, D * 0.6, 0.12), "slate", (0, math.radians(-20), 0)); box(p, (W / 2 + 0.9, 0.4, 2.0), (1.7, D * 0.56, 0.08), "snow", (0, math.radians(-20), 0))
        for y in (-D * 0.25 + 0.4, D * 0.25 + 0.4): box(p, (W / 2 + 1.6, y, 0.8), (0.14, 0.14, 1.6), "timber_dark")
        for r in range(5):
            for k in range(6): box(p, (W / 2 + 0.9, -D * 0.2 + 0.4 + k * 0.42, 0.15 + r * 0.2), (0.9, 0.36, 0.18), "wood_cut" if (r + k) % 3 else "log")
    for i, x in enumerate((-W / 2 + 0.6, W / 2 - 0.6)): snowcap(p, (x, -D / 2 - 0.8, 0.05), (1.1, 0.6, 0.4), 2200 + i)
    return finish(p)

@piece("houses", (0, 150, 0))
def GK_Longhouse(): return _big_house("GK_Longhouse", 11.0, 6.5, 2.9, 4.6, False)

@piece("houses", (16, 150, 0))
def GK_Hall(): return _big_house("GK_Hall", 8.5, 6.0, 2.7, 4.0, True)

@piece("houses", (30, 150, 0))
def GK_TraderTent():
    p = P("GK_TraderTent"); W, D, Ht = 3.8, 3.2, 3.0
    # the A-frame: two pairs of poles and a ridge pole
    for y in (-D / 2, D / 2):
        for s in (-1, 1): cyl(p, (s * W / 2, y, 0), (s * 0.12, y, Ht + 0.25), 0.07, "timber_dark", 6)
    cyl(p, (0, -D / 2 - 0.3, Ht), (0, D / 2 + 0.3, Ht), 0.07, "timber_dark", 6)
    # the hides: both sloping sides, and the back; the front is open
    ang = math.atan2(Ht, W / 2); slope = math.hypot(W / 2, Ht)
    for s in (-1, 1):
        box(p, (s * W / 4, 0, Ht / 2), (0.08, D + 0.1, slope), "leather", (0, -s * (math.pi / 2 - ang), 0))
        box(p, (s * (W / 4 + 0.04), 0.1, Ht / 2 + 0.05), (0.06, D * 0.7, slope * 0.5), "canvas", (0, -s * (math.pi / 2 - ang), 0))   # a patch
        box(p, (s * (W / 4 - 0.25), 0, Ht * 0.72), (0.1, D + 0.2, slope * 0.42), "snow", (0, -s * (math.pi / 2 - ang), 0))           # snow on the upper slope
    v = [p.bm.verts.new(Vector((-W / 2, D / 2, 0))), p.bm.verts.new(Vector((W / 2, D / 2, 0))), p.bm.verts.new(Vector((0, D / 2, Ht)))]
    p.bm.faces.new(v); _tag(p, v, "leather")
    # the mouth: a plank counter on two barrels, a fur over one end, a scale
    box(p, (0, -D / 2 + 0.25, 0.98), (2.6, 0.6, 0.08), "plank")
    for x in (-1.0, 1.0): cyl(p, (x, -D / 2 + 0.25, 0), (x, -D / 2 + 0.25, 0.94), 0.3, "plank_old", 8)
    lump(p, (0.8, -D / 2 + 0.2, 1.06), (0.45, 0.28, 0.07), "blanket", 2301, 0.3, 1)
    box(p, (-0.7, -D / 2 + 0.25, 1.1), (0.3, 0.2, 0.16), "plank_old"); cyl(p, (-0.2, -D / 2 + 0.25, 1.02), (-0.2, -D / 2 + 0.25, 1.3), 0.02, "brass", 5)
    box(p, (-0.2, -D / 2 + 0.25, 1.3), (0.4, 0.03, 0.03), "brass")
    # inside: furs on the ground, a stool, wares hung from the ridge
    disc(p, (0, 0.3, 0.0), 1.4, 1.0, "leather", 2302, 12, 0.12, 0.03)
    disc(p, (0.3, 0.5, 0.0), 0.8, 0.6, "birch", 2303, 10, 0.15, 0.05)
    cyl(p, (-1.0, 0.9, 0), (-1.0, 0.9, 0.45), 0.2, "plank_old", 7)
    for i, y in enumerate((-0.6, 0.2, 0.9)):
        cyl(p, (0, y, Ht - 0.05), (0, y, Ht - 0.7), 0.012, "rope", 4)
        lump(p, (0, y, Ht - 0.95), (0.18, 0.12, 0.3), ("leather", "blanket", "canvas")[i], 2310 + i, 0.25, 1)
    return finish(p)

# ---------------------------------------------------------------- the guest house, in parts
GW, GD, GH, GT = 9.0, 6.0, 2.7, 0.34      # inside width (X), depth (Y), wall height, wall thickness
GDOOR = 1.3

@piece("guest", (0, 170, 0))
def GK_Guest_Base():
    p = P("GK_Guest_Base"); rnd = random.Random(2401)
    box(p, (0, 0, -0.2), (GW + GT * 2 + 0.5, GD + GT * 2 + 0.5, 0.5), "stone_grey")                # the footing
    for i in range(int(GW / 0.42)):                                                                # the floor: boards across
        x = -GW / 2 + 0.21 + i * 0.42
        box(p, (x, 0, 0.03), (0.4, GD, 0.06), rnd.choice(("plank", "plank", "plank_old")))
    # (2026-11-17, the user: "there's no room at all to walk"; "the hearth by a wall, so it reads as one, it looks as if
    # I'd lit a campfire in the middle of the room"): the long pit and the four posts are gone; the fire is in a stone
    # fireplace on the left wall (GK_Guest_Fireplace), its chimney in the roof. A rag rug in the middle, by the door.
    disc(p, (0.3, -0.4, 0.065), 1.5, 1.0, "blanket", 2440, 12, 0.1, 0.02)
    return finish(p)

def _guest_wall(name, c, along_x, length, seed, door=False):
    p = P(name)
    gap = (-GDOOR / 2, GDOOR / 2) if door else None
    _logwall(p, c, along_x, length, 0.0, GH, GT, gap=gap, seed=seed)
    return p

@piece("guest", (14, 170, 0))
def GK_Guest_WallBack():
    y = GD / 2 + GT / 2
    p = _guest_wall("GK_Guest_WallBack", (0, y), True, GW + GT * 2, 31)
    yi = GD / 2 - 0.02                                                                              # the inside face
    # two round shields, antlers between them, a long shelf with pots
    for x, k in ((-2.6, "cloth_red"), (2.6, "cloth_violet")):
        cyl(p, (x, yi, 1.75), (x, yi - 0.07, 1.75), 0.48, k, 12); cyl(p, (x, yi - 0.07, 1.75), (x, yi - 0.12, 1.75), 0.12, "iron", 8)
        cyl(p, (x, yi - 0.02, 1.75), (x, yi - 0.05, 1.75), 0.52, "timber_dark", 12)
    box(p, (0, yi - 0.06, 1.95), (0.3, 0.12, 0.22), "birch")
    for s in (-1, 1):
        cyl(p, (s * 0.12, yi - 0.08, 2.0), (s * 0.6, yi - 0.1, 2.35), 0.035, "birch", 5)
        for t in (0.35, 0.7): cyl(p, (s * (0.12 + 0.48 * t), yi - 0.09, 2.0 + 0.35 * t), (s * (0.2 + 0.48 * t), yi - 0.1, 2.3 + 0.3 * t), 0.022, "birch", 4)
    box(p, (0, yi - 0.16, 1.2), (3.0, 0.3, 0.06), "plank")
    for x in (-1.1, -0.4, 0.5, 1.2): cyl(p, (x, yi - 0.16, 1.23), (x, yi - 0.16, 1.23 + 0.22), 0.1, ("clay", "plank_old", "clay", "iron")[int(x * 10) % 4], 7)
    return finish(p)

@piece("guest", (26, 170, 0))
def GK_Guest_WallFront():
    y = -GD / 2 - GT / 2
    p = _guest_wall("GK_Guest_WallFront", (0, y), True, GW + GT * 2, 32, door=True)
    for s in (-1, 1): box(p, (s * (GDOOR / 2 + 0.07), y, 1.12), (0.14, GT + 0.12, 2.24), "timber_dark")   # the door's posts
    box(p, (0, y, 2.3), (GDOOR + 0.5, GT + 0.14, 0.18), "timber_dark")                                # its lintel, carved
    box(p, (0, y, 2.52), (GDOOR + 0.9, GT, 0.3), "log_dark")
    for x in (-0.5, 0.0, 0.5): box(p, (x, y - GT / 2 - 0.05, 2.3), (0.14, 0.05, 0.12), "beam")
    box(p, (0, y - 0.7, -0.02), (2.0, 1.2, 0.12), "stone_dark")                                       # the step outside
    # outside: a lamp by the door, a sign-board (a bed and a flame), snow at the foot
    box(p, (1.3, y - GT / 2 - 0.2, 1.9), (0.06, 0.4, 0.06), "iron"); box(p, (1.3, y - GT / 2 - 0.4, 1.68), (0.2, 0.2, 0.3), "lamp_glass")
    box(p, (-1.5, y - GT / 2 - 0.06, 1.9), (0.9, 0.06, 0.6), "plank"); box(p, (-1.65, y - GT / 2 - 0.1, 1.82), (0.4, 0.03, 0.12), "blanket")
    box(p, (-1.82, y - GT / 2 - 0.1, 1.9), (0.06, 0.03, 0.28), "timber_dark"); lump(p, (-1.25, y - GT / 2 - 0.1, 1.92), (0.1, 0.03, 0.16), "lamp_glass", 2451, 0.3, 1)
    # inside: pegs with a cloak and a coil of rope by the door
    yi = -GD / 2 + 0.02
    box(p, (2.6, yi + 0.05, 1.8), (1.4, 0.06, 0.1), "timber_dark")
    lump(p, (2.2, yi + 0.14, 1.35), (0.26, 0.1, 0.5), "blanket", 2452, 0.2, 1); lump(p, (3.0, yi + 0.12, 1.55), (0.2, 0.08, 0.22), "rope", 2453, 0.2, 1)
    return finish(p)

@piece("guest", (38, 170, 0))
def GK_Guest_WallLeft():
    x = -GW / 2 - GT / 2
    p = _guest_wall("GK_Guest_WallLeft", (x, 0), False, GD, 33)
    xi = -GW / 2 + 0.02
    # (the fireplace stands against the middle of this wall: a hide hangs either side of it)
    for y in (-2.0, 2.0): box(p, (xi + 0.04, y, 1.55), (0.06, 0.9, 1.3), "leather"); box(p, (xi + 0.07, y, 1.55), (0.04, 0.6, 0.85), "birch")
    return finish(p)

@piece("guest", (46, 170, 0))
def GK_Guest_WallRight():
    x = GW / 2 + GT / 2
    p = _guest_wall("GK_Guest_WallRight", (x, 0), False, GD, 34)
    xi = GW / 2 - 0.02
    box(p, (xi - 0.14, -1.2, 1.6), (0.28, 1.6, 0.06), "plank"); box(p, (xi - 0.14, -1.2, 1.0), (0.28, 1.6, 0.06), "plank")   # shelves: blankets and lamps
    for y, k in ((-1.7, "blanket"), (-1.2, "canvas"), (-0.7, "blanket")): box(p, (xi - 0.14, y, 1.1), (0.24, 0.36, 0.14), k)
    for y in (-1.6, -0.9): box(p, (xi - 0.14, y, 1.72), (0.14, 0.14, 0.2), "lamp_glass")
    for z in (0.5, 1.1, 1.7, 2.3): box(p, (xi - 0.03, 1.4, z), (0.05, 0.5, 0.08), "timber_dark")          # a ladder to the loft, against the wall
    for y in (1.15, 1.65): box(p, (xi - 0.03, y, 1.35), (0.06, 0.07, 2.6), "timber_dark")
    return finish(p)

@piece("guest", (58, 170, 0))
def GK_Guest_Roof():
    p = P("GK_Guest_Roof"); W, D, rise = GW + GT * 2, GD + GT * 2, 4.2
    _gable_ends(p, W, D, GH, rise); _steep_roof(p, W, D, GH, rise, 0.6)
    for x in (-W / 2 - 0.6, W / 2 + 0.6): _crossed_beams(p, x, D, GH, rise, 0.6)
    box(p, (0, 0, GH + rise + 0.28), (1.4, 0.8, 0.32), "timber_dark"); box(p, (0, 0, GH + rise + 0.5), (1.7, 1.0, 0.1), "slate"); box(p, (0, 0, GH + rise + 0.58), (1.6, 0.9, 0.08), "snow")
    box(p, (0, 0, GH + 0.06), (W, D, 0.1), "plank_old")                                              # the loft's boards, seen from below
    # the fireplace's chimney, up the left wall and out through the roof, a slate cap and snow on it
    cyl(p, (-GW / 2 + 0.3, 0, GH), (-GW / 2 + 0.3, 0, GH + rise + 1.0), 0.5, "stone_grey", 6)
    box(p, (-GW / 2 + 0.3, 0, GH + rise + 1.08), (1.2, 1.2, 0.14), "slate"); box(p, (-GW / 2 + 0.3, 0, GH + rise + 1.17), (1.1, 1.1, 0.06), "snow")
    return finish(p)

@piece("guest", (72, 170, 0))
def GK_Guest_Bed():
    """a box bed, 1.1 x 2.1 m, long along Y, its head at +Y (against a wall)"""
    p = P("GK_Guest_Bed")
    box(p, (0, 0, 0.28), (1.1, 2.1, 0.12), "plank_old")
    for x in (-0.55, 0.55): box(p, (x, 0, 0.42), (0.08, 2.1, 0.5), "timber_dark")
    box(p, (0, -1.05, 0.38), (1.18, 0.08, 0.42), "timber_dark")
    box(p, (0, 1.05, 0.75), (1.18, 0.1, 1.2), "timber_dark")                                         # the carved head-board
    for x in (-0.3, 0.0, 0.3): box(p, (x, 0.99, 1.0), (0.14, 0.04, 0.4), "beam")
    for x in (-0.59, 0.59): box(p, (x, 1.05, 1.45), (0.12, 0.14, 0.22), "timber_dark")               # two little carved heads
    box(p, (0, 0, 0.4), (0.96, 1.96, 0.16), "straw")
    box(p, (0, -0.3, 0.5), (0.98, 1.3, 0.07), "blanket")
    lump(p, (0.05, -0.2, 0.56), (0.5, 0.75, 0.06), "birch", 2460, 0.2, 1)                            # a white fur over it
    lump(p, (-0.1, -0.7, 0.58), (0.42, 0.3, 0.05), "leather", 2461, 0.25, 1)
    box(p, (0, 0.72, 0.54), (0.6, 0.32, 0.12), "canvas")
    for y in (-0.9, 0.9):
        for x in (-0.5, 0.5): box(p, (x, y, 0.11), (0.1, 0.1, 0.22), "timber_dark")
    return finish(p)

@piece("guest", (78, 170, 0))
def GK_Guest_Table():
    """a long table (2.6 x 0.9 m, along X) with a bench either side, bowls, a jug and a loaf"""
    p = P("GK_Guest_Table")
    box(p, (0, 0, 0.78), (2.6, 0.9, 0.08), "plank")
    for x in (-1.0, 1.0):
        box(p, (x, 0, 0.38), (0.12, 0.7, 0.76), "timber_dark"); box(p, (x, 0, 0.05), (0.2, 0.9, 0.1), "timber_dark")
    box(p, (0, 0, 0.3), (2.0, 0.1, 0.1), "timber_dark")
    for y in (-0.75, 0.75):
        box(p, (0, y, 0.44), (2.4, 0.32, 0.07), "plank_old")
        for x in (-1.0, 1.0): box(p, (x, y, 0.21), (0.1, 0.28, 0.42), "timber_dark")
    for x, y in ((-0.8, -0.2), (-0.1, 0.22), (0.7, -0.15)): cyl(p, (x, y, 0.82), (x, y, 0.88), 0.13, "clay", 8, 0.09)
    cyl(p, (0.3, 0.2, 0.82), (0.3, 0.2, 1.08), 0.09, "clay", 7, 0.06); lump(p, (-0.5, 0.15, 0.88), (0.2, 0.12, 0.07), "straw", 2470, 0.2, 1)
    box(p, (1.0, 0.1, 0.9), (0.08, 0.08, 0.18), "lamp_glass")
    return finish(p)

@piece("guest", (84, 170, 0))
def GK_Guest_Chest():
    p = P("GK_Guest_Chest")
    box(p, (0, 0, 0.3), (1.1, 0.62, 0.52), "plank_old"); box(p, (0, 0, 0.6), (1.14, 0.66, 0.12), "timber_dark")
    for x in (-0.4, 0.0, 0.4): box(p, (x, 0, 0.34), (0.06, 0.68, 0.64), "iron")
    box(p, (0, -0.33, 0.48), (0.14, 0.04, 0.14), "brass")
    lump(p, (0.2, 0.05, 0.69), (0.45, 0.3, 0.05), "birch", 2480, 0.25, 1)
    return finish(p)

@piece("guest", (96, 170, 0))
def GK_Guest_Door():
    """the guest house's door leaf (2026-11-17), hinged at its own origin: five planks, two iron straps outside (-Y), two
    battens inside, an iron ring. It stretches along +X from the hinge."""
    p = P("GK_Guest_Door"); w, h = GDOOR - 0.08, 2.14
    for i in range(5): box(p, (w * (i + 0.5) / 5, 0, 0.03 + h / 2), (w / 5 - 0.012, 0.07, h), ("plank", "plank_old")[i % 2])
    for z in (0.45, 1.75):
        box(p, (w / 2, -0.045, z), (w - 0.04, 0.02, 0.1), "iron")
        box(p, (w / 2, 0.045, z), (w - 0.06, 0.03, 0.09), "timber_dark")
    cyl(p, (w - 0.17, -0.04, 1.1), (w - 0.17, -0.085, 1.1), 0.075, "iron", 8)
    cyl(p, (w - 0.17, -0.085, 1.1), (w - 0.17, -0.1, 1.1), 0.04, "timber_dark", 8)
    return finish(p)

@piece("guest", (108, 170, 0))
def GK_Guest_Fireplace():
    """the hall's fireplace (2026-11-17), in the hall's own space like its walls: against the left wall's middle, a stone
    hearth with a raised hearthstone, two jambs, a lintel and a timber mantel with pots on it, logs on iron fire-dogs
    in a bed of ash, a kettle on a crane. Its chimney is in GK_Guest_Roof."""
    p = P("GK_Guest_Fireplace"); rnd = random.Random(2490); x0 = -GW / 2
    box(p, (x0 + 0.62, 0, 0.07), (1.24, 2.3, 0.14), "stone_dark")                                   # the hearthstone
    for y in (-0.82, 0.82):                                                                          # the jambs, of rough stones
        for k in range(6):
            lump(p, (x0 + 0.38 + (k % 2) * 0.06, y, 0.25 + k * 0.24), (0.42, 0.24, 0.15), rnd.choice(("stone", "stone_grey", "stone_grey")), 2491 + k + int(y * 10), 0.15)
    box(p, (x0 + 0.1, 0, 0.8), (0.2, 1.4, 1.6), "stone_dark")                                       # the back of the firebox, sooted
    box(p, (x0 + 0.42, 0, 1.68), (0.84, 2.0, 0.3), "stone_grey")                                    # the lintel
    box(p, (x0 + 0.33, 0, 2.25), (0.66, 1.7, 0.84), "stone_grey")                                   # the breast, up to the roof
    box(p, (x0 + 0.88, 0, 1.88), (0.26, 2.2, 0.09), "timber_dark")                                  # the mantel
    cyl(p, (x0 + 0.86, -0.7, 1.93), (x0 + 0.86, -0.7, 2.12), 0.08, "clay", 7); cyl(p, (x0 + 0.86, 0.6, 1.93), (x0 + 0.86, 0.6, 2.05), 0.1, "iron", 7)
    box(p, (x0 + 0.86, 0.05, 1.98), (0.12, 0.3, 0.08), "birch")
    disc(p, (x0 + 0.45, 0, 0.14), 0.55, 0.42, "ash", 2497, 10, 0.1, 0.02)                           # the ash bed
    for y in (-0.32, 0.32):                                                                         # the fire-dogs
        box(p, (x0 + 0.45, y, 0.24), (0.6, 0.05, 0.05), "iron"); cyl(p, (x0 + 0.72, y, 0.14), (x0 + 0.72, y, 0.42), 0.03, "iron", 5)
    for k, (yy, zz) in enumerate(((-0.12, 0.3), (0.12, 0.3), (0.0, 0.42))):                         # three logs on them
        cyl(p, (x0 + 0.2, yy, zz), (x0 + 0.7, yy + (0.05 if k % 2 else -0.05), zz), 0.075, "char" if k == 2 else "bark_dark", 6)
    cyl(p, (x0 + 0.22, 0.6, 0.15), (x0 + 0.22, 0.6, 1.4), 0.025, "iron", 5)                         # the crane and its kettle
    cyl(p, (x0 + 0.22, 0.6, 1.3), (x0 + 0.6, 0.15, 1.3), 0.02, "iron", 4)
    cyl(p, (x0 + 0.58, 0.15, 0.82), (x0 + 0.58, 0.15, 1.05), 0.14, "iron", 8); cyl(p, (x0 + 0.58, 0.15, 1.05), (x0 + 0.58, 0.15, 1.3), 0.01, "iron", 4)
    for k in range(4): box(p, (x0 + 1.05, 1.25 + (k % 2) * 0.14, 0.2 + k * 0.17), (0.3, 0.13, 0.13), "bark_dark")   # split wood stacked beside it
    return finish(p)

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("EMBERFALL2 faces", build()); bpy.context.view_layer.update()
    if "render" in args:
        setup_render()
        render_cards("houses", cols=3, w=640, h=520); os.replace(os.path.join(PREV, "forestkit_houses.png"), os.path.join(PREV, "gk_emberfall_houses.png"))
        render_cards("guest", cols=5, w=480, h=400); os.replace(os.path.join(PREV, "forestkit_guest.png"), os.path.join(PREV, "gk_guesthouse_parts.png"))
    if "export" in args:
        export_all()
