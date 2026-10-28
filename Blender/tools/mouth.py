# Talking mouths (2026-10-28, the user's cutscene review: "talking mouths with visible teeth for everyone who speaks").
# One small piece for every KayKit head (they all share the head): built on the face of V_hask (Blender/Hask.blend,
# rest pose), following the face's curve. Two parts the game switches between while someone talks:
#   Mouth_Closed  the lips at rest, a soft line
#   Mouth_Open    lips round a dark mouth, the upper and lower teeth, a tongue; its origin is the mouth's middle, so
#                 scaling it up and down (Unity's y) opens and closes it with each syllable
# Materials: mouth_dark, teeth, lips, tongue. Faces -Y (Unity +Z). Exported as Art/Resources/Characters/Mouth.fbx.
# Run with Blender/Hask.blend open: exec(open(r"...\mouth.py").read()); build(); render()
import bpy, bmesh, math, os
from mathutils import Vector

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Characters"
PREV = ROOT + r"\Blender\previews"
CZ = 1.318           # the mouth's middle, height on the rest-pose face (just under the nose)
FACE_Y = -0.409      # the face's surface there (raycast on V_hask_Knight_Head)
CURVE = 1.7          # the face curves back: y = FACE_Y + CURVE * x^2

def mat(name, c, rough=0.6):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough
    m.diffuse_color = tuple(c) + (1,)
    return m

def surf(x, lift):
    """a point on the face at x, pushed out by lift (toward -Y)"""
    return FACE_Y + CURVE * x * x - lift

def patch(bm, outline, lift, mi, z0=CZ):
    """a flat shape (list of (x, dz)) laid onto the face's curve, fanned from its middle"""
    cx = sum(p[0] for p in outline) / len(outline); cz = sum(p[1] for p in outline) / len(outline)
    c = bm.verts.new(Vector((cx, surf(cx, lift), z0 + cz)))
    ring = [bm.verts.new(Vector((x, surf(x, lift), z0 + dz))) for x, dz in outline]
    for i in range(len(ring)):
        f = bm.faces.new((c, ring[i], ring[(i + 1) % len(ring)]))
        f.material_index = mi
    return ring

def ellipse(rx, rz, n=24, dz=0.0, squash_top=1.0):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        z = math.sin(a) * rz
        if z > 0: z *= squash_top
        pts.append((math.cos(a) * rx, z + dz))
    return pts

def band(bm, x0, x1, ztop, zbot, lift, mi, n=8, arch=0.0):
    """a strip (teeth) from x0 to x1, its edges arching by arch"""
    top, bot = [], []
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        k = 1 - (2 * i / n - 1) ** 2
        top.append(bm.verts.new(Vector((x, surf(x, lift), CZ + ztop + arch * k))))
        bot.append(bm.verts.new(Vector((x, surf(x, lift), CZ + zbot + arch * k))))
    for i in range(n):
        f = bm.faces.new((top[i], top[i + 1], bot[i + 1], bot[i])); f.material_index = mi

def obj(name, mats, build):
    old = bpy.data.objects.get(name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name); bm = bmesh.new(); build(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # face the camera side (-Y)
    for f in bm.faces:
        if f.normal.y > 0: f.normal_flip()
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    for m in mats: me.materials.append(m)
    return ob

def build():
    dark = mat("mouth_dark", (0.12, 0.03, 0.04), 0.9); teeth = mat("teeth", (0.95, 0.93, 0.86), 0.4)
    lips = mat("lips", (0.48, 0.2, 0.19), 0.7); tongue = mat("tongue", (0.78, 0.36, 0.38), 0.6)
    W = 0.1
    # closed: the lips, full in the middle and thin at the corners (which lift a little), the dark line between them
    def closed_lips(bm):
        xs = [W * (1 - 2 * i / 14) for i in range(15)]
        lift = lambda x: 0.005 * (x / W) ** 2
        patch(bm, [(x, 0.013 * (1 - (x / W) ** 2) + 0.002 + lift(x)) for x in xs] +
                  [(x, -0.016 * (1 - (x / W) ** 2) - 0.002 + lift(x)) for x in reversed(xs[1:-1])], 0.004, 0)
        band(bm, -W * 0.92, W * 0.92, 0.0032, -0.0032, 0.0065, 1, n=14, arch=0.0)
    closed = obj("Mouth_Closed", [lips, dark], closed_lips)
    # open: the lips' rim, the dark inside, teeth top and bottom, the tongue
    def opened(bm):
        patch(bm, ellipse(W + 0.012, 0.05, 28, squash_top=0.85), 0.004, 0)          # lips
        patch(bm, ellipse(W - 0.004, 0.038, 28, squash_top=0.85), 0.007, 1)         # the dark inside
        band(bm, -0.055, 0.055, 0.031, 0.016, 0.009, 2, arch=-0.004)                # upper teeth
        band(bm, -0.045, 0.045, -0.022, -0.032, 0.009, 2, arch=0.004)               # lower teeth
        patch(bm, ellipse(0.045, 0.012, 16, dz=-0.02), 0.0085, 3)                   # tongue
    opn = obj("Mouth_Open", [lips, dark, teeth, tongue], opened)
    for ob in (closed, opn):
        bpy.context.scene.cursor.location = (0, FACE_Y, CZ)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return {"closed": len(closed.data.polygons), "open": len(opn.data.polygons)}

def show(open_):
    bpy.data.objects["Mouth_Open"].hide_render = not open_
    bpy.data.objects["Mouth_Closed"].hide_render = open_

def render():
    sc = bpy.context.scene; cam = bpy.data.objects["PrevCam"]; sc.camera = cam
    for o in bpy.data.objects:
        if o.type in ('ARMATURE', 'MESH') and not o.name.startswith("Mouth"):
            o.hide_render = not (o.name.startswith("V_hask") or (o.name.startswith("A_hask") and "moustache" not in o.name))
    look = Vector((0, 0, 1.45))
    for tag, pos, opn in (("closed", (0.7, -3.0, 1.6), False), ("open", (0.7, -3.0, 1.6), True), ("open_34", (1.9, -2.6, 1.7), True)):
        show(opn)
        cam.location = Vector(pos); cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "mouth_" + tag + ".png")
        bpy.ops.render.render(write_still=True)
    show(False)

def export():
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for n in ("Mouth_Open", "Mouth_Closed"): bpy.data.objects[n].select_set(True); bpy.data.objects[n].hide_render = False
    bpy.ops.export_scene.fbx(filepath=OUT + r"\Mouth.fbx", use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
