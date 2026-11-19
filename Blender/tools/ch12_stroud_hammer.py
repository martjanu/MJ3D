# Chapter XII: Stroud's War-Hammer, held (2026-11-19; the Chapter VIII session found it showing as a plain grey stick in
# the hero's hands, no Resources/HeldWeapons model). "A head like an anvil on a steel haft": a black-steel anvil head
# (a flat striking face, a horn on the other side, the Crown's gold mark on both cheeks), langets down the haft, a steel
# haft with a two-handed dark leather grip between gold bands, a capped butt. In ch12_props.py's palette and helpers
# (each an empty named after the item, the grip at the origin, up +Z = Unity +Y, real size).
# Preview Blender/previews/ch12_stroud_hammer.png; out to Art/Resources/HeldWeapons/item_c12_stroud_hammer.fbx.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch12_stroud_hammer.py -- build render export
import bpy, math, os, sys

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
_src = open(ROOT + r"\Blender\tools\ch12_props.py").read()
_src = _src[:_src.rindex('if "--" in sys.argv')].replace('"ch12_props.png"', '"ch12_stroud_hammer.png"')
exec(_src)
SAVE = ROOT + r"\Blender\Ch12_StroudHammer.blend"

def stroud_hammer(at, M):
    c = collection("C_c12_stroud_hammer"); ox = V(*at); r = root("item_c12_stroud_hammer", c, ox)
    m = Mesh("StroudHammer")
    m.tube(M["iron"], [ox + V(0, 0, -0.42), ox + V(0, 0, 0.9)], [0.027, 0.025], n=8)            # the steel haft
    m.tube(M["dark"], [ox + V(0, 0, -0.38), ox + V(0, 0, 0.12)], [0.031, 0.031], n=8)           # the two-handed grip
    for z in (-0.33, -0.2, -0.07, 0.06): m.tube(M["leather"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.025)], [0.034, 0.034], n=8)
    for z in (-0.4, 0.13, 0.8): m.tube(M["gold"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.03)], [0.037, 0.037], n=8)   # gold bands
    m.tube(M["red"], [ox + V(0, 0, 0.17), ox + V(0, 0, 0.23)], [0.033, 0.033], n=8)             # the Crown's crimson cord
    m.tube(M["black"], [ox + V(0, 0, -0.47), ox + V(0, 0, -0.42)], [0.042, 0.036], n=8)         # the butt cap
    m.cone(M["black"], ox + V(0, 0, -0.47), ox + V(0, 0, -0.55), 0.03, 6)
    for s in (-1, 1): m.box(M["black"], ox + V(0, s * 0.028, 0.74), (0.03, 0.008, 0.26))      # langets down the haft
    # the anvil head: a waisted block, a broad top, a flat striking face, a horn
    m.box(M["black"], ox + V(0, 0, 0.87), (0.31, 0.19, 0.06))                                    # its foot
    m.box(M["black"], ox + V(0, 0, 0.95), (0.2, 0.14, 0.12))                                     # the waist
    m.box(M["black"], ox + V(0.01, 0, 1.045), (0.44, 0.19, 0.09))                                # the broad top
    m.box(M["silver"], ox + V(0.01, 0, 1.093), (0.39, 0.15, 0.008))                              # its worn face, bright
    m.box(M["black"], ox + V(0.25, 0, 0.99), (0.09, 0.21, 0.21))                                 # the striking face
    m.box(M["silver"], ox + V(0.297, 0, 0.99), (0.006, 0.19, 0.19))
    m.cone(M["black"], ox + V(-0.2, 0, 1.045), ox + V(-0.43, 0, 1.055), 0.065, 6)               # the horn
    for s in (-1, 1):                                                                            # the Crown's mark on both cheeks
        y = s * 0.097
        m.box(M["gold"], ox + V(0.01, y, 1.03), (0.1, 0.006, 0.025))
        for dx in (-0.035, 0.0, 0.035): m.box(M["gold"], ox + V(0.01 + dx, y, 1.056), (0.018, 0.006, 0.028))
    m.build(r, ox, c); return r

NAMES = ("item_c12_stroud_hammer",)

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args:
        old = bpy.data.objects.get(NAMES[0])
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
        stroud_hammer((150, 0, 0), mats12())
        bpy.ops.wm.save_as_mainfile(filepath=SAVE)
    if "render" in args: render()
    if "export" in args:
        OUT = os.path.join(ART, "HeldWeapons"); export()
