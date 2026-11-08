# Vellmark's interiors (Chapter V; the user, 2026-11-04): the eleven rooms' own shells (floor, four walls, the door) and
# furniture, gothic: pointed arches, dark oak, iron, stained glass, heavy carpets; richer in the High Ward, worn in
# Lowtown. One shared Vellmark base set (VI_Chair, VI_Table, ...) plus the pieces only one building has.
# Low-poly, flat shaded, the city's palette. Everything is authored in UNITY coordinates (x right, y up, z = the
# piece's front) and mapped to Blender (-x, -z, y) on the way in, so the FBX export (-Z forward, Y up, baked) lands
# it back exactly. Pieces: origin on the floor at their middle, front toward Unity +Z. Shells: one FBX per room with
# children <id>_Floor, _WallN, _WallW, _WallE, _WallS, _Door, in room coordinates (the room's middle at the origin).
# Run in Blender:  exec(open(path).read()); build_all(); export_all()       (or build_set(names) / render_sheet(...))
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Chapter5\Interiors"
PREVIEWS = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"
MB = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))   # Unity -> Blender
H, T, DOOR_W, DOOR_H = 4.6, 0.3, 2.4, 3.1                                  # wall height / thickness, the door

# ------------------------------------------------------------------ materials

def mat(name, srgb, rough=0.85, metal=0.0, glow=0.0):
    name = "VI_" + name
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,)
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if glow > 0:
        b.inputs["Emission Color"].default_value = lin + (1,); b.inputs["Emission Strength"].default_value = glow
    m.diffuse_color = lin + (1,)
    return m

def mats():
    c = {
        # woods
        "oak": ((0.42, 0.29, 0.17),), "oakDark": ((0.25, 0.16, 0.09),), "oakBlack": ((0.14, 0.09, 0.06),),
        "pine": ((0.6, 0.46, 0.3),), "driftwood": ((0.5, 0.45, 0.38),), "plankWorn": ((0.36, 0.3, 0.24),),
        # metals
        "iron": ((0.13, 0.13, 0.14), 0.55, 0.6), "ironRust": ((0.32, 0.18, 0.1), 0.8, 0.3), "brass": ((0.72, 0.55, 0.25), 0.4, 0.7),
        "gold": ((0.86, 0.66, 0.24), 0.35, 0.8), "steel": ((0.62, 0.64, 0.66), 0.35, 0.8), "copper": ((0.66, 0.36, 0.2), 0.4, 0.7),
        # stone and walls
        "stone": ((0.52, 0.5, 0.47),), "stonePale": ((0.7, 0.68, 0.63),), "stoneDark": ((0.3, 0.29, 0.28),),
        "stoneBlack": ((0.17, 0.16, 0.16),), "grout": ((0.12, 0.11, 0.1),), "brick": ((0.5, 0.24, 0.17),),
        "brickDark": ((0.3, 0.16, 0.13),), "brickSoot": ((0.2, 0.15, 0.13),), "plaster": ((0.82, 0.77, 0.66),),
        "plasterDamp": ((0.55, 0.55, 0.5),), "damp": ((0.3, 0.33, 0.28),), "mould": ((0.24, 0.3, 0.2),),
        "marble": ((0.9, 0.88, 0.84), 0.3), "marbleDark": ((0.25, 0.22, 0.24), 0.3), "soot": ((0.08, 0.075, 0.07),),
        "slate": ((0.16, 0.18, 0.18),), "dirt": ((0.3, 0.24, 0.18),),
        # cloth
        "velvet": ((0.5, 0.08, 0.12),), "red": ((0.62, 0.14, 0.12),), "blue": ((0.16, 0.24, 0.5),), "green": ((0.18, 0.34, 0.2),),
        "teal": ((0.12, 0.38, 0.4),), "purple": ((0.33, 0.16, 0.4),), "cream": ((0.88, 0.83, 0.7),), "burlap": ((0.62, 0.5, 0.33),),
        "straw": ((0.8, 0.68, 0.36),), "rope": ((0.6, 0.5, 0.33),), "leather": ((0.36, 0.2, 0.11),), "fur": ((0.42, 0.33, 0.24),),
        "linen": ((0.82, 0.8, 0.72),), "rag": ((0.45, 0.42, 0.36),), "net": ((0.55, 0.52, 0.42),),
        # bits
        "paper": ((0.88, 0.83, 0.68),), "ink": ((0.1, 0.09, 0.08),), "wax": ((0.93, 0.89, 0.76),), "bone": ((0.85, 0.8, 0.68),),
        "horn": ((0.7, 0.62, 0.48),), "glassGreen": ((0.25, 0.45, 0.3), 0.2), "glassBrown": ((0.35, 0.2, 0.1), 0.2),
        "water": ((0.18, 0.3, 0.34), 0.1), "coal": ((0.06, 0.06, 0.06),), "fish": ((0.62, 0.6, 0.55), 0.5),
        "fishSmoked": ((0.58, 0.38, 0.18), 0.6), "meat": ((0.55, 0.25, 0.15),), "bread": ((0.75, 0.52, 0.28),),
        "apple": ((0.7, 0.18, 0.12),), "chalk": ((0.88, 0.88, 0.85),), "shell": ((0.9, 0.82, 0.76), 0.4),
        "pearl": ((0.86, 0.9, 0.92), 0.3),
        # light: flames, embers, the stained glass (lit from outside)
        "flame": ((1.0, 0.62, 0.22), 0.5, 0.0, 3.0), "ember": ((1.0, 0.32, 0.08), 0.5, 0.0, 2.5),
        "glassAmber": ((0.95, 0.68, 0.3), 0.2, 0.0, 0.9), "glassClear": ((0.72, 0.78, 0.8), 0.2, 0.0, 0.7),
        "glassSea": ((0.2, 0.62, 0.66), 0.2, 0.0, 1.0), "glassBlue": ((0.2, 0.32, 0.8), 0.2, 0.0, 1.0),
        "glassRed": ((0.8, 0.16, 0.14), 0.2, 0.0, 1.0), "glassGold": ((0.95, 0.78, 0.3), 0.2, 0.0, 1.0),
        "glassGrey": ((0.45, 0.48, 0.48), 0.3, 0.0, 0.35), "lantern": ((1.0, 0.78, 0.4), 0.3, 0.0, 2.5),
    }
    X = {}
    for k, v in c.items():
        col = v[0]; rough = v[1] if len(v) > 1 else 0.85; metal = v[2] if len(v) > 2 else 0.0; glow = v[3] if len(v) > 3 else 0.0
        X[k] = mat(k[0].upper() + k[1:], col, rough, metal, glow)
    return X

# ------------------------------------------------------------------ the mesh builder (Unity coordinates)

def R(yaw=0.0, pitch=0.0, roll=0.0):
    """a Unity rotation in degrees (yaw about y, then pitch about x, roll about z)"""
    return (Matrix.Rotation(math.radians(-yaw), 4, 'Y') @ Matrix.Rotation(math.radians(pitch), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Z'))

def V(x, y, z): return Vector((x, y, z))

class P:
    """one mesh, many parts, a material slot per part; all inputs in Unity space"""
    def __init__(s, name):
        s.name, s.bm, s.mats = name, bmesh.new(), []

    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)

    def merge(s, other, m, xf):
        k = s.mi(m); lut = {}; full = MB @ xf
        for v in other.verts: lut[v] = s.bm.verts.new(full @ v.co)
        for f in other.faces:
            try: s.bm.faces.new([lut[v] for v in f.verts]).material_index = k
            except ValueError: pass
        other.free()

    def box(s, m, c, size, rot=None, bev=0.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        if bev > 0:
            # a chamfer on every edge, in the cube's own unit space scaled back: keeps the corners soft
            mn = min(size)
            off = min(bev, mn * 0.3)
            bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
            bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=off, segments=1, affect='EDGES', profile=0.5)
            xf = Matrix.Translation(Vector(c)) @ (rot or Matrix())
        else:
            xf = Matrix.Translation(Vector(c)) @ (rot or Matrix()) @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
        s.merge(bm, m, xf)

    def rod(s, m, a, b, r, n=8):
        a, b = Vector(a), Vector(b)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=1.0)
        d = b - a; L = d.length
        if L < 1e-5: bm.free(); return
        q = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        s.merge(bm, m, Matrix.Translation((a + b) / 2) @ q @ Matrix.Diagonal((1, 1, L, 1)))

    def cyl(s, m, c, r, h, n=12, r2=None, rot=None):
        """upright (Unity y) cylinder or cone frustum, base at c"""
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h)
        up = Matrix.Rotation(math.radians(-90), 4, 'X')          # bmesh z-axis -> Unity y
        s.merge(bm, m, Matrix.Translation(Vector(c)) @ (rot or Matrix()) @ Matrix.Translation((0, h / 2, 0)) @ up)

    def ball(s, m, c, r, sub=1, rot=None):
        if not isinstance(r, (tuple, list)): r = (r, r, r)
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        s.merge(bm, m, Matrix.Translation(Vector(c)) @ (rot or Matrix()) @ Matrix.Diagonal((r[0], r[1], r[2], 1.0)))

    def torus(s, m, c, R_, r, n=12, k=6, rot=None):
        """a ring lying flat (in Unity xz), e.g. a chandelier's hoop or a barrel hoop"""
        bm = bmesh.new()
        rings = []
        for i in range(n):
            a = 2 * math.pi * i / n; ring = []
            for j in range(k):
                b = 2 * math.pi * j / k
                rr = R_ + r * math.cos(b)
                ring.append(bm.verts.new((rr * math.cos(a), r * math.sin(b), rr * math.sin(a))))
            rings.append(ring)
        for i in range(n):
            for j in range(k):
                a, b = rings[i], rings[(i + 1) % n]
                bm.faces.new((a[j], a[(j + 1) % k], b[(j + 1) % k], b[j]))
        s.merge(bm, m, Matrix.Translation(Vector(c)) @ (rot or Matrix()))

    def prism(s, m, pts, depth, xf):
        """a flat polygon (local x, y) extruded along local z (centred), then placed by xf"""
        bm = bmesh.new()
        f = [bm.verts.new((x, y, -depth / 2)) for x, y in pts]
        b = [bm.verts.new((x, y, depth / 2)) for x, y in pts]
        n = len(pts)
        try: bm.faces.new(f[::-1]); bm.faces.new(b)
        except ValueError: pass
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((f[i], f[j], b[j], b[i]))
        s.merge(bm, m, xf)

    def add(s, m, verts, faces):
        bm = bmesh.new(); vs = [bm.verts.new(v) for v in verts]
        for f in faces:
            try: bm.faces.new([vs[i] for i in f])
            except ValueError: pass
        s.merge(bm, m, Matrix())

    def build(s, coll, at=(0, 0, 0)):
        bmesh.ops.remove_doubles(s.bm, verts=s.bm.verts, dist=0.0003)
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        uv = s.bm.loops.layers.uv.new("UVMap")
        for f in s.bm.faces:
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for l in f.loops:
                c = l.vert.co
                l[uv].uv = (c.y * 0.5, c.z * 0.5) if ax == 0 else (c.x * 0.5, c.z * 0.5) if ax == 1 else (c.x * 0.5, c.y * 0.5)
        me = bpy.data.meshes.get(s.name)
        if me is not None: bpy.data.meshes.remove(me)
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(m)
        for p in me.polygons: p.use_smooth = False
        old = bpy.data.objects.get(s.name)
        if old is not None: bpy.data.objects.remove(old, do_unlink=True)
        ob = bpy.data.objects.new(s.name, me); coll.objects.link(ob); ob.location = at
        return ob

def arch_pts(w, h, n=5):
    """a pointed (equilateral) gothic arch outline, base centred at (0, 0): w wide, h tall"""
    hs = max(0.0, h - 0.866 * w)
    pts = [(-w / 2, 0.0), (w / 2, 0.0), (w / 2, hs)]
    for i in range(1, n + 1):                      # right arc: centre (-w/2, hs), radius w, 0 -> 60 degrees
        a = math.radians(60.0 * i / n); pts.append((-w / 2 + w * math.cos(a), hs + w * math.sin(a)))
    for i in range(n - 1, -1, -1):                 # left arc mirrored, back down to (-w/2, hs)
        a = math.radians(60.0 * i / n); pts.append((w / 2 - w * math.cos(a), hs + w * math.sin(a)))
    # the apex appears twice (end of the right arc, start of the left one): drop the duplicate
    out = []
    for p in pts:
        if not out or (abs(out[-1][0] - p[0]) > 1e-4 or abs(out[-1][1] - p[1]) > 1e-4): out.append(p)
    return out

def arch(p, m, c, w, h, depth, yaw=0.0):
    """an arch panel standing on c, its faces toward Unity +-z turned by yaw"""
    p.prism(m, arch_pts(w, h), depth, Matrix.Translation(Vector(c)) @ R(yaw))

def candle(p, X, c, h=0.16, r=0.025, lit=True):
    c = Vector(c)
    p.cyl(X["wax"], c, r, h, n=6)
    if lit: p.ball(X["flame"], c + V(0, h + 0.035, 0), (0.016, 0.035, 0.016))

# ------------------------------------------------------------------ the shells

SPECS = {   # the rooms (interior w x d, as VellmarkInteriorsBuilder.Specs)
    "harbour_inn": (14, 10), "market_inn": (14, 10), "guild_inn": (14, 10), "grand_hotel": (16, 12), "flophouse": (10, 8),
    "cathedral": (14, 28), "cityhall": (18, 10), "magistracy": (20, 12), "warehouses": (24, 10), "smithy": (10, 8), "guild": (26, 18),
    "bones": (12, 9),   # the dice den "Bones", a Rookery cellar (2026-11-08)
}

def floor_planks(p, X, w, d, woods, board=0.3, seed=1, gap=0.012, along_x=True):
    rng = random.Random(seed)
    W, D = w + 2 * T, d + 2 * T
    p.box(X["oakBlack"], V(0, -0.12, 0), (W, 0.16, D))
    span, across = (W, D) if along_x else (D, W)
    n = int(across / board) + 1
    for i in range(n):
        o = -across / 2 + (i + 0.5) * across / n
        # boards in two or three lengths with joints staggered
        x0 = -span / 2
        while x0 < span / 2 - 0.05:
            L = min(span / 2 - x0, rng.uniform(2.2, 4.6))
            cx = x0 + L / 2; y = -0.02 + rng.uniform(-0.004, 0.004)
            m = X[rng.choice(woods)]
            if along_x: p.box(m, V(cx, y, o), (L - gap, 0.04, across / n - gap))
            else: p.box(m, V(o, y, cx), (across / n - gap, 0.04, L - gap))
            x0 += L

def floor_flags(p, X, w, d, stones, size=1.1, seed=2, gap=0.035, grout="grout"):
    rng = random.Random(seed)
    W, D = w + 2 * T, d + 2 * T
    p.box(X[grout], V(0, -0.12, 0), (W, 0.2, D))
    nx, nz = max(1, int(round(W / size))), max(1, int(round(D / size)))
    sx, sz = W / nx, D / nz
    for i in range(nx):
        for j in range(nz):
            off = (sx * 0.5 if j % 2 else 0.0)
            cx = -W / 2 + (i + 0.5) * sx + off
            if cx + sx / 2 > W / 2 + 0.01:
                # the row's offset pushes the last stone over the edge: split it across both ends
                p.box(X[rng.choice(stones)], V(W / 2 - (W / 2 - (cx - sx / 2)) / 2, -0.015, -D / 2 + (j + 0.5) * sz), (W / 2 - (cx - sx / 2) - gap, 0.05, sz - gap))
                p.box(X[rng.choice(stones)], V(-W / 2 + off / 2, -0.015, -D / 2 + (j + 0.5) * sz), (off - gap, 0.05, sz - gap))
                continue
            p.box(X[rng.choice(stones)], V(cx, -0.015 + rng.uniform(-0.006, 0.006), -D / 2 + (j + 0.5) * sz), (sx - gap, 0.05, sz - gap))

def floor_checker(p, X, w, d, a, b, size=1.0, border=None):
    W, D = w + 2 * T, d + 2 * T
    p.box(X["grout"], V(0, -0.12, 0), (W, 0.2, D))
    nx, nz = int(round(W / size)), int(round(D / size))
    sx, sz = W / nx, D / nz
    for i in range(nx):
        for j in range(nz):
            m = X[a] if (i + j) % 2 == 0 else X[b]
            if border and (i == 0 or j == 0 or i == nx - 1 or j == nz - 1): m = X[border]
            p.box(m, V(-W / 2 + (i + 0.5) * sx, -0.015, -D / 2 + (j + 0.5) * sz), (sx - 0.02, 0.05, sz - 0.02))

class Wall:
    """one wall: its slab plus what's on its inner face. side N/W/E/S; u runs along the inner face, v up, out = into the room"""
    def __init__(s, p, X, side, w, d):
        s.p, s.X, s.side = p, X, side
        s.L = w if side in "NS" else d
        if side == "N": s.o, s.t, s.n = V(0, 0, d / 2), V(1, 0, 0), V(0, 0, -1)
        if side == "S": s.o, s.t, s.n = V(0, 0, -d / 2), V(1, 0, 0), V(0, 0, 1)
        if side == "W": s.o, s.t, s.n = V(-w / 2, 0, 0), V(0, 0, 1), V(1, 0, 0)
        if side == "E": s.o, s.t, s.n = V(w / 2, 0, 0), V(0, 0, 1), V(-1, 0, 0)
        s.yaw = 0.0 if side in "NS" else 90.0

    def at(s, u, v, out): return s.o + s.t * u + V(0, v, 0) + s.n * out

    def box(s, m, u, v, out, along, high, deep, bev=0.0):
        """a box on the face: centre (u, v, out), sizes along the wall / up / out from it"""
        size = (along, high, deep) if s.side in "NS" else (deep, high, along)
        s.p.box(m, s.at(u, v, out), size, bev=bev)

    def slab(s, m, u0=None, u1=None, v0=0.0, v1=H):
        u0 = -s.L / 2 - (T if s.side in "NS" else 0) if u0 is None else u0
        u1 = s.L / 2 + (T if s.side in "NS" else 0) if u1 is None else u1
        s.box(m, (u0 + u1) / 2, (v0 + v1) / 2, -T / 2, u1 - u0, v1 - v0, T)

    def window(s, u, sill, ww, wh, glass, frame, lead="iron", bars=2):
        X = s.X
        arch(s.p, X[frame], s.at(u, sill - 0.08, 0.035), ww + 0.26, wh + 0.2, 0.07, s.yaw)
        arch(s.p, X[glass], s.at(u, sill, 0.075), ww, wh, 0.03, s.yaw)
        s.box(X[lead], u, sill + wh * 0.45, 0.095, 0.035, wh * 0.9, 0.02)                          # the mullion
        for k in range(1, bars + 1): s.box(X[lead], u, sill + wh * k / (bars + 1) * 0.8, 0.095, ww, 0.03, 0.02)
        s.box(X[frame], u, sill - 0.1, 0.1, ww + 0.36, 0.08, 0.2)                                    # the sill

    def posts(s, m, spacing, width=0.24, beam_v=None, braces=False, skip=()):
        X = s.X; n = max(1, int(s.L / spacing)); bv = H - 0.25 if beam_v is None else beam_v
        us = [-s.L / 2 + width / 2 + i * (s.L - width) / n for i in range(n + 1)]
        for u in us:
            if any(abs(u - k) < 1.6 for k in skip): continue
            s.box(X[m], u, bv / 2, 0.06, width, bv, 0.12)
        s.box(X[m], 0, bv, 0.08, s.L, 0.3, 0.16)                                                     # the beam along the top
        if braces:
            for a, b in zip(us, us[1:]):
                if any(abs(a - k) < 1.6 or abs(b - k) < 1.6 for k in skip): continue
                mid = (a + b) / 2; p0 = s.at(a + width / 2, bv - 0.15, 0.05); p1 = s.at(mid, bv - 1.4, 0.05)
                s.p.rod(X[m], p0, p1, 0.06, n=4)
                p2 = s.at(b - width / 2, bv - 0.15, 0.05); s.p.rod(X[m], p2, p1, 0.06, n=4)

    def wainscot(s, m, h=1.1, rail="oakDark", panels=True):
        X = s.X
        s.box(X[m], 0, h / 2, 0.025, s.L, h, 0.05)
        s.box(X[rail], 0, h, 0.05, s.L, 0.08, 0.1)
        s.box(X[rail], 0, 0.06, 0.05, s.L, 0.12, 0.1)
        if panels:
            n = max(1, int(s.L / 1.2))
            for i in range(n + 1):
                s.box(X[rail], -s.L / 2 + i * s.L / n, h / 2, 0.05, 0.06, h - 0.1, 0.06)

    def pilasters(s, m, spacing, width=0.4, cap="gold"):
        X = s.X; n = max(1, int(s.L / spacing))
        for i in range(1, n):
            u = -s.L / 2 + i * s.L / n
            s.box(X[m], u, H / 2, 0.06, width, H, 0.12)
            s.box(X[cap], u, H - 0.35, 0.1, width + 0.12, 0.18, 0.18)
            s.box(X[cap], u, 0.12, 0.1, width + 0.12, 0.24, 0.18)

    def columns(s, m, spacing, r=0.32, cap="stonePale"):
        X = s.X; n = max(1, int(s.L / spacing))
        for i in range(1, n):
            u = -s.L / 2 + i * s.L / n
            base = s.at(u, 0, r * 0.7)
            s.p.box(X[cap], base + V(0, 0.15, 0), (r * 2.4, 0.3, r * 2.4))
            for k in (-1, 0, 1):   # a clustered column: three shafts
                s.p.cyl(X[m], base + s.t * (k * r * 0.75) + V(0, 0.3, 0), r * (0.55 if k else 0.7), H - 0.75, n=10)
            s.p.box(X[cap], base + V(0, H - 0.3, 0), (r * 2.6, 0.3, r * 2.6))

    def cornice(s, m, v=H - 0.12, deep=0.18, high=0.24):
        s.box(s.X[m], 0, v, deep / 2, s.L, high, deep)

    def patches(s, m, n, seed, vmax=3.4):
        """stains (damp, soot, mould): each a cluster of overlapping blots, so the outline is ragged, not a square"""
        rng = random.Random(seed)
        for _ in range(n):
            u = rng.uniform(-s.L / 2 + 0.6, s.L / 2 - 0.6); v = rng.uniform(0.3, vmax)
            for k in range(5):
                f = 1.0 - k * 0.16
                s.box(s.X[m], u + rng.uniform(-0.35, 0.35), v + rng.uniform(-0.3, 0.3), 0.01 + k * 0.001,
                      rng.uniform(0.25, 0.7) * f, rng.uniform(0.2, 0.6) * f, 0.012)

    def sconce(s, u, v=2.3):
        X = s.X
        s.box(X["iron"], u, v, 0.03, 0.12, 0.28, 0.04)
        s.p.rod(X["iron"], s.at(u, v - 0.06, 0.03), s.at(u, v - 0.02, 0.24), 0.018, n=5)
        s.p.cyl(X["iron"], s.at(u, v - 0.04, 0.26), 0.06, 0.03, n=8)
        candle(s.p, X, s.at(u, v - 0.01, 0.26), 0.14)

    def banner(s, u, v_top, col, trim="gold", w=0.9, h=2.0, emblem=None):
        X = s.X
        s.p.rod(X["iron"], s.at(u - w / 2 - 0.1, v_top, 0.06), s.at(u + w / 2 + 0.1, v_top, 0.06), 0.02, n=5)
        s.box(X[col], u, v_top - h / 2, 0.05, w, h, 0.02)
        # a swallowtail at the bottom
        for k in (-1, 1):
            c = s.at(u + k * w / 4, v_top - h - 0.12, 0.05)
            s.p.box(X[col], c, (w / 2 if s.side in "NS" else 0.02, 0.24, 0.02 if s.side in "NS" else w / 2))
        s.box(X[trim], u, v_top - 0.06, 0.062, w, 0.1, 0.02)
        if emblem: s.box(X[emblem], u, v_top - h * 0.45, 0.065, w * 0.45, w * 0.45, 0.02)

def door_leaf(p, X, d, wood="oakDark", strap="iron"):
    """the room's own door, shut in its frame in the south wall"""
    z = -d / 2 - T / 2
    n = 6
    for i in range(n):
        x = -DOOR_W / 2 + (i + 0.5) * DOOR_W / n
        p.box(X[wood], V(x, DOOR_H / 2, z), (DOOR_W / n - 0.015, DOOR_H, 0.1))
    for y in (0.55, DOOR_H - 0.6):
        p.box(X[strap], V(0, y, z + 0.06), (DOOR_W - 0.1, 0.1, 0.02))
        for x in (-DOOR_W / 2 + 0.2, DOOR_W / 2 - 0.2): p.ball(X[strap], V(x, y, z + 0.08), 0.03)
    p.torus(X[strap], V(0.75, 1.2, z + 0.1), 0.09, 0.015, n=10, k=4, rot=R(0, 90))

def shell(X, room, cfg, coll):
    """build one room's shell (6 objects) from its look (cfg)"""
    w, d = SPECS[room]
    out = []
    # the floor
    p = P(room + "_Floor"); kind = cfg["floor"][0]
    if kind == "planks": floor_planks(p, X, w, d, cfg["floor"][1], seed=len(room))
    elif kind == "flags": floor_flags(p, X, w, d, cfg["floor"][1], size=cfg["floor"][2] if len(cfg["floor"]) > 2 else 1.1, seed=len(room))
    elif kind == "checker": floor_checker(p, X, w, d, cfg["floor"][1], cfg["floor"][2], border=cfg["floor"][3] if len(cfg["floor"]) > 3 else None)
    if "floor_extra" in cfg: cfg["floor_extra"](p, X, w, d)
    out.append(p.build(coll))
    # the walls
    for side in "NWES":
        p = P(room + "_Wall" + side); wl = Wall(p, X, side, w, d)
        if side == "S":
            side_w = (w + 2 * T - DOOR_W) / 2
            wl.slab(X[cfg["wall"]], -(w / 2 + T), -DOOR_W / 2)
            wl.slab(X[cfg["wall"]], DOOR_W / 2, w / 2 + T)
            wl.slab(X[cfg["wall"]], -DOOR_W / 2, DOOR_W / 2, DOOR_H, H)
            # the door's frame: stone jambs and a pointed arch over the lintel
            fm = X[cfg.get("frame", "stoneDark")]
            for k in (-1, 1): wl.box(fm, k * (DOOR_W / 2 + 0.14), DOOR_H / 2, 0.05, 0.28, DOOR_H, 0.12)
            arch(p, fm, wl.at(0, DOOR_H - 0.02, 0.05), DOOR_W + 0.56, min(1.4, H - DOOR_H - 0.05), 0.1, 0)
            arch(p, X[cfg.get("tympanum", cfg["wall"])], wl.at(0, DOOR_H + 0.08, 0.1), DOOR_W - 0.1, min(1.12, H - DOOR_H - 0.25), 0.02, 0)
        else:
            wl.slab(X[cfg["wall"]])
        if "upper" in cfg and side != "S":
            v0 = cfg["upper"][1]; wl.box(X[cfg["upper"][0]], 0, (v0 + H) / 2, 0.012, wl.L, H - v0, 0.024)
        cfg["dress"](wl, side)
        out.append(p.build(coll))
    p = P(room + "_Door"); door_leaf(p, X, d, cfg.get("door", "oakDark")); out.append(p.build(coll))
    return out

def windows(wl, us, sill, ww, wh, glass, frame, bars=2):
    for u in us: wl.window(u, sill, ww, wh, glass, frame, bars=bars)

# each room's look -----------------------------------------------------------------

def dress_harbour_inn(wl, side):
    # low and dark: stone below, tarred timber frame and smoke-yellowed plaster above, small square-ish windows
    wl.box(wl.X["stoneDark"], 0, 0.55, 0.02, wl.L, 1.1, 0.04)
    skip = (1.6,) if side == "E" else ()
    wl.posts("oakBlack", 2.6, width=0.26, beam_v=3.5, braces=True, skip=skip)
    wl.box(wl.X["oakBlack"], 0, 3.85, 0.1, wl.L, 0.22, 0.2)
    if side == "N": windows(wl, (-5.5, 5.5), 1.7, 0.7, 1.2, "glassGreen", "oakBlack", 1)
    if side == "W": windows(wl, (0.0,), 1.7, 0.7, 1.2, "glassGreen", "oakBlack", 1)
    if side in "NW": wl.patches("plasterDamp", 3, len(side) + 7, 3.4)   # smoke-yellowed

def dress_market_inn(wl, side):
    wl.wainscot("oak", 1.2)
    wl.posts("oakDark", 3.4, width=0.3, beam_v=H - 0.3, skip=((1.6,) if side == "E" else ()))
    if side == "N": windows(wl, (-5.0, 5.0), 1.9, 0.9, 1.9, "glassAmber", "stonePale")
    if side == "W": windows(wl, (-1.0, 2.6), 1.9, 0.9, 1.9, "glassAmber", "stonePale")
    for u in ((-2.4, 2.4) if side in "WE" else (-2.6, 2.6)):
        if not (side == "E" and abs(u - 1.6) < 1.8): wl.sconce(u)

def dress_guild_inn(wl, side):
    wl.wainscot("oakBlack", 1.0, rail="iron", panels=False)
    wl.posts("oakBlack", 3.0, width=0.3, beam_v=H - 0.3, skip=((1.6,) if side == "E" else ()))
    if side == "N": windows(wl, (5.2,), 2.0, 0.8, 1.7, "glassRed", "stoneDark", 1)
    if side == "W": windows(wl, (3.0,), 2.0, 0.8, 1.7, "glassRed", "stoneDark", 1)
    if side == "W": wl.banner(-2.8, 3.9, "red", "iron", 0.8, 1.6, emblem="steel")
    wl.patches("brickSoot", 2, 11 + len(side), 3.8)

def dress_grand_hotel(wl, side):
    wl.wainscot("velvet", 1.2, rail="gold")
    wl.pilasters("marble", 3.2, 0.42, "gold")
    wl.cornice("gold", H - 0.2, 0.22, 0.2)
    if side == "N": windows(wl, (-0.8, 3.2), 1.6, 1.1, 2.5, "glassBlue", "marble", 3)   # the key board hangs at -4.8, the portrait at 2
    if side == "W": windows(wl, (-3.0, 3.0), 1.6, 1.1, 2.5, "glassGold", "marble", 3)

def dress_flophouse(wl, side):
    # damp grey plaster, the lath showing where it fell off, mould creeping up from the floor, a boarded window
    wl.patches("damp", 7, 31 + len(side), 2.6)
    wl.patches("mould", 4, 41 + len(side), 0.9)
    rng = random.Random(51 + len(side))
    for _ in range(2):
        u = rng.uniform(-wl.L / 2 + 1, wl.L / 2 - 1); v = rng.uniform(1.6, 3.2)
        for k in range(5): wl.box(wl.X["plankWorn"], u, v - 0.3 + k * 0.15, 0.02, 0.9, 0.05, 0.02)
    wl.posts("plankWorn", 3.3, width=0.2, beam_v=H - 0.3)
    if side == "N":
        wl.window(-2.6, 1.8, 0.8, 1.1, "glassGrey", "plankWorn", bars=1)
        for k in range(3): wl.box(wl.X["plankWorn"], -2.6, 2.0 + k * 0.32, 0.13, 1.0, 0.16, 0.03)   # boarded up

def dress_cathedral(wl, side):
    if side in "WE": wl.columns("stonePale", 3.5, 0.3)   # (none on the north wall: the great window stands there)
    wl.cornice("stonePale", H - 0.2, 0.2, 0.3)
    if side in "WE":
        us = [-wl.L / 2 + (i + 0.5) * wl.L / 8 for i in range(8)]
        windows(wl, [u for u in us if u > -wl.L / 2 + 2.5], 1.4, 1.0, 2.8, "glassSea", "stonePale", 3)
    if side == "N":
        # the great sea-glass window over the altar: a tall lancet in teal, blue and gold
        wl.window(0, 1.2, 3.0, 3.25, "glassSea", "stonePale", bars=4)
        arch(wl.p, wl.X["glassBlue"], wl.at(0, 2.2, 0.09), 1.6, 2.0, 0.02)
        arch(wl.p, wl.X["glassGold"], wl.at(0, 3.1, 0.1), 0.7, 0.9, 0.02)
        windows(wl, (-4.6, 4.6), 1.6, 0.8, 2.4, "glassBlue", "stonePale", 2)

def dress_cityhall(wl, side):
    wl.wainscot("oak", 1.4)
    wl.cornice("oakDark", H - 0.2)
    if side == "N":
        # the city seal over the clerks: a round shield of the city's blue and gold
        c = wl.at(0, 3.3, 0.05)
        wl.p.cyl(wl.X["gold"], c, 0.62, 0.06, n=16, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
        wl.p.cyl(wl.X["blue"], c + V(0, 0, -0.03), 0.52, 0.06, n=16, rot=Matrix.Rotation(math.radians(90), 4, 'X'))
        # the city's crown on it: a band and three points
        wl.box(wl.X["gold"], 0, 3.15, 0.1, 0.56, 0.12, 0.02)
        for k in (-1, 0, 1): wl.p.add(wl.X["gold"], [wl.at(k * 0.2 - 0.09, 3.21, 0.1), wl.at(k * 0.2 + 0.09, 3.21, 0.1), wl.at(k * 0.2, 3.5 - abs(k) * 0.08, 0.1)], [(0, 1, 2)])
        windows(wl, (-6.5, 6.5), 1.8, 1.0, 2.2, "glassClear", "stonePale", 2)
    if side in "WE": windows(wl, (-1.0, 2.6), 1.8, 1.0, 2.2, "glassClear", "stonePale", 2)
    for u in ((-4.8, 4.8) if side == "N" else ()): wl.banner(u, 4.1, "blue", "gold", 0.8, 1.8)   # clear of the ledgers at +-2.3

def dress_magistracy(wl, side):
    wl.wainscot("oakDark", 1.8)
    wl.pilasters("stoneDark", 4.0, 0.36, "stoneBlack")
    wl.cornice("stoneBlack")
    if side == "N":
        # the scales of justice over the bench
        c = wl.at(0, 3.6, 0.08)
        wl.p.box(wl.X["brass"], c, (0.06, 0.8, 0.06)); wl.p.box(wl.X["brass"], c + V(0, 0.32, 0), (1.1, 0.05, 0.05))
        for k in (-1, 1):
            wl.p.rod(wl.X["brass"], c + V(k * 0.52, 0.32, 0), c + V(k * 0.52, 0.0, 0), 0.01, n=4)
            wl.p.cyl(wl.X["brass"], c + V(k * 0.52, -0.05, 0), 0.18, 0.05, n=10, r2=0.12)
    if side in "WE": windows(wl, (0.0, 4.0), 2.2, 0.6, 2.0, "glassGrey", "stoneDark", 2)
    if side == "N": windows(wl, (-8.0, 8.0), 2.2, 0.6, 2.0, "glassGrey", "stoneDark", 2)

def dress_warehouses(wl, side):
    wl.posts("oakDark", 3.0, width=0.32, beam_v=H - 0.25, braces=True)
    if side in "NWE": windows(wl, ((-7.4, -1.48, 4.44) if side == "N" else (0.0,)), 3.2, 0.9, 0.9, "glassGrey", "oakDark", 1)   # between the posts
    wl.patches("damp", 3, 61 + len(side), 1.4)

def dress_smithy(wl, side):
    wl.patches("soot", 4, 71 + len(side), 3.8)
    wl.posts("oakBlack", 3.3, width=0.28, beam_v=H - 0.3)
    if side == "W": windows(wl, (1.0,), 2.0, 0.8, 1.3, "glassGrey", "stoneDark", 1)

def dress_guild(wl, side):
    wl.wainscot("oakDark", 1.2)
    wl.posts("oakDark", 4.2, width=0.34, beam_v=H - 0.3, skip=((2.2,) if side == "W" else ()))
    if side == "N":
        windows(wl, (-11.9, 11.9), 1.8, 1.0, 2.4, "glassAmber", "stonePale")   # the quest board and the trophy wall at +-9
        for i, col in enumerate(("cream", "green", "blue", "purple", "red", "gold")):   # the ranks E..S, left to right
            wl.banner(-5.0 + i * 2.0, 4.2, col, "iron" if col != "gold" else "oakDark", 0.7, 1.4)
    if side == "E": windows(wl, (-6.6, 2.2), 1.8, 1.0, 2.4, "glassAmber", "stonePale")
    if side == "W": windows(wl, (-5.5,), 1.8, 1.0, 2.4, "glassAmber", "stonePale")
    for u in ((-2.0, 6.0) if side in "WE" else ()): wl.sconce(u)

def dress_bones(wl, side):
    # a cellar: rough brick below, damp, soot over the lamps, low black beams, iron grates high up for air
    wl.box(wl.X["brickDark"], 0, 0.6, 0.02, wl.L, 1.2, 0.04)
    wl.posts("oakBlack", 3.0, width=0.3, beam_v=3.3)
    wl.box(wl.X["oakBlack"], 0, 3.6, 0.12, wl.L, 0.26, 0.24)
    wl.patches("damp", 4, 81 + len(side), 2.8)
    wl.patches("brickSoot", 2, 91 + len(side), 3.0)
    if side == "N":
        for u in (-3.0, 3.0):   # air grates at street level
            wl.box(wl.X["stoneBlack"], u, 4.0, 0.03, 0.9, 0.4, 0.04)
            for k in range(5): wl.box(wl.X["iron"], u - 0.36 + k * 0.18, 4.0, 0.06, 0.03, 0.36, 0.03)

LOOKS = {
    "harbour_inn": dict(floor=("planks", ["plankWorn", "driftwood", "oakDark"]), wall="plaster", upper=("plasterDamp", 3.0), dress=dress_harbour_inn, frame="oakBlack"),
    "market_inn": dict(floor=("planks", ["oak", "pine", "oak"]), wall="brick", dress=dress_market_inn, frame="stonePale"),
    "guild_inn": dict(floor=("planks", ["oakDark", "oakBlack", "plankWorn"]), wall="brickDark", dress=dress_guild_inn),
    "grand_hotel": dict(floor=("checker", "marble", "marbleDark", "marbleDark"), wall="cream", dress=dress_grand_hotel, frame="marble", tympanum="gold", door="oak"),
    "flophouse": dict(floor=("planks", ["plankWorn", "plankWorn", "dirt"]), wall="plasterDamp", dress=dress_flophouse, frame="plankWorn", door="plankWorn"),
    "cathedral": dict(floor=("flags", ["stonePale", "stone", "stonePale"], 1.4), wall="stone", dress=dress_cathedral, frame="stonePale", tympanum="glassSea"),
    "cityhall": dict(floor=("checker", "stonePale", "slate"), wall="plaster", dress=dress_cityhall, frame="stonePale", tympanum="blue"),
    "magistracy": dict(floor=("flags", ["stoneDark", "stoneBlack", "stoneDark"], 1.2), wall="stoneDark", dress=dress_magistracy, frame="stoneBlack", door="oakBlack"),
    "warehouses": dict(floor=("planks", ["plankWorn", "oakDark", "driftwood"]), wall="stone", dress=dress_warehouses, door="plankWorn"),
    "smithy": dict(floor=("flags", ["stoneBlack", "stoneDark", "soot"], 0.9), wall="brickSoot", dress=dress_smithy, frame="stoneBlack"),
    "guild": dict(floor=("planks", ["oak", "oakDark", "oak"]), wall="stone", dress=dress_guild, frame="stonePale", tympanum="green"),
    "bones": dict(floor=("flags", ["brickDark", "stoneBlack", "brickSoot"], 0.7), wall="stoneDark", dress=dress_bones, frame="oakBlack", door="oakBlack"),
}

# ------------------------------------------------------------------ the furniture (see vellmark_furniture.py)

def collection(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    return c

def build_shells(rooms=None):
    X = mats(); res = {}
    for i, room in enumerate(rooms or SPECS.keys()):
        coll = collection("VI_Shell_" + room)
        for ob in list(coll.objects): bpy.data.objects.remove(ob, do_unlink=True)
        obs = shell(X, room, LOOKS[room], coll)
        res[room] = sum(len(o.data.polygons) for o in obs)
    return res

def export_fbx(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, path_mode='COPY', embed_textures=False)

def export_shells(rooms=None):
    for room in rooms or SPECS.keys():
        coll = bpy.data.collections["VI_Shell_" + room]
        objs = list(coll.objects)
        saved = [o.location.copy() for o in objs]
        for o in objs: o.location = (0, 0, 0)
        export_fbx(objs, os.path.join(OUT, "Shells", "VI_Shell_" + room + ".fbx"))
        for o, l in zip(objs, saved): o.location = l

# ------------------------------------------------------------------ preview renders

def _setup_render(res=(1280, 800)):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    w = sc.world or bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.05, 0.045, 0.04, 1); bg.inputs[1].default_value = 1.0
    sun = bpy.data.objects.get("VI_Sun")
    if sun is None:
        sun = bpy.data.objects.new("VI_Sun", bpy.data.lights.new("VI_Sun", 'SUN')); sc.collection.objects.link(sun)
    sun.data.energy = 3.0; sun.data.color = (1.0, 0.9, 0.78); sun.rotation_euler = (math.radians(40), math.radians(10), math.radians(30))
    cam = bpy.data.objects.get("VI_Cam")
    if cam is None:
        cam = bpy.data.objects.new("VI_Cam", bpy.data.cameras.new("VI_Cam")); sc.collection.objects.link(cam)
    sc.camera = cam
    return sc, cam

def _look(cam, at, frm, lens=30):
    cam.location = frm; cam.data.lens = lens
    d = Vector(at) - Vector(frm); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

def _only(colls):
    for c in bpy.context.scene.collection.children: c.hide_render = c.name not in colls; c.hide_viewport = c.name not in colls

def render_room(room, path, extra=()):
    """the room as the game's camera sees it: from the door side, above; the door wall and the door hidden"""
    sc, cam = _setup_render()
    w, d = SPECS[room]
    colls = ["VI_Shell_" + room] + list(extra)
    _only(colls)
    saved = {}
    for o in bpy.data.collections["VI_Shell_" + room].objects:
        saved[o.name] = (o.location.copy(), o.hide_render); o.location = (0, 0, 0)
        if o.name.endswith("_WallS") or o.name.endswith("_Door"): o.hide_render = True
    _look(cam, (0, -0.05 * d, 0.6), (0, d * 0.62 + 5.0, max(w, d) * 0.62 + 4.0), 24)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in bpy.data.collections["VI_Shell_" + room].objects:
        o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False; c.hide_viewport = False
    return path

def render_pieces(names, path, gap=0.6, res=(1600, 900)):
    """a row of pieces seen from the front-left and above (their fronts face Blender -Y)"""
    sc, cam = _setup_render(res)
    coll = bpy.data.collections["VI_Pieces"]
    _only(["VI_Pieces"])
    saved = {o.name: (o.location.copy(), o.hide_render) for o in coll.objects}
    for o in coll.objects: o.hide_render = o.name not in names
    x = 0.0; obs = [coll.objects[n] for n in names]
    widths = [max(o.dimensions.x, 0.6) for o in obs]
    total = sum(widths) + gap * (len(obs) - 1); x = -total / 2
    hmax = max(o.dimensions.z for o in obs)
    for o, wd in zip(obs, widths):
        o.location = (x + wd / 2, 0, 0); x += wd + gap
    span = max(total, hmax * 1.8)
    _look(cam, (0, 0, hmax * 0.38), (-span * 0.1, -span * 0.62 - 1.2, span * 0.3 + hmax * 0.55), 35)
    fill = bpy.data.objects.get("VI_Fill")
    if fill is None:
        fill = bpy.data.objects.new("VI_Fill", bpy.data.lights.new("VI_Fill", 'SUN')); sc.collection.objects.link(fill)
    fill.data.energy = 1.2; fill.rotation_euler = (math.radians(60), 0, math.radians(-150))
    bg = sc.world.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.32, 0.3, 0.28, 1)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    bg.inputs[0].default_value = (0.05, 0.045, 0.04, 1); fill.data.energy = 0.0
    for o in coll.objects: o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False; c.hide_viewport = False
    return path
