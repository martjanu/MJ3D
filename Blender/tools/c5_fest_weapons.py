# Chapter V, Ruler's Day's travelling swordsmith (2026-11-06): the three blades Corvo Lir brings north, held models in
# the game's chunky style (the Chapter VIII weapon tools' helpers; the grip is the origin, the weapon runs up +Z).
#   item_c5_fest_lir_longsword     a long folded blade with a wavy temper line, a crescent guard, a red-wrapped grip
#   item_c5_fest_corsair_sabre     a curved southern sabre under a brass basket hilt
#   item_c5_fest_tidecaller_staff  pale driftwood, a knot of rope, a sea-glass orb held in a coil of brass
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/c5_fest_weapons.py -- build render export
import sys
_args = sys.argv; sys.argv = [a for a in sys.argv if a != "--"] + []   # the Chapter VIII file reads its own args: give it none
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch8_weapons.py").read())
sys.argv = _args
SAVE = ROOT + r"\Blender\C5_Fest_Weapons.blend"

def fmats():
    M = mats()
    M.update(brass=mat("W_Brass", (0.78, 0.6, 0.28), 0.35, 0.85), red=mat("W_RedWrap", (0.55, 0.1, 0.08), 0.8),
             drift=mat("W_Driftwood", (0.66, 0.6, 0.5), 0.85), seaglass=mat("W_SeaGlass", (0.3, 0.8, 0.78), 0.1, 0.0, emit=(0.2, 0.6, 0.6)))
    return M

def longsword(at, M):
    c = collection("C_c5_longsword"); ox = V(*at); r = root("item_c5_fest_lir_longsword", c, ox)
    m = Mesh("Longsword")
    m.tube(M["red"], [ox + V(0, 0, -0.12), ox + V(0, 0, 0.12)], [0.024, 0.024], n=8)
    m.ellipsoid(M["brass"], ox + V(0, 0, -0.15), (0.035, 0.035, 0.04), seg=(10, 6))
    for s in (-1, 1): m.tube(M["brass"], [ox + V(0, 0, 0.14), ox + V(s * 0.1, 0, 0.17), ox + V(s * 0.15, 0, 0.22)], [0.022, 0.018, 0.01], n=6)   # the crescent guard
    m.box(M["steel"], ox + V(0, 0, 0.62), (0.06, 0.014, 0.92))
    m.cone(M["steel"], ox + V(0, 0, 1.08), ox + V(0, 0, 1.18), 0.042, 4)
    for k in range(7): m.box(M["iron"], ox + V((0.01 if k % 2 else -0.01), -0.008, 0.25 + k * 0.11), (0.014, 0.004, 0.11), rot=(0, 18 if k % 2 else -18, 0))   # the temper line
    m.build(r, ox, c); return r

def corsair(at, M):
    c = collection("C_c5_corsair"); ox = V(*at); r = root("item_c5_fest_corsair_sabre", c, ox)
    m = Mesh("Corsair")
    m.tube(M["dark"], [ox + V(0, 0, -0.09), ox + V(0, 0, 0.1)], [0.022, 0.022], n=8)
    m.ellipsoid(M["brass"], ox + V(0, 0, -0.11), (0.026, 0.026, 0.024), seg=(8, 5))
    for k in range(3): m.tube(M["brass"], [ox + V(0, 0, 0.12), ox + V(0, -0.05 - 0.01 * k, 0.02 + 0.03 * k), ox + V(0, 0, -0.1)], [0.008, 0.01, 0.008], n=5)   # the basket
    m.ellipsoid(M["brass"], ox + V(0, -0.015, 0.12), (0.06, 0.04, 0.025), seg=(10, 6))
    n = 9
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        a = ox + V(0.2 * t0 * t0, 0, 0.14 + t0 * 0.72); b = ox + V(0.2 * t1 * t1, 0, 0.14 + t1 * 0.72)
        mid = (a + b) / 2; d = b - a; ang = math.degrees(math.atan2(d.x, d.z))
        m.box(M["steel"], mid, (0.08 * (1 - 0.45 * t1) + 0.012, 0.015, d.length * 1.08), rot=(0, ang, 0))
    m.build(r, ox, c); return r

def tidecaller(at, M):
    c = collection("C_c5_tidecaller"); ox = V(*at); r = root("item_c5_fest_tidecaller_staff", c, ox)
    m = Mesh("Tidecaller")
    m.tube(M["drift"], [ox + V(0, 0, -0.25), ox + V(0.015, 0, 0.4), ox + V(-0.01, 0, 0.9), ox + V(0, 0, 1.3)], [0.03, 0.027, 0.028, 0.032], n=8)
    for z in (0.05, 0.12): m.tube(M["rope"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.05)], [0.036, 0.036], n=8)
    for k in range(10):   # the brass coil round the orb
        a0, a1 = k * 0.9, (k + 1) * 0.9
        m.tube(M["brass"], [ox + V(math.cos(a0) * 0.06, math.sin(a0) * 0.06, 1.3 + k * 0.022), ox + V(math.cos(a1) * 0.06, math.sin(a1) * 0.06, 1.3 + (k + 1) * 0.022)], [0.01, 0.01], n=5)
    m.ellipsoid(M["seaglass"], ox + V(0, 0, 1.42), (0.06, 0.06, 0.07), seg=(10, 6))
    m.build(r, ox, c); return r

NAMES = ("item_c5_fest_lir_longsword", "item_c5_fest_corsair_sabre", "item_c5_fest_tidecaller_staff")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = fmats()
    longsword((30, 0, 0), M); corsair((31, 0, 0), M); tidecaller((32, 0, 0), M)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args:
        render()
        os.replace(os.path.join(PREV, "ch8_weapons.png"), os.path.join(PREV, "c5_fest_weapons.png"))
    if "export" in args: export()
    print("WEAPONS DONE")
