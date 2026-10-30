# Chapter VIII: the old mine's story places (2026-10-30; the hand-drawn levels, MineFloors). All face -Y (Unity +Z),
# origin at the bottom middle, real size:
#   MK_CrystalCluster  a cluster of violet crystal prisms on a rock foot, about 2.4 m tall (the crystal shafts, the hall)
#   MK_Pipes           a 4 m run of two iron pipes on timber trestles, flanged, a valve wheel on a T in the middle (along X)
#   MK_Scaffold        a timber scaffold, 3 x 2 m, 3.2 m tall: four posts, braces, two plank decks and a ladder
#   MK_ChargeCrates    the government's charges: three iron-cornered crates with a red seal, a coil of fuse cord
#   MK_GlowFungus      a clump of pale mushrooms, about 0.6 m (the level's glow comes from the Unity material)
#   MK_Trough          a pit ponies' trough and a hay bale beside it
#   MK_LiftCage        a timber lift cage, 2 x 2 m, 2.6 m tall, barred on three sides, open at the front, chains up to a hook
# Run headless: blender -b --factory-startup --python-expr "exec(open(r'...\mine_pieces.py').read()); build_all(); render_all()"
# then export_all() (to Art/Props/Mine).
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\cutscene_props.py").read())

OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Props\Mine"
NAMES = ["MK_CrystalCluster", "MK_Pipes", "MK_Scaffold", "MK_ChargeCrates", "MK_GlowFungus", "MK_Trough", "MK_LiftCage"]

def mine_mats():
    M = mats()
    M.update({
        "crystal": mat("MK_Crystal", (0.55, 0.25, 0.85), 0.15), "crystaldark": mat("MK_CrystalDeep", (0.32, 0.12, 0.55), 0.2),
        "rock": mat("MK_Rock", (0.36, 0.34, 0.33), 0.9), "timber": mat("MK_Timber", (0.4, 0.29, 0.17), 0.85),
        "timberdark": mat("MK_TimberDark", (0.26, 0.18, 0.1), 0.85), "pipe": mat("MK_PipeIron", (0.24, 0.2, 0.17), 0.55, 0.6),
        "rust": mat("MK_Rust", (0.2, 0.12, 0.08), 0.7, 0.5), "seal": mat("MK_RedSeal", (0.6, 0.08, 0.06), 0.6),
        "fuse": mat("MK_Fuse", (0.18, 0.16, 0.13), 0.9), "cap": mat("MK_FungusCap", (0.7, 0.88, 0.82), 0.5),
        "stem": mat("MK_FungusStem", (0.85, 0.84, 0.76), 0.7), "hay": mat("MK_Hay", (0.75, 0.62, 0.3), 0.95),
    })
    return M

def crystal_cluster(M):
    ob = new_obj("MK_CrystalCluster", [M["crystal"], M["crystaldark"], M["rock"]])
    bm = bmesh.new(); rnd = random.Random(41)
    lump(bm, (0, 0, 0.18), (0.9, 0.75, 0.3), 2, 3, 0.3)
    spec = [(0, 0, 2.4, 0.26, 0, 0), (0.35, 0.1, 1.7, 0.2, 18, 30), (-0.38, 0.05, 1.5, 0.19, -20, 10), (0.15, -0.35, 1.2, 0.16, 12, -25),
            (-0.15, 0.38, 1.3, 0.17, -14, 160), (0.55, -0.25, 0.9, 0.13, 32, -40), (-0.6, -0.3, 0.8, 0.12, -35, -120), (0.05, 0.6, 0.85, 0.12, 5, 200)]
    for i, (x, y, h, r, tilt, yaw) in enumerate(spec):
        rot = Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'Y')
        top = rot @ Vector((0, 0, h)); base = Vector((x, y, 0.15))
        cyl(bm, base, base + top * 0.82, r, 1 if i % 3 == 2 else 0, 6)            # the prism
        cyl(bm, base + top * 0.82, base + top, r, 1 if i % 3 == 2 else 0, 6, r2=0.01)   # its point
    return finish(ob, bm, 0.01)

def pipes(M):
    ob = new_obj("MK_Pipes", [M["pipe"], M["rust"], M["timber"]])
    bm = bmesh.new()
    for x in (-1.6, 0.0, 1.6):                                         # trestles
        for dx in (-0.12, 0.12):
            box(bm, (x + dx, 0, 0.42), (0.08, 0.6, 0.84), 2, Matrix.Rotation(math.radians(8 if dx > 0 else -8), 4, 'Y'))
        box(bm, (x, 0, 0.86), (0.36, 0.7, 0.08), 2)
    cyl(bm, (-2, 0.15, 1.02), (2, 0.15, 1.02), 0.12, 0, 14)            # the big pipe
    cyl(bm, (-2, -0.18, 0.98), (2, -0.18, 0.98), 0.08, 1, 12)          # the small one, rusted
    for x in (-1.3, 0.0, 1.3):                                         # flanges
        cyl(bm, (x - 0.03, 0.15, 1.02), (x + 0.03, 0.15, 1.02), 0.17, 0, 14)
    cyl(bm, (0.5, 0.15, 1.02), (0.5, 0.15, 1.55), 0.1, 0, 12)          # the T up to the valve
    cyl(bm, (0.5, 0.15, 1.55), (0.5, 0.15, 1.6), 0.26, 0, 18)          # the wheel's rim (flat on top)
    for a in range(4):
        ang = a * math.pi / 2
        box(bm, (0.5 + math.cos(ang) * 0.12, 0.15 + math.sin(ang) * 0.12, 1.6), (0.24 if a % 2 == 0 else 0.03, 0.03 if a % 2 == 0 else 0.24, 0.03), 0)
    return finish(ob, bm, 0.008)

def scaffold(M):
    ob = new_obj("MK_Scaffold", [M["timber"], M["timberdark"], M["iron"]])
    bm = bmesh.new()
    for x in (-1.4, 1.4):
        for y in (-0.9, 0.9):
            box(bm, (x, y, 1.6), (0.14, 0.14, 3.2), 0)                 # posts
    for z in (1.6, 3.0):
        for y in (-0.9, 0.9): box(bm, (0, y, z - 0.08), (2.95, 0.1, 0.12), 1)
        for i in range(9): box(bm, (-1.3 + i * 0.325, 0, z), (0.3, 1.9, 0.05), 0 if i % 3 else 1)   # deck planks
    for y in (-0.9, 0.9):                                              # cross braces
        box(bm, (0, y + (0.05 if y > 0 else -0.05), 0.8), (3.2, 0.06, 0.1), 1, Matrix.Rotation(math.radians(28), 4, 'Y'))
    for i in range(7):                                                 # the ladder at the front
        box(bm, (1.0, -1.05, 0.25 + i * 0.42), (0.5, 0.05, 0.05), 1)
    for x in (0.76, 1.24): box(bm, (x, -1.05, 1.5), (0.06, 0.06, 3.0), 0)
    for x in (-1.4, 1.4):
        for z in (1.5, 2.9): box(bm, (x, 0, z), (0.18, 1.9, 0.04), 2)  # iron straps
    return finish(ob, bm, 0.01)

def charge_crates(M):
    ob = new_obj("MK_ChargeCrates", [M["timberdark"], M["iron"], M["seal"], M["fuse"], M["rope"]])
    bm = bmesh.new()
    for (x, y, z, yaw) in ((-0.45, 0, 0.25, 4), (0.45, 0.05, 0.25, -6), (0.0, 0.02, 0.75, 12)):
        rot = Matrix.Rotation(math.radians(yaw), 4, 'Z')
        box(bm, (x, y, z), (0.8, 0.5, 0.5), 0, rot)
        for sx in (-1, 1):
            for sz in (-1, 1):
                off = rot @ Vector((sx * 0.38, 0, sz * 0.23))
                box(bm, (x + off.x, y + off.y, z + off.z), (0.07, 0.53, 0.07), 1, rot)   # iron corners
        f = rot @ Vector((0, -0.255, 0.04))
        box(bm, (x + f.x, y + f.y, z + f.z), (0.2, 0.01, 0.16), 2, rot)                  # the red seal
    for i in range(14):                                                 # the fuse cord: a coil on the ground, its end off to the side
        a = i * 0.9; r = 0.18 + i * 0.012
        cyl(bm, (0.95 + math.cos(a) * r, -0.3 + math.sin(a) * r, 0.03), (0.95 + math.cos(a + 0.9) * (r + 0.012), -0.3 + math.sin(a + 0.9) * (r + 0.012), 0.03), 0.018, 3, 5)
    return finish(ob, bm, 0.008)

def glow_fungus(M):
    ob = new_obj("MK_GlowFungus", [M["stem"], M["cap"]])
    bm = bmesh.new(); rnd = random.Random(73)
    for i in range(8):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0, 0.28); h = rnd.uniform(0.18, 0.55); r = h * rnd.uniform(0.35, 0.5)
        x, y = math.cos(a) * d, math.sin(a) * d
        cyl(bm, (x, y, 0), (x + rnd.uniform(-0.04, 0.04), y, h), r * 0.22, 0, 8, r2=r * 0.16)
        lump(bm, (x, y, h), (r, r, r * 0.45), 1, 100 + i, 0.08, 2)
    return finish(ob, bm, 0)

def trough(M):
    ob = new_obj("MK_Trough", [M["timber"], M["timberdark"], M["hay"], M["iron"]])
    bm = bmesh.new()
    box(bm, (0, 0, 0.06), (1.6, 0.5, 0.05), 1)                          # bottom
    for y in (-0.23, 0.23): box(bm, (0, y, 0.25), (1.6, 0.05, 0.4), 0, Matrix.Rotation(math.radians(8 if y > 0 else -8), 4, 'X'))
    for x in (-0.78, 0.78): box(bm, (x, 0, 0.25), (0.05, 0.5, 0.4), 1)
    for x in (-0.6, 0.6):
        for y in (-0.2, 0.2): box(bm, (x, y, 0.02), (0.08, 0.08, 0.06), 1)
    for x in (-0.4, 0.4): box(bm, (x, 0, 0.42), (0.04, 0.56, 0.04), 3)  # iron bands
    box(bm, (1.45, 0.35, 0.23), (0.9, 0.5, 0.45), 2, Matrix.Rotation(math.radians(20), 4, 'Z'))   # the hay bale
    for dx in (-0.2, 0.2):
        c = Matrix.Rotation(math.radians(20), 4, 'Z') @ Vector((dx, 0, 0))
        box(bm, (1.45 + c.x, 0.35 + c.y, 0.23), (0.03, 0.52, 0.47), 4, Matrix.Rotation(math.radians(20), 4, 'Z'))   # its twine
    return finish(ob, bm, 0.01)

def lift_cage(M):
    ob = new_obj("MK_LiftCage", [M["timber"], M["timberdark"], M["iron"]])
    bm = bmesh.new()
    box(bm, (0, 0, 0.06), (2.0, 2.0, 0.12), 1)                          # floor
    box(bm, (0, 0, 2.55), (2.1, 2.1, 0.1), 1)                           # roof
    for x in (-0.95, 0.95):
        for y in (-0.95, 0.95): box(bm, (x, y, 1.3), (0.12, 0.12, 2.5), 0)   # corner posts
    for side in ((0, 0.95, 0), (-0.95, 0, 90), (0.95, 0, 90)):          # bars on three sides (the front, -Y, is open)
        sx, sy, yaw = side
        for i in range(7):
            t = -0.75 + i * 0.25
            px, py = (t, sy) if yaw == 0 else (sx, t)
            cyl(bm, (px, py, 0.12), (px, py, 2.5), 0.025, 2, 6)
        for z in (0.12, 1.25):
            if yaw == 0: box(bm, (0, sy, z + 0.05), (1.9, 0.08, 0.1), 1)
            else: box(bm, (sx, 0, z + 0.05), (0.08, 1.9, 0.1), 1)
    box(bm, (0, -0.95, 1.25), (1.9, 0.08, 0.1), 1)                      # a rail across the open front
    for (x, y) in ((-0.8, -0.8), (0.8, -0.8), (-0.8, 0.8), (0.8, 0.8)):  # chains up to the hook
        for k in range(8):
            t0, t1 = k / 8, (k + 1) / 8
            a = Vector((x * (1 - t0), y * (1 - t0), 2.6 + t0 * 1.6)); b = Vector((x * (1 - t1), y * (1 - t1), 2.6 + t1 * 1.6))
            cyl(bm, a, b, 0.03, 2, 5)
    cyl(bm, (0, 0, 4.2), (0, 0, 4.5), 0.1, 2, 8)                        # the hook's eye
    return finish(ob, bm, 0.01)

def build_all():
    for o in [o for o in bpy.data.objects if o.type == 'MESH']: bpy.data.objects.remove(o, do_unlink=True)
    M = mine_mats()
    objs = [crystal_cluster(M), pipes(M), scaffold(M), charge_crates(M), glow_fungus(M), trough(M), lift_cage(M)]
    xs = [-10.5, -6.8, -2.6, 1.2, 3.6, 6.2, 10.0]
    for o, x in zip(objs, xs): o.location = (x, 0, 0)
    return [o.name for o in objs]

def render_all():
    sc = bpy.context.scene; sc.render.resolution_x = 1800; sc.render.resolution_y = 760
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    cam = bpy.data.objects.get("PrevCam") or bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("PrevSun") or bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN'))
    if sun.name not in sc.collection.objects: sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 4
    sc.camera = cam; cam.data.lens = 28
    cam.location = (0.0, -17.0, 6.5); d = Vector((0, 0, 1.3)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, "mine_pieces.png")
    bpy.ops.render.render(write_still=True)
    return sc.render.filepath
