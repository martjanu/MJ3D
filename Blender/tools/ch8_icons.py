# Chapter VIII's wood icons (2026-11-17, the user: "the sticks and the firewood must have different pictures"; all three
# wood things had the old driftwood icon). Drawn from shapes with the Pit icons' tools and in the same item style
# (pit_icons.py: a white glyph shaded top to bottom, a dark outline, a drop shadow; the inventory tints it with the
# item's colour). Written to Blender/previews/ch8_icons/ and a sheet previews/ch8_icons.png; "-- install" copies them
# to Art/Resources/Icons/<item id>.png.
# Run headless: blender -b --python Blender/tools/ch8_icons.py -- install
import sys, shutil
_src = open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\pit_icons.py", encoding="utf-8").read()
exec(_src[:_src.rindex("\nrun()")])

def g_sticks():   # a bundle of thin dry twigs, crossed, a cord round the middle, a fork or two
    twigs = U(capsule(0.14, 0.66, 0.86, 0.34, 0.03), capsule(0.12, 0.52, 0.88, 0.48, 0.028), capsule(0.16, 0.36, 0.84, 0.66, 0.03),
              capsule(0.2, 0.74, 0.8, 0.28, 0.024), capsule(0.7, 0.4, 0.8, 0.2, 0.02), capsule(0.28, 0.6, 0.18, 0.78, 0.018))
    cord = U(capsule(0.47, 0.34, 0.53, 0.66, 0.036))
    notch = U(capsule(0.44, 0.42, 0.56, 0.42, 0.007), capsule(0.45, 0.58, 0.55, 0.58, 0.007))
    return U(cut(twigs, capsule(0.47, 0.3, 0.53, 0.7, 0.05)), cut(cord, notch))

def g_firewood():   # split firewood: three quartered billets stacked, their split faces flat, the bark side round
    def billet(cx, cy, r):
        wedge = cut(ellipse(cx, cy, r, r), U(box(0, 0, 1, cy - 0.001 - r * 0.15, 0), box(0, 0, cx - r * 0.15, 1, 0)))
        return wedge
    pieces = U(billet(0.34, 0.66, 0.26), billet(0.68, 0.66, 0.26), billet(0.51, 0.36, 0.26))
    # the year rings round each piece's heart (the corner where the quarters met)
    grain = U(*[ring(cx - 0.04, cy - 0.04, r, 0.011) for cx, cy in ((0.34, 0.66), (0.68, 0.66), (0.51, 0.36)) for r in (0.11, 0.19)])
    return cut(pieces, grain)

def g_log():   # a felled trunk on the slant, its sawn end facing out with year rings, a stub of a branch
    trunk = U(capsule(0.2, 0.62, 0.66, 0.36, 0.17))
    end = ellipse(0.7, 0.36, 0.19, 0.19)
    rings = U(ring(0.7, 0.36, 0.12, 0.014), ring(0.7, 0.36, 0.06, 0.012))
    bark = U(capsule(0.18, 0.56, 0.5, 0.38, 0.008), capsule(0.24, 0.7, 0.56, 0.52, 0.008))
    return U(cut(trunk, U(bark, end)), cut(end, rings))

def _haft(): return capsule(0.22, 0.86, 0.64, 0.3, 0.04)

def g_pick_stone():   # a stone head lashed across the haft: a rough wedge each way, a binding of cord
    head = U(poly([(0.42, 0.2), (0.62, 0.3), (0.86, 0.5), (0.8, 0.54), (0.58, 0.42), (0.5, 0.36)]),
             poly([(0.62, 0.3), (0.56, 0.12), (0.36, 0.0 + 0.04), (0.34, 0.1), (0.5, 0.2)]))
    cord = U(capsule(0.5, 0.26, 0.64, 0.4, 0.035), capsule(0.54, 0.22, 0.66, 0.34, 0.03))
    return U(cut(_haft(), head), head, cut(cord, capsule(0.52, 0.28, 0.6, 0.36, 0.006)))

def g_pick_iron():   # the miner's pick: a long curved iron head, two points, a socket round the haft
    pts = [(0.3, 0.06), (0.42, 0.14), (0.54, 0.24), (0.64, 0.36), (0.74, 0.5), (0.86, 0.68)]
    head = U(*[capsule(a[0], a[1], b[0], b[1], 0.05 - 0.01 * abs(k - 2)) for k, (a, b) in enumerate(zip(pts, pts[1:]))])
    socket = ellipse(0.6, 0.32, 0.08, 0.08)
    return U(cut(_haft(), socket), head, socket)

def g_felling_axe():   # a woodcutter's axe: a long haft, one broad bit on the far end, a poll behind
    haft = capsule(0.2, 0.88, 0.66, 0.24, 0.035)
    bit = poly([(0.6, 0.2), (0.86, 0.14), (0.9, 0.42), (0.68, 0.38)])
    bit = smooth_u(bit, ellipse(0.88, 0.28, 0.05, 0.16), 0.03)
    poll = box(0.5, 0.16, 0.62, 0.32, 0.02)
    return U(cut(haft, bit), bit, poll)

def g_old_axe():   # the worn-out axe in the guest house's chest: the same shape, its bit chipped, the haft cracked and bound with wire
    haft = capsule(0.2, 0.88, 0.66, 0.24, 0.035)
    bit = poly([(0.6, 0.2), (0.86, 0.14), (0.9, 0.42), (0.68, 0.38)])
    bit = smooth_u(bit, ellipse(0.88, 0.28, 0.05, 0.16), 0.03)
    chips = U(ellipse(0.9, 0.22, 0.035, 0.03), ellipse(0.91, 0.35, 0.03, 0.035))
    poll = box(0.5, 0.16, 0.62, 0.32, 0.02)
    crack = capsule(0.33, 0.7, 0.42, 0.56, 0.008)
    wire = U(capsule(0.3, 0.66, 0.39, 0.72, 0.045), capsule(0.35, 0.59, 0.44, 0.65, 0.045))
    gaps = U(capsule(0.3, 0.66, 0.39, 0.72, 0.006), capsule(0.35, 0.59, 0.44, 0.65, 0.006))
    return U(cut(haft, bit, crack), cut(bit, chips), poll, cut(wire, gaps))

def g_miner_hat():   # a round leather cap with a short brim, an oil lamp on its front: the reflector, the flame's glass, a little chimney
    crown = cut(ellipse(0.46, 0.58, 0.32, 0.27), box(0, 0.62, 1, 1))
    band = box(0.14, 0.58, 0.78, 0.68, 0.03)
    brim = ellipse(0.5, 0.68, 0.38, 0.06)
    lamp = U(box(0.6, 0.36, 0.82, 0.62, 0.03), ellipse(0.71, 0.48, 0.13, 0.13))
    glass = ellipse(0.71, 0.48, 0.075, 0.075)
    chimney = box(0.66, 0.24, 0.76, 0.37, 0.015)
    seam = capsule(0.24, 0.42, 0.42, 0.33, 0.008)
    return U(cut(U(crown, band, brim), U(lamp, seam)), cut(lamp, glass), ellipse(0.71, 0.48, 0.035, 0.035), chimney)

def _cloak_body():
    # a cloak hanging open, wide at the hem, a slit down the front
    body = poly([(0.36, 0.2), (0.64, 0.2), (0.86, 0.88), (0.14, 0.88)])
    return cut(body, poly([(0.49, 0.42), (0.51, 0.42), (0.53, 0.88), (0.47, 0.88)]))

def g_fur_cloak():   # the fur cloak: a heavy cloak with a thick shaggy fur collar and a fur hem
    body = _cloak_body()
    collar = U(*[ellipse(0.3 + 0.08 * k, 0.24 + (0.03 if k % 2 else 0.0), 0.075, 0.07) for k in range(6)])
    hem = U(*[ellipse(0.18 + 0.093 * k, 0.88 + (0.02 if k % 2 else 0.0), 0.06, 0.045) for k in range(8)])
    tufts = U(capsule(0.3, 0.5, 0.26, 0.62, 0.008), capsule(0.7, 0.5, 0.74, 0.62, 0.008), capsule(0.36, 0.68, 0.32, 0.78, 0.008), capsule(0.64, 0.68, 0.68, 0.78, 0.008))
    return U(cut(body, tufts), collar, hem)

def g_wool_cloak():   # the wool cloak: plain cloth in long folds, a round clasp at the throat
    body = _cloak_body()
    folds = U(capsule(0.34, 0.4, 0.26, 0.84, 0.009), capsule(0.66, 0.4, 0.74, 0.84, 0.009), capsule(0.42, 0.5, 0.38, 0.86, 0.008), capsule(0.58, 0.5, 0.62, 0.86, 0.008))
    clasp = U(ring(0.5, 0.25, 0.06, 0.016), ellipse(0.5, 0.25, 0.025, 0.025))
    collar = poly([(0.32, 0.2), (0.68, 0.2), (0.6, 0.3), (0.4, 0.3)])
    return U(cut(U(body, collar), folds, ellipse(0.5, 0.25, 0.085, 0.085)), clasp)

def g_glowcap():   # three glowing caps on thin stems, the big one in front, a glow round its rim
    def cap(cx, cy, w):
        c = cut(ellipse(cx, cy, w, w * 0.62), box(0, cy + w * 0.12, 1, 1))
        return U(c, capsule(cx, cy + w * 0.1, cx + w * 0.08, cy + w * 1.25, w * 0.13))
    caps = U(cap(0.42, 0.42, 0.26), cap(0.72, 0.56, 0.16), cap(0.24, 0.66, 0.12))
    gills = U(capsule(0.2, 0.5, 0.64, 0.5, 0.008), capsule(0.6, 0.6, 0.84, 0.6, 0.007))
    return cut(caps, gills)

def g_gas_mask():   # a miner's gas mask seen from the front: a rounded leather face-piece, two round glass eyes in rims,
    # a snout running down to a fat round filter canister with grooves, straps going back at the sides
    face = smooth_u(ellipse(0.5, 0.42, 0.3, 0.28), ellipse(0.5, 0.6, 0.18, 0.16), 0.06)
    eyes = U(ellipse(0.37, 0.38, 0.09, 0.09), ellipse(0.63, 0.38, 0.09, 0.09))
    glass = U(ellipse(0.37, 0.38, 0.06, 0.06), ellipse(0.63, 0.38, 0.06, 0.06))
    can = ellipse(0.5, 0.76, 0.14, 0.12)
    grooves = U(capsule(0.4, 0.73, 0.6, 0.73, 0.009), capsule(0.4, 0.79, 0.6, 0.79, 0.009))
    straps = U(capsule(0.2, 0.36, 0.06, 0.3, 0.03), capsule(0.8, 0.36, 0.94, 0.3, 0.03), capsule(0.24, 0.52, 0.08, 0.58, 0.026), capsule(0.76, 0.52, 0.92, 0.58, 0.026))
    seam = capsule(0.5, 0.18, 0.5, 0.28, 0.008)
    return U(cut(face, U(eyes, seam)), cut(eyes, glass), cut(can, grooves), straps)

def g_fur_trousers():   # fur trousers from the front: a waistband with a drawstring, two legs flaring a little, fur cuffs
    legs = U(poly([(0.26, 0.2), (0.74, 0.2), (0.78, 0.84), (0.56, 0.84), (0.5, 0.42), (0.44, 0.84), (0.22, 0.84)]))
    band = box(0.25, 0.16, 0.75, 0.26, 0.02)
    cord = U(capsule(0.48, 0.25, 0.44, 0.34, 0.01), capsule(0.52, 0.25, 0.56, 0.34, 0.01))
    cuffs = U(*[ellipse(0.25 + 0.07 * k, 0.86 + (0.015 if k % 2 else 0.0), 0.045, 0.04) for k in range(4)],
              *[ellipse(0.59 + 0.07 * k, 0.86 + (0.015 if k % 2 else 0.0), 0.045, 0.04) for k in range(4)])
    tufts = U(capsule(0.33, 0.4, 0.3, 0.52, 0.008), capsule(0.67, 0.4, 0.7, 0.52, 0.008), capsule(0.36, 0.6, 0.33, 0.72, 0.008), capsule(0.64, 0.6, 0.67, 0.72, 0.008))
    return U(cut(legs, U(band, tufts)), cut(band, ellipse(0.5, 0.21, 0.02, 0.02)), cord, cuffs)

CH8 = {"item_sticks": g_sticks, "item_c8_firewood": g_firewood, "item_c8_log": g_log,
       "item_pickaxe_stone": g_pick_stone, "item_pickaxe_iron": g_pick_iron, "item_c8_felling_axe": g_felling_axe, "item_c8_old_axe": g_old_axe, "item_miner_hat": g_miner_hat, "item_fur_cloak": g_fur_cloak, "item_wool_cloak": g_wool_cloak, "item_c8_glowcap": g_glowcap, "item_gas_mask": g_gas_mask, "item_c8_fur_trousers": g_fur_trousers}

def run8(install=False):
    out = os.path.join(PREV, "ch8_icons"); os.makedirs(out, exist_ok=True)
    tiles = []
    for iid, g in CH8.items():
        tiles.append(save(item_icon(g()), os.path.join(out, iid + ".png")))
        if install: shutil.copyfile(os.path.join(out, iid + ".png"), os.path.join(RES, "Icons", iid + ".png"))
    cols = len(tiles)
    sheet = np.ones((N, cols * N, 4)) * np.array([0.3, 0.3, 0.32, 1.0])
    for k, t in enumerate(tiles):
        a = t[..., 3:]
        sheet[:, k * N:(k + 1) * N, :3] = sheet[:, k * N:(k + 1) * N, :3] * (1 - a) + t[..., :3] * a
    img = bpy.data.images.new("sheet", cols * N, N, alpha=True)
    img.pixels = sheet[::-1].ravel(); img.filepath_raw = os.path.join(PREV, "ch8_icons.png"); img.file_format = 'PNG'; img.save()
    print("CH8 ICONS DONE", len(tiles), "installed" if install else "preview only")

run8("--" in sys.argv and "install" in sys.argv[sys.argv.index("--") + 1:])
