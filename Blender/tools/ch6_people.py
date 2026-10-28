# Chapter VI people (2026-10-28), on act3_people.py's tools (KayKit body on the shared V rig, recoloured palette,
# accessories parented to bones):
#   nyx   Nyx Calloway, the Rogue (rogue_f): a deep hood, a long torn ink-dark cloak open at the front, a mask over
#         the lower face, hair near black; her own accents: a dusk-violet scarf tail and a pale chain-link clasp
# Our own design (the user's reference was only the mood: hooded, masked, a ragged cloak).
# Run in Blender with Blender/Nyx.blend open: exec(open(r"...\ch6_people.py").read()); make("nyx"); render("nyx")
import random
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\act3_people.py").read())

BASES["nyx"] = "rogue_f"

_M_shared = M
def M(name):
    """the shared accessory materials, plus this chapter's own (made by ink_mats)"""
    return MATS[name] if name in MATS else _M_shared(name)

def ink_mats():
    """her cloth: ink with a violet cast, the scarf's dusk violet, the mask's soft dark leather"""
    for name, spec in (("cloak_ink", ((0.045, 0.04, 0.062), 0.92, 0)), ("scarf_dusk", ((0.3, 0.17, 0.38), 0.85, 0)),
                       ("mask_slate", ((0.1, 0.1, 0.12), 0.75, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2])

def hood(bm):
    """a soft cloth hood: over the head, its peak drooping back, falling onto the shoulders, open round the face"""
    c = Vector((0, 0.04, 1.7))
    res = bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=28, radius=1.0)
    unit = {v: v.co.copy() for v in res["verts"]}
    def place(p):
        back = max(0.0, p.y) ** 2 * max(0.0, p.z + 0.3)   # the peak: pulled back and a little down from the crown
        r = 1.0 + (max(0.0, -0.25 - p.z) * 0.55)          # widens below the ears, onto the shoulders
        z = p.z if p.z > -0.25 else -0.25 + (p.z + 0.25) * 1.25
        return c + Vector((p.x * 0.67 * r, p.y * 0.64 * r + back * 0.5, z * 0.64 + back * 0.12))
    def in_face(p): return p.y < -0.2 and (p.x / 0.66) ** 2 + ((p.z + 0.12) / 0.62) ** 2 < 1.0
    # the face opening, cut on the unit sphere
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(in_face(unit[v]) for v in f.verts)], context='FACES')
    # its stepped edge pulled onto a clean oval
    for v in [v for v in bm.verts if v.is_valid and v.is_boundary and v in unit and unit[v].y < -0.1]:
        p = unit[v]; e = math.sqrt((p.x / 0.66) ** 2 + ((p.z + 0.12) / 0.62) ** 2)
        if e < 1e-4: continue
        x = p.x / e; zz = -0.12 + (p.z + 0.12) / e
        y = -math.sqrt(max(0.0, 1 - x * x - zz * zz))
        unit[v] = Vector((x, y, zz))
    for v, p in unit.items():
        if v.is_valid: v.co = place(p)
    # open at the bottom (the neck and shoulders go through)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z < 1.1], context='FACES')
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.04)

def mask(bm):
    """a cloth mask over the nose and mouth, wrapping round to the ears"""
    rows, cols, t = 4, 14, 0.025
    pts = []
    for i in range(rows + 1):
        z = 1.22 + 0.29 * i / rows
        k = 0.86 + 0.14 * math.sin(math.pi * (i / rows) * 0.8)   # narrower at the chin
        row = []
        for j in range(cols + 1):
            a = math.radians(-95 + 190 * j / cols)
            row.append(Vector((math.sin(a) * 0.57 * k, -math.cos(a) * 0.54 * k, z)))
        pts.append(row)
    outer = [[bm.verts.new(p) for p in row] for row in pts]
    inner = [[bm.verts.new(p * Vector((1 - t, 1 - t, 1)) + Vector((0, 0, 0))) for p in row] for row in pts]
    for i in range(rows):
        for j in range(cols):
            bm.faces.new((outer[i][j], outer[i][j + 1], outer[i + 1][j + 1], outer[i + 1][j]))
            bm.faces.new((inner[i][j], inner[i + 1][j], inner[i + 1][j + 1], inner[i][j + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

def cloak_wrap(bm, seed=6):
    """the long cloak from the shoulders to the ankles, all round but the front, its hem torn into tongues"""
    rnd = random.Random(seed)
    rows, cols = 9, 30
    open_half = math.radians(24)                       # the gap down the front
    hem = []
    for j in range(cols + 1):
        long_ = rnd.random()
        hem.append(0.04 + (0.32 if j % 3 else 0.08) * long_ + (0.12 if j % 7 == 0 else 0))
    grid = []
    for i in range(rows + 1):
        t = i / rows
        row = []
        for j in range(cols + 1):
            a = open_half + (2 * math.pi - 2 * open_half) * j / cols   # from the front-left round the back to the front-right
            z_top, z_bot = 1.26, hem[j]
            z = z_top + (z_bot - z_top) * t
            r = 0.5 + 0.34 * t ** 0.9 + 0.04 * math.sin(j * 1.7) * t     # flares, with a few folds
            row.append(Vector((math.sin(a) * r, -math.cos(a) * r * 0.92, z)))
        grid.append(row)
    outer = [[bm.verts.new(p) for p in row] for row in grid]
    inner = [[bm.verts.new(Vector((p.x * 0.96, p.y * 0.96, p.z))) for p in row] for row in grid]
    for i in range(rows):
        for j in range(cols):
            bm.faces.new((outer[i][j], outer[i + 1][j], outer[i + 1][j + 1], outer[i][j + 1]))
            bm.faces.new((inner[i][j], inner[i][j + 1], inner[i + 1][j + 1], inner[i + 1][j]))
    # the torn edge: a few slits up from the hem
    for j in (5, 12, 19, 25):
        for i in (rows - 1, rows - 2):
            for g in (outer, inner):
                g[i][j].co.x *= 1.04; g[i][j].co.y *= 1.04
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

def scarf_tail(bm):
    """a strip of dusk violet from the hood's left side, trailing down behind the shoulder"""
    pts = [Vector((0.55, -0.1, 1.45)), Vector((0.7, 0.1, 1.22)), Vector((0.85, 0.3, 1.0)), Vector((0.98, 0.48, 0.78)), Vector((1.08, 0.62, 0.55)), Vector((1.15, 0.72, 0.36))]
    w = 0.13; prev = None
    for k, p in enumerate(pts):
        tang = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        out = Vector((p.x, p.y, 0)).normalized()
        side = tang.cross(out).normalized() * w * (1 - 0.3 * k / len(pts))   # the ribbon's face looks outward
        a, b = bm.verts.new(p - side), bm.verts.new(p + side)
        if prev: bm.faces.new((prev[0], prev[1], b, a))
        prev = (a, b)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.015)

def clasp(bm):
    """three pale chain links holding the cloak shut at the throat"""
    for k, x in enumerate((-0.09, 0.0, 0.09)):
        torus(bm, Vector((x, -0.5, 1.24)), 0.045, 0.012, 12, 5, tilt=math.radians(90 if k % 2 == 0 else 0))

def nyx():
    npc = "nyx"; load(npc)
    drop(npc, "mask", "badge", "cloak", "Knife")
    ink_mats()
    recolor(npc, [(15, 45, 0.5, (0.09, 0.08, 0.09)),           # the brown hair -> near black
                  (335, 12, 0.45, (0.3, 0.17, 0.38))])          # the red neckerchief and cuffs -> dusk violet
    part(npc, "hood", "head", hood, "cloak_ink")
    part(npc, "mask", "head", mask, "mask_slate")
    part(npc, "cloak", "chest", cloak_wrap, "cloak_ink")
    part(npc, "scarf", "head", scarf_tail, "scarf_dusk")
    part(npc, "clasp", "chest", clasp, "silver")
    for n in ("hood", "cloak", "scarf", "mask"):      # soft cloth
        o = bpy.data.objects["A_nyx_" + n]
        for p in o.data.polygons: p.use_smooth = True

PEOPLE["nyx"] = nyx
