# Grandmother's chest (Chapter 0; the interiors audit, the user, 2026-11-25). The cellar's chest was the dungeons' shared
# Kenney chest (KitProps "Chest"). This is the homestead's own: an old painted dowry chest, faded green-blue boards with
# folk flowers on the front, a domed lid, hand-forged iron corners and straps, a heavy lock plate, worn feet.
# Unity coordinates (vellmark_interiors.py's P), origin on the floor at its middle, front toward +z.
# Out: Art/Props/Homestead/HS_GranChest.fbx (the swap fits it into the old chest's bounds).
import math, os

HS_OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Homestead"

def hs_mat(name, srgb, rough=0.85, metal=0.0):
    full = "HS_" + name
    m = bpy.data.materials.get(full) or bpy.data.materials.new(full)
    m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = lin + (1,)
    return m

def gran_chest(p, X):
    w, d, h = 1.1, 0.7, 0.55
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["wood_dark"], V(sx * (w / 2 - 0.08), 0.04, sz * (d / 2 - 0.08)), (0.12, 0.08, 0.12), bev=0.01)
    p.box(X["paint"], V(0, 0.08 + h / 2, 0), (w, h, d), bev=0.012)
    for k in range(4): p.box(X["paint_dark"], V(0, 0.08 + 0.06 + k * 0.14, d / 2 + 0.002), (w - 0.02, 0.01, 0.004))   # board seams
    p.cyl(X["paint"], V(-w / 2, 0.08 + h, 0), d / 2, w, n=12, rot=R(0, 0, -90))                                      # domed lid
    p.box(X["paint"], V(0, 0.08 + h + 0.01, 0), (w, 0.02, d))
    # folk flowers on the front panel
    for cx in (-0.3, 0.3):
        c = V(cx, 0.08 + h * 0.52, d / 2 + 0.006)
        for k in range(6):
            a = 2 * math.pi * k / 6
            p.ball(X["petal"], c + V(math.cos(a) * 0.045, math.sin(a) * 0.045, 0), (0.03, 0.03, 0.006), sub=0)
        p.ball(X["gold"], c, (0.022, 0.022, 0.007), sub=0)
        for s in (-1, 1): p.box(X["leaf"], c + V(s * 0.09, -0.06, 0), (0.07, 0.025, 0.004), rot=R(0, 0, s * 30))
    # iron corners, straps over the lid, the lock plate and hasp
    for sx in (-1, 1):
        for sz in (-1, 1): p.box(X["iron"], V(sx * (w / 2 - 0.02), 0.08 + h / 2, sz * (d / 2 - 0.02)), (0.06, h + 0.02, 0.06))
        p.torus(X["iron"], V(sx * 0.4, 0.08 + h, 0), d / 2 + 0.01, 0.012, n=14, k=4, rot=R(0, 0, 90))
    p.box(X["iron"], V(0, 0.08 + h * 0.72, d / 2 + 0.015), (0.16, 0.18, 0.02), bev=0.005)
    p.box(X["iron"], V(0, 0.08 + h + 0.05, d / 2 + 0.02), (0.05, 0.14, 0.015))
    p.ball(X["gold"], V(0, 0.08 + h * 0.68, d / 2 + 0.03), (0.018, 0.026, 0.01), sub=0)                              # keyhole escutcheon
    for sx in (-1, 1): p.torus(X["iron"], V(sx * (w / 2 + 0.01), 0.08 + h * 0.65, 0), 0.05, 0.01, n=10, k=4, rot=R(0, 0, 90) @ R(90))   # side handles

def build_chest():
    X = {"wood_dark": hs_mat("ChestFoot", (0.3, 0.2, 0.12)), "paint": hs_mat("ChestPaint", (0.32, 0.45, 0.44)),
         "paint_dark": hs_mat("ChestSeam", (0.2, 0.28, 0.28)), "petal": hs_mat("ChestPetal", (0.72, 0.28, 0.22)),
         "leaf": hs_mat("ChestLeaf", (0.4, 0.5, 0.25)), "gold": hs_mat("ChestBrass", (0.75, 0.58, 0.28), 0.4, 0.7),
         "iron": hs_mat("ChestIron", (0.14, 0.14, 0.15), 0.5, 0.6)}
    coll = collection("HS_Chest")
    p = P("HS_GranChest"); gran_chest(p, X); ob = p.build(coll)
    return ob

def export_chest(ob):
    export_fbx([ob], os.path.join(HS_OUT, ob.name + ".fbx"))
