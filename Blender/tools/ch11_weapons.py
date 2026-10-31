# Chapter XI, the Capital's tier (levels 95-100; 2026-10-31): held models in the game's chunky style, and their icons.
#   item_c11_capital_longsword   Capital Longsword: a long bright blade, a gold cross-guard, a white-wrapped grip, a gold
#                                disc pommel
#   item_c11_garrison_axe        Garrison War Axe: two hands; a pale-wood haft banded in gold, a broad steel bit and a
#                                back spike
#   item_c11_lightbinder_staff   Lightbinder's Staff (the mage warden's): white wood, gold rings, a gold hoop at the
#                                head holding a crystal of light
#   item_c11_gatewatch_needle    Gatewatch's Needle (the archer warden's): a slim stiletto, a gold guard, a white grip
# As ch9_weapons.py (whose render/export/icons this reuses): each is an empty named after the item, the grip at the
# origin, up +Z, real size; icons into Art/Resources/Icons/<item>.png.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch11_weapons.py -- build render export icons
import bpy, math, os, sys

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
_src = open(ROOT + r"\Blender\tools\ch9_weapons.py").read()
_src = _src[:_src.index('if "--" in sys.argv')]
exec(_src.replace("ch9_weapons.png", "ch11_weapons.png").replace('"c9w_"', '"c11w_"').replace('"W9"', '"W11"').replace('"I9"', '"I11"'))
SAVE = ROOT + r"\Blender\Ch11_Weapons.blend"

def mats11():
    return dict(
        steel=mat("W11_Steel", (0.78, 0.8, 0.85), 0.25, 0.9), gold=mat("W11_Gold", (1.0, 0.76, 0.3), 0.3, 0.95),
        white=mat("W11_White", (0.92, 0.9, 0.85), 0.6), wood=mat("W11_PaleWood", (0.78, 0.68, 0.52), 0.7),
        light=mat("W11_Light", (1.0, 0.95, 0.75), 0.1, 0.0, emit=(1.0, 0.88, 0.5)), leather=mat("W_Leather", (0.3, 0.18, 0.1), 0.8))

def hoop(m, M, c, r, t, n=14, axis="y"):
    pts = []
    for k in range(n + 1):
        a = 2 * math.pi * k / n
        pts.append(c + (V(math.cos(a) * r, 0, math.sin(a) * r) if axis == "y" else V(math.cos(a) * r, math.sin(a) * r, 0)))
    m.tube(M["gold"], pts, [t] * len(pts), n=6, cap=False)

def longsword(at, M):
    c = collection("C_c11_longsword"); ox = V(*at); r = root("item_c11_capital_longsword", c, ox)
    m = Mesh("Longsword")
    m.tube(M["white"], [ox + V(0, 0, -0.13), ox + V(0, 0, 0.13)], [0.024, 0.024], n=8)          # the white-wrapped grip
    for z in (-0.09, -0.03, 0.03, 0.09): m.tube(M["gold"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.012)], [0.027, 0.027], n=8)
    m.tube(M["gold"], [ox + V(0, -0.02, -0.17), ox + V(0, 0.02, -0.17)], [0.05, 0.05], n=14)     # the disc pommel
    m.box(M["gold"], ox + V(0, 0, 0.15), (0.3, 0.05, 0.04))                                     # the cross-guard
    for s in (-1, 1): m.ellipsoid(M["gold"], ox + V(s * 0.155, 0, 0.15), (0.03, 0.03, 0.03), seg=(8, 6))
    m.box(M["steel"], ox + V(0, 0, 0.66), (0.065, 0.014, 0.98))                                 # the long bright blade
    m.box(M["gold"], ox + V(0, -0.008, 0.3), (0.014, 0.004, 0.2))                               # a gold inlay down the fuller
    m.cone(M["steel"], ox + V(0, 0, 1.15), ox + V(0, 0, 1.26), 0.046, 4)                        # its point
    m.build(r, ox, c); return r

def war_axe(at, M):
    c = collection("C_c11_axe"); ox = V(*at); r = root("item_c11_garrison_axe", c, ox)
    m = Mesh("WarAxe")
    m.tube(M["wood"], [ox + V(0, 0, -0.3), ox + V(0, 0, 1.15)], [0.03, 0.028], n=8)              # the pale haft
    for z in (-0.2, -0.05, 0.6, 1.02): m.tube(M["gold"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.03)], [0.036, 0.036], n=8)
    m.tube(M["leather"], [ox + V(0, 0, -0.16), ox + V(0, 0, 0.0)], [0.034, 0.034], n=8)
    m.box(M["steel"], ox + V(0.06, 0, 0.98), (0.14, 0.05, 0.12))                                 # the socket and neck
    m.ellipsoid(M["steel"], ox + V(0.2, 0, 0.98), (0.11, 0.016, 0.21), seg=(14, 8))              # the broad bit
    m.box(M["gold"], ox + V(0.1, 0, 0.98), (0.02, 0.054, 0.1))                                   # a gold edge to the neck
    m.cone(M["steel"], ox + V(-0.03, 0, 0.98), ox + V(-0.17, 0, 0.96), 0.03, 4)                  # the back spike
    m.cone(M["steel"], ox + V(0, 0, 1.15), ox + V(0, 0, 1.25), 0.03, 4)                          # the top spike
    m.build(r, ox, c); return r

def lightstaff(at, M):
    c = collection("C_c11_lightstaff"); ox = V(*at); r = root("item_c11_lightbinder_staff", c, ox)
    m = Mesh("Lightstaff")
    m.tube(M["white"], [ox + V(0, 0, -0.3), ox + V(0, 0, 1.3)], [0.026, 0.022], n=8)             # the white shaft
    for z in (-0.25, 0.0, 0.5, 1.0, 1.26): m.tube(M["gold"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.025)], [0.032, 0.032], n=8)
    hoop(m, M, ox + V(0, 0, 1.44), 0.13, 0.016)                                                  # the gold hoop
    m.tube(M["gold"], [ox + V(0, 0, 1.28), ox + V(0, 0, 1.31)], [0.03, 0.03], n=8)
    m.ellipsoid(M["light"], ox + V(0, 0, 1.44), (0.06, 0.06, 0.085), seg=(8, 6))                 # the crystal of light
    for s in (-1, 1): m.tube(M["gold"], [ox + V(0, 0, 1.44 + s * 0.085), ox + V(0, 0, 1.44 + s * 0.12)], [0.008, 0.008], n=5)
    m.build(r, ox, c); return r

def needle(at, M):
    c = collection("C_c11_needle"); ox = V(*at); r = root("item_c11_gatewatch_needle", c, ox)
    m = Mesh("Needle")
    m.tube(M["white"], [ox + V(0, 0, -0.09), ox + V(0, 0, 0.07)], [0.021, 0.019], n=8)          # the white grip
    for z in (-0.05, 0.01): m.tube(M["gold"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.012)], [0.024, 0.024], n=8)
    m.ellipsoid(M["gold"], ox + V(0, 0, -0.11), (0.03, 0.03, 0.03), seg=(8, 6))                  # the pommel
    m.box(M["gold"], ox + V(0, 0, 0.085), (0.16, 0.03, 0.025))                                  # the guard
    m.tube(M["steel"], [ox + V(0, 0, 0.1), ox + V(0, 0, 0.42)], [0.018, 0.006], n=4)             # the slim square blade
    m.cone(M["steel"], ox + V(0, 0, 0.42), ox + V(0, 0, 0.47), 0.006, 4)
    m.build(r, ox, c); return r

NAMES = ("item_c11_capital_longsword", "item_c11_garrison_axe", "item_c11_lightbinder_staff", "item_c11_gatewatch_needle")

def build11():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = mats11()
    longsword((40, 0, 0), M); war_axe((41, 0, 0), M); lightstaff((42, 0, 0), M); needle((43, 0, 0), M)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build11()
    if "render" in args: render()
    if "export" in args: export()
    if "icons" in args: icons()
