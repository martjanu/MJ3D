# Saltreach's own pieces for the interiors audit (Chapter III; backlog 1, 2026-11-09).
# 1. Sea-stone walls: the warehouses and the sea chapel were built with Ashvale's church-stone kit (AVK_StoneWall,
#    AVK_StoneWallWindow, AVK_StoneWallFill, AVK_GableStone). These are Saltreach's own, in the same piece
#    conventions as town_kit.py (X along the wall -1..1, Y = 0 the outside face, +Y inward, Z up, 0.4 thick, plaster
#    inside, 3 m a storey), so they drop in at the same transforms: rough harbour rubble in blue-grey sea stone, a dark
#    salt-stained plinth, and Saltreach's square window with trim and teal shutters.
# 2. The Town Hall's furniture, until now plain boxes: a long council table, long benches, a driftwood notice board and
#    the notices pinned to it. Saltreach's furniture materials (SRF_*), Unity coordinates (vellmark_interiors.py's P),
#    origin on the floor at the middle, front toward Unity +z.
# Run headless:  blender -b --factory-startup -P <runner>  (the runner execs town_kit.py, vellmark_interiors.py, this)
import bpy, math, os, random

KIT_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Saltreach\Kit"
FURN_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Saltreach\Furniture"
PREVIEWS = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"

# ------------------------------------------------------------------ 1. sea-stone walls (town_kit.py's Piece)

def _sea_palette():
    PALETTES["SRK"].update({"SeaStone": (0.33, 0.36, 0.37), "SeaStoneLight": (0.42, 0.45, 0.45), "SeaStoneDark": (0.20, 0.22, 0.23), "Salt": (0.62, 0.63, 0.6)})
    return {n: material("SRK", n) for n in PALETTES["SRK"]}

def _rubble(p, M, z0, z1, hole=None, seed=1):
    """courses of rough blocks proud of the outside face, leaving the window hole (x0, x1, z0, z1)"""
    rng = random.Random(seed)
    z = z0; row = 0
    while z < z1 - 0.05:
        h = min(rng.uniform(0.3, 0.42), z1 - z)
        x = -1.0
        while x < 0.98:
            w = min(rng.uniform(0.32, 0.6) if not (row % 2 and x == -1.0) else 0.2, 1.0 - x)
            cx0, cx1 = x + 0.02, x + w - 0.02
            inside = hole and not (cx1 <= hole[0] or cx0 >= hole[1] or z + h <= hole[2] or z >= hole[3])
            if not inside and cx1 - cx0 > 0.06:
                mat = M[rng.choice(("SeaStone", "SeaStone", "SeaStoneLight", "SeaStoneDark"))]
                p.box(mat, cx0, cx1, -0.05 + rng.uniform(0, 0.02), 0.0, z + 0.02, z + h - 0.02)
            x += w
        z += h; row += 1

def srk_stone_wall(coll, M, kind):
    p = Piece("SRK", "StoneWall" + ("Window" if kind == "window" else ""))
    H = 3.0; S = M["SeaStone"]
    win = kind == "window"
    wx0, wx1, wz0, wz1 = -0.5, 0.5, 1.0, 2.25
    if win:
        p.box(S, -1, wx0, 0.0, TH, 0, H); p.box(S, wx1, 1, 0.0, TH, 0, H)
        p.box(S, wx0, wx1, 0.0, TH, 0, wz0); p.box(S, wx0, wx1, 0.0, TH, wz1, H)
    else:
        p.box(S, -1, 1, 0.0, TH, 0, H)
    _rubble(p, M, 0.35, H, (wx0 - 0.12, wx1 + 0.12, wz0 - 0.1, wz1 + 0.12) if win else None, seed=7 if win else 3)
    p.box(M["SeaStoneDark"], -1, 1, -0.14, TH, -0.4, 0.35)                     # plinth (the same envelope as the old)
    p.box(M["Salt"], -1, 1, -0.145, -0.13, 0.1, 0.18)                           # the tide line of salt on it
    inner_face(p, M, -1, 1, 0, H)
    if win:
        window(p, M, 0.0, wz0, wx1 - wx0, wz1 - wz0, "shutters")
    return p.build(coll, bevel=0.0)

def srk_stone_fill(coll, M):
    p = Piece("SRK", "StoneWallFill")
    p.box(M["SeaStone"], -1, 1, 0.0, TH, 0.0, 3.0)
    _rubble(p, M, 0.0, 3.0, None, seed=11)
    inner_face(p, M, -1, 1, 0, 3.0)
    return p.build(coll, bevel=0.0)

def build_stone(coll):
    M = _sea_palette()
    out = [srk_stone_wall(coll, M, "plain"), srk_stone_wall(coll, M, "window"), srk_stone_fill(coll, M)]
    out.append(gable(coll, "SRK", M, "GableStone", M["SeaStone"]))
    return out

def export_stone(objs):
    for ob in objs:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(KIT_OUT, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep

# ------------------------------------------------------------------ 2. the Town Hall's furniture (vellmark_interiors.py's P)

def srf(name, srgb, rough=0.85, metal=0.0):
    full = "SRF_" + name
    m = bpy.data.materials.get(full) or bpy.data.materials.new(full)
    m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = lin + (1,)
    return m

def srf_mats():
    # the same names as the Saltreach furniture already in the game (the import remaps onto those materials)
    return {"Wood": srf("Wood", (0.5, 0.42, 0.33)), "DarkWood": srf("DarkWood", (0.28, 0.22, 0.17)), "PaleWood": srf("PaleWood", (0.68, 0.62, 0.52)),
            "Iron": srf("Iron", (0.15, 0.15, 0.16), 0.5, 0.6), "Brass": srf("Brass", (0.72, 0.56, 0.28), 0.4, 0.7), "Paper": srf("Paper", (0.9, 0.86, 0.74)),
            "Ink": srf("Ink", (0.1, 0.1, 0.12)), "Rope": srf("Rope", (0.62, 0.53, 0.36)), "PaintSea": srf("PaintSea", (0.18, 0.36, 0.42)),
            "Sack": srf("Sack", (0.6, 0.5, 0.36)), "Slate": srf("Slate", (0.2, 0.22, 0.24))}

def _planks(p, m, c, w, d, t, n, alt=None):
    for i in range(n):
        p.box(alt if (alt and i % 2) else m, c + V(0, 0, -d / 2 + (i + 0.5) * d / n), (w, t, d / n - 0.012), bev=0.008)

def long_table(p, X):
    """the council table (5 x 1.4, 0.9 high): driftwood planks on three trestles, a sea-blue runner, the clerk's things"""
    L, D, H = 5.0, 1.4, 0.9
    _planks(p, X["Wood"], V(0, H - 0.04, 0), L, D, 0.08, 5, alt=X["PaleWood"])
    for x in (-L / 2 + 0.45, 0.0, L / 2 - 0.45):
        p.box(X["DarkWood"], V(x, (H - 0.08) / 2, 0), (0.12, H - 0.08, 0.14))
        p.box(X["DarkWood"], V(x, 0.05, 0), (0.16, 0.1, D - 0.2), bev=0.02)
        p.box(X["DarkWood"], V(x, H - 0.13, 0), (0.12, 0.1, D - 0.3))
    p.box(X["DarkWood"], V(0, 0.35, 0), (L - 0.9, 0.08, 0.08))
    p.box(X["PaintSea"], V(0, H + 0.002, 0), (L - 0.6, 0.008, 0.45))
    for k, x in enumerate((-1.6, -0.4, 1.0)):
        p.box(X["Paper"], V(x, H + 0.01, 0.42), (0.24, 0.006, 0.32), rot=R(10 * (k - 1)))
    p.cyl(X["Ink"], V(1.35, H, 0.4), 0.04, 0.07, n=8); p.rod(X["Paper"], V(1.35, H + 0.07, 0.4), V(1.45, H + 0.26, 0.36), 0.008, 4)
    p.box(X["Brass"], V(-2.0, H + 0.01, -0.3), (0.3, 0.02, 0.2)); p.cyl(X["Brass"], V(-2.0, H + 0.02, -0.3), 0.012, 0.25, n=6)

def long_bench(p, X):
    """a long council bench (4.6 x 0.5, 0.5 high): two planks on four legs, rope-lashed joints"""
    L, D, H = 4.6, 0.5, 0.5
    _planks(p, X["Wood"], V(0, H - 0.03, 0), L, D, 0.06, 2, alt=X["PaleWood"])
    for x in (-L / 2 + 0.25, -L / 6, L / 6, L / 2 - 0.25):
        p.box(X["DarkWood"], V(x, (H - 0.06) / 2, 0), (0.1, H - 0.06, D - 0.1))
        p.box(X["Rope"], V(x, H - 0.1, 0), (0.12, 0.04, D - 0.06))

def notice_board(p, X):
    """the harbour notice board (2.6 x 1.6, 0.12 thick; faces +z): weathered planks in a driftwood frame, a tide table"""
    W, H, T = 2.6, 1.6, 0.12
    for i in range(6):
        p.box(X["PaleWood"] if i % 2 else X["Wood"], V(-W / 2 + 0.1 + (i + 0.5) * (W - 0.2) / 6, H / 2, 0), ((W - 0.2) / 6 - 0.01, H - 0.2, T * 0.5))
    for sx in (-1, 1): p.box(X["DarkWood"], V(sx * (W / 2 - 0.05), H / 2, 0.01), (0.1, H, T), bev=0.015)
    for y in (0.05, H - 0.05): p.box(X["DarkWood"], V(0, y, 0.01), (W, 0.1, T), bev=0.015)
    for sx in (-1, 1):
        for y in (0.05, H - 0.05): p.ball(X["Rope"], V(sx * (W / 2 - 0.05), y, T / 2 + 0.02), (0.07, 0.07, 0.03), sub=1)
    p.box(X["Slate"], V(W / 2 - 0.45, H - 0.38, T / 2 + 0.01), (0.6, 0.4, 0.02))           # the tide table
    for k in range(4): p.box(X["Paper"], V(W / 2 - 0.45, H - 0.25 - k * 0.08, T / 2 + 0.025), (0.45, 0.015, 0.004))

def notice(p, X):
    """one notice (0.32 x 0.42; faces +z): a sheet with lines of ink and a nail at the top"""
    p.box(X["Paper"], V(0, 0.21, 0), (0.32, 0.42, 0.01))
    p.box(X["Ink"], V(0, 0.35, 0.006), (0.2, 0.03, 0.003))
    for k in range(5): p.box(X["Ink"], V(-0.02 + (k % 2) * 0.02, 0.27 - k * 0.045, 0.006), (0.24 - (k % 3) * 0.04, 0.012, 0.003))
    p.ball(X["Iron"], V(0, 0.39, 0.012), (0.015, 0.015, 0.01), sub=0)

FURN = [("SR_LongTable", long_table), ("SR_LongBench", long_bench), ("SR_NoticeBoard", notice_board), ("SR_Notice", notice)]

def build_furn(coll):
    X = srf_mats(); out = []
    for i, (name, fn) in enumerate(FURN):
        p = P(name); fn(p, X); ob = p.build(coll); ob.location = (i * -6.0, 6.0, 0); out.append(ob)
    return out

def export_furn(objs):
    for ob in objs:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(FURN_OUT, ob.name + ".fbx"))
        ob.location = keep

# ------------------------------------------------------------------ previews

def render_set(objs, path, lens=35):
    sc, cam = _setup_render((1600, 900))
    for c in bpy.context.scene.collection.children: c.hide_render = True
    coll = objs[0].users_collection[0]; coll.hide_render = False
    saved = {o.name: (o.location.copy(), o.hide_render) for o in coll.objects}
    for o in coll.objects: o.hide_render = o not in objs
    x = 0.0; widths = [max(o.dimensions.x, 0.5) for o in objs]; total = sum(widths) + 0.6 * (len(objs) - 1); x = -total / 2
    hmax = max(o.dimensions.z for o in objs)
    for o, w in zip(objs, widths): o.location = (x + w / 2, 0, 0); x += w + 0.6
    span = max(total, hmax * 1.8)
    # the walls' outside faces Blender -Y (town_kit) and the furniture's fronts too: look from -Y
    _look(cam, (0, 0, hmax * 0.4), (-span * 0.15, -span * 1.0 - 0.8, span * 0.35 + hmax * 0.5), lens)
    bg = sc.world.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.32, 0.3, 0.28, 1)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in coll.objects: o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False
    return path
