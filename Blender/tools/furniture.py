# Saltreach furniture (2026-10-27): the 37 pieces CoastBuilder.Furniture.cs places (SR_Bed ... SR_Painting), modelled
# from the layout of their graybox stand-ins (sr_furniture_standins.json, exported from Unity: every box, cylinder and
# ball with its position, rotation, size and colour) so footprints, heights and collider boxes stay exactly as the
# game planned them. Boxes become bevelled solids, wide wooden boards become planks with seams, cylinders become
# 12-sided turned posts, balls become smooth spheres. Exported to Art/Saltreach/Furniture/<name>.fbx, where
# CoastBuilder.Place already looks for them.
# Run in Blender: exec(open(path).read()); build_all(json_path)
import bpy, bmesh, json, math
from mathutils import Vector, Matrix, Quaternion

# Unity (x, y, z) -> Blender (-x, -z, y); the FBX export (-Z forward, Y up, baked) maps it back exactly.
M = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))

def to_b(v): return M @ Vector(v)

def mat(name, srgb, glow=False):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name); m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,)
    rough = 0.4 if any(k in name for k in ("Iron", "Brass", "Bottle", "Ink")) else 0.8
    b.inputs["Roughness"].default_value = rough
    if any(k in name for k in ("Iron", "Brass")): b.inputs["Metallic"].default_value = 0.6
    if glow:
        b.inputs["Emission Color"].default_value = lin + (1,)
        b.inputs["Emission Strength"].default_value = 2.5
    m.diffuse_color = lin + (1,)
    return m

WOODS = ("Wood", "DarkWood", "PaleWood")

class Piece:
    def __init__(self, name):
        self.name, self.bm, self.mats = name, bmesh.new(), []

    def mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)

    def cyl(self, m, R, p, s):
        # Unity's cylinder: radius 0.5, height 2 along its local y
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.5, radius2=0.5, depth=2.0)
        vs = res["verts"]
        for v in vs:   # the cone is built along z: lay it along the part's y
            x, y, z = v.co.x, v.co.y, v.co.z          # z = axis
            v.co = Vector((x * s[0], z * s[1], y * s[2]))   # Unity-local: axis along y
        k = self.mi(m)
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k
        self._unity_local(vs, R, p)

    def sphere(self, m, R, p, s):
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=14, v_segments=9, radius=0.5)
        vs = res["verts"]
        for v in vs: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
        k = self.mi(m)
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k; f.smooth = True
        self._unity_local(vs, R, p)

    def _unity_local(self, vs, Ru, pu):
        """vs are in the part's Unity-local frame: rotate by the Unity rotation, move to the Unity position, then map
        the whole lot to Blender."""
        for v in vs:
            u = Ru @ v.co + pu
            v.co = M @ u

    def build(self, coll):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        coll.objects.link(ob)
        return ob

def add_box(pc, m, Ru, pu, s, matname):
    """A box in Unity terms (rotation Ru, position pu, size s). Wide flat wooden boards are split into planks."""
    planks = 1
    axis = 0
    if any(matname.endswith(w) for w in WOODS):
        horiz = sorted([(s[0], 0), (s[2], 2)], reverse=True)
        thin = s[1] < 0.12 and horiz[1][0] > 0.35
        if thin:
            axis = 2 if horiz[0][1] == 0 else 0      # planks run along the long side: cut across the short side
            planks = max(1, int(round(s[axis] / 0.16)))
    bevel = min(0.014, 0.18 * min(s))
    for i in range(planks):
        ss = list(s); off = [0.0, 0.0, 0.0]
        if planks > 1:
            w = s[axis] / planks
            ss[axis] = w - 0.008
            off[axis] = -s[axis] / 2 + w * (i + 0.5)
        res = bmesh.ops.create_cube(pc.bm, size=1.0)
        vs = res["verts"]
        for v in vs: v.co = Vector((v.co.x * ss[0] + off[0], v.co.y * ss[1] + off[1], v.co.z * ss[2] + off[2]))
        k = pc.mi(m)
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k
        if bevel > 0.003:
            edges = list({e for v in vs for e in v.link_edges})
            out = bmesh.ops.bevel(pc.bm, geom=edges, offset=min(bevel, 0.18 * min(ss)), segments=1, affect='EDGES')
            vs = list({v for f in out.get("faces", []) for v in f.verts} | {v for v in vs if v.is_valid})
            for f in out.get("faces", []): f.material_index = k
        vs = [v for v in vs if v.is_valid]
        allv = list({v for v0 in vs for f in v0.link_faces for v in f.verts})
        pc._unity_local(allv, Ru, Vector(pu))

def open_bookcase(parts):
    """The stand-in bookcase is a solid box with dark boxes faking the shelf recesses (the books sit inside them):
    the real one is an open case — sides, top, plinth, back, a board under each row — with the books kept."""
    books = [p for p in parts if "Book" in p["mat"]]
    rows = sorted(p["p"][1] - p["s"][1] / 2 for p in parts if p["mat"].endswith("Shadow"))
    wood = [0.28, 0.2, 0.14]
    def B(px, py, pz, sx, sy, sz): return {"m": "Cube", "p": [px, py, pz], "q": [0, 0, 0, 1], "s": [sx, sy, sz], "mat": "Furn DarkWood", "c": wood}
    frame = [B(-0.575, 1.0, 0.0, 0.05, 2.0, 0.4), B(0.575, 1.0, 0.0, 0.05, 2.0, 0.4), B(0.0, 1.98, 0.0, 1.2, 0.04, 0.4),
             B(0.0, 0.06, 0.0, 1.1, 0.12, 0.38), B(0.0, 1.0, -0.185, 1.1, 2.0, 0.03)]
    for y in rows: frame.append(B(0.0, y - 0.015, 0.0, 1.1, 0.03, 0.37))
    return frame + books

def build_piece(name, parts, coll):
    pc = Piece(name)
    if name == "SR_Bookcase": parts = open_bookcase(parts)
    for prt in parts:
        # the part's Unity rotation as a matrix (Unity applies the same formula to its coordinates); every vertex is
        # placed in Unity coordinates (Ru v + p) and then mirrored into Blender by M, which the export undoes
        q = prt["q"]; Ru = Quaternion((q[3], q[0], q[1], q[2])).to_matrix()
        pu = Vector(prt["p"])
        s = prt["s"]
        m = mat(prt["mat"].replace("Furn ", "SRF_").replace("AVF ", "AVF_").replace(" ", "_"), prt["c"], prt.get("glow", False))
        if prt["m"] == "Cube": add_box(pc, m, Ru, pu, s, prt["mat"])
        elif prt["m"] == "Cylinder": pc.cyl(m, Ru, pu, s)
        else: pc.sphere(m, Ru, pu, s)
    return pc.build(coll)

def build_all(json_path, coll_name="SR_Furniture", per_row=8, spacing=(3.0, 3.5)):
    data = json.load(open(json_path))
    c = bpy.data.collections.get(coll_name) or bpy.data.collections.new(coll_name)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    names = [n for n in data if n not in ("SR_Stairs", "SR_CellarStairs")]
    out = []
    for i, n in enumerate(names):
        ob = build_piece(n, data[n], c)
        ob.location = ((i % per_row) * spacing[0], (i // per_row) * spacing[1], 0)
        out.append(ob.name)
    return out

def export_all(folder, coll_name="SR_Furniture"):
    import os
    os.makedirs(folder, exist_ok=True)
    done = []
    for ob in bpy.data.collections[coll_name].objects:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep; done.append(ob.name)
    return done
