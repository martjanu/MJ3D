# Chapter IX: Ashvale's ruin pieces (2026-10-30; the design: some houses in ruins, scorched walls, rubble, burnt beams).
# They replace the cut-down town walls and forest logs the first ruins pass used (HomecomingBuilder.Ruins).
#   AVR_WallStump      a 2 m run of the town's stone wall broken off at a ragged height (0.5 to 1.5 m), soot up its top;
#                      0.45 m thick, origin at its bottom middle, the face toward -Y (Unity +Z)
#   AVR_WallStumpLow   the same, broken lower (0.3 to 0.8 m), a few fallen blocks at its foot
#   AVR_BurntBeam      a roof beam burnt black, 3 m, one end splintered, lying on the ground; origin its middle
#   AVR_Rubble         a heap of stone blocks, broken roof tiles and a snapped plank; about 2.2 x 1.8 m, origin on the ground
#   AVR_CharredPost    a corner post still standing, burnt, a stub of crossbeam on it; 2.2 m, origin its foot
# Run headless: blender -b --factory-startup --python-expr "exec(open(r'...\ruin_pieces.py').read()); build_all(); render_all()"
# then export_all() (to Art/Props/Ashvale/Ruins).
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\cutscene_props.py").read())

OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Props\Ashvale\Ruins"
NAMES = ["AVR_WallStump", "AVR_WallStumpLow", "AVR_BurntBeam", "AVR_Rubble", "AVR_CharredPost"]

def ruin_mats():
    M = mats()
    M.update({
        "stone": mat("AVR_Stone", (0.55, 0.53, 0.5), 0.9), "stonedark": mat("AVR_StoneDark", (0.42, 0.4, 0.38), 0.9),
        "soot": mat("AVR_Soot", (0.09, 0.085, 0.08), 0.95), "char": mat("AVR_Charred", (0.07, 0.06, 0.055), 0.9),
        "ember": mat("AVR_CharredRed", (0.22, 0.08, 0.04), 0.9), "tile": mat("AVR_RoofTile", (0.5, 0.24, 0.17), 0.85),
        "plank": mat("AVR_Plank", (0.36, 0.25, 0.15), 0.85),
    })
    return M

def _wall(M, name, lo, hi, fallen, seed):
    ob = new_obj(name, [M["stone"], M["stonedark"], M["soot"]])
    bm = bmesh.new(); rnd = random.Random(seed)
    W, T, BH, BL = 2.0, 0.45, 0.22, 0.42                     # wall width, thickness, block height, block length
    cols = int(W / BL)
    tops = [rnd.uniform(lo, hi) for _ in range(cols + 1)]
    for i in range(cols + 1):                                  # a ragged top: each column of blocks its own height
        tops[i] = (tops[i] + tops[max(0, i - 1)]) * 0.5 if i else tops[i]
    for col in range(cols + 1):
        x0 = -W / 2 + col * BL
        rows = max(1, int(tops[min(col, cols)] / BH))
        for row in range(rows):
            off = (BL / 2) if row % 2 else 0.0                 # running bond
            x = x0 + off
            if x > W / 2 - 0.05: continue
            w = min(BL - 0.02, W / 2 - x)
            if w < 0.08: continue
            top = row == rows - 1
            mi = 2 if top and rnd.random() < 0.7 else (1 if rnd.random() < 0.35 else 0)
            jitter = rnd.uniform(-0.015, 0.015)
            box(bm, (x + w / 2, jitter, row * BH + BH / 2), (w, T + rnd.uniform(-0.02, 0.02), BH - 0.015), mi)
    for k in range(fallen):                                     # blocks fallen at its foot
        x = rnd.uniform(-W / 2, W / 2); y = rnd.choice((-1, 1)) * rnd.uniform(0.4, 0.9)
        rot = Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-0.4, 0.4), 4, 'X')
        box(bm, (x, y, 0.1), (BL * 0.9, T * 0.8, BH * 0.9), rnd.choice((0, 1, 2)), rot)
    return finish(ob, bm, 0.02)

def wall_stump(M): return _wall(M, "AVR_WallStump", 0.5, 1.5, 2, 11)
def wall_stump_low(M): return _wall(M, "AVR_WallStumpLow", 0.3, 0.8, 5, 12)

def burnt_beam(M):
    ob = new_obj("AVR_BurntBeam", [M["char"], M["ember"]])
    bm = bmesh.new(); rnd = random.Random(21)
    L = 3.0
    box(bm, (0, 0, 0.11), (0.22, L, 0.22), 0, Matrix.Rotation(math.radians(3), 4, 'Z'))
    for k in range(5):                                          # charred cracks and glowing seams
        y = -L / 2 + 0.4 + k * 0.55
        box(bm, (rnd.uniform(-0.05, 0.05), y, 0.225), (0.18, 0.04, 0.01), 1)
    for k in range(4):                                          # the splintered end
        a = k * 1.57 + 0.3
        cyl(bm, (math.cos(a) * 0.06, L / 2, 0.11 + math.sin(a) * 0.06), (math.cos(a) * 0.08, L / 2 + rnd.uniform(0.15, 0.35), 0.11 + math.sin(a) * 0.08), 0.04, 0, 5, r2=0.005)
    return finish(ob, bm, 0.015)

def rubble(M):
    ob = new_obj("AVR_Rubble", [M["stone"], M["stonedark"], M["tile"], M["plank"], M["soot"]])
    bm = bmesh.new(); rnd = random.Random(31)
    for k in range(34):                                         # the heap: blocks piled higher in the middle
        r = rnd.uniform(0, 1) ** 0.7
        a = rnd.uniform(0, 6.28)
        x, y = math.cos(a) * r * 1.0, math.sin(a) * r * 0.8
        z = (1 - r) * 0.95 + 0.1
        rot = Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-0.6, 0.6), 4, 'X')
        box(bm, (x, y, z), (rnd.uniform(0.25, 0.42), rnd.uniform(0.2, 0.3), rnd.uniform(0.16, 0.22)), rnd.choice((0, 0, 1, 4)), rot)
    for k in range(10):                                         # broken roof tiles
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0.3, 1.1)
        box(bm, (math.cos(a) * r, math.sin(a) * r, 0.04 + rnd.uniform(0, 0.2)), (0.24, 0.14, 0.03), 2,
            Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-0.5, 0.5), 4, 'Y'))
    box(bm, (0.3, -0.2, 0.45), (1.6, 0.16, 0.05), 3, Matrix.Rotation(math.radians(25), 4, 'Z') @ Matrix.Rotation(math.radians(-18), 4, 'Y'))  # a snapped plank
    return finish(ob, bm, 0.012)

def charred_post(M):
    ob = new_obj("AVR_CharredPost", [M["char"], M["ember"], M["iron"]])
    bm = bmesh.new()
    box(bm, (0, 0, 1.0), (0.22, 0.22, 2.0), 0, Matrix.Rotation(math.radians(4), 4, 'Y'))
    for k, (dx, dy, h) in enumerate(((0.05, 0.04, 0.22), (-0.06, 0.02, 0.14), (0.0, -0.06, 0.1))):   # its burnt-off top, splintered
        cyl(bm, (dx, dy, 1.98), (dx * 1.3, dy * 1.3, 2.0 + h), 0.05, 0, 5, r2=0.008)
    box(bm, (0.35, 0, 1.75), (0.6, 0.18, 0.18), 0, Matrix.Rotation(math.radians(-12), 4, 'Y'))  # a stub of crossbeam
    for z in (0.6, 1.2): box(bm, (0, -0.112, z), (0.16, 0.01, 0.05), 1)                            # glowing seams
    box(bm, (0.02, 0, 1.6), (0.24, 0.24, 0.04), 2)                                                # an iron strap
    return finish(ob, bm, 0.012)

def build_all():
    for o in [o for o in bpy.data.objects if o.type == 'MESH']: bpy.data.objects.remove(o, do_unlink=True)
    M = ruin_mats()
    objs = [wall_stump(M), wall_stump_low(M), burnt_beam(M), rubble(M), charred_post(M)]
    for i, o in enumerate(objs): o.location = (i * 2.8 - 5.6, 0, 0)
    return [o.name for o in objs]

def render_all():
    sc = bpy.context.scene; sc.render.resolution_x = 1400; sc.render.resolution_y = 700
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    cam = bpy.data.objects.get("PrevCam") or bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("PrevSun") or bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN'))
    if sun.name not in sc.collection.objects: sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 4
    sc.camera = cam; cam.data.lens = 30
    cam.location = (0.0, -9.5, 4.2); d = Vector((0, 0, 0.6)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, "ruin_pieces.png")
    bpy.ops.render.render(write_still=True)
    return sc.render.filepath
