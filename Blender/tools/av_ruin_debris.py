# Ashvale damaged (Chapter IX; the interiors audit, the user, 2026-11-09): the town is "damaged, not burned". Its
# interiors keep Ashvale's own furniture (av_interiors_own.py) and get a few pieces of wreckage on the floors.
# AV_RuinRubble    a heap of plaster chunks and stones with a snapped beam across it (1.4 x 1.0)
# AV_RuinPlanks    broken floor and shelf planks in a tumble (1.3 x 0.9)
# AV_RuinScorch    a flat scorch mark with ash and a few cinders (1.6 x 1.2, 2 cm thick: lies on the floor)
# Uses vellmark_interiors.py's P (Unity coordinates) and av_interiors_own.py's palette. Out: Art/Props/Ashvale/Interiors/Own.
import math, os, random

RUIN_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Ashvale\Interiors\Own"

def ruin_rubble(p, X):
    rng = random.Random(12)
    for k in range(16):
        s = rng.uniform(0.1, 0.24)
        x, z = rng.uniform(-0.55, 0.55), rng.uniform(-0.38, 0.38)
        y = s * 0.45 + max(0.0, 0.18 - (abs(x) + abs(z)) * 0.2)
        p.box(X[rng.choice(["cream", "cream", "linen", "pineDark"])], V(x, y, z), (s * 1.3, s * 0.7, s), rot=R(rng.uniform(0, 90), rng.uniform(-20, 20), rng.uniform(-20, 20)), bev=0.01)
    p.box(X["oakDark"], V(0.1, 0.22, 0.0), (1.4, 0.14, 0.16), rot=R(20, 0, 9), bev=0.01)          # the snapped beam
    p.box(X["oakDark"], V(0.78, 0.12, 0.22), (0.3, 0.14, 0.16), rot=R(-35, 0, -14), bev=0.01)
    p.ball(X["cream"], V(-0.1, 0.03, 0.05), (0.6, 0.06, 0.42), sub=1)                              # the dust under it

def ruin_planks(p, X):
    rng = random.Random(21)
    for k in range(7):
        L = rng.uniform(0.6, 1.2)
        p.box(X[rng.choice(["pine", "pineDark", "oak"])], V(rng.uniform(-0.3, 0.3), 0.03 + k * 0.035, rng.uniform(-0.25, 0.25)),
              (L, 0.035, 0.14), rot=R(rng.uniform(-60, 60), 0, rng.uniform(-8, 8)), bev=0.005)
    for k in range(3):
        p.prism(X["pine"], [(0, 0), (0.12, 0.0), (0.06, 0.1)], 0.03, Matrix_T(V(rng.uniform(-0.4, 0.4), 0.02, rng.uniform(-0.3, 0.3))))   # splinters

def ruin_scorch(p, X):
    rng = random.Random(33)
    pts = []
    for k in range(14):
        a = 2 * math.pi * k / 14; r = rng.uniform(0.5, 0.8)
        pts.append((math.cos(a) * r, math.sin(a) * r * 0.75))
    from mathutils import Matrix
    p.prism(X["soot"], pts, 0.006, Matrix.Translation(Vector((0, 0.004, 0))) @ R(0, 90, 0))
    inner = [(x * 0.55, y * 0.55) for x, y in pts]
    p.prism(X["ash"], inner, 0.006, Matrix.Translation(Vector((0, 0.009, 0))) @ R(0, 90, 0))
    for k in range(6):
        p.box(X[rng.choice(["ember", "soot", "oakDark"])], V(rng.uniform(-0.35, 0.35), 0.02, rng.uniform(-0.25, 0.25)), (0.06, 0.03, 0.04), rot=R(rng.uniform(0, 90)))

def Matrix_T(c):
    from mathutils import Matrix
    return Matrix.Translation(Vector(c))

RUIN = [("AV_RuinRubble", ruin_rubble), ("AV_RuinPlanks", ruin_planks), ("AV_RuinScorch", ruin_scorch)]

def build_ruin():
    X = avmats()
    for k, col in (("soot", (0.08, 0.07, 0.07)), ("ash", (0.42, 0.4, 0.38)), ("ember", (0.85, 0.3, 0.08))):
        X[k] = avmat(k[0].upper() + k[1:], col)
    coll = collection("AVR_Pieces"); out = []
    for i, (n, fn) in enumerate(RUIN):
        p = P(n); fn(p, X); ob = p.build(coll); ob.location = (i * -3.0, 30.0, 0); out.append(ob)
    return out

def export_ruin(objs):
    for ob in objs:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(RUIN_OUT, ob.name + ".fbx")); ob.location = keep
