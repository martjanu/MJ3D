# Mossfang Hollow entrance (2026-10-28, user's request: the old block entrance made menacing). Replaces the graybox
# Cliff / Rock L / Rock R / Lintel / Mouth boxes of "Mossfang Hollow Entrance" in the Town scene. The same footprint:
# about 13 m wide, 7.5 m tall, the mouth 3.6 m wide and 3.4 m tall, opening on the front (-Y in Blender = +Z in Unity,
# toward the village square); the origin is the middle of the threshold, on the ground.
#   a hill of broken rock round a black throat; pale fangs hanging from the lintel and rising from the floor (the
#   Hollow's name), moss on the tops and in tongues down the face, old mine timbers (one cracked and sagging), webs
#   in the mouth's upper corners, bones and a skull at the threshold, the guild's warning post with a slack chain,
#   and two iron torch baskets on stakes.
# Low-poly, flat shaded, seeded (a re-run makes the same rocks).
# Run in Blender: exec(open(path).read()); build(); then export(path_to_fbx)
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

def mat(name, c, rough=0.9, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit: b.inputs["Emission Color"].default_value = tuple(emit) + (1,); b.inputs["Emission Strength"].default_value = 1.5
    m.diffuse_color = tuple(c) + (1,)
    return m

def mats():
    return {"rock": mat("HE_Rock", (0.19, 0.18, 0.17)), "dark": mat("HE_RockDark", (0.07, 0.065, 0.06)),
            "moss": mat("HE_Moss", (0.12, 0.2, 0.07)), "fang": mat("HE_Fang", (0.70, 0.66, 0.55), 0.7),
            "void": mat("HE_Void", (0.004, 0.004, 0.005), 1.0), "wood": mat("HE_Wood", (0.22, 0.15, 0.09)),
            "iron": mat("HE_Iron", (0.08, 0.075, 0.07), 0.5, 0.6), "bone": mat("HE_Bone", (0.82, 0.77, 0.64), 0.75),
            "web": mat("HE_Web", (0.78, 0.78, 0.76), 0.6), "flame": mat("HE_Flame", (1.0, 0.55, 0.18), 0.5, 0.0, (1.0, 0.5, 0.15))}

class P:
    """one mesh, many parts, a material slot per part"""
    def __init__(s, name):
        s.name, s.bm, s.mats = name, bmesh.new(), []
    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def add(s, verts, faces, m):
        k = s.mi(m)
        vs = [s.bm.verts.new(v) for v in verts]
        for f in faces:
            try: s.bm.faces.new([vs[i] for i in f]).material_index = k
            except ValueError: pass
        return vs
    def merge(s, other_bm, m, xf):
        """copy a temporary bmesh in, transformed"""
        k = s.mi(m); lut = {}
        for v in other_bm.verts: lut[v] = s.bm.verts.new(xf @ v.co)
        for f in other_bm.faces:
            try: s.bm.faces.new([lut[v] for v in f.verts]).material_index = k
            except ValueError: pass
        other_bm.free()

    def rock(s, m, c, r, seed, rough=0.36, sub=2, rot=0.0, squash=None, tilt=(0.0, 0.0)):
        """a lumpy boulder: an icosphere pushed about by noise, scaled to radii r = (x, y, z)"""
        if max(r) > 2.0 and sub == 2: sub = 3          # big rocks need more facets, or they read as smooth domes
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        off = Vector((seed * 3.1, seed * 1.7, seed * 2.3))
        for v in bm.verts:
            d = v.co.normalized()
            k = 1.0 + rough * noise.noise(d * 1.6 + off) + rough * 0.6 * noise.noise(d * 3.4 + off * 2) + rough * 0.35 * noise.noise(d * 7.0 + off * 3)
            v.co = d * k
            if squash is not None and v.co.z < squash: v.co.z = squash   # a flat bottom where it meets the ground
        xf = Matrix.Translation(c) @ Matrix.Rotation(rot, 4, 'Z') @ Matrix.Rotation(tilt[0], 4, 'X') @ Matrix.Rotation(tilt[1], 4, 'Y') @ Matrix.Diagonal((r[0], r[1], r[2], 1.0))
        s.merge(bm, m, xf)

    def cone(s, m, base, tip, r, n=6, bend=Vector((0, 0, 0))):
        """a fang: n-sided, from a base ring of radius r to a point, with a slight curve (bend at the middle)"""
        axis = (tip - base); L = axis.length; ax = axis.normalized()
        side = ax.orthogonal().normalized(); up = ax.cross(side)
        rings = [(0.0, r), (0.45, r * 0.62), (0.8, r * 0.28)]
        verts = []
        for t, rr in rings:
            c = base + axis * t + bend * math.sin(math.pi * t)
            for i in range(n):
                a = 2 * math.pi * i / n
                verts.append(c + (side * math.cos(a) + up * math.sin(a)) * rr)
        verts.append(tip); verts.append(base)
        faces = []
        for ri in range(2):
            for i in range(n):
                j = (i + 1) % n
                faces.append((ri * n + i, ri * n + j, (ri + 1) * n + j, (ri + 1) * n + i))
        tipi, basei = 3 * n, 3 * n + 1
        for i in range(n):
            j = (i + 1) % n
            faces.append((2 * n + i, 2 * n + j, tipi)); faces.append((j, i, basei))
        s.add(verts, faces, m)

    def box(s, m, c, size, rot=(0, 0, 0)):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        xf = Matrix.Translation(c) @ (Matrix.Rotation(rot[2], 4, 'Z') @ Matrix.Rotation(rot[1], 4, 'Y') @ Matrix.Rotation(rot[0], 4, 'X')) @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
        s.merge(bm, m, xf)

    def rod(s, m, a, b, r, n=6):
        """a round bar from a to b (posts, bones, chain links' straight parts)"""
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=1.0)
        d = (b - a); L = d.length
        q = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        xf = Matrix.Translation((a + b) / 2) @ q @ Matrix.Diagonal((1, 1, L, 1))
        s.merge(bm, m, xf)

    def ball(s, m, c, r, sub=1):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        s.merge(bm, m, Matrix.Translation(c) @ Matrix.Diagonal((r[0], r[1], r[2], 1.0)))

    def build(s, coll):
        bmesh.ops.remove_doubles(s.bm, verts=s.bm.verts, dist=0.0005)
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        uv = s.bm.loops.layers.uv.new("UVMap")
        for f in s.bm.faces:
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for l in f.loops:
                c = l.vert.co
                l[uv].uv = (c.y * 0.25, c.z * 0.25) if ax == 0 else (c.x * 0.25, c.z * 0.25) if ax == 1 else (c.x * 0.25, c.y * 0.25)
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(m)
        for p in me.polygons: p.use_smooth = False
        ob = bpy.data.objects.new(s.name, me); coll.objects.link(ob)
        return ob

HALF, MOUTH_H = 1.8, 3.4      # half the mouth's width, its height

def hill(p, X, rng):
    # the two jaws of rock either side of the mouth, and the lintel slab over it
    p.rock(X["rock"], Vector((-4.4, 0.6, 2.1)), (2.6, 2.4, 2.6), 1, squash=-0.8)
    p.rock(X["rock"], Vector((4.5, 0.7, 2.3)), (2.7, 2.5, 2.8), 2, squash=-0.8)
    p.rock(X["rock"], Vector((-6.3, 1.6, 1.3)), (1.8, 2.0, 1.8), 3, squash=-0.7)
    p.rock(X["rock"], Vector((6.4, 1.8, 1.2)), (1.7, 2.0, 1.7), 4, squash=-0.7)
    p.rock(X["rock"], Vector((0.0, 0.9, 4.75)), (3.9, 2.0, 1.45), 5, rough=0.18)              # the lintel
    # the hill behind: tiers of broken rock climbing back and up
    for i, (x, y, z, rx, ry, rz) in enumerate([(-3.2, 3.6, 4.6, 3.0, 2.6, 2.4), (3.0, 3.8, 4.4, 3.2, 2.6, 2.3),
                                               (0.0, 4.2, 6.0, 3.4, 2.6, 1.9), (-5.6, 4.0, 2.6, 2.4, 2.4, 2.2),
                                               (5.8, 4.2, 2.6, 2.4, 2.4, 2.2), (0.0, 6.0, 3.0, 5.6, 2.4, 3.2)]):
        p.rock(X["rock"], Vector((x, y, z)), (rx, ry, rz), 10 + i, squash=-0.6)
    # broken spires and slabs: the crag, not a dome
    for i, (x, y, z, rx, ry, rz, tx, ty) in enumerate([(-2.2, 2.6, 7.2, 0.9, 0.9, 2.4, 0.15, -0.25), (2.6, 2.8, 7.0, 1.0, 0.9, 2.6, 0.1, 0.3),
                                                       (0.6, 4.6, 8.4, 1.0, 1.0, 2.2, -0.1, 0.12), (-5.2, 2.2, 4.6, 0.9, 1.0, 2.2, 0.0, -0.4),
                                                       (5.6, 2.4, 4.4, 0.9, 1.0, 2.4, 0.05, 0.42), (-6.8, 0.4, 2.2, 0.7, 0.8, 1.9, -0.1, -0.3),
                                                       (7.0, 0.8, 2.0, 0.7, 0.8, 1.8, -0.1, 0.32), (-1.0, 1.0, 6.3, 0.8, 0.8, 1.6, 0.2, -0.15),
                                                       (1.6, 1.2, 6.2, 0.7, 0.8, 1.5, 0.15, 0.2)]):
        p.rock(X["rock"], Vector((x, y, z)), (rx, ry, rz), 80 + i, rough=0.3, sub=1, tilt=(tx, ty))
    # a few boulders tumbled at the foot
    for i, (x, y, r) in enumerate([(-2.6, -1.3, 0.55), (2.9, -1.1, 0.7), (-6.4, -0.6, 0.8), (6.9, -0.3, 0.6), (-3.6, -2.1, 0.32), (3.7, -2.3, 0.28)]):
        p.rock(X["rock"], Vector((x, y, r * 0.55)), (r * 1.2, r, r), 30 + i, sub=1, squash=-0.5)

def throat(p, X):
    # the dark inside: rough walls narrowing back into black
    for i, (x, y, z, rx, ry, rz) in enumerate([(-2.6, 1.4, 1.6, 1.0, 1.6, 2.0), (2.6, 1.4, 1.6, 1.0, 1.6, 2.0),
                                               (0.0, 1.6, 3.9, 2.6, 1.6, 0.7), (-1.9, 3.2, 1.4, 0.9, 1.4, 1.8),
                                               (1.9, 3.2, 1.4, 0.9, 1.4, 1.8), (0.0, 3.3, 3.2, 2.0, 1.4, 0.6)]):
        p.rock(X["dark"], Vector((x, y, z)), (rx, ry, rz), 40 + i, rough=0.2, squash=-0.4)
    p.box(X["dark"], Vector((0, 2.4, -0.04)), (3.8, 4.4, 0.08))                       # the floor going in
    p.box(X["void"], Vector((0, 3.4, 1.7)), (4.6, 0.1, 4.2))                          # black at the back, its edges in the walls
    p.box(X["void"], Vector((0, 2.9, 0.02)), (3.2, 1.0, 0.04))                         # the floor fading into it

def fangs(p, X, rng):
    # pale teeth hanging from the lintel: long in the middle, shorter to the sides, a little crooked
    for i, x in enumerate([-1.55, -1.0, -0.45, 0.15, 0.7, 1.25, 1.65]):
        L = 1.35 - abs(x) * 0.42 + rng.uniform(-0.15, 0.15)
        top = Vector((x, -0.05 + rng.uniform(-0.15, 0.15), MOUTH_H + 0.55))
        tip = top + Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.25, -0.05), -L))
        p.cone(X["fang"], top, tip, 0.2 + rng.uniform(0, 0.07), bend=Vector((0, -0.12, 0)))
    # and rising from the floor at the mouth's edges, like a lower jaw
    for i, (x, h) in enumerate([(-1.75, 1.1), (-1.35, 0.6), (1.4, 0.75), (1.8, 1.25)]):
        base = Vector((x, -0.25, -0.05)); tip = base + Vector((-math.copysign(0.18, x), -0.2, h))
        p.cone(X["fang"], base, tip, 0.22, bend=Vector((0, -0.08, 0)))
    # two great tusks at the outer corners
    for s in (-1, 1):
        base = Vector((s * 2.35, -0.55, 0.0)); tip = base + Vector((-s * 0.55, -0.6, 2.4))
        p.cone(X["fang"], base, tip, 0.38, n=7, bend=Vector((s * 0.15, -0.35, 0)))

def moss(p, X, rng):
    """patches laid onto the rock: rays down onto the hill, a flat lump wherever the surface faces up, hugging it"""
    p.bm.normal_update()
    tree = BVHTree.FromBMesh(p.bm)
    for gx in range(-14, 15):
        for gy in range(-4, 16):
            x, y = gx * 0.5 + rng.uniform(-0.2, 0.2), gy * 0.5 + rng.uniform(-0.2, 0.2)
            if abs(x) < HALF + 0.6 and y < 1.5: continue                      # not in the mouth
            hit, n, idx, dist = tree.ray_cast(Vector((x, y, 20.0)), Vector((0, 0, -1)))
            if hit is None or hit.z < 1.2 or n.z < 0.55: continue
            if noise.noise(Vector((x * 0.35, y * 0.35, 4.2))) < 0.05: continue  # in drifts, not everywhere
            rot = Vector((0, 0, 1)).rotation_difference(n).to_matrix().to_4x4()
            r = rng.uniform(0.32, 0.5)
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
            p.merge(bm, X["moss"], Matrix.Translation(hit + n * 0.02) @ rot @ Matrix.Rotation(rng.uniform(0, 6.28), 4, 'Z') @ Matrix.Diagonal((r * 1.3, r, 0.09, 1.0)))

def webs(p, X):
    # webs strung across the mouth's top corners: spokes from the corner and a few rings across them
    for s in (-1, 1):
        corner = Vector((s * (HALF + 0.05), -0.2, MOUTH_H + 0.35))
        ends = []
        for k in range(5):
            a = math.radians(-90 + k * 22.5)
            d = Vector((-s * math.cos(a + math.radians(90)) * 0.0 - s * math.sin(math.radians(k * 22.5)), 0, -math.cos(math.radians(k * 22.5))))
            end = corner + d * 1.25
            p.rod(X["web"], corner, end, 0.012, n=4); ends.append(end)
        for ring in (0.35, 0.65, 0.95):
            pts = [corner + (e - corner) * ring for e in ends]
            for a, b in zip(pts, pts[1:]): p.rod(X["web"], a, b + Vector((0, 0, -0.04)), 0.01, n=4)

def timbers(p, X):
    # an old mine frame just inside: two posts and a cap beam, the right post cracked and the beam sagging
    p.rod(X["wood"], Vector((-1.55, 0.35, 0)), Vector((-1.5, 0.35, 3.1)), 0.13)
    p.rod(X["wood"], Vector((1.55, 0.35, 0)), Vector((1.42, 0.35, 1.7)), 0.13)
    p.rod(X["wood"], Vector((1.38, 0.35, 1.78)), Vector((1.6, 0.42, 2.75)), 0.12)          # the split-off top
    p.rod(X["wood"], Vector((-1.75, 0.35, 3.15)), Vector((1.75, 0.35, 2.7)), 0.15)          # the sagging cap
    p.rod(X["wood"], Vector((-1.2, 0.0, 0.05)), Vector((0.4, -0.6, 0.12)), 0.1)             # a fallen prop on the ground

def bones(p, X):
    # a skull and scattered bones on the threshold
    sk = Vector((0.85, -1.1, 0.16))
    p.ball(X["bone"], sk, (0.17, 0.2, 0.16))
    p.box(X["bone"], sk + Vector((0, -0.12, -0.08)), (0.2, 0.12, 0.08))
    p.ball(X["void"], sk + Vector((-0.06, -0.17, 0.03)), (0.045, 0.03, 0.045))
    p.ball(X["void"], sk + Vector((0.06, -0.17, 0.03)), (0.045, 0.03, 0.045))
    for a, b in [((-0.6, -1.5, 0.05), (-0.05, -1.3, 0.05)), ((0.3, -0.7, 0.04), (0.6, -0.25, 0.04)), ((-1.0, -0.6, 0.04), (-1.3, -1.05, 0.04)),
                 ((1.3, -1.6, 0.04), (1.6, -1.25, 0.04))]:
        a, b = Vector(a), Vector(b)
        p.rod(X["bone"], a, b, 0.035)
        p.ball(X["bone"], a, (0.06, 0.06, 0.05)); p.ball(X["bone"], b, (0.06, 0.06, 0.05))
    for k in range(4):                                                                       # ribs
        c = Vector((-0.3 + k * 0.14, -0.95, 0.04))
        p.rod(X["bone"], c, c + Vector((0.08, -0.32, 0.02)), 0.022, n=4)

def warning_post(p, X):
    # the guild's post: a board on a stake to the left, and a chain hung slack across the mouth's left side
    base = Vector((-3.0, -2.0, 0))
    p.rod(X["wood"], base, base + Vector((0, 0, 2.2)), 0.08)
    p.box(X["wood"], base + Vector((0, -0.08, 1.75)), (1.1, 0.06, 0.6), rot=(0, math.radians(-6), 0))
    p.box(X["iron"], base + Vector((-0.42, -0.12, 1.75)), (0.08, 0.04, 0.5))                # iron straps on the board
    p.box(X["iron"], base + Vector((0.42, -0.12, 1.75)), (0.08, 0.04, 0.5))
    a = base + Vector((0.05, 0, 1.3)); b = Vector((-HALF - 0.2, -0.4, 1.4))                # the chain, sagging in a curve
    prev = a
    for k in range(1, 13):
        t = k / 12.0
        pt = a.lerp(b, t) + Vector((0, 0, -0.55 * math.sin(math.pi * t)))
        p.rod(X["iron"], prev, pt, 0.03, n=4); prev = pt

def torches(p, X):
    for s in (-1, 1):
        base = Vector((s * 3.0, -2.6, 0))
        top = base + Vector((0, 0, 2.0))
        p.rod(X["wood"], base, top, 0.06)
        for k in range(6):                                                                   # the iron basket
            a = 2 * math.pi * k / 6
            p.rod(X["iron"], top + Vector((0, 0, -0.05)), top + Vector((math.cos(a) * 0.22, math.sin(a) * 0.22, 0.32)), 0.018, n=4)
        p.ball(X["dark"], top + Vector((0, 0, 0.12)), (0.16, 0.16, 0.1))
        p.cone(X["flame"], top + Vector((0, 0, 0.12)), top + Vector((0, 0, 0.75)), 0.16, n=6)

def build():
    coll = bpy.data.collections.get("HollowEntrance")
    if coll is None:
        coll = bpy.data.collections.new("HollowEntrance"); bpy.context.scene.collection.children.link(coll)
    for ob in list(coll.objects): bpy.data.objects.remove(ob, do_unlink=True)
    X = mats(); rng = random.Random(1007)
    p = P("HE_Hollow_Entrance")
    hill(p, X, rng); throat(p, X); moss(p, X, rng); fangs(p, X, rng); webs(p, X); timbers(p, X); bones(p, X)
    warning_post(p, X); torches(p, X)
    ob = p.build(coll)
    return ob

def export(path):
    coll = bpy.data.collections["HollowEntrance"]
    bpy.ops.object.select_all(action='DESELECT')
    for ob in coll.objects: ob.select_set(True)
    bpy.context.view_layer.objects.active = coll.objects[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, path_mode='COPY', embed_textures=False)
