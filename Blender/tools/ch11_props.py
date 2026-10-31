# Chapter XI's props (2026-10-31), in the game's chunky style:
#   CP_Spyglass   Vaelor's spyglass on the shore: a brass three-draw telescope on a short wooden tripod, the eyepiece at
#                 about 1.25 m, looking along +Y (Unity +Z); the feet at the origin
# Built with ch9_weapons.py's helpers; preview Blender/previews/ch11_props.png; out to Art/Resources/CutsceneProps.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch11_props.py -- build render export
import bpy, math, os, sys

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
_src = open(ROOT + r"\Blender\tools\ch9_weapons.py").read()
_src = _src[:_src.index('if "--" in sys.argv')]
exec(_src.replace("ch9_weapons.png", "ch11_props.png").replace('"c9w_"', '"c11p_"').replace('"W9"', '"P11"'))
SAVE = ROOT + r"\Blender\Ch11_Props.blend"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\CutsceneProps"

def spyglass(at):
    M = dict(brass=mat("P11_Brass", (0.85, 0.62, 0.28), 0.3, 0.9), wood=mat("W_Leather", (0.3, 0.18, 0.1), 0.8),
             dark=mat("W_DarkLeather", (0.12, 0.1, 0.1), 0.8), glass=mat("P11_Glass", (0.55, 0.7, 0.85), 0.05, 0.2))
    c = collection("C_c11_spyglass"); ox = V(*at); r = root("CP_Spyglass", c, ox)
    m = Mesh("Spyglass")
    head = ox + V(0, 0, 1.12)
    for k in range(3):                                                                   # the tripod's legs
        a = math.radians(90 + k * 120)
        m.tube(M["wood"], [head, ox + V(math.cos(a) * 0.38, math.sin(a) * 0.38, 0)], [0.022, 0.018], n=6)
    m.ellipsoid(M["brass"], head + V(0, 0, 0.03), (0.045, 0.045, 0.04), seg=(8, 6))          # the swivel
    tilt = V(0, 1, 0.12).normalized()
    eye = head + V(0, 0, 0.1) - tilt * 0.3
    draws = ((0.0, 0.26, 0.026), (0.24, 0.5, 0.034), (0.48, 0.78, 0.043))                 # eyepiece to objective
    for a0, a1, rad in draws: m.tube(M["brass"], [eye + tilt * a0, eye + tilt * a1], [rad, rad], n=12)
    m.tube(M["dark"], [eye + tilt * 0.56, eye + tilt * 0.7], [0.047, 0.047], n=12)            # the leather grip
    m.tube(M["brass"], [eye + tilt * 0.76, eye + tilt * 0.82], [0.05, 0.05], n=12)           # the objective's ring
    m.tube(M["glass"], [eye + tilt * 0.815, eye + tilt * 0.822], [0.04, 0.04], n=12)
    m.build(r, ox, c); return r

NAMES = ("CP_Spyglass",)

def build11():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    spyglass((50, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build11()
    if "render" in args: render()
    if "export" in args: export()
