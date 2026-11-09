# The Crown Council's hall in the Capital's Keep (the interiors audit, the user, 2026-11-09). Its cutscene set (Chapter
# VI's opening in the Pit scene, Chapter VII's Wildwood and Chapter IX's Westlands) was built from Ashvale's
# church-stone kit and candlesticks and Kenney's column, table and banner. This is the hall's own set (CK_*): pale grey
# Keep granite with a dark dado, tall round-headed windows with leaded glass, fluted columns, the Crown's crimson and
# gold banners, a black-oak council table, a crown of candles, tall iron candlesticks.
# Same pivots and proportions as the pieces they replace, so the sets swap them in place:
#   CK_Wall, CK_WallWindow  = AVK_StoneWall(Window): town_kit.py's convention (x -1..1, y = 0 the outside face, +y
#                             in, 0.4 thick, a plinth down to -0.4, 3 m high); the hall shows their INNER face.
#   CK_FloorStone           = AVK_FloorStone (2 x 2, top at 0, 0.12 deep).
#   CK_Column (0.5 x 1.1), CK_Banner (cloth 0.48 out along -z), CK_Table (0.88 x 0.31 x 0.65)  = Kenney's, which the
#   sets scale x4, x3, x2.4.
#   CK_CandleCrown (1.56 wide, 1.33 high from the floor), CK_Candlestick (0.12 x 2.4, centred)  = the AV pieces.
# Runner: exec town_kit.py, vellmark_interiors.py, then this; build_all(); export_all(); render().
import bpy, math, os, random

CK_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\CrownKeep"
CK_PREV = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"

CK_PAL = {"Granite": (0.62, 0.62, 0.6), "GraniteLight": (0.74, 0.73, 0.7), "GraniteDark": (0.36, 0.36, 0.37), "Dado": (0.22, 0.2, 0.22),
          "Lead": (0.12, 0.12, 0.13), "GlassBlue": (0.3, 0.42, 0.62), "GlassGold": (0.78, 0.66, 0.32), "Crimson": (0.5, 0.08, 0.1),
          "Gold": (0.84, 0.66, 0.26), "BlackOak": (0.13, 0.09, 0.07), "Iron": (0.08, 0.08, 0.09), "Wax": (0.94, 0.9, 0.78),
          "Flame": (1.0, 0.66, 0.26), "Marble": (0.82, 0.8, 0.76), "MarbleDark": (0.3, 0.29, 0.3), "Velvet": (0.32, 0.05, 0.08)}

def ck_mat(name):
    full = "CK_" + name
    m = bpy.data.materials.get(full) or bpy.data.materials.new(full)
    m.use_nodes = True
    c = tuple(x ** 2.2 for x in CK_PAL[name]) + (1,)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = c
    b.inputs["Roughness"].default_value = 0.35 if name in ("Gold", "GlassBlue", "GlassGold", "Marble") else 0.8
    b.inputs["Metallic"].default_value = 0.7 if name == "Gold" else 0.0
    if name == "Flame": b.inputs["Emission Color"].default_value = c; b.inputs["Emission Strength"].default_value = 3.0
    m.diffuse_color = c
    return m

def ck_mats(): return {n: ck_mat(n) for n in CK_PAL}

# ------------------------------------------------------------------ walls and floor (town_kit.py's Piece)

def ck_wall(coll, M, window):
    p = Piece("CK", "WallWindow" if window else "Wall")
    H = 3.0; G = M["Granite"]
    wx0, wx1, wz0, wz1 = -0.42, 0.42, 0.9, 2.55
    if window:
        p.box(G, -1, wx0, 0.0, TH, 0, H); p.box(G, wx1, 1, 0.0, TH, 0, H)
        p.box(G, wx0, wx1, 0.0, TH, 0, wz0); p.box(G, wx0, wx1, 0.0, TH, wz1, H)
        # the round head: stepped voussoirs in the opening's top corners
        for s in (-1, 1):
            for k, (dx, dz) in enumerate(((0.0, 0.0), (0.1, 0.12), (0.2, 0.2))):
                p.box(M["GraniteLight"], s * (0.42 - dx) - (0.1 if s > 0 else 0), s * (0.42 - dx) + (0 if s > 0 else 0.1), -0.02, TH + 0.02, wz1 - 0.26 + dz, wz1)
        p.box(M["GlassBlue"], wx0, wx1, 0.14, 0.18, wz0, wz1)
        for x in (-0.14, 0.14): p.box(M["Lead"], x - 0.015, x + 0.015, 0.12, 0.2, wz0, wz1)
        for z in (wz0 + 0.55, wz0 + 1.1): p.box(M["Lead"], wx0, wx1, 0.12, 0.2, z - 0.015, z + 0.015)
        p.box(M["GlassGold"], -0.14, 0.14, 0.13, 0.19, wz1 - 0.4, wz1 - 0.15)
        p.box(M["GraniteDark"], wx0 - 0.08, wx1 + 0.08, -0.1, TH + 0.08, wz0 - 0.1, wz0)        # the sill, both faces
    else:
        p.box(G, -1, 1, 0.0, TH, 0, H)
    # ashlar coursing on both faces
    for face_y0, face_y1 in ((-0.02, 0.0), (TH, TH + 0.02)):
        for ci, z in enumerate((0.75, 1.5, 2.25)):
            if window and wz0 - 0.1 < z < wz1 + 0.02:            # not across the glass
                p.box(M["GraniteDark"], -1, wx0, face_y0, face_y1, z - 0.015, z + 0.015)
                p.box(M["GraniteDark"], wx1, 1, face_y0, face_y1, z - 0.015, z + 0.015)
            else:
                p.box(M["GraniteDark"], -1, 1, face_y0, face_y1, z - 0.015, z + 0.015)
    p.box(M["GraniteDark"], -1, 1, -0.14, TH + 0.04, -0.4, 0.35)                              # plinth (as the old)
    p.box(M["Dado"], -1, 1, TH, TH + 0.05, 0.0, 1.0)                                          # the dark dado inside
    p.box(M["Gold"], -1, 1, TH + 0.04, TH + 0.06, 1.0, 1.04)                                  # its gilt rail
    p.box(M["GraniteLight"], -1, 1, -0.06, TH + 0.06, H - 0.12, H)                           # a moulded cornice line
    return p.build(coll, bevel=0.0)

def ck_floor(coll, M):
    """2 x 2 m: a marble chequer of four slabs with a dark border joint"""
    p = Piece("CK", "FloorStone")
    p.box(M["MarbleDark"], -1, 1, -1, 1, -0.12, -0.02)
    for i, (x0, y0) in enumerate(((-1, -1), (0, -1), (-1, 0), (0, 0))):
        p.box(M["Marble"] if i in (0, 3) else M["GraniteLight"], x0 + 0.02, x0 + 0.98, y0 + 0.02, y0 + 0.98, -0.12, 0.0)
    return p.build(coll, bevel=0.0)

# ------------------------------------------------------------------ furniture (vellmark_interiors.py's P, Unity coordinates)

def ck_column(p, X):
    """0.5 x 1.1 (scaled x4 in the hall): a fluted column on a square base, a gilt-banded capital"""
    p.box(X["GraniteDark"], V(0, 0.04, 0), (0.5, 0.08, 0.5), bev=0.01)
    p.cyl(X["GraniteLight"], V(0, 0.08, 0), 0.2, 0.05, n=16)
    p.cyl(X["Granite"], V(0, 0.13, 0), 0.16, 0.82, n=16, r2=0.15)
    for k in range(12):
        a = 2 * math.pi * k / 12
        p.box(X["GraniteDark"], V(math.cos(a) * 0.155, 0.54, math.sin(a) * 0.155), (0.012, 0.78, 0.012))
    p.cyl(X["Gold"], V(0, 0.95, 0), 0.165, 0.02, n=16)
    p.cyl(X["GraniteLight"], V(0, 0.97, 0), 0.16, 0.06, n=16, r2=0.22)
    p.box(X["GraniteLight"], V(0, 1.07, 0), (0.5, 0.06, 0.5), bev=0.01)

def ck_banner(p, X):
    """the Crown's banner (cloth 0.6 x 0.65, hung 0.48 out from the wall): crimson, a gold crown, a gold fringe"""
    z = -0.48
    p.rod(X["Iron"], V(-0.3, 0.87, z), V(0.3, 0.87, z), 0.014, 6)
    for sx in (-1, 1): p.ball(X["Gold"], V(sx * 0.31, 0.87, z), 0.024, sub=0)
    p.prism(X["Crimson"], [(-0.27, 0.86), (0.27, 0.86), (0.27, 0.3), (0.0, 0.22), (-0.27, 0.3)], 0.02, Matrix_T(V(0, 0, z)))
    p.prism(X["Gold"], [(-0.27, 0.33), (0.27, 0.33), (0.27, 0.3), (0.0, 0.22), (-0.27, 0.3)], 0.024, Matrix_T(V(0, 0, z)))
    for side in (1, -1):                                                                            # the crown, on both faces
        c = V(0, 0.6, z + side * 0.013)
        p.box(X["Gold"], c, (0.22, 0.05, 0.006))
        for k in range(3): p.prism(X["Gold"], [(-0.03, 0.0), (0.03, 0.0), (0.0, 0.09)], 0.006, Matrix_T(c + V(-0.08 + k * 0.08, 0.025, 0)))
    for sx in (-1, 1): p.box(X["Gold"], V(sx * 0.27, 0.58, z), (0.012, 0.56, 0.024))
    p.rod(X["Iron"], V(0, 0.87, z), V(0, 0.87, 0.0), 0.01, 4)

def ck_table(p, X):
    """the council table (0.88 x 0.31 x 0.65; the hall puts two end to end at x2.4): black oak, a crimson runner, gilt"""
    w, h, d = 0.88, 0.31, 0.65
    p.box(X["BlackOak"], V(0, h - 0.02, 0), (w, 0.04, d), bev=0.006)
    p.box(X["Gold"], V(0, h - 0.04, 0), (w + 0.006, 0.008, d + 0.006))
    p.box(X["Velvet"], V(0, h + 0.001, 0), (w, 0.004, 0.22))
    for sx in (-1, 1):
        p.box(X["BlackOak"], V(sx * (w / 2 - 0.08), (h - 0.04) / 2, 0), (0.08, h - 0.04, d - 0.12))
        p.box(X["BlackOak"], V(sx * (w / 2 - 0.08), 0.02, 0), (0.12, 0.04, d - 0.06), bev=0.006)
    p.box(X["BlackOak"], V(0, 0.08, 0), (w - 0.2, 0.03, 0.04))

def ck_candle_crown(p, X):
    """a crown of candles for the table (1.56 wide, 1.33 high): a gold ring on four legs, eight candles, a crown finial"""
    R_ = 0.7
    p.torus(X["Gold"], V(0, 0.3, 0), R_, 0.025, n=24, k=5)
    for k in range(4):
        a = math.radians(45 + k * 90)
        p.rod(X["Gold"], V(math.cos(a) * R_, 0.3, math.sin(a) * R_), V(math.cos(a) * (R_ + 0.04), 0.0, math.sin(a) * (R_ + 0.04)), 0.02, 5)
        p.ball(X["Gold"], V(math.cos(a) * (R_ + 0.04), 0.01, math.sin(a) * (R_ + 0.04)), 0.03, sub=0)
        p.rod(X["Gold"], V(math.cos(a) * R_, 0.3, math.sin(a) * R_), V(0, 0.8, 0), 0.012, 4)
    for k in range(8):
        a = 2 * math.pi * k / 8
        q = V(math.cos(a) * R_, 0.32, math.sin(a) * R_)
        p.cyl(X["Gold"], q, 0.04, 0.03, n=8)
        p.cyl(X["Wax"], q + V(0, 0.03, 0), 0.025, 0.2, n=6)
        p.cyl(X["Flame"], q + V(0, 0.24, 0), 0.015, 0.06, n=5, r2=0.0)
    p.cyl(X["Gold"], V(0, 0.8, 0), 0.03, 0.25, n=8)
    p.cyl(X["Gold"], V(0, 1.05, 0), 0.12, 0.08, n=10, r2=0.14)
    for k in range(5):
        a = 2 * math.pi * k / 5
        p.cyl(X["Gold"], V(math.cos(a) * 0.12, 1.13, math.sin(a) * 0.12), 0.02, 0.18, n=5, r2=0.0)
    p.ball(X["Crimson"], V(0, 1.17, 0), 0.05, sub=1)

def ck_candlestick(p, X):
    """a tall iron candlestick (0.12 x 2.4, centred): a tripod foot, a twisted shaft, a drip pan and a thick candle"""
    b = -1.2
    for k in range(3):
        a = math.radians(90 + k * 120)
        p.rod(X["Iron"], V(0, b + 0.12, 0), V(math.cos(a) * 0.06, b, math.sin(a) * 0.06), 0.012, 4)
    p.cyl(X["Iron"], V(0, b + 0.1, 0), 0.015, 1.8, n=6)
    for k in range(6): p.torus(X["Iron"], V(0, b + 0.35 + k * 0.28, 0), 0.02, 0.006, n=6, k=3)
    p.cyl(X["Gold"], V(0, b + 1.9, 0), 0.06, 0.02, n=10, r2=0.05)
    p.cyl(X["Wax"], V(0, b + 1.92, 0), 0.035, 0.38, n=8)
    p.cyl(X["Flame"], V(0, b + 2.3, 0), 0.018, 0.1, n=5, r2=0.0)

def Matrix_T(c):
    from mathutils import Matrix
    return Matrix.Translation(Vector(c))

FURN = [("CK_Column", ck_column), ("CK_Banner", ck_banner), ("CK_Table", ck_table), ("CK_CandleCrown", ck_candle_crown), ("CK_Candlestick", ck_candlestick)]

def build_all():
    M = ck_mats()
    ck = kit_collection("CK_Kit")
    kit = [ck_wall(ck, M, False), ck_wall(ck, M, True), ck_floor(ck, M)]
    cf = collection("CK_Furniture"); furn = []
    for i, (n, fn) in enumerate(FURN):
        p = P(n); fn(p, M); ob = p.build(cf); ob.location = (i * -3.0, 20.0, 0); furn.append(ob)
    return kit, furn

def export_all(kit, furn):
    os.makedirs(CK_OUT, exist_ok=True)
    for ob in kit:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(CK_OUT, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep
    for ob in furn:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(CK_OUT, ob.name + ".fbx")); ob.location = keep
