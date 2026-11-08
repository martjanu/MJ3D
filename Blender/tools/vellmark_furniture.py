# Vellmark's interior pieces (Chapter V; 2026-11-04). Needs vellmark_interiors.py run first in the same namespace
# (P, V, R, arch, candle, mats). Unity coordinates: x right, y up, front toward +z; origin on the floor at the
# piece's middle; a wall piece's back is its -z face. Exported to Art/Chapter5/Interiors/<name>.fbx.
# Run:  exec(open(vellmark_interiors.py).read(), g); exec(open(vellmark_furniture.py).read(), g); g["build_pieces"]()
import random

# ------------------------------------------------------------------ small helpers

def legs4(p, m, w, d, h, r=0.04, inset=0.06, n=6):
    for sx in (-1, 1):
        for sz in (-1, 1): p.rod(m, V(sx * (w / 2 - inset), 0, sz * (d / 2 - inset)), V(sx * (w / 2 - inset), h, sz * (d / 2 - inset)), r, n)

def planks_top(p, m, c, w, d, t=0.06, n=4, along_x=True, alt=None):
    for i in range(n):
        mm = alt if (alt is not None and i % 2) else m
        if along_x: p.box(mm, c + V(0, 0, -d / 2 + (i + 0.5) * d / n), (w, t, d / n - 0.01), bev=0.01)
        else: p.box(mm, c + V(-w / 2 + (i + 0.5) * w / n, 0, 0), (w / n - 0.01, t, d), bev=0.01)

def mug(p, X, c, m="pine"):
    p.cyl(X[m], c, 0.045, 0.11, n=8); p.cyl(X["iron"], c + V(0, 0.02, 0), 0.048, 0.015, n=8)
    p.box(X[m], c + V(0.06, 0.055, 0), (0.025, 0.07, 0.015))

def plate(p, X, c, food=None):
    p.cyl(X["pine"], c, 0.12, 0.015, n=10)
    if food == "bread": p.ball(X["bread"], c + V(0, 0.04, 0), (0.08, 0.04, 0.05))
    if food == "fish": p.ball(X["fishSmoked"], c + V(0, 0.03, 0), (0.1, 0.025, 0.035))
    if food == "meat": p.ball(X["meat"], c + V(0, 0.04, 0), (0.07, 0.045, 0.06))

def bottle(p, X, c, m="glassGreen", h=0.26):
    p.cyl(X[m], c, 0.04, h * 0.65, n=8); p.cyl(X[m], c + V(0, h * 0.65, 0), 0.04, h * 0.12, n=8, r2=0.015)
    p.cyl(X[m], c + V(0, h * 0.77, 0), 0.015, h * 0.2, n=6); p.cyl(X["oak"], c + V(0, h * 0.97, 0), 0.016, 0.03, n=6)

def books(p, X, c, width, h=0.26, depth=0.2, seed=0, lean=True):
    rng = random.Random(seed); x = -width / 2
    cols = ["red", "blue", "green", "leather", "oakDark", "purple", "cream", "teal"]
    while x < width / 2 - 0.04:
        t = rng.uniform(0.035, 0.07); hh = h * rng.uniform(0.75, 1.0)
        p.box(X[rng.choice(cols)], c + V(x + t / 2, hh / 2, 0), (t - 0.004, hh, depth * rng.uniform(0.8, 1.0)))
        x += t
        if lean and rng.random() < 0.08 and x < width / 2 - 0.2:
            p.box(X[rng.choice(cols)], c + V(x + 0.09, 0.1, 0), (0.05, h * 0.8, depth * 0.9), rot=R(0, 0, -35)); x += 0.2

def paper(p, X, c, w=0.2, d=0.28, yaw=0.0, m="paper"):
    p.box(X[m], c + V(0, 0.003, 0), (w, 0.006, d), rot=R(yaw))

def notes(p, X, c, w, h, n, seed, faces=1):
    """notes pinned on a board's face (the face toward +z at c)"""
    rng = random.Random(seed)
    for _ in range(n):
        x = rng.uniform(-w / 2 + 0.15, w / 2 - 0.15); y = rng.uniform(-h / 2 + 0.15, h / 2 - 0.15)
        nw, nh = rng.uniform(0.18, 0.3), rng.uniform(0.22, 0.36)
        q = c + V(x, y, 0.01 * faces)
        p.box(X[rng.choice(["paper", "paper", "cream", "linen"])], q, (nw, nh, 0.008), rot=R(0, 0, rng.uniform(-8, 8)))
        for k in range(3): p.box(X["ink"], q + V(0, nh * 0.25 - k * 0.07, 0.006), (nw * 0.7, 0.015, 0.004))
        p.ball(X[rng.choice(["red", "iron", "brass"])], q + V(0, nh / 2 - 0.03, 0.01), 0.012, sub=0)

def flame_fire(p, X, c, s=1.0):
    for (x, z, h) in ((0, 0, 0.42), (0.12, 0.05, 0.3), (-0.11, -0.04, 0.32), (0.03, -0.1, 0.26)):
        p.cyl(X["flame"], c + V(x * s, 0, z * s), 0.09 * s, h * s, n=5, r2=0.0)
    for (x, z) in ((-0.2, 0.05), (0.18, -0.06), (0.0, 0.14)):
        p.rod(X["oakBlack"], c + V(x * s - 0.15 * s, 0.04 * s, z * s), c + V(x * s + 0.15 * s, 0.06 * s, z * s - 0.05 * s), 0.05 * s, 6)
    p.ball(X["ember"], c + V(0, 0.03 * s, 0), (0.24 * s, 0.05 * s, 0.18 * s), sub=1)

# ------------------------------------------------------------------ the Vellmark base set

def chair(p, X):
    o = X["oakDark"]
    legs4(p, o, 0.46, 0.44, 0.45, 0.025, 0.04, 6)
    p.box(o, V(0, 0.47, 0), (0.48, 0.05, 0.46), bev=0.01)
    for sx in (-1, 1): p.box(o, V(sx * 0.2, 0.75, -0.2), (0.05, 0.6, 0.05))
    p.box(o, V(0, 1.03, -0.2), (0.5, 0.06, 0.06))
    arch(p, X["oak"], V(0, 0.58, -0.2), 0.3, 0.42, 0.03)                  # the pointed back panel
    for sx in (-1, 1): p.ball(X["iron"], V(sx * 0.2, 1.07, -0.2), 0.03, sub=0)

def table(p, X):
    o = X["oakDark"]
    planks_top(p, X["oak"], V(0, 0.75, 0), 2.0, 0.9, 0.06, 4, alt=o)
    for sx in (-1, 1):
        p.box(o, V(sx * 0.75, 0.38, 0), (0.09, 0.7, 0.12))
        p.box(o, V(sx * 0.75, 0.05, 0), (0.12, 0.1, 0.76), bev=0.02)
        p.box(o, V(sx * 0.75, 0.68, 0), (0.1, 0.08, 0.7))
        p.box(X["iron"], V(sx * 0.75, 0.3, 0.062), (0.11, 0.06, 0.01))
    p.box(o, V(0, 0.3, 0), (1.5, 0.08, 0.08))

def table_round(p, X):
    o = X["oakDark"]
    p.cyl(X["oak"], V(0, 0.72, 0), 0.55, 0.06, n=12)
    p.cyl(o, V(0, 0.71, 0), 0.5, 0.02, n=12)
    p.cyl(o, V(0, 0.1, 0), 0.09, 0.62, n=8)
    for k in range(4):
        a = math.radians(45 + k * 90)
        p.box(o, V(math.cos(a) * 0.22, 0.05, math.sin(a) * 0.22), (0.44, 0.08, 0.08), rot=R(-math.degrees(a)), bev=0.015)

def bench(p, X):
    o = X["oakDark"]
    planks_top(p, X["oak"], V(0, 0.43, 0), 1.8, 0.34, 0.05, 2)
    for sx in (-1, 1):
        p.box(o, V(sx * 0.7, 0.21, 0), (0.07, 0.42, 0.3))
        p.box(o, V(sx * 0.7, 0.03, 0), (0.1, 0.06, 0.36), bev=0.01)
    p.box(o, V(0, 0.18, 0), (1.4, 0.06, 0.05))

def stool(p, X):
    p.cyl(X["oak"], V(0, 0.44, 0), 0.18, 0.05, n=10)
    for k in range(3):
        a = math.radians(90 + k * 120)
        p.rod(X["oakDark"], V(math.cos(a) * 0.16, 0, math.sin(a) * 0.16), V(math.cos(a) * 0.1, 0.44, math.sin(a) * 0.1), 0.022, 5)
    p.torus(X["oakDark"], V(0, 0.18, 0), 0.13, 0.012, n=9, k=4)

def candelabrum(p, X):
    i = X["iron"]
    for k in range(3):
        a = math.radians(90 + k * 120)
        p.rod(i, V(0, 0.12, 0), V(math.cos(a) * 0.24, 0.0, math.sin(a) * 0.24), 0.02, 5)
    p.rod(i, V(0, 0.1, 0), V(0, 1.45, 0), 0.025, 6)
    p.rod(i, V(-0.24, 1.42, 0), V(0.24, 1.42, 0), 0.018, 5)
    for x in (-0.24, 0.0, 0.24):
        h = 1.45 if x else 1.5
        p.cyl(i, V(x, h, 0), 0.05, 0.025, n=8); candle(p, X, V(x, h + 0.025, 0), 0.18)

def chandelier(p, X, R_=0.6, n=8, metal="iron"):
    i = X[metal]
    p.torus(i, V(0, 0, 0), R_, 0.025, n=16, k=5)
    for k in range(n):
        a = 2 * math.pi * k / n; c = V(math.cos(a) * R_, 0.02, math.sin(a) * R_)
        p.cyl(i, c, 0.045, 0.02, n=6); candle(p, X, c + V(0, 0.02, 0), 0.14)
    for k in range(3):
        a = 2 * math.pi * k / 3
        p.rod(i, V(math.cos(a) * R_, 0.02, math.sin(a) * R_), V(0, 0.9, 0), 0.01, 4)
    p.rod(i, V(0, 0.9, 0), V(0, 1.6, 0), 0.015, 4)

def shelf(p, X):
    o = X["oakDark"]; w, d, h = 1.4, 0.4, 2.2
    for sx in (-1, 1): p.box(o, V(sx * (w / 2 - 0.03), h / 2, 0), (0.06, h, d))
    p.box(o, V(0, h / 2, -d / 2 + 0.015), (w, h, 0.03))
    for k in range(5): p.box(o, V(0, 0.08 + k * 0.48, 0), (w - 0.06, 0.04, d - 0.02))
    arch(p, o, V(0, h - 0.02, -0.05), w * 0.7, 0.32, 0.06)                 # the crest
    for k in range(4): books(p, X, V(0, 0.1 + k * 0.48, 0.02), w - 0.16, 0.3, 0.26, seed=k + 3)

def rug(p, X, w=3.0, d=2.0, field="red", border="gold", inner="blue"):
    p.box(X[border], V(0, 0.008, 0), (w, 0.016, d))
    p.box(X[field], V(0, 0.012, 0), (w - 0.3, 0.016, d - 0.3))
    p.box(X[inner], V(0, 0.016, 0), (w * 0.35, 0.016, d * 0.35))
    for sx in (-1, 1):
        p.box(X[border], V(sx * w * 0.3, 0.016, 0), (0.12, 0.016, d * 0.5))
        for k in range(9): p.box(X["cream"], V(sx * (w / 2 + 0.04), 0.004, -d / 2 + 0.1 + k * (d - 0.2) / 8), (0.08, 0.008, 0.03))

def barrel(p, X, h=0.9, r=0.3, m="oak"):
    p.cyl(X[m], V(0, 0, 0), r * 0.88, h * 0.5, n=12, r2=r)
    p.cyl(X[m], V(0, h * 0.5, 0), r, h * 0.5, n=12, r2=r * 0.88)
    for y in (0.1, h * 0.35, h * 0.65, h - 0.1): p.torus(X["iron"], V(0, y, 0), r * (0.9 if y < 0.2 or y > h - 0.2 else 0.99), 0.018, n=14, k=4)
    p.cyl(X["oakDark"], V(0, h - 0.02, 0), r * 0.82, 0.03, n=12)

def crate(p, X, s=0.8, m="pine"):
    p.box(X[m], V(0, s / 2, 0), (s - 0.04, s - 0.04, s - 0.04))
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["oakDark"], V(sx * (s / 2 - 0.04), s / 2, sz * (s / 2 - 0.04)), (0.08, s, 0.08))
    for y in (0.04, s - 0.04):
        p.box(X["oakDark"], V(0, y, s / 2 - 0.04), (s, 0.08, 0.08)); p.box(X["oakDark"], V(0, y, -s / 2 + 0.04), (s, 0.08, 0.08))
        p.box(X["oakDark"], V(s / 2 - 0.04, y, 0), (0.08, 0.08, s)); p.box(X["oakDark"], V(-s / 2 + 0.04, y, 0), (0.08, 0.08, s))
    p.rod(X["oakDark"], V(-s / 2 + 0.06, 0.06, s / 2 + 0.005), V(s / 2 - 0.06, s - 0.06, s / 2 + 0.005), 0.025, 4)
    for sx in (-1, 1): p.box(X["iron"], V(sx * (s / 2 - 0.04), s - 0.08, s / 2 + 0.01), (0.12, 0.12, 0.01))

def sconce_lamp(p, X):
    """a wall lantern for any room: iron bracket, glass box, a candle"""
    i = X["iron"]
    p.box(i, V(0, 2.2, -0.08), (0.12, 0.3, 0.03))
    p.rod(i, V(0, 2.3, -0.07), V(0, 2.3, 0.18), 0.015, 4)
    p.box(X["lantern"], V(0, 2.12, 0.18), (0.14, 0.2, 0.14))
    for sx in (-1, 1):
        for sz in (-1, 1): p.rod(i, V(sx * 0.075, 2.0, 0.18 + sz * 0.075), V(sx * 0.075, 2.24, 0.18 + sz * 0.075), 0.008, 4)
    p.cyl(i, V(0, 2.24, 0.18), 0.1, 0.06, n=4, r2=0.02)

# ------------------------------------------------------------------ the Drowned Gull (harbour inn)

def gull_barrel_table(p, X):
    barrel(p, X, 0.82, 0.3, "driftwood")
    p.cyl(X["plankWorn"], V(0, 0.82, 0), 0.5, 0.05, n=8)
    mug(p, X, V(0.16, 0.87, 0.1)); mug(p, X, V(-0.2, 0.87, -0.05), "oak")
    p.ball(X["fishSmoked"], V(0.0, 0.89, -0.2), (0.12, 0.025, 0.04))

def gull_bar(p, X):
    """a rough counter: thick tarred planks on three barrels, a rope rail, mugs and a jug"""
    for x in (-1.3, 0.0, 1.3):
        q = P("_tmp"); barrel(q, X, 0.95, 0.32, "driftwood")
        # merge the temp barrel at x
        q.bm.transform(MB @ Matrix.Translation((x, 0, 0)) @ MB.inverted()); p_merge(p, q)
    planks_top(p, X["oakBlack"], V(0, 1.0, 0), 3.4, 0.7, 0.08, 3, alt=X["plankWorn"])
    p.rod(X["rope"], V(-1.7, 0.98, 0.37), V(1.7, 0.98, 0.37), 0.025, 6)
    for x in (-1.0, 0.3, 1.1): mug(p, X, V(x, 1.04, 0.1))
    p.cyl(X["slate"], V(-0.4, 1.04, -0.1), 0.09, 0.22, n=8, r2=0.06)   # a jug

def p_merge(p, q):
    """copy a finished helper P into p (its mesh is already in Blender space)"""
    lut = {}
    for m in q.mats: p.mi(m)
    remap = [p.mats.index(m) for m in q.mats]
    for v in q.bm.verts: lut[v] = p.bm.verts.new(v.co)
    for f in q.bm.faces:
        try: p.bm.faces.new([lut[v] for v in f.verts]).material_index = remap[f.material_index]
        except ValueError: pass
    q.bm.free()

def place(p, fn, X, at=(0, 0, 0), yaw=0.0, *a):
    """build another piece's function into p, moved and turned"""
    q = P("_tmp"); fn(q, X, *a)
    q.bm.transform(MB @ Matrix.Translation(Vector(at)) @ R(yaw) @ MB.inverted())
    p_merge(p, q)

def gull_hearth(p, X):
    # a fieldstone hearth with a smoke hood; split fish hang in the smoke on a rack
    rng = random.Random(4)
    for i in range(14):
        x = rng.uniform(-1.0, 1.0); y = rng.uniform(0.1, 1.1)
        if abs(x) < 0.55 and y < 0.9: continue
        p.box(X[rng.choice(["stone", "stoneDark", "stonePale"])], V(x, y, 0.05), (rng.uniform(0.3, 0.5), rng.uniform(0.2, 0.32), 0.5), bev=0.03)
    p.box(X["stoneDark"], V(0, 0.6, -0.15), (2.2, 1.2, 0.5))
    p.box(X["soot"], V(0, 0.45, 0.06), (1.1, 0.9, 0.3))
    p.box(X["stone"], V(0, 0.08, 0.35), (2.2, 0.16, 0.5), bev=0.03)
    p.add(X["stoneDark"], [V(-1.15, 1.2, 0.35), V(1.15, 1.2, 0.35), V(1.15, 1.2, -0.4), V(-1.15, 1.2, -0.4), V(-0.5, 2.6, 0.0), V(0.5, 2.6, 0.0), V(0.5, 2.6, -0.4), V(-0.5, 2.6, -0.4)],
          [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)])
    p.box(X["stoneDark"], V(0, 3.6, -0.2), (1.0, 2.0, 0.4))
    p.box(X["oakBlack"], V(0, 1.24, 0.38), (2.4, 0.12, 0.14))                # the mantel beam
    flame_fire(p, X, V(0, 0.16, 0.15), 1.0)
    p.rod(X["iron"], V(-0.9, 1.9, 0.45), V(0.9, 1.9, 0.45), 0.02, 5)
    for k in range(6):
        x = -0.75 + k * 0.3
        p.rod(X["rope"], V(x, 1.9, 0.45), V(x, 1.78, 0.45), 0.006, 3)
        p.ball(X["fishSmoked"], V(x, 1.6, 0.45), (0.05, 0.2, 0.02))
    for x in (-0.8, 0.8): mug(p, X, V(x, 1.31, 0.38), "slate")

def gull_nets(p, X):
    """a net hung on the wall with cork floats, an oar and a buoy"""
    for k in range(9):
        x = -1.2 + k * 0.3
        p.rod(X["net"], V(x, 1.0, -0.06), V(x + 0.12, 2.6, -0.06), 0.008, 3)
        p.rod(X["net"], V(x + 0.3, 1.0, -0.06), V(x + 0.18, 2.6, -0.06), 0.008, 3)
    for y in (1.0, 1.4, 1.8, 2.2, 2.6): p.rod(X["net"], V(-1.25, y, -0.065), V(1.25, y + (0.08 if y > 2.0 else -0.04), -0.065), 0.007, 3)
    for k in range(6): p.ball(X["cream"] if k % 2 else X["red"], V(-1.1 + k * 0.44, 2.62, -0.03), (0.07, 0.05, 0.05))
    p.rod(X["driftwood"], V(1.4, 0.2, -0.04), V(1.75, 2.8, -0.04), 0.035, 6)
    p.box(X["driftwood"], V(1.42, 0.5, -0.04), (0.16, 0.6, 0.03), rot=R(0, 0, -8))
    p.ball(X["red"], V(-1.5, 1.4, 0.0), (0.16, 0.22, 0.16)); p.box(X["cream"], V(-1.5, 1.4, 0.0), (0.33, 0.07, 0.33))
    for x in (-1.25, 1.25): p.ball(X["iron"], V(x, 2.65, -0.06), 0.03, sub=0)

def gull_lantern(p, X):
    """a ship's lantern on a wall bracket"""
    i = X["iron"]
    p.box(X["oakBlack"], V(0, 2.4, -0.08), (0.14, 0.4, 0.04))
    p.rod(i, V(0, 2.5, -0.06), V(0, 2.5, 0.3), 0.018, 4); p.rod(i, V(0, 2.28, -0.06), V(0, 2.5, 0.22), 0.012, 4)
    p.rod(i, V(0, 2.5, 0.3), V(0, 2.4, 0.3), 0.008, 3)
    p.cyl(X["brass"], V(0, 2.04, 0.3), 0.1, 0.04, n=8)
    p.cyl(X["lantern"], V(0, 2.08, 0.3), 0.085, 0.22, n=8)
    for k in range(4):
        a = math.radians(k * 90 + 45); p.rod(X["brass"], V(math.cos(a) * 0.09, 2.08, 0.3 + math.sin(a) * 0.09), V(math.cos(a) * 0.09, 2.3, 0.3 + math.sin(a) * 0.09), 0.01, 3)
    p.cyl(X["brass"], V(0, 2.3, 0.3), 0.11, 0.08, n=8, r2=0.03)

# ------------------------------------------------------------------ the Crown & Anchor (market inn)

def anchor_bar(p, X):
    """a carved oak bar: panelled front with pointed arches, a brass foot-rail, taps and a ledger of slates"""
    w = 3.6
    p.box(X["oakDark"], V(0, 0.55, 0), (w, 1.1, 0.6))
    p.box(X["oak"], V(0, 1.12, 0.03), (w + 0.12, 0.07, 0.72), bev=0.02)
    for k in range(6):
        x = -w / 2 + (k + 0.5) * w / 6
        arch(p, X["oak"], V(x, 0.18, 0.305), 0.42, 0.78, 0.02)
        p.box(X["oakBlack"], V(-w / 2 + k * w / 6, 0.55, 0.31), (0.06, 1.0, 0.03))
    p.rod(X["brass"], V(-w / 2, 0.16, 0.42), V(w / 2, 0.16, 0.42), 0.025, 6)
    for x in (-1.2, 0.0, 1.2): p.rod(X["brass"], V(x, 0.0, 0.42), V(x, 0.16, 0.42), 0.02, 4)
    for x in (-0.6, -0.3):
        p.cyl(X["brass"], V(x, 1.15, -0.15), 0.035, 0.32, n=6); p.rod(X["brass"], V(x, 1.4, -0.15), V(x, 1.38, 0.0), 0.015, 4)
        p.box(X["oakBlack"], V(x, 1.5, -0.15), (0.03, 0.14, 0.03))
    for x in (0.6, 1.0, 1.35): mug(p, X, V(x, 1.155, 0.05), "pine")
    bottle(p, X, V(0.2, 1.155, -0.1), "glassBrown")

def anchor_long_table(p, X):
    o = X["oakDark"]; w = 3.2
    planks_top(p, X["oak"], V(0, 0.76, 0), w, 1.0, 0.07, 4, alt=o)
    for sx in (-1, 0, 1):
        p.box(o, V(sx * 1.3, 0.38, 0), (0.12, 0.72, 0.14)); p.box(o, V(sx * 1.3, 0.05, 0), (0.14, 0.1, 0.86), bev=0.02)
    p.box(o, V(0, 0.3, 0), (2.8, 0.09, 0.09))
    for x, z, f in ((-1.1, 0.25, "bread"), (-0.3, -0.25, "meat"), (0.5, 0.25, None), (1.2, -0.25, "bread")):
        plate(p, X, V(x, 0.8, z), f); mug(p, X, V(x + 0.22, 0.8, z * 0.6))
    p.cyl(X["copper"], V(0.1, 0.8, 0.0), 0.1, 0.24, n=10, r2=0.07)   # a copper ale jug
    candle(p, X, V(-0.7, 0.8, 0.0), 0.2, 0.035)

def anchor_spit_hearth(p, X):
    """the big hearth with a turning spit and a roast"""
    rng = random.Random(9)
    p.box(X["brick"], V(0, 0.9, -0.2), (2.6, 1.8, 0.6))
    p.box(X["soot"], V(0, 0.65, 0.05), (1.7, 1.25, 0.3))
    p.box(X["stonePale"], V(0, 1.85, 0.1), (2.9, 0.18, 0.6), bev=0.03)
    for sx in (-1, 1): p.box(X["stonePale"], V(sx * 1.15, 0.9, 0.12), (0.4, 1.8, 0.4), bev=0.03)
    p.box(X["brick"], V(0, 3.2, -0.25), (1.6, 2.6, 0.5))
    p.box(X["stonePale"], V(0, 0.08, 0.5), (2.9, 0.16, 0.6), bev=0.02)
    flame_fire(p, X, V(0, 0.16, 0.1), 1.2)
    for sx in (-1, 1):
        p.rod(X["iron"], V(sx * 0.7, 0.16, 0.25), V(sx * 0.7, 0.95, 0.25), 0.025, 5)
        p.rod(X["iron"], V(sx * 0.75, 0.95, 0.25), V(sx * 0.65, 0.95, 0.25), 0.03, 5)
    p.rod(X["iron"], V(-0.9, 0.95, 0.25), V(0.9, 0.95, 0.25), 0.018, 5)
    p.torus(X["iron"], V(1.0, 0.95, 0.25), 0.1, 0.015, n=8, k=4, rot=R(0, 0, 90))
    p.ball(X["meat"], V(0, 0.95, 0.25), (0.32, 0.17, 0.17), sub=2)
    for sx in (-1, 1): p.ball(X["bone"], V(sx * 0.36, 0.95, 0.25), (0.05, 0.04, 0.04), sub=0)
    for x in (-1.0, 1.0): p.box(X["brass"], V(x, 1.98, 0.15), (0.14, 0.08, 0.14))
    p.cyl(X["copper"], V(-0.5, 1.94, 0.15), 0.12, 0.08, n=10)

def anchor_keg_rack(p, X):
    o = X["oakDark"]
    for sx in (-1, 1): p.box(o, V(sx * 1.1, 0.8, 0), (0.1, 1.6, 0.6))
    for y in (0.35, 1.15): p.box(o, V(0, y, 0), (2.3, 0.08, 0.6))
    for row, y in enumerate((0.35, 1.15)):
        for k in range(3):
            x = -0.68 + k * 0.68
            q = P("_tmp"); barrel(q, X, 0.62, 0.27, "oak")
            q.bm.transform(MB @ Matrix.Translation((x, y + 0.3, -0.29)) @ R(0, 90, 0) @ MB.inverted()); p_merge(p, q)
            p.cyl(X["brass"], V(x, y + 0.3, 0.32), 0.03, 0.05, n=6, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.box(o, V(0, 1.9, 0), (2.4, 0.08, 0.5))
    for k in range(6): bottle(p, X, V(-0.9 + k * 0.36, 1.94, 0.0), "glassGreen" if k % 2 else "glassBrown")

# ------------------------------------------------------------------ the Broken Blade (guild inn)

def blade_bar(p, X):
    """dark and battered, iron-bound, a sword driven into the top for luck"""
    w = 3.4
    p.box(X["oakBlack"], V(0, 0.55, 0), (w, 1.1, 0.6))
    p.box(X["oakDark"], V(0, 1.12, 0.03), (w + 0.1, 0.08, 0.7), bev=0.015)
    for k in range(5):
        x = -w / 2 + 0.2 + k * (w - 0.4) / 4
        p.box(X["iron"], V(x, 0.55, 0.305), (0.08, 1.08, 0.02))
        for y in (0.2, 0.9): p.ball(X["iron"], V(x, y, 0.32), 0.025, sub=0)
    for y in (0.3, 0.85): p.box(X["iron"], V(0, y, 0.305), (w, 0.07, 0.02))
    # the sword in the bar
    p.box(X["steel"], V(1.2, 1.5, 0.0), (0.06, 0.75, 0.012), rot=R(0, 0, 4))
    p.box(X["iron"], V(1.23, 1.9, 0.0), (0.28, 0.04, 0.05)); p.rod(X["leather"], V(1.24, 1.92, 0), V(1.25, 2.1, 0), 0.02, 5)
    p.ball(X["iron"], V(1.25, 2.12, 0), 0.03, sub=0)
    for x in (-1.2, -0.7, 0.2): mug(p, X, V(x, 1.16, 0.08), "oak")
    p.box(X["paper"], V(-0.2, 1.165, -0.1), (0.3, 0.008, 0.22), rot=R(12))

def blade_trophy(p, X):
    """a beast's head mounted on a shield-shaped board: a great horned boar"""
    p.add(X["oakDark"], [V(-0.45, 2.7, -0.08), V(0.45, 2.7, -0.08), V(0.45, 2.2, -0.08), V(0, 1.75, -0.08),
                          V(-0.45, 2.2, -0.08), V(-0.45, 2.7, -0.02), V(0.45, 2.7, -0.02), V(0.45, 2.2, -0.02), V(0, 1.75, -0.02), V(-0.45, 2.2, -0.02)],
          [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5), (0, 5, 6, 1), (1, 6, 7, 2), (2, 7, 8, 3), (3, 8, 9, 4), (4, 9, 5, 0)])
    p.ball(X["fur"], V(0, 2.25, 0.18), (0.32, 0.3, 0.3), sub=2)
    p.ball(X["fur"], V(0, 2.12, 0.42), (0.2, 0.18, 0.22), sub=1)
    p.cyl(X["leather"], V(0, 2.05, 0.6), 0.1, 0.06, n=8, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    for sx in (-1, 1):
        p.rod(X["bone"], V(sx * 0.1, 2.0, 0.52), V(sx * 0.2, 2.18, 0.6), 0.025, 5)          # tusks
        p.rod(X["horn"], V(sx * 0.2, 2.45, 0.2), V(sx * 0.42, 2.75, 0.3), 0.05, 6)          # horns
        p.rod(X["horn"], V(sx * 0.42, 2.75, 0.3), V(sx * 0.45, 2.95, 0.2), 0.035, 5)
        p.ball(X["ink"], V(sx * 0.14, 2.32, 0.42), 0.035, sub=0)
        p.ball(X["fur"], V(sx * 0.28, 2.5, 0.12), (0.08, 0.12, 0.04), sub=0)              # ears

def blade_weapon_rack(p, X):
    """crossed swords, an axe and a dented round shield on the wall"""
    p.box(X["oakDark"], V(0, 2.1, -0.07), (1.8, 1.3, 0.04))
    p.cyl(X["oak"], V(0, 2.1, -0.05), 0.42, 0.06, n=12, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.torus(X["iron"], V(0, 2.1, 0.02), 0.42, 0.03, n=14, k=4, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.ball(X["iron"], V(0, 2.1, 0.03), (0.1, 0.1, 0.05))
    for s in (-1, 1):
        p.box(X["steel"], V(s * 0.0, 2.1, 0.1), (0.05, 1.3, 0.012), rot=R(0, 0, s * 40))
        p.box(X["iron"], V(s * 0.38, 1.65, 0.1), (0.24, 0.035, 0.05), rot=R(0, 0, s * 40))
        p.rod(X["leather"], V(s * 0.45, 1.58, 0.1), V(s * 0.55, 1.46, 0.1), 0.02, 4)
    p.rod(X["oakDark"], V(0.7, 1.5, -0.02), V(0.7, 2.7, -0.02), 0.025, 5)
    p.box(X["steel"], V(0.6, 2.55, -0.02), (0.22, 0.26, 0.012))

def blade_arm_table(p, X):
    o = X["oakBlack"]
    p.box(X["oakDark"], V(0, 0.82, 0), (1.0, 0.1, 0.7), bev=0.02)
    for sx in (-1, 1): p.box(o, V(sx * 0.38, 0.4, 0), (0.12, 0.8, 0.5))
    p.box(o, V(0, 0.2, 0), (0.8, 0.08, 0.08))
    for sx in (-1, 1):
        p.box(X["leather"], V(sx * 0.15, 0.885, 0), (0.18, 0.03, 0.18))
        p.rod(X["iron"], V(sx * 0.42, 0.87, 0.0), V(sx * 0.42, 1.0, 0.0), 0.02, 5)            # the grip pegs
        p.box(X["chalk"], V(sx * 0.4, 0.875, 0.28), (0.06, 0.01, 0.08))
    for k in range(5): p.cyl(X["gold"], V(-0.05 + 0.02 * k, 0.875 + k * 0.012, -0.25), 0.03, 0.01, n=8)   # the stakes

def blade_notice_board(p, X):
    for sx in (-1, 1): p.box(X["oakBlack"], V(sx * 0.75, 1.5, -0.04), (0.08, 1.4, 0.06))
    p.box(X["leather"], V(0, 1.6, -0.05), (1.5, 1.1, 0.04))
    p.box(X["oakBlack"], V(0, 2.18, -0.03), (1.65, 0.08, 0.1)); p.box(X["oakBlack"], V(0, 1.02, -0.03), (1.65, 0.08, 0.1))
    notes(p, X, V(0, 1.6, -0.02), 1.4, 1.0, 8, 21)
    p.box(X["steel"], V(0.55, 1.95, 0.02), (0.03, 0.3, 0.01), rot=R(0, 0, -30))   # a dagger pinning one

# ------------------------------------------------------------------ the Sovereign Hotel (Crown Hill)

def hotel_desk(p, X):
    """the gilded reception desk: marble top, velvet front panels with gold mouldings, a bell, the register"""
    w = 3.2
    p.box(X["oakBlack"], V(0, 0.55, 0), (w, 1.1, 0.7))
    p.box(X["marble"], V(0, 1.13, 0.03), (w + 0.16, 0.06, 0.82), bev=0.02)
    for k in range(4):
        x = -w / 2 + (k + 0.5) * w / 4
        p.box(X["velvet"], V(x, 0.58, 0.355), (w / 4 - 0.22, 0.8, 0.02))
        for y in (0.16, 1.0): p.box(X["gold"], V(x, y, 0.36), (w / 4 - 0.18, 0.04, 0.025))
        for dx in (-1, 1): p.box(X["gold"], V(x + dx * (w / 8 - 0.09), 0.58, 0.36), (0.04, 0.88, 0.025))
    p.box(X["gold"], V(0, 0.05, 0.37), (w + 0.04, 0.1, 0.04))
    p.cyl(X["brass"], V(0.9, 1.16, 0.2), 0.07, 0.02, n=10); p.ball(X["gold"], V(0.9, 1.2, 0.2), (0.06, 0.05, 0.06))
    p.box(X["leather"], V(-0.3, 1.18, 0.1), (0.5, 0.04, 0.36)); p.box(X["paper"], V(-0.3, 1.205, 0.1), (0.46, 0.012, 0.32))
    p.rod(X["cream"], V(-0.05, 1.21, 0.2), V(0.05, 1.32, 0.28), 0.008, 4)

def hotel_key_board(p, X):
    """the wall of room keys behind the desk, in a gilded frame"""
    p.box(X["oakDark"], V(0, 1.9, -0.06), (1.6, 1.2, 0.06))
    p.box(X["gold"], V(0, 1.9, -0.04), (1.7, 1.3, 0.02))
    p.box(X["oakDark"], V(0, 1.9, -0.03), (1.56, 1.16, 0.02))
    for r in range(3):
        for c in range(6):
            x, y = -0.6 + c * 0.24, 2.25 - r * 0.32
            p.ball(X["brass"], V(x, y, 0.0), 0.015, sub=0)
            p.box(X["brass"], V(x, y - 0.08, 0.005), (0.02, 0.12, 0.01))
            if (r + c) % 3: p.box(X["red"] if c % 2 else X["blue"], V(x, y - 0.18, 0.006), (0.05, 0.07, 0.01))
    for x in (-0.82, 0.82): p.ball(X["gold"], V(x, 2.6, -0.02), 0.06, sub=1)

def hotel_armchair(p, X):
    v, g = X["velvet"], X["gold"]
    for sx in (-1, 1):
        for sz in (-1, 1): p.cyl(g, V(sx * 0.3, 0, sz * 0.28), 0.03, 0.18, n=6, r2=0.02)
    p.box(v, V(0, 0.3, 0), (0.78, 0.24, 0.72), bev=0.05)
    p.box(v, V(0, 0.45, 0.05), (0.6, 0.1, 0.58), bev=0.04)
    p.box(v, V(0, 0.8, -0.3), (0.76, 0.8, 0.16), bev=0.06)
    arch(p, v, V(0, 1.1, -0.3), 0.6, 0.3, 0.14)
    for sx in (-1, 1): p.box(v, V(sx * 0.35, 0.58, 0.0), (0.12, 0.22, 0.68), bev=0.05)
    p.box(g, V(0, 0.2, 0.365), (0.78, 0.04, 0.02))

def hotel_sofa(p, X):
    v, g = X["velvet"], X["gold"]
    for sx in (-1, 1):
        for sz in (-1, 1): p.cyl(g, V(sx * 0.85, 0, sz * 0.3), 0.03, 0.18, n=6, r2=0.02)
    p.box(v, V(0, 0.3, 0), (1.9, 0.24, 0.8), bev=0.05)
    for sx in (-1, 1): p.box(v, V(sx * 0.42, 0.45, 0.05), (0.8, 0.1, 0.62), bev=0.04)
    p.box(v, V(0, 0.82, -0.32), (1.86, 0.8, 0.16), bev=0.06)
    for sx in (-1, 1): p.box(v, V(sx * 0.9, 0.58, 0.0), (0.14, 0.26, 0.76), bev=0.05)
    p.box(g, V(0, 1.22, -0.33), (1.9, 0.05, 0.1))
    p.box(X["cream"], V(-0.6, 0.6, -0.15), (0.32, 0.3, 0.1), rot=R(10, -10), bev=0.04)

def hotel_chandelier(p, X):
    chandelier(p, X, 0.55, 10, "gold")
    q = P("_tmp"); chandelier(q, X, 0.3, 6, "gold")
    q.bm.transform(MB @ Matrix.Translation((0, 0.35, 0)) @ MB.inverted()); p_merge(p, q)
    for k in range(10):
        a = 2 * math.pi * (k + 0.5) / 10; p.ball(X["glassClear"], V(math.cos(a) * 0.55, -0.12, math.sin(a) * 0.55), (0.025, 0.05, 0.025), sub=0)

def hotel_portrait(p, X):
    """Aurelian Vane, Ruler of Vellmark: a tall gilded frame, the Ruler in deep blue with his chain of office"""
    p.box(X["gold"], V(0, 2.3, -0.06), (1.2, 1.6, 0.08), bev=0.02)
    p.box(X["oakBlack"], V(0, 2.3, -0.02), (1.0, 1.4, 0.02))
    p.box(X["teal"], V(0, 2.3, -0.01), (0.98, 1.38, 0.01))
    p.add(X["blue"], [V(-0.36, 1.6, 0.0), V(0.36, 1.6, 0.0), V(0.24, 2.42, 0.0), V(-0.24, 2.42, 0.0)], [(0, 1, 2, 3)])
    p.box(X["cream"], V(0, 2.42, 0.002), (0.18, 0.08, 0.01))
    p.ball(X["cream"], V(0, 2.58, 0.004), (0.12, 0.15, 0.01))
    p.box(X["oakDark"], V(0, 2.71, 0.006), (0.24, 0.07, 0.01))                         # the hair
    p.box(X["gold"], V(0, 2.79, 0.008), (0.22, 0.06, 0.01))                           # the circlet
    for k in range(5): p.ball(X["gold"], V(-0.16 + k * 0.08, 2.32 - abs(k - 2) * 0.05, 0.006), 0.022, sub=0)
    p.box(X["gold"], V(0, 3.12, -0.04), (0.5, 0.12, 0.06)); p.ball(X["gold"], V(0, 3.2, -0.04), 0.07, sub=1)
    p.box(X["brass"], V(0, 1.42, 0.0), (0.4, 0.06, 0.02))                              # the name plate

def hotel_plant(p, X):
    p.cyl(X["marble"], V(0, 0, 0), 0.18, 0.12, n=10); p.cyl(X["marble"], V(0, 0.12, 0), 0.1, 0.2, n=10)
    p.cyl(X["marble"], V(0, 0.32, 0), 0.24, 0.4, n=12, r2=0.3)
    p.torus(X["gold"], V(0, 0.68, 0), 0.3, 0.02, n=14, k=4)
    p.cyl(X["dirt"], V(0, 0.7, 0), 0.28, 0.02, n=12)
    rng = random.Random(3)
    for k in range(7):
        a = math.radians(k * 51); L = rng.uniform(0.7, 1.0)
        top = V(math.cos(a) * 0.5 * L, 0.72 + 0.9 * L, math.sin(a) * 0.5 * L)
        p.rod(X["green"], V(0, 0.72, 0), top, 0.015, 4)
        p.box(X["green"], top + V(math.cos(a) * 0.18, -0.1, math.sin(a) * 0.18), (0.42, 0.02, 0.12), rot=R(-math.degrees(a), 0, 25))

def hotel_side_table(p, X):
    p.cyl(X["marble"], V(0, 0.66, 0), 0.32, 0.04, n=14)
    p.cyl(X["gold"], V(0, 0.08, 0), 0.04, 0.58, n=8)
    for k in range(3):
        a = math.radians(90 + k * 120); p.rod(X["gold"], V(0, 0.12, 0), V(math.cos(a) * 0.24, 0.0, math.sin(a) * 0.24), 0.02, 5)
    p.cyl(X["teal"], V(0.05, 0.7, 0), 0.06, 0.2, n=8, r2=0.03)
    for k in range(3): p.ball(X["red"], V(0.05 + (k - 1) * 0.04, 0.95, 0.0), 0.04, sub=0)

# ------------------------------------------------------------------ Rook's Rest (the Rookery flophouse)

def rest_pallet(p, X):
    """straw spilling out of a sacking pallet on the bare floor, a thin blanket, a bundle for a pillow"""
    p.box(X["burlap"], V(0, 0.09, 0), (0.85, 0.18, 1.9), bev=0.05)
    rng = random.Random(7)
    for _ in range(9):
        p.box(X["straw"], V(rng.uniform(-0.48, 0.48), 0.02, rng.uniform(-1.0, 1.0)), (rng.uniform(0.1, 0.25), 0.01, 0.02), rot=R(rng.uniform(0, 180)))
    p.box(X["rag"], V(0.03, 0.2, 0.25), (0.82, 0.04, 1.1), rot=R(3, 0, 2), bev=0.02)
    p.box(X["burlap"], V(0, 0.23, -0.72), (0.5, 0.12, 0.3), bev=0.05)

def rest_stove(p, X):
    """the broken pot-bellied stove: cracked, a door hanging, the pipe knocked askew, a cold kettle"""
    r = X["ironRust"]
    for sx in (-1, 1):
        for sz in (-1, 1): p.rod(r, V(sx * 0.2, 0, sz * 0.2), V(sx * 0.18, 0.18, sz * 0.18), 0.03, 5)
    p.cyl(r, V(0, 0.15, 0), 0.32, 0.55, n=12, r2=0.28)
    p.cyl(X["iron"], V(0, 0.7, 0), 0.3, 0.06, n=12)
    p.box(X["iron"], V(0.24, 0.38, 0.3), (0.26, 0.26, 0.03), rot=R(-55))          # the door, hanging open
    p.box(X["soot"], V(0, 0.38, 0.29), (0.22, 0.22, 0.03))
    p.rod(r, V(0, 0.76, 0), V(0, 1.4, 0), 0.07, 8)
    p.rod(r, V(0, 1.4, 0), V(0.35, 1.9, -0.2), 0.07, 8)                            # the pipe, askew
    p.rod(r, V(0.42, 2.05, -0.25), V(0.5, 3.0, -0.3), 0.07, 8)
    p.box(X["soot"], V(0.0, 0.0, 0.0), (0.9, 0.005, 0.9))
    p.cyl(X["iron"], V(-0.08, 0.76, 0.05), 0.12, 0.14, n=8, r2=0.08)
    p.rod(X["iron"], V(-0.08, 0.94, 0.05), V(0.06, 0.9, 0.18), 0.01, 4)

def rest_cage(p, X):
    """the keeper's lockbox counter, behind iron bars with a slot to pass coin through"""
    w = 2.4
    p.box(X["plankWorn"], V(0, 0.5, 0), (w, 1.0, 0.6))
    p.box(X["oakDark"], V(0, 1.02, 0), (w + 0.1, 0.06, 0.7))
    for k in range(13):
        x = -w / 2 + k * w / 12
        p.rod(X["ironRust"], V(x, 1.05, 0.3), V(x, 2.6, 0.3), 0.015, 4)
    for y in (1.05, 1.75, 2.6): p.box(X["ironRust"], V(0, y, 0.3), (w, 0.05, 0.04))
    p.box(X["oakDark"], V(0, 1.12, 0.33), (0.4, 0.08, 0.2))                         # the coin slot's shelf
    p.box(X["iron"], V(-0.6, 1.2, -0.1), (0.42, 0.26, 0.3), bev=0.02)               # the lockbox
    p.box(X["brass"], V(-0.6, 1.22, 0.06), (0.06, 0.08, 0.02))
    candle(p, X, V(0.5, 1.05, -0.1), 0.08, 0.03)
    for k in range(4): p.cyl(X["copper"], V(0.1 + k * 0.03, 1.05 + k * 0.01, 0.0), 0.022, 0.008, n=6)

def rest_bucket(p, X):
    """a bucket catching drips, a puddle round it, a stained ceiling-drip column of water"""
    p.cyl(X["plankWorn"], V(0, 0, 0), 0.16, 0.3, n=10, r2=0.2)
    for y in (0.05, 0.24): p.torus(X["ironRust"], V(0, y, 0), 0.17 + y * 0.12, 0.012, n=10, k=4)
    p.cyl(X["water"], V(0, 0.25, 0), 0.18, 0.02, n=10)
    p.add(X["water"], [V(-0.5, 0.004, -0.2), V(0.1, 0.004, -0.45), V(0.6, 0.004, -0.1), V(0.4, 0.004, 0.4), V(-0.3, 0.004, 0.45)], [(0, 1, 2, 3, 4)])
    p.rod(X["iron"], V(-0.18, 0.3, 0), V(0, 0.42, 0), 0.006, 3); p.rod(X["iron"], V(0, 0.42, 0), V(0.18, 0.3, 0), 0.006, 3)

def rest_crate_table(p, X):
    crate(p, X, 0.6, "plankWorn")
    candle(p, X, V(0.1, 0.6, 0.05), 0.06, 0.03)
    p.cyl(X["pine"], V(-0.12, 0.6, -0.05), 0.12, 0.012, n=8)
    p.ball(X["bread"], V(-0.12, 0.63, -0.05), (0.06, 0.03, 0.04))
    for k in range(3): p.box(X["paper"], V(-0.05 + k * 0.05, 0.605 + k * 0.004, 0.15), (0.06, 0.004, 0.09), rot=R(k * 20))   # cards

# ------------------------------------------------------------------ the Cathedral of the Tides

def cath_pew(p, X):
    o = X["oakDark"]; w = 3.4
    planks_top(p, X["oak"], V(0, 0.45, 0.02), w, 0.42, 0.05, 2)
    p.box(o, V(0, 0.8, -0.2), (w, 0.62, 0.05)); p.box(o, V(0, 1.12, -0.18), (w + 0.04, 0.06, 0.12))
    for sx in (-1, 1):
        p.box(o, V(sx * (w / 2 - 0.03), 0.5, 0.0), (0.07, 1.0, 0.5))
        arch(p, X["oakBlack"], V(sx * (w / 2 + 0.005), 0.45, 0.0), 0.3, 0.55, 0.01, 90)
        p.box(o, V(sx * (w / 2 - 0.03), 1.04, -0.02), (0.1, 0.16, 0.16))
    p.box(o, V(0, 0.2, -0.15), (w - 0.1, 0.06, 0.05))
    p.box(o, V(0, 0.12, 0.22), (w - 0.1, 0.06, 0.1))   # the kneeler
    for x in (-1.1, 0.6): p.box(X["blue"], V(x, 0.49, 0.05), (0.18, 0.04, 0.24))  # a hymnal or two

def cath_altar(p, X):
    """the stone altar on its steps: the tide-blue cloth, candles, a great conch on a stand"""
    p.box(X["stonePale"], V(0, 0.1, 0), (4.2, 0.2, 2.4), bev=0.02)
    p.box(X["stonePale"], V(0, 0.3, -0.2), (3.4, 0.2, 1.8), bev=0.02)
    p.box(X["stone"], V(0, 0.85, -0.3), (2.4, 0.9, 1.0), bev=0.03)
    p.box(X["stonePale"], V(0, 1.33, -0.3), (2.6, 0.08, 1.1), bev=0.02)
    p.box(X["teal"], V(0, 1.38, -0.3), (2.3, 0.02, 1.15))
    p.box(X["teal"], V(0, 1.0, 0.27), (1.0, 0.75, 0.02)); p.box(X["gold"], V(0, 1.38, 0.28), (1.0, 0.05, 0.02))
    for sx in (-1, 1): p.box(X["gold"], V(sx * 0.48, 1.0, 0.285), (0.04, 0.72, 0.01))
    for x in (-1.0, -0.75, 0.75, 1.0): p.cyl(X["brass"], V(x, 1.39, -0.4), 0.06, 0.04, n=8); candle(p, X, V(x, 1.43, -0.4), 0.32, 0.03)
    p.cyl(X["brass"], V(0, 1.39, -0.45), 0.08, 0.2, n=8, r2=0.03)
    p.ball(X["shell"], V(0, 1.72, -0.45), (0.2, 0.14, 0.14), sub=2)
    p.cyl(X["shell"], V(0.18, 1.66, -0.45), 0.08, 0.2, n=8, r2=0.0, rot=R(0, 0, -100))
    p.ball(X["pearl"], V(-0.1, 1.75, -0.3), 0.04, sub=1)

def cath_tide_bell(p, X):
    """the tide-bell: a bronze bell in an oak frame, rung at each turn of the tide"""
    o = X["oakDark"]
    for sx in (-1, 1):
        p.box(o, V(sx * 0.7, 1.2, 0), (0.16, 2.4, 0.16))
        p.box(o, V(sx * 0.7, 0.05, 0), (0.24, 0.1, 0.8), bev=0.02)
        p.rod(o, V(sx * 0.7, 0.1, 0.35), V(sx * 0.7, 0.9, 0.05), 0.04, 4); p.rod(o, V(sx * 0.7, 0.1, -0.35), V(sx * 0.7, 0.9, -0.05), 0.04, 4)
    p.box(o, V(0, 2.45, 0), (1.7, 0.18, 0.2))
    p.box(o, V(0, 2.3, 0), (0.3, 0.14, 0.14))
    p.cyl(X["copper"], V(0, 1.4, 0), 0.42, 0.78, n=14, r2=0.22)
    p.cyl(X["copper"], V(0, 2.18, 0), 0.22, 0.1, n=14, r2=0.1)
    p.torus(X["brass"], V(0, 1.43, 0), 0.43, 0.035, n=14, k=4)
    p.ball(X["iron"], V(0, 1.38, 0), 0.08, sub=1)
    p.rod(X["rope"], V(0, 1.4, 0), V(0.3, 0.6, 0.2), 0.015, 4)
    p.ball(X["teal"], V(0, 1.75, 0.38), (0.12, 0.12, 0.03))   # the wave on its side

def cath_font(p, X):
    """the shell-shaped font: a great scallop of pale stone on a twisted pedestal, holy water inside"""
    p.cyl(X["stonePale"], V(0, 0, 0), 0.42, 0.12, n=10)
    p.cyl(X["stone"], V(0, 0.12, 0), 0.16, 0.6, n=8, r2=0.12)
    n = 9
    for k in range(n):
        a = math.radians(-80 + k * 160 / (n - 1))
        c = V(math.sin(a) * 0.32, 0.82, math.cos(a) * 0.32 - 0.05)
        p.box(X["shell"], c, (0.17, 0.12, 0.42), rot=R(-math.degrees(a), 10, 0), bev=0.03)
    p.cyl(X["shell"], V(0, 0.72, 0.0), 0.5, 0.1, n=14, r2=0.55)
    p.cyl(X["water"], V(0, 0.8, 0.02), 0.44, 0.02, n=14)
    p.ball(X["shell"], V(0, 0.82, -0.48), (0.16, 0.1, 0.08), sub=1)

def cath_votive(p, X):
    """an iron stand of votive candles in three tiers, a box for offerings"""
    i = X["iron"]
    for sx in (-1, 1): p.box(i, V(sx * 0.55, 0.45, 0), (0.04, 0.9, 0.04)); p.box(i, V(sx * 0.55, 0.02, 0), (0.06, 0.04, 0.6))
    rng = random.Random(12)
    for t, (y, z) in enumerate(((0.55, 0.18), (0.72, 0.0), (0.89, -0.18))):
        p.box(i, V(0, y, z), (1.16, 0.03, 0.16))
        for k in range(7):
            lit = rng.random() < 0.7
            candle(p, X, V(-0.48 + k * 0.16, y + 0.015, z), rng.uniform(0.05, 0.12), 0.022, lit)
    p.box(X["oakDark"], V(0.75, 0.4, 0.1), (0.25, 0.3, 0.25)); p.box(X["iron"], V(0.75, 0.56, 0.1), (0.12, 0.02, 0.03))

def cath_lectern(p, X):
    o = X["oakDark"]
    p.cyl(o, V(0, 0, 0), 0.3, 0.08, n=8); p.cyl(o, V(0, 0.08, 0), 0.08, 1.0, n=8)
    p.box(o, V(0, 1.2, 0), (0.6, 0.06, 0.45), rot=R(0, -22, 0))
    p.box(X["brass"], V(0, 1.1, -0.08), (0.5, 0.25, 0.04), rot=R(0, 0, 0))
    p.box(X["leather"], V(0, 1.25, 0.0), (0.5, 0.04, 0.36), rot=R(0, -22, 0)); p.box(X["paper"], V(0, 1.275, 0.0), (0.46, 0.02, 0.34), rot=R(0, -22, 0))
    p.box(X["red"], V(0.05, 1.18, 0.2), (0.03, 0.2, 0.01))

# ------------------------------------------------------------------ City Hall

def hall_counter(p, X):
    """a section of the long counter: oak, a brass grille with a pass-hole, a bell, a stack of forms (3 m)"""
    w = 3.0
    p.box(X["oakDark"], V(0, 0.55, 0), (w, 1.1, 0.7)); p.box(X["oak"], V(0, 1.12, 0), (w + 0.06, 0.06, 0.8), bev=0.015)
    for k in range(4): p.box(X["oak"], V(-w / 2 + (k + 0.5) * w / 4, 0.55, 0.355), (w / 4 - 0.15, 0.8, 0.02))
    for k in range(13):
        x = -w / 2 + 0.1 + k * (w - 0.2) / 12
        if abs(x) < 0.3: continue
        p.rod(X["brass"], V(x, 1.15, 0.0), V(x, 1.9, 0.0), 0.01, 4)
    p.box(X["brass"], V(0, 1.9, 0), (w, 0.04, 0.04)); p.box(X["brass"], V(0, 1.42, 0), (0.6, 0.03, 0.03))
    p.cyl(X["brass"], V(0.6, 1.15, 0.25), 0.05, 0.02, n=8); p.ball(X["brass"], V(0.6, 1.19, 0.25), 0.04, sub=0)
    for k in range(5): paper(p, X, V(-0.8, 1.15 + k * 0.007, 0.2), 0.22, 0.3, k * 4)
    p.box(X["oakBlack"], V(1.2, 1.18, -0.2), (0.2, 0.1, 0.2))                          # the stamp box
    p.cyl(X["oak"], V(1.2, 1.23, -0.2), 0.03, 0.1, n=6)

def hall_desk(p, X):
    o = X["oakDark"]
    p.box(X["oak"], V(0, 0.76, 0), (1.5, 0.06, 0.8), bev=0.015)
    for sx in (-1, 1): p.box(o, V(sx * 0.6, 0.37, 0), (0.3, 0.74, 0.72))
    for sx in (-1, 1):
        for y in (0.2, 0.5): p.box(X["brass"], V(sx * 0.6, y, 0.365), (0.08, 0.02, 0.02))
    for k in range(3): p.box(X[("red", "green", "leather")[k]], V(-0.5, 0.82 + k * 0.06, -0.2), (0.34, 0.06, 0.26), rot=R(k * 8))
    paper(p, X, V(0.1, 0.79, 0.1), 0.28, 0.36); p.cyl(X["ink"], V(0.45, 0.79, -0.15), 0.035, 0.06, n=8)
    p.rod(X["cream"], V(0.45, 0.85, -0.15), V(0.5, 1.0, -0.1), 0.006, 4)
    candle(p, X, V(0.55, 0.79, 0.15), 0.12, 0.03)

def hall_ledgers(p, X):
    o = X["oakDark"]; w, h, d = 2.0, 2.6, 0.45
    for sx in (-1, 0, 1): p.box(o, V(sx * (w / 2 - 0.03) if sx else 0, h / 2, 0), (0.06, h, d))
    p.box(o, V(0, h / 2, -d / 2 + 0.015), (w, h, 0.03))
    for k in range(6): p.box(o, V(0, 0.06 + k * 0.48, 0), (w, 0.04, d))
    for k in range(5):
        for half in (-1, 1):
            books(p, X, V(half * w / 4, 0.08 + k * 0.48, 0.02), w / 2 - 0.12, 0.4, 0.34, seed=40 + k * 2 + half, lean=False)
    p.box(o, V(0, h + 0.05, 0), (w + 0.1, 0.1, d + 0.05))
    p.box(X["brass"], V(0, h - 0.15, d / 2 + 0.01), (0.3, 0.08, 0.01))

def hall_queue(p, X):
    """the queue: three brass posts, two velvet ropes (2.8 m)"""
    for x in (-1.4, 0.0, 1.4):
        p.cyl(X["brass"], V(x, 0, 0), 0.16, 0.05, n=10); p.cyl(X["brass"], V(x, 0.05, 0), 0.03, 0.9, n=8); p.ball(X["brass"], V(x, 0.98, 0), 0.05, sub=1)
    for a, b in ((-1.4, 0.0), (0.0, 1.4)):
        prev = None
        for k in range(7):
            t = k / 6; x = a + (b - a) * t; y = 0.88 - 0.22 * math.sin(math.pi * t)
            pt = V(x, y, 0)
            if prev is not None: p.rod(X["velvet"], prev, pt, 0.02, 5)
            prev = pt

def hall_notices(p, X):
    """the board of tax notices: the city's duties, levies and tolls, under the seal"""
    p.box(X["oakDark"], V(0, 1.8, -0.06), (2.0, 1.3, 0.06))
    p.box(X["oak"], V(0, 1.8, -0.04), (2.12, 1.42, 0.03))
    p.box(X["oakDark"], V(0, 1.8, -0.025), (1.98, 1.28, 0.02))
    rng = random.Random(33)
    for r in range(2):
        for c in range(4):
            q = V(-0.72 + c * 0.48, 2.12 - r * 0.62, -0.01)
            p.box(X["paper"], q, (0.38, 0.52, 0.006), rot=R(0, 0, rng.uniform(-3, 3)))
            p.box(X["ink"], q + V(0, 0.2, 0.004), (0.28, 0.04, 0.004))
            for k in range(5): p.box(X["ink"], q + V(0, 0.1 - k * 0.06, 0.004), (0.3 * rng.uniform(0.6, 1), 0.012, 0.004))
            p.ball(X["red"], q + V(0.1, -0.2, 0.006), (0.04, 0.04, 0.01), sub=0)              # a wax seal
    p.cyl(X["gold"], V(0, 2.62, -0.04), 0.14, 0.04, n=12, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.cyl(X["blue"], V(0, 2.62, -0.01), 0.1, 0.04, n=12, rot=Matrix.Rotation(math.radians(90), 4, 'X'))

# ------------------------------------------------------------------ the Magistracy

def court_bench(p, X):
    """the magistrate's raised bench: a dais with steps, a high panelled front, the high-backed chair behind"""
    w = 4.4
    p.box(X["stoneDark"], V(0, 0.25, -0.3), (w + 0.6, 0.5, 2.0), bev=0.02)
    for k in range(2): p.box(X["stone"], V(0, 0.08 + k * 0.17, 0.8 - k * 0.3), (1.4, 0.17, 0.3 + 0.3 * (1 - k)), bev=0.01)
    p.box(X["oakBlack"], V(0, 1.15, 0.2), (w, 1.3, 0.3))
    p.box(X["oakDark"], V(0, 1.82, 0.12), (w + 0.1, 0.06, 0.6), bev=0.015)
    for k in range(5):
        x = -w / 2 + (k + 0.5) * w / 5
        arch(p, X["oakDark"], V(x, 0.62, 0.355), 0.6, 1.05, 0.02)
    p.box(X["velvet"], V(0, 1.4, 0.37), (0.9, 0.6, 0.01)); p.box(X["gold"], V(0, 1.4, 0.375), (0.3, 0.3, 0.01))
    # the chair
    p.box(X["velvet"], V(0, 0.98, -0.6), (0.7, 0.12, 0.6), bev=0.03)
    for sx in (-1, 1): p.box(X["oakBlack"], V(sx * 0.38, 1.5, -0.86), (0.1, 2.0, 0.1))
    p.box(X["oakBlack"], V(0, 1.6, -0.86), (0.7, 1.4, 0.06)); arch(p, X["oakBlack"], V(0, 2.3, -0.86), 0.86, 0.6, 0.08)
    p.box(X["velvet"], V(0, 1.55, -0.82), (0.5, 0.9, 0.03))
    # on the bench: the gavel, the papers, a candle
    p.box(X["oak"], V(0.6, 1.88, 0.15), (0.24, 0.07, 0.07)); p.rod(X["oak"], V(0.6, 1.88, 0.15), V(0.6, 1.88, 0.42), 0.015, 4)
    p.cyl(X["oakDark"], V(0.6, 1.85, 0.15), 0.08, 0.02, n=8)
    for k in range(3): paper(p, X, V(-0.8 + k * 0.05, 1.85 + k * 0.006, 0.15), 0.22, 0.3, k * 7)
    candle(p, X, V(-1.6, 1.85, 0.15), 0.2, 0.035)

def court_dock(p, X):
    """the dock: a railed box with iron bars, a step up and a bench inside"""
    w, d = 1.8, 1.3
    p.box(X["stoneDark"], V(0, 0.1, 0), (w, 0.2, d))
    for side in ((0, d / 2, w, 0.06), (0, -d / 2, w, 0.06)):
        p.box(X["oakBlack"], V(side[0], 0.6, side[1]), (side[2], 0.8, side[3]))
    for sx in (-1, 1): p.box(X["oakBlack"], V(sx * w / 2, 0.6, 0), (0.06, 0.8, d))
    for z in (d / 2, -d / 2): p.box(X["oakDark"], V(0, 1.04, z), (w + 0.08, 0.08, 0.14))
    for sx in (-1, 1): p.box(X["oakDark"], V(sx * w / 2, 1.04, 0), (0.14, 0.08, d + 0.08))
    for k in range(10):
        x = -w / 2 + 0.1 + k * (w - 0.2) / 9
        p.rod(X["iron"], V(x, 1.08, d / 2), V(x, 2.1, d / 2), 0.015, 4)
    for k in range(7):
        z = -d / 2 + 0.1 + k * (d - 0.2) / 6
        for sx in (-1, 1): p.rod(X["iron"], V(sx * w / 2, 1.08, z), V(sx * w / 2, 2.1, z), 0.015, 4)
    for sx in (-1, 1): p.box(X["iron"], V(sx * w / 2, 2.1, 0), (0.04, 0.04, d))
    p.box(X["iron"], V(0, 2.1, d / 2), (w, 0.04, 0.04))
    p.box(X["oakDark"], V(0, 0.45, -0.4), (1.4, 0.06, 0.3))
    p.torus(X["iron"], V(0.3, 1.1, d / 2 + 0.04), 0.06, 0.012, n=8, k=4, rot=Matrix.Rotation(math.radians(90), 4, 'X'))

def court_public_bench(p, X):
    o = X["oakDark"]; w = 3.0
    planks_top(p, X["oakDark"], V(0, 0.45, 0.02), w, 0.4, 0.05, 2)
    p.box(o, V(0, 0.85, -0.2), (w, 0.7, 0.05))
    for sx in (-1, 1): p.box(X["oakBlack"], V(sx * (w / 2 - 0.03), 0.5, 0.0), (0.07, 1.0, 0.46))
    p.box(X["oakBlack"], V(0, 1.22, -0.2), (w + 0.04, 0.06, 0.1))
    p.box(o, V(0, 0.15, -0.1), (w - 0.1, 0.06, 0.05))

def court_scribe_desk(p, X):
    o = X["oakBlack"]
    p.box(o, V(0, 0.5, -0.1), (1.4, 1.0, 0.5))
    p.box(X["oakDark"], V(0, 1.06, 0.05), (1.5, 0.05, 0.75), rot=R(0, -12, 0))
    p.box(X["leather"], V(-0.2, 1.1, 0.05), (0.5, 0.03, 0.36), rot=R(0, -12, 0)); p.box(X["paper"], V(-0.2, 1.12, 0.05), (0.46, 0.012, 0.32), rot=R(0, -12, 0))
    p.cyl(X["ink"], V(0.45, 1.1, -0.15), 0.035, 0.06, n=8); p.rod(X["cream"], V(0.45, 1.16, -0.15), V(0.52, 1.32, -0.1), 0.006, 4)
    for k in range(4): p.box(X[("red", "leather", "green", "blue")[k]], V(0.5, 1.12 + k * 0.05, 0.2), (0.3, 0.05, 0.22), rot=R(k * 6, -12, 0))
    
def court_witness(p, X):
    """the witness stand: a small railed pulpit with a step"""
    p.box(X["stoneDark"], V(0, 0.12, 0), (1.1, 0.24, 1.1))
    p.box(X["oakBlack"], V(0, 0.75, 0.0), (1.0, 1.0, 0.06))
    for sx in (-1, 1): p.box(X["oakBlack"], V(sx * 0.5, 0.75, -0.3), (0.06, 1.0, 0.6))
    p.box(X["oakDark"], V(0, 1.27, 0.0), (1.1, 0.06, 0.16))
    arch(p, X["oakDark"], V(0, 0.4, 0.035), 0.5, 0.7, 0.02)
    p.box(X["oakDark"], V(0, 0.08, 0.7), (0.7, 0.16, 0.35))
    p.box(X["leather"], V(0.2, 1.31, 0.0), (0.22, 0.04, 0.16))     # the oath book

# ------------------------------------------------------------------ the Harbour Warehouses

def store_crates(p, X):
    """a stack of crates, the top one askew, stencilled marks, a sack leaning on them"""
    for (x, z, y, s, yaw) in ((-0.45, 0, 0, 0.9, 0), (0.48, 0.05, 0, 0.9, 4), (0.0, 0.0, 0.9, 0.82, 12), (-0.45, -0.95, 0, 0.9, -3)):
        q = P("_tmp"); crate(q, X, s, "pine")
        q.bm.transform(MB @ Matrix.Translation((x, y, z)) @ R(yaw) @ MB.inverted()); p_merge(p, q)
    for (x, y, z) in ((-0.45, 0.45, 0.46), (0.48, 0.45, 0.51)):
        p.box(X["ink"], V(x, y, z), (0.3, 0.08, 0.004)); p.box(X["red"], V(x, y - 0.14, z), (0.12, 0.12, 0.004))
    p.ball(X["burlap"], V(0.85, 0.35, 0.6), (0.3, 0.38, 0.24), rot=R(0, 0, 15))

def store_sacks(p, X):
    rng = random.Random(77)
    for (x, z, y) in ((-0.4, 0.0, 0.2), (0.25, 0.1, 0.2), (0.9, -0.05, 0.2), (-0.1, 0.05, 0.55), (0.55, 0.0, 0.55), (0.2, 0.0, 0.88)):
        p.ball(X["burlap"], V(x, y, z), (0.36, 0.2, 0.26), sub=2, rot=R(rng.uniform(-20, 20)))
        p.box(X["rope"], V(x - 0.3, y + 0.04, z), (0.06, 0.12, 0.1))
    p.box(X["ink"], V(0.25, 0.25, 0.36), (0.18, 0.06, 0.004))
    p.ball(X["straw"], V(-0.7, 0.03, 0.3), (0.3, 0.03, 0.2), sub=1)    # spilled grain

def store_hoist(p, X):
    """the hoist: an oak gantry with a pulley block, a rope and hook, a net of goods half lifted"""
    o = X["oakDark"]
    for sx in (-1, 1):
        p.box(o, V(sx * 1.2, 1.9, 0), (0.2, 3.8, 0.2))
        p.rod(o, V(sx * 1.2, 0.1, 0.8), V(sx * 1.2, 1.5, 0.1), 0.06, 4); p.rod(o, V(sx * 1.2, 0.1, -0.8), V(sx * 1.2, 1.5, -0.1), 0.06, 4)
        p.box(o, V(sx * 1.2, 0.06, 0), (0.3, 0.12, 1.8))
    p.box(o, V(0, 3.85, 0), (2.8, 0.24, 0.24))
    p.box(X["oakBlack"], V(0, 3.55, 0), (0.22, 0.4, 0.18))
    p.cyl(X["iron"], V(0, 3.55, 0), 0.14, 0.08, n=12, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.rod(X["rope"], V(0.14, 3.55, 0), V(0.14, 1.65, 0), 0.02, 5)
    p.rod(X["rope"], V(-0.14, 3.55, 0), V(-1.1, 1.2, 0), 0.02, 5)
    p.rod(X["iron"], V(-1.1, 1.2, 0), V(-1.18, 1.2, 0), 0.04, 5)
    p.torus(X["iron"], V(0.14, 1.58, 0), 0.07, 0.015, n=8, k=4, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
    p.rod(X["iron"], V(0.14, 1.5, 0), V(0.14, 1.36, 0), 0.02, 4); p.rod(X["iron"], V(0.14, 1.36, 0), V(0.24, 1.42, 0), 0.02, 4)
    for k in range(4):
        a = math.radians(45 + k * 90); p.rod(X["net"], V(0.14, 1.36, 0), V(0.14 + math.cos(a) * 0.4, 0.9, math.sin(a) * 0.4), 0.01, 3)
    p.ball(X["burlap"], V(0.14, 0.7, 0), (0.42, 0.3, 0.38), sub=2)

def store_tally(p, X):
    """the tally desk: a sloped ledger desk on legs, a hanging steelyard, a tally stick rack"""
    o = X["oakDark"]
    legs4(p, o, 1.2, 0.6, 1.0, 0.035)
    p.box(X["plankWorn"], V(0, 1.05, 0), (1.3, 0.05, 0.7), rot=R(0, -10, 0))
    p.box(X["leather"], V(-0.15, 1.09, 0.02), (0.6, 0.04, 0.42), rot=R(0, -10, 0)); p.box(X["paper"], V(-0.15, 1.11, 0.02), (0.56, 0.012, 0.38), rot=R(0, -10, 0))
    p.cyl(X["ink"], V(0.45, 1.1, -0.15), 0.035, 0.06, n=8)
    p.box(o, V(0, 0.3, 0), (1.1, 0.04, 0.5))
    for k in range(9): p.box(X["pine"], V(-0.45 + k * 0.11, 0.42, 0), (0.03, 0.2, 0.3))
    # the steelyard on a post at the side
    p.rod(o, V(0.8, 0, -0.2), V(0.8, 2.0, -0.2), 0.05, 6); p.rod(o, V(0.8, 2.0, -0.2), V(1.3, 2.0, -0.2), 0.04, 4)
    p.rod(X["iron"], V(1.25, 2.0, -0.2), V(1.25, 1.75, -0.2), 0.008, 3)
    p.rod(X["iron"], V(1.0, 1.75, -0.2), V(1.6, 1.75, -0.2), 0.015, 4)
    p.cyl(X["iron"], V(1.55, 1.5, -0.2), 0.05, 0.12, n=6); p.rod(X["iron"], V(1.05, 1.75, -0.2), V(1.05, 1.45, -0.2), 0.006, 3)
    p.cyl(X["iron"], V(1.05, 1.42, -0.2), 0.14, 0.03, n=10)

def store_rope(p, X):
    for (x, z, y, R_) in ((-0.3, 0.0, 0.0, 0.42), (0.45, 0.1, 0.0, 0.32), (-0.25, 0.0, 0.16, 0.36)):
        for k in range(3): p.torus(X["rope"], V(x, y + 0.03 + k * 0.05, z), R_ - k * 0.05, 0.035, n=14, k=5)
    p.rod(X["rope"], V(0.75, 0.04, 0.1), V(1.2, 0.03, 0.5), 0.035, 5)
    p.rod(X["iron"], V(-0.6, 0.0, 0.5), V(-0.2, 0.1, 0.6), 0.03, 5)                     # a grappling hook's shank
    for a in (0, 120, 240): p.rod(X["iron"], V(-0.6, 0.0, 0.5), V(-0.6 + 0.15 * math.cos(math.radians(a)), 0.12, 0.5 + 0.15 * math.sin(math.radians(a))), 0.02, 4)

def store_cart(p, X):
    """a porter's two-wheeled hand cart, a barrel and a crate on it"""
    o = X["oakDark"]
    for sx in (-1, 1):
        p.torus(X["oakDark"], V(sx * 0.62, 0.45, 0.1), 0.42, 0.04, n=14, k=4, rot=Matrix.Rotation(math.radians(90), 4, 'Z'))
        p.torus(X["iron"], V(sx * 0.62, 0.45, 0.1), 0.45, 0.015, n=14, k=4, rot=Matrix.Rotation(math.radians(90), 4, 'Z'))
        for k in range(6):
            a = math.radians(k * 30); p.rod(o, V(sx * 0.62, 0.45, 0.1), V(sx * 0.62, 0.45 + 0.42 * math.cos(a), 0.1 + 0.42 * math.sin(a)), 0.02, 4)
            p.rod(o, V(sx * 0.62, 0.45, 0.1), V(sx * 0.62, 0.45 - 0.42 * math.cos(a), 0.1 - 0.42 * math.sin(a)), 0.02, 4)
    p.rod(X["iron"], V(-0.7, 0.45, 0.1), V(0.7, 0.45, 0.1), 0.03, 6)
    planks_top(p, X["plankWorn"], V(0, 0.62, -0.1), 1.1, 1.4, 0.05, 4, along_x=False)
    for sx in (-1, 1):
        p.box(o, V(sx * 0.52, 0.66, -0.4), (0.06, 0.12, 2.0))
        p.rod(o, V(sx * 0.42, 0.66, -1.4), V(sx * 0.42, 0.3, -1.95), 0.03, 5)
    q = P("_tmp"); barrel(q, X, 0.7, 0.26, "oak"); q.bm.transform(MB @ Matrix.Translation((-0.22, 0.65, 0.2)) @ MB.inverted()); p_merge(p, q)
    q = P("_tmp"); crate(q, X, 0.5, "pine"); q.bm.transform(MB @ Matrix.Translation((0.25, 0.65, -0.3)) @ R(10) @ MB.inverted()); p_merge(p, q)

# ------------------------------------------------------------------ the Smithy

def smith_forge(p, X):
    """the forge: a brick hearth, glowing coals, a hood and chimney, the great leather bellows at the side"""
    p.box(X["brickSoot"], V(0, 0.42, 0), (1.8, 0.84, 1.2))
    p.box(X["stoneDark"], V(0, 0.88, 0), (1.9, 0.08, 1.3))
    p.box(X["coal"], V(0, 0.93, 0.1), (1.0, 0.05, 0.7))
    p.ball(X["ember"], V(0, 0.95, 0.1), (0.38, 0.06, 0.25), sub=1)
    for (x, z) in ((-0.2, 0.0), (0.15, 0.2), (0.05, -0.1)): p.cyl(X["flame"], V(x, 0.95, 0.1 + z), 0.06, 0.2, n=5, r2=0.0)
    p.add(X["brickSoot"], [V(-1.0, 1.8, 0.65), V(1.0, 1.8, 0.65), V(1.0, 1.8, -0.6), V(-1.0, 1.8, -0.6), V(-0.4, 2.8, 0.1), V(0.4, 2.8, 0.1), V(0.4, 2.8, -0.5), V(-0.4, 2.8, -0.5)],
          [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)])
    p.box(X["brickSoot"], V(0, 3.7, -0.2), (0.8, 1.8, 0.6))
    for sx in (-1, 1): p.box(X["iron"], V(sx * 0.95, 1.35, 0.6), (0.06, 0.9, 0.06))
    # the bellows
    p.add(X["leather"], [V(1.1, 0.75, -0.3), V(1.1, 0.75, 0.5), V(1.6, 0.75, 0.6), V(1.6, 0.75, -0.4), V(1.1, 1.05, -0.3), V(1.1, 0.95, 0.5), V(1.6, 1.05, 0.6), V(1.6, 1.25, -0.4)],
          [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])
    p.box(X["oakDark"], V(1.35, 1.26, 0.1), (0.6, 0.05, 1.1), rot=R(0, 0, 12)); p.box(X["oakDark"], V(1.35, 0.72, 0.1), (0.6, 0.05, 1.1))
    p.rod(X["oakDark"], V(1.35, 1.3, -0.45), V(1.35, 1.6, -0.8), 0.03, 4)
    p.rod(X["iron"], V(1.1, 0.88, 0.55), V(0.6, 0.92, 0.3), 0.04, 6)
    p.rod(X["iron"], V(-0.6, 0.98, 0.5), V(-0.1, 1.0, 0.2), 0.012, 4)                     # tongs in the fire
    p.rod(X["iron"], V(-0.6, 0.98, 0.5), V(-0.1, 0.97, 0.25), 0.012, 4)

def smith_anvil(p, X):
    p.cyl(X["oakDark"], V(0, 0, 0), 0.32, 0.55, n=10, r2=0.28)
    p.box(X["iron"], V(0, 0.62, 0), (0.24, 0.14, 0.3)); p.box(X["iron"], V(0, 0.72, 0), (0.18, 0.1, 0.22))
    p.box(X["iron"], V(0, 0.84, 0), (0.62, 0.14, 0.2), bev=0.01)
    p.add(X["iron"], [V(0.31, 0.77, -0.08), V(0.31, 0.77, 0.08), V(0.31, 0.91, 0.08), V(0.31, 0.91, -0.08), V(0.55, 0.9, 0.0)],
          [(0, 1, 2, 3), (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)])
    p.box(X["oak"], V(-0.15, 0.94, 0.04), (0.04, 0.04, 0.32)); p.box(X["iron"], V(-0.15, 0.95, -0.12), (0.1, 0.06, 0.06))   # a hammer

def smith_quench(p, X):
    p.box(X["oakDark"], V(0, 0.05, 0), (1.3, 0.1, 0.55))
    for z in (-0.25, 0.25): p.box(X["oakDark"], V(0, 0.32, z), (1.3, 0.64, 0.06))
    for x in (-0.6, 0.6):
        p.box(X["iron"], V(x, 0.32, 0), (0.05, 0.66, 0.57))
    p.box(X["water"], V(0, 0.6, 0), (1.18, 0.02, 0.45))
    p.ball(X["cream"], V(-0.3, 0.68, 0.0), (0.18, 0.06, 0.14), sub=0)                   # a puff of steam
    p.rod(X["iron"], V(0.3, 0.6, 0.0), V(0.5, 0.95, -0.25), 0.012, 4)

def smith_blade_rack(p, X):
    """blades and tools on a wall rack: swords, a mattock, a scythe blade, tongs"""
    p.box(X["oakDark"], V(0, 1.4, -0.06), (1.8, 0.08, 0.1)); p.box(X["oakDark"], V(0, 0.4, -0.06), (1.8, 0.08, 0.14))
    for k in range(6):
        x = -0.75 + k * 0.3
        p.box(X["steel"], V(x, 1.15, 0.0), (0.05, 0.85, 0.01)); p.box(X["iron"], V(x, 1.6, 0.0), (0.18, 0.03, 0.04))
        p.rod(X["leather"], V(x, 1.62, 0), V(x, 1.8, 0), 0.018, 4); p.ball(X["iron"], V(x, 1.82, 0), 0.025, sub=0)
    for (x, m) in ((-0.3, "iron"), (0.4, "iron")): p.rod(X[m], V(x, 1.95, -0.02), V(x + 0.25, 2.5, -0.02), 0.012, 4)

def smith_shoe_rack(p, X):
    """horseshoes on pegs, nails in a box, hammers and files hung up"""
    p.box(X["oakDark"], V(0, 1.6, -0.06), (1.4, 0.9, 0.04))
    for r in range(3):
        for c in range(5):
            x, y = -0.5 + c * 0.25, 1.95 - r * 0.3
            p.rod(X["oakDark"], V(x, y, -0.04), V(x, y + 0.01, 0.06), 0.01, 3)
            for k in range(7):
                a0, a1 = math.radians(200 + k * 20), math.radians(220 + k * 20)
                p.rod(X["iron"], V(x + 0.07 * math.cos(a0), y - 0.08 + 0.08 * math.sin(a0) + 0.08, 0.04), V(x + 0.07 * math.cos(a1), y - 0.08 + 0.08 * math.sin(a1) + 0.08, 0.04), 0.012, 4)
    p.box(X["oakDark"], V(0, 1.05, 0.05), (1.3, 0.05, 0.2))
    p.box(X["oak"], V(0.4, 1.12, 0.05), (0.2, 0.1, 0.15)); p.ball(X["iron"], V(0.4, 1.17, 0.05), (0.08, 0.02, 0.06), sub=0)

def smith_grindstone(p, X):
    o = X["oakDark"]
    for sx in (-1, 1):
        p.rod(o, V(sx * 0.3, 0, 0.3), V(sx * 0.3, 0.9, 0.0), 0.04, 5); p.rod(o, V(sx * 0.3, 0, -0.3), V(sx * 0.3, 0.9, 0.0), 0.04, 5)
    p.box(o, V(0, 0.4, 0), (0.7, 0.06, 0.06))
    p.cyl(X["stone"], V(-0.08, 0.9, 0), 0.38, 0.16, n=16, rot=Matrix.Rotation(math.radians(-90), 4, 'Z'))
    p.rod(X["iron"], V(-0.4, 0.9, 0), V(0.5, 0.9, 0), 0.025, 5)
    p.rod(X["iron"], V(0.5, 0.9, 0), V(0.5, 0.75, 0.2), 0.02, 4); p.rod(X["oak"], V(0.5, 0.75, 0.2), V(0.62, 0.75, 0.2), 0.025, 5)
    p.box(X["water"], V(-0.08, 0.6, 0), (0.18, 0.02, 0.4)); p.box(o, V(-0.08, 0.55, 0), (0.24, 0.1, 0.46))

# ------------------------------------------------------------------ the Adventurers' Guild hall

def guild_board(p, X):
    """the great quest board: a roofed oak board with the ranks' columns (E to S) and dozens of notices"""
    w = 3.4
    for sx in (-1, 1):
        p.box(X["oakDark"], V(sx * (w / 2 + 0.05), 1.3, -0.05), (0.16, 2.6, 0.16))
        p.box(X["oakDark"], V(sx * (w / 2 + 0.05), 0.06, -0.05), (0.3, 0.12, 0.5), bev=0.02)
    p.box(X["oak"], V(0, 1.6, -0.08), (w, 1.7, 0.06))
    p.box(X["oakDark"], V(0, 2.5, -0.05), (w + 0.4, 0.14, 0.2)); p.box(X["oakDark"], V(0, 0.7, -0.05), (w + 0.2, 0.1, 0.16))
    p.box(X["green"], V(0, 2.85, 0.05), (w + 0.6, 0.06, 0.65), rot=R(0, -25, 0))
    arch(p, X["oakDark"], V(0, 2.55, -0.06), 1.0, 0.6, 0.06)
    p.box(X["gold"], V(0, 2.7, -0.02), (0.36, 0.2, 0.02))
    cols = ("cream", "green", "blue", "purple", "red", "gold")
    for i, c in enumerate(cols):
        x = w / 2 - (i + 0.5) * w / 6          # E on the viewer's left (Unity +x is the viewer's left, facing the front)
        p.box(X[c], V(x, 2.36, -0.04), (w / 6 - 0.08, 0.14, 0.02))
        if i: p.box(X["oakDark"], V(w / 2 - i * w / 6, 1.55, -0.045), (0.03, 1.5, 0.02))
        rng = random.Random(90 + i)
        for k in range(max(1, 5 - i)):
            q = V(x + rng.uniform(-0.12, 0.12), 2.05 - k * 0.32 + rng.uniform(-0.04, 0.04), -0.045)
            p.box(X["paper"] if k % 3 else X["cream"], q, (0.32, 0.26, 0.006), rot=R(0, 0, rng.uniform(-6, 6)))
            for j in range(3): p.box(X["ink"], q + V(0, 0.07 - j * 0.06, 0.005), (0.22, 0.014, 0.004))
            p.ball(X["red"], q + V(0, 0.11, 0.008), 0.012, sub=0)

def guild_desk(p, X):
    """the registration desk: a long carved counter, the Guild Ledger open on a stand, quill, rank seals, a lamp"""
    w = 3.6
    p.box(X["oakDark"], V(0, 0.55, 0), (w, 1.1, 0.7)); p.box(X["oak"], V(0, 1.13, 0.02), (w + 0.14, 0.07, 0.82), bev=0.02)
    for k in range(5):
        x = -w / 2 + (k + 0.5) * w / 5
        arch(p, X["oak"], V(x, 0.15, 0.355), 0.5, 0.82, 0.02)
    p.box(X["green"], V(0, 0.65, 0.37), (0.9, 0.7, 0.01)); p.box(X["gold"], V(0, 0.75, 0.375), (0.3, 0.3, 0.01))
    # the Guild Ledger: big, open on a sloped stand
    p.box(X["oakBlack"], V(-0.6, 1.24, 0.05), (0.7, 0.16, 0.5), rot=R(0, -15, 0))
    p.box(X["leather"], V(-0.6, 1.33, 0.05), (0.8, 0.05, 0.56), rot=R(0, -15, 0))
    for sx in (-1, 1): p.box(X["paper"], V(-0.6 + sx * 0.19, 1.37, 0.05), (0.36, 0.03, 0.5), rot=R(0, -15, sx * 4))
    p.cyl(X["ink"], V(-0.1, 1.165, -0.1), 0.04, 0.07, n=8); p.rod(X["cream"], V(-0.1, 1.23, -0.1), V(-0.02, 1.45, -0.02), 0.008, 4)
    for k, c in enumerate(("cream", "green", "blue", "purple", "red", "gold")):
        p.cyl(X[c], V(0.5 + k * 0.13, 1.165, 0.12), 0.045, 0.04, n=8)
    p.box(X["oakDark"], V(0.83, 1.18, -0.15), (0.84, 0.03, 0.2))
    p.cyl(X["brass"], V(1.5, 1.165, -0.1), 0.07, 0.03, n=8); candle(p, X, V(1.5, 1.195, -0.1), 0.24, 0.035)

def guild_map_table(p, X):
    """the map table: a heavy table under a big map of the realm, pins and markers, a compass and dividers"""
    o = X["oakDark"]
    p.box(X["oak"], V(0, 0.8, 0), (2.4, 0.08, 1.5), bev=0.02)
    for sx in (-1, 1):
        for sz in (-1, 1): p.cyl(o, V(sx * 1.05, 0, sz * 0.6), 0.08, 0.76, n=8, r2=0.06)
    p.box(o, V(0, 0.2, 0), (2.0, 0.06, 0.06))
    p.box(X["paper"], V(0, 0.845, 0), (2.1, 0.012, 1.3))
    rng = random.Random(15)
    for _ in range(8): p.box(X[rng.choice(["teal", "green", "dirt", "blue"])], V(rng.uniform(-0.9, 0.9), 0.852, rng.uniform(-0.5, 0.5)), (rng.uniform(0.15, 0.5), 0.004, rng.uniform(0.1, 0.35)), rot=R(rng.uniform(0, 180)))
    for _ in range(7): p.cyl(X[rng.choice(["red", "gold", "blue"])], V(rng.uniform(-0.9, 0.9), 0.85, rng.uniform(-0.5, 0.5)), 0.025, 0.06, n=6)
    p.cyl(X["brass"], V(0.85, 0.85, 0.45), 0.08, 0.03, n=10)
    p.rod(X["iron"], V(-0.8, 0.86, 0.4), V(-0.5, 0.86, 0.3), 0.006, 3); p.rod(X["iron"], V(-0.8, 0.86, 0.4), V(-0.55, 0.86, 0.5), 0.006, 3)
    candle(p, X, V(-0.9, 0.84, -0.5), 0.2, 0.035)

def guild_trophy_wall(p, X):
    """the trophy wall: a great claw, a wyvern's wing, a horn, a skull, each on a plaque with a brass plate"""
    p.box(X["oakDark"], V(0, 2.2, -0.07), (3.2, 1.8, 0.04))
    def plaque(x, y): p.box(X["oak"], V(x, y, -0.04), (0.7, 0.6, 0.04), bev=0.01); p.box(X["brass"], V(x, y - 0.24, -0.015), (0.3, 0.06, 0.01))
    plaque(-1.1, 2.6)
    for k in range(3): p.rod(X["horn"], V(-1.2 + k * 0.1, 2.75, 0.0), V(-1.05 + k * 0.12, 2.45, 0.12), 0.03, 5)         # a claw
    p.box(X["fur"], V(-1.1, 2.78, -0.01), (0.34, 0.12, 0.08))
    plaque(0.0, 2.7)
    p.ball(X["bone"], V(0, 2.75, 0.06), (0.2, 0.16, 0.18), sub=1); p.box(X["bone"], V(0, 2.62, 0.14), (0.24, 0.08, 0.2))  # a skull
    for sx in (-1, 1): p.ball(X["ink"], V(sx * 0.08, 2.78, 0.2), 0.04, sub=0)
    plaque(1.1, 2.6)
    p.rod(X["horn"], V(0.85, 2.55, 0.0), V(1.4, 2.8, 0.06), 0.06, 6); p.rod(X["horn"], V(1.4, 2.8, 0.06), V(1.48, 2.98, 0.04), 0.035, 5)
    # the wing across the bottom: leather between bone fingers
    base = V(-1.2, 1.7, -0.02)
    tips = [V(-0.4, 1.95, -0.02), V(0.3, 1.8, -0.02), V(1.0, 1.55, -0.02), V(1.4, 1.35, -0.02)]
    for t in tips: p.rod(X["bone"], base, t, 0.02, 4)
    for a, b in zip(tips, tips[1:]): p.add(X["purple"], [base + V(0, 0, 0.005), a + V(0, 0, 0.005), b + V(0, 0, 0.005)], [(0, 1, 2)])
    p.add(X["purple"], [base + V(0, 0, 0.005), V(-1.2, 1.4, -0.015), tips[-1] + V(0, 0, 0.005)], [(0, 1, 2)])

def guild_armchair(p, X):
    """a battered leather lounge chair by the hearth"""
    l = X["leather"]
    for sx in (-1, 1):
        for sz in (-1, 1): p.cyl(X["oakDark"], V(sx * 0.32, 0, sz * 0.3), 0.04, 0.16, n=6)
    p.box(l, V(0, 0.3, 0), (0.82, 0.28, 0.78), bev=0.06)
    p.box(l, V(0, 0.48, 0.06), (0.62, 0.1, 0.6), bev=0.04)
    p.box(l, V(0, 0.82, -0.33), (0.8, 0.8, 0.16), bev=0.07)
    for sx in (-1, 1): p.box(l, V(sx * 0.37, 0.6, 0.0), (0.14, 0.26, 0.74), bev=0.06)
    for sx in (-1, 1):
        for y in (0.6, 0.95): p.ball(X["brass"], V(sx * 0.3, y, -0.24), 0.015, sub=0)
    p.box(X["fur"], V(0.1, 0.56, 0.05), (0.5, 0.04, 0.5), rot=R(15), bev=0.02)

# ------------------------------------------------------------------ "Bones", the Rookery's dice den (2026-11-08)

DIE = 0.14   # a chunky die: big enough to read on the table screen

def bones_die(p, X):
    """one die, its middle at the origin + half a side up: 1 up (+y), 6 down, 2 front (+z), 5 back, 3 right (+x), 4 left"""
    h = DIE / 2; c = V(0, h, 0)
    p.box(X["bone"], c, (DIE, DIE, DIE), bev=0.018)
    r = DIE * 0.085; o = DIE * 0.26; f = h + 0.002
    def pips(normal, right, up, n):
        layout = {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (-1, 1), (1, -1), (1, 1)],
                  5: [(-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1)], 6: [(-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)]}[n]
        for a, b in layout:
            pt = c + normal * f + right * (a * o) + up * (b * o)
            p.ball(X["ink"] if n != 1 else X["red"], pt, (r if abs(normal.x) < 0.5 else r * 0.35, r if abs(normal.y) < 0.5 else r * 0.35, r if abs(normal.z) < 0.5 else r * 0.35), sub=1)
    pips(V(0, 1, 0), V(1, 0, 0), V(0, 0, 1), 1)
    pips(V(0, -1, 0), V(1, 0, 0), V(0, 0, 1), 6)
    pips(V(0, 0, 1), V(1, 0, 0), V(0, 1, 0), 2)
    pips(V(0, 0, -1), V(1, 0, 0), V(0, 1, 0), 5)
    pips(V(1, 0, 0), V(0, 0, 1), V(0, 1, 0), 3)
    pips(V(-1, 0, 0), V(0, 0, 1), V(0, 1, 0), 4)

def bones_table(p, X):
    """a low round gaming table: green felt in a raised oak rim, a chalk ring for the throw, an iron lamp hook"""
    p.cyl(X["oakDark"], V(0, 0, 0), 0.5, 0.08, n=10)
    p.cyl(X["oakDark"], V(0, 0.08, 0), 0.16, 0.5, n=10)
    p.cyl(X["oak"], V(0, 0.58, 0), 1.0, 0.08, n=20)
    p.cyl(X["green"], V(0, 0.66, 0), 0.9, 0.01, n=20)
    p.torus(X["oakDark"], V(0, 0.69, 0), 0.94, 0.05, n=24, k=6)
    p.torus(X["chalk"], V(0, 0.672, 0), 0.32, 0.008, n=20, k=3)
    for k in range(4):
        a = math.radians(45 + k * 90)
        p.box(X["oakBlack"], V(math.cos(a) * 0.3, 0.05, math.sin(a) * 0.3), (0.6, 0.06, 0.08), rot=R(-math.degrees(a)))

def bones_coins(p, X):
    """a stake on the felt: a short stack of gold coins and two or three spilled beside it (scaled tall for a big stake)"""
    for k in range(6): p.cyl(X["gold"], V(0.003 * (k % 2), 0.008 * k, 0.002 * (k % 3)), 0.03, 0.008, n=12)
    for (x, z) in ((0.06, 0.02), (-0.045, 0.05), (0.03, -0.06)): p.cyl(X["gold"], V(x, 0, z), 0.03, 0.007, n=12)

def bones_cup(p, X):
    """the dealer's leather dice cup"""
    p.cyl(X["leather"], V(0, 0, 0), 0.06, 0.14, n=12, r2=0.07)
    p.torus(X["oakDark"], V(0, 0.14, 0), 0.07, 0.008, n=12, k=4)

def bones_counter(p, X):
    """the boss's corner: a battered counter, the cashbox chained to it, a slate of debts, a bottle"""
    p.box(X["plankWorn"], V(0, 0.5, 0), (2.2, 1.0, 0.6))
    p.box(X["oakBlack"], V(0, 1.03, 0), (2.3, 0.06, 0.7))
    p.box(X["iron"], V(-0.5, 1.16, -0.05), (0.42, 0.22, 0.3), bev=0.02)
    p.rod(X["iron"], V(-0.3, 1.1, -0.05), V(-0.1, 1.06, 0.1), 0.012, 4)
    p.box(X["slate"], V(0.4, 1.4, -0.32), (0.7, 0.5, 0.03))
    for k in range(4): p.box(X["chalk"], V(0.25 + (k % 2) * 0.25, 1.52 - (k // 2) * 0.14, -0.3), (0.18, 0.02, 0.005))
    bottle(p, X, V(0.75, 1.06, 0.05), "glassBrown")
    for k in range(5): p.cyl(X["gold"], V(-0.1 + 0.03 * k, 1.06 + 0.008 * k, 0.15), 0.025, 0.008, n=8)

def bones_cellar_door(p, X):
    """the way down, out in the Rookery: slanted cellar doors in a stone frame, one thrown open on the steps, a lantern"""
    p.box(X["stoneDark"], V(0, 0.15, 0), (2.0, 0.3, 1.8))
    p.box(X["soot"], V(0, 0.31, 0.05), (1.5, 0.02, 1.4))   # the dark of the stairwell
    for k in range(3): p.box(X["stone"], V(0, 0.28 - k * 0.09, 0.4 - k * 0.3), (1.4, 0.06, 0.28))
    p.box(X["plankWorn"], V(-0.4, 0.45, -0.1), (0.72, 0.05, 1.5), rot=R(0, -18, 0))      # the shut leaf
    p.box(X["plankWorn"], V(0.82, 0.75, -0.1), (0.05, 0.72, 1.5), rot=R(0, 0, 8))         # the open leaf, thrown back
    for z in (-0.5, 0.3): p.box(X["iron"], V(-0.4, 0.49, z), (0.7, 0.02, 0.06), rot=R(0, -18, 0))
    p.rod(X["oakBlack"], V(1.15, 0, 0.7), V(1.15, 2.0, 0.7), 0.04, 6)
    p.rod(X["iron"], V(1.15, 1.9, 0.7), V(0.95, 1.9, 0.7), 0.015, 4)
    p.box(X["lantern"], V(0.95, 1.72, 0.7), (0.14, 0.2, 0.14))
    p.box(X["oakBlack"], V(-1.1, 0.9, -0.6), (0.06, 0.5, 0.4))                                # a painted sign: two dice
    for k in range(2): p.box(X["bone"], V(-1.06, 0.9, -0.7 + k * 0.2), (0.02, 0.12, 0.12))

# ------------------------------------------------------------------ the list

PIECES = [
    # the Vellmark base set
    ("VI_Chair", chair), ("VI_Table", table), ("VI_TableRound", table_round), ("VI_Bench", bench), ("VI_Stool", stool),
    ("VI_Candelabrum", candelabrum), ("VI_Chandelier", chandelier), ("VI_Shelf", shelf), ("VI_Rug", rug), ("VI_Barrel", barrel),
    ("VI_Crate", crate), ("VI_WallLamp", sconce_lamp),
    # the buildings' own
    ("VI_GullBarrelTable", gull_barrel_table), ("VI_GullBar", gull_bar), ("VI_GullHearth", gull_hearth), ("VI_GullNets", gull_nets), ("VI_GullLantern", gull_lantern),
    ("VI_AnchorBar", anchor_bar), ("VI_AnchorLongTable", anchor_long_table), ("VI_AnchorSpitHearth", anchor_spit_hearth), ("VI_AnchorKegRack", anchor_keg_rack),
    ("VI_BladeBar", blade_bar), ("VI_BladeTrophy", blade_trophy), ("VI_BladeWeaponRack", blade_weapon_rack), ("VI_BladeArmTable", blade_arm_table), ("VI_BladeNoticeBoard", blade_notice_board),
    ("VI_HotelDesk", hotel_desk), ("VI_HotelKeyBoard", hotel_key_board), ("VI_HotelArmchair", hotel_armchair), ("VI_HotelSofa", hotel_sofa), ("VI_HotelChandelier", hotel_chandelier),
    ("VI_HotelPortrait", hotel_portrait), ("VI_HotelPlant", hotel_plant), ("VI_HotelSideTable", hotel_side_table),
    ("VI_RestPallet", rest_pallet), ("VI_RestStove", rest_stove), ("VI_RestCage", rest_cage), ("VI_RestBucket", rest_bucket), ("VI_RestCrateTable", rest_crate_table),
    ("VI_CathPew", cath_pew), ("VI_CathAltar", cath_altar), ("VI_CathTideBell", cath_tide_bell), ("VI_CathFont", cath_font), ("VI_CathVotive", cath_votive), ("VI_CathLectern", cath_lectern),
    ("VI_HallCounter", hall_counter), ("VI_HallDesk", hall_desk), ("VI_HallLedgers", hall_ledgers), ("VI_HallQueue", hall_queue), ("VI_HallNotices", hall_notices),
    ("VI_CourtBench", court_bench), ("VI_CourtDock", court_dock), ("VI_CourtPublicBench", court_public_bench), ("VI_CourtScribeDesk", court_scribe_desk), ("VI_CourtWitness", court_witness),
    ("VI_StoreCrates", store_crates), ("VI_StoreSacks", store_sacks), ("VI_StoreHoist", store_hoist), ("VI_StoreTally", store_tally), ("VI_StoreRope", store_rope), ("VI_StoreCart", store_cart),
    ("VI_SmithForge", smith_forge), ("VI_SmithAnvil", smith_anvil), ("VI_SmithQuench", smith_quench), ("VI_SmithBladeRack", smith_blade_rack), ("VI_SmithShoeRack", smith_shoe_rack), ("VI_SmithGrindstone", smith_grindstone),
    ("VI_BonesDie", bones_die), ("VI_BonesTable", bones_table), ("VI_BonesCup", bones_cup), ("VI_BonesCoins", bones_coins), ("VI_BonesCounter", bones_counter), ("VI_BonesCellarDoor", bones_cellar_door),
    ("VI_GuildBoard", guild_board), ("VI_GuildDesk", guild_desk), ("VI_GuildMapTable", guild_map_table), ("VI_GuildTrophyWall", guild_trophy_wall), ("VI_GuildArmchair", guild_armchair),
]

def build_pieces(names=None):
    X = mats(); coll = collection("VI_Pieces")
    out = {}; errors = {}
    names = set(names) if names else None
    i = 0
    for name, fn in PIECES:
        if names and name not in names: continue
        try:
            p = P(name); fn(p, X); ob = p.build(coll)
            ob.location = ((i % 10) * -4.0, (i // 10) * 4.0, 0)     # a grid to look at
            out[name] = len(ob.data.polygons)
        except Exception as e:
            import traceback; errors[name] = traceback.format_exc()[-600:]
        i += 1
    return {"built": out, "errors": errors}

def export_pieces(names=None):
    for ob in list(bpy.data.collections["VI_Pieces"].objects):
        if names and ob.name not in names: continue
        loc = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(OUT, ob.name + ".fbx"))
        ob.location = loc
