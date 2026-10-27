# Chapter II desert creatures (2026-10-27): scorpion, giant scorpion, cobra, jackal, scarab, vulture.
# Run in Blender: exec(open(path).read()); build_all()
# The game animates these in code (Scripts/AI/CreatureVisual.cs); it finds the parts by name:
#   an empty root named after the creature; "Body"; legs "Leg_L0".. "Leg_R0".. (pivot at the hip; the walk swings
#   them about the x axis); "Tail" (pivot at its base; the scorpion's tail is raised about x, the snake's sways
#   about z); the vulture's wings are Leg_L0 / Leg_R0 (pivot at the shoulder, flapped about the forward axis).
# Front is -Y, up is Z, feet on Z = 0; materials whose names start with Chitin / Hide / Fur are tinted with the
# enemy's colour in game, the rest keep the colours below.
import bpy, bmesh, math
from mathutils import Vector, Matrix

def mat(name, c, rough=0.6, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit is not None:
        b.inputs["Emission Color"].default_value = tuple(emit) + (1,)
        b.inputs["Emission Strength"].default_value = 1.2
    m.diffuse_color = tuple(c) + (1,)
    return m

class Mesh:
    """Shapes in world coordinates, gathered into one object whose origin is put at a pivot."""
    def __init__(self, name):
        self.name, self.bm, self.mats, self.smooth = name, bmesh.new(), [], []

    def _mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)

    def _tag(self, verts, m, smooth=True):
        k = self._mi(m)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = k; f.smooth = smooth

    def ellipsoid(self, m, c, r, seg=(16, 10), rot=None, smooth=True):
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=seg[0], v_segments=seg[1], radius=1.0)
        R = (rot.to_matrix().to_4x4() if rot is not None else Matrix.Identity(4))
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(c) @ R @ Matrix.Diagonal(tuple(r) + (1,)), verts=res["verts"])
        self._tag(res["verts"], m, smooth)
        return res["verts"]

    def box(self, m, c, size, rot=(0, 0, 0), smooth=False):
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        R = Matrix.Rotation(math.radians(rot[2]), 4, 'Z') @ Matrix.Rotation(math.radians(rot[1]), 4, 'Y') @ Matrix.Rotation(math.radians(rot[0]), 4, 'X')
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(c) @ R @ Matrix.Diagonal(tuple(size) + (1,)), verts=res["verts"])
        self._tag(res["verts"], m, smooth)

    def tube(self, m, pts, radii, n=10, cap=True, flat=1.0, mats=None, smooth=True):
        """A tube through points with a radius per point (flat < 1 squashes it vertically). mats: per-segment
        material list (bands)."""
        pts = [Vector(p) for p in pts]
        rings = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((0, 1, 0))
            side = t.cross(up).normalized(); up2 = side.cross(t).normalized()
            r = radii[i]
            rings.append([self.bm.verts.new(p + side * math.cos(2 * math.pi * k / n) * r + up2 * math.sin(2 * math.pi * k / n) * r * flat) for k in range(n)])
        allv = [v for rg in rings for v in rg]
        faces = []
        for i in range(len(rings) - 1):
            a, b = rings[i], rings[i + 1]
            seg = []
            for k in range(n):
                j = (k + 1) % n
                seg.append(self.bm.faces.new((a[k], a[j], b[j], b[k])))
            faces.append(seg)
        if cap:
            self.bm.faces.new(rings[0][::-1]); self.bm.faces.new(rings[-1])
        self._tag(allv, m, smooth)
        if mats:
            for i, seg in enumerate(faces):
                k = self._mi(mats[i % len(mats)])
                for f in seg: f.material_index = k

    def cone(self, m, base, tip, r, n=8, smooth=False):
        base, tip = Vector(base), Vector(tip)
        t = (tip - base).normalized()
        up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((0, 1, 0))
        side = t.cross(up).normalized(); up2 = side.cross(t).normalized()
        ring = [self.bm.verts.new(base + side * math.cos(2 * math.pi * k / n) * r + up2 * math.sin(2 * math.pi * k / n) * r) for k in range(n)]
        apex = self.bm.verts.new(tip)
        for k in range(n):
            self.bm.faces.new((ring[k], ring[(k + 1) % n], apex))
        self.bm.faces.new(ring[::-1])
        self._tag(ring + [apex], m, smooth)

    def build(self, parent, pivot, coll):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        bmesh.ops.translate(self.bm, vec=-Vector(pivot), verts=self.bm.verts)
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        coll.objects.link(ob)
        ob.parent = parent
        ob.location = Vector(pivot) - parent.location   # the roots are never turned or scaled
        return ob

def root(name, coll, at):
    e = bpy.data.objects.new(name, None)
    coll.objects.link(e)
    e.empty_display_size = 0.3
    e.location = at
    return e

def collection(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    return c

def V(x, y, z): return Vector((x, y, z))

# ============================================================== scorpions

def scorpion(name, at, giant=False):
    c = collection("C_" + name)
    ox = V(*at)
    r = root(name, c, ox)
    chit = mat("Chitin_" + name, (0.45, 0.22, 0.15) if giant else (0.70, 0.50, 0.28), 0.45)
    mark = mat("Mark_" + name, (0.22, 0.10, 0.06) if giant else (0.36, 0.22, 0.10), 0.5)
    sting = mat("Sting", (0.10, 0.07, 0.05), 0.3)
    eye = mat("Eye_Glow_Red", (1.0, 0.25, 0.1), 0.3, emit=(1.0, 0.25, 0.1))
    k = 1.0
    b = Mesh("Body")
    # cephalothorax and the segmented back
    b.ellipsoid(chit, ox + V(0, -0.22, 0.30), (0.25, 0.27, 0.095))
    b.ellipsoid(mark, ox + V(0, -0.22, 0.33), (0.15, 0.17, 0.07))
    for i in range(5):
        y = -0.02 + i * 0.105; w = 0.25 - i * 0.012
        b.ellipsoid(chit, ox + V(0, y, 0.30), (w, 0.075, 0.10))
        b.ellipsoid(mark, ox + V(0, y - 0.025, 0.372), (w * 0.72, 0.03, 0.02))
        if giant:
            for s in (-1, 1): b.cone(mark, ox + V(s * w * 0.55, y, 0.36), ox + V(s * w * 0.75, y + 0.02, 0.52), 0.035)
    # eyes: two on the top, a pair on each side
    for s in (-1, 1):
        b.ellipsoid(eye, ox + V(s * 0.05, -0.38, 0.40), (0.028, 0.028, 0.028))
        b.ellipsoid(eye, ox + V(s * 0.16, -0.43, 0.34), (0.018, 0.018, 0.018))
    # pincers: arm, forearm, the claw (palm and two fingers)
    for s in (-1, 1):
        sh = ox + V(s * 0.16, -0.42, 0.30)
        el = ox + V(s * 0.38, -0.58, 0.32)
        wr = ox + V(s * 0.30, -0.86, 0.32)
        b.tube(chit, [sh, el], [0.05, 0.045], n=8)
        b.tube(chit, [el, wr], [0.045, 0.05], n=8)
        palm = wr + V(0, -0.10, 0)
        cw = 1.35 if giant else 1.0
        b.ellipsoid(chit, palm, (0.09 * cw, 0.14 * cw, 0.07 * cw))
        b.tube(mark, [palm + V(s * 0.03, -0.10 * cw, 0.0), palm + V(s * 0.0, -0.26 * cw, 0.0), palm + V(-s * 0.04, -0.33 * cw, 0.0)], [0.045 * cw, 0.03 * cw, 0.01], n=8)
        b.tube(mark, [palm + V(-s * 0.05, -0.10 * cw, 0.0), palm + V(-s * 0.07, -0.22 * cw, 0.0), palm + V(-s * 0.03, -0.28 * cw, 0.0)], [0.035 * cw, 0.025 * cw, 0.01], n=8)
    # mouthparts
    for s in (-1, 1): b.cone(mark, ox + V(s * 0.04, -0.47, 0.28), ox + V(s * 0.02, -0.55, 0.26), 0.025)
    b.build(r, ox, c)
    # legs: four a side, hip at the body's flank, knee up and out, the foot on the ground
    for i in range(4):
        y = -0.22 + i * 0.12
        for s, side in ((-1, "L"), (1, "R")):
            hip = ox + V(s * 0.16, y, 0.28)
            knee = hip + V(s * 0.17, 0.03 * (i - 1.5), 0.15)
            foot = hip + V(s * 0.27, 0.09 * (i - 1.5), -0.27)
            g = Mesh("Leg_%s%d" % (side, i))
            g.tube(chit, [hip, knee], [0.042, 0.036], n=7)
            g.ellipsoid(mark, knee, (0.04, 0.04, 0.04), seg=(8, 6))
            g.tube(mark if giant else chit, [knee, foot], [0.034, 0.014], n=7)
            g.build(r, hip, c)
    # tail: five segments arching up and forward, the bulb and the sting at the end
    t = Mesh("Tail")
    base = ox + V(0, 0.46, 0.31)
    pts = [base, base + V(0, 0.16, 0.10), base + V(0, 0.24, 0.30), base + V(0, 0.20, 0.52), base + V(0, 0.06, 0.68), base + V(0, -0.12, 0.72)]
    for i in range(len(pts) - 1):
        t.ellipsoid(chit if i % 2 == 0 else mark if giant else chit, (pts[i] + pts[i + 1]) / 2, (0.075 - i * 0.006, ((pts[i + 1] - pts[i]).length) * 0.62, 0.075 - i * 0.006),
                    rot=(pts[i + 1] - pts[i]).to_track_quat('Y', 'Z'))
        if giant: t.cone(mark, (pts[i] + pts[i + 1]) / 2 + V(0, 0.02, 0.05), (pts[i] + pts[i + 1]) / 2 + V(0, 0.06, 0.15), 0.025)
    bulb = pts[-1] + V(0, -0.05, -0.03)
    t.ellipsoid(mark, bulb, (0.07, 0.09, 0.07))
    t.cone(sting, bulb + V(0, -0.06, -0.02), bulb + V(0, -0.14, -0.16), 0.03, n=8)
    t.build(r, base, c)
    return r

# ============================================================== scarab

def scarab(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    shell = mat("Chitin_Scarab", (0.20, 0.45, 0.30), 0.25, 0.5)
    dark = mat("Scarab_Dark", (0.05, 0.07, 0.06), 0.4)
    gold = mat("Mark_Gold", (0.85, 0.62, 0.22), 0.35, 0.8)
    eye = mat("Eye_Glow_Red", (1.0, 0.25, 0.1), 0.3, emit=(1.0, 0.25, 0.1))
    b = Mesh("Body")
    # the elytra: two domed halves with a seam, the pronotum, the head with its horn
    b.ellipsoid(shell, ox + V(0, 0.08, 0.27), (0.25, 0.32, 0.17), seg=(20, 12))
    b.ellipsoid(dark, ox + V(0, 0.08, 0.27), (0.012, 0.322, 0.172), seg=(8, 12))     # the seam between the wing cases
    b.ellipsoid(gold, ox + V(0, 0.08, 0.235), (0.256, 0.326, 0.025), seg=(20, 6))    # a gold rim
    for s in (-1, 1): b.ellipsoid(gold, ox + V(s * 0.12, 0.02, 0.41), (0.05, 0.08, 0.02), seg=(10, 6))
    b.ellipsoid(shell, ox + V(0, -0.24, 0.27), (0.22, 0.14, 0.12))
    b.ellipsoid(dark, ox + V(0, -0.40, 0.22), (0.12, 0.09, 0.07))
    b.cone(gold, ox + V(0, -0.43, 0.25), ox + V(0, -0.52, 0.46), 0.04)
    for s in (-1, 1):
        b.cone(dark, ox + V(s * 0.06, -0.46, 0.19), ox + V(s * 0.02, -0.56, 0.17), 0.025)
        b.ellipsoid(eye, ox + V(s * 0.09, -0.43, 0.25), (0.022, 0.022, 0.022))
        b.cone(dark, ox + V(s * 0.05, -0.45, 0.27), ox + V(s * 0.16, -0.58, 0.36), 0.012)   # antennae
    b.ellipsoid(dark, ox + V(0, 0.06, 0.16), (0.20, 0.32, 0.06))   # the underside
    b.build(r, ox, c)
    for i in range(3):
        y = -0.20 + i * 0.18
        for s, side in ((-1, "L"), (1, "R")):
            hip = ox + V(s * 0.16, y, 0.17)
            knee = hip + V(s * 0.12, 0.0, 0.07)
            foot = hip + V(s * 0.22, 0.05 * (i - 1), -0.17)
            g = Mesh("Leg_%s%d" % (side, i))
            g.tube(dark, [hip, knee, foot], [0.028, 0.024, 0.01], n=6)
            g.build(r, hip, c)
    return r

# ============================================================== cobra

def cobra(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    scales = mat("Hide_Cobra", (0.62, 0.55, 0.25), 0.5)
    band = mat("Mark_Cobra", (0.22, 0.17, 0.08), 0.5)
    belly = mat("Belly_Cobra", (0.72, 0.62, 0.38), 0.6)
    eye = mat("Eye_Snake", (0.95, 0.75, 0.10), 0.2, emit=(0.6, 0.45, 0.05))
    tongue = mat("Tongue", (0.6, 0.05, 0.08), 0.4)
    fang = mat("Fang", (0.95, 0.93, 0.85), 0.3)
    b = Mesh("Body")
    # the rearing neck: up from the coils, leaning forward, the head level
    neck = [ox + V(0, 0.10, 0.12), ox + V(0, 0.02, 0.32), ox + V(0, -0.06, 0.55), ox + V(0, -0.10, 0.75), ox + V(0, -0.14, 0.88), ox + V(0, -0.22, 0.95)]
    b.tube(scales, neck, [0.11, 0.105, 0.095, 0.09, 0.08, 0.07], n=12, mats=[scales, band, scales, scales, band])
    # the hood: a wide flat oval behind the head, the eye-spots on its back, scale rows
    hood_c = ox + V(0, -0.05, 0.80)
    b.ellipsoid(scales, hood_c, (0.26, 0.04, 0.22), seg=(18, 10))
    b.ellipsoid(belly, hood_c + V(0, -0.03, 0), (0.17, 0.02, 0.17), seg=(14, 8))
    for s in (-1, 1):
        b.ellipsoid(band, hood_c + V(s * 0.11, 0.03, 0.04), (0.06, 0.015, 0.06), seg=(10, 6))
        b.ellipsoid(belly, hood_c + V(s * 0.11, 0.04, 0.04), (0.03, 0.012, 0.03), seg=(8, 6))
    # the head: a wedge snout, eyes, fangs, a forked tongue
    head = ox + V(0, -0.30, 0.96)
    b.ellipsoid(scales, head, (0.10, 0.15, 0.065))
    b.ellipsoid(band, head + V(0, 0.02, 0.05), (0.07, 0.10, 0.02))
    for s in (-1, 1):
        b.ellipsoid(eye, head + V(s * 0.075, -0.05, 0.03), (0.025, 0.025, 0.025))
        b.cone(fang, head + V(s * 0.04, -0.11, -0.03), head + V(s * 0.035, -0.12, -0.09), 0.012)
    b.tube(tongue, [head + V(0, -0.14, -0.02), head + V(0, -0.24, -0.03)], [0.012, 0.01], n=6)
    for s in (-1, 1): b.tube(tongue, [head + V(0, -0.24, -0.03), head + V(s * 0.03, -0.30, -0.04)], [0.009, 0.004], n=5)
    b.build(r, ox, c)
    # the coils: two loops on the ground behind, tapering to the tip (the tail sways about its base)
    t = Mesh("Tail")
    base = ox + V(0, 0.10, 0.12)
    pts, radii = [], []
    for i in range(26):
        a = i / 25 * math.pi * 3.2
        rad = 0.34 - i * 0.008
        pts.append(base + V(math.sin(a) * rad, 0.30 - math.cos(a) * rad, 0.0 if i > 0 else 0.0) + V(0, 0, 0.11 - i * 0.0025))
        radii.append(max(0.02, 0.11 - i * 0.0035))
    t.tube(scales, pts, radii, n=10, flat=0.85, mats=[scales, scales, band])
    t.build(r, base, c)
    return r

# ============================================================== vulture

def vulture(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    feather = mat("Fur_Vulture", (0.35, 0.30, 0.28), 0.8)
    dark = mat("Vulture_Dark", (0.13, 0.11, 0.10), 0.8)
    ruff = mat("Ruff", (0.88, 0.85, 0.78), 0.9)
    skin = mat("Pink_Vulture", (0.80, 0.45, 0.40), 0.6)
    beak = mat("Beak", (0.85, 0.80, 0.62), 0.4)
    eye = mat("Eye_Glow_Red", (1.0, 0.25, 0.1), 0.3, emit=(1.0, 0.25, 0.1))
    H = 1.6
    b = Mesh("Body")
    b.ellipsoid(feather, ox + V(0, 0.05, H), (0.26, 0.42, 0.24))
    b.ellipsoid(dark, ox + V(0, 0.15, H - 0.10), (0.22, 0.30, 0.17))
    b.ellipsoid(ruff, ox + V(0, -0.26, H + 0.10), (0.22, 0.13, 0.15), seg=(14, 8))
    neck = [ox + V(0, -0.28, H + 0.14), ox + V(0, -0.40, H + 0.26), ox + V(0, -0.52, H + 0.25)]
    b.tube(skin, neck, [0.06, 0.05, 0.05], n=8)
    head = ox + V(0, -0.58, H + 0.25)
    b.ellipsoid(skin, head, (0.08, 0.11, 0.075))
    b.tube(beak, [head + V(0, -0.08, 0.01), head + V(0, -0.17, -0.0), head + V(0, -0.20, -0.06)], [0.04, 0.03, 0.01], n=8)
    for s in (-1, 1):
        b.ellipsoid(eye, head + V(s * 0.06, -0.03, 0.03), (0.018, 0.018, 0.018))
        # legs tucked up, talons hanging
        b.tube(skin, [ox + V(s * 0.10, 0.10, H - 0.16), ox + V(s * 0.11, 0.16, H - 0.34)], [0.03, 0.025], n=6)
        for k in range(3):
            b.cone(dark, ox + V(s * 0.11, 0.16, H - 0.34), ox + V(s * 0.11 + (k - 1) * 0.04, 0.10, H - 0.42), 0.012, n=5)
    b.build(r, ox, c)
    # the wings: from the shoulder outwards; coverts, then long primaries fanning at the end (span ~2 m each)
    for s, side in ((-1, "L"), (1, "R")):
        sh = ox + V(s * 0.20, -0.05, H + 0.08)
        g = Mesh("Leg_%s0" % side)
        g.ellipsoid(feather, sh + V(s * 0.55, 0.06, 0.0), (0.60, 0.26, 0.05), seg=(14, 8))
        g.ellipsoid(dark, sh + V(s * 1.20, 0.10, -0.01), (0.45, 0.22, 0.04), seg=(12, 8))
        for k in range(7):
            x = 0.95 + k * 0.14
            ln = 0.45 + 0.05 * math.sin(k / 6 * math.pi)
            g.box(dark if k % 2 else feather, sh + V(s * x, 0.22 + ln / 2, -0.02), (0.11, ln, 0.02), rot=(0, 0, s * (k * 6 - 10)))
        for k in range(5):   # finger primaries at the tip
            g.box(dark, sh + V(s * (1.75 + k * 0.05), 0.0 + k * 0.08, -0.01), (0.07, 0.40, 0.02), rot=(0, 0, s * (60 - k * 10)))
        g.build(r, sh, c)
    t = Mesh("Tail")
    tb = ox + V(0, 0.42, H - 0.02)
    for k in range(5):
        a = (k - 2) * 14
        t.box(dark if k % 2 else feather, tb + V(math.sin(math.radians(a)) * 0.18, 0.22, -0.02), (0.09, 0.40, 0.02), rot=(0, 0, -a))
    t.build(r, tb, c)
    return r

# ============================================================== jackal (from the approved Chapter 0 wolf)

def jackal(at, wolf_blend):
    """The wolf, made a jackal: slimmer, taller ears, a dark saddle down the back, a pale belly and muzzle,
    a black-tipped tail."""
    c = collection("C_Jackal")
    with bpy.data.libraries.load(wolf_blend, link=False) as (df, dt):
        dt.objects = [n for n in df.objects if n in ("Wolf", "Body", "Leg_L0", "Leg_L1", "Leg_R0", "Leg_R1", "Tail")]
    objs = {o.name.split(".")[0]: o for o in dt.objects if o is not None}
    for o in objs.values():
        c.objects.link(o)
        if o.type == 'MESH': o.data = o.data.copy()
    r = objs["Wolf"]; r.name = "Jackal"; r.location = V(*at)
    fur = mat("Fur_Jackal", (0.75, 0.55, 0.32), 0.8)
    saddle = mat("Saddle_Jackal", (0.18, 0.14, 0.11), 0.8)
    pale = mat("Pale_Jackal", (0.90, 0.84, 0.70), 0.85)
    bpy.context.view_layer.update()
    rinv = r.matrix_world.inverted()
    for n, o in objs.items():
        if o.type != 'MESH': continue
        me = o.data
        # swap the wolf's fur for the jackal's and add the markings by where faces are
        for i, m in enumerate(me.materials):
            if m and m.name.startswith("Fur"): me.materials[i] = fur
        for m in (saddle, pale):
            if m.name not in [x.name for x in me.materials if x]: me.materials.append(m)
        mi = {m.name: i for i, m in enumerate(me.materials) if m}
        mw = rinv @ o.matrix_world        # in the jackal's own frame (feet on z = 0)
        if n == "Body":
            zs = [(mw @ v.co).z for v in me.vertices]; ys = [(mw @ v.co).y for v in me.vertices]
            ztop = max(zs); yfront = min(ys)
            for p in me.polygons:
                if me.materials[p.material_index].name != "Fur_Jackal": continue
                rel = mw @ p.center
                if p.normal.z > 0.55 and -0.35 < rel.y < 0.65 and rel.z > 0.85: p.material_index = mi[saddle.name]
                elif p.normal.z < -0.35 or (rel.y < -0.62 and p.normal.z < 0.1 and rel.z < 1.05): p.material_index = mi[pale.name]
            # slimmer, and the ears taller and pointier: ear verts are the highest on the head
            for v in me.vertices:
                rel = mw @ v.co
                v.co.x *= 0.88
                if rel.z > ztop - 0.16 and rel.y < -0.35:
                    lift = (rel.z - (ztop - 0.16)) / 0.16
                    v.co.z += lift * 0.13
                    v.co.x *= 1.0 - lift * 0.25
                if rel.y < yfront + 0.16:      # a narrower muzzle
                    v.co.x *= 0.8
        if n == "Tail":
            ys = [(mw @ v.co).y for v in me.vertices]; zmin = min((mw @ v.co).z for v in me.vertices)
            for p in me.polygons:
                w = mw @ p.center
                if w.z < zmin + 0.12: p.material_index = mi[saddle.name]
            for v in me.vertices: v.co.x *= 0.8
        if n.startswith("Leg"):
            for v in me.vertices: v.co.x *= 0.85; v.co.y *= 0.85
            for p in me.polygons:
                if (mw @ p.center).z < 0.12: p.material_index = mi[pale.name]
        me.update()
    return r

def build_all(wolf_blend):
    out = [scorpion("Scorpion", (0, 0, 0)), scorpion("GiantScorpion", (3, 0, 0), giant=True), scarab("Scarab", (6, 0, 0)),
           cobra("Cobra", (9, 0, 0)), vulture("Vulture", (13, 0, 0)), jackal((17, 0, 0), wolf_blend)]
    return [o.name for o in out]

def export_all(folder):
    """Each creature to <folder>/<Name>.fbx (the root moved to the origin for the export)."""
    import os
    done = []
    for name in ("Scorpion", "GiantScorpion", "Scarab", "Cobra", "Vulture", "Jackal"):
        r = bpy.data.objects[name]
        # Blender keeps names unique (the second creature's "Body" is "Body.001"); the game looks parts up by exact
        # name, so for its export this creature's parts take the plain names (whoever had them gets a stand-in)
        for o in r.children_recursive:
            base = o.name.split(".")[0]
            if o.name == base: continue
            other = bpy.data.objects.get(base)
            if other is not None: other.name = base + "~" + (other.parent.name if other.parent else "x")
            o.name = base
        keep = r.location.copy(); r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keep
        done.append(name)
    return done
