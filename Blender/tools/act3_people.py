# Chapter V, Act 3 (Ruler's Day) people (2026-10-28): KayKit bodies on the shared V rig, re-dressed the way Kael and
# Ysolde were (Blender/Kael.blend): a recoloured copy of the base's palette (Blender/vellmark/tex/<npc>.png) and
# accessories parented to bones, in the accessory materials the Unity side already knows (VellmarkVisualsBuilder:
# gold, silver, steel, wood, leather, hat_navy, cape_darkred, feather_w, feather_r, lapis... and ice_crystal, added).
#   governor  Lady Seraphine Dorr (noble_f): ivory and gold gown, a midnight cloak, a gold circlet, a high silver collar
#   herald    Barnaby Quill (official): the city's red-and-blue tabard, a plumed hat, a hand bell and a scroll
#   otto      Sir Otto Grell (warrior_m): silver-blue plate, the High Ward's white tabard, a great kite shield, a white plume
#   mordecai  Old Mordecai Venn (mage_m): frost-blue robes, a long white beard, a staff with an ice crystal
#   rennick   Rennick Hale (warrior_m): red and gold, his father's longsword, a dark red cape
#   hask      Captain Brannick Hask (guard, Act 4): the Watch's own kit without the helmet, a moustache, the
#             captain's navy cloak, a red sash and a gold badge, an officer's sword instead of the spear
# The body faces -Y; accessories are placed in rest-pose world space and parented to their bone (kept where they are).
# Run in Blender with Blender/Kael.blend open (its preview camera and lights): exec(...); make("governor"); render("governor")
import bpy, bmesh, math, os, colorsys
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
ART = ROOT + r"\MJ3D\Assets\_Game\Art\Chapter5"
TEX = ROOT + r"\Blender\vellmark\tex"
PREV = ROOT + r"\Blender\previews"

BASES = {"governor": "noble_f", "herald": "official", "otto": "warrior_m", "mordecai": "mage_m", "rennick": "warrior_m",
         "hask": "guard"}

def acc_mat(name, c, rough=0.6, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit: b.inputs["Emission Color"].default_value = tuple(emit) + (1,); b.inputs["Emission Strength"].default_value = 2.0
    m.diffuse_color = tuple(c) + (1,)
    return m

MATS = {}
def M(name):
    spec = {"gold": ((0.85, 0.65, 0.25), 0.3, 0.9), "silver": ((0.8, 0.82, 0.85), 0.3, 0.9), "steel": ((0.55, 0.57, 0.6), 0.4, 0.8),
            "wood": ((0.4, 0.28, 0.16), 0.8, 0), "leather": ((0.32, 0.22, 0.14), 0.75, 0), "leather_black": ((0.12, 0.1, 0.1), 0.7, 0),
            "hat_navy": ((0.08, 0.15, 0.3), 0.8, 0), "cape_darkred": ((0.35, 0.06, 0.08), 0.85, 0), "feather_w": ((0.95, 0.95, 0.9), 0.9, 0),
            "feather_r": ((0.9, 0.2, 0.2), 0.9, 0), "lapis": ((0.16, 0.29, 0.58), 0.7, 0), "apron_cream": ((0.85, 0.8, 0.7), 0.9, 0),
            "bandana_red": ((0.6, 0.12, 0.1), 0.9, 0), "ice_crystal": ((0.65, 0.88, 1.0), 0.2, 0, (0.4, 0.75, 1.0))}[name]
    if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)
    return MATS[name]

# ---------------------------------------------------------------- the body

def rig(npc): return bpy.data.objects.get("V_" + npc + "_Rig")

def clear_people():
    for o in list(bpy.data.objects):
        if o.type in ('ARMATURE', 'MESH') and (o.name.startswith("V_") or o.name.startswith("A_")): bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)

def load(npc):
    """import the base body, renamed to the npc; returns the rig"""
    base = BASES[npc]
    clear_people()
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = bpy.data.objects["PrevCam"]
    bpy.ops.import_scene.fbx(filepath=os.path.join(ART, "V_" + base + ".fbx"))
    r = [o for o in bpy.data.objects if o.type == 'ARMATURE' and o.name.startswith("V_" + base)][0]
    r.name = "V_" + npc + "_Rig"
    if r.animation_data: r.animation_data.action = None
    for pb in r.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0); pb.scale = (1, 1, 1)
    for o in [o for o in bpy.data.objects if o.parent == r]:
        o.name = o.name.replace("V_" + base, "V_" + npc)
    return r

def body_mat(npc):
    r = rig(npc)
    for o in bpy.data.objects:
        if o.parent == r and o.type == 'MESH':
            for s in o.material_slots:
                if s.material and s.material.name.startswith("V_" + BASES[npc] + "_mat"): return s.material
    return None

def drop(npc, *names):
    """remove the base's own accessories by name part (the noble's chain, a hat...)"""
    for o in list(bpy.data.objects):
        if o.parent == rig(npc) and any(n in o.name for n in names): bpy.data.objects.remove(o, do_unlink=True)

def recolor(npc, rules):
    """copy the base palette and recolour it: rules are (hue from, hue to (degrees), min saturation, target rgb);
    the target keeps the source's light and shade"""
    base = bpy.data.images.load(os.path.join(TEX, BASES[npc] + ".png"), check_existing=False)
    w, h = base.size
    px = list(base.pixels[:])
    for i in range(0, len(px), 4):
        r_, g_, b_ = px[i], px[i + 1], px[i + 2]
        hh, ss, vv = colorsys.rgb_to_hsv(r_, g_, b_)
        deg = hh * 360.0
        for lo, hi, smin, tgt in rules:
            inside = (lo <= deg <= hi) if lo <= hi else (deg >= lo or deg <= hi)
            if inside and ss >= smin:
                k = 0.45 + 0.75 * vv
                px[i], px[i + 1], px[i + 2] = min(1, tgt[0] * k), min(1, tgt[1] * k), min(1, tgt[2] * k)
                break
    img = bpy.data.images.get("vm_" + npc) or bpy.data.images.new("vm_" + npc, w, h)
    img.scale(w, h); img.pixels[:] = px
    img.filepath_raw = os.path.join(TEX, npc + ".png"); img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(base)
    m = body_mat(npc)
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE': n.image = img
    return img

# ---------------------------------------------------------------- accessories

def part(npc, name, bone, build, mat):
    """a mesh built in rest-pose world space (build(bm)), parented to the bone where it stands"""
    bm = bmesh.new(); build(bm)
    me = bpy.data.meshes.new("A_" + name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    me.materials.append(M(mat))
    ob = bpy.data.objects.new("A_" + npc + "_" + name, me); bpy.context.scene.collection.objects.link(ob)
    r = rig(npc)
    ob.parent = r; ob.parent_type = 'BONE'; ob.parent_bone = bone
    bmat = r.matrix_world @ r.data.bones[bone].matrix_local @ Matrix.Translation((0, r.data.bones[bone].length, 0))
    ob.matrix_parent_inverse = bmat.inverted()
    return ob

def cyl(bm, a, b, r1, r2=None, n=10):
    r2 = r1 if r2 is None else r2
    d = (b - a); L = d.length
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r1, radius2=r2, depth=L)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) / 2) @ q, verts=res["verts"])

def box(bm, c, size, rot=(0, 0, 0)):
    res = bmesh.ops.create_cube(bm, size=1.0)
    m = Matrix.Translation(c) @ (Matrix.Rotation(rot[2], 4, 'Z') @ Matrix.Rotation(rot[1], 4, 'Y') @ Matrix.Rotation(rot[0], 4, 'X')) @ Matrix.Diagonal((size[0], size[1], size[2], 1))
    bmesh.ops.transform(bm, matrix=m, verts=res["verts"])

def ball(bm, c, r, sub=1):
    res = bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ Matrix.Diagonal((r[0], r[1], r[2], 1)), verts=res["verts"])

def torus(bm, c, R, r, n=16, m=6, tilt=0.0):
    verts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        ring = []
        for j in range(m):
            b = 2 * math.pi * j / m
            p = Vector(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b)))
            p = Matrix.Rotation(tilt, 3, 'X') @ p
            ring.append(bm.verts.new(c + p))
        verts.append(ring)
    for i in range(n):
        for j in range(m):
            a, b2, cc, d = verts[i][j], verts[(i + 1) % n][j], verts[(i + 1) % n][(j + 1) % m], verts[i][(j + 1) % m]
            bm.faces.new((a, b2, cc, d))

def cloak(bm, top_z, bottom_z, back_y, width, flare):
    """a cape hanging down the back: a curved sheet with some thickness"""
    rows, cols = 6, 8
    grid = []
    for i in range(rows + 1):
        t = i / rows
        z = top_z + (bottom_z - top_z) * t
        wdt = width * (1 + flare * t)
        row = []
        for j in range(cols + 1):
            s = j / cols - 0.5
            x = s * wdt
            y = back_y + 0.12 * t + 0.08 * math.cos(s * math.pi) * (0.3 + t)
            row.append((x, y, z))
        grid.append(row)
    vs = [[bm.verts.new(Vector(p)) for p in row] for row in grid]
    vb = [[bm.verts.new(Vector((p[0], p[1] + 0.03, p[2]))) for p in row] for row in grid]
    for i in range(rows):
        for j in range(cols):
            bm.faces.new((vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]))
            bm.faces.new((vb[i][j], vb[i + 1][j], vb[i + 1][j + 1], vb[i][j + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

# ---------------------------------------------------------------- the five

def governor():
    npc = "governor"; load(npc)
    drop(npc, "chain")   # her own office: the circlet and the collar instead (the medal stays)
    recolor(npc, [(300, 15, 0.45, (0.93, 0.88, 0.76))])       # the crimson and magenta gown -> ivory (her hair stays fair)
    part(npc, "circlet", "head", lambda bm: (torus(bm, Vector((0, 0.06, 1.93)), 0.515, 0.03, 28, 6),
                                             ball(bm, Vector((0, -0.45, 1.98)), (0.07, 0.04, 0.09))), "gold")
    part(npc, "collar", "chest", lambda bm: cyl(bm, Vector((0, 0.02, 1.18)), Vector((0, 0.04, 1.42)), 0.36, 0.44, 16), "silver")
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.28, 0.08, 0.36, 0.86, 0.5), "hat_navy")

def herald():
    npc = "herald"; load(npc)
    recolor(npc, [])   # the official's own palette; the tabard and the hat give the city's colours
    part(npc, "tabard_red", "chest", lambda bm: box(bm, Vector((0.1, -0.42, 0.78)), (0.26, 0.04, 0.85)), "bandana_red")
    part(npc, "tabard_blue", "chest", lambda bm: box(bm, Vector((-0.1, -0.42, 0.78)), (0.26, 0.04, 0.85)), "hat_navy")
    part(npc, "hat", "head", lambda bm: (cyl(bm, Vector((0, 0.05, 2.05)), Vector((0, 0.05, 2.12)), 0.62, 0.62, 16),
                                         cyl(bm, Vector((0, 0.05, 2.1)), Vector((0, 0.05, 2.38)), 0.4, 0.36, 12)), "hat_navy")
    part(npc, "plume", "head", lambda bm: ball(bm, Vector((0.32, 0.15, 2.48)), (0.07, 0.07, 0.3)), "feather_r")
    part(npc, "bell", "handslot.r", lambda bm: (cyl(bm, Vector((-0.88, 0, 1.18)), Vector((-0.88, 0, 1.36)), 0.025, 0.025, 6),
                                                cyl(bm, Vector((-0.88, 0, 0.98)), Vector((-0.88, 0, 1.17)), 0.13, 0.05, 12)), "gold")
    part(npc, "scroll", "handslot.l", lambda bm: cyl(bm, Vector((0.88, -0.15, 1.05)), Vector((0.88, 0.15, 1.05)), 0.05, 0.05, 8), "apron_cream")

def kite(bm, c, normal_axis, up=Vector((0, 0, 1)), w=0.62, h=0.92, t=0.06):
    """a kite shield: flat top, sides tapering to a point at the bottom, facing along normal_axis"""
    n = Vector(normal_axis).normalized(); side = up.cross(n).normalized()
    outline = [(-0.5, 0.5), (0.5, 0.5), (0.5, 0.1), (0.0, -0.5), (-0.5, 0.1)]
    front = [bm.verts.new(c + side * x * w + up * y * h + n * (t / 2)) for x, y in outline]
    back = [bm.verts.new(c + side * x * w + up * y * h - n * (t / 2)) for x, y in outline]
    bm.faces.new(front); bm.faces.new(back[::-1])
    for k in range(5):
        j = (k + 1) % 5; bm.faces.new((front[k], back[k], back[j], front[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

def shield_frame(npc, name):
    """where the base's own shield is held, and which way it faces (its thinnest side)"""
    o = bpy.data.objects.get("V_" + npc + "_" + name)
    cs = [o.matrix_world @ Vector(cc) for cc in o.bound_box]
    mn = Vector((min(p.x for p in cs), min(p.y for p in cs), min(p.z for p in cs))); mx = Vector((max(p.x for p in cs), max(p.y for p in cs), max(p.z for p in cs)))
    d = mx - mn; axis = [0, 0, 0]; axis[min(range(3), key=lambda k: d[k])] = 1
    return (mn + mx) / 2, Vector(axis)

def otto():
    npc = "otto"; load(npc)
    recolor(npc, [(190, 250, 0.2, (0.62, 0.68, 0.8)),           # steel-blue plate
                  (300, 30, 0.4, (0.9, 0.9, 0.88))])           # red cloth -> the High Ward's white
    c, n = shield_frame(npc, "Round_Shield")
    drop(npc, "Round_Shield")
    part(npc, "shield", "handslot.l", lambda bm: kite(bm, c, n), "steel")
    part(npc, "crest", "handslot.l", lambda bm: kite(bm, c + n * 0.04, n, w=0.36, h=0.5, t=0.02), "lapis")
    part(npc, "plume", "head", lambda bm: ball(bm, Vector((0, 0.15, 2.5)), (0.07, 0.3, 0.12)), "feather_w")

def mordecai():
    npc = "mordecai"; load(npc)
    drop(npc, "2H_Staff", "Spellbook")
    recolor(npc, [(240, 320, 0.25, (0.45, 0.62, 0.82)),          # purple robes -> frost blue
                  (180, 239, 0.25, (0.7, 0.82, 0.92))])
    part(npc, "beard", "head", lambda bm: (ball(bm, Vector((0, -0.42, 1.25)), (0.3, 0.16, 0.36)),
                                           ball(bm, Vector((0, -0.46, 0.98)), (0.18, 0.1, 0.24))), "feather_w")
    # held weapons lie along the hand in the rest pose (Y), as the KayKit staff does: its +Y end is the top in the idle
    part(npc, "staff", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, 0.85, 1.05)), Vector((-0.88, -1.25, 1.05)), 0.04, 0.035, 8), "wood")
    part(npc, "crystal", "handslot.r", lambda bm: (ball(bm, Vector((-0.88, 1.0, 1.05)), (0.1, 0.2, 0.1), sub=1)), "ice_crystal")   # the +Y end is the top

def rennick():
    npc = "rennick"; load(npc)
    drop(npc, "Knight_Helmet", "1H_Sword", "Round_Shield")   # his face to the crowd, his father's sword in hand
    recolor(npc, [(190, 250, 0.2, (0.42, 0.44, 0.48)),          # darker steel, like his father's
                  (335, 12, 0.5, (0.62, 0.14, 0.12))])         # the cloth in Hale red (his brown hair is warmer: left alone)
    # blade forward along the hand in the rest pose (-Y), grip behind it, as the KayKit sword is
    part(npc, "longsword", "handslot.r", lambda bm: (box(bm, Vector((-0.88, -0.7, 1.05)), (0.035, 1.12, 0.12)),
                                                     box(bm, Vector((-0.88, -1.29, 1.05)), (0.035, 0.08, 0.06), rot=(math.radians(45), 0, 0)),
                                                     box(bm, Vector((-0.88, -0.12, 1.05)), (0.07, 0.06, 0.36)),
                                                     cyl(bm, Vector((-0.88, -0.1, 1.05)), Vector((-0.88, 0.14, 1.05)), 0.03, 0.03, 6),
                                                     ball(bm, Vector((-0.88, 0.16, 1.05)), (0.05, 0.05, 0.05))), "steel")
    part(npc, "cape", "chest", lambda bm: cloak(bm, 1.3, 0.25, 0.4, 0.82, 0.35), "cape_darkred")

def hask():
    npc = "hask"; load(npc)
    drop(npc, "Knight_Helmet", "spear")   # bare-headed, an officer's sword
    recolor(npc, [])                      # the Watch's own colours
    part(npc, "moustache", "head", lambda bm: (ball(bm, Vector((-0.11, -0.53, 1.36)), (0.13, 0.06, 0.045)),
                                               ball(bm, Vector((0.11, -0.53, 1.36)), (0.13, 0.06, 0.045))), "leather")
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.3, 0.2, 0.4, 0.84, 0.35), "hat_navy")
    part(npc, "sash", "chest", lambda bm: box(bm, Vector((0, -0.4, 0.95)), (0.12, 0.05, 0.95), rot=(0, math.radians(38), 0)), "bandana_red")
    part(npc, "badge", "chest", lambda bm: ball(bm, Vector((0.2, -0.45, 1.15)), (0.08, 0.03, 0.08)), "gold")
    part(npc, "sword", "handslot.r", lambda bm: (box(bm, Vector((-0.88, -0.6, 1.05)), (0.03, 0.95, 0.1)),
                                                 box(bm, Vector((-0.88, -0.1, 1.05)), (0.06, 0.05, 0.3)),
                                                 cyl(bm, Vector((-0.88, -0.08, 1.05)), Vector((-0.88, 0.13, 1.05)), 0.028, 0.028, 6),
                                                 ball(bm, Vector((-0.88, 0.15, 1.05)), (0.045, 0.045, 0.045))), "steel")

PEOPLE = {"governor": governor, "herald": herald, "otto": otto, "mordecai": mordecai, "rennick": rennick, "hask": hask}

def make(npc): PEOPLE[npc]()

# ---------------------------------------------------------------- preview and export

def render(npc, views=(("34", (2.6, -6.4, 2.6)), ("back", (-2.6, 6.0, 2.4)))):
    sc = bpy.context.scene; cam = bpy.data.objects["PrevCam"]; sc.camera = cam
    for o in bpy.data.objects:
        if o.type in ('ARMATURE', 'MESH'): o.hide_render = not (o.name.startswith("V_" + npc) or o.name.startswith("A_" + npc))
    look = Vector((0, 0, 1.2))
    for tag, pos in views:
        cam.location = Vector(pos); cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, npc + "_" + tag + ".png")
        bpy.ops.render.render(write_still=True)

def export(npc):
    """V_<npc>.fbx with the rig and its clips, and the palette as Textures/vm_<npc>.png"""
    exec(open(ROOT + r"\Blender\tools\export_v.py").read(), globals())
    m = body_mat(npc)
    old = bpy.data.materials.get("V_" + npc + "_mat")   # left over from an earlier export in this file
    if old is not None and old != m: old.name = "old_V_" + npc + "_mat"
    m.name = "V_" + npc + "_mat"
    # accessories that came in with the base as "gold.001" and the like: back onto the one shared material
    for o in bpy.data.objects:
        if o.parent == rig(npc) and o.type == 'MESH':
            for slot in o.material_slots:
                mm = slot.material
                if mm and "." in mm.name and not mm.name.startswith("V_"):
                    base = bpy.data.materials.get(mm.name.split(".")[0])
                    if base: slot.material = base
    mats = export_v("V_" + npc + "_Rig", npc, {})
    save_tex("vm_" + npc, npc)
    return mats
