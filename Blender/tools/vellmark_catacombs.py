# The Catacombs' own decor (Chapter V; the interiors audit, the user, 2026-11-09). The guild job's crypt under
# Vellmark was dressed with six Kenney MiniDungeon pieces (column, pot, rocks, stones, wood-support, barrel). These are
# its own, the same sizes so the dungeon's scatter (styleDecor, x1.5) keeps its look: a crypt pillar with a skull niche,
# a lidded burial urn, a heap of bones and skulls, fallen grave slabs, the gravediggers' timber shoring, an ossuary box.
# Uses vellmark_interiors.py (P, V, R, mats, collection, export_fbx; Unity coordinates). Out: Art/Chapter5/Interiors/VI_Cata*.
import math, os, random

CATA_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Chapter5\Interiors"   # (not OUT: other tools reuse that name)

def cata_pillar(p, X):
    """0.5 x 1.1: a squat crypt pillar, a skull in a niche, the top broken off"""
    p.box(X["stoneDark"], V(0, 0.06, 0), (0.5, 0.12, 0.5), bev=0.02)
    p.box(X["stone"], V(0, 0.55, 0), (0.38, 0.86, 0.38), bev=0.02)
    for y in (0.35, 0.75): p.box(X["stoneDark"], V(0, y, 0), (0.4, 0.03, 0.4))
    p.box(X["soot"], V(0, 0.55, 0.16), (0.2, 0.2, 0.08))                       # the niche
    p.ball(X["bone"], V(0, 0.55, 0.15), (0.075, 0.08, 0.07), sub=1)
    for sx in (-1, 1): p.ball(X["ink"], V(sx * 0.03, 0.57, 0.21), 0.017, sub=0)
    p.prism(X["stone"], [(-0.19, 0.0), (0.19, 0.0), (0.19, 0.06), (0.05, 0.13), (-0.12, 0.08), (-0.19, 0.1)], 0.38, Matrix_T(V(0, 0.98, 0)))

def cata_urn(p, X):
    """0.6 x 0.43 x 0.41: a stone burial urn with two lugs and a lid"""
    p.cyl(X["stoneDark"], V(0, 0, 0), 0.13, 0.06, n=10, r2=0.16)
    p.cyl(X["stonePale"], V(0, 0.06, 0), 0.18, 0.2, n=10, r2=0.15)
    p.cyl(X["stonePale"], V(0, 0.26, 0), 0.15, 0.08, n=10, r2=0.11)
    p.cyl(X["stoneDark"], V(0, 0.34, 0), 0.13, 0.05, n=10, r2=0.1)
    p.ball(X["stoneDark"], V(0, 0.4, 0), (0.04, 0.03, 0.04), sub=1)
    for sx in (-1, 1): p.torus(X["stoneDark"], V(sx * 0.22, 0.2, 0), 0.06, 0.02, n=8, k=4, rot=R(0, 90, 0))
    p.box(X["moss"] if "moss" in X else X["mould"], V(0.05, 0.12, 0.17), (0.12, 0.05, 0.01))

def cata_bones(p, X):
    """1 x 0.5 x 1: a heap of bones and skulls on rubble"""
    rng = random.Random(5)
    p.ball(X["dirt"], V(0, 0.08, 0), (0.48, 0.12, 0.45), sub=1)
    for k in range(14):
        a = rng.uniform(0, math.tau); r = rng.uniform(0.05, 0.38); y = 0.12 + rng.uniform(0, 0.18) * (1 - r / 0.4)
        c = V(math.cos(a) * r, y, math.sin(a) * r)
        d = V(math.cos(a + 1.3), rng.uniform(-0.2, 0.2), math.sin(a + 1.3)) * rng.uniform(0.12, 0.2)
        p.rod(X["bone"], c - d, c + d, 0.022, 5)
        for e in (c - d, c + d): p.ball(X["bone"], e, 0.03, sub=0)
    for (x, z, y) in ((-0.12, 0.05, 0.36), (0.18, -0.1, 0.28), (0.02, 0.22, 0.24)):
        p.ball(X["bone"], V(x, y, z), (0.08, 0.075, 0.09), sub=1)
        for sx in (-1, 1): p.ball(X["ink"], V(x + sx * 0.03, y + 0.01, z + 0.08), 0.018, sub=0)

def cata_rubble(p, X):
    """0.89 x 0.45 x 0.8: two fallen grave slabs and broken stone"""
    p.box(X["stonePale"], V(-0.12, 0.1, 0.05), (0.62, 0.08, 0.34), rot=R(25, 0, 8), bev=0.015)
    p.box(X["stone"], V(0.15, 0.2, -0.12), (0.5, 0.07, 0.3), rot=R(-40, 0, -24), bev=0.015)
    for k in range(3): p.box(X["ink"], V(-0.12 + (k - 1) * 0.12, 0.15, 0.05), (0.07, 0.005, 0.015), rot=R(25, 0, 8))
    rng = random.Random(9)
    for k in range(7):
        s = rng.uniform(0.07, 0.14)
        p.box(X[rng.choice(["stone", "stoneDark", "stonePale"])], V(rng.uniform(-0.4, 0.4), s / 2, rng.uniform(-0.35, 0.35)), (s * 1.3, s, s), rot=R(rng.uniform(0, 90)), bev=0.02)

def cata_shoring(p, X):
    """1.09 x 1 x 0.24: the gravediggers' timber shoring: two posts, a cap beam, braces, a candle stub on it"""
    for sx in (-1, 1):
        p.box(X["oakDark"], V(sx * 0.46, 0.5, 0), (0.12, 1.0, 0.14))
        p.rod(X["oakDark"], V(sx * 0.46, 0.66, 0.0), V(sx * 0.2, 0.9, 0.0), 0.035, 5)
    p.box(X["oak"], V(0, 0.95, 0), (1.09, 0.1, 0.2), bev=0.01)
    for sx in (-1, 1): p.box(X["iron"], V(sx * 0.46, 0.9, 0.075), (0.14, 0.04, 0.01))
    p.cyl(X["wax"], V(0.15, 1.0, 0.0), 0.025, 0.06, n=6)
    p.box(X["rope"], V(-0.46, 0.4, 0.07), (0.13, 0.05, 0.01))

def cata_ossuary(p, X):
    """0.52 x 0.48: a stone ossuary box, a skull carved on the lid's front"""
    p.box(X["stone"], V(0, 0.18, 0), (0.48, 0.36, 0.48), bev=0.02)
    p.box(X["stoneDark"], V(0, 0.39, 0), (0.52, 0.06, 0.52), bev=0.015)
    p.box(X["stonePale"], V(0, 0.45, 0), (0.4, 0.06, 0.4), bev=0.015)
    p.ball(X["bone"], V(0, 0.2, 0.245), (0.07, 0.08, 0.02), sub=1)
    for sx in (-1, 1): p.ball(X["ink"], V(sx * 0.025, 0.21, 0.262), 0.015, sub=0)
    p.box(X["mould"], V(-0.1, 0.05, 0.245), (0.2, 0.06, 0.01))

def Matrix_T(c):
    from mathutils import Matrix
    return Matrix.Translation(Vector(c))

CATA = [("VI_CataPillar", cata_pillar), ("VI_CataUrn", cata_urn), ("VI_CataBones", cata_bones),
        ("VI_CataRubble", cata_rubble), ("VI_CataShoring", cata_shoring), ("VI_CataOssuary", cata_ossuary)]

def build_cata():
    X = mats(); coll = collection("VI_Catacombs"); out = []
    for i, (name, fn) in enumerate(CATA):
        p = P(name); fn(p, X); ob = p.build(coll); ob.location = (i * -2.0, 10.0, 0); out.append(ob)
    return out

def export_cata(objs):
    for ob in objs:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(CATA_OUT, ob.name + ".fbx")); ob.location = keep
