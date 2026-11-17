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

CH8 = {"item_sticks": g_sticks, "item_c8_firewood": g_firewood, "item_c8_log": g_log}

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
