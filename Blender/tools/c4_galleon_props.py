# Chapter IV's own props (the galleon; backlog 1, the interiors audit, 2026-11-09). Until now the galleon's deck, her hold
# and the halls below were dressed at runtime with Unity primitives (GhostProps, ShipHoldDress, FrightTrap, the stage
# scripts) and the hold borrowed the shared Kenney dungeon kit (chests, keys). These are the galleon's own: drowned,
# weathered oak gone grey-brown, tar-black timber, rusted iron, verdigris brass, grey sailcloth and rope, salt, bone.
# Also the camp tent (the user: "update the tent, everywhere"): one new model for every place CampTent.BuildModel is used
# (Chapter II's camp and its cutscene, the galleon's deck). Its materials are CT_*, not the galleon's.
# Uses the mesh builder of vellmark_interiors.py (P, V, R, export_fbx; authored in Unity coordinates).
# Pieces: origin on the floor at their middle, front toward Unity +z, unless the piece's note says otherwise (some
# replace a part placed by its centre, or hang from their top).
# Run in Blender (headless is fine):
#   g = {}; exec(open(".../vellmark_interiors.py").read(), g); exec(open(".../c4_galleon_props.py").read(), g)
#   g["build_pieces"](); g["export_pieces"](); g["render_sheets"]()
import bpy, math, os, random
from mathutils import Vector, Matrix

OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Resources\Galleon"
OUT_CAMP = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Resources\Camp"
PREVIEWS = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"
COLL = "GL_Pieces"

# ------------------------------------------------------------------ the galleon's palette

def glmat(name, srgb, rough=0.85, metal=0.0, glow=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,)
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    b.inputs["Emission Strength"].default_value = 0.0
    if glow > 0:
        b.inputs["Emission Color"].default_value = lin + (1,); b.inputs["Emission Strength"].default_value = glow
    m.diffuse_color = lin + (1,)
    return m

def glmats():
    c = {
        # wood: drowned oak gone grey-brown, tar-black timber, the deckhouse's sea-green boards
        "Drift": ((0.46, 0.39, 0.32),), "DriftLight": ((0.56, 0.49, 0.4),), "DriftDark": ((0.29, 0.23, 0.18),),
        "Timber": ((0.2, 0.15, 0.11),), "Tar": ((0.07, 0.065, 0.06),), "Charred": ((0.04, 0.042, 0.042),),
        "HouseBoard": ((0.15, 0.2, 0.19),), "HouseBoardDark": ((0.09, 0.12, 0.115),), "HouseTrim": ((0.06, 0.08, 0.08),),
        "Rot": ((0.25, 0.22, 0.16),),
        # metal
        "Iron": ((0.27, 0.25, 0.24), 0.6, 0.55), "IronDark": ((0.11, 0.105, 0.1), 0.65, 0.5), "Rust": ((0.42, 0.23, 0.13), 0.9, 0.2),
        "Brass": ((0.58, 0.46, 0.24), 0.45, 0.75), "Verdigris": ((0.33, 0.5, 0.42), 0.8, 0.2), "Gold": ((0.75, 0.6, 0.28), 0.35, 0.8),
        # cloth, rope, salt, bone, growth
        "Sail": ((0.6, 0.58, 0.5),), "SailDark": ((0.42, 0.4, 0.34),), "Rope": ((0.58, 0.5, 0.36),), "RopeDark": ((0.4, 0.33, 0.22),),
        "Sack": ((0.56, 0.5, 0.4),), "Salt": ((0.92, 0.92, 0.88), 0.95), "Bone": ((0.78, 0.74, 0.62),), "BoneDark": ((0.55, 0.5, 0.4),),
        "Weed": ((0.16, 0.26, 0.16),), "Algae": ((0.24, 0.32, 0.22),), "Barnacle": ((0.62, 0.6, 0.55),),
        "Carpet": ((0.38, 0.13, 0.11),), "CarpetDark": ((0.22, 0.08, 0.07),), "CarpetGold": ((0.62, 0.48, 0.22),),
        "Stone": ((0.42, 0.4, 0.38),), "StoneDark": ((0.28, 0.27, 0.26),),
        "Paper": ((0.82, 0.74, 0.56),), "Ink": ((0.12, 0.1, 0.09),), "Wax": ((0.5, 0.12, 0.1),), "Candle": ((0.9, 0.85, 0.72),),
        "Skin": ((0.42, 0.47, 0.44),), "Shirt": ((0.36, 0.33, 0.28),), "Breeches": ((0.17, 0.17, 0.2),), "Hair": ((0.1, 0.09, 0.08),),
        "Glass": ((0.45, 0.62, 0.56), 0.15), "GlassDark": ((0.03, 0.04, 0.05), 0.1), "Cork": ((0.55, 0.42, 0.26),),
        "Void": ((0.008, 0.008, 0.01), 1.0), "Red": ((0.75, 0.2, 0.15),), "White": ((0.88, 0.86, 0.8),),
        # glow (Unity gives these emission by name)
        "LanternGlow": ((1.0, 0.75, 0.42), 0.3, 0.0, 2.5), "LanternDead": ((0.08, 0.075, 0.065), 0.4),
        "RuneGlow": ((0.35, 0.55, 1.0), 0.3, 0.0, 2.2), "Ember": ((1.0, 0.45, 0.15), 0.6, 0.0, 2.0),
    }
    X = {}
    for k, v in c.items():
        col = v[0]; rough = v[1] if len(v) > 1 else 0.85; metal = v[2] if len(v) > 2 else 0.0; glow = v[3] if len(v) > 3 else 0.0
        X[k] = glmat("GL_" + k, col, rough, metal, glow)
    # the camp tent's own
    for k, col in {"Canvas": (0.78, 0.68, 0.5), "CanvasDark": (0.6, 0.5, 0.36), "Pole": (0.4, 0.27, 0.15), "Peg": (0.5, 0.36, 0.2),
                   "Guy": (0.62, 0.55, 0.4), "Blanket": (0.45, 0.25, 0.2), "BlanketStripe": (0.72, 0.6, 0.38), "Sheet": (0.36, 0.33, 0.27),
                   "Stone": (0.45, 0.42, 0.4), "Log": (0.33, 0.22, 0.12), "Char": (0.08, 0.07, 0.065), "Strap": (0.3, 0.18, 0.1)}.items():
        X["CT" + k] = glmat("CT_" + k, col)
    return X

# ------------------------------------------------------------------ helpers

def MT(c): return Matrix.Translation(Vector(c))

def planks(p, m, c, w, d, t, n, alt=None, along_x=True, gap=0.012, rng=None):
    """n boards side by side making a w x d panel t thick (centre c); every other one in alt; a little unevenness"""
    for i in range(n):
        mm = alt if (alt is not None and i % 2) else m
        dy = rng.uniform(-0.006, 0.006) if rng else 0.0
        if along_x: p.box(mm, c + V(0, dy, -d / 2 + (i + 0.5) * d / n), (w, t, d / n - gap), bev=0.006)
        else: p.box(mm, c + V(-w / 2 + (i + 0.5) * w / n, dy, 0), (w / n - gap, t, d), bev=0.006)

def nails(p, m, pts, r=0.012):
    for q in pts: p.cyl(m, q, r, 0.008, n=6)

def barrel(p, body, hoop, c, h, r_mid, r_end, n=14, hoops=(0.12, 0.88), staves=None):
    """an upright barrel, base at c: four frustums for the bulge, iron hoops, optional dark stave lines"""
    ks = [0.0, 0.22, 0.5, 0.78, 1.0]
    rs = [r_end, r_mid * 0.97, r_mid, r_mid * 0.97, r_end]
    for i in range(4):
        p.cyl(body, c + V(0, ks[i] * h, 0), rs[i], (ks[i + 1] - ks[i]) * h, n=n, r2=rs[i + 1])
    for f in hoops:
        rr = r_end + (r_mid - r_end) * (1 - abs(f - 0.5) * 2) ** 0.6
        p.cyl(hoop, c + V(0, f * h - 0.025, 0), rr + 0.012, 0.05, n=n)
    if staves is not None:
        for k in range(n // 2):
            a = 2 * math.pi * k / (n // 2) + 0.1
            p.box(staves, c + V(math.cos(a) * (r_mid + 0.002), h / 2, math.sin(a) * (r_mid + 0.002)), (0.012, h * 0.72, 0.012), rot=R(-math.degrees(a)))
    p.cyl(body, c + V(0, h - 0.02, 0), r_end - 0.03, 0.015, n=n)   # the head, a touch recessed look

def lantern_body(p, X, c, glass="LanternGlow", s=1.0):
    """a square ship's lantern centred at c: base plate, four posts, glass, a pyramid cap and a ring"""
    gw, gh = 0.2 * s, 0.28 * s
    p.box(X["IronDark"], c + V(0, -gh / 2 - 0.02 * s, 0), (0.26 * s, 0.04 * s, 0.26 * s), bev=0.005)
    p.box(X[glass], c, (gw, gh, gw))
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["Iron"], c + V(sx * gw / 2, 0, sz * gw / 2), (0.025 * s, gh + 0.02 * s, 0.025 * s))
    for sx in (-1, 1): p.box(X["Iron"], c + V(sx * gw / 2 + sx * 0.001, 0, 0), (0.008, gh, gw * 0.9))   # the guard wires
    p.cyl(X["IronDark"], c + V(0, gh / 2, 0), 0.15 * s, 0.1 * s, n=4, r2=0.04 * s, rot=R(45))
    p.torus(X["Iron"], c + V(0, gh / 2 + 0.14 * s, 0), 0.035 * s, 0.008 * s, n=8, k=4, rot=R(0, 90, 0))

def bone(p, m, a, b, r=0.03):
    """a long bone from a to b: shaft and knobbly ends"""
    a, b = Vector(a), Vector(b)
    p.rod(m, a, b, r, 6)
    d = (b - a).normalized(); side = d.cross(Vector((0, 1, 0)))
    if side.length < 0.1: side = Vector((1, 0, 0))
    side.normalize()
    for e in (a, b):
        p.ball(m, e + side * r * 0.9, r * 1.5, sub=1); p.ball(m, e - side * r * 0.9, r * 1.4, sub=1)

def skull(p, X, c, s=1.0, yaw=0.0):
    rot = R(yaw)
    p.ball(X["Bone"], c + rot @ V(0, 0.1 * s, -0.01 * s), (0.1 * s, 0.1 * s, 0.12 * s), sub=2)   # the cranium
    p.ball(X["Bone"], c + rot @ V(0, 0.03 * s, 0.07 * s), (0.07 * s, 0.06 * s, 0.06 * s), sub=1)  # the face
    p.box(X["BoneDark"], c + rot @ V(0, 0.0, 0.08 * s), (0.08 * s, 0.035 * s, 0.05 * s), rot=rot)  # the jaw
    for sx in (-1, 1): p.ball(X["Void"], c + rot @ V(sx * 0.035 * s, 0.07 * s, 0.115 * s), 0.024 * s, sub=1)
    p.ball(X["Void"], c + rot @ V(0, 0.035 * s, 0.125 * s), (0.012 * s, 0.018 * s, 0.01 * s), sub=0)

def rope_line(p, m, pts, r=0.012, n=5):
    for i in range(len(pts) - 1): p.rod(m, pts[i], pts[i + 1], r, n)

def sag(a, b, drop, k=8):
    a, b = Vector(a), Vector(b)
    return [a.lerp(b, i / k) + Vector((0, -drop * math.sin(math.pi * i / k), 0)) for i in range(k + 1)]

def chest_body(p, X, w, h, d, wood, strap):
    """a sea-chest's box (planked, rope beckets at the ends, iron corners), without its lid; base at the floor"""
    p.box(X["Timber"], V(0, h / 2, 0), (w - 0.02, h - 0.02, d - 0.02))
    for i in range(4): p.box(wood if i % 2 == 0 else X["DriftDark"], V(0, 0.02 + (i + 0.5) * (h - 0.04) / 4, d / 2 - 0.005), (w - 0.06, (h - 0.04) / 4 - 0.012, 0.025), bev=0.005)
    for i in range(4): p.box(wood if i % 2 else X["DriftDark"], V(0, 0.02 + (i + 0.5) * (h - 0.04) / 4, -d / 2 + 0.005), (w - 0.06, (h - 0.04) / 4 - 0.012, 0.025), bev=0.005)
    for sx in (-1, 1):
        p.box(wood, V(sx * (w / 2 - 0.005), h / 2, 0), (0.025, h - 0.04, d - 0.06), bev=0.005)
        for sz in (-1, 1): p.box(strap, V(sx * (w / 2 - 0.02), h / 2, sz * (d / 2 - 0.02)), (0.06, h, 0.06), bev=0.008)
        # rope becket on each end
        p.torus(X["Rope"], V(sx * (w / 2 + 0.03), h * 0.62, 0), 0.08, 0.016, n=10, k=4, rot=R(0, 0, 90))
        p.box(X["Iron"], V(sx * (w / 2 + 0.012), h * 0.62 + 0.06, 0), (0.02, 0.05, 0.22))
    p.box(X["Timber"], V(0, 0.015, 0), (w + 0.02, 0.03, d + 0.02))
    for sz in (-1, 1): p.box(strap, V(0, h * 0.5, sz * (d / 2 + 0.008)), (w + 0.01, 0.05, 0.012))

def boxm(p, m, xf, size, bev=0.0):
    """a box placed by a full matrix (position and turn)"""
    p.box(m, xf.to_translation(), size, rot=xf.to_3x3().to_4x4(), bev=bev)

def chest_lid(p, X, w, d, wood, strap, xf):
    """the curved lid (a low barrel-vault across the depth), placed by xf from its hinge at the back edge"""
    n = 6; rv = d * 0.75; a0 = math.asin(0.5 / 0.75)
    for i in range(n):
        a = -a0 + (i + 0.5) * 2 * a0 / n
        seg = 2 * rv * math.sin(a0 / n) + 0.012
        q = xf @ MT(V(0, rv * math.cos(a) - rv * math.cos(a0) + 0.02, d / 2 + rv * math.sin(a))) @ R(0, math.degrees(a))
        boxm(p, wood if i % 2 else X["DriftDark"], q, (w + 0.02, 0.03, seg), bev=0.004)
        for x in (-w / 2 + 0.1, 0.0, w / 2 - 0.1): boxm(p, strap, q @ MT(V(x, 0.018, 0)), (0.05, 0.012, seg + 0.004))
    end = [(-d / 2, 0.02), (d / 2, 0.02)] + [(rv * math.sin(a0 - k * a0 / 4), rv * math.cos(a0 - k * a0 / 4) - rv * math.cos(a0) + 0.02) for k in range(1, 8)]
    for s in (-1, 1):   # the ends of the vault, closed
        p.prism(X["DriftDark"], end, 0.03, xf @ MT(V(s * w / 2, 0, d / 2)) @ R(90))
    boxm(p, X["Brass"], xf @ MT(V(0, 0.0, d + 0.012)), (0.09, 0.12, 0.02))   # the hasp

# ------------------------------------------------------------------ the deck

def roaster(p, X):
    """the mana roaster: a squat riveted iron box on cast feet, a brass lid with glowing runes, a charging stud, a flue"""
    for sx in (-1, 1):
        for sz in (-1, 1): p.cyl(X["IronDark"], V(sx * 0.36, 0, sz * 0.26), 0.06, 0.22, n=8, r2=0.04)
    p.box(X["Iron"], V(0, 0.46, 0), (0.9, 0.5, 0.66), bev=0.03)
    p.box(X["IronDark"], V(0, 0.22, 0), (0.94, 0.05, 0.7), bev=0.01)
    for x in (-0.31, 0.31):
        p.box(X["IronDark"], V(x, 0.46, 0), (0.06, 0.52, 0.68), bev=0.006)
        nails(p, X["Iron"], [V(x, y, 0.345) for y in (0.28, 0.4, 0.52, 0.64)], 0.012)
    p.box(X["Brass"], V(0, 0.75, 0), (0.96, 0.07, 0.72), bev=0.02)
    p.box(X["Verdigris"], V(0, 0.79, 0), (0.78, 0.02, 0.54), bev=0.006)
    p.box(X["RuneGlow"], V(0, 0.805, 0), (0.5, 0.012, 0.05)); p.box(X["RuneGlow"], V(0, 0.805, 0), (0.05, 0.012, 0.42))
    p.torus(X["RuneGlow"], V(0, 0.805, 0), 0.17, 0.012, n=20, k=4)
    for k in range(8):
        a = math.radians(k * 45 + 22.5)
        p.box(X["RuneGlow"], V(math.cos(a) * 0.24, 0.805, math.sin(a) * 0.2), (0.04, 0.012, 0.012), rot=R(-k * 45 - 22.5))
    # the door, its brass frame and latch
    p.box(X["Tar"], V(0, 0.46, 0.334), (0.58, 0.3, 0.02))
    for y in (0.3, 0.62): p.box(X["Brass"], V(0, y, 0.343), (0.64, 0.03, 0.02))
    for x in (-0.3, 0.3): p.box(X["Brass"], V(x, 0.46, 0.343), (0.03, 0.34, 0.02))
    p.rod(X["Brass"], V(0.18, 0.46, 0.35), V(0.18, 0.46, 0.41), 0.012, 6); p.ball(X["Brass"], V(0.18, 0.46, 0.415), 0.022, sub=1)
    for x in (-0.12, 0.0, 0.12): p.box(X["Tar"], V(x, 0.38, 0.346), (0.07, 0.012, 0.01))   # vents
    # the charging stud and the flue
    p.cyl(X["Brass"], V(0.36, 0.785, 0), 0.05, 0.1, n=10); p.ball(X["RuneGlow"], V(0.36, 0.9, 0), 0.035, sub=1)
    p.cyl(X["IronDark"], V(-0.3, 0.78, -0.2), 0.05, 0.36, n=10); p.cyl(X["IronDark"], V(-0.3, 1.14, -0.2), 0.08, 0.05, n=10, r2=0.06)

def water_filter(p, X):
    """the water filter: a barrel on a timber stand, cloth tied over its head, a brass tap, a bucket and a tin cup"""
    rng = random.Random(4)
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["DriftDark"], V(sx * 0.38, 0.25, sz * 0.38), (0.08, 0.5, 0.08), bev=0.008)
    for sz in (-1, 1): p.box(X["Timber"], V(0, 0.16, sz * 0.38), (0.72, 0.06, 0.04))
    for sx in (-1, 1): p.box(X["Timber"], V(sx * 0.38, 0.16, 0), (0.04, 0.06, 0.72))
    planks(p, X["Drift"], V(0, 0.5, 0), 0.9, 0.9, 0.05, 5, alt=X["DriftLight"], rng=rng)
    barrel(p, X["Drift"], X["IronDark"], V(0, 0.53, 0), 0.9, 0.36, 0.32, staves=X["DriftDark"])
    # the cloth over the head, sagging, tied round with rope
    p.cyl(X["Sail"], V(0, 1.42, 0), 0.34, 0.025, n=16)
    p.cyl(X["SailDark"], V(0, 1.4, 0), 0.25, 0.03, n=14, r2=0.2)
    for k in range(10):
        a = 2 * math.pi * k / 10
        p.box(X["Sail"], V(math.cos(a) * 0.335, 1.36, math.sin(a) * 0.335), (0.12, 0.12, 0.015), rot=R(-math.degrees(a) - 90, rng.uniform(-6, 6)))
    p.torus(X["Rope"], V(0, 1.34, 0), 0.34, 0.014, n=18, k=4)
    # the tap
    p.rod(X["Brass"], V(0, 0.72, 0.33), V(0, 0.72, 0.46), 0.022, 8)
    p.rod(X["Brass"], V(0, 0.72, 0.46), V(0, 0.64, 0.47), 0.018, 8)
    p.box(X["Brass"], V(0, 0.77, 0.42), (0.02, 0.07, 0.03))
    # the bucket beside it, and a tin cup on the stand
    p.cyl(X["Drift"], V(0.62, 0, 0.2), 0.13, 0.25, n=12, r2=0.15)
    for y in (0.04, 0.19): p.cyl(X["IronDark"], V(0.62, y, 0.2), 0.142 + y * 0.08, 0.025, n=12)
    p.torus(X["IronDark"], V(0.62, 0.25, 0.2), 0.14, 0.008, n=12, k=4, rot=R(0, 0, 80))
    p.cyl(X["Iron"], V(-0.2, 0.525, 0.3), 0.045, 0.09, n=10, r2=0.05)
    p.torus(X["Iron"], V(-0.26, 0.57, 0.3), 0.025, 0.006, n=8, k=4, rot=R(0, 90, 0))

def rope_bucket(p, X):
    """the crewmate's rig at the rail: a post, a spar lashed out over the side with a brace, a block, rope, a bucket.
    Front (+z) is outboard; the bucket hangs below deck level, out over the water."""
    p.box(X["IronDark"], V(0, 0.02, -0.1), (0.3, 0.04, 0.3), bev=0.008)
    nails(p, X["Iron"], [V(sx * 0.11, 0.045, -0.1 + sz * 0.11) for sx in (-1, 1) for sz in (-1, 1)], 0.015)
    p.box(X["Drift"], V(0, 0.77, -0.1), (0.12, 1.5, 0.12), bev=0.012)
    p.box(X["Drift"], V(0, 1.5, 0.45), (0.1, 0.1, 1.25), bev=0.01)
    p.box(X["DriftDark"], V(0, 1.18, 0.18), (0.06, 0.06, 0.78), rot=R(0, -38), bev=0.006)
    for z in (-0.1, 0.36):   # lashings
        for k in range(3): p.torus(X["Rope"], V(0, 1.5, z + (k - 1) * 0.035), 0.075, 0.012, n=10, k=4, rot=R(0, 90, 0))
    # the block at the spar's end
    p.box(X["IronDark"], V(0, 1.43, 1.0), (0.05, 0.16, 0.05))
    p.cyl(X["Timber"], V(-0.03, 1.38, 1.0), 0.07, 0.06, n=12, rot=R(0, 0, 90))
    p.box(X["Iron"], V(0, 1.38, 1.0), (0.09, 0.17, 0.04))
    # the rope: down to the bucket, and back along to the coil on the post
    p.rod(X["Rope"], V(0, 1.31, 1.07), V(0, 0.14, 1.0), 0.012, 6)
    rope_line(p, X["Rope"], sag(V(0, 1.31, 0.93), V(0, 0.92, -0.03), 0.12, 6), 0.011)
    for k in range(4): p.torus(X["Rope"], V(0, 0.85 + k * 0.025, -0.1), 0.13 - k * 0.006, 0.014, n=12, k=4)
    # the bucket
    p.cyl(X["Drift"], V(0, -0.21, 1.0), 0.13, 0.28, n=12, r2=0.15)
    for y in (-0.17, 0.0): p.cyl(X["IronDark"], V(0, y, 1.0), 0.145 + (y + 0.2) * 0.07, 0.025, n=12)
    p.torus(X["IronDark"], V(0, 0.07, 1.0), 0.15, 0.008, n=12, k=4, rot=R(0, 0, 90))

DH_W, DH_D, DH_H, DH_T, DH_DOOR, DH_DOORH = 4.2, 6.0, 2.8, 0.16, 1.6, 2.35

def _clapboard(p, X, rng, centre, length, height, along_x, out):
    """a wall of overlapping horizontal boards (centre on the floor), its outside toward `out` (+1 or -1 on the other axis)"""
    n = int(round(height / 0.25)); bh = height / n
    for i in range(n):
        m = X["HouseBoard"] if (i + rng.randint(0, 1)) % 3 else X["HouseBoardDark"]
        y = (i + 0.5) * bh; tilt = 3.0
        if along_x: p.box(m, centre + V(0, y, out * 0.012 * ((i % 2) - 0.5)), (length, bh + 0.01, DH_T), rot=R(0, out * tilt), bev=0.006)
        else: p.box(m, centre + V(out * 0.012 * ((i % 2) - 0.5), y, 0), (DH_T, bh + 0.01, length), rot=R(0, 0, -out * tilt), bev=0.006)

def deckhouse_wall(name):
    def f(p, X):
        rng = random.Random(hash(name) % 1000)
        w, d, h, t = DH_W, DH_D, DH_H, DH_T
        if name == "Aft" or name == "Fore":
            s = -1 if name == "Aft" else 1
            _clapboard(p, X, rng, V(0, 0, s * d / 2), w + t, h, True, s)
            for x in (-w / 2, w / 2): p.box(X["HouseTrim"], V(x, h / 2, s * d / 2), (0.22, h + 0.02, 0.22), bev=0.01)
            p.box(X["HouseTrim"], V(0, h - 0.06, s * (d / 2 + 0.03)), (w + 0.2, 0.12, 0.08))
            # a round port in the middle
            p.torus(X["Verdigris"], V(0, 1.7, s * (d / 2 + 0.09)), 0.22, 0.04, n=16, k=6, rot=R(0, 90, 0))
            p.cyl(X["GlassDark"], V(0, 1.7, s * (d / 2 + 0.02)), 0.2, 0.06, n=16, rot=R(0, 90, 0))
        elif name == "Outboard":
            _clapboard(p, X, rng, V(w / 2, 0, 0), d + t, h, False, 1)
            p.box(X["HouseTrim"], V(w / 2 + 0.03, h - 0.06, 0), (0.08, 0.12, d + 0.2))
            # a shuttered window
            p.box(X["HouseTrim"], V(w / 2 + 0.06, 1.55, 0.6), (0.06, 0.9, 1.1), bev=0.01)
            for k in range(6): p.box(X["HouseBoardDark"], V(w / 2 + 0.1, 1.2 + k * 0.13, 0.6), (0.03, 0.1, 0.95), rot=R(0, 0, -30))
            for z in (0.1, 1.1): p.box(X["Rust"], V(w / 2 + 0.11, 1.55, z), (0.02, 0.06, 0.18))
        else:   # the inboard wall: the doorway in it, framed, the lintel over it
            side = (d - DH_DOOR) / 2
            for s in (-1, 1):
                _clapboard(p, X, rng, V(-w / 2, 0, s * (DH_DOOR / 2 + side / 2)), side, h, False, -1)
                p.box(X["HouseTrim"], V(-w / 2, DH_DOORH / 2, s * (DH_DOOR / 2 + 0.05)), (0.24, DH_DOORH, 0.1), bev=0.008)
            n = 2
            for i in range(n): p.box(X["HouseBoard"], V(-w / 2, DH_DOORH + (i + 0.5) * (h - DH_DOORH) / n, 0), (t, (h - DH_DOORH) / n, DH_DOOR + 0.02), bev=0.006)
            p.box(X["HouseTrim"], V(-w / 2 - 0.02, DH_DOORH + 0.06, 0), (0.24, 0.12, DH_DOOR + 0.3), bev=0.008)
            p.box(X["Timber"], V(-w / 2, 0.03, 0), (0.26, 0.06, DH_DOOR), bev=0.01)   # the sill, worn
            # a broken hinge and a strip of the old door still hanging
            p.box(X["Rust"], V(-w / 2 - 0.1, 1.9, -DH_DOOR / 2 + 0.06), (0.03, 0.06, 0.2))
            p.box(X["HouseBoardDark"], V(-w / 2 - 0.16, 1.55, -DH_DOOR / 2 + 0.1), (0.04, 0.9, 0.16), rot=R(0, 0, 8))
            p.box(X["HouseTrim"], V(-w / 2 - 0.03, h - 0.06, 0), (0.08, 0.12, d + 0.2))
    return f

def deckhouse_roof(p, X):
    """the roof: planks over a slight camber, a trim round its edge, a stub of a stovepipe, a coil of rope left up there"""
    w, d, h = DH_W, DH_D, DH_H
    rng = random.Random(9)
    n = 12
    for i in range(n):
        x = -w / 2 - 0.25 + (i + 0.5) * (w + 0.5) / n
        y = h + 0.08 + 0.06 * (1 - (2 * x / (w + 0.5)) ** 2)
        p.box(X["HouseBoard"] if i % 3 else X["HouseBoardDark"], V(x, y + rng.uniform(-0.004, 0.004), 0), ((w + 0.5) / n - 0.012, 0.1, d + 0.5), rot=R(0, 0, -math.degrees(math.atan(-0.24 * x / (w + 0.5) ** 2 * 2))), bev=0.008)
    for s in (-1, 1):
        p.box(X["HouseTrim"], V(0, h + 0.1, s * (d / 2 + 0.27)), (w + 0.58, 0.14, 0.06))
        p.box(X["HouseTrim"], V(s * (w / 2 + 0.27), h + 0.1, 0), (0.06, 0.14, d + 0.58))
    p.cyl(X["IronDark"], V(1.0, h + 0.12, -1.6), 0.09, 0.45, n=10); p.cyl(X["Rust"], V(1.0, h + 0.57, -1.6), 0.12, 0.05, n=10, r2=0.09)
    for k in range(3): p.torus(X["Rope"], V(-1.1, h + 0.2 + k * 0.03, 1.8), 0.22 - k * 0.02, 0.018, n=14, k=4)

def sea_chest(p, X):
    """a sailor's sea-chest: planked, rope beckets, iron straps and corners, a curved lid with a brass hasp (closed)"""
    w, h, d = 1.0, 0.56, 0.64
    chest_body(p, X, w, h, d, X["Drift"], X["IronDark"])
    chest_lid(p, X, w, d, X["Drift"], X["IronDark"], MT(V(0, h, -d / 2)))
    p.box(X["Brass"], V(0, h - 0.05, d / 2 + 0.012), (0.1, 0.1, 0.02))

def sea_chest_open(p, X):
    """the same chest standing open, the lid thrown back, rags inside"""
    w, h, d = 1.0, 0.56, 0.64
    chest_body(p, X, w, h, d, X["Drift"], X["IronDark"])
    p.box(X["Void"], V(0, h - 0.04, 0), (w - 0.08, 0.02, d - 0.08))
    for k in range(3): p.ball(X["SailDark"], V(-0.25 + k * 0.25, h - 0.05, (k - 1) * 0.08), (0.17, 0.05, 0.13), sub=1)
    chest_lid(p, X, w, d, X["Drift"], X["IronDark"], MT(V(0, h, -d / 2)) @ R(0, -105))

def stairs_coaming(p, X):
    """the coaming round the black stairs on the poop: charred timber on three sides (open aft, where the steps begin),
    iron straps at the corners. Origin = the middle of the hole (hw 0.75, len 2.1)."""
    hw, ln = 0.75, 2.1
    for s in (-1, 1):
        p.box(X["Charred"], V(s * (hw + 0.06), 0.16, 0), (0.12, 0.32, ln + 0.12), bev=0.015)
        p.box(X["Tar"], V(s * (hw + 0.06), 0.33, 0), (0.15, 0.03, ln + 0.16), bev=0.006)
    p.box(X["Charred"], V(0, 0.16, ln / 2 + 0.06), (hw * 2 + 0.24, 0.32, 0.12), bev=0.015)
    p.box(X["Tar"], V(0, 0.33, ln / 2 + 0.06), (hw * 2 + 0.28, 0.03, 0.15), bev=0.006)
    for sx in (-1, 1):
        p.box(X["Rust"], V(sx * (hw + 0.06), 0.16, ln / 2 + 0.06), (0.16, 0.06, 0.16))
        p.box(X["Rust"], V(sx * (hw + 0.06), 0.16, -ln / 2 - 0.0), (0.16, 0.06, 0.06))
    nails(p, X["Iron"], [V(s * (hw + 0.06), 0.35, z) for s in (-1, 1) for z in (-0.8, -0.2, 0.4, 0.95)], 0.014)

def loose_planks(p, X):
    """three deck boards pried up at one end, nails standing out of them, a chalk cross on the middle one"""
    rng = random.Random(3)
    for k in range(3):
        rot = R((k - 1) * 4, 6 if k == 1 else 0)
        c = V((k - 1) * 0.34, 0.06 + (0.05 if k == 1 else 0), 0)
        p.box(X["Drift"] if k != 1 else X["DriftLight"], c, (0.3, 0.05, 1.6), rot=rot, bev=0.008)
        for z in (-0.7, 0.7):
            for x in (-0.08, 0.08):
                q = c + rot @ V(x, 0.025, z)
                p.rod(X["Rust"], q, q + V(rng.uniform(-0.01, 0.01), 0.05, rng.uniform(-0.01, 0.01)), 0.006, 4)
    for s in (-1, 1): p.box(X["White"], V(0, 0.14, 0.5), (0.5, 0.006, 0.05), rot=R(s * 40))

def davit(p, X):
    """a bent iron davit arm (foot at the origin, reaching out toward +z), a block at its head and the falls hanging"""
    pts = [V(0, 0, 0), V(0, 0.9, 0.0), V(0, 1.6, 0.08), V(0, 2.1, 0.35), V(0, 2.35, 0.75), V(0, 2.35, 1.15)]
    for i in range(len(pts) - 1): p.rod(X["IronDark"], pts[i], pts[i + 1], 0.06 - i * 0.004, 8)
    for i in range(1, len(pts) - 1): p.ball(X["IronDark"], pts[i], 0.058 - i * 0.004, sub=1)
    p.cyl(X["Rust"], V(0, 0, 0), 0.12, 0.06, n=10)
    p.torus(X["Iron"], V(0, 0.45, 0), 0.075, 0.015, n=10, k=4)
    p.box(X["Iron"], V(0, 2.25, 1.15), (0.04, 0.16, 0.04))
    p.cyl(X["Timber"], V(-0.03, 2.13, 1.15), 0.07, 0.06, n=12, rot=R(0, 0, 90))
    for x in (-0.03, 0.03): p.rod(X["Rope"], V(x, 2.07, 1.15 + x), V(x, 1.35, 1.15 + x), 0.011, 5)

def rail_rod(p, X):
    """the crewmate's rod propped at the rail: a cane with a cork grip and guides, a wooden reel, the line out over the side"""
    a, b = V(0, 0.32, -0.32), V(0, 1.68, 1.42)
    d = (b - a)
    p.rod(X["Cork"], a, a + d * 0.18, 0.024, 8)
    p.rod(X["Drift"], a + d * 0.18, a + d * 0.6, 0.017, 8)
    p.rod(X["DriftLight"], a + d * 0.6, b, 0.01, 6)
    for f in (0.35, 0.55, 0.72, 0.86, 0.98): p.torus(X["Brass"], a + d * f + V(0, -0.018, 0), 0.012, 0.003, n=6, k=3)
    p.cyl(X["Timber"], V(0.03, 0.45, 0.2), 0.06, 0.04, n=12, rot=R(0, 0, 90))
    p.cyl(X["Rope"], V(0.035, 0.45, 0.2), 0.05, 0.03, n=12, rot=R(0, 0, 90))
    p.rod(X["Iron"], V(0.075, 0.45, 0.2), V(0.075, 0.5, 0.24), 0.006, 4); p.ball(X["Timber"], V(0.08, 0.5, 0.24), 0.012, sub=0)
    rope_line(p, X["White"], [b, b + V(0, -0.5, 0.25), b + V(0, -1.4, 0.45), b + V(0, -2.6, 0.55)], 0.003, 3)

def bobber(p, X):
    """a float: red top, white belly, a quill through it (origin at its middle)"""
    p.ball(X["Red"], V(0, 0.02, 0), (0.08, 0.06, 0.08), sub=2)
    p.ball(X["White"], V(0, -0.025, 0), (0.075, 0.055, 0.075), sub=2)
    p.rod(X["DriftLight"], V(0, -0.11, 0), V(0, 0.16, 0), 0.008, 5)

def holy_bomb(p, X):
    """a holy bomb: a green bottle of lamp oil packed with salt, rag wick knotted at the neck, twine wrapped round"""
    p.cyl(X["Glass"], V(0, 0, 0), 0.1, 0.24, n=14, r2=0.1)
    p.cyl(X["Glass"], V(0, 0.24, 0), 0.1, 0.06, n=14, r2=0.05)
    p.cyl(X["Glass"], V(0, 0.3, 0), 0.045, 0.09, n=12)
    p.cyl(X["Cork"], V(0, 0.38, 0), 0.04, 0.05, n=10)
    p.box(X["Sail"], V(0.03, 0.47, 0), (0.05, 0.14, 0.03), rot=R(0, 0, -25))
    p.torus(X["Sail"], V(0, 0.36, 0), 0.05, 0.012, n=10, k=4)
    for y in (0.07, 0.16): p.torus(X["RopeDark"], V(0, y, 0), 0.103, 0.006, n=14, k=3)
    rng = random.Random(7)
    for k in range(9):
        a = rng.uniform(0, 6.28); y = rng.uniform(0.02, 0.2)
        p.ball(X["Salt"], V(math.cos(a) * 0.1, y, math.sin(a) * 0.1), rng.uniform(0.012, 0.022), sub=0)
    p.cyl(X["Salt"], V(0, 0.115, 0), 0.07, 0.02, n=10)   # the salt showing through the glass

# ------------------------------------------------------------------ the camp tent (everywhere)

def camp_tent(p, X):
    """an A-frame canvas tent (1.5 wide, 1.45 high, 2.4 long, its open end toward +z): a ridge pole on two uprights,
    the canvas sagging a little between them, the back closed, the front flaps tied back, guy ropes to pegs, a ground
    sheet and a rolled blanket inside"""
    L, ridge, half = 2.4, 1.42, 0.78
    k = 6
    for s in (-1, 1):
        for i in range(k):
            z0 = -L / 2 + i * L / k; z1 = z0 + L / k
            sg = lambda z: 0.05 * math.sin(math.pi * (z + L / 2) / L)
            # one panel quad from ridge to ground, from z0 to z1, sagging inward in the middle
            vs = [V(s * 0.02, ridge - sg(z0) * 0.5, z0), V(s * (half - sg(z0) * 0.3), 0.02, z0), V(s * (half - sg(z1) * 0.3), 0.02, z1), V(s * 0.02, ridge - sg(z1) * 0.5, z1)]
            mid0 = vs[0].lerp(vs[1], 0.5) + V(-s * sg(z0) * 0.6, -sg(z0) * 0.4, 0); mid1 = vs[3].lerp(vs[2], 0.5) + V(-s * sg(z1) * 0.6, -sg(z1) * 0.4, 0)
            th = V(s * 0.012, 0.008, 0)
            m = X["CTCanvas"]
            for a, b, c_, d_ in ((vs[0], mid0, mid1, vs[3]), (mid0, vs[1], vs[2], mid1)):
                p.add(m, [a, b, c_, d_, a + th, b + th, c_ + th, d_ + th], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])
        # seams down the panels, and the hem along the ground
        for z in (-L / 2 + L / 3, -L / 2 + 2 * L / 3): p.rod(X["CTCanvasDark"], V(s * 0.03, ridge - 0.02, z), V(s * (half + 0.01), 0.03, z), 0.008, 4)
        p.box(X["CTCanvasDark"], V(s * (half - 0.01), 0.04, 0), (0.03, 0.06, L + 0.02))
        for z in (-1.0, 0.0, 1.0):
            p.rod(X["CTGuy"], V(s * half, 0.05, z), V(s * (half + 0.22), 0.0, z), 0.007, 4)
            p.rod(X["CTPeg"], V(s * (half + 0.22), -0.08, z), V(s * (half + 0.24), 0.08, z), 0.018, 5)
    # the back: a closed triangle
    p.prism(X["CTCanvasDark"], [(-half, 0.02), (half, 0.02), (0, ridge - 0.02)], 0.02, MT(V(0, 0, -L / 2 + 0.01)))
    # ridge pole and two uprights, the pole's ends standing out
    p.rod(X["CTPole"], V(0, ridge + 0.02, -L / 2 - 0.15), V(0, ridge + 0.02, L / 2 + 0.15), 0.03, 8)
    for z in (-L / 2 + 0.02, L / 2 - 0.02):
        p.rod(X["CTPole"], V(0, 0, z), V(0, ridge + 0.05, z), 0.028, 8)
        p.cyl(X["CTPeg"], V(0, ridge + 0.05, z), 0.035, 0.04, n=8)
    # guy ropes from the pole ends to pegs fore and aft
    for s in (-1, 1):
        a = V(0, ridge + 0.02, s * (L / 2 + 0.12)); b = V(0, 0.0, s * (L / 2 + 0.85))
        p.rod(X["CTGuy"], a, b, 0.008, 4); p.rod(X["CTPeg"], b + V(0, -0.08, 0), b + V(0, 0.1, s * 0.03), 0.02, 5)
    # the front flaps, rolled up along the doorway's edges and tied
    for s in (-1, 1):
        lo, hi = V(s * (half - 0.08), 0.08, L / 2 + 0.05), V(s * 0.22, 1.0, L / 2 + 0.05)
        p.rod(X["CTCanvasDark"], lo, hi, 0.042, 8)
        for f in (0.3, 0.75):
            q = lo.lerp(hi, f); dvec = (hi - lo).normalized()
            p.rod(X["CTStrap"], q - dvec * 0.02, q + dvec * 0.02, 0.05, 8)
    # inside: a ground sheet, a rolled blanket and a pillow sack
    p.box(X["CTSheet"], V(0, 0.012, 0), (1.3, 0.02, 2.25))
    p.box(X["CTBlanket"], V(0.1, 0.05, 0.1), (0.75, 0.06, 1.6), bev=0.02)
    p.cyl(X["CTBlanket"], V(0.31, 0.12, -0.62), 0.11, 0.62, n=10, rot=R(0, 0, 90))
    for x in (0.22, -0.14): p.cyl(X["CTBlanketStripe"], V(x, 0.12, -0.62), 0.115, 0.06, n=10, rot=R(0, 0, 90))
    p.ball(X["CTSheet"], V(0.15, 0.09, -0.85), (0.24, 0.08, 0.15), sub=1)

def camp_fire_ring(p, X):
    """the camp's fire: a ring of stones, three logs leaning together, charcoal and ash (the glowing embers are the
    game's own; origin at the middle of the ring)"""
    rng = random.Random(11)
    for i in range(9):
        a = i / 9 * 2 * math.pi + rng.uniform(-0.1, 0.1)
        p.ball(X["CTStone"], V(math.sin(a) * 0.47, 0.06, math.cos(a) * 0.47), (rng.uniform(0.1, 0.14), rng.uniform(0.07, 0.1), rng.uniform(0.09, 0.12)), sub=1, rot=R(rng.uniform(0, 360)))
    p.cyl(X["CTChar"], V(0, 0, 0), 0.38, 0.03, n=14)
    for k in range(3):
        a = math.radians(k * 120 + 15)
        p.rod(X["CTLog"], V(math.sin(a) * 0.36, 0.05, math.cos(a) * 0.36), V(math.sin(a) * 0.04, 0.3, math.cos(a) * 0.04), 0.045, 7)
        p.ball(X["CTChar"], V(math.sin(a) * 0.08, 0.26, math.cos(a) * 0.08), 0.045, sub=0)
    for k in range(5):
        a = rng.uniform(0, 6.28); r = rng.uniform(0.05, 0.25)
        p.ball(X["CTChar"], V(math.cos(a) * r, 0.04, math.sin(a) * r), rng.uniform(0.03, 0.05), sub=0)

# ------------------------------------------------------------------ the hold (generated decks)

def hold_ladder(p, X):
    """a ship's ladder up to the hatch above, leaning back (toward -z) as the old one did: two rails, seven treads"""
    def zat(y): return 0.12 - 0.325 * y
    for s in (-1, 1):
        p.box(X["DriftDark"], V(s * 0.45, 1.62, zat(1.62)), (0.1, 3.42, 0.12), rot=R(0, -18), bev=0.012)
        p.rod(X["Rope"], V(s * 0.62, 0.9, zat(0.9) + 0.05), V(s * 0.62, 3.2, zat(3.2) + 0.05), 0.02, 6)   # man-ropes
        for y in (0.9, 3.2): p.rod(X["Iron"], V(s * 0.5, y, zat(y)), V(s * 0.62, y, zat(y) + 0.05), 0.012, 4)
    for i in range(7):
        y = 0.25 + i * 0.45
        p.box(X["Drift"] if i % 2 else X["DriftLight"], V(0, y, zat(y) + 0.02), (0.9, 0.06, 0.16), bev=0.008)
        nails(p, X["Iron"], [V(s * 0.43, y + 0.03, zat(y) + 0.02) for s in (-1, 1)], 0.012)

def _coaming(p, X):
    for o, sz in ((V(0, 0, 1.05), (2.3, 0.25, 0.22)), (V(0, 0, -1.05), (2.3, 0.25, 0.22)), (V(1.05, 0, 0), (0.22, 0.25, 2.3)), (V(-1.05, 0, 0), (0.22, 0.25, 2.3))):
        p.box(X["Timber"], o + V(0, 0.125, 0), sz, bev=0.02)
        p.box(X["DriftDark"], o + V(0, 0.26, 0), (sz[0] + 0.02, 0.03, sz[2] + 0.02), bev=0.006)
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["Rust"], V(sx * 1.05, 0.13, sz * 1.05), (0.26, 0.08, 0.26))
    p.box(X["Void"], V(0, 0.02, 0), (1.9, 0.02, 1.9))

def hold_hatch(p, X):
    """the hatch down: a dark square in a heavy timber coaming, the top of a ladder showing, its cover propped aside"""
    _coaming(p, X)
    for s in (-1, 1): p.box(X["DriftDark"], V(s * 0.45, -0.1, -0.7), (0.1, 0.6, 0.12), rot=R(0, -18))
    p.box(X["Drift"], V(0, 0.05, -0.68), (0.9, 0.06, 0.16))
    # the grating cover leaning on the coaming
    q = MT(V(1.6, 0.0, 0)) @ R(0, 0, 70)
    for i in range(5):
        p.box(X["DriftDark"], (q @ MT(V(-0.75 + i * 0.37, 0.04, 0))).to_translation(), (0.06, 0.08, 1.9), rot=q.to_3x3().to_4x4())
        p.box(X["DriftDark"], (q @ MT(V(0, 0.04, -0.85 + i * 0.42))).to_translation(), (1.6, 0.06, 0.06), rot=q.to_3x3().to_4x4())

def hold_hatch_nailed(p, X):
    """the last deck's hatch, nailed shut with planks across it"""
    _coaming(p, X)
    rng = random.Random(5)
    for i in range(4):
        rot = R((i - 1.5) * 4); c = V(-0.66 + i * 0.44, 0.28, 0)
        p.box(X["Drift"] if i % 2 else X["DriftDark"], c, (0.38, 0.05, 2.25), rot=rot, bev=0.008)
        for z in (-0.95, 0.95):
            for x in (-0.1, 0.1): p.cyl(X["Rust"], c + rot @ V(x, 0.025, z), 0.016, 0.012, n=6)

def salt_lantern(p, X):
    """the lantern in a salt circle: an iron-shod post on a cross foot, a ship's lantern burning on its hook"""
    for a in (0, 90):
        p.box(X["DriftDark"], V(0, 0.05, 0), (0.6, 0.1, 0.1), rot=R(a), bev=0.01)
    p.box(X["Drift"], V(0, 0.42, 0), (0.08, 0.76, 0.08), bev=0.008)
    p.rod(X["Iron"], V(0, 0.78, 0), V(0, 0.82, 0), 0.03, 6)
    lantern_body(p, X, V(0, 0.98, 0), "LanternGlow", 1.1)

def salt_ring(p, X):
    """a ring of poured salt (r 1.5): low heaps and trickles, unbroken all round"""
    rng = random.Random(13)
    n = 44
    for i in range(n):
        a = i / n * 2 * math.pi
        r = 1.5 + rng.uniform(-0.04, 0.04)
        p.ball(X["Salt"], V(math.cos(a) * r, 0.0, math.sin(a) * r), (rng.uniform(0.09, 0.14), rng.uniform(0.02, 0.035), rng.uniform(0.07, 0.1)), sub=1, rot=R(-math.degrees(a)))
    for i in range(12):
        a = rng.uniform(0, 6.28); r = 1.5 + rng.uniform(-0.18, 0.18)
        p.ball(X["Salt"], V(math.cos(a) * r, 0.0, math.sin(a) * r), (0.03, 0.012, 0.03), sub=0)

def hull_rib(p, X):
    """a frame of the hull (unit height: scaled to the deck's height), one curved timber leaning in a little toward
    the top (+z = inboard; origin at its foot, in the middle of its thickness), treenails along its face"""
    ys = [i / 8 for i in range(9)]
    back = [(-0.14 + 0.1 * y * y, y) for y in ys]
    front = [(z + 0.28, y) for z, y in back][::-1]
    p.prism(X["Timber"], back + front, 0.32, R(90))
    for i in range(8):
        y = (i + 0.5) / 8; p.box(X["DriftDark"], V(0, y, -0.14 + 0.1 * y * y + 0.281), (0.04, 0.02, 0.01))

def hull_knee(p, X):
    """a hanging knee where the rib meets the deck: an L of grown timber with a curved throat (origin at the rib's
    inboard face, on the floor; +z inboard)"""
    pts = [(0.0, 0.0), (0.75, 0.0), (0.75, 0.16), (0.36, 0.2), (0.22, 0.3), (0.16, 0.48), (0.14, 0.9), (0.0, 0.9)]
    p.prism(X["Timber"], [(z, y) for z, y in pts], 0.28, R(90))
    for z, y in ((0.55, 0.08), (0.07, 0.6), (0.07, 0.3)): p.cyl(X["Rust"], V(0.141, y, z), 0.022, 0.012, n=6, rot=R(0, 0, 90))

def beam_stub(p, X):
    """the end of a deck beam where it sits on the rib (origin at its middle; +z inboard), an iron strap round it"""
    p.box(X["Timber"], V(0, 0, 0), (0.3, 0.3, 1.2), bev=0.02)
    p.prism(X["Timber"], [(-0.15, -0.15), (0.15, -0.15), (0.15, 0.15), (-0.15, 0.15)], 0.02, MT(V(0, 0, 0.61)))
    p.box(X["Rust"], V(0, 0, -0.35), (0.32, 0.32, 0.06))
    p.box(X["DriftDark"], V(0, -0.2, -0.45), (0.22, 0.1, 0.3), bev=0.01)   # the chock under it

def wall_lantern(glass):
    def f(p, X):
        """a ship's lantern on an iron bracket from the bulkhead (origin = the lantern's middle; the wall at -z)"""
        lantern_body(p, X, V(0, 0, 0), glass, 1.0)
        p.rod(X["IronDark"], V(0, 0.32, -0.3), V(0, 0.32, 0.0), 0.014, 6)
        p.rod(X["IronDark"], V(0, 0.32, -0.3), V(0, 0.15, -0.3), 0.012, 6)
        p.box(X["IronDark"], V(0, 0.24, -0.31), (0.08, 0.22, 0.02))
        p.rod(X["Iron"], V(0, 0.32, 0.0), V(0, 0.22, 0.0), 0.008, 4)
        if glass == "LanternDead":
            p.ball(X["Tar"], V(0, 0.08, 0.1), (0.06, 0.02, 0.005), sub=0)   # soot on the glass
    return f

def cannon(p, X):
    """a gun on its truck carriage, run out to a closed port (+z = the hull; origin on the floor at the carriage)"""
    # the carriage: two stepped cheeks, a bed, axles and four trucks
    for s in (-1, 1):
        p.prism(X["Drift"], [(-0.5, 0.1), (0.62, 0.1), (0.62, 0.42), (0.3, 0.42), (0.3, 0.52), (-0.05, 0.52), (-0.05, 0.36), (-0.5, 0.36)], 0.1, MT(V(s * 0.3, 0, 0)) @ R(-90))
        nails(p, X["Iron"], [V(s * 0.355, 0.25, z) for z in (-0.3, 0.1, 0.45)], 0.014)
    p.box(X["DriftDark"], V(0, 0.16, 0.05), (0.52, 0.08, 1.05))
    for z in (-0.38, 0.48):
        p.rod(X["IronDark"], V(-0.42, 0.16, z), V(0.42, 0.16, z), 0.03, 6)
        for s in (-1, 1): p.cyl(X["Timber"], V(s * 0.4 - 0.02, 0.16, z), 0.16, 0.07, n=12, rot=R(0, 0, 90))
    # the barrel
    a, b = V(0, 0.6, -0.45), V(0, 0.66, 1.15)
    p.rod(X["IronDark"], a, a + (b - a) * 0.35, 0.19, 12)
    p.rod(X["IronDark"], a + (b - a) * 0.35, b, 0.15, 12)
    for f in (0.0, 0.34, 0.6, 0.97): p.rod(X["Iron"], a + (b - a) * (f - 0.02), a + (b - a) * (f + 0.02), 0.205 - f * 0.04, 12)
    p.ball(X["IronDark"], a + V(0, 0, -0.1), 0.08, sub=1)
    for s in (-1, 1): p.rod(X["IronDark"], V(s * 0.19, 0.6, 0.12), V(s * 0.3, 0.6, 0.12), 0.04, 6)   # trunnions
    # the breeching rope to the hull
    for s in (-1, 1): rope_line(p, X["Rope"], sag(V(s * 0.32, 0.4, 0.3), V(s * 0.55, 0.55, 0.85), 0.08, 5), 0.02)
    # the gun port, shut, in the hull
    p.box(X["Timber"], V(0, 0.75, 0.6), (0.9, 0.8, 0.08), bev=0.01)
    for y in (0.5, 1.0): p.box(X["Rust"], V(0, y, 0.55), (0.92, 0.06, 0.02))
    p.box(X["Tar"], V(0, 0.75, 0.62), (1.02, 0.92, 0.04))

def powder_keg(p, X):
    """a small powder keg: a squat barrel, copper hoops gone green, the bung sealed with wax"""
    barrel(p, X["Drift"], X["Verdigris"], V(0, 0, 0), 0.6, 0.25, 0.22, n=12, hoops=(0.1, 0.3, 0.7, 0.9), staves=X["DriftDark"])
    p.cyl(X["Wax"], V(0.05, 0.6, 0.04), 0.035, 0.02, n=8)

def hammock(p, X):
    """a hammock slung along the hull (x), sagging, a shape still lying in it (origin at its middle)"""
    k = 8; L = 1.9
    for i in range(k):
        x0 = -L / 2 + i * L / k; x1 = x0 + L / k
        y0 = -0.22 * math.sin(math.pi * (x0 + L / 2) / L); y1 = -0.22 * math.sin(math.pi * (x1 + L / 2) / L)
        w0 = 0.12 + 0.2 * math.sin(math.pi * (x0 + L / 2) / L); w1 = 0.12 + 0.2 * math.sin(math.pi * (x1 + L / 2) / L)
        p.add(X["Sail"], [V(x0, y0 + 0.1, -w0), V(x1, y1 + 0.1, -w1), V(x1, y1 + 0.1, w1), V(x0, y0 + 0.1, w0),
                          V(x0, y0 + 0.07, -w0 * 0.8), V(x1, y1 + 0.07, -w1 * 0.8), V(x1, y1 + 0.07, w1 * 0.8), V(x0, y0 + 0.07, w0 * 0.8)],
              [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6)])
    p.ball(X["SailDark"], V(0.0, -0.06, 0), (0.6, 0.12, 0.18), sub=2)
    p.ball(X["SailDark"], V(0.62, -0.0, 0), (0.15, 0.1, 0.13), sub=1)
    for s in (-1, 1):
        p.rod(X["Rope"], V(s * L / 2, 0.1, 0), V(s * (L / 2 + 0.3), 0.32, 0), 0.015, 5)
        p.torus(X["Iron"], V(s * (L / 2 + 0.32), 0.34, 0), 0.04, 0.01, n=8, k=4, rot=R(0, 0, 90))

def shot_pile(p, X):
    """round shot in a little pyramid in its wooden garland"""
    for i in range(3):
        a = math.radians(i * 120)
        p.ball(X["IronDark"], V(math.sin(a) * 0.15, 0.13, math.cos(a) * 0.15), 0.13, sub=2)
    p.ball(X["IronDark"], V(0, 0.32, 0), 0.13, sub=2)
    p.torus(X["DriftDark"], V(0, 0.04, 0), 0.3, 0.045, n=14, k=4)

def crate(p, X):
    """a 1 m cargo crate: planks, battens round the edges, a stencilled mark (origin at the bottom middle)"""
    p.box(X["DriftDark"], V(0, 0.5, 0), (0.96, 0.96, 0.96))
    rng = random.Random(21)
    for face in range(4):
        rot = R(face * 90)
        for i in range(4):
            c = rot @ V(0, 0.07 + (i + 0.5) * 0.86 / 4, 0.48)
            p.box(X["Drift"] if (i + face) % 3 else X["DriftLight"], c + V(0, rng.uniform(-0.004, 0.004), 0), (0.86, 0.86 / 4 - 0.015, 0.03), rot=rot, bev=0.004)
        for x in (-0.46, 0.46): p.box(X["DriftDark"], rot @ V(x, 0.5, 0.49), (0.08, 1.0, 0.04), rot=rot)
        for y in (0.04, 0.96): p.box(X["DriftDark"], rot @ V(0, y, 0.49), (1.0, 0.08, 0.04), rot=rot)
    planks(p, X["Drift"], V(0, 0.985, 0), 0.94, 0.94, 0.03, 4, alt=X["DriftLight"])
    for s in (-1, 1): p.box(X["Tar"], V(0, 0.55, 0.512), (0.3, 0.04, 0.005), rot=R(0, 0, s * 40))   # the mark: a black cross

def barrel_piece(p, X):
    """a cask (0.7 across, 1 m tall; origin at its middle so it can lie on its side)"""
    barrel(p, X["Drift"], X["IronDark"], V(0, -0.5, 0), 1.0, 0.35, 0.3, n=14, hoops=(0.08, 0.25, 0.75, 0.92), staves=X["DriftDark"])
    p.cyl(X["Timber"], V(0.12, 0.49, 0.1), 0.035, 0.015, n=8)

def sack(p, X):
    """a grain sack slumped against the wall, its neck tied"""
    p.ball(X["Sack"], V(0, 0.22, 0), (0.33, 0.22, 0.25), sub=2)
    p.ball(X["Sack"], V(0.02, 0.42, -0.02), (0.24, 0.16, 0.2), sub=2)
    p.cyl(X["Sack"], V(0.03, 0.52, -0.03), 0.07, 0.1, n=8, r2=0.05)
    p.torus(X["Rope"], V(0.03, 0.58, -0.03), 0.055, 0.012, n=8, k=4)
    p.ball(X["Sack"], V(0.03, 0.64, -0.03), (0.08, 0.05, 0.07), sub=1)
    for k in range(3): p.box(X["SailDark"], V(-0.1 + k * 0.1, 0.25, 0.245), (0.01, 0.2, 0.01))   # a patch's stitching

def rope_coil(p, X):
    """a flat coil of heavy rope, its end trailing (origin on the floor at its middle)"""
    for i in range(3):
        for j in range(3 - i):
            p.torus(X["Rope"] if (i + j) % 2 else X["RopeDark"], V(0, 0.035 + i * 0.065, 0), 0.34 - j * 0.07 - i * 0.04, 0.035, n=18, k=5)
    rope_line(p, X["Rope"], [V(0.36, 0.035, 0), V(0.5, 0.03, 0.2), V(0.55, 0.03, 0.45)], 0.035, 6)

def hanging_chain(p, X):
    """a chain hanging from a ringbolt down the bulkhead (origin at the ringbolt; the wall at -z)"""
    p.box(X["Rust"], V(0, 0, -0.04), (0.12, 0.12, 0.03))
    p.torus(X["IronDark"], V(0, -0.05, 0.0), 0.05, 0.012, n=10, k=4, rot=R(0, 90, 0))
    for i in range(9):
        y = -0.12 - i * 0.12
        p.torus(X["IronDark"] if i % 3 else X["Rust"], V(0, y, 0.02), 0.06, 0.014, n=10, k=4, rot=R(90 if i % 2 else 0, 0, 90) @ Matrix.Scale(0.7, 4, Vector((0, 0, 1))))

def rotten_timber(p, X):
    """a broken, rotten timber with splintered ends and barnacles (2 m; origin at its middle; along z)"""
    rng = random.Random(31)
    p.box(X["Rot"], V(0, 0, 0), (0.3, 0.25, 1.7), bev=0.02)
    for s in (-1, 1):
        for k in range(5):
            p.cyl(X["Rot"], V(-0.12 + k * 0.06, rng.uniform(-0.08, 0.08), s * 0.85), 0.03, rng.uniform(0.1, 0.25), n=4, r2=0.005, rot=R(0, 90 * s))
    for k in range(7): p.ball(X["Barnacle"], V(rng.uniform(-0.14, 0.14), 0.13, rng.uniform(-0.8, 0.8)), (0.03, 0.02, 0.03), sub=0)
    for k in range(4): p.box(X["Algae"], V(rng.uniform(-0.1, 0.1), 0.126, rng.uniform(-0.7, 0.7)), (0.12, 0.004, 0.2), rot=R(rng.uniform(0, 180)))

def sunken_crate(p, X):
    """a crate stove in and half rotted (1 m; origin at its middle)"""
    rng = random.Random(33)
    for face in range(4):
        rot = R(face * 90)
        for i in range(4):
            if (face * 4 + i) in (2, 5, 13): continue   # planks gone
            c = rot @ V(0, -0.5 + 0.07 + (i + 0.5) * 0.86 / 4, 0.47)
            p.box(X["Rot"] if i % 2 else X["DriftDark"], c, (0.86, 0.86 / 4 - 0.02, 0.03), rot=rot @ R(0, 0, rng.uniform(-4, 4)), bev=0.004)
        for x in (-0.46, 0.46): p.box(X["Timber"], rot @ V(x, 0, 0.48), (0.08, 1.0, 0.04), rot=rot)
    p.box(X["Void"], V(0, -0.45, 0), (0.9, 0.04, 0.9))
    p.box(X["Rot"], V(0.1, 0.48, 0.05), (0.9, 0.03, 0.3), rot=R(10, 0, 12))
    for k in range(5): p.ball(X["Barnacle"], V(rng.uniform(-0.4, 0.4), 0.5, rng.uniform(-0.4, 0.4)), (0.03, 0.02, 0.03), sub=0)

def skull_bones(p, X):
    """a skull and a few long bones just breaking the bilge water (origin on the floor)"""
    skull(p, X, V(0, 0.05, 0), 1.3, 30)
    bone(p, X["Bone"], V(0.3, 0.09, -0.1), V(0.62, 0.11, 0.18), 0.028)
    bone(p, X["BoneDark"], V(-0.5, 0.08, 0.1), V(-0.2, 0.1, 0.45), 0.026)
    bone(p, X["Bone"], V(-0.1, 0.07, -0.35), V(-0.45, 0.09, -0.55), 0.024)
    for i in range(4): p.box(X["BoneDark"], V(0.1 + i * 0.07, 0.07, 0.35 - i * 0.02), (0.02, 0.02, 0.22), rot=R(20 + i * 6, 0, 30))   # ribs

def weed(p, X):
    """weed hanging off a rib, four strands of different lengths (origin at the top; the wall at -z)"""
    rng = random.Random(41)
    for k in range(4):
        x = -0.24 + k * 0.16; L = rng.uniform(0.6, 1.1)
        pts = [V(x, 0, 0)] + [V(x + math.sin(i * 1.3 + k) * 0.04, -L * i / 5, 0.03 * math.sin(i + k)) for i in range(1, 6)]
        for i in range(5):
            w = 0.07 - i * 0.008
            a, b = pts[i], pts[i + 1]
            p.box(X["Weed"] if k % 2 else X["Algae"], (a + b) / 2, (w, (a - b).length + 0.02, 0.01), rot=R(rng.uniform(-20, 20)))
    p.box(X["Algae"], V(0, 0.02, -0.01), (0.6, 0.06, 0.03))

def fright_plank(p, X):
    """one loose deck plank (origin at its middle)"""
    p.box(X["DriftLight"], V(0, 0, 0), (0.45, 0.05, 1.9), bev=0.008)
    for z in (-0.88, 0.88):
        for x in (-0.15, 0.15): p.cyl(X["Void"], V(x, 0.02, z), 0.01, 0.008, n=6)
    p.box(X["DriftDark"], V(0.1, 0.026, 0.1), (0.04, 0.002, 1.4))

def cabin_door(p, X):
    """a heavy cabin door (1.7 x 2.3) on its hinge edge (the origin), the leaf toward -x; iron bands, a ring pull"""
    for i in range(5):
        p.box(X["Drift"] if i % 2 else X["DriftDark"], V(-0.17 - i * 0.34, 1.15, 0), (0.33, 2.3, 0.1), bev=0.008)
    for y in (0.5, 1.8):
        p.box(X["IronDark"], V(-0.8, y, 0.06), (1.55, 0.1, 0.025))
        nails(p, X["Iron"], [V(-0.1 - k * 0.3, y, 0.075) for k in range(6)], 0.014)
        p.cyl(X["IronDark"], V(0.0, y - 0.1, 0), 0.04, 0.2, n=8)
    p.torus(X["Iron"], V(-1.5, 1.05, 0.08), 0.07, 0.012, n=10, k=4, rot=R(0, 90, 0))
    p.cyl(X["Iron"], V(-1.5, 1.12, 0.05), 0.04, 0.03, n=8, rot=R(0, 90, 0))

def porthole(p, X):
    """a brass porthole set in the bulkhead, the glass black (origin at its middle; facing +z, into the room)"""
    p.torus(X["Brass"], V(0, 0, 0.02), 0.33, 0.05, n=20, k=6, rot=R(0, 90, 0))
    p.cyl(X["Verdigris"], V(0, 0, -0.02), 0.4, 0.03, n=20, rot=R(0, 90, 0))
    p.cyl(X["GlassDark"], V(0, 0, -0.01), 0.3, 0.025, n=20, rot=R(0, 90, 0))
    for k in range(8):
        a = k * math.pi / 4
        p.ball(X["Brass"], V(math.cos(a) * 0.37, math.sin(a) * 0.37, 0.015), 0.022, sub=0)
    p.box(X["Brass"], V(0.4, -0.1, 0.03), (0.1, 0.05, 0.04))   # the dog clamp

def dead_sailor(p, X):
    """a drowned sailor hanging slack (2 m; origin at his feet). The body, limbs and neck are skinned (see
    dead_sailor_skin, joined on after); this adds the head, the hair, the face, the belt, the torn flap and weed."""
    hc = V(0.07, 1.79, 0.03)
    p.ball(X["Skin"], hc, (0.105, 0.125, 0.115), sub=2, rot=R(0, 15, 25))
    p.ball(X["Hair"], hc + V(-0.025, 0.05, -0.03), (0.115, 0.1, 0.115), sub=2, rot=R(0, 15, 25))
    for k in range(5): p.box(X["Hair"], hc + V(-0.09 + k * 0.035, -0.02 - (k % 2) * 0.03, -0.06), (0.03, 0.14, 0.02), rot=R(0, 10, 20))
    for sx in (-1, 1): p.ball(X["Void"], hc + V(sx * 0.038 + 0.012, 0.0, 0.1), (0.017, 0.011, 0.008), sub=0)
    p.box(X["Void"], hc + V(0.016, -0.058, 0.1), (0.04, 0.012, 0.008), rot=R(0, 0, 25))
    p.ball(X["Skin"], hc + V(0.02, -0.015, 0.11), (0.018, 0.025, 0.02), sub=0)   # the nose
    p.box(X["RopeDark"], V(0, 1.0, 0), (0.33, 0.05, 0.25), bev=0.01)   # a rope belt
    p.box(X["Shirt"], V(0.06, 0.95, 0.125), (0.16, 0.14, 0.015), rot=R(0, 8, 14))   # a torn flap of shirt
    for k in range(4): p.box(X["Weed"], V(-0.1 + k * 0.07, 1.25 - k * 0.1, 0.165), (0.03, 0.18, 0.005), rot=R(0, 0, 10 - k * 7))

def _skin_object(name, pts, edges, mat, roots=(), levels=2):
    """one smooth body part from a skeleton (named Unity points with radii, edges between them) with a Skin and a
    Subsurf modifier, applied"""
    keys = list(pts.keys())
    verts = [MB @ Vector(pts[k][0]) for k in keys]
    me = bpy.data.meshes.new(name + "_skel"); me.from_pydata(verts, [(keys.index(a), keys.index(b)) for a, b in edges], [])
    ob = bpy.data.objects.new(name + "_skel", me); bpy.context.scene.collection.objects.link(ob)
    ob.modifiers.new("Skin", 'SKIN')
    sv = me.skin_vertices[0].data
    for i, k in enumerate(keys):
        sv[i].radius = (pts[k][1], pts[k][1] * (pts[k][2] if len(pts[k]) > 2 else 1.0))
        sv[i].use_root = k in roots
    sub = ob.modifiers.new("Sub", 'SUBSURF'); sub.levels = levels; sub.render_levels = levels
    dg = bpy.context.evaluated_depsgraph_get()
    out = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob, do_unlink=True); bpy.data.meshes.remove(me)
    out.materials.clear(); out.materials.append(mat)
    for poly in out.polygons: poly.use_smooth = False
    part = bpy.data.objects.new(name, out); bpy.context.scene.collection.objects.link(part)
    return part

def dead_sailor_skin(target, X):
    """the skinned body of the dead sailor, joined into the piece: one shirt (torso and sleeves), breeches, bare
    forearms and hands, feet, the neck"""
    shirt = {"pelvis": (V(0, 0.95, 0), 0.15), "belly": (V(0, 1.13, 0.015), 0.155), "chest": (V(0, 1.33, 0.01), 0.17),
             "top": (V(0, 1.45, 0.0), 0.14), "collar": (V(0, 1.53, 0.0), 0.07)}
    sedges = [("pelvis", "belly"), ("belly", "chest"), ("chest", "top"), ("top", "collar")]
    for s, n in ((-1, "L"), (1, "R")):
        shirt["sh" + n] = (V(s * 0.19, 1.43, 0.0), 0.075); shirt["el" + n] = (V(s * 0.26, 1.16, 0.03), 0.058)
        sedges += [("top", "sh" + n), ("sh" + n, "el" + n)]
    parts = [_skin_object("ds_shirt", shirt, sedges, X["Shirt"], roots=("pelvis",))]
    legs = {"hip": (V(0, 0.97, 0), 0.13)}
    ledges = []
    for s, n in ((-1, "L"), (1, "R")):
        legs["th" + n] = (V(s * 0.1, 0.9, 0), 0.085); legs["kn" + n] = (V(s * 0.115, 0.52, 0.03), 0.066); legs["an" + n] = (V(s * 0.11, 0.14, -0.01), 0.05)
        ledges += [("hip", "th" + n), ("th" + n, "kn" + n), ("kn" + n, "an" + n)]
    parts.append(_skin_object("ds_legs", legs, ledges, X["Breeches"], roots=("hip",)))
    skin, kedges, roots = {}, [], []
    for s, n in ((-1, "L"), (1, "R")):
        skin["el" + n] = (V(s * 0.245, 1.25, 0.02), 0.046); skin["wr" + n] = (V(s * 0.25, 0.88, 0.05), 0.035)
        skin["pa" + n] = (V(s * 0.25, 0.8, 0.06), 0.042, 0.6); skin["fi" + n] = (V(s * 0.245, 0.7, 0.065), 0.026, 0.6)
        kedges += [("el" + n, "wr" + n), ("wr" + n, "pa" + n), ("pa" + n, "fi" + n)]
        skin["ak" + n] = (V(s * 0.11, 0.15, -0.01), 0.046); skin["ft" + n] = (V(s * 0.11, 0.06, 0.06), 0.042, 0.7); skin["to" + n] = (V(s * 0.115, 0.015, 0.13), 0.03, 0.7)
        kedges += [("ak" + n, "ft" + n), ("ft" + n, "to" + n)]
        roots += ["el" + n, "ak" + n]
    skin["nk0"] = (V(0, 1.42, 0.0), 0.06); skin["nk1"] = (V(0.04, 1.67, 0.025), 0.05)
    kedges.append(("nk0", "nk1")); roots.append("nk0")
    parts.append(_skin_object("ds_skin", skin, kedges, X["Skin"], roots=tuple(roots)))
    with bpy.context.temp_override(active_object=target, object=target, selected_objects=[target] + parts, selected_editable_objects=[target] + parts):
        bpy.ops.object.join()
    return target

SKINS = {"GL_DeadSailor": dead_sailor_skin}

def gallows_rope(p, X):
    """the rope the hanged man swings on: down from the pivot (the origin), a noose at its end"""
    p.rod(X["RopeDark"], V(0, 0, 0), V(0, -2.02, 0), 0.022, 6)
    p.torus(X["RopeDark"], V(0.04, -2.12, 0.02), 0.07, 0.02, n=10, k=4, rot=R(0, 0, 25))
    for k in range(5): p.torus(X["Rope"], V(0, -1.86 - k * 0.03, 0), 0.03, 0.014, n=8, k=4)   # the knot's turns

def chart_page(p, X):
    """a torn sea chart lying on the planks: curled edges, a coastline, soundings and a rhumb line"""
    p.box(X["Paper"], V(0, 0.006, 0), (0.42, 0.006, 0.55))
    for s in (-1, 1): p.cyl(X["Paper"], V(s * 0.21, 0.015, 0), 0.015, 0.55, n=8, rot=R(0, 90, 0))
    rng = random.Random(51)
    pts = [V(-0.18 + i * 0.04, 0.0105, -0.2 + math.sin(i * 0.9) * 0.05 + i * 0.03) for i in range(10)]
    for i in range(9): p.box(X["Ink"], (pts[i] + pts[i + 1]) / 2, ((pts[i + 1] - pts[i]).length, 0.001, 0.006), rot=R(-math.degrees(math.atan2((pts[i + 1] - pts[i]).z, (pts[i + 1] - pts[i]).x))))
    p.box(X["Red"], V(0.02, 0.0105, 0.08), (0.36, 0.001, 0.005), rot=R(35))
    for k in range(7): p.box(X["Ink"], V(rng.uniform(-0.15, 0.15), 0.0105, rng.uniform(0.0, 0.22)), (0.012, 0.001, 0.012))
    p.torus(X["Ink"], V(-0.12, 0.0105, 0.18), 0.05, 0.003, n=12, k=3)

def ships_key(p, X):
    """a big rusted ship's key, standing on its bit (origin at its middle)"""
    p.torus(X["Rust"], V(0, 0.15, 0), 0.07, 0.018, n=12, k=5, rot=R(0, 90, 0))
    p.ball(X["IronDark"], V(0, 0.07, 0), 0.025, sub=1)
    p.rod(X["Rust"], V(0, 0.06, 0), V(0, -0.22, 0), 0.016, 6)
    p.box(X["Rust"], V(0, -0.2, 0.04), (0.02, 0.06, 0.07))
    p.box(X["Rust"], V(0, -0.17, 0.08), (0.02, 0.025, 0.03))
    p.box(X["IronDark"], V(0, 0.0, 0), (0.035, 0.03, 0.035))

def gate_bar(p, X):
    """an upright of the hold's barred gate: a square timber shod with iron (2.2 m; origin at its foot)"""
    p.box(X["Timber"], V(0, 1.1, 0), (0.14, 2.2, 0.14), bev=0.012)
    for y in (0.15, 1.1, 2.05): p.box(X["Rust"], V(0, y, 0), (0.17, 0.08, 0.17))

def gate_beam(p, X):
    """the gate's cross-beam, 1 m long (scaled to the gate's span; origin at its middle), and a rail lower down"""
    p.box(X["Timber"], V(0, 0, 0), (1.0, 0.25, 0.3), bev=0.012)
    p.box(X["Rust"], V(0, -0.1, 0.152), (1.0, 0.04, 0.01))
    p.box(X["DriftDark"], V(0, -1.4, 0.08), (1.0, 0.12, 0.12))

def padlock(p, X):
    """a heavy brass padlock on a hasp (origin at its middle; facing +z)"""
    p.box(X["Brass"], V(0, -0.06, 0), (0.26, 0.24, 0.1), bev=0.02)
    p.torus(X["IronDark"], V(0, 0.08, 0), 0.08, 0.02, n=12, k=5, rot=R(0, 0, 90) @ R(0, 0, 0))
    p.box(X["Tar"], V(0, -0.07, 0.052), (0.03, 0.07, 0.005))
    p.box(X["Rust"], V(0, 0.08, -0.08), (0.34, 0.08, 0.04))

# ------------------------------------------------------------------ the halls below

def brazier(p, X):
    """a tall iron brazier on three splayed legs, a ring halfway down, a wide bowl (its rim at 1.15)"""
    for k in range(3):
        a = math.radians(k * 120)
        p.rod(X["IronDark"], V(math.sin(a) * 0.32, 0, math.cos(a) * 0.32), V(math.sin(a) * 0.1, 1.0, math.cos(a) * 0.1), 0.025, 6)
        p.ball(X["IronDark"], V(math.sin(a) * 0.33, 0.02, math.cos(a) * 0.33), 0.04, sub=0)
    p.torus(X["Iron"], V(0, 0.5, 0), 0.2, 0.015, n=12, k=4)
    p.rod(X["IronDark"], V(0, 0.2, 0), V(0, 1.0, 0), 0.03, 6)
    p.cyl(X["IronDark"], V(0, 0.95, 0), 0.12, 0.08, n=12, r2=0.32)
    p.cyl(X["Iron"], V(0, 1.03, 0), 0.32, 0.1, n=14, r2=0.36)
    p.torus(X["Iron"], V(0, 1.13, 0), 0.36, 0.02, n=14, k=4)
    p.cyl(X["Tar"], V(0, 1.08, 0), 0.3, 0.04, n=12)   # ash in the bowl
    for k in range(6):
        a = k * math.pi / 3
        p.cyl(X["IronDark"], V(math.cos(a) * 0.36, 1.12, math.sin(a) * 0.36), 0.02, 0.1, n=4, r2=0.002)   # spikes on the rim

def chain_link(p, X):
    """one link of the chains on Ezra: an oval iron ring, its long axis along z (origin at its middle)"""
    p.torus(X["IronDark"], V(0, 0, 0), 0.05, 0.016, n=12, k=5, rot=Matrix.Scale(1.0, 4) @ Matrix.Diagonal((0.75, 1, 1.25, 1)))

def shackle(p, X):
    """an iron cuff: a thick ring, its hinge and its bolt (origin at its middle; lying flat)"""
    p.torus(X["IronDark"], V(0, 0, 0), 0.11, 0.03, n=14, k=5)
    p.cyl(X["Rust"], V(0.14, -0.04, 0), 0.025, 0.08, n=8)
    p.box(X["Iron"], V(-0.14, 0, 0), (0.06, 0.07, 0.05))
    p.torus(X["Iron"], V(-0.19, 0, 0), 0.03, 0.01, n=8, k=4, rot=R(0, 90, 0))

def branch_stairs(p, X):
    """the stairs down from the Chained Hall into one of its branches: six steps going down to the east (+x), stringers
    and a rope rail either side, a coaming round the opening; the dark below (origin as the old steps')"""
    for k in range(6):
        x = -0.6 + k * 0.42; y = -k * 0.22 + 0.05
        p.box(X["Drift"] if k % 2 else X["DriftDark"], V(x, y, 0), (0.44, 0.08, 3.5), bev=0.01)
        p.box(X["Timber"], V(x, y - 0.11, 0), (0.06, 0.16, 3.4))   # the riser
    for s in (-1, 1):
        p.box(X["Timber"], V(0.45, -0.55, s * 1.78), (2.9, 0.3, 0.12), rot=R(0, 0, -27.6))
        for x in (-0.75, 1.65): p.box(X["DriftDark"], V(x, 0.45 + (-0.55 if x > 0 else 0), s * 1.86), (0.1, 1.0, 0.1), bev=0.01)
        rope_line(p, X["Rope"], sag(V(-0.75, 0.9, s * 1.86), V(1.65, 0.35, s * 1.86), 0.12, 6), 0.02)
    for x, sz in ((-0.88, (0.18, 0.2, 3.9)),):
        p.box(X["Timber"], V(x, 0.1, 0), sz, bev=0.02)
    p.box(X["Void"], V(1.6, -1.2, 0), (2.2, 0.02, 3.6))

def chapel_rose(p, X):
    """the chapel's round carpet (9 m) with a gold border and fringe, and the brass compass rose let into its middle,
    the north point red"""
    p.cyl(X["Carpet"], V(0, 0, 0), 4.5, 0.02, n=48)
    p.cyl(X["CarpetGold"], V(0, 0.021, 0), 4.3, 0.002, n=48); p.cyl(X["Carpet"], V(0, 0.022, 0), 4.1, 0.002, n=48)
    p.cyl(X["CarpetDark"], V(0, 0.023, 0), 3.0, 0.002, n=40); p.cyl(X["Carpet"], V(0, 0.024, 0), 2.85, 0.002, n=40)
    for k in range(96):
        a = k / 96 * 2 * math.pi
        p.box(X["CarpetGold"], V(math.cos(a) * 4.55, 0.005, math.sin(a) * 4.55), (0.12, 0.008, 0.03), rot=R(-math.degrees(a)))
    for k in range(16):   # a ring of little lozenges
        a = k / 16 * 2 * math.pi
        p.box(X["CarpetGold"], V(math.cos(a) * 3.6, 0.025, math.sin(a) * 3.6), (0.18, 0.003, 0.18), rot=R(-math.degrees(a) + 45))
    p.cyl(X["Brass"], V(0, 0.02, 0), 1.2, 0.02, n=40)
    p.cyl(X["Verdigris"], V(0, 0.041, 0), 1.05, 0.002, n=40); p.cyl(X["Brass"], V(0, 0.042, 0), 0.95, 0.002, n=40)
    for k in range(8):   # the rose's eight points, the four cardinals long
        L = 1.12 if k % 2 == 0 else 0.7; w = 0.16 if k % 2 == 0 else 0.1
        m = X["Red"] if k == 0 else (X["Gold"] if k % 2 == 0 else X["BoneDark"])
        p.prism(m, [(-w / 2, 0.0), (0.0, L), (w / 2, 0.0)], 0.01, R(-k * 45) @ MT(V(0, 0.048, 0)) @ R(0, 90))
    p.cyl(X["Gold"], V(0, 0.045, 0), 0.1, 0.02, n=12)

def compass_plate(part):
    def f(p, X):
        """a bronze plate let into the planks (1.3 across); its face is a separate object so it can light up"""
        if part == "rim":
            p.cyl(X["Brass"], V(0, 0, 0), 0.65, 0.04, n=24)
            for k in range(4):
                a = k * math.pi / 2
                p.ball(X["Verdigris"], V(math.cos(a) * 0.6, 0.04, math.sin(a) * 0.6), 0.03, sub=0)
        else:
            p.cyl(X["White"], V(0, 0.04, 0), 0.52, 0.006, n=24)
    return f

def chapel_table(p, X):
    """a plain chart table: a planked top at 0.84, turned legs, a stretcher, a candle stub, an inkwell and quill"""
    planks(p, X["Drift"], V(0, 0.82, 0), 1.4, 0.9, 0.05, 4, alt=X["DriftLight"])
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.cyl(X["DriftDark"], V(sx * 0.6, 0, sz * 0.35), 0.04, 0.8, n=8, r2=0.035)
            p.ball(X["DriftDark"], V(sx * 0.6, 0.4, sz * 0.35), 0.05, sub=1)
    p.box(X["DriftDark"], V(0, 0.2, 0), (1.2, 0.05, 0.05))
    for sx in (-1, 1): p.box(X["DriftDark"], V(sx * 0.6, 0.2, 0), (0.05, 0.05, 0.7))
    p.cyl(X["IronDark"], V(-0.5, 0.845, -0.25), 0.06, 0.02, n=10)
    p.cyl(X["Candle"], V(-0.5, 0.865, -0.25), 0.025, 0.1, n=8)
    p.cyl(X["Glass"], V(0.45, 0.845, -0.28), 0.04, 0.06, n=8, r2=0.03)
    p.rod(X["White"], V(0.45, 0.9, -0.28), V(0.55, 1.08, -0.35), 0.008, 4)

def letter(p, X):
    """a folded letter, flattened out, a broken wax seal"""
    p.box(X["Paper"], V(0, 0.004, 0), (0.4, 0.004, 0.5))
    p.box(X["Paper"], V(0.0, 0.012, 0.2), (0.4, 0.004, 0.12), rot=R(0, -12))
    for k in range(9): p.box(X["Ink"], V(-0.02, 0.0065, -0.18 + k * 0.04), (0.3 - (k % 3) * 0.04, 0.001, 0.006))
    p.cyl(X["Wax"], V(0.12, 0.006, 0.14), 0.035, 0.008, n=10)

def wall_hook(p, X):
    """an iron hook on a plate (origin at the plate; the wall at -z)"""
    p.box(X["IronDark"], V(0, 0, -0.01), (0.1, 0.16, 0.02))
    p.rod(X["Iron"], V(0, 0.02, 0), V(0, 0.02, 0.18), 0.012, 6)
    p.rod(X["Iron"], V(0, 0.02, 0.18), V(0, 0.1, 0.22), 0.012, 6)

def powder_crates(p, X):
    """three powder crates stacked against the wall, POWDER marked on them in black, a barrel sign"""
    for k in range(3):
        c = V((k % 2) * 0.5 - 0.25, (k // 2) * 0.8, (k % 2) * 0.1)
        s = 0.8
        p.box(X["DriftDark"], c + V(0, s / 2, 0), (s - 0.04, s - 0.04, s - 0.04))
        for face in range(4):
            rot = R(face * 90)
            for i in range(3): p.box(X["Drift"] if (i + face + k) % 2 else X["DriftLight"], c + rot @ V(0, 0.05 + (i + 0.5) * 0.7 / 3, s / 2 - 0.01), (s - 0.1, 0.7 / 3 - 0.012, 0.025), rot=rot, bev=0.004)
            for x in (-s / 2 + 0.03, s / 2 - 0.03): p.box(X["DriftDark"], c + rot @ V(x, s / 2, s / 2), (0.06, s, 0.03), rot=rot)
        planks(p, X["Drift"], c + V(0, s - 0.01, 0), s - 0.02, s - 0.02, 0.025, 3, alt=X["DriftLight"])
        p.box(X["Tar"], c + V(0, s * 0.55, s / 2 + 0.006), (0.14, 0.14, 0.004), rot=R(0, 0, 45))   # the powder-mark
        p.box(X["Tar"], c + V(0, s * 0.3, s / 2 + 0.006), (0.42, 0.035, 0.004))

def shelves(p, X):
    """the dead men's shelves: four planks between uprights, a back of boards, a cornice (2 x 2.2 x 0.5)"""
    for k in range(4): p.box(X["Drift"], V(0, 0.3 + k * 0.55, 0), (1.84, 0.05, 0.5), bev=0.006)
    for x in (-0.95, 0.95): p.box(X["DriftDark"], V(x, 1.1, 0), (0.08, 2.2, 0.52), bev=0.008)
    for i in range(6): p.box(X["Timber"] if i % 2 else X["DriftDark"], V(-0.92 + (i + 0.5) * 1.84 / 6, 1.1, -0.24), (1.84 / 6 - 0.01, 2.2, 0.02))
    p.box(X["DriftDark"], V(0, 2.23, 0.02), (2.1, 0.08, 0.58), bev=0.01)
    p.box(X["DriftDark"], V(0, 0.04, 0), (1.9, 0.08, 0.5))
    for k in range(3): p.ball(X["Weed"], V(-0.6 + k * 0.6, 0.33 + k * 0.55, 0.2), (0.12, 0.02, 0.06), sub=0)   # mould

def shelf_jars(p, X):
    """the bottles and jars on the shelves (taken away with what's on them)"""
    for k in range(7):
        x = -0.7 + k * 0.23; y = 0.325 + (k % 3) * 0.55
        if k % 2 == 0:
            p.cyl(X["Clay"] if "Clay" in X else X["Rot"], V(x, y, 0), 0.07, 0.14, n=10, r2=0.06)
            p.cyl(X["Wax"], V(x, y + 0.14, 0), 0.05, 0.02, n=8)
        else:
            p.cyl(X["Glass"], V(x, y, 0), 0.055, 0.12, n=10); p.cyl(X["Glass"], V(x, y + 0.12, 0), 0.055, 0.04, n=10, r2=0.02)
            p.cyl(X["Cork"], V(x, y + 0.16, 0), 0.018, 0.03, n=6)

def coffin(p, X):
    """an open coffin: six-sided, tar-dark boards, its lid slid half off, the dark inside (2.2 long; origin on the floor)"""
    pts = [(-0.3, -1.1), (0.3, -1.1), (0.45, 0.5), (0.3, 1.1), (-0.3, 1.1), (-0.45, 0.5)]
    pts = [(x, z) for x, z in pts]
    p.prism(X["Timber"], [(x, z) for x, z in pts], 0.06, MT(V(0, 0.03, 0)) @ R(0, 90))
    for i in range(6):
        a = pts[i]; b = pts[(i + 1) % 6]
        mid = V((a[0] + b[0]) / 2, 0.27, (a[1] + b[1]) / 2)
        L = math.hypot(b[0] - a[0], b[1] - a[1]); yaw = -math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
        p.box(X["Timber"] if i % 2 else X["DriftDark"], mid, (L + 0.05, 0.42, 0.05), rot=R(yaw), bev=0.006)
    p.box(X["Void"], V(0, 0.08, 0), (0.6, 0.02, 1.9))
    lid = MT(V(0.38, 0.5, 0.35)) @ R(14, 0, -9)
    p.prism(X["DriftDark"], [(x * 0.95, -z * 0.95) for x, z in pts], 0.05, lid @ R(0, -90))
    p.box(X["Rust"], (lid @ MT(V(0, 0.03, 0.2))).to_translation(), (0.24, 0.01, 0.04), rot=lid.to_3x3().to_4x4())
    skull(p, X, V(0.0, 0.08, -0.75), 1.0, 170)
    bone(p, X["Bone"], V(-0.1, 0.12, -0.3), V(0.1, 0.12, 0.35), 0.025)

def bone_scatter(p, X):
    """bones heaped round a grave (origin on the floor)"""
    bone(p, X["Bone"], V(0.6, 0.03, -0.9), V(0.95, 0.03, -0.6), 0.03)
    bone(p, X["BoneDark"], V(-0.8, 0.03, 0.9), V(-0.5, 0.03, 1.25), 0.028)
    bone(p, X["Bone"], V(0.75, 0.03, 0.8), V(0.85, 0.03, 1.2), 0.025)
    bone(p, X["Bone"], V(-0.9, 0.03, -0.7), V(-0.6, 0.04, -1.05), 0.03)
    skull(p, X, V(-0.75, 0.0, -0.3), 1.1, 70)

def mast_stump(p, X):
    """a broken mast (1.6 across): iron hoops, a splintered top, a cleat and some rope (origin on the floor)"""
    rng = random.Random(61)
    p.cyl(X["Timber"], V(0, 0, 0), 0.8, 3.7, n=16, r2=0.74)
    # the break: the stump slants, a few long splinters stand up on one side, short ones round the rest
    p.cyl(X["Rot"], V(0, 3.62, 0), 0.72, 0.1, n=16, r2=0.5)
    for k in range(9):
        a = k / 9 * 2 * math.pi + rng.uniform(-0.15, 0.15)
        tall = 0.15 + (0.55 if k in (1, 2, 3) else 0.0) * rng.uniform(0.6, 1.0)
        p.prism(X["Rot"], [(-0.12, 0), (0.12, 0), (rng.uniform(-0.03, 0.03), tall)], 0.09,
                MT(V(math.cos(a) * 0.6, 3.66, math.sin(a) * 0.6)) @ R(-math.degrees(a) + 90, rng.uniform(-12, 4)))
    for y in (0.5, 1.6, 2.7): p.cyl(X["Rust"], V(0, y, 0), 0.8 - y * 0.017 + 0.02, 0.1, n=16)
    p.box(X["DriftDark"], V(0, 1.2, 0.82), (0.5, 0.08, 0.12)); p.box(X["DriftDark"], V(0, 1.15, 0.78), (0.12, 0.12, 0.1))
    for k in range(3): p.torus(X["Rope"], V(0, 1.0 - k * 0.04, 0), 0.82, 0.03, n=20, k=5)
    p.cyl(X["DriftDark"], V(0, 0, 0), 1.0, 0.12, n=16)   # the partners round its foot

def capstan(p, X):
    """the capstan (2.4 across, 1.8 high): a waisted drum with whelps, a cap with bar sockets, a pawl ring"""
    p.cyl(X["DriftDark"], V(0, 0, 0), 1.2, 0.15, n=16)
    p.cyl(X["Timber"], V(0, 0.15, 0), 0.9, 0.7, n=16, r2=0.7)
    p.cyl(X["Timber"], V(0, 0.85, 0), 0.7, 0.55, n=16, r2=0.85)
    for k in range(8):
        a = k / 8 * 2 * math.pi
        p.box(X["Drift"], V(math.cos(a) * 0.82, 0.8, math.sin(a) * 0.82), (0.14, 1.2, 0.18), rot=R(-math.degrees(a)), bev=0.01)
    p.cyl(X["Drift"], V(0, 1.4, 0), 1.0, 0.35, n=16)
    p.cyl(X["IronDark"], V(0, 1.4, 0), 1.01, 0.05, n=16); p.cyl(X["IronDark"], V(0, 1.7, 0), 1.01, 0.05, n=16)
    for k in range(8):
        a = (k + 0.5) / 8 * 2 * math.pi
        p.box(X["Void"], V(math.cos(a) * 0.97, 1.57, math.sin(a) * 0.97), (0.1, 0.14, 0.12), rot=R(-math.degrees(a)))
    p.cyl(X["Drift"], V(0, 1.75, 0), 0.6, 0.06, n=12)
    for k in range(12):
        a = k / 12 * 2 * math.pi
        p.box(X["Rust"], V(math.cos(a) * 1.15, 0.16, math.sin(a) * 1.15), (0.08, 0.04, 0.12), rot=R(-math.degrees(a)))

def bone_throne(p, X):
    """the Captain's throne, built of the crew's bones and a ship's timbers (its front toward -x, as the old one stood:
    origin at the throne point, the seat at +1.5 x, the back at +2.4 x)"""
    rng = random.Random(71)
    # the seat: a timber block faced with long bones
    p.box(X["Timber"], V(1.5, 0.45, 0), (2.2, 0.9, 1.6), bev=0.03)
    for k in range(9):
        z = -0.7 + k * 0.175
        bone(p, X["Bone"] if k % 2 else X["BoneDark"], V(0.42, 0.1, z), V(0.42, 0.82, z + rng.uniform(-0.03, 0.03)), 0.03)
    p.box(X["SailDark"], V(1.55, 0.92, 0), (1.8, 0.05, 1.4), bev=0.02)   # a rotten sail for a cushion
    # the back: a slab of hull with ribs fanned out of it, skulls along the top
    p.box(X["Timber"], V(2.4, 1.6, 0), (0.5, 3.2, 1.8), bev=0.03)
    for k in range(7):
        z = -0.78 + k * 0.26
        top = 3.2 + 0.35 * (1 - abs(z) / 0.9)
        bone(p, X["Bone"], V(2.12, 0.95, z), V(2.08, top, z * 1.1), 0.035)
    for k in range(5):
        z = -0.7 + k * 0.35; skull(p, X, V(2.1, 3.15 + 0.3 * (1 - abs(z) / 0.9), z), 1.3, -90)
    # arms: two crossed ribs and a skull on each end
    for s in (-1, 1):
        for d in (-1, 1): bone(p, X["Bone"], V(0.6, 0.95, s * 0.72), V(2.1, 1.35 + d * 0.15, s * (0.72 + d * 0.06)), 0.04)
        skull(p, X, V(0.5, 0.95, s * 0.72), 1.2, -90)
    for k in range(6): p.ball(X["Weed"], V(rng.uniform(0.6, 2.4), rng.uniform(0.1, 2.5), rng.choice([-0.82, 0.82])), (0.1, 0.18, 0.02), sub=0)

def relic_pedestal(p, X):
    """the pedestal a relic waits on: a two-step dais (3.6 across), a fluted column, a square top, rope moulding"""
    p.cyl(X["Timber"], V(0, 0, 0), 1.8, 0.15, n=24)
    p.cyl(X["DriftDark"], V(0, 0.15, 0), 1.45, 0.15, n=24)
    p.torus(X["Rope"], V(0, 0.15, 0), 1.8, 0.03, n=32, k=5)
    p.cyl(X["Drift"], V(0, 0.3, 0), 0.32, 0.12, n=12)
    p.cyl(X["DriftLight"], V(0, 0.42, 0), 0.24, 0.66, n=12, r2=0.22)
    for k in range(8):
        a = k / 8 * 2 * math.pi
        p.box(X["DriftDark"], V(math.cos(a) * 0.235, 0.75, math.sin(a) * 0.235), (0.03, 0.6, 0.03))
    p.torus(X["Rope"], V(0, 1.06, 0), 0.25, 0.025, n=14, k=5)
    p.box(X["Drift"], V(0, 1.15, 0), (0.7, 0.06, 0.7), bev=0.01)
    p.box(X["Brass"], V(0, 1.185, 0), (0.5, 0.012, 0.5))

def hiding_cabinet(p, X):
    """a tall slop-chest cabinet with two slatted doors you can hide behind (1.1 x 2 x 0.7, doors at +z)"""
    p.box(X["Timber"], V(0, 1.0, -0.02), (1.06, 1.94, 0.64))
    for x in (-0.53, 0.53): p.box(X["DriftDark"], V(x, 1.0, 0), (0.06, 2.0, 0.7), bev=0.008)
    p.box(X["DriftDark"], V(0, 2.02, 0.01), (1.2, 0.07, 0.76), bev=0.01)
    p.box(X["DriftDark"], V(0, 0.04, 0), (1.12, 0.08, 0.7))
    for s in (-1, 1):
        x = s * 0.265
        p.box(X["Drift"], V(x, 1.0, 0.355), (0.5, 1.88, 0.03), bev=0.006)
        for y in (0.3, 0.95): p.box(X["DriftLight"], V(x, y, 0.372), (0.4, 0.5, 0.012))
        for i in range(4): p.box(X["Tar"], V(x, 1.42 + i * 0.1, 0.375), (0.4, 0.03, 0.01), rot=R(0, -35))
        for y in (0.35, 1.65): p.box(X["Rust"], V(s * 0.5, y, 0.37), (0.06, 0.12, 0.02))
    p.ball(X["Brass"], V(-0.04, 1.0, 0.39), 0.03, sub=1); p.ball(X["Brass"], V(0.04, 1.0, 0.39), 0.03, sub=1)

def cargo_stack(kind):
    def f(p, X):
        """cargo stacked to shoulder height (2.4 x 1.8 x 2.4, scaled to its space): crates, or bales under a net"""
        rng = random.Random(81 if kind == "crates" else 82)
        if kind == "crates":
            for i in range(2):
                for j in range(2):
                    for k in range(2):
                        c = V(-0.6 + i * 1.2 + rng.uniform(-0.03, 0.03), k * 0.9, -0.6 + j * 1.2 + rng.uniform(-0.03, 0.03))
                        p.box(X["DriftDark"], c + V(0, 0.45, 0), (1.16, 0.88, 1.16))
                        for face in range(4):
                            rot = R(face * 90 + rng.uniform(-2, 2))
                            for n in range(3): p.box(X["Drift"] if (n + face + i + k) % 2 else X["DriftLight"], c + rot @ V(0, 0.06 + (n + 0.5) * 0.78 / 3, 0.585), (1.06, 0.78 / 3 - 0.014, 0.02), rot=rot, bev=0.004)
                            for x in (-0.56, 0.56): p.box(X["Timber"], c + rot @ V(x, 0.45, 0.59), (0.07, 0.9, 0.03), rot=rot)
            for s in (-1, 1): p.rod(X["Rope"], V(s * 1.22, 1.8, -1.22), V(s * 1.22, 0.0, -1.22), 0.025, 5)
        else:
            for i in range(2):
                for j in range(3):
                    for k in range(2):
                        c = V(-0.6 + i * 1.2, 0.3 + k * 0.6 + j * 0.0, -0.8 + j * 0.8)
                        p.ball(X["Sack"] if (i + j + k) % 2 else X["SailDark"], c + V(0, (k * 0.0), 0), (0.6, 0.32, 0.42), sub=2, rot=R(rng.uniform(-8, 8)))
            def top(x, z): return 1.18 + 0.06 * math.cos(x * 2.6) * math.cos(z * 2.0) - 0.25 * max(abs(x) - 0.9, 0) / 0.3 - 0.25 * max(abs(z) - 0.9, 0) / 0.3
            for x in (-1.0, -0.5, 0.0, 0.5, 1.0): rope_line(p, X["RopeDark"], [V(x, top(x, z), z) for z in [i * 0.3 - 1.2 for i in range(9)]], 0.018, 4)
            for z in (-1.0, -0.4, 0.2, 0.8): rope_line(p, X["RopeDark"], [V(x, top(x, z), z) for x in [i * 0.3 - 1.2 for i in range(9)]], 0.018, 4)
            for sx in (-1, 1):
                for sz in (-1, 1): p.rod(X["RopeDark"], V(sx * 1.05, 0.95, sz * 1.05), V(sx * 1.25, 0.0, sz * 1.25), 0.02, 4)
    return f

# ------------------------------------------------------------------ the list

PIECES = [
    # the deck
    ("GL_Roaster", roaster), ("GL_WaterFilter", water_filter), ("GL_RopeBucket", rope_bucket),
    ("GL_Deckhouse_Aft", deckhouse_wall("Aft")), ("GL_Deckhouse_Fore", deckhouse_wall("Fore")), ("GL_Deckhouse_Outboard", deckhouse_wall("Outboard")),
    ("GL_Deckhouse_Inboard", deckhouse_wall("Inboard")), ("GL_Deckhouse_Roof", deckhouse_roof),
    ("GL_SeaChest", sea_chest), ("GL_SeaChestOpen", sea_chest_open), ("GL_StairsCoaming", stairs_coaming), ("GL_LoosePlanks", loose_planks),
    ("GL_Davit", davit), ("GL_RailRod", rail_rod), ("GL_Float", bobber), ("GL_HolyBomb", holy_bomb),
    # the camp tent (everywhere)
    ("Camp_Tent", camp_tent), ("Camp_FireRing", camp_fire_ring),
    # the hold
    ("GL_HoldLadder", hold_ladder), ("GL_HoldHatch", hold_hatch), ("GL_HoldHatchNailed", hold_hatch_nailed),
    ("GL_SaltLantern", salt_lantern), ("GL_SaltRing", salt_ring), ("GL_Rib", hull_rib), ("GL_Knee", hull_knee), ("GL_BeamStub", beam_stub),
    ("GL_WallLantern", wall_lantern("LanternGlow")), ("GL_WallLanternDead", wall_lantern("LanternDead")),
    ("GL_Cannon", cannon), ("GL_PowderKeg", powder_keg), ("GL_Hammock", hammock), ("GL_ShotPile", shot_pile),
    ("GL_Crate", crate), ("GL_Barrel", barrel_piece), ("GL_Sack", sack), ("GL_RopeCoil", rope_coil), ("GL_HangingChain", hanging_chain),
    ("GL_RottenTimber", rotten_timber), ("GL_SunkenCrate", sunken_crate), ("GL_SkullBones", skull_bones), ("GL_Weed", weed),
    ("GL_FrightPlank", fright_plank), ("GL_CabinDoor", cabin_door), ("GL_Porthole", porthole), ("GL_DeadSailor", dead_sailor),
    ("GL_GallowsRope", gallows_rope), ("GL_ChartPage", chart_page), ("GL_ShipsKey", ships_key),
    ("GL_GateBar", gate_bar), ("GL_GateBeam", gate_beam), ("GL_Padlock", padlock),
    # the halls below
    ("GL_Brazier", brazier), ("GL_ChainLink", chain_link), ("GL_Shackle", shackle), ("GL_BranchStairs", branch_stairs),
    ("GL_ChapelRose", chapel_rose), ("GL_CompassPlate", compass_plate("rim")), ("GL_CompassPlate_Face", compass_plate("face")),
    ("GL_ChapelTable", chapel_table), ("GL_Letter", letter), ("GL_WallHook", wall_hook), ("GL_PowderCrates", powder_crates),
    ("GL_Shelves", shelves), ("GL_ShelfJars", shelf_jars), ("GL_Coffin", coffin), ("GL_BoneScatter", bone_scatter),
    ("GL_MastStump", mast_stump), ("GL_Capstan", capstan), ("GL_BoneThrone", bone_throne), ("GL_RelicPedestal", relic_pedestal),
    ("GL_HidingCabinet", hiding_cabinet), ("GL_CargoCrates", cargo_stack("crates")), ("GL_CargoBales", cargo_stack("bales")),
]

# exported together as one FBX (a root with these children), the rest one piece per FBX
GROUPS = {
    "GL_Deckhouse": ["GL_Deckhouse_Aft", "GL_Deckhouse_Fore", "GL_Deckhouse_Outboard", "GL_Deckhouse_Inboard", "GL_Deckhouse_Roof"],
    "GL_CompassPlate": ["GL_CompassPlate", "GL_CompassPlate_Face"],
}

def build_pieces(names=None):
    X = glmats(); X["Clay"] = glmat("GL_Clay", (0.55, 0.32, 0.22)); coll = collection(COLL)
    out, errors = {}, {}
    for i, (name, fn) in enumerate(PIECES):
        if names and name not in names: continue
        try:
            p = P(name); fn(p, X); ob = p.build(coll)
            if name in SKINS: SKINS[name](ob, X)
            ob.location = ((i % 10) * -5.0, (i // 10) * 5.0, 0)
            out[name] = len(ob.data.polygons)
        except Exception:
            import traceback; errors[name] = traceback.format_exc()[-900:]
    return {"built": out, "errors": errors}

def export_pieces(names=None):
    coll = bpy.data.collections[COLL]
    grouped = {n for g in GROUPS.values() for n in g}
    done = []
    for gname, members in GROUPS.items():
        if names and not any(m in names for m in members): continue
        obs = [coll.objects[m] for m in members if m in coll.objects]
        saved = [o.location.copy() for o in obs]
        for o in obs: o.location = (0, 0, 0)
        export_fbx(obs, os.path.join(OUT, gname + ".fbx")); done.append(gname)
        for o, l in zip(obs, saved): o.location = l
    for ob in list(coll.objects):
        if ob.name in grouped or (names and ob.name not in names): continue
        loc = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(OUT_CAMP if ob.name.startswith("Camp_") else OUT, ob.name + ".fbx")); done.append(ob.name)
        ob.location = loc
    return done

def render_row(names, path, gap=0.5, res=(1800, 900), lift=0.38, bg=(0.3, 0.31, 0.32)):
    """a row of pieces from the front-left and above (fronts face Blender -Y)"""
    sc, cam = _setup_render(res)
    coll = bpy.data.collections[COLL]
    for c in bpy.context.scene.collection.children: c.hide_render = c.name != COLL
    saved = {o.name: (o.location.copy(), o.hide_render) for o in coll.objects}
    for o in coll.objects: o.hide_render = o.name not in names
    obs = [coll.objects[n] for n in names]
    widths = [max(o.dimensions.x, 0.35) for o in obs]
    total = sum(widths) + gap * (len(obs) - 1); x = -total / 2
    hmax = max(o.dimensions.z for o in obs)
    for o, wd in zip(obs, widths):
        # centre each piece on its own bounds (some have their origin at a hinge or their top)
        bb = [o.matrix_world.to_3x3() @ Vector(v) for v in o.bound_box]
        cx = (min(v.x for v in bb) + max(v.x for v in bb)) / 2; zmin = min(v.z for v in bb)
        o.location = (x + wd / 2 - cx, 0, -zmin); x += wd + gap
    span = max(total, hmax * 1.8)
    _look(cam, (0, 0, hmax * 0.4), (-span * 0.08, -span * 1.05 - 0.6, span * lift + hmax * 0.5), 35)
    fill = bpy.data.objects.get("VI_Fill")
    if fill is None:
        fill = bpy.data.objects.new("VI_Fill", bpy.data.lights.new("VI_Fill", 'SUN')); sc.collection.objects.link(fill)
    fill.data.energy = 1.4; fill.rotation_euler = (math.radians(60), 0, math.radians(-150))
    w = sc.world.node_tree.nodes.get("Background"); w.inputs[0].default_value = bg + (1,)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in coll.objects: o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False
    return path

SHEETS = [
    ("gl_deck_service", ["GL_Roaster", "GL_WaterFilter", "GL_RopeBucket", "GL_SeaChest", "GL_SeaChestOpen", "GL_HolyBomb", "GL_Float"]),
    ("gl_deck_rig", ["GL_StairsCoaming", "GL_LoosePlanks", "GL_Davit", "GL_RailRod", "GL_HoldLadder"]),
    ("gl_camp_tent", ["Camp_Tent", "Camp_FireRing"]),
    ("gl_hold_hatches", ["GL_HoldHatch", "GL_HoldHatchNailed", "GL_SaltLantern", "GL_SaltRing"]),
    ("gl_hold_frame", ["GL_Rib", "GL_Knee", "GL_BeamStub", "GL_WallLantern", "GL_WallLanternDead", "GL_Porthole", "GL_HangingChain", "GL_Weed"]),
    ("gl_hold_gundeck", ["GL_Cannon", "GL_PowderKeg", "GL_Hammock", "GL_ShotPile"]),
    ("gl_hold_cargo", ["GL_Crate", "GL_Barrel", "GL_Sack", "GL_RopeCoil", "GL_RottenTimber", "GL_SunkenCrate", "GL_SkullBones"]),
    ("gl_hold_frights", ["GL_FrightPlank", "GL_CabinDoor", "GL_DeadSailor", "GL_GallowsRope", "GL_ChartPage", "GL_ShipsKey"]),
    ("gl_hold_gate", ["GL_GateBar", "GL_GateBeam", "GL_Padlock", "GL_Brazier", "GL_ChainLink", "GL_Shackle"]),
    ("gl_halls_chapel", ["GL_ChapelTable", "GL_Letter", "GL_WallHook", "GL_PowderCrates", "GL_CompassPlate", "GL_CompassPlate_Face"]),
    ("gl_halls_dead", ["GL_Shelves", "GL_ShelfJars", "GL_Coffin", "GL_BoneScatter", "GL_Capstan", "GL_MastStump"]),
    ("gl_halls_relics", ["GL_BoneThrone", "GL_RelicPedestal", "GL_HidingCabinet", "GL_CargoCrates", "GL_CargoBales"]),
    ("gl_halls_big", ["GL_ChapelRose", "GL_BranchStairs"]),
]

def render_deckhouse(path):
    """the whole deckhouse put together, from the deck side (the doorway)"""
    sc, cam = _setup_render((1600, 1000))
    coll = bpy.data.collections[COLL]
    for c in bpy.context.scene.collection.children: c.hide_render = c.name != COLL
    names = GROUPS["GL_Deckhouse"]
    saved = {o.name: (o.location.copy(), o.hide_render) for o in coll.objects}
    for o in coll.objects:
        o.hide_render = o.name not in names
        if o.name in names: o.location = (0, 0, 0)
    # the doorway faces Unity -x = Blender +x
    _look(cam, (0, 0, 1.4), (9.5, -5.5, 6.0), 30)
    w = sc.world.node_tree.nodes.get("Background"); w.inputs[0].default_value = (0.3, 0.31, 0.32, 1)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in coll.objects: o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False
    return path

def render_sheets(only=None):
    out = []
    for nm, lst in SHEETS:
        if only and nm not in only: continue
        out.append(render_row(lst, os.path.join(PREVIEWS, nm + ".png")))
    if not only or "gl_deckhouse" in only: out.append(render_deckhouse(os.path.join(PREVIEWS, "gl_deckhouse.png")))
    return out
