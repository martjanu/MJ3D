# Sunwell's points of interest (Chapter II desert), same method as remesh_pieces.py (2026-10-27): every mesh is
# authored in the unit space of the Unity shape it replaces, so the scene objects keep their transforms, colliders and
# colours (slot 0). The Far Oasis (rim rocks, reeds), Sunwell village (the wall, stalls, totems, kiva, braziers, the
# coast-road banners and lamps) and the Temple of the Sun (base, hall, roof, columns, doors, sun disc, steps).
# Run in Blender: exec(open(path).read()); build_sunwell(); export_all(folder, "Sunwell")
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\remesh_pieces.py").read())

def prism_on(u, m, pts, a0, a1, axis="z"):
    """an outline extruded along an axis: axis z takes (x, y), x takes (z, y), y takes (x, z)"""
    bm = u.bm
    def P(p, a):
        if axis == "z": return (p[0], p[1], a)
        if axis == "x": return (a, p[1], p[0])
        return (p[0], a, p[1])
    A = [bm.verts.new(P(p, a0)) for p in pts]; B = [bm.verts.new(P(p, a1)) for p in pts]
    bm.faces.new(A[::-1]); bm.faces.new(B)
    for k in range(len(pts)):
        j = (k + 1) % len(pts); bm.faces.new((A[k], A[j], B[j], B[k]))
    u.tag(A + B, m)

def log(u, m, axis, a0, a1, c1, c2, r1, r2, n=8):
    """a round bar along x (centre y=c1, z=c2), z (x=c1, y=c2) or y (x=c1, z=c2), radii r1/r2 across"""
    bm = u.bm; rings = []
    for a in (a0, a1):
        ring = []
        for k in range(n):
            t = 2 * math.pi * k / n; d1, d2 = math.cos(t) * r1, math.sin(t) * r2
            if axis == "x": co = (a, c1 + d1, c2 + d2)
            elif axis == "z": co = (c1 + d1, c2 + d2, a)
            else: co = (c1 + d1, a, c2 + d2)
            ring.append(bm.verts.new(co))
        rings.append(ring)
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[1])
    for k in range(n):
        j = (k + 1) % n; bm.faces.new((rings[0][k], rings[0][j], rings[1][j], rings[1][k]))
    u.tag(rings[0] + rings[1], m)

def joints(u, X, face, rows, step, d, w, y0=-0.5, y1=0.5):
    """mortar on one face of a cube: face in ('+z','-z','+x','-x'); step = block length, d = how far it stands
    out (in the face normal's units), w = half the joint width (along the face's units)"""
    sign = 1 if face[0] == "+" else -1; ax = face[1]
    def B(a0, a1, b0, b1):          # a = along the face, b = y
        n0, n1 = sorted((sign * 0.5, sign * (0.5 + d)))
        if ax == "z": u.box(X["mortar"], a0, a1, b0, b1, n0, n1)
        else: u.box(X["mortar"], n0, n1, b0, b1, a0, a1)
    h = (y1 - y0) / rows
    for i in range(1, rows):
        y = y0 + i * h; B(-0.5, 0.5, y - 0.01, y + 0.01)
    for i in range(rows):
        a = -0.5 + (step / 2 if i % 2 else step)
        while a < 0.5 - step * 0.2:
            B(a - w, a + w, y0 + i * h, y0 + (i + 1) * h); a += step

# ------------------------------------------------------------------ the Far Oasis

def rock(name, seed):        # sphere space: a lumpy, flat-bottomed stone
    def f(c, X):
        u = U(name, (0.62, 0.55, 0.45)); rng = random.Random(seed)
        r = bmesh.ops.create_icosphere(u.bm, subdivisions=2, radius=0.5)
        for v in r["verts"]:
            k = rng.uniform(0.86, 1.1); v.co = Vector((v.co.x * k, v.co.y * k, v.co.z * k))
            if v.co.z < -0.22: v.co.z = -0.22
        # icosphere is built z-up: turn it to y-up (unit space)
        for v in r["verts"]: v.co = Vector((v.co.x, v.co.z, v.co.y))
        u.tag(r["verts"], None)
        return u.build(c)
    return f

def ds_reeds(c, X):          # cylinder (0.06, ~0.7, 0.06): a clump of blades with two bulrush heads (1 unit across = 6 cm)
    u = U("DS_Reeds", (0.35, 0.5, 0.25)); rng = random.Random(11)
    for k in range(9):
        a = 2 * math.pi * k / 9 + rng.uniform(-0.3, 0.3); r = rng.uniform(0.3, 2.2)
        x, z = math.cos(a) * r, math.sin(a) * r; top = rng.uniform(0.4, 1.0)
        lx, lz = math.cos(a) * rng.uniform(0.5, 2.0), math.sin(a) * rng.uniform(0.5, 2.0)
        bm = u.bm
        co = [(x - 0.35, -1.0, z), (x + 0.35, -1.0, z), (x + lx + 0.05, top, z + lz), (x + lx - 0.05, top, z + lz)]
        vs = [bm.verts.new(p) for p in co] + [bm.verts.new((p[0], p[1], p[2] + 0.12)) for p in co]   # a thin closed blade
        h = bmesh.ops.convex_hull(bm, input=vs)
        u.tag([v for v in h["geom"] if isinstance(v, bmesh.types.BMVert)] or vs, None)
    for (x, z, h) in ((0.4, -0.2, 1.15), (-0.5, 0.6, 1.0)):
        log(u, None, "y", -1.0, h, x, z, 0.12, 0.12, 6)
        log(u, X["cattail"], "y", h - 0.28, h - 0.04, x, z, 0.4, 0.4, 8)
    return u.build(c)

# ------------------------------------------------------------------ Sunwell village

def ds_adobe_wall(c, X):     # box (6.5, 1.8, 0.9): a pillow-topped mud wall, a darker splash band, beam ends
    u = U("DS_AdobeWall", (0.6, 0.45, 0.32))
    prism_on(u, None, [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.36), (0.42, 0.45), (0.22, 0.5), (-0.22, 0.5), (-0.42, 0.45), (-0.5, 0.36)], -0.5, 0.5, "x")
    u.box(X["adobe_shade"], -0.5, 0.5, -0.5, -0.38, -0.52, 0.52)
    for x in (-0.36, -0.12, 0.12, 0.36):
        log(u, X["wood"], "z", -0.68, 0.68, x, 0.28, 0.012, 0.035, 7)
    for (x0, x1, y0, y1) in ((-0.3, -0.27, -0.1, 0.15), (0.18, 0.2, -0.3, -0.05)):   # a couple of plaster cracks
        u.box(X["adobe_shade"], x0, x1, y0, y1, -0.515, 0.515)
    return u.build(c)

def ds_counter(c, X):        # box (3.2, 1, 1): a mud-brick counter under a plank top, a niche each side
    u = U("DS_Counter", (0.55, 0.42, 0.3))
    u.box(None, -0.5, 0.5, -0.5, 0.38, -0.46, 0.46)
    u.box(X["wood"], -0.53, 0.53, 0.38, 0.5, -0.55, 0.55)
    for x in (-0.5, -0.17, 0.17):
        u.box(X["groove"], x + 0.03, x + 0.3, 0.38, 0.4, -0.56, 0.56)
    for s in (-1, 1):
        u.box(X["adobe_shade"], -0.3, 0.3, -0.3, 0.15, s * 0.46 - 0.01, s * 0.47)
    return u.build(c)

def ds_awning(c, X):         # box (3.6, 0.06, 2.4): cloth with a sag and a scalloped valance on the low edge and ends (1 y unit = 6 cm)
    u = U("DS_Awning", (0.7, 0.3, 0.25)); bm = u.bm
    n = 8; rows = []
    for i in range(n + 1):
        x = -0.5 + i / n; sag = -1.4 * math.sin(math.pi * i / n)
        rows.append([bm.verts.new((x, 0.5 + sag, -0.5)), bm.verts.new((x, 0.5 + sag * 0.6, 0.5)), bm.verts.new((x, -0.5 + sag * 0.6, 0.5)), bm.verts.new((x, -0.5 + sag, -0.5))])
    for i in range(n):
        a, b = rows[i], rows[i + 1]
        for k in range(4):
            j = (k + 1) % 4; bm.faces.new((a[k], a[j], b[j], b[k]))
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    u.tag([v for r in rows for v in r], None)
    for i in range(8):                       # the valance tabs, low edge
        x0 = -0.5 + i / 8 + 0.004; x1 = x0 + 1 / 8 - 0.008
        sag = -1.4 * math.sin(math.pi * (i + 0.5) / 8)
        prism_on(u, None, [(x0, 0.5 + sag), (x1, 0.5 + sag), (x1, -3.0 + sag), ((x0 + x1) / 2, -4.6 + sag), (x0, -3.0 + sag)], -0.52, -0.5, "z")
    for s in (-1, 1):                        # the ends
        for i in range(5):
            z0 = -0.5 + i / 5 + 0.004; z1 = z0 + 1 / 5 - 0.008
            prism_on(u, None, [(z0, 0.4), (z1, 0.4), (z1, -2.6), ((z0 + z1) / 2, -3.8), (z0, -2.6)], s * 0.5, s * 0.508, "x")
    u.box(X["trim_gold"], -0.5, 0.5, -1.2, -0.7, -0.53, -0.51)
    return u.build(c)

def ds_pole(c, X):           # cylinder: a hand-cut pole, slightly tapered, rope-lashed near the top
    u = U("DS_Pole", (0.42, 0.3, 0.19))
    u.cyl(None, 0.5, -1.0, 1.0, 10, r1=0.42)
    u.cyl(X["rope"], 0.56, 0.72, 0.84, 10); u.cyl(X["rope"], 0.56, 0.6, 0.68, 10)
    return u.build(c)

def ds_rung(c, X):           # cylinder (0.06, 0.36, 0.06): a rung with lashed ends
    u = U("DS_Rung", (0.42, 0.3, 0.19))
    u.cyl(None, 0.5, -1.0, 1.0, 8)
    u.cyl(X["rope"], 0.6, -0.95, -0.75, 8); u.cyl(X["rope"], 0.6, 0.75, 0.95, 8)
    return u.build(c)

def ds_kiva_wall(c, X):      # cylinder (8, 0.7, 8): a round mud wall, a dark band of stone at its foot, a rounded top
    u = U("DS_KivaWall", (0.5, 0.38, 0.27))
    u.tube(None, 0.5, 0.44, -1.0, 0.82, 48)
    u.tube(None, 0.49, 0.45, 0.82, 1.0, 48)
    u.tube(X["adobe_shade"], 0.505, 0.44, -1.0, -0.6, 48)
    return u.build(c)

def ds_kiva_roof(c, X):      # cylinder (8.3, 0.06, 8.3): logs across, a brush layer, the hatch frame (1 y unit = 6 cm)
    u = U("DS_KivaRoof", (0.45, 0.33, 0.2))
    u.cyl(X["brush"], 0.49, -1.0, 1.0, 40)
    for i in range(-6, 7):
        z = i * 0.075
        half = math.sqrt(max(0.0, 0.5 ** 2 - z ** 2)) + 0.03
        log(u, None, "x", -half, half, 1.6, z, 1.5, 0.014, 7)
    u.box(X["wood"], -0.1, 0.1, 2.5, 3.6, -0.1, -0.08); u.box(X["wood"], -0.1, 0.1, 2.5, 3.6, 0.08, 0.1)
    u.box(X["wood"], -0.1, -0.08, 2.5, 3.6, -0.1, 0.1); u.box(X["wood"], 0.08, 0.1, 2.5, 3.6, -0.1, 0.1)
    u.box(X["groove"], -0.08, 0.08, 2.5, 2.7, -0.08, 0.08)
    return u.build(c)

def drum(name, seed, face):  # cylinder: a carved totem drum (the object's paint), carved rings, a face on the front (-z)
    def f(c, X):
        u = U(name, (0.6, 0.25, 0.2)); rng = random.Random(seed)
        u.cyl(None, 0.5, -1.0, 1.0, 12)
        u.cyl(X["wood"], 0.53, -1.0, -0.82, 12); u.cyl(X["wood"], 0.53, 0.82, 1.0, 12)
        if face == "beak":
            prism_on(u, X["wood"], [(-0.12, 0.3), (0.12, 0.3), (0.0, -0.4)], -0.85, -0.45, "z")
        elif face == "mouth":
            u.box(X["groove"], -0.22, 0.22, -0.45, -0.3, -0.53, -0.46)
            for x in (-0.15, -0.05, 0.05, 0.15): u.box(X["trim"], x - 0.03, x + 0.03, -0.45, -0.36, -0.54, -0.47)
        else:
            for k in range(6):
                a = 2 * math.pi * k / 6 + rng.uniform(-0.2, 0.2)
                u.box(X["groove"], math.cos(a) * 0.5 - 0.04, math.cos(a) * 0.5 + 0.04, -0.6, 0.6, math.sin(a) * 0.5 - 0.04, math.sin(a) * 0.5 + 0.04)
        return u.build(c)
    return f

def ds_eyes(c, X):           # box (0.45, 0.12, 0.06): two almond eyes under a brow
    u = U("DS_Eyes", (0.08, 0.06, 0.05))
    for s in (-1, 1):
        prism_on(u, None, [(s * 0.08, 0.0), (s * 0.28, 0.45), (s * 0.48, 0.0), (s * 0.28, -0.45)], -0.5, 0.5, "z")
        u.box(X["trim"], s * 0.28 - 0.05, s * 0.28 + 0.05, -0.2, 0.2, -0.7, 0.4)
    u.box(X["wood"], -0.5, 0.5, 0.5, 0.85, -0.6, 0.6)
    return u.build(c)

def ds_wings(c, X):          # box (3.2, 0.35, 0.18): outspread wings with feather tips hanging below
    u = U("DS_Wings", (0.6, 0.25, 0.2))
    pts = [(0.5, 0.5), (-0.5, 0.5)]                       # the top edge, then the feathered lower edge left to right
    for k in range(10):
        x0 = -0.5 + k * 0.1
        pts += [(x0, -0.2 - abs(x0) * 0.6), (x0 + 0.05, -0.9 - abs(x0 + 0.05) * 0.9)]
    pts += [(0.5, -0.5)]
    prism_on(u, None, pts, -0.5, 0.5, "z")
    for x in (-0.36, -0.2, 0.2, 0.36):
        u.box(X["wood"], x - 0.008, x + 0.008, -0.4, 0.45, -0.56, 0.56)
    return u.build(c)

def ds_bowl(c, X):           # cylinder (0.9, 0.18, 0.9): a flared stone brazier bowl, glowing coals in it (1 y unit = 18 cm)
    u = U("DS_BrazierBowl", (0.55, 0.5, 0.42))
    u.cyl(None, 0.3, -1.0, 0.5, 16, r1=0.5)
    u.cyl(None, 0.53, 0.5, 0.8, 16)
    rng = random.Random(7)
    for k in range(9):
        a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0, 0.33)
        u.sphere(X["ember"], math.cos(a) * r, 0.8, math.sin(a) * r, 0.1, 0.5, 0.1, seg=(6, 4), smooth=False)
    return u.build(c)

def ds_stand(c, X):          # cylinder (0.25, 0.5, 0.25): a turned stone stand, a wide foot, a ring
    u = U("DS_BrazierStand", (0.55, 0.5, 0.42))
    u.cyl(None, 0.42, -0.6, 1.0, 12, r1=0.34)
    u.cyl(None, 0.9, -1.0, -0.82, 12, r1=0.7); u.cyl(None, 0.7, -0.82, -0.6, 12, r1=0.42)
    u.cyl(None, 0.5, 0.2, 0.32, 12)
    return u.build(c)

def ds_banner(c, X):         # box (0.8, 1.6, 0.05): a swallow-tailed banner on a rod, a sun in gold on it
    u = U("DS_Banner", (0.6, 0.15, 0.12))
    prism_on(u, None, [(-0.5, 0.47), (0.5, 0.47), (0.5, -0.5), (0.0, -0.3), (-0.5, -0.5)], -0.5, 0.5, "z")
    log(u, X["wood"], "x", -0.62, 0.62, 0.49, 0.0, 0.025, 0.8, 8)
    for s in (-1, 1):
        log(u, X["trim_gold"], "z", s * 0.5, s * 0.9, 0.0, 0.18, 0.2, 0.1, 12)
    return u.build(c)

def ds_lamp(c, X):           # sphere (0.35): a glass lantern (the object's glow) in an iron cage, a cap and a ring
    u = U("DS_Lamp", (1.0, 0.8, 0.4))
    u.cyl(None, 0.3, -0.36, 0.3, 10)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        x, z = math.cos(a) * 0.32, math.sin(a) * 0.32
        u.box(X["iron"], x - 0.03, x + 0.03, -0.42, 0.34, z - 0.03, z + 0.03)
    u.cyl(X["iron"], 0.38, -0.5, -0.38, 10); u.cyl(X["iron"], 0.4, 0.3, 0.38, 10, r1=0.12)
    u.tube(X["iron"], 0.14, 0.1, 0.42, 0.5, 10)
    return u.build(c)

# ------------------------------------------------------------------ the Temple of the Sun (front = -z)

def ds_temple_base(c, X):    # box (40 or 30, 2, 30 or 20): sandstone courses, a cornice
    u = U("DS_TempleBase", (0.82, 0.68, 0.48))
    u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for f in ("+z", "-z"): joints(u, X, f, 3, 0.05, 0.0012, 0.0008, y1=0.4)
    for f in ("+x", "-x"): joints(u, X, f, 3, 0.07, 0.001, 0.001, y1=0.4)
    u.box(X["stone_light"], -0.506, 0.506, 0.4, 0.5, -0.508, 0.508)
    return u.build(c)

def ds_temple_hall(c, X):    # box (20, 6, 12): courses, pilasters, a frieze with gold sun studs on the front
    u = U("DS_TempleHall", (0.82, 0.68, 0.48))
    u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for f in ("+z", "-z"): joints(u, X, f, 6, 0.1, 0.0025, 0.0015, y1=0.36)
    for f in ("+x", "-x"): joints(u, X, f, 6, 0.166, 0.0015, 0.0025, y1=0.36)
    for s in (-1, 1):
        for x in (0.22, 0.36, 0.49):
            u.box(X["stone_light"], s * x - 0.025, s * x + 0.025, -0.5, 0.36, -0.53, 0.53)
        xa, xb = sorted((s * 0.46, s * 0.535))
        for z in (-0.25, 0.0, 0.25):
            u.box(X["stone_light"], xa, xb, -0.5, 0.36, z - 0.04, z + 0.04)
    u.box(X["stone_light"], -0.52, 0.52, 0.36, 0.5, -0.54, 0.54)
    for i in range(15):
        x = -0.42 + i * 0.06
        if abs(x) < 0.12: continue
        log(u, X["trim_gold"], "z", -0.56, -0.545, x, 0.43, 0.012, 0.025, 10)
    return u.build(c)

def ds_temple_roof(c, X):    # box (24, 0.8, 16): a stepped slab, dentils under the overhang
    u = U("DS_TempleRoof", (0.78, 0.64, 0.45))
    u.box(None, -0.5, 0.5, -0.5, 0.1, -0.5, 0.5)
    u.box(X["stone_light"], -0.47, 0.47, 0.1, 0.5, -0.46, 0.46)
    u.box(X["stone_light"], -0.51, 0.51, -0.05, 0.1, -0.515, 0.515)
    for i in range(48):
        x = -0.49 + i * (0.98 / 47)
        for z in (-0.49, 0.49): u.box(None, x - 0.006, x + 0.006, -1.0, -0.5, z - 0.008, z + 0.008)
    for i in range(32):
        z = -0.49 + i * (0.98 / 31)
        for x in (-0.49, 0.49): u.box(None, x - 0.008, x + 0.008, -1.0, -0.5, z - 0.006, z + 0.006)
    return u.build(c)

def ds_column(c, X):         # cylinder (1.4, 3.3, 1.4): a fluted shaft on a base, gold bands, a lotus capital
    u = U("DS_Column", (0.82, 0.68, 0.48))
    n = 32; pts = [(math.cos(2 * math.pi * k / n) * (0.4 if k % 2 else 0.37), math.sin(2 * math.pi * k / n) * (0.4 if k % 2 else 0.37)) for k in range(n)]
    prism_on(u, None, pts, -0.88, 0.7, "y")
    u.cyl(X["stone_light"], 0.5, -1.0, -0.88, 24); u.cyl(X["stone_light"], 0.44, -0.9, -0.84, 24)
    for y in (0.48, 0.58): u.cyl(X["trim_gold"], 0.42, y, y + 0.04, 24)
    u.cyl(None, 0.4, 0.7, 0.92, 16, r1=0.6)
    u.box(X["stone_light"], -0.56, 0.56, 0.92, 1.0, -0.56, 0.56)
    return u.build(c)

def ds_temple_door(c, X):    # box (4, 5, 0.2): bronze leaves standing ajar in a bronze frame, a sun split between them
    u = U("DS_TempleDoor", (0.04, 0.03, 0.03))
    u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for s in (-1, 1):
        x0, x1 = sorted((s * 0.06, s * 0.47))
        u.box(X["bronze"], x0, x1, -0.5, 0.46, -1.2, -0.6)
        for y in (-0.3, 0.0, 0.3):
            for k in range(4):
                x = s * (0.12 + k * 0.1)
                log(u, X["bronze"], "z", -1.5, -1.2, x, y, 0.012, 0.01, 6)
        xa, xb = sorted((s * 0.47, s * 0.53)); u.box(X["bronze"], xa, xb, -0.5, 0.53, -1.6, 0.5)
    u.box(X["bronze"], -0.53, 0.53, 0.46, 0.53, -1.6, 0.5)
    for s in (-1, 1):
        x0, x1 = sorted((s * 0.06, s * 0.2))
        u.box(X["trim_gold"], x0, x1, 0.1, 0.22, -1.5, -1.2)
    return u.build(c)

def ds_sun_disc(c, X):       # cylinder (4, 0.2, 4), turned to face the front: a gold disc with a boss and twelve rays
    u = U("DS_SunDisc", (0.9, 0.7, 0.2))
    u.cyl(None, 0.36, -1.0, 1.0, 32)
    u.cyl(None, 0.16, -1.6, 1.6, 24)
    for k in range(12):
        a = 2 * math.pi * k / 12; w = 0.07
        ca, sa = math.cos(a), math.sin(a)
        p0 = (ca * 0.33 - sa * w, sa * 0.33 + ca * w); p1 = (ca * 0.33 + sa * w, sa * 0.33 - ca * w); tip = (ca * 0.5, sa * 0.5)
        prism_on(u, None, [p0, p1, tip], -0.6, 0.6, "y")
    return u.build(c)

def ds_step(c, X):           # box (8, h, d): a stair block, its front (-z) in four stones, a worn nosing
    u = U("DS_Step", (0.82, 0.68, 0.48))
    u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for x in (-0.25, 0.0, 0.25):
        u.box(X["mortar"], x - 0.002, x + 0.002, -0.5, 0.5, -0.502, -0.5)
        u.box(X["mortar"], x - 0.002, x + 0.002, 0.5, 0.505, -0.5, -0.38)
    u.box(X["stone_light"], -0.5, 0.5, 0.45, 0.5, -0.505, -0.47)
    return u.build(c)

SUNWELL = [rock("DS_RimRock_A", 21), rock("DS_RimRock_B", 22), rock("DS_RimRock_C", 23), ds_reeds,
           ds_adobe_wall, ds_counter, ds_awning, ds_pole, ds_rung, ds_kiva_wall, ds_kiva_roof,
           drum("DS_Drum_A", 31, "beak"), drum("DS_Drum_B", 32, "mouth"), drum("DS_Drum_C", 33, "rings"), ds_eyes, ds_wings,
           ds_bowl, ds_stand, ds_banner, ds_lamp,
           ds_temple_base, ds_temple_hall, ds_temple_roof, ds_column, ds_temple_door, ds_sun_disc, ds_step]

def build_sunwell():
    c = bpy.data.collections.get("Sunwell") or bpy.data.collections.new("Sunwell")
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    X = mats()
    X.update({"wood": mat("RMX_Wood", (0.42, 0.30, 0.19)), "adobe_shade": mat("RMX_AdobeShade", (0.36, 0.26, 0.18)),
              "rope": mat("RMX_Rope", (0.62, 0.52, 0.35)), "brush": mat("RMX_Brush", (0.52, 0.45, 0.30)),
              "cattail": mat("RMX_Cattail", (0.30, 0.18, 0.09)), "ember": mat("RMX_Ember", (1.0, 0.45, 0.12), 0.6, 0.0, (1.0, 0.4, 0.1)),
              "trim_gold": mat("RMX_Gold", (0.85, 0.62, 0.18), 0.35, 0.8), "bronze": mat("RMX_Bronze", (0.45, 0.30, 0.15), 0.4, 0.75),
              "stone_light": mat("RMX_Sandstone", (0.86, 0.74, 0.55))})
    out = []
    for i, fn in enumerate(SUNWELL):
        ob = fn(c, X); ob.location = ((i % 8) * 2.5, 20 + (i // 8) * 2.5, 0); out.append(ob.name)
    return out
