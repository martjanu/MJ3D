# Dungeon stairways set into the wall (2026-10-27, user's request: no more loose stairs in the middle of a room).
# Each piece fills one wall cell (2 x 2 m) and opens to the room on its front (-Y in Blender = +Z in Unity); its
# origin is the cell's centre at floor level. Heights are authored for a 3 m wall; the game scales them to the
# dungeon's wall height. Slot "DG_Main" takes the dungeon's own wall material in the game (stone in the caves,
# sandstone in the temple, planks in the galeon's hold), so faces get box-projected UVs (0.5 per metre).
#   DG_StairwayUp    stone arch, steps climbing into darkness
#   DG_StairwayDown  stone arch, steps going down into darkness
#   DG_HoldLadderUp  timber frame, a ladder up the back to a dark hatch in the ceiling (the galleon's hold)
#   DG_HoldStairsDown timber frame, a companionway down into the dark (the galleon's hold)
# Run in Blender: exec(open(path).read()); build_all(); export_all(folder)
import bpy, bmesh, math
from mathutils import Vector

H = 3.0                     # authored wall height
W = 1.0                     # half the cell
OPEN = 0.72                 # half the opening's width

def mat(name, c, rough=0.85, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit: b.inputs["Emission Color"].default_value = tuple(emit) + (1,); b.inputs["Emission Strength"].default_value = 2.0
    m.diffuse_color = tuple(c) + (1,)
    return m

class P:
    def __init__(s, name, main):
        s.name, s.bm, s.mats = name, bmesh.new(), [main]
    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def tag(s, vs, m):
        k = s.mi(m)
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k
    def box(s, m, x0, x1, y0, y1, z0, z1):
        r = bmesh.ops.create_cube(s.bm, size=1.0)
        for v in r["verts"]:
            v.co = Vector(((x0 + x1) / 2 + v.co.x * (x1 - x0), (y0 + y1) / 2 + v.co.y * (y1 - y0), (z0 + z1) / 2 + v.co.z * (z1 - z0)))
        s.tag(r["verts"], m); return r["verts"]
    def prism(s, m, pts, y0, y1):
        """an outline in the x-z plane extruded along y"""
        bm = s.bm
        a = [bm.verts.new((x, y0, z)) for (x, z) in pts]; b = [bm.verts.new((x, y1, z)) for (x, z) in pts]
        bm.faces.new(a); bm.faces.new(b[::-1])
        for k in range(len(pts)):
            j = (k + 1) % len(pts); bm.faces.new((a[k], b[k], b[j], a[j]))
        s.tag(a + b, m)
    def build(s, coll):
        bmesh.ops.triangulate(s.bm, faces=[f for f in s.bm.faces if len(f.verts) > 4])
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        uv = s.bm.loops.layers.uv.new("UVMap")
        for f in s.bm.faces:                       # box projection, 0.5 per metre
            n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for l in f.loops:
                c = l.vert.co
                l[uv].uv = (c.y * 0.5, c.z * 0.5) if ax == 0 else (c.x * 0.5, c.z * 0.5) if ax == 1 else (c.x * 0.5, c.y * 0.5)
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(m)
        ob = bpy.data.objects.new(s.name, me); coll.objects.link(ob)
        return ob

def mats():
    return {"main": mat("DG_Main", (0.42, 0.40, 0.37)), "void": mat("DG_Void", (0.005, 0.005, 0.006), 1.0),
            "dusk": mat("DG_Dusk", (0.05, 0.05, 0.055), 1.0), "iron": mat("DG_Iron", (0.07, 0.07, 0.075), 0.45, 0.6),
            "wood": mat("DG_Wood", (0.24, 0.17, 0.11)), "flame": mat("DG_Flame", (1.0, 0.62, 0.25), 0.5, 0.0, (1.0, 0.55, 0.2))}

def arch_front(p, X, spring=1.95):
    """the stone front: two jambs, the spandrel above a round arch, a ring of arch stones and a keystone"""
    yf0, yf1 = -W - 0.06, -W + 0.32
    pts = [(W, H), (-W, H), (-W, spring), (-OPEN, spring)]
    for k in range(1, 12):
        a = math.pi - math.pi * k / 12
        pts.append((math.cos(a) * OPEN, spring + math.sin(a) * OPEN))
    pts += [(OPEN, spring), (W, spring)]
    p.prism(X["main"], pts, yf0, yf1)
    for s in (-1, 1):
        x0, x1 = sorted((s * OPEN, s * W)); p.box(X["main"], x0, x1, yf0, yf1, 0.0, spring)
        # a plinth at the jamb's foot and an impost where the arch springs
        p.box(X["main"], x0 - 0.03, x1 + 0.03, yf0 - 0.05, yf1, 0.0, 0.22)
        p.box(X["main"], x0 - 0.02, x1 + 0.02, yf0 - 0.05, yf1, spring - 0.1, spring)
    for k in range(9):                              # arch stones, standing a little proud
        a0 = math.pi * k / 9 + 0.02; a1 = math.pi * (k + 1) / 9 - 0.02
        r0, r1 = OPEN, OPEN + 0.24
        pts = [(math.cos(a0) * r0, spring + math.sin(a0) * r0), (math.cos(a0) * r1, spring + math.sin(a0) * r1),
               (math.cos(a1) * r1, spring + math.sin(a1) * r1), (math.cos(a1) * r0, spring + math.sin(a1) * r0)]
        p.prism(X["main"], pts[::-1], yf0 - 0.07, yf0 + 0.05)
    p.box(X["main"], -0.13, 0.13, yf0 - 0.1, yf0 + 0.05, spring + OPEN - 0.05, spring + OPEN + 0.32)
    # an iron sconce on the right jamb (the game hangs its light here)
    p.box(X["iron"], 0.8, 0.9, yf0 - 0.22, yf0, 1.55, 1.62); p.box(X["iron"], 0.8, 0.9, yf0 - 0.26, yf0 - 0.16, 1.62, 1.8)
    p.box(X["flame"], 0.82, 0.88, yf0 - 0.24, yf0 - 0.18, 1.8, 1.92)

def niche_sides(p, X, z0, z1):
    for s in (-1, 1):
        x0, x1 = sorted((s * OPEN, s * W)); p.box(X["main"], x0, x1, -W + 0.3, W, z0, z1)

def stairway_up(c, X):
    p = P("DG_StairwayUp", X["main"])
    arch_front(p, X)
    niche_sides(p, X, 0.0, H)
    n, rise = 8, 0.29
    depth = 2 * W / n
    for i in range(n):                              # the steps, solid to the floor, climbing away from the room
        y0 = -W - 0.02 + i * depth
        p.box(X["main"], -OPEN, OPEN, y0, W, 0.0, (i + 1) * rise)
    # the stair's ceiling slopes up with it; behind the third step everything goes dark
    p.box(X["main"], -OPEN, OPEN, -W + 0.3, W, 2.65, H)
    p.box(X["dusk"], -OPEN, OPEN, -0.1, W, 1.25, 2.65)
    p.box(X["void"], -OPEN, OPEN, 0.35, W - 0.02, 1.6, 2.65)
    return p.build(c)

def stairway_down(c, X):
    p = P("DG_StairwayDown", X["main"])
    arch_front(p, X)
    niche_sides(p, X, -2.4, H)
    n, rise = 8, 0.29
    depth = 2 * W / n
    for i in range(n):                              # the steps going down, each a block under its tread
        y0 = -W - 0.02 + i * depth
        p.box(X["main"], -OPEN, OPEN, y0, y0 + depth + 0.01, -2.4, -i * rise)
    p.box(X["main"], -OPEN, OPEN, -W + 0.3, W, 2.65, H)      # the niche's ceiling
    p.box(X["dusk"], -OPEN, OPEN, -0.05, W, -2.4, 2.65)      # the far wall fades out...
    p.box(X["void"], -OPEN, OPEN, 0.4, W - 0.02, -2.4, 1.4)  # ...into the dark the steps go down into
    return p.build(c)

def timber_front(p, X):
    yf0, yf1 = -W - 0.08, -W + 0.2
    for s in (-1, 1):
        x0, x1 = sorted((s * (OPEN - 0.02), s * W)); p.box(X["wood"], x0, x1, yf0, yf1, 0.0, H)
        x0, x1 = sorted((s * (OPEN - 0.14), s * (OPEN - 0.02))); p.box(X["wood"], x0, x1, yf0 - 0.04, yf1, 0.0, 2.45)   # the posts
    p.box(X["wood"], -W, W, yf0 - 0.06, yf1, 2.45, 2.75)      # the lintel beam
    p.box(X["wood"], -W, W, yf0, yf1, 2.75, H)
    for x in (-0.55, 0.55):                                   # iron straps on the beam
        p.box(X["iron"], x - 0.04, x + 0.04, yf0 - 0.08, yf0 - 0.05, 2.45, 2.75)

def hold_ladder_up(c, X):
    p = P("DG_HoldLadderUp", X["main"])
    timber_front(p, X)
    niche_sides(p, X, 0.0, H)
    p.box(X["main"], -OPEN, OPEN, W - 0.12, W, 0.0, H)        # the back planking
    p.box(X["wood"], -OPEN, OPEN, -W - 0.02, W, -0.08, 0.0)    # the niche's deck
    # the ceiling, with the hatch: a dark square at the back
    p.box(X["main"], -OPEN, OPEN, -W + 0.2, 0.05, 2.75, H)
    p.box(X["wood"], -OPEN, OPEN, 0.05, 0.2, 2.6, H)          # the hatch coaming
    p.box(X["void"], -OPEN + 0.08, OPEN - 0.08, 0.2, W - 0.12, 2.7, H)
    # the ladder, leaning up the back into the hatch
    lean = 0.28
    for s in (-1, 1):
        x = s * 0.33
        bm = p.bm; r = bmesh.ops.create_cube(bm, size=1.0)
        for v in r["verts"]:
            t = v.co.z + 0.5                                   # 0 at the foot, 1 at the top
            v.co = Vector((x + v.co.x * 0.07, 0.15 + lean * t + v.co.y * 0.08, t * 3.05))
        p.tag(r["verts"], X["wood"])
    for i in range(9):
        z = 0.3 + i * 0.32; y = 0.15 + lean * (z / 3.05)
        p.box(X["wood"], -0.33, 0.33, y - 0.03, y + 0.03, z - 0.03, z + 0.03)
    p.box(X["dusk"], -OPEN, OPEN, 0.55, W - 0.12, 1.6, 2.7)   # the back darkens toward the hatch
    return p.build(c)

def hold_stairs_down(c, X):
    p = P("DG_HoldStairsDown", X["main"])
    timber_front(p, X)
    niche_sides(p, X, -2.4, H)
    p.box(X["main"], -OPEN, OPEN, -W + 0.2, W, 2.75, H)
    n, rise = 7, 0.33
    depth = 2 * W / n
    for i in range(n):                                         # open treads on two stringers, going down
        y0 = -W - 0.02 + i * depth; z = -i * rise
        p.box(X["wood"], -OPEN + 0.08, OPEN - 0.08, y0, y0 + depth * 0.85, z - 0.07, z)
    for s in (-1, 1):
        x = s * (OPEN - 0.06)
        bm = p.bm; r = bmesh.ops.create_cube(bm, size=1.0)
        for v in r["verts"]:
            t = v.co.y + 0.5
            v.co = Vector((x + v.co.x * 0.1, -W + 0.1 + t * (2 * W - 0.15), 0.05 - t * 2.4 + v.co.z * 0.3))
        p.tag(r["verts"], X["wood"])
    p.box(X["dusk"], -OPEN, OPEN, -0.2, W, -2.4, 2.75)
    p.box(X["void"], -OPEN, OPEN, 0.3, W - 0.02, -2.4, 1.2)
    p.box(X["void"], -OPEN + 0.1, OPEN - 0.1, -W + 0.15, W - 0.02, -2.42, -2.36)   # the dark below the treads
    return p.build(c)

BUILDERS = [stairway_up, stairway_down, hold_ladder_up, hold_stairs_down]

def build_all():
    c = bpy.data.collections.get("Stairways") or bpy.data.collections.new("Stairways")
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    X = mats(); out = []
    for i, fn in enumerate(BUILDERS):
        ob = fn(c, X); ob.location = (i * 3.5, 0, 0); out.append(ob.name)
    return out

def export_all(folder):
    import os
    os.makedirs(folder, exist_ok=True); done = []
    for ob in bpy.data.collections["Stairways"].objects:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep; done.append(ob.name)
    return done
