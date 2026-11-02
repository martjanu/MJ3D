# The world prologue's props (2026-11-02), in the game's chunky style (Docs/Ashvale/ashvale-prologue-plan.md):
#   PRP_HighChair_Plains     the four councillors' high chairs that stood round the empty throne: dark stone and oak,
#   PRP_HighChair_Mountains  a tall back with each part of the land's colour (cushion, a banner hung down the back, a
#   PRP_HighChair_Sands      crest on top): the plains green with a sheaf, the mountains grey with a peak, the sands
#   PRP_HighChair_Sea        ochre with a sun, the sea navy with a wave
#   PRP_WorkBench            the experiment workshop's heavy bench: oak on trestles, a vice, scorch marks, a cracked crystal in a clamp
#   PRP_BenchBurnt           a bench after a failure: charred, split, one leg gone, ash
#   PRP_ToolRack             a wall rack: tongs, hammers, chisels, a saw
#   PRP_Crucible             an iron bowl on a tripod over coals, violet light inside
#   PRP_CrystalBroken        a violet crystal cracked through, its shards on the floor, dim
#   PRP_ScorchMark           a black star of soot to lay on the floor (flat)
#   PRP_ShelfJars            a shelf of jars, flasks and a skull, notes pinned under them
#   PRP_ClothTable           a low stone table under a dark red cloth where the three artefacts are laid
#   PRP_Cobweb               a cobweb for a corner (the Throne Hall long ago, dusty)
#   PRP_DustSheet            a grey sheet thrown over something, sagging
# Built with ch9_weapons.py's helpers (each an empty named after the prop, its foot at the origin, up +Z, real size);
# preview Blender/previews/prologue_props.png; out to Art/Resources/Prologue.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/prologue_props.py -- build render export
import bpy, math, os, sys
from mathutils import Euler

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
_src = open(ROOT + r"\Blender\tools\ch9_weapons.py").read()
_src = _src[:_src.index('if "--" in sys.argv')]
exec(_src.replace("ch9_weapons.png", "prologue_props.png").replace('"c9w_"', '"prp_"').replace('"W9"', '"PRP"').replace('"I9"', '"IPR"'))
SAVE = ROOT + r"\Blender\Prologue_Props.blend"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Prologue"

def matsP():
    return dict(
        stone=mat("PR_DarkStone", (0.26, 0.24, 0.26), 0.85), oak=mat("PR_Oak", (0.36, 0.22, 0.12), 0.8), oakd=mat("PR_OakDark", (0.22, 0.13, 0.08), 0.85),
        iron=mat("W_Iron", (0.45, 0.46, 0.5), 0.45, 0.7), ironb=mat("PR_IronBlack", (0.12, 0.12, 0.13), 0.5, 0.8),
        silver=mat("P12_Silver", (0.78, 0.78, 0.82), 0.25, 0.95), gold=mat("W11_Gold", (1.0, 0.76, 0.3), 0.3, 0.95),
        green=mat("PR_Green", (0.22, 0.38, 0.18), 0.85), grey=mat("PR_Grey", (0.5, 0.52, 0.56), 0.85), ochre=mat("PR_Ochre", (0.78, 0.55, 0.24), 0.85),
        navy=mat("PR_Navy", (0.1, 0.16, 0.34), 0.85), char=mat("PR_Char", (0.07, 0.06, 0.06), 0.95), ash=mat("PR_Ash", (0.42, 0.4, 0.38), 0.95),
        soot=mat("PR_Soot", (0.03, 0.03, 0.03), 1.0), violet=mat("P12_Violet", (0.62, 0.38, 1.0), 0.1, 0.0, emit=(0.5, 0.25, 1.0)),
        vdim=mat("PR_VioletDim", (0.36, 0.22, 0.55), 0.2, 0.0, emit=(0.12, 0.06, 0.25)), coal=mat("PR_Coal", (0.9, 0.35, 0.1), 0.6, 0.0, emit=(0.9, 0.3, 0.05)),
        glass=mat("PR_Glass", (0.55, 0.7, 0.62), 0.1), paper=mat("PR_Paper", (0.85, 0.8, 0.66), 0.9), bone=mat("W9_Bone", (0.88, 0.84, 0.72), 0.7),
        red=mat("PR_ClothRed", (0.38, 0.06, 0.07), 0.9), web=mat("PR_Web", (0.85, 0.85, 0.85), 0.9), sheet=mat("PR_DustSheet", (0.62, 0.6, 0.56), 0.95))

def high_chair(name, at, M, col, crest):
    c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.box(M["stone"], ox + V(0, 0, 0.12), (1.2, 1.1, 0.24))                                       # a stone step
    m.box(M["oakd"], ox + V(0, 0, 0.5), (0.9, 0.8, 0.5))                                          # the seat block
    m.box(M[col], ox + V(0, -0.04, 0.8), (0.8, 0.66, 0.1))                                        # the cushion
    m.box(M["oakd"], ox + V(0, 0.36, 1.55), (0.9, 0.14, 2.1))                                     # the tall back
    m.box(M[col], ox + V(0, 0.28, 1.6), (0.56, 0.03, 1.5))                                         # a banner down the back
    m.box(M["gold"], ox + V(0, 0.27, 2.35), (0.6, 0.04, 0.05))                                     # its rod
    for s in (-1, 1):
        m.box(M["oakd"], ox + V(s * 0.45, -0.02, 1.0), (0.12, 0.8, 0.12))                          # the arms
        m.tube(M["oakd"], [ox + V(s * 0.45, 0.36, 0.24), ox + V(s * 0.45, 0.36, 2.7)], [0.07, 0.06], n=8)   # posts
        m.ellipsoid(M["silver"], ox + V(s * 0.45, 0.36, 2.74), (0.07, 0.07, 0.07), seg=(10, 6))
    top = ox + V(0, 0.36, 2.78)
    if crest == "sheaf":
        for k in range(5): m.tube(M["gold"], [top, top + V((k - 2) * 0.06, 0, 0.32)], [0.02, 0.012], n=5)
        m.tube(M["gold"], [top + V(-0.08, 0, 0.1), top + V(0.08, 0, 0.1)], [0.025, 0.025], n=6)
    elif crest == "peak":
        m.cone(M["silver"], top, top + V(0, 0, 0.4), 0.2, 4); m.cone(M["silver"], top + V(0.15, 0, 0), top + V(0.18, 0, 0.26), 0.12, 4)
    elif crest == "sun":
        m.ellipsoid(M["gold"], top + V(0, 0, 0.18), (0.14, 0.04, 0.14), seg=(12, 6))
        for k in range(8):
            a = 2 * math.pi * k / 8
            m.cone(M["gold"], top + V(0.14 * math.cos(a), 0, 0.18 + 0.14 * math.sin(a)), top + V(0.26 * math.cos(a), 0, 0.18 + 0.26 * math.sin(a)), 0.035, 4)
    elif crest == "wave":
        pts = [top + V(-0.2 + k * 0.05, 0, 0.12 + 0.1 * math.sin(k * 0.9)) for k in range(9)]
        m.tube(M["silver"], pts, [0.03] * 9, n=6)
        m.ellipsoid(M["silver"], top + V(0.2, 0, 0.26), (0.06, 0.03, 0.06), seg=(8, 5))
    m.build(r, ox, c); return r

def workbench(name, at, M, burnt):
    c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    wood = M["char"] if burnt else M["oak"]
    if not burnt:
        m.box(wood, ox + V(0, 0, 0.92), (2.4, 0.9, 0.12))                                        # the top
        for s in (-1, 1):                                                                       # trestles
            m.box(M["oakd"], ox + V(s * 0.95, 0, 0.45), (0.1, 0.8, 0.9), rot=(0, 0, 0))
            m.box(M["oakd"], ox + V(s * 0.95, 0, 0.12), (0.14, 0.9, 0.1))
        m.box(M["oakd"], ox + V(0, 0, 0.3), (1.9, 0.08, 0.1))
        m.box(M["iron"], ox + V(-1.05, -0.38, 1.04), (0.24, 0.16, 0.14))                        # a vice
        m.tube(M["iron"], [ox + V(-1.05, -0.5, 1.04), ox + V(-1.05, -0.62, 1.04)], [0.02, 0.02], n=6)
        for k, (x, y, s) in enumerate(((0.2, 0.1, 0.35), (-0.4, -0.15, 0.22), (0.7, -0.2, 0.28))):   # scorch marks
            m.ellipsoid(M["soot"], ox + V(x, y, 0.985), (s, s * 0.7, 0.006), seg=(10, 3))
        m.box(M["iron"], ox + V(0.6, 0.15, 1.05), (0.08, 0.3, 0.14))                            # a clamp holding a cracked crystal
        m.cone(M["vdim"], ox + V(0.6, 0.15, 1.1), ox + V(0.62, 0.15, 1.42), 0.08, 6)
        m.cone(M["vdim"], ox + V(0.66, 0.12, 1.1), ox + V(0.78, 0.1, 1.3), 0.05, 5)
        for k in range(3): m.box(M["paper"], ox + V(-0.3 + k * 0.18, 0.2, 0.99), (0.2, 0.28, 0.005), rot=(0, 0, k * 17 - 10))
    else:
        m.box(wood, ox + V(-0.3, 0, 0.62), (1.6, 0.9, 0.12), rot=(0, 20, 0))       # the top split, one end down
        m.box(wood, ox + V(1.0, 0.05, 0.22), (1.0, 0.8, 0.1), rot=(0, 25, 6))
        m.box(M["oakd"] if False else wood, ox + V(-0.95, 0, 0.42), (0.1, 0.8, 0.84))
        m.box(wood, ox + V(1.2, 0.5, 0.06), (0.6, 0.1, 0.1), rot=(0, 0, 40))      # the lost leg, lying
        for k in range(6): m.ellipsoid(M["ash"], ox + V(-0.8 + k * 0.4, -0.3 + (k % 2) * 0.5, 0.02), (0.3, 0.22, 0.03), seg=(8, 3))
        for k in range(4): m.cone(M["vdim"], ox + V(0.2 + k * 0.2, -0.6, 0.0), ox + V(0.25 + k * 0.2, -0.65, 0.12 + 0.04 * k), 0.04, 4)
        m.ellipsoid(M["soot"], ox + V(0, 0, 0.004), (1.4, 1.0, 0.004), seg=(12, 3))
    m.build(r, ox, c); return r

def tool_rack(at, M):
    name = "PRP_ToolRack"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.box(M["oakd"], ox + V(0, 0, 1.5), (1.6, 0.08, 0.1)); m.box(M["oakd"], ox + V(0, 0, 1.0), (1.6, 0.08, 0.1))
    for s in (-1, 1): m.box(M["oakd"], ox + V(s * 0.78, 0, 1.0), (0.08, 0.08, 1.4))
    for k in range(5):
        x = -0.6 + k * 0.3
        m.tube(M["iron"], [ox + V(x, -0.08, 1.48), ox + V(x, -0.08, 1.08)], [0.015, 0.015], n=5)
        if k % 2 == 0: m.box(M["iron"], ox + V(x, -0.08, 1.06), (0.12, 0.06, 0.06))           # hammer heads
        else: m.cone(M["iron"], ox + V(x, -0.08, 1.08), ox + V(x, -0.08, 0.96), 0.02, 4)     # chisels
    m.box(M["iron"], ox + V(0.1, -0.06, 0.82), (0.9, 0.01, 0.14))                               # a saw
    m.build(r, ox, c); return r

def crucible(at, M):
    name = "PRP_Crucible"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    for k in range(3):
        a = 2 * math.pi * k / 3
        m.tube(M["ironb"], [ox + V(0.35 * math.cos(a), 0.35 * math.sin(a), 0), ox + V(0.2 * math.cos(a), 0.2 * math.sin(a), 0.7)], [0.025, 0.02], n=5)
    for k in range(7): m.ellipsoid(M["coal"], ox + V(0.12 * math.cos(k), 0.12 * math.sin(k), 0.05), (0.08, 0.07, 0.05), seg=(6, 4))
    m.tube(M["ironb"], [ox + V(0, 0, 0.62), ox + V(0, 0, 0.9)], [0.18, 0.26], n=16, cap=False)
    m.ellipsoid(M["ironb"], ox + V(0, 0, 0.64), (0.18, 0.18, 0.06), seg=(12, 4))
    m.ellipsoid(M["violet"], ox + V(0, 0, 0.84), (0.22, 0.22, 0.03), seg=(12, 4))
    m.build(r, ox, c); return r

def crystal_broken(at, M):
    name = "PRP_CrystalBroken"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.cone(M["vdim"], ox + V(0, 0, 0), ox + V(0.05, 0, 0.8), 0.22, 6)
    m.cone(M["vdim"], ox + V(0.12, 0.05, 0.75), ox + V(0.35, 0.1, 1.05), 0.12, 5)              # the top, cracked off and leaning
    for k in range(8):
        a = k * 0.8
        m.cone(M["vdim"], ox + V(0.5 * math.cos(a), 0.5 * math.sin(a), 0), ox + V(0.55 * math.cos(a) + 0.05, 0.55 * math.sin(a), 0.08 + 0.03 * (k % 3)), 0.05, 4)
    m.build(r, ox, c); return r

def scorch(at, M):
    name = "PRP_ScorchMark"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.ellipsoid(M["soot"], ox + V(0, 0, 0.004), (0.9, 0.9, 0.004), seg=(16, 3))
    for k in range(9):
        a = 2 * math.pi * k / 9
        m.cone(M["soot"], ox + V(0.7 * math.cos(a), 0.7 * math.sin(a), 0.002), ox + V(1.5 * math.cos(a + 0.1), 1.5 * math.sin(a + 0.1), 0.002), 0.18, 3)
    m.build(r, ox, c); return r

def shelf(at, M):
    name = "PRP_ShelfJars"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    for z in (0.4, 1.0, 1.6): m.box(M["oakd"], ox + V(0, 0, z), (1.6, 0.4, 0.06))
    for s in (-1, 1): m.box(M["oakd"], ox + V(s * 0.78, 0, 0.95), (0.06, 0.4, 1.9))
    for k in range(5):
        x = -0.6 + k * 0.3
        m.tube(M["glass"], [ox + V(x, 0, 1.03), ox + V(x, 0, 1.25)], [0.08, 0.06], n=10)
        m.tube(M["oakd"], [ox + V(x, 0, 1.25), ox + V(x, 0, 1.3)], [0.05, 0.05], n=8)
    for k in range(3):
        m.ellipsoid(M["glass"], ox + V(-0.5 + k * 0.35, 0, 1.73), (0.09, 0.09, 0.1), seg=(10, 6))
        m.tube(M["glass"], [ox + V(-0.5 + k * 0.35, 0, 1.8), ox + V(-0.5 + k * 0.35, 0, 1.92)], [0.025, 0.02], n=6)
    m.ellipsoid(M["bone"], ox + V(0.55, 0, 1.75), (0.1, 0.12, 0.1), seg=(10, 6))                  # a skull
    for s in (-1, 1): m.ellipsoid(M["soot"], ox + V(0.55 + s * 0.04, -0.11, 1.76), (0.025, 0.01, 0.025), seg=(6, 3))
    for k in range(4): m.box(M["paper"], ox + V(-0.6 + k * 0.38, -0.21, 0.55), (0.2, 0.005, 0.26), rot=(0, 0, 0))
    m.build(r, ox, c); return r

def cloth_table(at, M):
    name = "PRP_ClothTable"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.box(M["stone"], ox + V(0, 0, 0.35), (1.8, 0.9, 0.7))
    m.box(M["red"], ox + V(0, 0, 0.71), (1.9, 1.0, 0.02))
    for s in (-1, 1): m.box(M["red"], ox + V(s * 0.95, 0, 0.5), (0.02, 1.0, 0.42))              # the cloth hanging over the ends
    m.box(M["gold"], ox + V(0, -0.5, 0.69), (1.9, 0.02, 0.04))                                   # a gold hem
    m.build(r, ox, c); return r

def cobweb(at, M):
    name = "PRP_Cobweb"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    hub = ox + V(0.35, 0, 0.35)
    for k in range(6):                                                                          # spokes out of the corner
        a = math.radians(k * 18)
        m.tube(M["web"], [ox, ox + V(0.8 * math.cos(a), 0, 0.8 * math.sin(a))], [0.004, 0.004], n=3, smooth=False)
    for ring in (0.25, 0.45, 0.65):
        pts = [ox + V(ring * math.cos(math.radians(k * 18)), 0, ring * math.sin(math.radians(k * 18))) for k in range(6)]
        m.tube(M["web"], pts, [0.003] * 6, n=3, smooth=False)
    m.build(r, ox, c); return r

def dust_sheet(at, M):
    name = "PRP_DustSheet"; c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    m.ellipsoid(M["sheet"], ox + V(0, 0, 0.55), (0.75, 0.6, 0.55), seg=(16, 8))                  # over a chair-sized something
    m.cone(M["sheet"], ox + V(0, 0, 0), ox + V(0, 0, 0.6), 0.9, 12)
    m.build(r, ox, c); return r

CHAIRS = (("PRP_HighChair_Plains", "green", "sheaf"), ("PRP_HighChair_Mountains", "grey", "peak"),
          ("PRP_HighChair_Sands", "ochre", "sun"), ("PRP_HighChair_Sea", "navy", "wave"))
NAMES = tuple(n for n, _, _ in CHAIRS) + ("PRP_WorkBench", "PRP_BenchBurnt", "PRP_ToolRack", "PRP_Crucible", "PRP_CrystalBroken",
         "PRP_ScorchMark", "PRP_ShelfJars", "PRP_ClothTable", "PRP_Cobweb", "PRP_DustSheet")

def buildP():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = matsP()
    for k, (n, col, crest) in enumerate(CHAIRS): high_chair(n, (200 + k * 4, 0, 0), M, col, crest)
    workbench("PRP_WorkBench", (220, 0, 0), M, False); workbench("PRP_BenchBurnt", (226, 0, 0), M, True)
    tool_rack((232, 0, 0), M); crucible((236, 0, 0), M); crystal_broken((240, 0, 0), M); scorch((244, 0, 0), M)
    shelf((250, 0, 0), M); cloth_table((256, 0, 0), M); cobweb((262, 0, 0), M); dust_sheet((266, 0, 0), M)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: buildP()
    if "render" in args: render()
    if "export" in args: export()
