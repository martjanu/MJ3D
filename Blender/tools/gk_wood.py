# The Greyspine's woodcutting (Chapter VIII; the user, 2026-11-16: an axe to fell trees, logs carried to the village and
# split into firewood on a block there). The kit's own pieces, and the axe held in the hand:
#   GK_Stump             what a felled tree leaves: a low cut stump with roots, a little snow on it
#   GK_Log               the felled trunk, limbed: 2.2 m, lying along X, cut ends showing
#   GK_ChopBlock         Emberfall's chopping place: a wide block scarred by the axe, an axe standing in it, split wood
#                        lying about, and a stacked pile between two posts under a little snow (about 3 x 2 m)
#   item_c8_felling_axe  the woodcutter's axe (held): a 0.8 m ash haft and a single-bit head; the grip is the origin and
#                        it runs up +Z (Unity +Y), like the other held weapons (exported to Art/Resources/HeldWeapons)
# Felled wood uses the forest kit's "log" colours (bark that doesn't sway in the wind).
# Loads greyspine_kit.py. Run headless: blender -b --factory-startup --python gk_wood.py -- build render export
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()
HELD = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\HeldWeapons"

@piece("wood", (0, 120, 0))
def GK_Stump():
    p = P("GK_Stump"); rnd = random.Random(2301)
    cyl(p, (0, 0, 0), (0, 0, 0.42), 0.3, "log_dark", 10, 0.25)
    cyl(p, (0, 0, 0.42), (0.02, 0.01, 0.47), 0.25, "wood_cut", 10, 0.2)                    # the cut, a little slanted
    for i in range(5):                                                                    # roots running into the ground
        a = i * 1.26 + 0.3
        cyl(p, (math.cos(a) * 0.22, math.sin(a) * 0.22, 0.16), (math.cos(a) * 0.62, math.sin(a) * 0.62, 0.0), 0.09, "log_dark", 5, 0.04)
    for i in range(4):                                                                    # chips where the axe went in
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0.45, 0.8)
        box(p, (math.cos(a) * r, math.sin(a) * r, 0.02), (0.12, 0.05, 0.02), "wood_cut", (0, 0, a))
    lump(p, (-0.12, 0.1, 0.47), (0.2, 0.16, 0.05), "snow", 2305, 0.2)
    return finish(p)

@piece("wood", (3, 120, 0))
def GK_Log():
    p = P("GK_Log"); L = 1.1
    cyl(p, (-L, 0, 0.21), (L, 0, 0.21), 0.21, "log_dark", 10, 0.18)
    cyl(p, (-L - 0.01, 0, 0.21), (-L + 0.02, 0, 0.21), 0.19, "wood_cut", 10)             # the cut ends
    cyl(p, (L - 0.02, 0, 0.21), (L + 0.01, 0, 0.21), 0.16, "wood_cut", 10)
    for (x, a, ln) in ((-0.5, 1.2, 0.2), (0.2, -0.9, 0.16), (0.7, 2.2, 0.14)):           # limb stubs, lopped short
        cyl(p, (x, math.cos(a) * 0.17, 0.21 + math.sin(a) * 0.17), (x + 0.05, math.cos(a) * (0.17 + ln), 0.21 + math.sin(a) * (0.17 + ln)), 0.045, "log", 5, 0.035)
    lump(p, (0.25, 0.0, 0.42), (0.5, 0.14, 0.04), "snow", 2311, 0.2)
    return finish(p)

def _billet(p, c, yaw, length=0.42, seed=0):
    """one split piece of firewood: a wedge of pale wood with bark on its round side"""
    rnd = random.Random(seed)
    box(p, c, (length, 0.12, 0.09), "wood_cut", (rnd.uniform(-0.1, 0.1), 0, yaw))
    box(p, (c[0], c[1], c[2] - 0.04), (length * 0.98, 0.1, 0.03), "log_dark", (0, 0, yaw))

@piece("wood", (7, 120, 0))
def GK_ChopBlock():
    p = P("GK_ChopBlock"); rnd = random.Random(2330)
    # the block
    cyl(p, (0, 0, 0), (0, 0, 0.52), 0.4, "log_dark", 12, 0.37)
    cyl(p, (0, 0, 0.52), (0, 0, 0.55), 0.35, "wood_cut", 12)
    for i in range(6):                                                                    # years of axe marks
        a = rnd.uniform(0, 3.14)
        box(p, (rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.15), 0.556), (rnd.uniform(0.14, 0.26), 0.012, 0.004), "char", (0, 0, a))
    # the axe standing in it
    cyl(p, (0.06, 0.02, 0.6), (0.34, 0.1, 1.28), 0.022, "beam", 6)
    box(p, (0.06, 0.02, 0.62), (0.06, 0.2, 0.14), "iron", (0.0, -0.38, 0.28))
    # split wood lying where it fell
    for i in range(7):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0.62, 1.0)
        _billet(p, (math.cos(a) * r, math.sin(a) * r * 0.8 - 0.1, 0.06), rnd.uniform(0, 3.14), seed=2340 + i)
    # the stacked pile between two posts, to one side
    px = 1.75
    for y in (-0.62, 0.62): box(p, (px, y, 0.55), (0.1, 0.1, 1.1), "timber_dark")
    box(p, (px, 0, 0.04), (0.5, 1.3, 0.06), "plank_old")
    for row in range(6):
        for k in range(8):
            y = -0.5 + k * 0.143 + (0.07 if row % 2 else 0.0)
            if abs(y) > 0.54: continue
            box(p, (px + rnd.uniform(-0.02, 0.02), y, 0.12 + row * 0.105), (0.44, 0.125, 0.095), "wood_cut" if (row + k) % 3 else "log", (0, rnd.uniform(-0.05, 0.05), 0))
            box(p, (px + 0.222, y, 0.12 + row * 0.105), (0.01, 0.1, 0.07), "log_dark" if k % 2 else "wood_cut")
    lump(p, (px, 0.0, 0.76), (0.3, 0.6, 0.06), "snow", 2360, 0.15)
    return finish(p)

@piece("held", (12, 120, 0))
def item_c8_felling_axe():
    p = P("item_c8_felling_axe")
    cyl(p, (0, 0, -0.14), (0, 0, 0.66), 0.024, "beam", 8, 0.02)                           # the ash haft, a swell at the foot
    cyl(p, (0, 0, -0.16), (0, 0, -0.1), 0.03, "beam", 8)
    box(p, (0.02, 0, 0.6), (0.09, 0.05, 0.11), "iron")                                    # the eye
    box(p, (0.1, 0, 0.6), (0.1, 0.035, 0.12), "iron")                                     # the cheek
    box(p, (0.17, 0, 0.59), (0.06, 0.024, 0.17), "iron")                                  # flaring to the bit
    box(p, (0.205, 0, 0.585), (0.02, 0.012, 0.2), "birch")                                # the ground edge, bright
    box(p, (-0.035, 0, 0.6), (0.03, 0.05, 0.09), "iron")                                  # the poll
    return finish(p)

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("WOOD faces", build()); bpy.context.view_layer.update()
    if "render" in args:
        setup_render(); render_cards("wood", cols=3, w=640, h=520); os.replace(os.path.join(PREV, "forestkit_wood.png"), os.path.join(PREV, "gk_wood.png"))
        render_cards("held", cols=1, w=420, h=640); os.replace(os.path.join(PREV, "forestkit_held.png"), os.path.join(PREV, "gk_felling_axe.png"))
    if "export" in args:
        export_all([n for n in PIECES if PIECES[n][0] == "wood"])
        OUT = HELD; export_all(["item_c8_felling_axe"])
