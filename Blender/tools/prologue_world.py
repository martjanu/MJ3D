# The world prologue's flight scene (2026-11-02): the whole land of Aldane as one model, laid out as on the world map
# (Docs/Ashvale/ashvale-world-story.md "Map"; UI/WorldMap's places), its own model and not a copy of any chapter's scene.
# 800 m west to east (+X), 560 m south to north (+Y), the sea at Z = 0. Every place reads as itself:
#   the plains and the hero's lake with the cottage (NW of Ashvale), Ashvale in its ring wall, the Mossfang Hollow's hill,
#   the Greyspine in snow down the middle, the Sunscar's dunes and Sunwell's oasis (SW), the Pale Sea opening to the ocean
#   in the south with Saltreach's lighthouse on its west shore, Vellmark's red walls and spires on its east shore, the Pit
#   north of it, the Wildwood's pines in the east, the jungle canopy in the north, and the Crown Mere with the Capital's
#   island and its three walls (north, centre-right).
# Pieces (each an empty with its meshes, origin at the map's south-west corner so they line up):
#   PRW_Land      the ground: one height grid, a material per region (grass, meadow, sand, rock, snow, jungle, beach)
#   PRW_Water     the ocean and the Pale Sea, the lakes, the oasis
#   PRW_Forests   the plains' copses and the Wildwood's pines;   PRW_Jungle   the canopy's great crowns and palms
#   PRW_Towns     Ashvale, the cottage, the Hollow's mouth, Sunwell, Saltreach, Vellmark, the Pit
#   PRW_Capital   the island on the Crown Mere: three walls, the Keep's towers
#   PRW_Ship      a ship with a white sail (the game sails a few over the sea)
#   PRW_Marks     empties at every place (PRW_Mark_<Place>) for the game's camera
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/prologue_world.py -- build render export
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, noise

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Prologue"
SAVE = ROOT + r"\Blender\Prologue_World.blend"
W, D, CELL = 800.0, 560.0, 2.5

PLACES = {"Ashvale": (0.2, 0.66), "Cottage": (0.135, 0.735), "Lake": (0.15, 0.725), "Hollow": (0.27, 0.74), "Greyspine": (0.47, 0.66),
          "Sunscar": (0.22, 0.2), "Sunwell": (0.3, 0.24), "Saltreach": (0.545, 0.34), "PaleSea": (0.7, 0.28), "Vellmark": (0.87, 0.62),
          "Pit": (0.84, 0.75), "Wildwood": (0.92, 0.86), "Jungle": (0.5, 0.9), "CrownMere": (0.7, 0.88), "Capital": (0.7, 0.88)}
def P(name): u, v = PLACES[name]; return Vector((u * W, v * D, 0))

def matsW():
    return dict(grass=mat("PW_Grass", (0.36, 0.52, 0.24), 0.95), meadow=mat("PW_Meadow", (0.48, 0.6, 0.28), 0.95),
                sand=mat("PW_Sand", (0.86, 0.72, 0.46), 0.95), beach=mat("PW_Beach", (0.9, 0.82, 0.62), 0.95),
                rock=mat("PW_Rock", (0.3, 0.29, 0.3), 0.9), snow=mat("PW_Snow", (0.93, 0.94, 0.97), 0.8),
                jungle=mat("PW_JungleFloor", (0.18, 0.34, 0.15), 0.95), pine=mat("PW_Pine", (0.16, 0.32, 0.2), 0.9),
                leaf=mat("PW_Leaf", (0.3, 0.5, 0.2), 0.9), canopy=mat("PW_Canopy", (0.2, 0.44, 0.16), 0.9), canopy2=mat("PW_Canopy2", (0.28, 0.5, 0.18), 0.9),
                trunk=mat("PW_Trunk", (0.36, 0.25, 0.15), 0.9), sea=mat("PW_Sea", (0.12, 0.3, 0.46), 0.15), deep=mat("PW_Ocean", (0.08, 0.2, 0.36), 0.15),
                lake=mat("PW_Lake", (0.18, 0.38, 0.46), 0.35), brick=mat("PW_Brick", (0.55, 0.22, 0.16), 0.85), slate=mat("PW_Slate", (0.22, 0.24, 0.3), 0.8),
                roofred=mat("PW_RoofRed", (0.62, 0.26, 0.18), 0.8), thatch=mat("PW_Thatch", (0.7, 0.58, 0.32), 0.9), wall=mat("PW_Plaster", (0.86, 0.82, 0.72), 0.9),
                stone=mat("PW_Stone", (0.7, 0.68, 0.64), 0.85), adobe=mat("PW_Adobe", (0.84, 0.68, 0.46), 0.9), white=mat("PW_White", (0.94, 0.93, 0.9), 0.8),
                red=mat("PW_Red", (0.7, 0.14, 0.12), 0.8), gold=mat("W11_Gold", (1.0, 0.76, 0.3), 0.3, 0.95), dark=mat("PW_Dark", (0.04, 0.04, 0.05), 1.0),
                lamp=mat("PW_Lamp", (1.0, 0.85, 0.5), 0.5, 0.0, emit=(1.0, 0.8, 0.4)), sail=mat("PW_Sail", (0.95, 0.93, 0.86), 0.9), hull=mat("PW_Hull", (0.36, 0.22, 0.12), 0.85))

# ---------------------------------------------------------------- the ground's shape

def smooth(a, b, x): t = max(0.0, min(1.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def ell(u, v, cu, cv, ru, rv): return ((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2

def water_at(u, v):
    """< 0 inside water: the Pale Sea (an oval open to the ocean in the south), the ocean round the edges, the lakes"""
    n = noise.noise(Vector((u * 9, v * 9, 1.3))) * 0.12
    sea = ell(u, v, 0.7, 0.26, 0.17, 0.27) - 1 + n
    mouth = ell(u, v, 0.72, 0.0, 0.2, 0.12) - 1 + n
    edge = min(u, 1 - u, v * 1.6, 1 - v) - 0.035 - noise.noise(Vector((u * 7, v * 7, 4.2))) * 0.02
    lakes = min(ell(u, v, 0.15, 0.725, 0.028, 0.04), ell(u, v, 0.7, 0.88, 0.075, 0.09)) - 1
    oasis = ell(u, v, 0.3, 0.235, 0.008, 0.011) - 1
    return min(sea, mouth, edge * 12, lakes, oasis)

def mountain(u, v):
    """the Greyspine: a ridge running from the south-west to the north-east through the middle"""
    d = abs((v - 0.66) - (u - 0.47) * 0.9 + noise.noise(Vector((u * 8, v * 8, 6.1))) * 0.025) / 0.13
    along = smooth(0.3, 0.38, u) * (1 - smooth(0.6, 0.66, u))
    m = max(0.0, 1 - d) * along
    ridged = 1 - abs(noise.noise(Vector((u * 14, v * 14, 2.0))))
    return m * (22 + 48 * ridged ** 2)

def desert(u, v):
    d = math.sqrt(ell(u, v, 0.2, 0.17, 0.25, 0.26)) + noise.noise(Vector((u * 6, v * 6, 3.3))) * 0.18
    return 1 - smooth(0.85, 1.0, d)
def jungle(u, v): return 1 - smooth(0.08, 0.15, math.sqrt(ell(u, v, 0.5, 0.92, 1, 0.7)))
def wildwood(u, v): return 1 - smooth(0.07, 0.14, math.sqrt(ell(u, v, 0.92, 0.86, 1, 0.8)))

def height(u, v):
    w = water_at(u, v)
    if w < 0: return max(-3.0, w * 10)
    h = 1.2 + 4 * (noise.noise(Vector((u * 5, v * 5, 0.0))) * 0.5 + 0.5) * smooth(0.0, 0.25, w)
    h += mountain(u, v)
    dz = desert(u, v)
    if dz > 0: h += dz * (2.5 + 2.5 * math.sin(u * 160 + math.sin(v * 40) * 2) + 2 * noise.noise(Vector((u * 30, v * 30, 7))))
    if ell(u, v, 0.27, 0.74, 0.025, 0.035) < 1: h += 9 * (1 - ell(u, v, 0.27, 0.74, 0.025, 0.035))      # the Hollow's hill
    return h * smooth(0.0, 0.05, w)

def ground_mat(u, v, h, w):
    near_lake = min(ell(u, v, 0.15, 0.725, 0.028, 0.04), ell(u, v, 0.7, 0.88, 0.075, 0.09), ell(u, v, 0.3, 0.235, 0.008, 0.011)) < 2.2
    if w < 0.04 and h < 2.2 and not near_lake: return "beach"
    if h > 46: return "snow"
    if mountain(u, v) > 10 or h > 22: return "rock"
    if desert(u, v) > 0.5: return "sand"
    if jungle(u, v) > 0.4: return "jungle"
    if noise.noise(Vector((u * 8, v * 8, 5))) > 0.25: return "meadow"
    return "grass"

def land(M, coll):
    r = root("PRW_Land", coll, Vector((0, 0, 0)))
    nx, ny = int(W / CELL), int(D / CELL)
    bm = bmesh.new()
    names = ["grass", "meadow", "sand", "beach", "rock", "snow", "jungle"]; index = {n: i for i, n in enumerate(names)}
    vs = [[bm.verts.new((i * CELL, j * CELL, height(i / nx, j / ny))) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            u, v = (i + 0.5) / nx, (j + 0.5) / ny
            f = bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
            f.material_index = index[ground_mat(u, v, sum(x.co.z for x in f.verts) / 4, water_at(u, v))]; f.smooth = True
    me = bpy.data.meshes.new("PRW_Land"); bm.to_mesh(me); bm.free()
    for n in names: me.materials.append(M[n])
    o = bpy.data.objects.new("PRW_LandMesh", me); coll.objects.link(o); o.parent = r
    return r

# ---------------------------------------------------------------- water, forests, towns

def disc(m, mt, c, rx, ry, n=48):
    vs = [m.bm.verts.new(c + Vector((math.cos(2 * math.pi * k / n) * rx, math.sin(2 * math.pi * k / n) * ry, 0))) for k in range(n)]
    f = m.bm.faces.new(vs); f.material_index = m._mi(mt)

def water(M, coll):
    r = root("PRW_Water", coll, Vector((0, 0, 0)))
    m = Mesh("PRW_WaterMesh")
    m.box(M["deep"], Vector((W / 2, D / 2, -0.6)), (W + 400, D + 400, 0.4))
    m.box(M["sea"], Vector((P("PaleSea").x, P("PaleSea").y - 40, 0.0)), (300, 360, 0.2))
    for c, rr in (("Lake", (0.028 * W, 0.04 * D)), ("CrownMere", (0.075 * W, 0.09 * D))): disc(m, M["lake"], P(c) + Vector((0, 0, -0.05)), rr[0] + 1.5, rr[1] + 1.5)
    m.box(M["lake"], P("Sunwell") + Vector((0, -6, 0.4)), (18, 18, 0.2))
    m.build(r, Vector((0, 0, 0)), coll); return r

def on_ground(x, y): return height(x / W, y / D)

def blob(m, mt, c, r, seg=(8, 5)):
    """a quick low-poly ellipsoid made straight from vertices (Mesh.ellipsoid's bmesh op slows down as the mesh grows)"""
    u, v = seg; bm = m.bm
    top = bm.verts.new(c + Vector((0, 0, r[2]))); bot = bm.verts.new(c - Vector((0, 0, r[2])))
    rings = []
    for j in range(1, v):
        a = math.pi * j / v
        rings.append([bm.verts.new(c + Vector((math.cos(2 * math.pi * k / u) * math.sin(a) * r[0], math.sin(2 * math.pi * k / u) * math.sin(a) * r[1], math.cos(a) * r[2]))) for k in range(u)])
    k_ = m._mi(mt); fs = []
    for k in range(u):
        n = (k + 1) % u
        fs.append(bm.faces.new((top, rings[0][k], rings[0][n])))
        fs.append(bm.faces.new((bot, rings[-1][n], rings[-1][k])))
        for j in range(len(rings) - 1): fs.append(bm.faces.new((rings[j][k], rings[j + 1][k], rings[j + 1][n], rings[j][n])))
    for f in fs: f.material_index = k_; f.smooth = True

def tree_round(m, M, p, s):
    m.tube(M["trunk"], [p, p + Vector((0, 0, 2.2 * s))], [0.35 * s, 0.25 * s], n=5)
    blob(m, M["leaf"], p + Vector((0, 0, 3.6 * s)), (1.8 * s, 1.8 * s, 1.7 * s), seg=(7, 5))

def tree_pine(m, M, p, s):
    m.tube(M["trunk"], [p, p + Vector((0, 0, 1.2 * s))], [0.3 * s, 0.25 * s], n=5)
    m.cone(M["pine"], p + Vector((0, 0, 1.0 * s)), p + Vector((0, 0, 5.4 * s)), 1.7 * s, 6)
    m.cone(M["pine"], p + Vector((0, 0, 3.0 * s)), p + Vector((0, 0, 6.6 * s)), 1.2 * s, 6)

def forests(M, coll):
    r = root("PRW_Forests", coll, Vector((0, 0, 0)))
    m = Mesh("PRW_ForestMesh"); rnd = random.Random(7)
    for k in range(9000):
        u, v = rnd.random(), rnd.random()
        if water_at(u, v) < 0.08 or desert(u, v) > 0.2 or jungle(u, v) > 0.2 or mountain(u, v) > 18: continue
        ww = wildwood(u, v)
        copse = noise.noise(Vector((u * 12, v * 12, 9))) > 0.18
        near_town = min((Vector((u * W, v * D, 0)) - P(t)).length for t in ("Ashvale", "Vellmark", "Cottage", "Saltreach", "Pit")) < 30
        if near_town: continue
        if ww > 0.3 and rnd.random() < 0.85: tree_pine(m, M, Vector((u * W, v * D, on_ground(u * W, v * D) - 0.3)), 0.8 + rnd.random() * 0.6)
        elif mountain(u, v) > 2 and rnd.random() < 0.5: tree_pine(m, M, Vector((u * W, v * D, on_ground(u * W, v * D) - 0.3)), 0.6 + rnd.random() * 0.4)
        elif copse and rnd.random() < 0.6: tree_round(m, M, Vector((u * W, v * D, on_ground(u * W, v * D) - 0.3)), 0.7 + rnd.random() * 0.6)
    m.build(r, Vector((0, 0, 0)), coll); return r

def jungle_trees(M, coll):
    r = root("PRW_Jungle", coll, Vector((0, 0, 0)))
    m = Mesh("PRW_JungleMesh"); rnd = random.Random(11)
    for k in range(7000):
        u, v = 0.36 + rnd.random() * 0.28, 0.78 + rnd.random() * 0.22
        if jungle(u, v) < 0.35 or water_at(u, v) < 0.03: continue
        p = Vector((u * W, v * D, on_ground(u * W, v * D) - 0.3)); s = 1.2 + rnd.random() * 1.2
        m.tube(M["trunk"], [p, p + Vector((0, 0, 7 * s))], [0.45 * s, 0.3 * s], n=5)
        blob(m, M["canopy"] if k % 3 else M["canopy2"], p + Vector((0, 0, 7.6 * s)), (3.2 * s, 3.2 * s, 1.3 * s), seg=(9, 4))
    # palms round the oasis
    for k in range(10):
        a = 2 * math.pi * k / 10; p = P("Sunwell") + Vector((14 * math.cos(a), -6 + 14 * math.sin(a), 0)); p.z = on_ground(p.x, p.y)
        m.tube(M["trunk"], [p, p + Vector((0.6, 0, 4.0))], [0.25, 0.18], n=5)
        for f in range(5):
            b = 2 * math.pi * f / 5
            m.cone(M["canopy2"], p + Vector((0.6, 0, 4.0)), p + Vector((0.6 + 2.2 * math.cos(b), 2.2 * math.sin(b), 3.2)), 0.45, 3)
    m.build(r, Vector((0, 0, 0)), coll); return r

def house(m, M, p, yaw, w, d, h, walls, roof):
    R = yaw
    m.box(M[walls], p + Vector((0, 0, h / 2)), (w, d, h), rot=(0, 0, R))
    m.cone(M[roof], p + Vector((0, 0, h)), p + Vector((0, 0, h + h * 0.8)), max(w, d) * 0.72, 4)

def ring_wall(m, M, c, rad, h, mat_, towers=8, gate=True):
    n = 40
    pts = [c + Vector((rad * math.cos(2 * math.pi * k / n), rad * math.sin(2 * math.pi * k / n), h / 2)) for k in range(n + 1)]
    for k in range(n):
        if gate and k == n // 4 * 3: continue
        a, b = pts[k], pts[k + 1]; mid = (a + b) / 2; L = (b - a).length
        m.box(M[mat_], mid, (L + 0.2, 1.0, h), rot=(0, 0, math.degrees(math.atan2(b.y - a.y, b.x - a.x))))
    for k in range(towers):
        a = 2 * math.pi * k / towers; p = c + Vector((rad * math.cos(a), rad * math.sin(a), 0))
        m.tube(M[mat_], [p, p + Vector((0, 0, h * 1.5))], [1.6, 1.5], n=8)
        m.cone(M["slate"], p + Vector((0, 0, h * 1.5)), p + Vector((0, 0, h * 1.5 + 2.6)), 1.9, 8)

def towns(M, coll):
    r = root("PRW_Towns", coll, Vector((0, 0, 0)))
    m = Mesh("PRW_TownMesh"); rnd = random.Random(3)
    def g(p): return Vector((p.x, p.y, on_ground(p.x, p.y)))
    # Ashvale: a village in a stone ring wall
    a = g(P("Ashvale"))
    ring_wall(m, M, a, 16, 2.2, "stone", towers=6)
    for k in range(18):
        ang = rnd.random() * 2 * math.pi; rr = 3 + rnd.random() * 10
        house(m, M, a + Vector((rr * math.cos(ang), rr * math.sin(ang), 0)), rnd.random() * 90, 2.6, 2.2, 1.8, "wall", "thatch" if k % 3 else "roofred")
    m.tube(M["stone"], [a + Vector((0, 4, 0)), a + Vector((0, 4, 6))], [1.0, 0.9], n=8); m.cone(M["roofred"], a + Vector((0, 4, 6)), a + Vector((0, 4, 8.5)), 1.3, 8)
    # the cottage by the lake, a barn, a fence line
    c = g(P("Cottage")); house(m, M, c, 20, 2.4, 2.0, 1.6, "trunk", "thatch"); house(m, M, c + Vector((4, -2, 0)), 20, 2.0, 2.6, 1.6, "trunk", "thatch")
    # the Hollow's mouth: a dark cave in the hill's south face
    hpos = P("Hollow") + Vector((0, -18, 0)); hpos = g(hpos); m.ellipsoid(M["dark"], hpos + Vector((0, 0, 1.5)), (3.0, 1.2, 2.4), seg=(12, 6))
    # Sunwell: flat-roofed adobe round the oasis, a temple step
    s = g(P("Sunwell"))
    for k in range(16):
        ang = 2 * math.pi * k / 16 + rnd.random() * 0.2; rr = 22 + rnd.random() * 8
        p = s + Vector((rr * math.cos(ang), -6 + rr * math.sin(ang), 0)); p.z = on_ground(p.x, p.y)
        m.box(M["adobe"], p + Vector((0, 0, 1.2)), (3.2, 3.0, 2.4), rot=(0, 0, math.degrees(ang)))
    for k, sz in enumerate((14, 10, 6)): m.box(M["adobe"], s + Vector((0, 26, 1.2 + k * 2.4)), (sz, sz, 2.4))
    # Saltreach: a red-and-white lighthouse on the point, a few houses on the quay
    l = g(P("Saltreach"))
    for k in range(5): m.tube(M["white"] if k % 2 == 0 else M["red"], [l + Vector((0, 0, k * 3)), l + Vector((0, 0, k * 3 + 3))], [1.6 - k * 0.12, 1.5 - k * 0.12], n=12)
    m.ellipsoid(M["lamp"], l + Vector((0, 0, 16.2)), (1.0, 1.0, 1.0), seg=(10, 6)); m.cone(M["red"], l + Vector((0, 0, 17)), l + Vector((0, 0, 19)), 1.3, 10)
    for k in range(6): house(m, M, g(l + Vector((-8 - (k % 3) * 4, -6 + (k // 3) * 6, 0))), 10, 2.4, 2.2, 1.8, "wall", "slate")
    # Vellmark: a big walled gothic city of red brick, cathedral spires, a harbour mole
    v = g(P("Vellmark"))
    ring_wall(m, M, v, 34, 4.0, "brick", towers=12, gate=False)
    for k in range(120):
        ang = rnd.random() * 2 * math.pi; rr = 4 + rnd.random() * 28
        p = v + Vector((rr * math.cos(ang), rr * math.sin(ang), 0))
        house(m, M, p, rnd.random() * 90, 2.6 + rnd.random(), 2.6, 3.0 + rnd.random() * 2.4, "brick", "slate")
    for k, off in enumerate((Vector((0, 0, 0)), Vector((10, 8, 0)), Vector((-9, 6, 0)))):
        q = v + off; m.box(M["stone"], q + Vector((0, 0, 4)), (5, 9, 8))
        for s2 in (-1, 1): m.tube(M["stone"], [q + Vector((s2 * 2, -4, 0)), q + Vector((s2 * 2, -4, 13))], [1.0, 0.9], n=8); m.cone(M["slate"], q + Vector((s2 * 2, -4, 13)), q + Vector((s2 * 2, -4, 19)), 1.1, 8)
    m.box(M["stone"], v + Vector((-40, -18, 0.8)), (26, 3, 1.6), rot=(0, 0, 20))
    # the Pit: a black round shaft in a ring of grey stone, north of Vellmark
    p_ = g(P("Pit")); m.tube(M["rock"], [p_, p_ + Vector((0, 0, 1.0))], [9, 8.5], n=24, cap=False); m.ellipsoid(M["dark"], p_ + Vector((0, 0, 0.6)), (8, 8, 0.2), seg=(24, 3))
    m.build(r, Vector((0, 0, 0)), coll); return r

def capital(M, coll):
    r = root("PRW_Capital", coll, Vector((0, 0, 0)))
    m = Mesh("PRW_CapitalMesh")
    c = P("Capital")
    m.tube(M["rock"], [c + Vector((0, 0, -1)), c + Vector((0, 0, 1.6))], [24, 22], n=32)          # the island
    m.ellipsoid(M["grass"], c + Vector((0, 0, 1.6)), (22, 22, 0.6), seg=(32, 4))
    for rad, h in ((20, 4.5), (14, 5.5), (8, 6.5)): ring_wall(m, M, c + Vector((0, 0, 1.6)), rad, h, "stone", towers=10 if rad > 10 else 6)
    k_ = c + Vector((0, 0, 1.6))
    m.box(M["stone"], k_ + Vector((0, 0, 7)), (8, 8, 14))                                           # the Keep
    for s1 in (-1, 1):
        for s2 in (-1, 1):
            q = k_ + Vector((s1 * 4, s2 * 4, 0))
            m.tube(M["stone"], [q, q + Vector((0, 0, 18))], [1.6, 1.4], n=10); m.cone(M["gold"], q + Vector((0, 0, 18)), q + Vector((0, 0, 23)), 1.8, 10)
    m.tube(M["stone"], [k_, k_ + Vector((0, 0, 26))], [2.4, 2.0], n=12); m.cone(M["gold"], k_ + Vector((0, 0, 26)), k_ + Vector((0, 0, 33)), 2.6, 12)
    m.box(M["stone"], c + Vector((0, -38, 0.6)), (4, 30, 1.2))                                       # the causeway from the south shore
    m.build(r, Vector((0, 0, 0)), coll); return r

def ship(M, coll, at):
    r = root("PRW_Ship", coll, at)
    m = Mesh("PRW_ShipMesh")
    m.box(M["hull"], at + Vector((0, 0, 0.6)), (2.0, 7.0, 1.2))
    m.cone(M["hull"], at + Vector((0, 3.5, 0.6)), at + Vector((0, 5.2, 0.9)), 1.0, 4)
    m.tube(M["trunk"], [at + Vector((0, 0, 1.2)), at + Vector((0, 0, 8.0))], [0.12, 0.1], n=6)
    m.box(M["sail"], at + Vector((0, -0.1, 5.0)), (3.8, 0.1, 4.6))
    m.box(M["red"], at + Vector((0, 0, 8.2)), (0.04, 0.9, 0.4))
    m.build(r, at, coll); return r

def marks(coll):
    r = root("PRW_Marks", coll, Vector((0, 0, 0)))
    for n in PLACES:
        e = bpy.data.objects.new("PRW_Mark_" + n, None); coll.objects.link(e); e.parent = r
        p = P(n); e.location = (p.x, p.y, max(0.0, on_ground(p.x, p.y)))
    return r

NAMES = ("PRW_Land", "PRW_Water", "PRW_Forests", "PRW_Jungle", "PRW_Towns", "PRW_Capital", "PRW_Ship", "PRW_Marks")

def buildW():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    coll = collection("C_PrologueWorld"); M = matsW()
    land(M, coll); water(M, coll); forests(M, coll); jungle_trees(M, coll); towns(M, coll); capital(M, coll)
    ship(M, coll, Vector((W * 0.68, D * 0.22, 0.0))); marks(coll)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def renderW():
    """an overview from above and close looks at the places: Blender/previews/prologue_world_*.png"""
    sc = bpy.context.scene
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.52, 0.66, 1); sc.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
    keep = set(o.name for o in bpy.data.objects["PRW_Land"].users_collection[0].all_objects)
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o.name not in keep
    sun = bpy.data.objects.get("PRW_Sun")
    if sun is None:
        ld = bpy.data.lights.new("PRW_Sun", 'SUN'); ld.energy = 2.2; sun = bpy.data.objects.new("PRW_Sun", ld); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    cam = bpy.data.objects.get("PreviewCam"); sc.camera = cam; cam.data.lens = 35; cam.data.clip_end = 3000
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    views = {"overview": (Vector((W / 2, -260, 620)), Vector((W / 2, D * 0.5, 0)))}
    for n, off in (("Lake", (-30, -60, 30)), ("Greyspine", (-60, -110, 70)), ("Sunscar", (0, -90, 45)), ("PaleSea", (-80, -60, 40)),
                   ("Vellmark", (-60, -50, 34)), ("Jungle", (-40, -70, 50)), ("Capital", (-50, -70, 45))):
        t = P(n); t.z = max(0, on_ground(t.x, t.y)); views[n] = (t + Vector(off), t)
    out = []
    for tag, (pos, look) in views.items():
        cam.location = pos; cam.rotation_euler = (look - pos).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "prologue_world_" + tag + ".png"); bpy.ops.render.render(write_still=True); out.append(sc.render.filepath)
    return out

def exportW():
    os.makedirs(OUT, exist_ok=True)
    for name in NAMES:
        r = bpy.data.objects[name]
        keepl = r.location.copy()
        if name == "PRW_Ship": r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keepl

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: buildW()
    if "render" in args: renderW()
    if "export" in args: exportW()
