# The caves under the mine, rebuilt (Chapter VIII level 6; the user, 2026-11-24: "level 6 all water, only islets where the
# crystals are, and here and there planks"; "if you mine a crystal it stops glowing"; "at the start of chapter VIII a lake
# with a waterfall: when you get through the whole cave you come down that waterfall into the pond").
#   GK_CavePlanks        a plank walkway, 4 m long (along -Y/+Y), 1.4 m wide, its deck 0.35 m over the cave floor, on posts
#   GK_CaveCrystal       a cluster of blue cave crystal grown out of a dark rock (mined with a pick; glows blue)
#   GK_CaveCrystalMined  the same rock after the pick: broken, dull stumps and chips (no glow)
#   GK_WaterfallCliff    a rock face ~12 m wide, 13 m high: the river comes out of a dark mouth near the top and falls
#                        into the pond below; iron rungs and cut steps up its right side (the way back up, once known)
# Front faces -Y (= Unity +Z); origin at the foot. Loads greyspine_kit.py (its GK_SPEC has the colours).
# Run headless: blender -b --factory-startup --python gk_cave.py -- build render export
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()


@piece("cave", (0, 140, 0))
def GK_CavePlanks():
    p = P("GK_CavePlanks"); rnd = random.Random(2401)
    deck = 0.35
    # two stringers under the boards, a little crooked
    for x in (-0.5, 0.5):
        box(p, (x, 0.0, deck - 0.12), (0.12, 4.0, 0.12), "beam", (0.0, rnd.uniform(-0.01, 0.01), 0.0))
    # the boards across, uneven, gaps between, one or two split
    y = -1.9
    i = 0
    while y < 1.95:
        w = rnd.uniform(0.26, 0.34)
        lift = rnd.uniform(-0.012, 0.012)
        key = "plank_wet" if rnd.random() < 0.7 else "plank_old"
        box(p, (rnd.uniform(-0.04, 0.04), y + w / 2, deck - 0.02 + lift), (1.4 + rnd.uniform(-0.08, 0.1), w, 0.05), key, (rnd.uniform(-0.015, 0.015), 0.0, rnd.uniform(-0.04, 0.04)))
        y += w + rnd.uniform(0.03, 0.06); i += 1
    # posts driven into the river bed, lashed to the stringers
    for (x, yy) in ((-0.55, -1.7), (0.55, -1.75), (-0.55, 1.7), (0.55, 1.72), (-0.56, 0.0), (0.56, 0.05)):
        cyl(p, (x, yy, -0.45), (x + rnd.uniform(-0.03, 0.03), yy, deck - 0.05), 0.07, "beam", 6, 0.065)
        cyl(p, (x, yy, deck - 0.2), (x, yy, deck - 0.1), 0.085, "rope", 6, 0.085)
    # a rope rail on one side, sagging between two short stakes
    for yy in (-1.7, 1.7):
        cyl(p, (0.68, yy, deck - 0.1), (0.68, yy, deck + 0.75), 0.045, "beam", 5, 0.04)
    for k in range(8):
        t0, t1 = k / 8.0, (k + 1) / 8.0
        def at(t): return Vector((0.68, -1.7 + 3.4 * t, deck + 0.7 - 0.18 * math.sin(math.pi * t)))
        cyl(p, at(t0), at(t1), 0.02, "rope", 4, 0.02)
    # an iron spike or two, rusted
    box(p, (-0.3, 0.6, deck + 0.02), (0.04, 0.04, 0.02), "rust")
    box(p, (0.25, -1.1, deck + 0.02), (0.04, 0.04, 0.02), "rust")
    return finish(p)


def _crystal_rock(p, rnd):
    lump(p, (0.0, 0.0, 0.28), (0.95, 0.8, 0.45), "cave_rock", 2410, 0.25)
    lump(p, (0.55, -0.35, 0.18), (0.45, 0.4, 0.28), "stone_dark", 2411, 0.25)
    lump(p, (-0.6, 0.3, 0.15), (0.4, 0.38, 0.22), "stone_dark", 2412, 0.25)


SPIKES = ((0.0, 0.05, 1.65, 0.0, 0.05, 0.2), (0.32, -0.12, 1.15, 0.22, -0.1, 0.16), (-0.3, 0.1, 1.25, -0.25, 0.12, 0.17),
          (0.12, 0.35, 0.95, 0.08, 0.25, 0.13), (-0.12, -0.32, 0.85, -0.05, -0.28, 0.13), (0.5, 0.25, 0.7, 0.3, 0.15, 0.11),
          (-0.5, -0.2, 0.6, -0.3, -0.2, 0.1), (0.62, -0.4, 0.5, 0.25, -0.15, 0.09))


@piece("cave", (5, 140, 0))
def GK_CaveCrystal():
    p = P("GK_CaveCrystal"); rnd = random.Random(2420)
    _crystal_rock(p, rnd)
    for (x, y, h, lx, ly, r) in SPIKES:
        base = Vector((x * 0.8, y * 0.8, 0.35))
        tip = base + Vector((lx * 0.7, ly * 0.7, h))
        mid = base.lerp(tip, 0.72)
        cyl(p, base, mid, r, "cave_crystal", 6, r * 0.85)        # the six-sided shaft
        cyl(p, mid, tip, r * 0.85, "cave_crystal", 6, 0.0)       # its point
    for i in range(6):                                           # small ones at the foot
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0.6, 0.9)
        b = Vector((math.cos(a) * d, math.sin(a) * d, 0.1))
        cyl(p, b, b + Vector((math.cos(a) * 0.12, math.sin(a) * 0.12, rnd.uniform(0.2, 0.35))), 0.05, "cave_crystal", 5, 0.0)
    return finish(p)


@piece("cave", (10, 140, 0))
def GK_CaveCrystalMined():
    p = P("GK_CaveCrystalMined"); rnd = random.Random(2420)
    _crystal_rock(p, rnd)
    for (x, y, h, lx, ly, r) in SPIKES:
        base = Vector((x * 0.8, y * 0.8, 0.35))
        tip = base + Vector((lx * 0.7, ly * 0.7, h))
        stub = base.lerp(tip, rnd.uniform(0.28, 0.42))           # snapped off low
        cyl(p, base, stub, r, "cave_crystal_dull", 6, r * 0.7)
        box(p, (stub.x, stub.y, stub.z + 0.01), (r * 1.4, r * 1.2, 0.04), "cave_crystal_dull", (rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), rnd.uniform(0, 3)))
    for i in range(9):                                           # chips scattered round it
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0.7, 1.3)
        lump(p, (math.cos(a) * d, math.sin(a) * d, 0.04), (0.08, 0.06, 0.04), "cave_crystal_dull" if i % 3 else "stone_dark", 2440 + i, 0.3)
    return finish(p)


@piece("cave", (18, 140, 0))
def GK_WaterfallCliff():
    p = P("GK_WaterfallCliff"); rnd = random.Random(2450)
    W, H = 12.0, 13.0
    # the rock face: big stacked lumps, darker where the spray keeps it wet
    for i in range(16):
        x = rnd.uniform(-W / 2, W / 2); z = rnd.uniform(1.0, H - 1.0)
        if abs(x) < 1.6 and z < H - 2.5: x += 2.4 if x >= 0 else -2.4   # leave the fall's channel open
        s = rnd.uniform(1.8, 3.2)
        lump(p, (x, 1.6 + rnd.uniform(0, 1.2), z), (s, s * 0.8, s * 0.9), "stone_grey" if z > H * 0.5 else "stone_dark", 2451 + i, 0.24)
    for x in (-5.5, -3.0, 3.0, 5.5):                             # its foot
        lump(p, (x, 0.8, 1.2), (2.2, 1.6, 1.5), "stone_dark", 2470 + int(x * 10), 0.24)
    lump(p, (0.0, 2.8, H * 0.5), (2.2, 1.2, H * 0.55), "stone_dark", 2480, 0.18)   # the wet channel behind the fall
    # the cave mouth the river comes out of, near the top
    lump(p, (0.0, 1.9, H - 1.6), (1.7, 0.6, 1.2), "cave_rock", 2481, 0.15)
    disc(p, (0.0, 1.35, H - 1.8), 1.25, 0.95, "ink", 2482, 12, 0.12, 0.0)          # black inside
    bpy_rot = (math.pi / 2, 0, 0)
    # the falling water: a lip, then sheets dropping to the pond, wider as they fall
    box(p, (0.0, 1.0, H - 2.55), (2.2, 0.9, 0.12), "falls")
    for k in range(6):
        z0 = H - 2.6 - k * (H - 2.6) / 6.0; z1 = z0 - (H - 2.6) / 6.0
        w0 = 1.9 + k * 0.18; y = 0.75 - k * 0.12
        box(p, (rnd.uniform(-0.05, 0.05), y, (z0 + z1) / 2), (w0, 0.1, (z0 - z1) + 0.05), "falls", (0.06, 0, 0))
        box(p, (rnd.uniform(-0.3, 0.3), y - 0.08, (z0 + z1) / 2), (w0 * 0.3, 0.06, (z0 - z1) * 0.9), "foam", (0.06, 0, 0))
    # where it lands: foam and wet stones
    for i in range(9):
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0.3, 1.6)
        lump(p, (math.cos(a) * d, -0.3 + math.sin(a) * d * 0.6, 0.08), (rnd.uniform(0.3, 0.55), rnd.uniform(0.25, 0.4), 0.1), "foam", 2490 + i, 0.3)
    # icicles where the spray freezes at the sides, snow on the top
    for i in range(10):
        x = rnd.choice((-1, 1)) * rnd.uniform(2.6, 4.0); z = rnd.uniform(4.0, H - 2.0)
        cyl(p, (x, 0.3, z), (x, 0.3, z - rnd.uniform(0.4, 1.0)), 0.07, "ice", 5, 0.0)
    for i in range(6):
        x = -W / 2 + 1.0 + i * (W - 2.0) / 5.0
        if abs(x) < 1.8: continue
        snowcap(p, (x, 1.8, H + 0.3), (1.6, 1.3, 0.35), 2500 + i)
    # the way up, on its right side: steps cut in the rock and iron rungs in the steep bits
    for k in range(9):
        z = 0.5 + k * 1.3; x = 3.4 + 0.25 * math.sin(k * 1.3)
        if k % 3 == 2:
            for r in range(3):
                zz = z - 0.4 + r * 0.42
                cyl(p, (x - 0.3, 0.15, zz), (x + 0.3, 0.15, zz), 0.03, "iron", 5)
        else:
            box(p, (x, -0.05, z), (0.9, 0.55, 0.14), "stone_grey", (0, 0, rnd.uniform(-0.1, 0.1)))
    return finish(p)


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("CAVE faces", build()); bpy.context.view_layer.update()
    if "render" in args:
        setup_render(); render_cards("cave", cols=4, w=640, h=560)
    if "export" in args:
        export_all()
