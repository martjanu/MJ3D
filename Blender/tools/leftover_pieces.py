# The last plain shapes in Vellmark (the Bell Tower's belfry walk, the sea-gate chain) and the Homestead (the cellar,
# the house floor, the garden beds, the harness peg, the den mouth), same method as remesh_pieces.py (2026-10-27):
# meshes in the unit space of the Unity shape they replace; slot 0 keeps the object's colour.
# Sizes in metres go in so stones, planks and joints come out the same size whatever the box's proportions.
# Run in Blender: exec(open(path).read()); build_leftovers(); export_all(folder, "Leftovers")
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\sunwell_pieces.py").read())

def flags(u, X, sx, sz, size, top=0.5, h=0.01):
    """flagstone joints on a top face (box sx x sz metres), staggered rows; 1.5 cm lines"""
    wz = 0.0075 / sz; wx = 0.0075 / sx
    nz = max(1, round(sz / size)); rows = [(-0.5 + i / nz) for i in range(nz + 1)]
    for i in range(1, nz):
        u.box(X["mortar"], -0.5, 0.5, top, top + h, rows[i] - wz, rows[i] + wz)
    stepx = size / sx
    for i in range(nz):
        x = -0.5 + (stepx / 2 if i % 2 else stepx)
        while x < 0.5 - stepx * 0.25:
            u.box(X["mortar"], x - wx, x + wx, top, top + h, rows[i], rows[i + 1]); x += stepx

def stone_box(name, color, sx, sy, sz, along, rows, block, coping=None):
    """a block wall (sx, sy, sz metres) running along x or z: mortar courses on both long faces, optional coping"""
    def f(c, X):
        u = U(name, color)
        u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
        L = sx if along == "x" else sz; T = sz if along == "x" else sx
        d, w = 0.012 / T, 0.008 / L
        y1 = 0.5 - (coping / sy if coping else 0.0)
        for face in (("+z", "-z") if along == "x" else ("+x", "-x")):
            joints(u, X, face, rows, block / L, d, w, y1=y1)
        if coping:
            if along == "x": u.box(X["stone_light"], -0.5, 0.5, y1, 0.5, -0.5 - 0.05 / T, 0.5 + 0.05 / T)
            else: u.box(X["stone_light"], -0.5 - 0.05 / T, 0.5 + 0.05 / T, y1, 0.5, -0.5, 0.5)
        return u.build(c)
    return f

def flagged_slab(name, color, sx, sz, size, lift=0.0):
    """lift (in the slab's own height units) raises the walked face, e.g. clear of a ground plane at the same level"""
    def f(c, X):
        u = U(name, color); u.box(None, -0.5, 0.5, -0.5, 0.5 + lift, -0.5, 0.5); flags(u, X, sx, sz, size, top=0.5 + lift); return u.build(c)
    return f

# ------------------------------------------------------------------ Vellmark

def vm_corbel(c, X):         # box (0.6, 1.3, 2.38): a stepped stone bracket, wide under the walk, narrow at its foot
    u = U("VM_Corbel", (0.35, 0.34, 0.33))
    prism_on(u, None, [(-0.5, 0.5), (0.5, 0.5), (0.5, 0.2), (0.36, 0.2), (0.36, -0.12), (0.22, -0.12), (0.22, -0.5),
                       (-0.22, -0.5), (-0.22, -0.12), (-0.36, -0.12), (-0.36, 0.2), (-0.5, 0.2)], -0.5, 0.5, "x")
    return u.build(c)

def vm_trapdoor(c, X):       # box (1.4, 0.06, 1.4): five planks, two iron straps, a ring (1 y unit = 6 cm)
    u = U("VM_Trapdoor", (0.4, 0.28, 0.18))
    for i in range(5):
        z0 = -0.5 + i / 5; u.box(None, -0.5, 0.5, -0.5, 0.5, z0 + 0.005, z0 + 0.2 - 0.005)
    u.box(X["groove"], -0.49, 0.49, -0.5, 0.45, -0.49, 0.49)
    for x in (-0.3, 0.3): u.box(X["iron"], x - 0.04, x + 0.04, 0.5, 0.9, -0.5, 0.5)
    u.tube(X["iron"], 0.09, 0.07, 0.5, 0.75, 12)
    return u.build(c)

def vm_chain_link(c, X):     # box (0.4, 0.4, 4.58): one long forged link (an oval ring standing on edge)
    u = U("VM_ChainLink", (0.2, 0.2, 0.22))
    for y in (-0.32, 0.32): log(u, None, "z", -0.42, 0.42, 0.0, y, 0.38, 0.18, 8)
    for z in (-0.44, 0.44): log(u, None, "y", -0.36, 0.36, 0.0, z, 0.38, 0.05, 8)
    return u.build(c)

# ------------------------------------------------------------------ the Homestead

def torus(u, m, cx, cy, cz, rx, ry, r, rz, nu=20, nv=8):
    """an oval ring in the x-y plane (radii rx, ry), round in section (r across, rz deep)"""
    bm = u.bm; rings = []
    for i in range(nu):
        a = 2 * math.pi * i / nu; ca, sa = math.cos(a), math.sin(a)
        ring = []
        for j in range(nv):
            b = 2 * math.pi * j / nv
            ring.append(bm.verts.new((cx + ca * (rx + r * math.cos(b)), cy + sa * (ry + r * math.cos(b)), cz + rz * math.sin(b))))
        rings.append(ring)
    for i in range(nu):
        a, b = rings[i], rings[(i + 1) % nu]
        for j in range(nv):
            k = (j + 1) % nv; bm.faces.new((a[j], a[k], b[k], b[j]))
    u.tag([v for rg in rings for v in rg], m, True)

def hs_cellar_roof(c, X):    # box (5.6, 0.3, 6.6): plank boards on top, three beams under them
    u = U("HS_CellarRoof", (0.12, 0.1, 0.08))
    u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for i in range(1, 28):
        z = -0.5 + i / 28; u.box(X["groove"], -0.5, 0.5, 0.5, 0.53, z - 0.001, z + 0.001)
    for x in (-0.3, 0.0, 0.3): u.box(X["wood"], x - 0.022, x + 0.022, -1.2, -0.5, -0.5, 0.5)
    return u.build(c)

def hs_ladder(c, X):         # box (0.9, 2.6, 0.12): just the two rails (the rungs are their own objects)
    u = U("HS_LadderRails", (0.42, 0.3, 0.19))
    for s in (-1, 1):
        x0, x1 = sorted((s * 0.5, s * 0.38)); u.box(None, x0, x1, -0.5, 0.5, -0.5, 0.5)
    return u.build(c)

def hs_rung(c, X):           # box (0.9, 0.06, 0.06): a round rung, lashed at both ends
    u = U("HS_Rung", (0.42, 0.3, 0.19))
    log(u, None, "x", -0.5, 0.5, 0.0, 0.0, 0.5, 0.5, 8)
    for x in (-0.44, 0.44): log(u, X["rope"], "x", x - 0.05, x + 0.05, 0.0, 0.0, 0.7, 0.7, 8)
    return u.build(c)

def hs_barrel(c, X):         # box (0.9, 1, 0.9): a bellied barrel with iron hoops and a lid
    u = U("HS_Barrel", (0.42, 0.3, 0.19))
    prof = [(-0.5, 0.4), (-0.3, 0.46), (0.0, 0.5), (0.3, 0.46), (0.5, 0.4)]
    for (y0, r0), (y1, r1) in zip(prof, prof[1:]):
        res = bmesh.ops.create_cone(u.bm, cap_ends=True, cap_tris=False, segments=16, radius1=r0, radius2=r1, depth=y1 - y0)
        for v in res["verts"]: v.co = Vector((v.co.x, v.co.z + (y0 + y1) / 2, v.co.y))
        u.tag(res["verts"], None)
    for y in (-0.38, -0.2, 0.2, 0.38):
        r = 0.4 + 0.1 * (1 - abs(y) / 0.5) ** 0.5 + 0.012
        u.cyl(X["iron"], r, y - 0.025, y + 0.025, 16)
    u.cyl(X["groove"], 0.37, 0.48, 0.505, 16)
    return u.build(c)

def hs_sacks(c, X):          # box (1.2, 0.7, 0.9): two slumped grain sacks with tied necks
    u = U("HS_Sacks", (0.75, 0.65, 0.45))
    for (x, z, ry) in ((-0.24, -0.05, 0.42), (0.25, 0.08, 0.36)):
        u.sphere(None, x, -0.5 + ry, z, 0.25, ry, 0.42, seg=(12, 8), smooth=False, cut_below=-0.5)
        u.cyl(X["rope"], 0.05, -0.5 + 2 * ry - 0.04, -0.5 + 2 * ry + 0.02, 8, cx=x, cz=z)
        u.sphere(None, x, -0.5 + 2 * ry + 0.06, z, 0.07, 0.06, 0.08, seg=(8, 5), smooth=False)
    return u.build(c)

def hs_harness_peg(c, X):    # box (0.9, 0.9, 0.3): a peg board, a padded horse collar hung on a peg (both faces), a coiled strap
    u = U("HS_HarnessPeg", (0.42, 0.3, 0.19))
    u.box(None, -0.5, 0.5, -0.45, 0.45, -0.5, 0.5)
    for s in (-1, 1):
        log(u, X["wood"], "z", s * 0.5, s * 2.0, 0.0, 0.32, 0.05, 0.05, 8)
        zc = s * 1.0
        torus(u, X["leather"], 0.0, 0.02, zc, 0.22, 0.3, 0.06, 0.3)    # the padded collar, hung by its top on the peg
        for x in (-0.22, 0.22):                  # the brass hame knobs
            u.sphere(X["brass"], x, 0.2, zc, 0.035, 0.035, 0.15, seg=(6, 4), smooth=False)
        za, zb = sorted((s * 0.5, s * 0.62))
        u.box(X["leather"], -0.42, -0.36, -0.42, 0.25, za, zb)
    return u.build(c)

def hs_den_mouth(c, X):      # box (2, 1.2, 0.4): a dark burrow under a lip of earth and stones
    u = U("HS_DenMouth", (0.03, 0.02, 0.02))
    prism_on(u, None, [(-0.42, -0.5), (0.42, -0.5)] + arc(0.0, -0.1, 0.42, 0.55, 0, 180, 10)[1:-1], -0.5, 0.5, "z")
    rng = random.Random(41)
    for k in range(9):
        a = math.radians(-10 + k * 25); x = math.cos(a) * 0.48; y = -0.1 + math.sin(a) * 0.66
        u.sphere(X["stone"], x, y, 0.0, rng.uniform(0.07, 0.11), rng.uniform(0.12, 0.18), rng.uniform(0.8, 1.2), seg=(7, 5), smooth=False)
    u.sphere(X["earth"], 0.0, 0.42, 0.0, 0.6, 0.22, 1.6, seg=(10, 6), smooth=False)
    for x in (-0.55, 0.55): u.sphere(X["earth"], x, -0.35, 0.0, 0.16, 0.25, 1.5, seg=(8, 5), smooth=False, cut_below=-0.5)
    return u.build(c)

def hs_garden_bed(c, X):     # box (3.2, 0.25, 0.9): a raised bed in plank edging, three hilled rows with seedlings
    u = U("HS_GardenBed", (0.3, 0.22, 0.14))
    u.box(None, -0.48, 0.48, -0.5, 0.4, -0.45, 0.45)
    for z in (-0.28, 0.0, 0.28): log(u, None, "x", -0.47, 0.47, 0.4, z, 0.2, 0.1, 6)
    for (x0, x1, z0, z1) in ((-0.5, 0.5, -0.5, -0.45), (-0.5, 0.5, 0.45, 0.5), (-0.5, -0.48, -0.45, 0.45), (0.48, 0.5, -0.45, 0.45)):
        u.box(X["wood"], x0, x1, -0.5, 0.65, z0, z1)
    rng = random.Random(5)
    for z in (-0.28, 0.0, 0.28):
        for i in range(9):
            x = -0.42 + i * 0.105 + rng.uniform(-0.01, 0.01); h = rng.uniform(0.9, 1.3)
            u.box(X["plant"], x - 0.012, x + 0.012, 0.5, h, z - 0.002, z + 0.002)
            u.box(X["plant"], x - 0.003, x + 0.003, 0.5, h, z - 0.04, z + 0.04)
    return u.build(c)

def hs_floor(c, X):          # box (9, 0.12, 7): floorboards about 18 cm wide, staggered butt joints
    u = U("HS_Floor", (0.55, 0.4, 0.26)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    n = 38; rng = random.Random(3)
    for i in range(1, n):
        z = -0.5 + i / n; u.box(X["groove"], -0.5, 0.5, 0.5, 0.56, z - 0.0007, z + 0.0007)
    for i in range(n):
        x = -0.5 + rng.uniform(0.05, 0.3)
        while x < 0.47:
            u.box(X["groove"], x - 0.0008, x + 0.0008, 0.5, 0.56, -0.5 + i / n, -0.5 + (i + 1) / n); x += rng.uniform(0.22, 0.34)
    return u.build(c)

LEFTOVERS = [flagged_slab("VM_WalkX", (0.45, 0.44, 0.42), 16.8, 3.4, 0.85), flagged_slab("VM_WalkZ", (0.45, 0.44, 0.42), 3.4, 10.0, 0.85),
             stone_box("VM_ParapetX", (0.35, 0.34, 0.33), 16.8, 1.1, 0.4, "x", 2, 0.9, 0.14),
             stone_box("VM_ParapetZ", (0.35, 0.34, 0.33), 0.4, 1.1, 16.8, "z", 2, 0.9, 0.14),
             vm_corbel, vm_trapdoor, vm_chain_link,
             flagged_slab("HS_CellarFloor", (0.45, 0.43, 0.4), 5.0, 6.0, 0.6, lift=0.15),   # the yard's grass plane is level with it
             stone_box("HS_CellarWallX", (0.45, 0.43, 0.4), 5.6, 2.6, 0.3, "x", 7, 0.55),
             stone_box("HS_CellarWallZ", (0.45, 0.43, 0.4), 0.3, 2.6, 6.0, "z", 7, 0.55),
             hs_cellar_roof, hs_ladder, hs_rung, hs_barrel, hs_sacks, hs_harness_peg, hs_den_mouth, hs_garden_bed, hs_floor]

def build_leftovers():
    c = bpy.data.collections.get("Leftovers") or bpy.data.collections.new("Leftovers")
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    X = mats()
    X.update({"wood": mat("RMX_Wood", (0.42, 0.30, 0.19)), "rope": mat("RMX_Rope", (0.62, 0.52, 0.35)),
              "stone_light": mat("RMX_CopingGrey", (0.5, 0.49, 0.47)), "earth": mat("RMX_Earth", (0.19, 0.13, 0.08)),
              "leather": mat("RMX_Leather", (0.30, 0.18, 0.10)), "plant": mat("RMX_Plant", (0.30, 0.55, 0.20))})
    out = []
    for i, fn in enumerate(LEFTOVERS):
        ob = fn(c, X); ob.location = ((i % 8) * 2.5, 40 + (i // 8) * 2.5, 0); out.append(ob.name)
    return out
