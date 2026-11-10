# Chapter VII's icons for the rebuild's new things (2026-11-10): the tasks' quest items, the warden's four pieces, the
# forest's mushrooms. Drawn from shapes with the Pit icons' tools and in the same item style (pit_icons.py: a white
# glyph shaded top to bottom, a dark outline, a drop shadow; the inventory tints it with the item's colour).
# They are written to Blender/previews/ch7_icons/ and shown on previews/ch7_icons.png; after the user's approval
# "-- install" copies them to Art/Resources/Icons/<item id>.png.
# Run headless: blender -b --python Blender/tools/ch7_icons.py            (draw + contact sheet)
#               blender -b --python Blender/tools/ch7_icons.py -- install  (the same, and copy into the game)
import sys, shutil
_src = open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\pit_icons.py", encoding="utf-8").read()
exec(_src[:_src.rindex("\nrun()")])   # its shapes and styles, without drawing the Pit's icons again

def outline(d, w): return np.abs(d) - w

def hexagon(cx, cy, r):
    return poly([(cx + r * math.cos(math.radians(60 * k)), cy + r * math.sin(math.radians(60 * k))) for k in range(6)])

def g_coil_rope():   # a coil hung up: three turns, bound at the top, the loose end hanging
    turns = U(ring(0.5, 0.56, 0.3, 0.036), ring(0.5, 0.56, 0.2, 0.03), ring(0.5, 0.56, 0.115, 0.024))
    bind = box(0.42, 0.13, 0.58, 0.36, 0.03)
    end = U(capsule(0.56, 0.3, 0.7, 0.5, 0.026), capsule(0.7, 0.5, 0.74, 0.74, 0.026))
    return cut(U(turns, bind, end), capsule(0.42, 0.21, 0.58, 0.21, 0.008), capsule(0.42, 0.28, 0.58, 0.28, 0.008))

def g_plank_bundle():   # three sawn planks on the slant, two ties round them
    def plank(y, dx): return poly([(0.1 + dx, y + 0.1), (0.82 + dx, y - 0.1), (0.86 + dx, y + 0.02), (0.14 + dx, y + 0.22)])
    planks = U(plank(0.3, 0.02), plank(0.46, 0.0), plank(0.62, 0.03))
    ties = U(capsule(0.3, 0.22, 0.36, 0.86, 0.03), capsule(0.64, 0.14, 0.7, 0.78, 0.03))
    gaps = U(capsule(0.12, 0.555, 0.86, 0.35, 0.007), capsule(0.12, 0.715, 0.86, 0.51, 0.007))
    return U(cut(planks, gaps), ties)

def g_honeycomb():   # a broken piece of comb, its cells open, honey running from it
    cells = []
    for q, r in ((0, 0), (1, 0), (-1, 0), (0, -1), (1, -1), (-1, 1), (0, 1)):
        cells.append((0.5 + 0.215 * (q + r * 0.5), 0.44 + 0.186 * r))
    body = U(*[hexagon(x, y, 0.135) for x, y in cells])
    holes = U(*[hexagon(x, y, 0.07) for x, y in cells])
    drip = U(capsule(0.42, 0.7, 0.42, 0.82, 0.035), teardrop(0.42, 0.88, 0.05, 0.76))
    return U(cut(body, holes), drip)

def g_fenwort():   # a rosette of broad leaves and one flower spike
    leaves = U(*[ellipse(0.5 + 0.2 * math.cos(a), 0.74 + 0.2 * math.sin(a) * 0.8, 0.22, 0.075, a) for a in (math.radians(v) for v in (200, 235, 305, 340))])
    stem = capsule(0.5, 0.8, 0.52, 0.3, 0.02)
    spike = U(*[circle(0.52 + (0.05 if k % 2 else -0.05), 0.5 - 0.075 * k, 0.05 - 0.004 * k) for k in range(5)], circle(0.52, 0.13, 0.035))
    veins = U(capsule(0.5, 0.78, 0.24, 0.66, 0.006), capsule(0.5, 0.78, 0.76, 0.66, 0.006))
    return U(cut(leaves, veins), stem, spike)

def g_warden_cap():   # a boiled-leather cap: a round crown, a band, a short peak, a neck flap
    crown = cut(ellipse(0.47, 0.52, 0.3, 0.3), box(0, 0.52, 1, 1))
    band = box(0.16, 0.52, 0.78, 0.62, 0.02)
    peak = poly([(0.72, 0.54), (0.95, 0.66), (0.72, 0.64)])
    flap = poly([(0.16, 0.6), (0.4, 0.6), (0.36, 0.84), (0.14, 0.8)])
    knob = circle(0.47, 0.2, 0.035)
    return cut(U(crown, band, peak, flap, knob), capsule(0.19, 0.52, 0.75, 0.52, 0.008))

def g_warden_tabard():   # a sleeveless tabard, split at the hem, the watch's band across the chest
    body = poly([(0.3, 0.1), (0.42, 0.1), (0.5, 0.2), (0.58, 0.1), (0.7, 0.1), (0.82, 0.3), (0.74, 0.4), (0.76, 0.92), (0.54, 0.92), (0.5, 0.74), (0.46, 0.92), (0.24, 0.92), (0.26, 0.4), (0.18, 0.3)])
    lines = U(capsule(0.27, 0.46, 0.73, 0.46, 0.011), capsule(0.27, 0.58, 0.73, 0.58, 0.011))
    return cut(body, lines)

def g_warden_gloves():   # a gauntlet glove: the hand, a thumb, a long flared cuff with its edge
    hand = box(0.36, 0.2, 0.68, 0.56, 0.08)
    fingers = U(*[capsule(0.41 + 0.075 * k, 0.26, 0.41 + 0.075 * k, 0.13 + (0.02 if k in (0, 3) else 0.0), 0.034) for k in range(4)])
    thumb = capsule(0.36, 0.44, 0.24, 0.32, 0.04)
    cuff = poly([(0.38, 0.54), (0.66, 0.54), (0.8, 0.9), (0.26, 0.9)])
    return cut(U(hand, fingers, thumb, cuff), capsule(0.31, 0.8, 0.75, 0.8, 0.011), capsule(0.4, 0.56, 0.64, 0.56, 0.008))

def g_warden_boots():   # a heavy road boot: a tall shaft turned down at the knee, a thick nailed sole
    shaft = box(0.28, 0.12, 0.56, 0.7, 0.03)
    foot = U(box(0.28, 0.56, 0.84, 0.8, 0.09), ellipse(0.72, 0.68, 0.14, 0.12))
    sole = box(0.26, 0.8, 0.87, 0.9, 0.02)
    fold = box(0.23, 0.1, 0.61, 0.26, 0.03)
    nails = U(*[circle(0.34 + 0.115 * k, 0.85, 0.016) for k in range(5)])
    return cut(U(shaft, foot, sole, fold), capsule(0.25, 0.27, 0.59, 0.27, 0.008), capsule(0.28, 0.8, 0.85, 0.8, 0.008), nails)

def _cap(cx, cy, rx, ry): return cut(ellipse(cx, cy, rx, ry), box(0, cy, 1, 1))

def g_forest_mushrooms():   # two round brown caps on stout stems
    big = U(_cap(0.4, 0.5, 0.27, 0.24), box(0.32, 0.5, 0.48, 0.86, 0.05))
    small = U(_cap(0.72, 0.66, 0.17, 0.15), box(0.67, 0.66, 0.77, 0.88, 0.035))
    gills = U(capsule(0.17, 0.5, 0.63, 0.5, 0.008), capsule(0.58, 0.66, 0.86, 0.66, 0.007))
    return cut(U(big, small), gills)

def g_pale_caps():   # the pale ones: pointed caps, a skirt on a thin stem, a swollen foot
    def one(cx, top, base, w):
        cap = poly([(cx, top), (cx + w, top + w * 1.25), (cx - w, top + w * 1.25)])
        cap = smooth_u(cap, ellipse(cx, top + w * 1.2, w, w * 0.22), 0.02)
        stem = capsule(cx, top + w * 1.2, cx, base, 0.028)
        skirt = poly([(cx - 0.075, top + w * 1.75), (cx + 0.075, top + w * 1.75), (cx + 0.03, top + w * 1.52), (cx - 0.03, top + w * 1.52)])
        return U(cap, stem, skirt, ellipse(cx, base, 0.065, 0.04))
    return U(one(0.36, 0.1, 0.86, 0.2), one(0.7, 0.36, 0.88, 0.14))

CH7 = {"item_coil_rope": g_coil_rope, "item_plank_bundle": g_plank_bundle, "item_honeycomb": g_honeycomb, "item_fenwort": g_fenwort,
       "item_warden_cap": g_warden_cap, "item_warden_tabard": g_warden_tabard, "item_warden_gloves": g_warden_gloves, "item_warden_boots": g_warden_boots,
       "item_forest_mushrooms": g_forest_mushrooms, "item_pale_caps": g_pale_caps}

def run7(install=False):
    out = os.path.join(PREV, "ch7_icons"); os.makedirs(out, exist_ok=True)
    tiles = []
    for iid, g in CH7.items():
        tiles.append(save(item_icon(g()), os.path.join(out, iid + ".png")))
        if install: shutil.copyfile(os.path.join(out, iid + ".png"), os.path.join(RES, "Icons", iid + ".png"))
    cols = 5; rows = (len(tiles) + cols - 1) // cols
    sheet = np.ones((rows * N, cols * N, 4)) * np.array([0.3, 0.3, 0.32, 1.0])
    for k, t in enumerate(tiles):
        r, c = divmod(k, cols)
        a = t[..., 3:]
        sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] = sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] * (1 - a) + t[..., :3] * a
    img = bpy.data.images.new("sheet", cols * N, rows * N, alpha=True)
    img.pixels = sheet[::-1].ravel(); img.filepath_raw = os.path.join(PREV, "ch7_icons.png"); img.file_format = 'PNG'; img.save()
    print("CH7 ICONS DONE", len(tiles), "installed" if install else "preview only")

run7("--" in sys.argv and "install" in sys.argv[sys.argv.index("--") + 1:])
