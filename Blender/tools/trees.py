# Ashvale tree sets, one per chapter's place (2026-10-27). Run in Blender: exec(open(path).read()); build_all()
# Stylized low-poly like the rest of the game: faceted leaf clusters (displaced icospheres, two leaf tones),
# tapered six-sided trunks and branches, origin at the foot of the trunk, Z up, 5-10 m tall.
#   TR0_* Chapter 0, the lake homestead: Spruce, ScotsPine, Birch
#   TR1_* Chapter I, Ashvale: Oak, Linden, FieldMaple
#   TR2_* Chapter II, Sunwell: DatePalm, DatePalmBent, Acacia
#   TR3_* Chapter III, Saltreach: WindPine, SaltSnag, Tamarisk
#   TR5_* Chapter V, Vellmark: Plane, Lime, Willow
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

def mat(name, c, rough=0.85):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,)
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = tuple(c) + (1,)
    return m

class Tree:
    def __init__(self, name, seed):
        self.name, self.bm, self.mats = name, bmesh.new(), []
        self.rng = random.Random(seed)

    def mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)

    def tube(self, m, pts, radii, n=6, cap_end=True, patch=None):
        pts = [Vector(p) for p in pts]
        rings = []
        prev_side = None
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 1, 0))
            side = (prev_side - t * prev_side.dot(t)).normalized() if prev_side is not None else t.cross(ref).normalized()
            prev_side = side
            up = t.cross(side).normalized()
            rings.append([self.bm.verts.new(p + (side * math.cos(2 * math.pi * k / n) + up * math.sin(2 * math.pi * k / n)) * radii[i]) for k in range(n)])
        k_ = self.mi(m)
        for i in range(len(rings) - 1):
            a, b = rings[i], rings[i + 1]
            for k in range(n):
                f = self.bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
                f.material_index = self.mi(patch) if patch is not None and self.rng.random() < 0.4 else k_
        if cap_end:
            f = self.bm.faces.new(rings[-1]); f.material_index = k_

    def blob(self, mats, c, r, sub=2, jitter=0.13, squash=1.0):
        """A faceted leaf cluster: an icosphere, its points pushed in and out, two leaf tones over its faces."""
        res = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=1.0)
        vs = res["verts"]
        off = Vector((self.rng.random() * 50, self.rng.random() * 50, self.rng.random() * 50))
        for v in vs:
            d = v.co.normalized()
            k = 1.0 + jitter * noise.noise(d * 2.2 + off) * 2.0 + self.rng.uniform(-jitter, jitter) * 0.5
            v.co = Vector((d.x * r[0] * k, d.y * r[1] * k, d.z * r[2] * k * squash)) + Vector(c)
        for f in {f for v in vs for f in v.link_faces}:
            f.material_index = self.mi(mats[0] if self.rng.random() < 0.62 else mats[1])

    def cone(self, mats, base, tip, r, n=8, jag=0.0):
        base, tip = Vector(base), Vector(tip)
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n + self.rng.uniform(-0.1, 0.1)
            rr = r * (1.0 if k % 2 == 0 else 1.0 - jag)
            ring.append(self.bm.verts.new(base + Vector((math.cos(a) * rr, math.sin(a) * rr, self.rng.uniform(-0.08, 0.08) * r))))
        apex = self.bm.verts.new(tip)
        under = self.bm.verts.new(base + Vector((0, 0, r * 0.18)))
        for k in range(n):
            j = (k + 1) % n
            f = self.bm.faces.new((ring[k], ring[j], apex)); f.material_index = self.mi(mats[0] if self.rng.random() < 0.6 else mats[1])
            f = self.bm.faces.new((ring[j], ring[k], under)); f.material_index = self.mi(mats[1])

    def frond(self, m, base, direction, length, width, droop, leaflets=9):
        """A palm frond: a drooping spine with a sawtooth of leaflets either side, two-sided."""
        d = Vector(direction).normalized()
        side = d.cross(Vector((0, 0, 1))).normalized()
        pts = []
        for i in range(leaflets + 1):
            t = i / leaflets
            p = Vector(base) + d * length * t + Vector((0, 0, 1)) * (length * 0.35 * t - droop * t * t * length)
            pts.append(p)
        k_ = self.mi(m)
        for i in range(leaflets):
            a, b = pts[i], pts[i + 1]
            w = width * (1.0 - (i / leaflets) ** 1.6) + 0.02
            for s in (-1, 1):
                tip = (a + b) / 2 + side * s * w + Vector((0, 0, -w * 0.45)) + (b - a) * 0.6
                va, vb, vt = self.bm.verts.new(a), self.bm.verts.new(b), self.bm.verts.new(tip)
                f1 = self.bm.faces.new((va, vb, vt) if s > 0 else (vb, va, vt)); f1.material_index = k_
                va2, vb2, vt2 = self.bm.verts.new(a + Vector((0, 0, -0.012))), self.bm.verts.new(b + Vector((0, 0, -0.012))), self.bm.verts.new(tip + Vector((0, 0, -0.012)))
                f2 = self.bm.faces.new((vb2, va2, vt2) if s > 0 else (va2, vb2, vt2)); f2.material_index = k_
        self.tube(m, pts, [0.05 * (1 - i / (len(pts))) + 0.01 for i in range(len(pts))], n=4)

    def build(self, coll, at):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        for p in me.polygons: p.use_smooth = False
        ob = bpy.data.objects.new(self.name, me)
        coll.objects.link(ob)
        ob.location = at
        return ob

def V(x, y, z): return Vector((x, y, z))

def bent(p0, lean, h, n=6, curve=0.0):
    """Points up a trunk of height h leaning toward lean (x, y per metre), curving more toward the top."""
    return [V(lean[0] * h * (i / n) ** (1 + curve), lean[1] * h * (i / n) ** (1 + curve), h * i / n) + p0 for i in range(n + 1)]

# ------------------------------------------------------------------ Chapter 0: the lake homestead (northern)

def spruce(coll, at, M):
    t = Tree("TR0_Spruce", 1)
    t.tube(M["bark"], [V(0, 0, 0), V(0, 0, 8.5)], [0.28, 0.08])
    tiers = 7
    for i in range(tiers):
        z0 = 1.1 + i * 1.0
        r = 2.3 * (1 - i / tiers) + 0.35
        t.cone((M["needle"], M["needle2"]), V(0, 0, z0), V(0, 0, z0 + 1.9), r, n=10, jag=0.28)
    return t.build(coll, at)

def scots_pine(coll, at, M):
    t = Tree("TR0_ScotsPine", 2)
    pts = bent(V(0, 0, 0), (0.06, 0.02), 8.2, curve=0.6)
    t.tube(M["bark_orange"], pts, [0.24, 0.21, 0.18, 0.16, 0.14, 0.12, 0.1])
    top = pts[-1]
    for (dx, dy, dz, r) in [(0, 0, 0.6, 1.5), (1.4, 0.3, -0.2, 1.2), (-1.3, -0.5, -0.1, 1.15), (0.3, 1.3, 0.1, 1.05), (-0.4, -1.4, -0.4, 1.0), (0.9, -0.9, 0.5, 0.9)]:
        c = top + V(dx, dy, dz)
        t.tube(M["bark_orange"], [top + V(0, 0, -1.2 + dz * 0.3), c], [0.09, 0.04], n=5)
        t.blob((M["needle"], M["needle2"]), c, (r, r, r * 0.55), jitter=0.2)
    return t.build(coll, at)

def birch(coll, at, M):
    t = Tree("TR0_Birch", 3)
    pts = bent(V(0, 0, 0), (0.04, -0.03), 7.8, curve=0.3)
    radii = [0.17, 0.15, 0.13, 0.11, 0.09, 0.07, 0.05]
    # the white trunk with dark bands: alternate segments
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        mid = a + (b - a) * 0.82
        t.tube(M["birch"], [a, mid], [radii[i], radii[i] * 0.97], n=6, cap_end=False)
        t.tube(M["birch_mark"], [mid, b], [radii[i] * 0.98, radii[i + 1]], n=6, cap_end=False)
    rng = random.Random(4)
    for k in range(9):
        z = 3.2 + k * 0.5
        a = k * 2.4
        base = V(0.04 * z, -0.03 * z, z)
        c = base + V(math.cos(a) * 1.0, math.sin(a) * 1.0, 0.7)
        t.tube(M["birch"], [base, c], [0.05, 0.02], n=4)
        t.blob((M["leaf_light"], M["leaf_light2"]), c, (0.62, 0.62, 0.78), jitter=0.2)
    t.blob((M["leaf_light"], M["leaf_light2"]), pts[-1] + V(0, 0, 0.3), (0.65, 0.65, 0.95), jitter=0.2)
    return t.build(coll, at)

# ------------------------------------------------------------------ Chapter I: Ashvale (broadleaf)

def oak(coll, at, M):
    t = Tree("TR1_Oak", 5)
    t.tube(M["bark"], [V(0, 0, 0), V(0.1, 0, 1.4), V(0.15, 0.05, 2.6)], [0.55, 0.45, 0.4], n=7)
    crown = [(0, 0, 5.4, 2.4), (2.3, 0.4, 4.6, 1.9), (-2.2, -0.6, 4.7, 2.0), (0.5, 2.2, 4.5, 1.8), (-0.6, -2.3, 4.6, 1.8), (1.5, -1.6, 5.6, 1.6), (-1.4, 1.5, 5.8, 1.6)]
    for (x, y, z, r) in crown:
        t.tube(M["bark"], [V(0.15, 0.05, 2.5), V(x * 0.6, y * 0.6, z - 1.0)], [0.26, 0.12], n=6)
        t.blob((M["leaf"], M["leaf2"]), V(x, y, z), (r, r, r * 0.8))
    return t.build(coll, at)

def linden(coll, at, M):
    t = Tree("TR1_Linden", 6)
    t.tube(M["bark"], [V(0, 0, 0), V(0, 0, 3.0)], [0.34, 0.26], n=7)
    for (x, y, z, rx, rz) in [(0, 0, 5.6, 2.1, 2.9), (0.9, 0.5, 4.3, 1.5, 1.4), (-0.9, -0.4, 4.4, 1.5, 1.4), (0.3, -0.8, 7.2, 1.3, 1.3)]:
        t.tube(M["bark"], [V(0, 0, 2.9), V(x * 0.7, y * 0.7, z - 1.2)], [0.18, 0.08], n=5)
        t.blob((M["leaf"], M["leaf2"]), V(x, y, z), (rx, rx, rz), jitter=0.12)
    return t.build(coll, at)

def field_maple(coll, at, M):
    t = Tree("TR1_FieldMaple", 7)
    t.tube(M["bark"], [V(0, 0, 0), V(-0.1, 0.05, 1.6)], [0.26, 0.2], n=6)
    for (x, y, z, r) in [(0, 0, 3.3, 1.7), (1.1, 0.2, 2.8, 1.2), (-1.0, -0.3, 2.9, 1.2), (0.2, 1.0, 3.0, 1.1)]:
        t.tube(M["bark"], [V(-0.1, 0.05, 1.5), V(x * 0.6, y * 0.6, z - 0.8)], [0.12, 0.06], n=5)
        t.blob((M["leaf_warm"], M["leaf"]), V(x, y, z), (r, r, r * 0.85), jitter=0.18)
    return t.build(coll, at)

# ------------------------------------------------------------------ Chapter II: Sunwell (desert)

def date_palm(coll, at, M, name, lean, curve, h, seed):
    t = Tree(name, seed)
    pts = bent(V(0, 0, 0), lean, h, n=10, curve=curve)
    for i in range(len(pts) - 1):          # ringed trunk: a bulge per segment
        a, b = pts[i], pts[i + 1]
        r = 0.26 - 0.008 * i
        t.tube(M["palm_bark"], [a, a + (b - a) * 0.75], [r, r * 0.92], n=7, cap_end=False)
        t.tube(M["palm_bark2"], [a + (b - a) * 0.75, b], [r * 1.07, r * 0.95], n=7, cap_end=False)
    top = pts[-1]
    t.blob((M["palm_bark2"], M["palm_bark"]), top, (0.35, 0.35, 0.3), sub=1, jitter=0.1)
    rng = random.Random(seed)
    n = 13
    for k in range(n):
        a = 2 * math.pi * k / n + rng.uniform(-0.15, 0.15)
        up = rng.uniform(-0.15, 0.55)
        d = V(math.cos(a), math.sin(a), up)
        t.frond(M["frond"] if k % 3 else M["frond2"], top + V(0, 0, 0.1), d, rng.uniform(2.6, 3.3), 0.42, rng.uniform(0.55, 0.85))
    for k in range(3):                      # date clusters under the crown
        a = k * 2.1
        t.blob((M["dates"], M["dates2"]), top + V(math.cos(a) * 0.35, math.sin(a) * 0.35, -0.35), (0.2, 0.2, 0.3), sub=1, jitter=0.2)
    return t.build(coll, at)

def acacia(coll, at, M):
    t = Tree("TR2_Acacia", 9)
    t.tube(M["bark_dry"], [V(0, 0, 0), V(0.2, 0, 1.6), V(0.1, 0.1, 2.4)], [0.24, 0.2, 0.18], n=6)
    for (x, y) in [(1.8, 0.6), (-1.6, 0.9), (0.4, -1.8), (-0.6, -1.2), (1.0, 1.6)]:
        mid = V(x * 0.5, y * 0.5, 3.4)
        t.tube(M["bark_dry"], [V(0.1, 0.1, 2.3), mid, V(x, y, 4.1)], [0.13, 0.08, 0.05], n=5)
    for (x, y, r) in [(0, 0, 2.8), (1.6, 0.7, 1.7), (-1.5, 0.8, 1.6), (0.5, -1.6, 1.6), (-0.8, -1.2, 1.4)]:
        t.blob((M["leaf_dry"], M["leaf_dry2"]), V(x, y, 4.4), (r, r, 0.45), jitter=0.2)
    return t.build(coll, at)

# ------------------------------------------------------------------ Chapter III: Saltreach (wind off the sea)

def wind_pine(coll, at, M):
    t = Tree("TR3_WindPine", 11)
    pts = [V(0, 0, 0), V(0.2, 0, 1.4), V(0.7, 0.1, 2.8), V(1.5, 0.15, 3.9), V(2.4, 0.2, 4.6), V(3.2, 0.3, 5.0)]
    t.tube(M["bark_grey"], pts, [0.3, 0.26, 0.22, 0.18, 0.14, 0.1], n=6)
    # the crown flattened and streaming downwind (+x)
    for (x, y, z, rx, ry, rz) in [(2.6, 0.2, 5.3, 2.2, 1.6, 0.6), (4.0, 0.4, 5.1, 1.5, 1.2, 0.45), (1.4, -0.6, 4.7, 1.3, 1.0, 0.5), (3.2, 1.0, 4.8, 1.2, 1.0, 0.45)]:
        t.blob((M["needle_dark"], M["needle"]), V(x, y, z), (rx, ry, rz), jitter=0.18)
    t.tube(M["bark_grey"], [V(0.7, 0.1, 2.8), V(-0.5, 0.3, 3.4), V(-0.4, 0.4, 3.9)], [0.08, 0.05, 0.02], n=4)   # a dead branch on the weather side
    return t.build(coll, at)

def salt_snag(coll, at, M):
    t = Tree("TR3_SaltSnag", 12)
    t.tube(M["drift"], [V(0, 0, 0), V(0.1, 0.1, 2.0), V(0.3, 0.0, 3.6), V(0.4, -0.1, 4.8)], [0.32, 0.26, 0.18, 0.08], n=6)
    for (a, b, c) in [((0.1, 0.1, 2.2), (1.4, 0.4, 3.4), (2.0, 0.6, 3.6)), ((0.2, 0.0, 3.0), (-0.9, -0.5, 4.0), (-1.3, -0.4, 4.6)), ((0.35, 0.0, 3.9), (0.9, -1.0, 4.9), (1.0, -1.3, 5.3)), ((0.1, 0.1, 1.4), (-0.8, 0.8, 2.0), (-1.1, 1.1, 2.0))]:
        t.tube(M["drift"], [V(*a), V(*b), V(*c)], [0.1, 0.06, 0.02], n=5)
    for k in range(5):     # roots gripping the sand
        ang = k * 1.3
        t.tube(M["drift"], [V(0, 0, 0.3), V(math.cos(ang) * 0.6, math.sin(ang) * 0.6, 0.05), V(math.cos(ang) * 1.1, math.sin(ang) * 1.1, -0.1)], [0.12, 0.07, 0.02], n=5)
    return t.build(coll, at)

def tamarisk(coll, at, M):
    t = Tree("TR3_Tamarisk", 13)
    for k in range(4):
        ang = k * 1.6
        top = V(math.cos(ang) * 0.8, math.sin(ang) * 0.8, 2.4 + k * 0.2)
        t.tube(M["bark_grey"], [V(math.cos(ang) * 0.1, math.sin(ang) * 0.1, 0), V(math.cos(ang) * 0.4, math.sin(ang) * 0.4, 1.2), top], [0.1, 0.07, 0.04], n=5)
        t.blob((M["tamarisk"], M["tamarisk2"]), top + V(0, 0, 0.3), (1.0, 1.0, 1.3), jitter=0.25)
    t.blob((M["tamarisk"], M["tamarisk_pink"]), V(0, 0, 3.0), (1.1, 1.1, 1.2), jitter=0.25)
    return t.build(coll, at)

# ------------------------------------------------------------------ Chapter V: Vellmark (city avenues and gardens)

def plane_tree(coll, at, M):
    t = Tree("TR5_Plane", 15)
    # the mottled bark: patches of a second colour as alternating rings
    pts = bent(V(0, 0, 0), (0.02, 0.0), 4.2, n=8)
    t.tube(M["plane_bark"], pts, [0.38 - i * 0.022 for i in range(len(pts))], n=8, patch=M["plane_bark2"])
    for (x, y, z, r) in [(0, 0, 7.2, 2.6), (2.0, 0.6, 6.0, 2.0), (-2.0, -0.4, 6.1, 2.0), (0.4, 2.0, 6.2, 1.8), (-0.4, -2.0, 6.3, 1.8)]:
        t.tube(M["plane_bark"], [V(0.08, 0, 4.1), V(x * 0.55, y * 0.55, z - 1.4)], [0.2, 0.09], n=5)
        t.blob((M["leaf"], M["leaf2"]), V(x, y, z), (r, r, r * 0.75))
    return t.build(coll, at)

def lime(coll, at, M):
    t = Tree("TR5_Lime", 16)
    t.tube(M["bark"], [V(0, 0, 0), V(0, 0, 3.4)], [0.22, 0.17], n=6)
    t.blob((M["leaf"], M["leaf2"]), V(0, 0, 4.9), (1.9, 1.9, 1.75), sub=2, jitter=0.05)   # clipped: a neat ball
    return t.build(coll, at)

def willow(coll, at, M):
    t = Tree("TR5_Willow", 17)
    t.tube(M["bark"], [V(0, 0, 0), V(0.3, 0, 1.5), V(0.4, 0.1, 2.8)], [0.45, 0.38, 0.32], n=7)
    rng = random.Random(17)
    heads = [(0, 0, 5.4), (1.8, 0.4, 4.8), (-1.6, -0.4, 4.9), (0.4, 1.7, 4.8), (-0.3, -1.8, 4.8)]
    for (x, y, z) in heads:
        t.tube(M["bark"], [V(0.4, 0.1, 2.7), V(x * 0.6, y * 0.6, z - 0.4)], [0.2, 0.08], n=5)
        t.blob((M["willow"], M["willow2"]), V(x, y, z), (1.6, 1.6, 0.9), jitter=0.14)
    # the hanging curtain: long drooping strands round the crown's edge
    for k in range(64):
        a = 2 * math.pi * k / 64 + rng.uniform(-0.05, 0.05)
        rad = rng.uniform(2.2, 3.0)
        top = V(math.cos(a) * rad, math.sin(a) * rad, 4.7 - (rad - 2.2) * 0.5)
        low = top + V(math.cos(a) * 0.3, math.sin(a) * 0.3, -rng.uniform(2.4, 3.8))
        t.tube(M["willow2"] if k % 3 else M["willow"], [top, top + (low - top) * 0.45 + V(math.cos(a) * 0.12, math.sin(a) * 0.12, 0), low], [0.11, 0.09, 0.02], n=4)
    return t.build(coll, at)

# ------------------------------------------------------------------ build

def materials():
    return {
        "bark": mat("TR_Bark", (0.26, 0.17, 0.10)), "bark_orange": mat("TR_BarkPine", (0.45, 0.22, 0.10)),
        "bark_grey": mat("TR_BarkGrey", (0.30, 0.27, 0.24)), "bark_dry": mat("TR_BarkDry", (0.32, 0.24, 0.17)),
        "birch": mat("TR_Birch", (0.86, 0.84, 0.78)), "birch_mark": mat("TR_BirchMark", (0.12, 0.11, 0.10)),
        "needle": mat("TR_Needle", (0.10, 0.26, 0.15)), "needle2": mat("TR_Needle2", (0.14, 0.32, 0.17)), "needle_dark": mat("TR_NeedleDark", (0.07, 0.18, 0.12)),
        "leaf": mat("TR_Leaf", (0.22, 0.42, 0.14)), "leaf2": mat("TR_Leaf2", (0.30, 0.50, 0.17)), "leaf_warm": mat("TR_LeafWarm", (0.45, 0.50, 0.15)),
        "leaf_light": mat("TR_LeafLight", (0.42, 0.58, 0.20)), "leaf_light2": mat("TR_LeafLight2", (0.55, 0.66, 0.25)),
        "palm_bark": mat("TR_PalmBark", (0.40, 0.30, 0.18)), "palm_bark2": mat("TR_PalmBark2", (0.30, 0.21, 0.12)),
        "frond": mat("TR_Frond", (0.28, 0.45, 0.16)), "frond2": mat("TR_Frond2", (0.45, 0.50, 0.20)),
        "dates": mat("TR_Dates", (0.70, 0.38, 0.10)), "dates2": mat("TR_Dates2", (0.55, 0.22, 0.08)),
        "leaf_dry": mat("TR_LeafDry", (0.36, 0.42, 0.16)), "leaf_dry2": mat("TR_LeafDry2", (0.46, 0.48, 0.20)),
        "drift": mat("TR_Driftwood", (0.62, 0.60, 0.55)),
        "tamarisk": mat("TR_Tamarisk", (0.30, 0.40, 0.28)), "tamarisk2": mat("TR_Tamarisk2", (0.38, 0.46, 0.32)), "tamarisk_pink": mat("TR_TamariskPink", (0.72, 0.45, 0.52)),
        "plane_bark": mat("TR_PlaneBark", (0.36, 0.34, 0.26)), "plane_bark2": mat("TR_PlaneBark2", (0.58, 0.56, 0.42)),
        "willow": mat("TR_Willow", (0.38, 0.52, 0.20)), "willow2": mat("TR_Willow2", (0.48, 0.60, 0.26)),
    }

def collection(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    return c

def build_all():
    M = materials()
    sets = [
        ("Trees_Ch0", [spruce, scots_pine, birch]),
        ("Trees_Ch1", [oak, linden, field_maple]),
        ("Trees_Ch2", [lambda c, a, M: date_palm(c, a, M, "TR2_DatePalm", (0.03, 0.0), 0.4, 8.0, 21),
                       lambda c, a, M: date_palm(c, a, M, "TR2_DatePalmBent", (0.32, 0.05), 1.2, 6.8, 22), acacia]),
        ("Trees_Ch3", [wind_pine, salt_snag, tamarisk]),
        ("Trees_Ch5", [plane_tree, lime, willow]),
    ]
    out = []
    for row, (cname, fns) in enumerate(sets):
        c = collection(cname)
        for i, fn in enumerate(fns):
            out.append(fn(c, V(i * 9.0, row * 14.0, 0), M).name)
    return out

def export_all(folder):
    import os
    os.makedirs(folder, exist_ok=True)
    done = []
    for c in [c for c in bpy.data.collections if c.name.startswith("Trees_")]:
        for ob in c.objects:
            keep = ob.location.copy(); ob.location = (0, 0, 0)
            bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
            bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                     apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                     use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
            ob.location = keep; done.append(ob.name)
    return done
