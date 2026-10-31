# Chapter XI, the jungle's and the sewer's creatures (2026-10-31; design §3, §5, §12 — new models wherever nothing fit):
#   Crocodile      a long low armoured body, a long snout with teeth showing, splayed short legs, a heavy tail
#   GiantMosquito  a mosquito the size of a cat: a thin striped body, a long needle mouth, glassy wings (its "legs" for
#                  the walk cycle beat as it flies), long thin dangling legs
#   Leech          a fat ribbed slug the length of an arm, a round sucker mouth ringed with teeth, wet dark green
#   Constrictor    a heavy snake: a thick patterned body in coils, a broad flat head
#   Jaguar         a big cat: gold with black rosettes, low and long, a heavy head, a long tail
#   GiantBeetle    a beetle as big as a shield: a domed black-blue shell (fire hurts it most), six legs, horned mandibles
#   SewerCrawler   the sewer's blind crawler: pale grey, long-limbed, no eyes, a wide mouth; hunts by sound
# Conventions as ch10_animals.py (ch2_creatures.py helpers; Leg_L0/R0/L1/R1 the game's walk cycle). Run headless:
#   blender -b Blender/Homestead_Animals.blend --python tools/ch11_animals.py -- build render   (after approval: export)
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Creatures"
SAVE = ROOT + r"\Blender\Ch11_Animals.blend"

def legs4(r, c, ox, m, front_y, back_y, half_w, top_z, foot_z, rad, sprawl=0.0):
    for side, s in (("L", 1), ("R", -1)):
        for k, yy in enumerate((front_y, back_y)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * half_w, yy, top_z)
            leg.tube(m, [hip, ox + V(s * (half_w + sprawl), yy, (top_z + foot_z) / 2), ox + V(s * (half_w + sprawl * 1.2), yy - 0.05, foot_z)], [rad, rad * 0.85, rad * 0.7], n=7, smooth=False)
            leg.build(r, hip, c)

def crocodile(at):
    c = collection("C_Crocodile"); ox = V(*at); r = root("Crocodile", c, ox)
    hide = mat("Hide_Croc", (0.24, 0.31, 0.18), 0.8); belly = mat("Croc_Belly", (0.62, 0.58, 0.4), 0.85)
    teeth = mat("Croc_Teeth", (0.92, 0.9, 0.8), 0.4); eye = mat("Croc_Eye", (0.8, 0.7, 0.15), 0.2, emit=(0.3, 0.25, 0.05))
    b = Mesh("Body")
    b.ellipsoid(hide, ox + V(0, 0.0, 0.32), (0.42, 0.95, 0.24), seg=(12, 8), smooth=False)
    b.ellipsoid(belly, ox + V(0, 0.0, 0.18), (0.38, 0.85, 0.12), seg=(12, 6), smooth=False)
    b.ellipsoid(hide, ox + V(0, -1.05, 0.3), (0.26, 0.3, 0.17), seg=(10, 6), smooth=False)         # the head
    b.box(hide, ox + V(0, -1.55, 0.25), (0.3, 0.7, 0.14))                                           # the long snout
    for k in range(9):
        for s in (-1, 1): b.cone(teeth, ox + V(s * 0.14, -1.25 - k * 0.07, 0.2), ox + V(s * 0.15, -1.25 - k * 0.07, 0.13), 0.018, 3)
    for s in (-1, 1): b.ellipsoid(eye, ox + V(s * 0.13, -0.95, 0.47), (0.05, 0.05, 0.04), seg=(6, 4))
    for k in range(10): b.cone(hide, ox + V(0, -0.7 + k * 0.17, 0.52), ox + V(0, -0.7 + k * 0.17, 0.62), 0.05, 4)   # the back's ridges
    b.build(r, ox + V(0, 0, 0.3), c)
    legs4(r, c, ox, hide, -0.55, 0.55, 0.38, 0.28, 0.02, 0.09, sprawl=0.18)
    tail = Mesh("Tail"); base = ox + V(0, 0.9, 0.3)
    tail.tube(hide, [base, ox + V(0, 1.5, 0.25), ox + V(0, 2.1, 0.2), ox + V(0, 2.6, 0.15)], [0.22, 0.17, 0.11, 0.04], n=8, smooth=False)
    tail.build(r, base, c)
    return r

def mosquito(at):
    c = collection("C_GiantMosquito"); ox = V(*at); r = root("GiantMosquito", c, ox)
    body = mat("Mosq_Body", (0.25, 0.22, 0.18), 0.7); stripe = mat("Mosq_Stripe", (0.75, 0.72, 0.65), 0.7)
    wing = mat("Mosq_Wing", (0.75, 0.8, 0.85), 0.2); eye = mat("Mosq_Eye", (0.4, 0.05, 0.05), 0.3)
    b = Mesh("Body")
    for k in range(5): b.ellipsoid(body if k % 2 == 0 else stripe, ox + V(0, 0.15 + k * 0.12, 0.95 - k * 0.03), (0.08, 0.08, 0.08), seg=(8, 6), smooth=False)
    b.ellipsoid(body, ox + V(0, -0.1, 1.0), (0.12, 0.14, 0.12), seg=(8, 6), smooth=False)
    b.ellipsoid(body, ox + V(0, -0.28, 1.0), (0.08, 0.08, 0.08), seg=(8, 6), smooth=False)
    for s in (-1, 1): b.ellipsoid(eye, ox + V(s * 0.06, -0.32, 1.03), (0.04, 0.04, 0.04), seg=(6, 4))
    b.cone(body, ox + V(0, -0.34, 0.98), ox + V(0, -0.75, 0.82), 0.02, 4)                            # the needle
    for s in (-1, 1):
        for k in range(3): b.cone(body, ox + V(s * 0.06, -0.1 + k * 0.08, 0.92), ox + V(s * 0.35, -0.2 + k * 0.15, 0.25), 0.012, 3)
    b.build(r, ox + V(0, 0, 0.95), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, yy in enumerate((-0.12, 0.0)):
            w = Mesh("Leg_" + side + str(k)); rp = ox + V(s * 0.08, yy, 1.05)
            w.box(wing, rp + V(s * 0.32, 0.05, 0.05), (0.6, 0.16 if k else 0.22, 0.01))
            w.build(r, rp, c)
    return r

def leech(at):
    c = collection("C_Leech"); ox = V(*at); r = root("Leech", c, ox)
    skin = mat("Hide_Leech", (0.14, 0.2, 0.12), 0.25); ring = mat("Leech_Ring", (0.3, 0.32, 0.12), 0.3); mouth = mat("Leech_Mouth", (0.35, 0.08, 0.08), 0.4)
    b = Mesh("Body")
    for k in range(7): b.ellipsoid(skin if k % 2 == 0 else ring, ox + V(0, -0.45 + k * 0.15, 0.13), (0.15 - abs(k - 3) * 0.012, 0.1, 0.12 - abs(k - 3) * 0.01), seg=(10, 6), smooth=False)
    b.ellipsoid(mouth, ox + V(0, -0.56, 0.13), (0.09, 0.03, 0.09), seg=(10, 4))
    for k in range(8): a = k * math.pi / 4; b.cone(ring, ox + V(math.cos(a) * 0.08, -0.58, 0.13 + math.sin(a) * 0.08), ox + V(math.cos(a) * 0.05, -0.62, 0.13 + math.sin(a) * 0.05), 0.012, 3)
    b.build(r, ox + V(0, 0, 0.13), c)
    tail = Mesh("Tail"); base = ox + V(0, 0.5, 0.12)
    tail.tube(skin, [base, ox + V(0, 0.7, 0.1)], [0.1, 0.05], n=8, smooth=False); tail.build(r, base, c)
    return r

def constrictor(at):
    c = collection("C_Constrictor"); ox = V(*at); r = root("Constrictor", c, ox)
    hide = mat("Hide_Constrictor", (0.42, 0.36, 0.16), 0.6); patt = mat("Constrictor_Patt", (0.16, 0.12, 0.06), 0.6); eye = mat("Snake_Eye", (0.85, 0.65, 0.1), 0.2)
    b = Mesh("Body")
    pts = [ox + V(math.sin(k * 0.7) * 0.45, -0.9 + k * 0.22, 0.17) for k in range(10)]
    b.tube(hide, pts, [0.16] * 10, n=10, smooth=False)
    for k in range(1, 9, 2): b.ellipsoid(patt, pts[k] + V(0, 0, 0.12), (0.1, 0.12, 0.05), seg=(8, 4))
    b.ellipsoid(hide, ox + V(0, -1.12, 0.22), (0.17, 0.24, 0.11), seg=(10, 6), smooth=False)          # the broad flat head
    for s in (-1, 1): b.ellipsoid(eye, ox + V(s * 0.12, -1.2, 0.27), (0.03, 0.03, 0.03), seg=(6, 4))
    b.build(r, ox + V(0, 0, 0.17), c)
    tail = Mesh("Tail"); base = pts[-1]
    tail.tube(hide, [base, base + V(0.3, 0.4, 0), base + V(0.1, 0.9, 0)], [0.14, 0.08, 0.02], n=8, smooth=False); tail.build(r, base, c)
    return r

def jaguar(at):
    c = collection("C_Jaguar"); ox = V(*at); r = root("Jaguar", c, ox)
    fur = mat("Fur_Jaguar", (0.82, 0.62, 0.28), 0.9); spot = mat("Jaguar_Spot", (0.08, 0.06, 0.05), 0.9)
    pale = mat("Jaguar_Pale", (0.9, 0.85, 0.72), 0.9); eye = mat("Jaguar_Eye", (0.7, 0.85, 0.3), 0.2, emit=(0.2, 0.3, 0.05))
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.05, 0.62), (0.3, 0.72, 0.3), seg=(12, 8), smooth=False)
    b.ellipsoid(pale, ox + V(0, 0.05, 0.45), (0.25, 0.6, 0.14), seg=(12, 6), smooth=False)
    b.ellipsoid(fur, ox + V(0, -0.78, 0.78), (0.24, 0.26, 0.22), seg=(10, 7), smooth=False)          # the heavy head
    b.ellipsoid(pale, ox + V(0, -0.98, 0.72), (0.13, 0.1, 0.09), seg=(8, 5), smooth=False)
    for s in (-1, 1):
        b.ellipsoid(eye, ox + V(s * 0.1, -0.98, 0.85), (0.035, 0.02, 0.03), seg=(6, 4))
        b.cone(fur, ox + V(s * 0.15, -0.72, 0.97), ox + V(s * 0.17, -0.72, 1.07), 0.05, 4)
    rng = random.Random(11)
    for k in range(26):
        a = rng.uniform(-1.2, 1.2); y = rng.uniform(-0.55, 0.65)
        b.ellipsoid(spot, ox + V(math.sin(a) * 0.29, y, 0.62 + math.cos(a) * 0.29), (0.05, 0.05, 0.02), seg=(6, 3))
    b.build(r, ox + V(0, 0, 0.62), c)
    legs4(r, c, ox, fur, -0.5, 0.55, 0.2, 0.55, 0.02, 0.09)
    tail = Mesh("Tail"); base = ox + V(0, 0.75, 0.7)
    tail.tube(fur, [base, ox + V(0, 1.15, 0.55), ox + V(0, 1.45, 0.4), ox + V(0, 1.6, 0.45)], [0.07, 0.06, 0.05, 0.04], n=7, smooth=False)
    tail.build(r, base, c)
    return r

def beetle(at):
    c = collection("C_GiantBeetle"); ox = V(*at); r = root("GiantBeetle", c, ox)
    shell = mat("Shell_Beetle", (0.08, 0.1, 0.18), 0.2, metal=0.5); dark = mat("Beetle_Dark", (0.05, 0.05, 0.06), 0.5)
    b = Mesh("Body")
    b.ellipsoid(shell, ox + V(0, 0.1, 0.45), (0.5, 0.65, 0.32), seg=(12, 8), smooth=False)          # the domed shell
    b.box(dark, ox + V(0, 0.1, 0.62), (0.02, 1.1, 0.02))                                             # the seam
    b.ellipsoid(dark, ox + V(0, -0.6, 0.38), (0.3, 0.22, 0.2), seg=(10, 6), smooth=False)
    for s in (-1, 1): b.cone(shell, ox + V(s * 0.15, -0.75, 0.38), ox + V(s * 0.05, -1.05, 0.42), 0.06, 4)   # mandibles
    b.cone(shell, ox + V(0, -0.7, 0.5), ox + V(0, -0.95, 0.8), 0.06, 4)                               # the horn
    for s in (-1, 1): b.cone(dark, ox + V(s * 0.42, 0.1, 0.3), ox + V(s * 0.8, 0.12, 0.02), 0.035, 4)  # the middle legs (still)
    b.build(r, ox + V(0, 0, 0.4), c)
    legs4(r, c, ox, dark, -0.35, 0.45, 0.4, 0.32, 0.02, 0.05, sprawl=0.32)
    return r

def crawler(at):
    c = collection("C_SewerCrawler"); ox = V(*at); r = root("SewerCrawler", c, ox)
    skin = mat("Hide_Crawler", (0.74, 0.72, 0.68), 0.6); mouth = mat("Crawler_Mouth", (0.3, 0.06, 0.08), 0.4); teeth = mat("Crawler_Teeth", (0.9, 0.88, 0.8), 0.4)
    b = Mesh("Body")
    b.ellipsoid(skin, ox + V(0, 0.1, 0.55), (0.26, 0.6, 0.2), seg=(12, 8), smooth=False)
    b.ellipsoid(skin, ox + V(0, -0.6, 0.62), (0.22, 0.24, 0.18), seg=(10, 7), smooth=False)          # an eyeless head
    b.ellipsoid(mouth, ox + V(0, -0.8, 0.55), (0.15, 0.06, 0.06), seg=(10, 5))
    for k in range(8): b.cone(teeth, ox + V(-0.12 + k * 0.035, -0.84, 0.6), ox + V(-0.12 + k * 0.035, -0.85, 0.54), 0.012, 3)
    for k in range(6): b.ellipsoid(skin, ox + V(0, -0.3 + k * 0.15, 0.73), (0.05, 0.06, 0.03), seg=(6, 4))   # the spine's knobs
    b.build(r, ox + V(0, 0, 0.55), c)
    legs4(r, c, ox, skin, -0.4, 0.45, 0.24, 0.5, 0.02, 0.06, sprawl=0.4)                              # long thin limbs
    return r

NAMES = ("Crocodile", "GiantMosquito", "Leech", "Constrictor", "Jaguar", "GiantBeetle", "SewerCrawler")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    crocodile((0, 0, 0)); mosquito((4, 0, 0)); leech((8, 0, 0)); constrictor((12, 0, 0)); jaguar((16, 0, 0)); beetle((20, 0, 0)); crawler((24, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

exec(open(ROOT + r"\Blender\tools\ch8_animals.py").read().split("# ============================================================== build, render, export")[1]
     .split("def export():")[0].replace('NAMES = ("Ram", "MountainCat", "Yeti")', "").replace("def build():", "def _unused_build():")
     .replace('"ch8_animals.png"', '"ch11_animals.png"').replace('"c8a_"', '"c11a_"'))

def export():
    for name in NAMES:
        r = bpy.data.objects[name]
        keepl = r.location.copy(); r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keepl

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args: render()
    if "export" in args: export()
