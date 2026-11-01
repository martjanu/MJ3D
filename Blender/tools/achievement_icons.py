# Ashvale's Steam achievement icons (2026-10-28): one medallion per achievement in Platform/Achievements.cs, the game's
# own model on it. Rim metal by weight (bronze: on the way, silver: a boss, gold: a chapter's end or level 40), enamel
# by the chapter's colour. Rendered square; the "locked" icon is the same picture greyed and darkened.
# Run in Blender with Blender/Achievement_Icons.blend open: exec(open(r"...\achievement_icons.py").read()); render_all()
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

ART = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art"
OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews\achievements"
SIZE = 512

METAL = {"bronze": (0.55, 0.33, 0.16), "silver": (0.72, 0.74, 0.78), "gold": (0.95, 0.68, 0.22)}
ENAMEL = {0: (0.16, 0.30, 0.14), 1: (0.10, 0.22, 0.20), 2: (0.45, 0.24, 0.10), 3: (0.08, 0.20, 0.34),
          4: (0.17, 0.12, 0.28), 5: (0.36, 0.08, 0.09), 6: (0.11, 0.13, 0.12), 7: (0.06, 0.14, 0.09),
          8: (0.10, 0.17, 0.26), 9: (0.12, 0.12, 0.14), 10: (0.26, 0.11, 0.07),
          11: (0.09, 0.24, 0.13), 12: (0.05, 0.17, 0.16), 13: (0.17, 0.07, 0.24)}
# 6: the Pit, wet slate; 7: the Wildwood, deep pine; 8: the Greyspine, ice slate; 9: levels; 10: Chapter IX, ash and ember;
# 11: Chapter X, canopy green; 12: Chapter XI, jungle teal; 13: Chapter XII, the shadows' violet

# id: (model or builder, chapter, metal, yaw, pitch, scale, extra)
ICONS = [
    ("ACH_QUIET_LIFE",    "Props/HomesteadHouse.fbx",                    0, "bronze", 35, 15, 1.0, None),
    ("ACH_REGISTERED",    "ledger",                                      1, "bronze", 0, 0, 1.0, None),
    ("ACH_QUEEN",         "Resources/Creatures/Queen.fbx",               1, "silver", 35, 20, 1.1, None),
    ("ACH_CHAPTER_1",     "light",                                       1, "gold",   0, 0, 1.0, None),
    ("ACH_SANDWORM",      "Resources/Creatures/SandwormHead.fbx",        2, "silver", 20, 60, 1.0, None),
    ("ACH_TEMPLE_WARDEN", "Chapter5/V_tomb_warden.fbx",                 2, "silver", 25, 5, 1.1, None),
    ("ACH_CHAPTER_2",     "sun",                                         2, "gold",   0, 0, 1.0, "dunes"),
    ("ACH_SALTREACH",     "Saltreach/SR_Barrel_Fish.fbx",                3, "bronze", 30, 15, 1.0, None),
    ("ACH_COOK",          "Saltreach/SR_FirePit.fbx",                    3, "bronze", 30, 25, 1.0, "fire"),
    ("ACH_LIGHTHOUSE",    "Saltreach/SR_Lighthouse.fbx",                 3, "silver", 30, 5, 1.0, "beam"),
    ("ACH_MOONBOUND",     "lure",                                        3, "silver", 0, 0, 1.0, None),
    ("ACH_CHAPTER_3",     "Saltreach/SR_Wreck_A.fbx",                    3, "gold",   35, 15, 1.0, "waves"),
    ("ACH_ADRIFT",        "Resources/CutsceneProps/CP_Boat.fbx",         4, "bronze", 35, 20, 1.0, "waves"),
    ("ACH_GHOST_CAPTAIN", "Chapter4/CaptainLich.fbx",                    4, "silver", 25, 5, 1.1, None),
    ("ACH_GREAT_GHOST",   "Chapter4/GreatGhost.fbx",                     4, "silver", 20, 5, 1.1, None),
    ("ACH_ESCAPED",       "Saltreach/SR_Rowboat.fbx",                    4, "gold",   35, 15, 0.9, "moon"),
    ("ACH_VELLMARK",      "Props/Vellmark/JobBoard.fbx",                 5, "bronze", 25, 5, 1.0, None),
    ("ACH_TRIAL",         "swords",                                      5, "bronze", 0, 0, 1.0, None),
    ("ACH_RANK_B",        "rank:B",                                      5, "silver", 0, 0, 1.0, None),
    ("ACH_UNBEATEN",      "dagger",                                      5, "silver", 0, 0, 1.0, None),
    ("ACH_RANK_A",        "rank:A",                                      5, "gold",   0, 0, 1.0, None),
    ("ACH_FINALIST",      "Props/Vellmark/Festival/FP_ArcheryTarget.fbx", 5, "silver", 20, 5, 1.0, None),
    ("ACH_CHAPTER_5",     "Props/Vellmark/PrisonWagon.fbx",              5, "gold",   35, 15, 1.0, None),
    ("ACH_THROWN_IN",     "Resources/PitKit/PK_Shackles.fbx",            6, "bronze", 30, 35, 1.0, None),
    ("ACH_ROCK_BOTTOM",   "Resources/PitKit/PK_ChainEnd.fbx",            6, "silver", 30, 35, 1.0, None),
    ("ACH_BLIND_CATCH",   "Resources/Creatures/BlindFish.fbx",           6, "bronze", 35, 15, 1.0, None),
    ("ACH_WHATEVER_IT_TAKES", "Resources/PitKit/PK_BonePile.fbx",        6, "bronze", 30, 25, 1.0, None),
    ("ACH_WALLS",         "Resources/PitKit/PK_Scroll.fbx",              6, "silver", 30, 25, 1.0, None),
    ("ACH_NYX_STANDS",    "Chapter5/V_nyx.fbx",                          6, "silver", 25, 5, 1.1, None),
    ("ACH_SHADOWSTEP",    "dagger",                                      6, "silver", 0, 0, 1.0, None),
    ("ACH_CHAPTER_6",     "Resources/PitKit/PK_StaffDoorLeaf.fbx",       6, "gold",   25, 5, 1.0, None),   # Out the Door: the staff door Nyx kicked open
    ("ACH_NOBODY_SAW",    "ForestKit/FK_BushThick.fbx",                  7, "silver", 30, 15, 1.25, "moon"),  # hidden in the thick of it, by moonlight
    ("ACH_FIVE_STARS",    "stars",                                       7, "silver", 0, 0, 1.0, None),       # the five search stars, shaken off
    ("ACH_BOUNTY_HUNTER", "Chapter5/V_varek.fbx",                        7, "silver", 25, 5, 1.1, None),      # Varek Thorne
    ("ACH_THROUGH_FIRE",  "ForestKit/FK_DeadTree.fbx",                   7, "silver", 20, 5, 1.0, "blaze"),   # the fen fire: a dead tree in flames
    ("ACH_CHAPTER_7",     "ForestKit/FK_AncientTree.fbx",                7, "gold",   20, 5, 1.0, None),      # the Wildwood: an ancient of the old wood
    ("ACH_PACKED",        "GreyspineKit/GK_Pack.fbx",                    8, "bronze", 30, 15, 1.0, None),      # Bram's manifest: the pack, full
    ("ACH_EMBERFALL",     "GreyspineKit/GK_Brazier.fbx",                 8, "bronze", 30, 15, 1.0, "bowlfire"),    # Emberfall: a brazier burning in the snow
    ("ACH_SILENT_MINE",   "GreyspineKit/GK_MineCart.fbx",                8, "silver", 35, 20, 1.0, None),      # the silent mine
    ("ACH_GOLEM_KEPT",    "Resources/Creatures/Golem.fbx",               8, "silver", 25, 5, 1.1, None),       # what the golem kept
    ("ACH_CHAPTER_8",     "GreyspineKit/GK_SnowPine.fbx",                8, "gold",   20, 5, 1.0, "moon"),     # the Greyspine: a snowed pine under the moon
    ("ACH_RECOGNISED",    "amulet",                                      10, "silver", 0, 0, 1.0, None),      # the medallion falls
    ("ACH_BROKE_THROUGH", "Chapter5/V_c9_soldier.fbx",                   10, "silver", 25, 5, 1.1, None),     # the army at Ashvale
    ("ACH_LOST_AT_RIVER", "Resources/Creatures/Hound.fbx",               10, "silver", 35, 10, 1.0, "waves"), # the dogs lose the scent at the river
    ("ACH_VAELORS_PUPIL", "Props/Homestead/Dummy.fbx",                   10, "silver", 25, 5, 1.0, None),     # Vaelor's three lessons
    ("ACH_CHAPTER_9",     "Props/Ashvale/Ruins/AVR_WallStump.fbx",       10, "gold",   30, 15, 1.0, "blaze"), # Ashvale again: its walls burning
    ("ACH_ONE_OF_US",     "Resources/Canopy/CK_MessHall.fbx",                      11, "bronze", 30, 18, 1.0, None),    # one of us: a place at the camp's table
    ("ACH_BESTED_VILLAIN", "swords",                                     11, "silver", 0, 0, 1.0, None),      # a spar won against one of the Three
    ("ACH_LIGHT_IN_DARK", "Resources/Canopy/CK_Lantern.fbx",                       11, "silver", 25, 5, 1.0, "glow"),   # Vaelor's Ember: light in the dark
    ("ACH_LONG_WAY_DOWN", "Resources/Canopy/CK_BranchBurnt.fbx",                   11, "silver", 40, 25, 1.0, "blaze"), # the fall: a burning branch
    ("ACH_CHAPTER_10",    "Resources/Canopy/CK_HutRound.fbx",                      11, "gold",   30, 15, 1.0, "blaze"), # the camp in the canopy, burning
    ("ACH_JUNGLE_UNHARMED", "Resources/Creatures/Jaguar.fbx",           12, "bronze", 35, 10, 1.0, None),     # not a scratch: past the jaguar
    ("ACH_THREE_CLEAN",   "swords",                                      12, "silver", 0, 0, 1.0, None),      # like clockwork: the Three's missions
    ("ACH_SEWER_SWIFT",   "Resources/Creatures/SewerCrawler.fbx",        12, "silver", 30, 20, 1.0, "waves"), # ahead of the flood, under the streets
    ("ACH_UNSEEN_NYX",    "Chapter5/V_nyx.fbx",                          12, "silver", 25, 5, 1.1, "moon"),   # never there: Nyx on the wall by night
    ("ACH_WARDENS",       "Chapter5/V_c11_warden_knight.fbx",            12, "silver", 25, 5, 1.1, None),     # the gate falls: the Golden Knight
    ("ACH_CHAPTER_11",    "Chapter5/V_c11_ruler.fbx",                    12, "gold",   20, 5, 1.1, "moon"),   # the assault: the woman at the high window
    ("ACH_GREAT_DOORS",   "Resources/Keep/KP_GreatDoorsBroken.fbx",      13, "bronze", 25, 10, 1.0, None),     # uninvited: the Great Doors smashed
    ("ACH_THREE_SEATS",   "Resources/Keep/KW_Table.fbx",                 13, "silver", 30, 25, 1.0, None),     # three empty seats: the council table
    ("ACH_CROWNS_PURSE",  "Props/Ashvale/Interiors/AV_GeneralTrader_CoinStack_12x4x12.fbx", 13, "bronze", 30, 20, 1.0, "glow"),   # the Crown's purse
    ("ACH_TEN_SHADOWS",   "Resources/Keep/KP_PillarCap.fbx",             13, "silver", 25, 10, 1.0, "blaze"),  # ten shadows: a pillar's black fire
    ("ACH_GRAVESONG",     "Resources/HeldWeapons/item_c12_gravesong.fbx", 13, "silver", 0, 0, 1.0, "glow"),   # Gravesong
    ("ACH_CHAPTER_12",    "Resources/ThroneProps/TP_Crown.fbx",          13, "gold",   25, 20, 1.0, "glow"),   # the throne: the crown of Aldane
    ("ACH_THE_END",       "Chapter5/V_c12_nyx_scarred.fbx",              13, "gold",   25, 5, 1.1, "moon"),    # the long road: Nyx, at the end of it
    ("ACH_LEVEL_10",      "level:10",                                    9, "bronze", 0, 0, 1.0, None),
    ("ACH_LEVEL_25",      "level:25",                                    9, "silver", 0, 0, 1.0, None),
    ("ACH_LEVEL_40",      "level:40",                                    9, "gold",   0, 0, 1.0, None),
]

def mat(name, c, rough=0.6, metal=0.0, emit=None, strength=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit is not None:
        b.inputs["Emission Color"].default_value = tuple(emit) + (1,); b.inputs["Emission Strength"].default_value = strength
    m.diffuse_color = tuple(c) + (1,)
    return m

def link(ob, coll):
    coll.objects.link(ob); return ob

def mesh_ob(name, bm, coll, m):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); me.materials.append(m)
    for p in me.polygons: p.use_smooth = True
    return link(ob, coll)

def coll(name):
    c = bpy.data.collections.get(name)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    else:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    return c

# ---------- the medallion (faces -Y, the camera looks along +Y) ----------
def medallion(metal, chapter):
    c = coll("Medallion")
    m_metal = mat("ACH_Metal", METAL[metal], 0.32, 1.0)
    m_enamel = mat("ACH_Enamel", ENAMEL[chapter], 0.55, 0.0)
    # rim: a thick ring with a raised bead
    bm = bmesh.new(); n = 96
    outer = [bm.verts.new((math.cos(i * math.tau / n) * 2.0, math.sin(i * math.tau / n) * 2.0, 0.15)) for i in range(n)]
    inner = [bm.verts.new((math.cos(i * math.tau / n) * 1.7, math.sin(i * math.tau / n) * 1.7, 0.15)) for i in range(n)]
    for i in range(n): bm.faces.new((outer[i], outer[(i + 1) % n], inner[(i + 1) % n], inner[i]))
    r = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    bmesh.ops.translate(bm, vec=Vector((0, 0, -0.3)), verts=[v for v in r["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = mesh_ob("Rim", bm, c, m_metal); ob.rotation_euler = (math.radians(90), 0, 0)
    bev = ob.modifiers.new("b", 'BEVEL'); bev.width = 0.06; bev.segments = 4
    # enamel field, slightly sunk
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=96, radius1=1.72, radius2=1.72, depth=0.3)
    ob = mesh_ob("Field", bm, c, m_enamel); ob.rotation_euler = (math.radians(90), 0, 0); ob.location.y = 0.06   # sunk behind the rim's face
    # inner bead ring
    bm = bmesh.new(); n, m = 96, 10; ring = []
    for i in range(n):
        a = i * math.tau / n; row = []
        for j in range(m):
            b = j * math.tau / m; r = 1.76 + 0.05 * math.cos(b)
            row.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, 0.05 * math.sin(b))))
        ring.append(row)
    for i in range(n):
        for j in range(m):
            bm.faces.new((ring[i][j], ring[(i + 1) % n][j], ring[(i + 1) % n][(j + 1) % m], ring[i][(j + 1) % m]))
    t = mesh_ob("Bead", bm, c, m_metal); t.rotation_euler = (math.radians(90), 0, 0); t.location.y = -0.2
    # studs round the rim
    bm = bmesh.new()
    for i in range(12):
        a = i * math.tau / 12
        vs = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.07)["verts"]
        bmesh.ops.translate(bm, vec=Vector((math.cos(a) * 1.88, -0.17, math.sin(a) * 1.88)), verts=vs)
    mesh_ob("Studs", bm, c, m_metal)
    return c

# ---------- symbols ----------
def import_model(rel):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ART, rel))
    new = [o for o in bpy.data.objects if o not in before]
    # a palette texture the FBX points at a folder that isn't kept (.fbm): the character textures live in Chapter5/Textures
    for img in bpy.data.images:
        if img.source == 'FILE' and img.filepath and not os.path.exists(bpy.path.abspath(img.filepath)):
            base = os.path.basename(bpy.path.abspath(img.filepath))
            for alt in (os.path.join(ART, "Chapter5", "Textures", base), os.path.join(ART, "Chapter5", "Textures", "vm_" + base)):
                if os.path.exists(alt): img.filepath = alt; img.reload(); break
    for o in new:
        if o.type == 'ARMATURE':
            # KayKit characters come in their T-pose: let the arms hang
            for pb in o.pose.bones:
                n = pb.name.lower()
                if "upperarm" in n:
                    pb.rotation_mode = 'XYZ'
                    side = -1 if (n.endswith(".l") or n.endswith("_l") or "left" in n) else 1
                    pb.rotation_euler = (0, 0, math.radians(side * 70))
    return new

def frame(objs, c, yaw, pitch, scale, radius=1.45, lift=0.0):
    """centres the objects on the medallion, turned to a three-quarter view, as big as the field allows"""
    root = bpy.data.objects.new("SymbolRoot", None); c.objects.link(root)
    for o in objs:
        for cc in list(o.users_collection): cc.objects.unlink(o)
        c.objects.link(o)
        if o.parent is None: o.parent = root
    root.rotation_euler = (math.radians(pitch), 0, math.radians(yaw))
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(b) for o in objs if o.type == 'MESH' for b in o.bound_box]
    if not pts: return root
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    size = max(hi.x - lo.x, hi.z - lo.z)
    k = 2 * radius / size * scale
    root.scale = (k, k, k)
    bpy.context.view_layer.update()
    mid = (lo + hi) / 2 * k
    root.location = Vector((-mid.x, -0.3 - hi.y * k, -mid.z + lift))
    return root

def bm_box(bm, c, s, rot=None):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=Vector(s), verts=vs)
    if rot is not None: bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=rot, verts=vs)
    bmesh.ops.translate(bm, vec=Vector(c), verts=vs)
    return vs

def sword(c, name, m_blade, m_grip, length=2.6, wood=False):
    bm = bmesh.new()
    bm_box(bm, (0, 0, 0.35 + length * 0.35), (0.26 if wood else 0.22, 0.06, length * 0.7))
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=0.17, radius2=0.0, depth=0.3)["verts"]
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(math.radians(45), 4, 'Z'), verts=vs)
    bmesh.ops.scale(bm, vec=Vector((1.0, 0.35, 1.0)), verts=vs)
    bmesh.ops.translate(bm, vec=Vector((0, 0, 0.35 + length * 0.7 + 0.15)), verts=vs)
    blade = mesh_ob(name + "_Blade", bm, c, m_blade)
    bm = bmesh.new()
    bm_box(bm, (0, 0, 0.32), (0.62, 0.1, 0.09))
    bm_box(bm, (0, 0, 0.08), (0.08, 0.08, 0.44))
    vs = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.08)["verts"]
    bmesh.ops.translate(bm, vec=Vector((0, 0, -0.16)), verts=vs)
    grip = mesh_ob(name + "_Grip", bm, c, m_grip)
    for o in (blade, grip): o.modifiers.new("b", 'BEVEL').width = 0.015
    return [blade, grip]

def build_symbol(kind, c, chapter):
    steel = mat("ACH_Steel", (0.75, 0.77, 0.8), 0.25, 1.0)
    leather = mat("ACH_Leather", (0.3, 0.17, 0.09), 0.7)
    oak = mat("ACH_Oak", (0.5, 0.34, 0.18), 0.7)
    gold = mat("ACH_Gold", METAL["gold"], 0.3, 1.0)
    if kind == "light":
        # Swallowed by Light: a burst of rays round a white core
        core = mat("ACH_Light", (1, 0.95, 0.8), 0.5, 0, (1, 0.9, 0.6), 8.0)
        bm = bmesh.new()
        vs = bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=0.45)["verts"]
        for i in range(16):
            a = i * math.tau / 16; L = 1.3 if i % 2 == 0 else 0.95
            vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=0.12, radius2=0.0, depth=L)["verts"]
            bmesh.ops.translate(bm, vec=Vector((0, 0, 0.45 + L / 2)), verts=vs)
            bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(a, 4, 'Y'), verts=vs)
        ob = mesh_ob("Burst", bm, c, core); ob.location = (0, -0.4, 0)
        return None
    if kind == "sun":
        # the Sunscar's sun: a gold disc with straight and wavy rays, high over the dunes
        sun = mat("ACH_Sun", (1.0, 0.72, 0.25), 0.35, 1.0, (1.0, 0.55, 0.15), 0.6)
        bm = bmesh.new()
        vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=48, radius1=0.62, radius2=0.62, depth=0.14)["verts"]
        bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(math.radians(90), 4, 'X'), verts=vs)
        for i in range(12):
            a = i * math.tau / 12; L = 0.62 if i % 2 == 0 else 0.42
            vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=0.13, radius2=0.0, depth=L)["verts"]
            bmesh.ops.scale(bm, vec=Vector((1.0, 0.4, 1.0)), verts=vs)
            bmesh.ops.translate(bm, vec=Vector((0, 0, 0.72 + L / 2)), verts=vs)
            bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(a, 4, 'Y'), verts=vs)
        o = mesh_ob("Sun", bm, c, sun); o.location = (0, -0.3, 0.3)
        o.modifiers.new("b", 'BEVEL').width = 0.02
        return None
    if kind == "lure":
        # the Moonbound's lure: a curved stalk and a glowing bulb over open jaws
        glow = mat("ACH_Lure", (0.7, 1, 0.9), 0.4, 0, (0.5, 1, 0.85), 10.0)
        dark = mat("ACH_Flesh", (0.12, 0.2, 0.22), 0.6)
        tooth = mat("ACH_Tooth", (0.9, 0.88, 0.8), 0.4)
        curve = bpy.data.curves.new("Stalk", 'CURVE'); curve.dimensions = '3D'; curve.bevel_depth = 0.06; curve.bevel_resolution = 4
        sp = curve.splines.new('BEZIER'); sp.bezier_points.add(2)
        for p, co in zip(sp.bezier_points, [(-0.9, 0, -0.9), (-0.6, 0, 0.6), (0.35, 0, 0.75)]):
            p.co = co; p.handle_left_type = p.handle_right_type = 'AUTO'
        st = bpy.data.objects.new("Stalk", curve); c.objects.link(st); curve.materials.append(dark); st.location.y = -0.35
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=0.32)
        b = mesh_ob("Bulb", bm, c, glow); b.location = (0.45, -0.4, 0.45)
        # the open maw below: a black gullet, fleshy lips and curved rows of needle teeth
        gullet = mat("ACH_Gullet", (0.16, 0.03, 0.05), 0.8)
        bm = bmesh.new(); vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=48, radius1=1.25, radius2=1.25, depth=0.05)["verts"]
        bmesh.ops.scale(bm, vec=Vector((1.0, 0.42, 1.0)), verts=vs)
        g = mesh_ob("Gullet", bm, c, gullet); g.rotation_euler = (math.radians(90), 0, 0); g.location = (0, -0.25, -0.95)
        for lip, zc, sign in (("Upper", -0.95, 1), ("Lower", -0.95, -1)):
            for i in range(9):
                t = (i + 0.5) / 9; a = math.pi * t
                x = -1.15 * math.cos(a); z = zc + sign * 0.5 * math.sin(a)
                h = 0.28 + 0.22 * math.sin(a)
                bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=0.07, radius2=0.0, depth=h)
                tt = mesh_ob("Tooth", bm, c, tooth)
                tt.location = (x, -0.35, z - sign * h / 2 + sign * 0.05); tt.rotation_euler = (0 if sign < 0 else math.pi, 0, 0)
        return None
    if kind == "swords":
        objs = sword(c, "SwordA", oak, leather, 2.5, True) + sword(c, "SwordB", oak, leather, 2.5, True)
        for o in objs[:2]:
            o.rotation_euler = (0, math.radians(35), 0)
        for o in objs[2:]:
            o.rotation_euler = (0, math.radians(-35), 0)
        for o in objs: o.location = (0, -0.4, -1.0); o.location.y = -0.4 if "A" in o.name else -0.55
        return None
    if kind == "dagger":
        objs = sword(c, "Dagger", steel, leather, 3.0)
        for o in objs: o.rotation_euler = (0, math.radians(-35), 0); o.location = (0.5, -0.45, -1.45)
        # the blade snapped: the tip lies apart
        tip = objs[0].copy(); tip.data = objs[0].data.copy(); c.objects.link(tip)
        for ob, keep_top in ((tip, True), (objs[0], False)):
            bm = bmesh.new(); bm.from_mesh(ob.data)
            # a slanted break across the blade
            r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector((0, 0, 1.6)),
                                       plane_no=Vector((0.35, 0, 1)).normalized(), clear_inner=keep_top, clear_outer=not keep_top)
            bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])
            bm.to_mesh(ob.data); bm.free()
        # the tip knocked a little off the line of the blade, a gap at the break
        tip.rotation_euler = (0, math.radians(-31), 0); tip.location = (0.5 - 0.09, -0.5, -1.45 + 0.12)
        return None
    if kind == "amulet":
        # Recognised: Vaelor's medallion falling, its chain broken, the rune on it lit
        rune = mat("ACH_Rune", (0.7, 0.6, 1.0), 0.4, 0, (0.6, 0.5, 1.0), 6.0)
        bm = bmesh.new()
        vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=48, radius1=0.6, radius2=0.6, depth=0.12)["verts"]
        bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(math.radians(90), 4, 'X'), verts=vs)
        d = mesh_ob("Disc", bm, c, gold); d.location = (0, -0.4, -0.2); d.rotation_euler = (0, math.radians(-15), 0)
        d.modifiers.new("b", 'BEVEL').width = 0.03
        bm = bmesh.new()
        for i in range(3):   # a three-armed rune
            a = i * math.tau / 3 + math.radians(90)
            bm_box(bm, (math.cos(a) * 0.2, 0, math.sin(a) * 0.2), (0.07, 0.04, 0.42), Matrix.Rotation(-a + math.radians(90), 4, 'Y'))
        r = mesh_ob("Rune", bm, c, rune); r.location = (0, -0.48, -0.2); r.rotation_euler = (0, math.radians(-15), 0)
        for k in range(9):   # the broken chain trailing up
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.09, radius2=0.09, depth=0.03)
            l = mesh_ob("Link", bm, c, gold)
            l.location = (0.12 + k * 0.08 + math.sin(k * 0.9) * 0.05, -0.4, 0.5 + k * 0.13)
            l.rotation_euler = (math.radians(90) if k % 2 else 0, 0, math.radians(30))
            l.modifiers.new("w", 'WIREFRAME').thickness = 0.04
        return None
    if kind == "ledger":
        # the guild's register, open, with the quill laid across it
        cover = mat("ACH_Cover", (0.35, 0.12, 0.08), 0.6); page = mat("ACH_Page", (0.92, 0.88, 0.76), 0.8)
        ink = mat("ACH_Ink", (0.08, 0.07, 0.07), 0.6); feather = mat("ACH_Feather", (0.93, 0.92, 0.88), 0.7)
        for side in (-1, 1):
            rot = Matrix.Rotation(math.radians(side * 8), 4, 'Z')
            bm = bmesh.new(); bm_box(bm, (side * 0.72, 0, 0), (1.42, 0.06, 1.9), rot); o = mesh_ob("Cover", bm, c, cover)
            bm = bmesh.new(); bm_box(bm, (side * 0.68, -0.08, 0), (1.3, 0.12, 1.78), rot); o = mesh_ob("Pages", bm, c, page)
            bm = bmesh.new()
            for k in range(7):
                w = 1.0 if k % 3 else 0.6
                bm_box(bm, (side * 0.68 - (1.0 - w) * 0.5 * side, -0.15, 0.6 - k * 0.2), (w, 0.01, 0.045), rot)
            mesh_ob("Lines", bm, c, ink)
        for o in [o for o in c.objects]: o.location.y += -0.45; o.rotation_euler = (math.radians(-12), 0, 0)
        # the quill: a long tapered feather and a dark nib
        bm = bmesh.new()
        vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.16, radius2=0.01, depth=1.9)["verts"]
        bmesh.ops.scale(bm, vec=Vector((1.0, 0.25, 1.0)), verts=vs)
        q = mesh_ob("Quill", bm, c, feather); q.rotation_euler = (0, math.radians(-40), 0); q.location = (0.55, -0.75, 0.2)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.035, radius2=0.0, depth=0.3)
        n = mesh_ob("Nib", bm, c, ink); n.rotation_euler = (0, math.radians(-40 + 180), 0)
        n.location = (0.55 + math.sin(math.radians(40)) * 1.05, -0.75, 0.2 - math.cos(math.radians(40)) * 1.05)
        return None
    if kind.startswith("rank:"):
        # the guild's rank: a heater shield with the letter on it
        shield(c, mat("ACH_ShieldFace", (0.85, 0.82, 0.74), 0.5), mat("ACH_Steel", (0.75, 0.77, 0.8), 0.25, 1.0))
        letter(c, kind[5:], gold, (0, -0.75, 0.05), 1.5)
        return None
    if kind == "stars":
        # Shook Them Off: the five search stars in an arc, gold, the way the HUD shows them
        for i in range(5):
            a = math.radians(-64 + i * 32); r = 1.4
            bm = bmesh.new(); vs = []
            for k in range(10):
                t = k * math.tau / 10 + math.pi / 2; rr = 0.37 if k % 2 == 0 else 0.15
                vs.append(bm.verts.new((rr * math.cos(t), 0, rr * math.sin(t))))
            f = bm.faces.new(vs)
            ext = bmesh.ops.extrude_face_region(bm, geom=[f])
            bmesh.ops.translate(bm, vec=Vector((0, 0.12, 0)), verts=[v for v in ext["geom"] if isinstance(v, bmesh.types.BMVert)])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            o = mesh_ob("Star%d" % i, bm, c, gold); o.location = (r * math.sin(a), -0.5, r * math.cos(a) - 1.15)
            for p in o.data.polygons: p.use_smooth = False
            o.modifiers.new("b", 'BEVEL').width = 0.02
        return None
    if kind.startswith("level:"):
        # crossed swords behind the level
        for k, side in enumerate((-1, 1)):
            for o in sword(c, "LvlSword%d" % k, steel, leather, 2.7):
                o.rotation_euler = (0, math.radians(side * 38), 0); o.location = (side * -0.85, -0.3 - 0.1 * k, -1.15)
        letter(c, kind[6:], gold, (0, -0.85, 0.0), 1.35)
        return None
    raise ValueError(kind)

def shield(c, m_face, m_edge):
    """a heater shield facing -Y: flat top, sides curving to a point"""
    pts = []
    for i in range(25):
        t = i / 24; a = t * math.pi / 2
        pts.append((1.05 * math.cos(a) ** 0.7, 0.75 - 2.05 * math.sin(a) ** 1.4))
    # top right, down the right side to the point, up the left side, top left
    outline = [(1.05, 0.95)] + pts + [(-x, z) for x, z in reversed(pts[:-1])] + [(-1.05, 0.95)]
    def slab(scale, y, depth, m, name):
        bm = bmesh.new()
        vs = [bm.verts.new((x * scale, y, z * scale + (1 - scale) * 0.2)) for x, z in outline]
        f = bm.faces.new(vs)
        r = bmesh.ops.extrude_face_region(bm, geom=[f])
        bmesh.ops.translate(bm, vec=Vector((0, depth, 0)), verts=[v for v in r["geom"] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        ob = mesh_ob(name, bm, c, m)
        for p in ob.data.polygons: p.use_smooth = False
        ob.modifiers.new("b", 'BEVEL').width = 0.03
        return ob
    slab(1.0, -0.3, 0.2, m_edge, "ShieldEdge")
    slab(0.88, -0.42, 0.2, m_face, "ShieldFace")

def letter(c, text, m, loc, size):
    cu = bpy.data.curves.new("Txt", 'FONT'); cu.body = text; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    cu.size = size; cu.extrude = 0.08; cu.bevel_depth = 0.025
    f = bpy.data.fonts.get("Bfont Regular")
    serif = r"C:\Windows\Fonts\georgiab.ttf"
    if os.path.exists(serif): cu.font = bpy.data.fonts.load(serif, check_existing=True)
    ob = bpy.data.objects.new("Txt", cu); c.objects.link(ob); cu.materials.append(m)
    ob.rotation_euler = (math.radians(90), 0, 0); ob.location = loc
    return ob

def extras(kind, c):
    if kind == "fire":
        fl = mat("ACH_Fire", (1, 0.5, 0.1), 0.5, 0, (1, 0.35, 0.05), 3.0)
        for i, (x, h) in enumerate(((-0.25, 0.9), (0.1, 1.25), (0.35, 0.8))):
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.22, radius2=0.0, depth=h)
            f = mesh_ob("Flame", bm, c, fl); f.location = (x, -1.2, -0.15 + h / 2); f.rotation_euler = (math.radians(90 - 90), 0, 0)
    elif kind == "bowlfire":
        # flames standing up out of a brazier's bowl (Emberfall)
        fl = mat("ACH_BowlFire", (1, 0.55, 0.15), 0.5, 0, (1, 0.4, 0.08), 8.0)
        for i, (x, h) in enumerate(((-0.3, 0.7), (-0.02, 1.1), (0.3, 0.8), (0.14, 0.5), (-0.17, 0.5))):
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.2, radius2=0.0, depth=h)
            f = mesh_ob("Flame", bm, c, fl); f.location = (x, -2.0, 0.85 + h / 2)
    elif kind == "blaze":
        # the fen fire round a tree's foot: tongues of flame of all sizes, the tallest licking up the trunk, sparks over
        fl = mat("ACH_Blaze", (1, 0.42, 0.06), 0.5, 0, (1, 0.3, 0.03), 5.0)
        core = mat("ACH_BlazeCore", (1, 0.8, 0.3), 0.5, 0, (1, 0.7, 0.25), 7.0)
        rnd = random.Random(77)
        for i in range(11):
            x = -0.85 + 1.7 * i / 10 + rnd.uniform(-0.08, 0.08)
            h = (1.5 - abs(x) * 1.1) * rnd.uniform(0.6, 1.0) + 0.25
            r = rnd.uniform(0.13, 0.22)
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=7, radius1=r, radius2=0.0, depth=h)
            f = mesh_ob("Blaze", bm, c, fl); f.location = (x, -1.15 - rnd.uniform(0, 0.15), -1.25 + h / 2)
            f.rotation_euler = (0, rnd.uniform(-0.25, 0.25), 0)
            if abs(x) < 0.5:
                bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=r * 0.5, radius2=0.0, depth=h * 0.55)
                k = mesh_ob("BlazeCore", bm, c, core); k.location = (x, -1.4, -1.25 + h * 0.28)
        for i in range(9):
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.035)
            sp = mesh_ob("Spark", bm, c, core); sp.location = (rnd.uniform(-0.9, 0.9), -1.3, rnd.uniform(0.0, 1.1))
    elif kind == "beam":
        b = mat("ACH_Beam", (1, 0.9, 0.6), 0.5, 0, (1, 0.85, 0.5), 3.0)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.05, radius2=0.45, depth=1.6)
        f = mesh_ob("Beam", bm, c, b); f.rotation_euler = (0, math.radians(-70), 0); f.location = (0.9, -0.2, 1.05)
    elif kind in ("waves", "dunes"):
        # the sea (or the Sunscar's dunes): two bands across the field's foot, their tops rolling, the front one darker
        cols_ = ((0.16, 0.42, 0.55), (0.09, 0.27, 0.4)) if kind == "waves" else ((0.78, 0.52, 0.26), (0.6, 0.36, 0.16))
        for k, (top, y, col) in enumerate(((-0.3, -0.12, cols_[0]), (-0.62, -0.6, cols_[1]))):
            w = mat("ACH_%s%d" % (kind, k), col, 0.35 if kind == "waves" else 0.8)
            # a strip of quads: wave crest on top, the field's circle below
            bm = bmesh.new(); n = 64; cols = []
            for i in range(n + 1):
                x = -1.72 + 3.44 * i / n
                top_z = top + 0.09 * math.sin(i / n * math.tau * 3 + k * 1.3)
                bot_z = min(top_z, -math.sqrt(max(0.0, 1.72 ** 2 - x * x)))
                cols.append((bm.verts.new((x, 0, top_z)), bm.verts.new((x, 0, bot_z))))
            for i in range(n):
                (a, b), (c2, d) = cols[i], cols[i + 1]
                bm.faces.new((a, b, d, c2))   # counter-clockwise seen from -Y: the face looks at the camera
            o = mesh_ob("Sea%d" % k, bm, c, w); o.location.y = y
            for p in o.data.polygons: p.use_smooth = False
    elif kind == "moon":
        mo = mat("ACH_Moon", (0.9, 0.92, 1.0), 0.6, 0, (0.75, 0.82, 1.0), 2.5)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=48, radius1=0.55, radius2=0.55, depth=0.05)
        m = mesh_ob("Moon", bm, c, mo); m.rotation_euler = (math.radians(90), 0, 0); m.location = (0.75, -0.2, 0.8)
    elif kind == "glow":
        g = mat("ACH_Glow", (0.4, 1, 0.85), 0.5, 0, (0.35, 1, 0.8), 1.5)
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=64, radius1=1.35, radius2=1.35, depth=0.02)
        m = mesh_ob("Halo", bm, c, g); m.rotation_euler = (math.radians(90), 0, 0); m.location = (0, -0.05, 0.1)

# ---------- scene ----------
def glare(sc):
    """a soft bloom on the glowing bits (fire, lure, light) through the compositor"""
    try:
        tree = getattr(sc, "compositing_node_group", None)
        if tree is None:
            tree = bpy.data.node_groups.new("IconComp", 'CompositorNodeTree'); sc.compositing_node_group = tree
        tree.nodes.clear()
        rl = tree.nodes.new('CompositorNodeRLayers')
        gl = tree.nodes.new('CompositorNodeGlare')
        out = tree.nodes.new('NodeGroupOutput')
        tree.interface.new_socket("Image", in_out='OUTPUT', socket_type='NodeSocketColor')
        for name, val in (("Type", 'Bloom'), ("Quality", 'High')):
            s = gl.inputs.get(name)
            if s is not None: s.default_value = val
        for name, val in (("Threshold", 1.2), ("Strength", 0.6), ("Size", 0.6)):
            s = gl.inputs.get(name)
            if s is not None: s.default_value = val
        tree.links.new(rl.outputs["Image"], gl.inputs["Image"])
        tree.links.new(gl.outputs["Image"], out.inputs[0])
        return True
    except Exception as e:
        print("glare:", e); return False

def setup():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x = sc.render.resolution_y = SIZE
    sc.render.film_transparent = False
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.06, 0.05, 0.045, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Punchy'
    for o in list(sc.collection.objects):   # strays from earlier runs (only the camera and lights live at the top)
        if o.type not in ('CAMERA', 'LIGHT'): bpy.data.objects.remove(o, do_unlink=True)
    glare(sc)
    cam = bpy.data.objects.get("IconCam") or bpy.data.objects.new("IconCam", bpy.data.cameras.new("IconCam"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 4.3
    cam.location = (0, -12, 0); cam.rotation_euler = (math.radians(90), 0, 0); sc.camera = cam
    for name, loc, energy, size in (("KeyLight", (-4, -7, 5), 900, 4), ("FillLight", (5, -6, -1), 250, 5), ("RimLight", (2, 4, 5), 500, 3)):
        L = bpy.data.objects.get(name) or bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        if L.name not in sc.collection.objects: sc.collection.objects.link(L)
        L.data.energy = energy; L.data.size = size; L.location = loc
        d = Vector((0, 0, 0)) - L.location; L.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

def build(i):
    aid, src, chapter, metal, yaw, pitch, scale, extra = ICONS[i]
    medallion(metal, chapter)
    c = coll("Symbol")
    for d in list(bpy.data.meshes) + list(bpy.data.curves) + list(bpy.data.armatures):
        if d.users == 0: (bpy.data.meshes if isinstance(d, bpy.types.Mesh) else bpy.data.curves if isinstance(d, bpy.types.Curve) else bpy.data.armatures).remove(d)
    if src.endswith(".fbx"):
        frame(import_model(src), c, yaw, pitch, scale)
    else:
        build_symbol(src, c, chapter)
    if extra: extras(extra, c)
    return aid

def render(i, path=None):
    setup()
    aid = build(i)
    os.makedirs(OUT, exist_ok=True)
    sc = bpy.context.scene
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path or os.path.join(OUT, aid + ".png")
    bpy.ops.render.render(write_still=True)
    return sc.render.filepath

def sheet(ids=None, cols=6, cell=256, name="sheet.png"):
    """the rendered icons side by side (for review), each scaled to cell size"""
    import numpy as np
    ids = ids or [e[0] for e in ICONS]
    rows = (len(ids) + cols - 1) // cols
    big = np.zeros((rows * cell, cols * cell, 4), dtype=np.float32); big[..., 3] = 1
    for k, aid in enumerate(ids):
        p = os.path.join(OUT, aid + ".png")
        if not os.path.exists(p): continue
        img = bpy.data.images.load(p, check_existing=False); img.scale(cell, cell)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(cell, cell, 4)
        bpy.data.images.remove(img)
        r, c = divmod(k, cols); y0 = (rows - 1 - r) * cell
        big[y0:y0 + cell, c * cell:(c + 1) * cell] = px
    out = bpy.data.images.new("Sheet", cols * cell, rows * cell)
    out.pixels = big.ravel(); out.filepath_raw = os.path.join(OUT, name); out.file_format = 'PNG'; out.save()
    bpy.data.images.remove(out)
    return os.path.join(OUT, name)

STEAM = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Steam\AchievementIcons"

def export_steam(size=256):
    """the Steamworks uploads: <ID>.jpg (earned) and <ID>_locked.jpg (greyed and darkened), square"""
    import numpy as np
    os.makedirs(STEAM, exist_ok=True)
    sc = bpy.context.scene; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92
    done = []
    for e in ICONS:
        aid = e[0]
        img = bpy.data.images.load(os.path.join(OUT, aid + ".png"), check_existing=False); img.scale(size, size)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
        for suffix, data in (("", px), ("_locked", None)):
            if data is None:
                grey = (px[..., 0] * 0.2126 + px[..., 1] * 0.7152 + px[..., 2] * 0.0722) * 0.5
                data = px.copy(); data[..., 0] = data[..., 1] = data[..., 2] = grey
            out = bpy.data.images.new("Out", size, size); out.pixels = data.ravel()
            path = os.path.join(STEAM, aid + suffix + ".jpg")
            out.file_format = 'JPEG'; out.save(filepath=path, quality=92); bpy.data.images.remove(out)   # as is (no view transform again)
            done.append(path)
        bpy.data.images.remove(img)
    return done

def render_all():
    return [render(i) for i in range(len(ICONS))]
