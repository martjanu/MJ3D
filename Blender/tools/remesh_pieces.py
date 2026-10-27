# Meshes that take the place of Unity's built-in shapes without replacing the objects (2026-10-27): each is authored
# in the unit space of the primitive it stands in for (cube -0.5..0.5; cylinder radius 0.5, y -1..1; sphere radius
# 0.5), in Unity's own axes, so the object's existing transform sizes it, and its renderer, collider, colour and every
# reference to it stay. Slot 0 is "the object's own material" (the swap keeps it); further slots are extra materials.
# First set: the Saltreach lighthouse (LH_*) and Ashvale's south gate (AV_Gate).
# Run in Blender: exec(open(path).read()); build_all()
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

M = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))   # Unity (x, y, z) -> Blender; the FBX export maps it back

def mat(name, c, rough=0.8, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit: b.inputs["Emission Color"].default_value = tuple(emit) + (1,); b.inputs["Emission Strength"].default_value = 3.0
    m.diffuse_color = tuple(c) + (1,)
    return m

class U:
    """Geometry in Unity unit space; slot 0 = MAIN."""
    def __init__(s, name, main_color=(0.7, 0.7, 0.7)):
        s.name, s.bm, s.mats = name, bmesh.new(), [mat("RMX_Main_" + name, main_color)]
    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def tag(s, vs, m, smooth=False):
        k = s.mi(m) if m is not None else 0
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k; f.smooth = smooth
    def box(s, m, x0, x1, y0, y1, z0, z1, rot=None, pivot=(0, 0, 0)):
        r = bmesh.ops.create_cube(s.bm, size=1.0)
        T = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Diagonal((x1 - x0, y1 - y0, z1 - z0, 1))
        if rot is not None: T = Matrix.Translation(pivot) @ rot.to_4x4() @ Matrix.Translation(-Vector(pivot)) @ T
        bmesh.ops.transform(s.bm, matrix=T, verts=r["verts"]); s.tag(r["verts"], m); return r["verts"]
    def cyl(s, m, r0, y0, y1, n=24, r1=None, cx=0.0, cz=0.0, smooth=False):
        res = bmesh.ops.create_cone(s.bm, cap_ends=True, cap_tris=False, segments=n, radius1=r0, radius2=r0 if r1 is None else r1, depth=y1 - y0)
        for v in res["verts"]: v.co = Vector((v.co.x + cx, v.co.z + (y0 + y1) / 2, v.co.y + cz))   # along y
        s.tag(res["verts"], m, smooth); return res["verts"]
    def tube(s, m, ro, ri, y0, y1, n=32):
        bm = s.bm; rings = []
        for y in (y0, y1):
            for r in (ro, ri):
                rings.append([bm.verts.new((math.cos(2 * math.pi * k / n) * r, y, math.sin(2 * math.pi * k / n) * r)) for k in range(n)])
        def br(a, b, flip=False):
            for k in range(n):
                j = (k + 1) % n; q = (a[k], a[j], b[j], b[k]); bm.faces.new(q[::-1] if flip else q)
        br(rings[0], rings[2]); br(rings[3], rings[1]); br(rings[1], rings[0]); br(rings[2], rings[3])
        s.tag([v for r in rings for v in r], m)
    def sphere(s, m, cx, cy, cz, rx, ry, rz, seg=(20, 12), smooth=True, cut_below=None):
        res = bmesh.ops.create_uvsphere(s.bm, u_segments=seg[0], v_segments=seg[1], radius=1.0)
        vs = res["verts"]
        for v in vs: v.co = Vector((v.co.x * rx + cx, v.co.z * ry + cy, v.co.y * rz + cz))
        s.tag(vs, m, smooth)
        if cut_below is not None:
            bmesh.ops.delete(s.bm, geom=[v for v in vs if v.co.y < cut_below - 1e-4], context='VERTS')
        return vs
    def build(s, coll):
        for v in s.bm.verts: v.co = M @ v.co
        bmesh.ops.triangulate(s.bm, faces=[f for f in s.bm.faces if len(f.verts) > 4])   # concave outlines (crosses, wings)
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(m)
        ob = bpy.data.objects.new(s.name, me); coll.objects.link(ob)
        return ob

def mats():
    return {"mortar": mat("RMX_Mortar", (0.30, 0.29, 0.27)), "iron": mat("RMX_Iron", (0.06, 0.06, 0.07), 0.45, 0.6),
            "trim": mat("RMX_Trim", (0.85, 0.84, 0.80)), "glass": mat("RMX_GlassDark", (0.08, 0.12, 0.16), 0.15),
            "stone": mat("RMX_Stone", (0.45, 0.44, 0.42)), "brass": mat("RMX_Brass", (0.70, 0.52, 0.20), 0.35, 0.8),
            "groove": mat("RMX_Groove", (0.16, 0.10, 0.06)), "dark": mat("RMX_RockDark", (0.22, 0.21, 0.20)),
            "flame": mat("RMX_Flame", (1.0, 0.75, 0.35), 0.5, 0.0, (1.0, 0.7, 0.3))}

def courses(u, X, face_z, n_courses, joints=4, out=1, d=0.03, x0=-0.5, x1=0.5, y0=-0.5, y1=0.5):
    """mortar on a face at z = face_z: horizontal courses and staggered joints (unit fractions)"""
    h = (y1 - y0) / n_courses
    for i in range(1, n_courses):
        y = y0 + i * h
        za, zb = sorted((face_z, face_z + out * d))
        u.box(X["mortar"], x0, x1, y - 0.012, y + 0.012, za, zb)
    for i in range(n_courses):
        ya, yb = y0 + i * h, y0 + (i + 1) * h
        off = (0.5 / joints) if i % 2 else 0.0
        for j in range(joints):
            x = x0 + (j + 1) * (x1 - x0) / joints - off
            if x0 + 0.02 < x < x1 - 0.02:
                za, zb = sorted((face_z, face_z + out * d))
                u.box(X["mortar"], x - 0.01, x + 0.01, ya, yb, za, zb)

# ------------------------------------------------------------------ the lighthouse

def lh_wall(c, X):          # box (1.63, 7, 0.6): plastered outside face with block joints, plain inside
    u = U("LH_Wall", (0.9, 0.9, 0.88)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    courses(u, X, 0.5, 9, joints=2, out=1, d=0.04)
    return u.build(c)

def lh_window(c, X):        # box (0.7, 1.6, 0.06): glass (the object's dark colour), white frame and cross, stone sill
    u = U("LH_Window", (0.08, 0.1, 0.12)); u.box(None, -0.42, 0.42, -0.44, 0.44, -0.5, 0.5)
    for (x0, x1, y0, y1) in [(-0.5, -0.42, -0.5, 0.5), (0.42, 0.5, -0.5, 0.5), (-0.5, 0.5, 0.44, 0.5), (-0.5, 0.5, -0.5, -0.44), (-0.03, 0.03, -0.44, 0.44), (-0.42, 0.42, 0.02, 0.08)]:
        u.box(X["trim"], x0, x1, y0, y1, -0.5, 1.6)
    u.box(X["stone"], -0.62, 0.62, -0.56, -0.48, -0.5, 3.0)
    return u.build(c)

def lh_sill(c, X):          # box (1.63, 0.9, 0.6): a stone course with a drip moulding on top
    u = U("LH_Sill", (0.45, 0.44, 0.42)); u.box(None, -0.5, 0.5, -0.5, 0.42, -0.5, 0.5)
    u.box(None, -0.5, 0.5, 0.42, 0.5, -0.55, 0.6)
    courses(u, X, 0.5, 2, joints=2, out=1, d=0.04, y1=0.42)
    return u.build(c)

def lh_glass(c, X):         # box (1.63, 2.9, 0.08): a pane in an iron frame with a transom
    u = U("LH_Glass", (0.6, 0.7, 0.75)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.25, 0.25)
    for (x0, x1, y0, y1) in [(-0.5, 0.5, 0.47, 0.5), (-0.5, 0.5, -0.5, -0.47), (-0.5, 0.5, 0.18, 0.21), (-0.02, 0.02, -0.5, 0.5)]:
        u.box(X["iron"], x0, x1, y0, y1, -0.6, 0.6)
    return u.build(c)

def lh_post(c, X):          # box (0.12, 2.9, 0.12): an iron post with a base and a cap
    u = U("LH_Post", (0.06, 0.06, 0.07)); u.box(None, -0.4, 0.4, -0.5, 0.5, -0.4, 0.4)
    u.box(None, -0.6, 0.6, -0.5, -0.46, -0.6, 0.6); u.box(None, -0.6, 0.6, 0.46, 0.5, -0.6, 0.6)
    return u.build(c)

def lh_band(c, X):          # cylinder (13.4, 0.12, 13.4): a stone band round the outside only (a ring, not a disc)
    u = U("LH_Band", (0.3, 0.3, 0.3)); u.tube(None, 0.5, 0.445, -1.0, 1.0, 48)
    return u.build(c)

def lh_deck(c, X):          # box (2.04, 0.2, 1.4): a gallery slab on a stone bracket
    u = U("LH_Deck", (0.45, 0.44, 0.42)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    u.box(X["mortar"], -0.5, 0.5, -0.5, 0.5, 0.5, 0.52)
    for (z0, z1, y0) in [(-0.5, -0.1, -2.6), (-0.1, 0.25, -1.5)]:
        u.box(None, -0.08, 0.08, y0, -0.5, z0, z1)
    return u.build(c)

def lh_bar(c, X):           # box (2.04, 0.07, 0.07): a round iron rail
    u = U("LH_Bar", (0.06, 0.06, 0.07))
    res = bmesh.ops.create_cone(u.bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.5, radius2=0.5, depth=1.0)
    for v in res["verts"]: v.co = Vector((v.co.z, v.co.y, v.co.x))   # along x
    u.tag(res["verts"], None)
    return u.build(c)

def lh_gpost(c, X):         # box (0.07, 1, 0.07): a turned post with a ball on top
    u = U("LH_GalleryPost", (0.06, 0.06, 0.07)); u.cyl(None, 0.45, -0.5, 0.42, 8)
    u.sphere(None, 0, 0.46, 0, 0.8, 0.06, 0.8, (10, 6))
    return u.build(c)

def lh_ring(c, X):          # cylinder (13.2, 0.12, 13.2): the iron eaves ring with rivets
    u = U("LH_RoofRing", (0.06, 0.06, 0.07)); u.tube(None, 0.5, 0.43, -1.0, 1.0, 48)
    for k in range(32):
        a = 2 * math.pi * k / 32
        u.box(X["brass"], math.cos(a) * 0.5 - 0.004, math.cos(a) * 0.5 + 0.004, -0.2, 0.2, math.sin(a) * 0.5 - 0.004, math.sin(a) * 0.5 + 0.004)
    return u.build(c)

def lh_dome(c, X):          # sphere (12.4, 5.2, 12.4): the copper dome (upper half), iron ribs, a dark ceiling under it
    u = U("LH_Dome", (0.6, 0.16, 0.12)); u.sphere(None, 0, 0, 0, 0.5, 0.5, 0.5, (32, 16), True, cut_below=0.0)
    u.cyl(X["iron"], 0.5, -0.01, 0.0, 32)
    for k in range(12):
        a = 2 * math.pi * k / 12
        pts = [(math.cos(a) * 0.5 * math.cos(t), 0.5 * math.sin(t), math.sin(a) * 0.5 * math.cos(t)) for t in [i * math.pi / 2 / 8 for i in range(9)]]
        for i in range(8):
            p0, p1 = Vector(pts[i]), Vector(pts[i + 1]); mid = (p0 + p1) / 2; L = (p1 - p0).length
            d = (p1 - p0).normalized()
            rot = Vector((0, 1, 0)).rotation_difference(d)
            vs = u.box(X["iron"], -0.008, 0.008, -L / 2, L / 2, -0.008, 0.008)
            bmesh.ops.transform(u.bm, matrix=Matrix.Translation(mid * 1.01) @ rot.to_matrix().to_4x4(), verts=vs)
    return u.build(c)

def lh_vent(c, X):          # cylinder (0.9, 0.6, 0.9): a vent drum with slots and a cap
    u = U("LH_Vent", (0.06, 0.06, 0.07)); u.cyl(None, 0.42, -1.0, 0.5, 16)
    for k in range(8):
        a = 2 * math.pi * k / 8
        u.box(X["mortar"], math.cos(a) * 0.42 - 0.04, math.cos(a) * 0.42 + 0.04, -0.4, 0.2, math.sin(a) * 0.42 - 0.04, math.sin(a) * 0.42 + 0.04)
    u.cyl(None, 0.55, 0.5, 0.7, 16); u.cyl(None, 0.5, 0.7, 1.0, 16, 0.08)
    return u.build(c)

def lh_vane(c, X):          # cylinder (0.08, 0.8, 0.08): the rod, a weathervane arrow (the x / z scale is tiny: wide in unit space)
    u = U("LH_Vane", (0.06, 0.06, 0.07)); u.cyl(None, 0.5, -1.0, 1.0, 6)
    u.box(None, -6.0, 5.0, 0.45, 0.6, -0.5, 0.5)
    u.box(None, 5.0, 7.0, 0.3, 0.75, -0.5, 0.5)                   # the arrowhead
    u.box(None, -7.5, -5.5, 0.25, 0.8, -0.2, 0.2)                  # the tail
    u.box(X["brass"], -3.0, 3.0, 0.1, 0.16, -0.5, 0.5); u.box(X["brass"], -0.5, 0.5, 0.1, 0.16, -3.0, 3.0)
    return u.build(c)

def lh_disc(c, X):          # cylinder floors: a round plank floor (grooves across the top)
    u = U("LH_PlankDisc", (0.33, 0.22, 0.12)); u.cyl(None, 0.5, -1.0, 1.0, 32)
    for i in range(1, 18):
        z = -0.5 + i / 18
        w = math.sqrt(max(0.0, 0.25 - z * z))
        if w > 0.02: u.box(X["groove"], -w, w, 1.0, 1.15, z - 0.003, z + 0.003)
    return u.build(c)

def lh_plank(c, X):         # box lamp-room planks: three boards
    u = U("LH_Planks", (0.33, 0.22, 0.12)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for x in (-1 / 6, 1 / 6): u.box(X["groove"], x - 0.008, x + 0.008, 0.5, 0.56, -0.5, 0.5)
    return u.build(c)

def lh_step(c, X):          # box (≈1.0 tread, 0.3 rise, 2.2 wide along z, outward +z): a wedge stone with a nosing
    u = U("LH_Step", (0.45, 0.44, 0.42))
    bm = u.bm
    def P(x, y, z): return bm.verts.new((x, y, z))
    inner, outer = 0.3, 0.5
    vs = [P(-inner, -0.5, -0.5), P(inner, -0.5, -0.5), P(outer, -0.5, 0.5), P(-outer, -0.5, 0.5),
          P(-inner, 0.5, -0.5), P(inner, 0.5, -0.5), P(outer, 0.5, 0.5), P(-outer, 0.5, 0.5)]
    for f in [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
        bm.faces.new([vs[i] for i in f])
    u.tag(vs, None)
    u.box(X["mortar"], -outer, -outer + 0.06, 0.35, 0.5, -0.5, 0.5)
    return u.build(c)

def lh_stairrail(c, X):     # box (0.08, 1, 2.3): a wooden handrail on balusters
    u = U("LH_StairRail", (0.35, 0.22, 0.12)); u.box(None, -0.6, 0.6, 0.38, 0.5, -0.5, 0.5)
    for i in range(7):
        z = -0.45 + i * 0.15
        u.box(None, -0.3, 0.3, -0.5, 0.38, z - 0.012, z + 0.012)
    u.box(None, -0.5, 0.5, -0.5, -0.44, -0.5, 0.5)
    return u.build(c)

def lh_doorpost(c, X):      # box (0.35, 3, 0.75): a stone jamb in blocks
    u = U("LH_DoorPost", (0.45, 0.44, 0.42)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    courses(u, X, 0.5, 6, joints=1, out=1, d=0.04)
    courses(u, X, -0.5, 6, joints=1, out=-1, d=0.04)
    return u.build(c)

def lh_rock(c, X):          # cylinder (19, 3.2, 19): the rock: lumpy, wider at the foot, a few boulders
    u = U("LH_Rock", (0.42, 0.41, 0.39))
    rnd = random.Random(5)
    n, rings = 28, []
    for j, (y, r) in enumerate([(-1.0, 0.56), (-0.4, 0.53), (0.3, 0.51), (0.85, 0.5), (1.0, 0.45)]):
        rings.append([u.bm.verts.new((math.cos(2 * math.pi * k / n) * r * (1 + rnd.uniform(-0.06, 0.06)), y + rnd.uniform(-0.05, 0.05) * (j < 4),
                                      math.sin(2 * math.pi * k / n) * r * (1 + rnd.uniform(-0.06, 0.06)))) for k in range(n)])
    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        for k in range(n):
            j2 = (k + 1) % n; u.bm.faces.new((a[k], a[j2], b[j2], b[k]))
    u.bm.faces.new(rings[-1]); u.bm.faces.new(rings[0][::-1])
    u.tag([v for r in rings for v in r], None)
    for k in range(9):
        a = rnd.uniform(0, 2 * math.pi)
        u.sphere(X["dark"], math.cos(a) * 0.52, rnd.uniform(-0.9, -0.3), math.sin(a) * 0.52, rnd.uniform(0.04, 0.08), rnd.uniform(0.25, 0.5), rnd.uniform(0.04, 0.08), (8, 5), False)
    return u.build(c)

def lh_pedestal(c, X):      # cylinder (1.4, 0.55, 1.4): the lamp's iron pedestal with brass mouldings
    u = U("LH_Pedestal", (0.06, 0.06, 0.07))
    u.cyl(None, 0.5, -1.0, -0.6, 24); u.cyl(X["brass"], 0.46, -0.6, -0.5, 24)
    u.cyl(None, 0.3, -0.5, 0.6, 24, 0.26); u.cyl(X["brass"], 0.42, 0.6, 0.75, 24); u.cyl(None, 0.48, 0.75, 1.0, 24)
    return u.build(c)

def lh_lens(c, X):          # sphere (1.5, 1.9, 1.5): a Fresnel lens: ribbed glass rings in a brass frame
    u = U("LH_Lens", (0.75, 0.85, 0.9))
    for i in range(9):
        y0 = -0.42 + i * 0.094; y1 = y0 + 0.088
        r = 0.5 * math.cos(abs((y0 + y1) / 2) * 2.2)
        u.cyl(None, max(0.12, r), y0, y1, 20, max(0.1, r * 0.93))
    u.cyl(X["brass"], 0.36, -0.5, -0.42, 20); u.cyl(X["brass"], 0.3, 0.42, 0.5, 20)
    for k in range(4):
        a = k * math.pi / 2
        u.box(X["brass"], math.cos(a) * 0.48 - 0.02, math.cos(a) * 0.48 + 0.02, -0.45, 0.45, math.sin(a) * 0.48 - 0.02, math.sin(a) * 0.48 + 0.02)
    return u.build(c)

def lh_flame(c, X):         # sphere (0.6): a teardrop flame (the lamp script dims it: it keeps its own glowing material)
    u = U("LH_Flame", (1.0, 0.8, 0.45)); u.sphere(None, 0, -0.15, 0, 0.32, 0.32, 0.32, (14, 8))
    u.cyl(None, 0.3, 0.05, 0.5, 14, 0.0)
    return u.build(c)

def lh_breakwater(c, X):    # box (7, 3.4, ≈90): dressed stone, courses on the sides, paving joints on top
    u = U("LH_Breakwater", (0.45, 0.44, 0.42)); u.box(None, -0.5, 0.5, -0.5, 0.5, -0.5, 0.5)
    for i in range(1, 5):
        y = -0.5 + i / 5
        u.box(X["mortar"], -0.504, 0.504, y - 0.006, y + 0.006, -0.5, 0.5)   # shows on both sides
    for i in range(1, 60):
        z = -0.5 + i / 60
        u.box(X["mortar"], -0.5, 0.5, 0.5, 0.506, z - 0.0006, z + 0.0006)
    for i in range(1, 4): u.box(X["mortar"], -0.5 + i / 4 - 0.002, -0.5 + i / 4 + 0.002, 0.5, 0.506, -0.5, 0.5)
    return u.build(c)

def lh_kerb(c, X):          # box (0.5, 0.9, ≈90): a kerb with a rounded top and joints
    u = U("LH_Kerb", (0.45, 0.44, 0.42)); u.box(None, -0.5, 0.5, -0.5, 0.35, -0.5, 0.5)
    res = bmesh.ops.create_cone(u.bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.5, radius2=0.5, depth=1.0)
    for v in res["verts"]: v.co = Vector((v.co.x, 0.35 + v.co.y * 0.3, v.co.z))   # a flattened rounded top
    u.tag(res["verts"], None)
    for i in range(1, 45):
        z = -0.5 + i / 45
        u.box(X["mortar"], -0.52, 0.52, -0.5, 0.45, z - 0.0008, z + 0.0008)
    return u.build(c)

# ------------------------------------------------------------------ Ashvale's south gate

def av_gate(c, X):          # box (6, 3.6, 0.4): two plank leaves, iron straps and studs, ring handles
    u = U("AV_Gate", (0.35, 0.25, 0.17))
    for s in (-1, 1):
        for i in range(6):
            x0 = s * 0.002 + (0.0 if s > 0 else -0.5) + i * (0.5 / 6)
            u.box(None, x0 + 0.002, x0 + 0.5 / 6 - 0.002, -0.5, 0.5, -0.5, 0.5)
    for y in (-0.33, 0.0, 0.33):
        u.box(X["iron"], -0.49, 0.49, y - 0.025, y + 0.025, -0.65, 0.65)
        for k in range(12):
            x = -0.46 + k * (0.92 / 11)
            u.box(X["iron"], x - 0.006, x + 0.006, y - 0.01, y + 0.01, -0.8, 0.8)
    for s in (-1, 1):
        u.box(X["iron"], s * 0.06 - 0.008, s * 0.06 + 0.008, -0.12, -0.04, -1.0, -0.5)
        u.box(X["iron"], s * 0.06 - 0.015, s * 0.06 + 0.015, -0.14, -0.13, -1.1, -0.5)
    u.box(X["groove"], -0.003, 0.003, -0.5, 0.5, -0.52, 0.52)
    return u.build(c)

# ------------------------------------------------------------------ the Saltreach cemetery (behind the Sea Chapel)

def prism(u, m, pts, z0, z1):
    """an outline in the x-y plane (counter-clockwise), extruded from z0 to z1"""
    bm = u.bm
    a = [bm.verts.new((x, y, z0)) for (x, y) in pts]; b = [bm.verts.new((x, y, z1)) for (x, y) in pts]
    bm.faces.new(a[::-1]); bm.faces.new(b)
    n = len(pts)
    for k in range(n):
        j = (k + 1) % n; bm.faces.new((a[k], a[j], b[j], b[k]))
    u.tag(a + b, m)

def carve(u, X, marks):
    """shallow carving on both faces of a stone (x0, x1, y0, y1 in unit space)"""
    for (x0, x1, y0, y1) in marks:
        u.box(X["carve"], x0, x1, y0, y1, 0.47, 0.53); u.box(X["carve"], x0, x1, y0, y1, -0.53, -0.47)

def moss(u, X, rng, n):
    for _ in range(n):
        x = rng.uniform(-0.45, 0.35); y = rng.uniform(-0.38, -0.12); w = rng.uniform(0.05, 0.12); h = rng.uniform(0.03, 0.06)
        z = 0.5 if rng.random() < 0.5 else -0.53
        u.box(X["moss"], x, x + w, y, y + h, z, z + 0.03)

def arc(cx, cy, rx, ry, a0, a1, n):
    return [(cx + math.cos(math.radians(a0 + (a1 - a0) * k / n)) * rx, cy + math.sin(math.radians(a0 + (a1 - a0) * k / n)) * ry) for k in range(n + 1)]

def sc_grave_a(c, X):       # box (0.7, 1.1, 0.18): a round-topped headstone, carved cross and lines, a plinth
    u = U("SC_Grave_A", (0.55, 0.55, 0.53)); rng = random.Random(1)
    prism(u, None, [(-0.5, -0.5), (0.5, -0.5)] + arc(0, 0.15, 0.5, 0.35, 0, 180, 14)[:-1] + [(-0.5, 0.15)], -0.5, 0.5)
    carve(u, X, [(-0.035, 0.035, -0.02, 0.36), (-0.15, 0.15, 0.2, 0.26), (-0.3, 0.3, -0.14, -0.11), (-0.24, 0.24, -0.22, -0.19), (-0.18, 0.18, -0.3, -0.27)])
    u.box(None, -0.58, 0.58, -0.5, -0.4, -1.1, 1.1)
    moss(u, X, rng, 3)
    return u.build(c)

def sc_grave_b(c, X):       # box (0.7, 1.1, 0.18): a stone cross on a stepped base
    u = U("SC_Grave_B", (0.55, 0.55, 0.53)); rng = random.Random(2)
    prism(u, None, [(-0.13, -0.32), (0.13, -0.32), (0.13, 0.12), (0.46, 0.12), (0.46, 0.3), (0.13, 0.3), (0.13, 0.5),
                    (-0.13, 0.5), (-0.13, 0.3), (-0.46, 0.3), (-0.46, 0.12), (-0.13, 0.12)], -0.5, 0.5)
    u.box(None, -0.42, 0.42, -0.5, -0.4, -1.6, 1.6); u.box(None, -0.3, 0.3, -0.4, -0.32, -1.1, 1.1)
    carve(u, X, [(-0.03, 0.03, -0.2, 0.05)])
    moss(u, X, rng, 2)
    return u.build(c)

def sc_grave_c(c, X):       # box (0.7, 1.1, 0.18): a gabled slab with a broken shoulder
    u = U("SC_Grave_C", (0.55, 0.55, 0.53)); rng = random.Random(3)
    prism(u, None, [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.1), (0.4, 0.17), (0.33, 0.14), (0.26, 0.31), (0.0, 0.5), (-0.5, 0.25)], -0.5, 0.5)
    carve(u, X, [(-0.22, 0.22, 0.05, 0.09), (-0.3, 0.26, -0.06, -0.03), (-0.26, 0.2, -0.14, -0.11)])
    u.box(None, -0.56, 0.56, -0.5, -0.42, -1.0, 1.0)
    moss(u, X, rng, 4)
    return u.build(c)

def sc_grave_d(c, X):       # box (0.7, 1.1, 0.18): an old weathered stone, worn uneven top, lichen
    u = U("SC_Grave_D", (0.5, 0.5, 0.48)); rng = random.Random(4)
    prism(u, None, [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.3), (0.42, 0.42), (0.2, 0.47), (0.05, 0.43), (-0.15, 0.5), (-0.42, 0.45), (-0.5, 0.34)], -0.5, 0.5)
    carve(u, X, [(-0.2, 0.2, 0.18, 0.21), (-0.28, 0.1, 0.05, 0.08)])
    moss(u, X, rng, 7)
    return u.build(c)

def sc_open_grave(c, X):    # box (0.9, 0.05, 1.9) on the ground: the dark pit (the object's colour), an earth lip, the dug pile and a spade
    u = U("SC_OpenGrave", (0.05, 0.04, 0.04)); earth = X["earth"]
    u.box(None, -0.42, 0.42, -0.5, 0.5, -0.46, 0.46)
    for (x0, x1, z0, z1) in [(-0.56, -0.42, -0.56, 0.56), (0.42, 0.56, -0.56, 0.56), (-0.42, 0.42, -0.56, -0.46), (-0.42, 0.42, 0.46, 0.56)]:
        u.box(earth, x0, x1, -0.5, 0.8, z0, z1)
    u.sphere(earth, 1.0, 0.0, 0.0, 0.45, 7.0, 0.42, seg=(10, 6), smooth=False, cut_below=0.0)
    u.sphere(earth, 0.85, 0.0, 0.32, 0.22, 3.5, 0.14, seg=(8, 5), smooth=False, cut_below=0.0)
    u.sphere(earth, 1.15, 0.0, -0.35, 0.18, 2.5, 0.12, seg=(8, 5), smooth=False, cut_below=0.0)
    u.cyl(X["wood"], 0.022, 3.0, 19.0, 8, cx=1.02, cz=0.12)
    u.box(X["wood"], 0.95, 1.09, 18.4, 19.4, 0.105, 0.135)
    return u.build(c)

def sc_cemetery_wall(c, X):  # box (36, 1.2, 0.5): dry stone in three courses (stones about 0.75 m), a coped top
    u = U("SC_CemeteryWall", (0.45, 0.44, 0.42)); rng = random.Random(5)
    u.box(None, -0.5, 0.5, -0.5, 0.42, -0.5, 0.5)
    for zf, out in ((0.5, 1), (-0.5, -1)):
        za, zb = sorted((zf, zf + out * 0.04))
        for i in range(1, 3):
            y = -0.5 + i * (0.92 / 3); u.box(X["mortar"], -0.5, 0.5, y - 0.012, y + 0.012, za, zb)
        for i in range(3):
            ya, yb = -0.5 + i * (0.92 / 3), -0.5 + (i + 1) * (0.92 / 3)
            x = -0.5 + rng.uniform(0.005, 0.02)
            while x < 0.495:
                u.box(X["mortar"], x - 0.0006, x + 0.0006, ya, yb, za, zb); x += rng.uniform(0.016, 0.026)
    u.box(X["stone"], -0.5, 0.5, 0.42, 0.52, -0.62, 0.62)
    u.box(X["stone"], -0.5, 0.5, 0.52, 0.58, -0.38, 0.38)
    x = -0.5
    while x < 0.49:
        u.box(X["mortar"], x - 0.0005, x + 0.0005, 0.42, 0.58, -0.64, 0.64); x += 0.03
    return u.build(c)

BUILDERS = [lh_wall, lh_window, lh_sill, lh_glass, lh_post, lh_band, lh_deck, lh_bar, lh_gpost, lh_ring, lh_dome, lh_vent, lh_vane,
            lh_disc, lh_plank, lh_step, lh_stairrail, lh_doorpost, lh_rock, lh_pedestal, lh_lens, lh_flame, lh_breakwater, lh_kerb, av_gate]
CEMETERY = [sc_grave_a, sc_grave_b, sc_grave_c, sc_grave_d, sc_open_grave, sc_cemetery_wall]

def build_all(builders=None, coll="Remesh"):
    c = bpy.data.collections.get(coll) or bpy.data.collections.new(coll)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    X = mats()
    X.update({"carve": mat("RMX_Carve", (0.27, 0.27, 0.26)), "moss": mat("RMX_Lichen", (0.33, 0.37, 0.29)),
              "earth": mat("RMX_Earth", (0.19, 0.13, 0.08)), "wood": mat("RMX_Wood", (0.42, 0.30, 0.19))})
    out = []
    for i, fn in enumerate(builders or BUILDERS):
        ob = fn(c, X); ob.location = ((i % 8) * 2.5, (i // 8) * 2.5, 0); out.append(ob.name)
    return out

def export_all(folder, coll="Remesh"):
    import os
    os.makedirs(folder, exist_ok=True)
    done = []
    for ob in bpy.data.collections[coll].objects:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep; done.append(ob.name)
    return done
