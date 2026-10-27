# Ashvale town building kits (2026-10-27): Saltreach (SRK_*) and Ashvale (AVK_*).
# Run inside Blender: exec(open(path).read()); build_all()
#
# Piece conventions (what the Unity dresser expects, like the Sunwell kit):
#   walls / corners / gables: X along the wall (-1..1 m for a 2 m piece), Y = 0 the OUTSIDE face, +Y inward
#   (0.4 m thick, the inner face is plaster: the houses are walked into), Z up. Outside = -Y (-> Unity +Z after
#   the export turns it). One storey = 3 m; the dresser stretches pieces to fit (x: the side, z: the storey).
#   roof course: 2 m along the ridge (X), 1 m of horizontal run (Y, eave at Y=0 going up toward +Y), pitch 0.55
#   (the game's roofs: a 45 deg box scaled 0.55 in y), origin at the course's lower edge.
#   gable: a unit triangle, half-span 1 m, rise 0.55, thickness 0.4 (scaled uniformly in X/Z by the half-span).
import bpy, bmesh, math
from mathutils import Matrix, Vector

PITCH = 0.55
TH = 0.4

def lin(c):
    return tuple(c) + (1.0,)

PALETTES = {
    "SRK": {
        "Stone": (0.30, 0.29, 0.27), "StoneDark": (0.20, 0.20, 0.19), "Plaster": (0.80, 0.79, 0.74),
        "Boards": (0.17, 0.33, 0.43), "Timber": (0.10, 0.07, 0.05), "Trim": (0.82, 0.82, 0.78),
        "Shutter": (0.07, 0.26, 0.33), "Glass": (0.05, 0.08, 0.11), "Door": (0.22, 0.09, 0.05),
        "Slate": (0.10, 0.12, 0.15), "SlateLight": (0.15, 0.17, 0.20), "Iron": (0.05, 0.05, 0.05),
        "Planks": (0.33, 0.22, 0.12), "Brick": (0.36, 0.14, 0.08),
    },
    "AVK": {
        "Stone": (0.36, 0.33, 0.28), "StoneDark": (0.24, 0.22, 0.19), "Plaster": (0.80, 0.70, 0.52),
        "Oak": (0.15, 0.085, 0.04), "OakLight": (0.30, 0.18, 0.09), "Shutter": (0.10, 0.24, 0.10),
        "Glass": (0.06, 0.09, 0.10), "Door": (0.25, 0.13, 0.06), "Iron": (0.05, 0.05, 0.05),
        "Tile": (0.42, 0.13, 0.07), "TileDark": (0.30, 0.09, 0.05), "Thatch": (0.55, 0.40, 0.18),
        "ThatchDark": (0.40, 0.28, 0.11), "Planks": (0.33, 0.22, 0.12), "Brick": (0.40, 0.16, 0.09),
        "ChurchStone": (0.40, 0.38, 0.34),
    },
}

def material(kit, name):
    full = kit + "_" + name
    m = bpy.data.materials.get(full)
    if m is None:
        m = bpy.data.materials.new(full)
        m.use_nodes = True
    c = lin(PALETTES[kit][name])
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = c
    bsdf.inputs["Roughness"].default_value = 0.85 if name not in ("Glass", "Iron") else 0.3
    m.diffuse_color = c
    return m

class Piece:
    """Collects boxes / wedges into one mesh with material slots."""
    def __init__(self, kit, name):
        self.kit, self.name = kit, name
        self.bm = bmesh.new()
        self.mats = []

    def _mi(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def box(self, mat, x0, x1, y0, y1, z0, z1, rot=None, pivot=None):
        """Axis-aligned box from min/max corners, optionally rotated (Euler xyz degrees) about pivot."""
        mi = self._mi(mat)
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res["verts"]
        m = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Diagonal((abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), 1))
        if rot is not None:
            pv = Vector(pivot if pivot else ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
            r = (Matrix.Rotation(math.radians(rot[2]), 4, 'Z') @ Matrix.Rotation(math.radians(rot[1]), 4, 'Y') @ Matrix.Rotation(math.radians(rot[0]), 4, 'X'))
            m = Matrix.Translation(pv) @ r @ Matrix.Translation(-pv) @ m
        bmesh.ops.transform(self.bm, matrix=m, verts=verts)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = mi
        return verts

    def prism(self, mat, pts_xz, y0, y1):
        """A flat polygon in X/Z extruded along Y (gables, wedges)."""
        mi = self._mi(mat)
        vs0 = [self.bm.verts.new((x, y0, z)) for x, z in pts_xz]
        vs1 = [self.bm.verts.new((x, y1, z)) for x, z in pts_xz]
        n = len(pts_xz)
        faces = [self.bm.faces.new(vs0[::-1]), self.bm.faces.new(vs1)]
        for i in range(n):
            j = (i + 1) % n
            faces.append(self.bm.faces.new((vs0[i], vs0[j], vs1[j], vs1[i])))
        for f in faces:
            f.material_index = mi

    def build(self, coll, bevel=0.015):
        me = bpy.data.meshes.new(self.kit + "_" + self.name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.kit + "_" + self.name, me)
        coll.objects.link(ob)
        for p in me.polygons:
            p.use_smooth = False
        if bevel > 0:
            bv = ob.modifiers.new("Bevel", 'BEVEL')
            bv.width = bevel; bv.segments = 1; bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(35)
            bv.harden_normals = False
        return ob

# ------------------------------------------------------------------ shared wall parts

def window(p, M, cx, z0, w, h, style):
    """A window in the outer face: recessed glass, frame, sill, lintel, shutters (open, against the wall)."""
    k = p.kit
    x0, x1 = cx - w / 2, cx + w / 2
    p.box(M["Glass"], x0, x1, 0.12, 0.16, z0, z0 + h)                               # glass, set back
    fr = M["Trim"] if k == "SRK" else M["Oak"]
    t = 0.09
    p.box(fr, x0 - t, x0, -0.04, 0.16, z0, z0 + h)                                    # jambs
    p.box(fr, x1, x1 + t, -0.04, 0.16, z0, z0 + h)
    p.box(fr, x0 - t, x1 + t, -0.04, 0.16, z0 + h, z0 + h + t)                        # head
    p.box(fr, x0, x1, 0.10, 0.15, z0 + h / 2 - 0.025, z0 + h / 2 + 0.025)             # glazing bars
    p.box(fr, cx - 0.025, cx + 0.025, 0.10, 0.15, z0, z0 + h)
    sill = M["StoneDark"] if k == "SRK" else M["OakLight"]
    p.box(sill, x0 - 0.16, x1 + 0.16, -0.12, 0.10, z0 - 0.08, z0)                     # sill
    if style == "shutters":
        sh = M["Shutter"]
        for side in (-1, 1):
            sx0 = (x0 - t - w / 2 - 0.02) if side < 0 else (x1 + t + 0.02)
            sx1 = sx0 + w / 2
            p.box(sh, sx0, sx1, -0.07, -0.01, z0 + 0.02, z0 + h - 0.02)
            for zz in (0.25, 0.75):                                                    # battens
                p.box(sh, sx0 + 0.03, sx1 - 0.03, -0.10, -0.06, z0 + h * zz - 0.04, z0 + h * zz + 0.04)
    if style == "box" and k == "AVK":                                                  # a flower box
        p.box(M["OakLight"], x0 - 0.05, x1 + 0.05, -0.30, -0.08, z0 - 0.28, z0 - 0.08)

def inner_face(p, M, x0, x1, z0, z1):
    p.box(M["Plaster"], x0, x1, TH - 0.06, TH, z0, z1)

def door(p, M, z1):
    """An open doorway, 2 m piece: posts and a lintel beam, a door leaf swung inward against the side."""
    k = p.kit
    fr = M["Timber"] if k == "SRK" else M["Oak"]
    p.box(fr, -1.0, -0.86, -0.06, TH, 0.0, 2.6)
    p.box(fr, 0.86, 1.0, -0.06, TH, 0.0, 2.6)
    p.box(fr, -1.12, 1.12, -0.08, TH, 2.6, 2.84)                                       # lintel beam
    p.box(M["Door"], -0.84, -0.78, 0.30, 1.30, 0.04, 2.54)                             # leaf, open inward
    p.box(M["Iron"], -0.86, -0.76, 0.40, 1.20, 0.5, 0.56)
    p.box(M["Iron"], -0.86, -0.76, 0.40, 1.20, 2.0, 2.06)

# ------------------------------------------------------------------ Saltreach

def srk_wall(coll, M, kind, storey):
    """kind: plain | window | door. storey: ground (stone plinth, whitewash) | upper (painted weatherboard)."""
    p = Piece("SRK", "Wall" + ("" if kind == "plain" else kind.capitalize()) + ("" if storey == "ground" else "Upper"))
    H = 3.0
    has_win = kind == "window"
    wx0, wx1, wz0, wz1 = -0.5, 0.5, 1.0, 2.25
    if storey == "upper":
        wz0, wz1 = 0.75, 2.0
    def face(z0, z1, mat, depth=0.0):
        """the outer face between z0 and z1, leaving the window hole"""
        if has_win and z1 > wz0 and z0 < wz1:
            if z0 < wz0: p.box(mat, -1, 1, depth, TH, z0, wz0)
            if z1 > wz1: p.box(mat, -1, 1, depth, TH, wz1, z1)
            a, b = max(z0, wz0), min(z1, wz1)
            p.box(mat, -1, wx0, depth, TH, a, b); p.box(mat, wx1, 1, depth, TH, a, b)
        else:
            p.box(mat, -1, 1, depth, TH, z0, z1)
    if kind == "door":
        face(2.6, H, M["Plaster"] if storey == "ground" else M["Boards"])
        p.box(M["Stone"], -1.0, 1.0, -0.10, 0.10, -0.6, 0.0)                           # foundation under the threshold
        door(p, M, H)
        inner_face(p, M, -1, -0.86, 0, 2.6); inner_face(p, M, 0.86, 1, 0, 2.6)
    elif storey == "ground":
        p.box(M["Stone"], -1.0, 1.0, -0.10, TH, -0.6, 0.7)                               # stone plinth, a lip out
        p.box(M["StoneDark"], -1.0, 1.0, -0.14, 0.05, 0.62, 0.72)                        # its cap
        face(0.7, H, M["Plaster"])
        inner_face(p, M, -1, 1, 0.0, H)
    else:
        # weatherboards: overlapping courses, each a sloped strip
        z = 0.0
        while z < H - 0.01:
            z1 = min(H, z + 0.25)
            if has_win and z1 > wz0 and z < wz1:
                p.box(M["Boards"], -1, wx0 - 0.09, -0.05, 0.05, z, z1, rot=(-6, 0, 0), pivot=(0, 0.0, z))
                p.box(M["Boards"], wx1 + 0.09, 1, -0.05, 0.05, z, z1, rot=(-6, 0, 0), pivot=(0, 0.0, z))
            else:
                p.box(M["Boards"], -1, 1, -0.05, 0.05, z, z1, rot=(-6, 0, 0), pivot=(0, 0.0, z))
            z = z1
        face(0.0, H, M["Plaster"], depth=0.05)   # the wall behind the boards (and the plaster inside)
        p.box(M["Timber"], -1, 1, -0.10, 0.08, -0.05, 0.12)                             # the floor beam band
    if has_win:
        window(p, M, 0.0, wz0, wx1 - wx0, wz1 - wz0, "shutters")
    return p.build(coll, bevel=0.0)

def srk_corner(coll, M, storey):
    p = Piece("SRK", "Corner" + ("" if storey == "ground" else "Upper"))
    # an L post wrapping the corner, outside faces -X and -Y; the dresser turns it per corner
    if storey == "ground":
        for i, z in enumerate([0.7, 1.15, 1.6, 2.05, 2.5]):                              # stone quoins, alternating
            a = 0.55 if i % 2 == 0 else 0.35
            b = 0.35 if i % 2 == 0 else 0.55
            p.box(M["Stone"], -0.10, a, -0.10, 0.12, z, z + 0.43)
            p.box(M["Stone"], -0.10, 0.12, -0.10, b, z, z + 0.43)
        p.box(M["Stone"], -0.14, 0.6, -0.14, 0.6, -0.6, 0.72)
        p.box(M["StoneDark"], -0.16, 0.62, -0.16, 0.62, 0.62, 0.72)
        p.box(M["Plaster"], -0.06, 0.4, -0.06, 0.4, 2.93, 3.0)
    else:
        p.box(M["Trim"], -0.08, 0.20, -0.08, 0.06, 0.0, 3.0)                             # corner boards
        p.box(M["Trim"], -0.08, 0.06, -0.08, 0.20, 0.0, 3.0)
    return p.build(coll)

def roof_course(coll, kit, M, name, mat_a, mat_b, rows=2, thatch=False):
    """2 m along the ridge, 1 m of run: rows of slates/tiles (or a thick thatch layer) on a deck."""
    p = Piece(kit, name)
    ang = math.degrees(math.atan(PITCH))
    L = math.hypot(1.0, PITCH)                     # slope length of the course
    # build flat (slope along +Y), then tilt about the eave line
    if thatch:
        p.box(mat_a, -1.0, 1.0, 0.0, L + 0.05, 0.0, 0.32)
        p.box(mat_b, -1.0, 1.0, -0.06, 0.25, -0.04, 0.30)          # the rounded lip of the course
        for i in range(8):                                          # bundle grooves
            x = -0.875 + i * 0.25
            p.box(mat_b, x - 0.02, x + 0.02, 0.25, L, 0.30, 0.335)
    else:
        p.box(M["Planks"] if "Planks" in PALETTES[kit] else mat_b, -1.0, 1.0, 0.0, L, 0.0, 0.06)   # deck
        step = L / rows
        for r in range(rows):
            y0 = r * step - 0.06
            n = 5 if kit == "SRK" else 6
            w = 2.0 / n
            off = (w / 2) if r % 2 else 0.0
            for i in range(n + 1):
                x0 = -1.0 + i * w - off
                x1 = x0 + w - 0.03
                x0c, x1c = max(-1.0, x0), min(1.0, x1)
                if x1c - x0c < 0.05: continue
                mat = mat_a if (i + r * 3) % 4 else mat_b
                p.box(mat, x0c, x1c, y0, y0 + step + 0.06, 0.06, 0.12, rot=(-5, 0, 0), pivot=(0, y0 + step, 0.06))
    ob = p.build(coll, bevel=0.01 if not thatch else 0.04)
    ob.data.transform(Matrix.Rotation(math.radians(ang), 4, 'X'))
    return ob

def ridge(coll, kit, M, mat):
    p = Piece(kit, "Ridge")
    if kit == "AVK" and mat.name.endswith("Thatch"):
        p.box(mat, -1.0, 1.0, -0.35, 0.35, -0.1, 0.32)
        p.box(M["ThatchDark"], -1.0, 1.0, -0.38, 0.38, 0.08, 0.2)
        for i in range(4):                                           # liggers (hazel pins)
            x = -0.75 + i * 0.5
            p.box(M["OakLight"], x - 0.25, x + 0.25, -0.395, 0.395, 0.15, 0.17, rot=(0, 0, 30))
    else:
        for i in range(2):                                           # two ridge tiles, a little apart
            x0 = -1.0 + i * 1.0
            p.box(mat, x0 + 0.01, x0 + 0.99, -0.16, 0.16, -0.05, 0.12)
            p.box(mat, x0 + 0.01, x0 + 0.99, -0.10, 0.10, 0.10, 0.18)
    return p.build(coll)

def gable(coll, kit, M, name, face_mat, frame=False, boards=False):
    """Unit gable triangle (half-span 1, rise PITCH), outside face at Y=0, 0.4 thick; inner plaster."""
    p = Piece(kit, name)
    pts = [(-1.0, 0.0), (1.0, 0.0), (0.0, PITCH)]
    p.prism(M["Plaster"], pts, 0.06, TH)
    if boards:   # board-and-batten: the boarded face, thin battens over the joints (thin, so their tops follow the slope)
        p.prism(face_mat, pts, 0.0, 0.07)
        n = 10
        for i in range(1, n):
            x = -1.0 + i * 2.0 / n
            ztop = PITCH * (1 - abs(x) - 0.012) - 0.01
            if ztop > 0.03:
                p.box(face_mat, x - 0.01, x + 0.01, -0.025, 0.0, 0.0, ztop)
    else:
        p.prism(face_mat, pts, 0.0, 0.07)
    if frame:    # half-timber: a king post and two struts (thin: the piece is scaled by the half-span)
        o = M["Oak"]
        p.box(o, -0.025, 0.025, -0.03, 0.02, 0.0, PITCH - 0.06)
        p.box(o, -0.97, 0.97, -0.03, 0.02, 0.0, 0.025)
        cz = 0.24
        cx = 1 - cz / PITCH - 0.04
        p.box(o, -cx, cx, -0.03, 0.02, cz - 0.015, cz + 0.015)
    return p.build(coll, bevel=0.0)

def verge(coll, kit, M, mat):
    """The barge board along a gable's slope: flat along X, one unit = 1 m of run (its slope length); the dresser
    stretches it in X by the run and tilts it up by atan(PITCH)."""
    p = Piece(kit, "Verge")
    L = math.hypot(1.0, PITCH)
    p.box(mat, 0.0, L, -0.10, 0.06, -0.20, 0.06)
    return p.build(coll)

def chimney(coll, kit, M):
    p = Piece(kit, "Chimney")
    mat = M["Brick"] if kit == "AVK" else M["Stone"]
    p.box(mat, -0.45, 0.45, -0.35, 0.35, 0.0, 2.6)
    for z in (0.5, 1.1, 1.7):
        p.box(M["StoneDark"], -0.47, 0.47, -0.37, 0.37, z, z + 0.04)
    p.box(M["StoneDark"], -0.55, 0.55, -0.45, 0.45, 2.6, 2.78)
    for s in (-1, 1):
        p.box(M["Brick"] if kit == "SRK" else M["StoneDark"], s * 0.18 - 0.11, s * 0.18 + 0.11, -0.11, 0.11, 2.78, 3.05)
    return p.build(coll)

def floor_piece(coll, kit, M):
    p = Piece(kit, "Floor")
    n = 8
    for i in range(n):
        x0 = -1.0 + i * 2.0 / n
        mat = M["Planks"]
        p.box(mat, x0 + 0.006, x0 + 2.0 / n - 0.006, -1.0, 1.0, -0.12, 0.0)
    return p.build(coll, bevel=0.008)

def stairs(coll, kit, M, name, run, rise, width, stone):
    """A straight flight climbing toward +Y from the origin (bottom front edge). rise < 0: down (cellar)."""
    p = Piece(kit, name)
    steps = max(6, round(abs(rise) / 0.23))
    sr, sh = run / steps, rise / steps
    mat = M["StoneDark"] if stone else M["Planks"]
    for i in range(steps):
        top = (i + 1) * sh if rise > 0 else i * sh
        y0, y1 = i * sr, (i + 1) * sr + 0.02
        if stone:
            p.box(mat, -width / 2, width / 2, y0, y1, top - 0.22, top)
        else:
            p.box(mat, -width / 2, width / 2, y0, y1, top - 0.06, top)                 # tread
            p.box(M["Planks"], -width / 2 + 0.02, width / 2 - 0.02, y0, y0 + 0.03, top - abs(sh), top - 0.06)   # riser
    if not stone:
        wood = M["Timber"] if kit == "SRK" else M["Oak"]
        ang = math.atan2(rise, run)
        Ls = math.hypot(run, rise)
        for s in (-1, 1):                                                                # stringers
            ob_x = s * (width / 2 + 0.03)
            p.box(wood, ob_x - 0.04, ob_x + 0.04, 0.0, Ls, -0.30, 0.0, rot=(math.degrees(ang), 0, 0), pivot=(ob_x, 0, 0))
        hx = -(width / 2 + 0.03)
        p.box(wood, hx - 0.03, hx + 0.03, 0.0, Ls, 0.88, 0.94, rot=(math.degrees(ang), 0, 0), pivot=(hx, 0, 0))   # handrail
        for f in (0.0, 0.33, 0.66, 1.0):
            y, z = run * f, rise * f
            p.box(wood, hx - 0.035, hx + 0.035, y - 0.035, y + 0.035, z, z + 0.92)
    return p.build(coll, bevel=0.01)

# ------------------------------------------------------------------ Ashvale

def avk_wall(coll, M, kind, storey, stone=False):
    """Ashvale: ground = fieldstone footing + cream plaster between oak posts; upper = close half-timbering with
    braces. stone=True: the church's dressed stone with a lancet window."""
    tag = "Stone" if stone else ""
    p = Piece("AVK", tag + "Wall" + ("" if kind == "plain" else kind.capitalize()) + ("" if storey == "ground" else "Upper"))
    H = 3.0
    O = M["Oak"]
    if stone:
        cs = M["ChurchStone"]
        if kind == "window":
            # a tall lancet: the opening as a stack, the pointed head by two tilted stones
            p.box(cs, -1, -0.36, 0.0, TH, 0, H); p.box(cs, 0.36, 1, 0.0, TH, 0, H)
            p.box(cs, -0.36, 0.36, 0.0, TH, 0, 0.6); p.box(cs, -0.36, 0.36, 0.0, TH, 2.55, H)
            p.box(M["Glass"], -0.36, 0.36, 0.14, 0.18, 0.6, 2.55)
            for s in (-1, 1):
                p.box(cs, s * 0.36 - 0.2 * (1 + s) / 2, s * 0.36 + 0.2 * (1 - s) / 2, 0.0, TH, 2.2, 2.55)
            p.box(M["StoneDark"], -0.48, 0.48, -0.12, 0.10, 0.5, 0.6)                    # sill
            p.box(M["StoneDark"], -0.04, 0.04, 0.10, 0.15, 0.6, 2.55)                    # mullion
            p.box(M["StoneDark"], -0.36, 0.36, 0.10, 0.15, 1.55, 1.6)
        else:
            p.box(cs, -1, 1, 0.0, TH, 0, H)
        for ci, z in enumerate((0.0, 0.75, 1.5, 2.25)):                                    # coursing lines, block joints
            p.box(M["StoneDark"], -1, 1, -0.02, 0.02, z + 0.72, z + 0.75)
            for jx in ((-0.5, 0.5) if ci % 2 == 0 else (-1.0, 0.0, 1.0)):
                if kind == "window" and abs(jx) < 0.5: continue
                if abs(jx) == 1.0: continue
                p.box(M["StoneDark"], jx - 0.015, jx + 0.015, -0.02, 0.02, z + 0.36 if ci % 2 else z, z + 0.72)
        p.box(M["StoneDark"], -1, 1, -0.14, TH, -0.4, 0.35)                               # plinth
        inner_face(p, M, -1, 1, 0, H)
        return p.build(coll)
    win = kind == "window"
    wz0, wz1 = (1.05, 2.25) if storey == "ground" else (0.8, 2.05)
    # the plaster infill
    def fill(z0, z1):
        if win and z1 > wz0 and z0 < wz1:
            if z0 < wz0: p.box(M["Plaster"], -1, 1, 0.04, TH, z0, wz0)
            if z1 > wz1: p.box(M["Plaster"], -1, 1, 0.04, TH, wz1, z1)
            p.box(M["Plaster"], -1, -0.5, 0.04, TH, max(z0, wz0), min(z1, wz1)); p.box(M["Plaster"], 0.5, 1, 0.04, TH, max(z0, wz0), min(z1, wz1))
        else:
            p.box(M["Plaster"], -1, 1, 0.04, TH, z0, z1)
    if kind == "door":
        p.box(M["Plaster"], -1, 1, 0.04, TH, 2.84, H)
        p.box(M["Stone"], -1.0, 1.0, -0.10, 0.10, -0.6, 0.0)
        door(p, M, H)
        p.box(O, -1, 1, -0.06, 0.06, H - 0.16, H)                                         # the top plate
        inner_face(p, M, -1, -0.86, 0, 2.6); inner_face(p, M, 0.86, 1, 0, 2.6)
        return p.build(coll)
    if storey == "ground":
        # fieldstone footing: a few irregular stones proud of the face
        p.box(M["Stone"], -1, 1, -0.06, TH, -0.6, 0.85)
        xs = [-1.0, -0.62, -0.18, 0.3, 0.68, 1.0]
        for i in range(len(xs) - 1):
            for j, (z0, z1) in enumerate(((0.0, 0.42), (0.44, 0.84))):
                sx = xs[i] + (0.17 if j else 0.0)
                ex = min(1.0, xs[i + 1] + (0.17 if j else 0.0))
                if ex - sx < 0.12: continue
                p.box(M["StoneDark"] if (i + j) % 3 == 0 else M["Stone"], sx + 0.02, ex - 0.02, -0.12, 0.0, z0 + 0.02, z1 - 0.02)
        fill(0.85, H)
        p.box(O, -1, 1, -0.06, 0.06, 0.85, 1.0)                                           # sill beam
        p.box(O, -1, 1, -0.06, 0.06, H - 0.16, H)                                         # top plate
        for x in (-1.0, 1.0):
            p.box(O, x - 0.08 if x > 0 else x, x if x > 0 else x + 0.08, -0.06, 0.06, 0.85, H)
        if not win:
            p.box(O, -0.06, 0.06, -0.06, 0.06, 0.85, H)                                    # stud
    else:
        fill(0.0, H)
        p.box(O, -1, 1, -0.07, 0.06, 0.0, 0.18)                                           # bressummer
        p.box(O, -1, 1, -0.06, 0.06, H - 0.16, H)
        if not win: p.box(O, -1, 1, -0.06, 0.06, 1.35, 1.45)   # mid rail
        for x in (-1.0, 1.0):
            p.box(O, x - 0.08 if x > 0 else x, x if x > 0 else x + 0.08, -0.06, 0.06, 0.0, H)
        if win:
            for x in (-0.6, 0.6):
                p.box(O, x - 0.05, x + 0.05, -0.06, 0.06, 0.0, H)
            p.box(O, -1, -0.6, -0.06, 0.06, 1.35, 1.45); p.box(O, 0.6, 1, -0.06, 0.06, 1.35, 1.45)
        else:
            # a pair of steep braces: the classic "V"
            for s in (-1, 1):
                p.box(O, s * 0.5 - 0.05, s * 0.5 + 0.05, -0.06, 0.06, 0.18, H - 0.16, rot=(0, s * 22, 0))
    inner_face(p, M, -1, 1, 0, H)
    if win:
        window(p, M, 0.0, wz0, 1.0, wz1 - wz0, "box" if storey == "ground" else "plain")
    return p.build(coll)

def belfry(coll, M):
    """A bell-cote for the church ridge: a stone pier with an open arch, a bell, a little pitched cap. Origin at the
    ridge line (it straddles the ridge, its foot sunk into the roof)."""
    p = Piece("AVK", "Belfry")
    cs, dk = M["ChurchStone"], M["StoneDark"]
    p.box(cs, -0.9, 0.9, -0.55, 0.55, -1.2, 0.6)              # the base, down into the roof
    p.box(dk, -0.95, 0.95, -0.6, 0.6, 0.6, 0.72)
    for s in (-1, 1):
        p.box(cs, s * 0.55 - 0.25, s * 0.55 + 0.25, -0.5, 0.5, 0.72, 2.3)   # piers either side of the opening
    p.box(cs, -0.8, 0.8, -0.5, 0.5, 2.3, 2.6)
    p.box(dk, -0.06, 0.06, -0.06, 0.06, 1.9, 2.3)               # the bell's yoke and the bell
    p.box(M["Iron"], -0.24, 0.24, -0.24, 0.24, 1.45, 1.9)
    p.box(M["Iron"], -0.30, 0.30, -0.30, 0.30, 1.40, 1.5)
    p.prism(M["TileDark"], [(-0.95, 2.6), (0.95, 2.6), (0.0, 3.25)], -0.6, 0.6)   # a little pitched cap
    p.box(M["Iron"], -0.03, 0.03, -0.03, 0.03, 3.2, 3.62)        # a plain iron finial: a spike and a ball
    p.box(M["Iron"], -0.09, 0.09, -0.09, 0.09, 3.62, 3.8)
    return p.build(coll)

def wall_fill(coll, kit, M, name, mat, top_plate=None):
    """A plain 2 x 3 m wall (no footing, no window) for above a door in a storey taller than 3 m."""
    p = Piece(kit, name)
    p.box(mat, -1, 1, 0.0, TH, 0.0, 3.0)
    if top_plate is not None:
        p.box(top_plate, -1, 1, -0.06, 0.06, 2.84, 3.0)
    inner_face(p, M, -1, 1, 0, 3.0)
    return p.build(coll, bevel=0.0)

def door_closed(coll, kit, M):
    """A shut door for the houses you can't enter: frame, a planked leaf with iron straps, the wall above."""
    p = Piece(kit, "WallDoorClosed")
    fr = M["Timber"] if kit == "SRK" else M["Oak"]
    p.box(fr, -1.0, -0.86, -0.06, TH, 0.0, 2.6)
    p.box(fr, 0.86, 1.0, -0.06, TH, 0.0, 2.6)
    p.box(fr, -1.12, 1.12, -0.08, TH, 2.6, 2.84)
    p.box(M["Plaster"], -1, 1, 0.04, TH, 2.84, 3.0)
    for i in range(6):                                                                  # the planks
        x0 = -0.86 + i * (1.72 / 6)
        p.box(M["Door"], x0 + 0.008, x0 + 1.72 / 6 - 0.008, 0.06, 0.16, 0.0, 2.6)
    for z in (0.5, 2.0):
        p.box(M["Iron"], -0.8, 0.6, 0.02, 0.06, z, z + 0.08)
    p.box(M["Iron"], 0.55, 0.65, 0.0, 0.06, 1.15, 1.3)                                  # the latch
    p.box(M["Stone"], -1.0, 1.0, -0.10, 0.10, -0.6, 0.0)
    inner_face(p, M, -1, 1, 0, 3.0)
    return p.build(coll)

def block(coll, kit, M, name, mat, band=None):
    """A unit block (2 x 1 x 1 m, centred) to stand in for a plain box: a foundation, a beam, a step. The dresser
    stretches it to the box it replaces."""
    p = Piece(kit, name)
    p.box(mat, -1.0, 1.0, -0.5, 0.5, -0.5, 0.5)
    if band is not None:                     # coursing lines on the two long faces and the top
        for z in (-0.17, 0.17):
            p.box(band, -1.0, 1.0, -0.52, 0.52, z - 0.015, z + 0.015)
        for x in (-0.5, 0.5):
            p.box(band, x - 0.015, x + 0.015, -0.52, 0.52, -0.5, 0.5)
    return p.build(coll, bevel=0.02)

def flagstones(coll, kit, M):
    """2 x 2 m of flagstone floor (cellars, the guild, the forge): irregular slabs with dark joints."""
    p = Piece(kit, "FloorStone")
    p.box(M["StoneDark"], -1.0, 1.0, -1.0, 1.0, -0.12, -0.02)
    rows = [(-1.0, -0.35), (-0.35, 0.3), (0.3, 1.0)]
    cuts = [[-1.0, -0.2, 0.55, 1.0], [-1.0, -0.6, 0.2, 1.0], [-1.0, 0.0, 1.0]]
    for (y0, y1), xs in zip(rows, cuts):
        for i in range(len(xs) - 1):
            p.box(M["Stone"], xs[i] + 0.02, xs[i + 1] - 0.02, y0 + 0.02, y1 - 0.02, -0.12, 0.0)
    return p.build(coll, bevel=0.01)

def avk_corner(coll, M, storey):
    p = Piece("AVK", "Corner" + ("" if storey == "ground" else "Upper"))
    O = M["Oak"]
    if storey == "ground":
        p.box(M["Stone"], -0.14, 0.5, -0.14, 0.5, -0.6, 0.85)
        p.box(O, -0.10, 0.16, -0.10, 0.16, 0.85, 3.0)
    else:
        p.box(O, -0.10, 0.16, -0.10, 0.16, 0.0, 3.0)
    return p.build(coll)

# ------------------------------------------------------------------ build everything

def kit_collection(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(c)
    for o in list(c.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    return c

def build_saltreach():
    c = kit_collection("SaltreachKit")
    M = {n: material("SRK", n) for n in PALETTES["SRK"]}
    out = []
    for storey in ("ground", "upper"):
        for kind in ("plain", "window"):
            out.append(srk_wall(c, M, kind, storey))
        out.append(srk_corner(c, M, storey))
    out.append(srk_wall(c, M, "door", "ground"))
    out.append(wall_fill(c, "SRK", M, "WallFill", M["Plaster"]))
    out.append(door_closed(c, "SRK", M))
    out.append(block(c, "SRK", M, "Foundation", M["Stone"], M["StoneDark"]))
    out.append(block(c, "SRK", M, "Beam", M["Timber"]))
    out.append(flagstones(c, "SRK", M))
    out.append(roof_course(c, "SRK", M, "RoofSlate", M["Slate"], M["SlateLight"], rows=3))
    out.append(ridge(c, "SRK", M, M["StoneDark"]))
    out.append(gable(c, "SRK", M, "Gable", M["Boards"], boards=True))
    out.append(verge(c, "SRK", M, M["Trim"]))
    out.append(chimney(c, "SRK", M))
    out.append(floor_piece(c, "SRK", M))
    out.append(stairs(c, "SRK", M, "Stairs", 4.4, 3.0, 1.7, False))
    out.append(stairs(c, "SRK", M, "CellarStairs", 3.3, -2.6, 1.5, True))
    return out

def build_ashvale():
    c = kit_collection("AshvaleKit")
    M = {n: material("AVK", n) for n in PALETTES["AVK"]}
    out = []
    for storey in ("ground", "upper"):
        for kind in ("plain", "window"):
            out.append(avk_wall(c, M, kind, storey))
        out.append(avk_corner(c, M, storey))
    out.append(avk_wall(c, M, "door", "ground"))
    out.append(wall_fill(c, "AVK", M, "WallFill", M["Plaster"], M["Oak"]))
    out.append(wall_fill(c, "AVK", M, "StoneWallFill", M["ChurchStone"]))
    out.append(door_closed(c, "AVK", M))
    out.append(block(c, "AVK", M, "Foundation", M["Stone"], M["StoneDark"]))
    out.append(block(c, "AVK", M, "Beam", M["Oak"]))
    out.append(flagstones(c, "AVK", M))
    out.append(avk_wall(c, M, "plain", "ground", stone=True))
    out.append(avk_wall(c, M, "window", "ground", stone=True))
    out.append(roof_course(c, "AVK", M, "RoofTile", M["Tile"], M["TileDark"], rows=4))
    out.append(roof_course(c, "AVK", M, "RoofThatch", M["Thatch"], M["ThatchDark"], thatch=True))
    out.append(ridge(c, "AVK", M, M["TileDark"]))
    r2 = ridge(c, "AVK", M, M["Thatch"]); r2.name = "AVK_RidgeThatch"; r2.data.name = "AVK_RidgeThatch"; out.append(r2)
    out.append(gable(c, "AVK", M, "Gable", M["Plaster"], frame=True))
    gs = gable(c, "AVK", M, "GableStone", M["ChurchStone"]); out.append(gs)
    out.append(belfry(c, M))
    out.append(verge(c, "AVK", M, M["Oak"]))
    out.append(chimney(c, "AVK", M))
    out.append(floor_piece(c, "AVK", M))
    out.append(stairs(c, "AVK", M, "Stairs", 4.4, 3.0, 1.7, False))
    return out

def build_all():
    a = build_saltreach()
    b = build_ashvale()
    # lay the pieces out on a grid per kit for inspection (Saltreach at y -40.., Ashvale at y -70..)
    for k, obs in enumerate((a, b)):
        for i, o in enumerate(obs):
            o.location = ((i % 7) * 4.0, -40 - k * 30 - (i // 7) * 6.5, 0)
    return [o.name for o in a + b]

# ------------------------------------------------------------------ assembly (the rules the Unity dresser follows)

def _place(src_name, coll, loc, rot_z=0.0, scale=(1, 1, 1), tint=None, tilt=0.0):
    src = bpy.data.objects[src_name]
    ob = src.copy()
    coll.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = (0, math.radians(tilt), math.radians(rot_z))
    ob.scale = scale
    if tint is not None:   # preview only: a per-house colour for the tinted slot (Unity does it with a property block)
        ob.data = src.data.copy()
        for i, m in enumerate(ob.data.materials):
            if m is not None and tint[0] in m.name:
                nm = m.copy(); nm.name = m.name + "_" + tint[2]
                k = 0.7 if m.name.endswith("Dark") else 1.0   # the darker second tone stays darker
                c = tuple(v * k for v in tint[1]) + (1.0,)
                nm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = c
                nm.diffuse_color = c
                ob.data.materials[i] = nm
    return ob

def assemble(kit, name, origin, w, d, storey_h, door_col=None, roof="RoofSlate", ridge="Ridge", seed=1,
             tint=None, stone=False, chimney=True, belfry=False):
    """A house w (x) by d (y) metres, ridge along x, front (door) at -y. storey_h: list of storey heights (3 m pieces
    stretched). tint: (material tag, colour, suffix) for the preview."""
    import random
    rng = random.Random(seed)
    coll = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if coll.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(coll)
    for o in list(coll.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    ox, oy, oz = origin
    H = sum(storey_h)
    sides = [(-90, d, (-w / 2, 0)), (0, w, (0, -d / 2)), (90, d, (w / 2, 0)), (180, w, (0, d / 2))]   # left, front, right, back
    for rot, length, (cx, cy) in sides:
        n = max(1, round(length / 2))
        seg = length / n
        a = math.radians(rot)
        along = (math.cos(a), math.sin(a))
        z = 0.0
        for si, sh in enumerate(storey_h):
            upper = si > 0
            for i in range(n):
                t = -length / 2 + seg * (i + 0.5)
                px, py = cx + along[0] * t, cy + along[1] * t
                if stone:
                    piece = "StoneWallWindow" if (i % 2 == 1 and rot in (-90, 90)) or (rot in (0, 180) and i in (1, n - 2)) else "StoneWall"
                    if rot == 0 and door_col is not None and i == door_col: piece = "WallDoor"
                elif rot == 0 and not upper and door_col is not None and i == door_col:
                    piece = "WallDoor"
                else:
                    win = rng.random() < (0.55 if rot in (0, 180) else 0.35)
                    piece = ("WallWindow" if win else "Wall") + ("Upper" if upper else "")
                if piece == "WallDoor" and sh > 3.05:
                    _place(kit + "_WallDoor", coll, (ox + px, oy + py, oz + z), rot, (seg / 2, 1, 1), tint)
                    _place(kit + ("_StoneWallFill" if stone else "_WallFill"), coll, (ox + px, oy + py, oz + z + 3.0), rot, (seg / 2, 1, (sh - 3.0) / 3), tint)
                else:
                    _place(kit + "_" + piece, coll, (ox + px, oy + py, oz + z), rot, (seg / 2, 1, sh / 3), tint)
            if not stone:
                for crot, (sx, sy) in ((0, (-1, -1)), (90, (1, -1)), (180, (1, 1)), (-90, (-1, 1))):
                    if rot == crot:
                        _place(kit + "_Corner" + ("Upper" if upper else ""), coll, (ox + sx * w / 2, oy + sy * d / 2, oz + z), crot, (1, 1, sh / 3), tint)
            z += sh
    # the roof: courses from the eaves (0.4 m out, so 0.22 m below the wall top) up to the ridge
    hs = d / 2
    run = hs + 0.4
    nc = max(1, math.ceil(run / 1.0))
    f = run / nc
    length = w + 0.6
    m = max(1, round(length / 2))
    for side in (1, -1):
        for j in range(nc):
            for i in range(m):
                x = -length / 2 + (i + 0.5) * length / m
                y = side * (-run + j * f)
                zc = H - 0.4 * PITCH + j * f * PITCH
                _place(kit + "_" + roof, coll, (ox + x, oy + y, oz + zc), 0 if side == 1 else 180, (length / m / 2, f, f), tint)
    zr = H + hs * PITCH
    for i in range(m):
        x = -length / 2 + (i + 0.5) * length / m
        _place(kit + "_" + ridge, coll, (ox + x, oy, oz + zr + 0.08), 0, (length / m / 2, 1, 1), tint)
    # gables on the end walls, barge boards along their slopes
    for gx, grot in ((-w / 2, -90), (w / 2, 90)):
        _place(kit + ("_GableStone" if stone else "_Gable"), coll, (ox + gx, oy, oz + H), grot, (hs, 1, hs), tint)
        for side in (1, -1):
            vx = gx + (-0.3 if gx < 0 else 0.3)
            _place(kit + "_Verge", coll, (ox + vx, oy - side * run, oz + H - 0.4 * PITCH + 0.12), 90 * side, (run, 1, 1), tilt=-math.degrees(math.atan(PITCH)))
    if belfry:
        _place(kit + "_Belfry", coll, (ox - w / 2 + 1.6, oy, oz + zr), 0, (1, 1, 1), tint)
    if chimney:
        cx = w / 2 - 1.6
        _place(kit + "_Chimney", coll, (ox + cx, oy + 0.8, oz + zr - 0.8 * PITCH - 0.6), 0, (1, 1, 1))
    return coll


def export_all(root):
    """Each kit piece to <root>/<Saltreach|Ashvale>/Kit/<name>.fbx at the origin (Unity axes: -Z forward, Y up)."""
    import os
    done = []
    for cname, town in (("SaltreachKit", "Saltreach"), ("AshvaleKit", "Ashvale")):
        folder = os.path.join(root, town, "Kit")
        os.makedirs(folder, exist_ok=True)
        for ob in bpy.data.collections[cname].objects:
            keep = ob.location.copy()
            ob.location = (0, 0, 0)
            bpy.ops.object.select_all(action='DESELECT')
            ob.select_set(True)
            bpy.context.view_layer.objects.active = ob
            bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                     apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                     use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
            ob.location = keep
            done.append(ob.name)
    return done
