# Chapter IX: the hero's homestead taken over as the revolutionaries' base (2026-10-30; the design: maps and letters on
# the walls, crates of supplies, a table of plans, the hero's bed taken, sacks by the fence; funny, but little broken).
#   HB_MapSpread  a big map spread over the kitchen table: parchment with roads and a river inked on, stones holding the
#                 corners, a dagger pinning the middle, a candle stub; 1.6 x 1.0 m, origin under it (set on a table top)
#   HB_MapBoard   a plank board to hang on a wall: a pinned map, four letters, red string between pins; 1.5 x 1.0 m,
#                 facing -Y (Unity +Z), origin at its bottom middle
#   HB_Crates     a stack of iron-bound supply crates and a small cask; about 1.6 x 1 x 1.5 m, origin on the ground
#   HB_Sacks      three slumped grain sacks tied at the neck; about 1.6 x 0.8 m, origin on the ground
#   HB_Bedroll    someone's things on the hero's bed: a rolled blanket, a pack, a pair of boots; origin on the mattress
# Run headless:  blender -b --python-expr "exec(open(r'...\base_props.py').read()); build_all(); render_all()"; after
# approval export_all() (to Art/Resources/HomeBase, loaded at runtime by Homecoming.HomeBase).
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\cutscene_props.py").read())

OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\HomeBase"
NAMES = ["HB_MapSpread", "HB_MapBoard", "HB_Crates", "HB_Sacks", "HB_Bedroll"]

def base_mats():
    M = mats()
    M.update({
        "parch": mat("HB_Parchment", (0.86, 0.78, 0.6), 0.95), "ink": mat("HB_Ink", (0.12, 0.1, 0.1), 0.9),
        "river": mat("HB_InkBlue", (0.2, 0.32, 0.55), 0.9), "red": mat("HB_RedString", (0.65, 0.1, 0.08), 0.8),
        "stone": mat("HB_Stone", (0.45, 0.44, 0.42), 0.9), "wax": mat("HB_Candle", (0.92, 0.88, 0.75), 0.8),
        "sack": mat("HB_Sackcloth", (0.66, 0.58, 0.42), 0.97), "blanket": mat("HB_Blanket", (0.35, 0.18, 0.15), 0.95),
        "leather": mat("HB_Leather", (0.32, 0.22, 0.14), 0.8), "steel": mat("HB_Steel", (0.6, 0.62, 0.65), 0.35, 0.8),
    })
    return M

def ink_line(bm, pts, z, w, mi):
    for a, b in zip(pts, pts[1:]):
        a, b = Vector(a), Vector(b); d = b - a
        ang = math.atan2(d.y, d.x)
        box(bm, ((a.x + b.x) / 2, (a.y + b.y) / 2, z), (d.length + w, w, 0.002), mi, Matrix.Rotation(ang, 4, 'Z'))

def map_spread(M):
    ob = new_obj("HB_MapSpread", [M["parch"], M["ink"], M["river"], M["stone"], M["steel"], M["wax"], M["leather"]])
    bm = bmesh.new()
    box(bm, (0, 0, 0.004), (1.6, 1.0, 0.008), 0)                                                      # the sheet
    box(bm, (0.78, 0.0, 0.012), (0.06, 1.0, 0.024), 0)                                                # its curled edge
    ink_line(bm, [(-0.7, -0.35), (-0.3, -0.1), (0.1, -0.2), (0.6, 0.3)], 0.0095, 0.012, 1)              # the roads
    ink_line(bm, [(-0.2, 0.42), (-0.1, 0.0), (0.25, -0.15), (0.4, -0.45)], 0.0095, 0.01, 1)
    ink_line(bm, [(-0.75, 0.3), (-0.4, 0.2), (0.0, 0.3), (0.35, 0.15), (0.75, 0.2)], 0.0096, 0.03, 2)  # the river
    for x, y in ((-0.3, -0.1), (0.1, -0.2), (0.6, 0.3)):                                             # towns: ink rings
        cyl(bm, (x, y, 0.008), (x, y, 0.011), 0.035, 1, 10)
    for x, y in ((-0.72, -0.44), (0.72, -0.44), (-0.72, 0.44), (0.7, 0.44)):                          # stones on the corners
        lump(bm, (x, y, 0.035), (0.06, 0.05, 0.035), 3, int(x * 10 + y * 7), 0.25, 1)
    box(bm, (0.1, -0.2, 0.09), (0.02, 0.04, 0.16), 4, Matrix.Rotation(math.radians(8), 4, 'X'))       # the dagger pinning Ashvale
    box(bm, (0.1, -0.2, 0.18), (0.11, 0.03, 0.02), 4)
    cyl(bm, (0.1, -0.2, 0.19), (0.1, -0.2, 0.28), 0.015, 6, 6)
    cyl(bm, (-0.45, 0.32, 0.008), (-0.45, 0.32, 0.03), 0.05, 4, 10)                                   # a candle stub in its dish
    cyl(bm, (-0.45, 0.32, 0.03), (-0.45, 0.32, 0.11), 0.022, 5, 8)
    return finish(ob, bm, 0.003)

def map_board(M):
    ob = new_obj("HB_MapBoard", [M["wood"], M["wooddark"], M["parch"], M["ink"], M["red"], M["river"]])
    bm = bmesh.new()
    for i in range(5): box(bm, (-0.6 + i * 0.3, 0, 0.5), (0.29, 0.04, 1.0), i % 2)                   # five planks
    box(bm, (0, 0.025, 0.25), (1.5, 0.03, 0.06), 1); box(bm, (0, 0.025, 0.8), (1.5, 0.03, 0.06), 1)   # the battens behind
    box(bm, (-0.25, -0.03, 0.55), (0.75, 0.005, 0.55), 2)                                             # the map
    ink_line(bm, [(-0.55, 0.4), (-0.3, 0.5), (-0.05, 0.7)], 0, 0.01, 3)
    for k, (x, z, w, h) in enumerate(((0.45, 0.78, 0.3, 0.22), (0.5, 0.42, 0.26, 0.3), (-0.5, 0.15, 0.28, 0.2), (0.15, 0.16, 0.24, 0.18))):
        box(bm, (x, -0.03, z), (w, 0.005, h), 2, Matrix.Rotation(math.radians((k * 7) % 11 - 5), 4, 'Y'))   # letters
        for j in range(3): box(bm, (x, -0.034, z + h * 0.25 - j * h * 0.22), (w * 0.7, 0.002, 0.012), 3)
    pins = [(-0.4, 0.62), (-0.1, 0.45), (0.45, 0.78), (0.5, 0.42), (-0.5, 0.15)]
    for x, z in pins: lump(bm, (x, -0.045, z), (0.02, 0.02, 0.02), 4, int(x * 100 + z * 10), 0.0, 1)   # the pins
    for a, b in zip(pins, pins[1:]):                                                                   # red string between the pins
        a3, b3 = Vector((a[0], -0.05, a[1])), Vector((b[0], -0.05, b[1]))
        cyl(bm, a3, b3, 0.004, 4, 4)
    return finish(ob, bm, 0.004)

def crates(M):
    ob = new_obj("HB_Crates", [M["wood"], M["wooddark"], M["iron"]])
    bm = bmesh.new()
    def crate(c, s, yaw):
        R = Matrix.Rotation(math.radians(yaw), 4, 'Z')
        def at(v): return Vector(c) + (R @ Vector(v))
        box(bm, c, s, 0, R)
        for dz in (-s[2] * 0.42, s[2] * 0.42):                                                         # iron bands
            box(bm, at((0, 0, dz)), (s[0] + 0.02, s[1] + 0.02, 0.05), 2, R)
        for sx in (-1, 1):                                                                             # corner posts
            for sy in (-1, 1): box(bm, at((sx * s[0] * 0.47, sy * s[1] * 0.47, 0)), (0.06, 0.06, s[2] + 0.01), 1, R)
    crate((0, 0, 0.3), (0.8, 0.6, 0.6), 0)
    crate((0.82, 0.05, 0.3), (0.7, 0.6, 0.6), 6)
    crate((0.35, 0.0, 0.88), (0.7, 0.55, 0.55), -8)
    cyl(bm, (-0.7, 0.1, 0.0), (-0.7, 0.1, 0.62), 0.25, 0, 12)                                         # a small cask
    for z in (0.12, 0.5): cyl(bm, (-0.7, 0.1, z - 0.02), (-0.7, 0.1, z + 0.02), 0.26, 2, 12)
    return finish(ob, bm, 0.008)

def sacks(M):
    ob = new_obj("HB_Sacks", [M["sack"], M["rope"]])
    bm = bmesh.new()
    for k, (x, y, lean) in enumerate(((0, 0, 0), (0.55, 0.1, 12), (0.25, -0.38, -8))):
        lump(bm, (x, y, 0.28), (0.26, 0.22, 0.3), 0, 40 + k, 0.12, 2)
        lump(bm, (x + math.sin(math.radians(lean)) * 0.1, y, 0.62), (0.1, 0.09, 0.08), 0, 50 + k, 0.15, 1)   # the neck
        cyl(bm, (x, y, 0.55), (x, y, 0.58), 0.11, 1, 10)                                                   # the tie
    return finish(ob, bm, 0)

def bedroll(M):
    ob = new_obj("HB_Bedroll", [M["blanket"], M["leather"], M["canvas"], M["rope"]])
    bm = bmesh.new()
    cyl(bm, (-0.5, 0, 0.13), (0.5, 0, 0.13), 0.13, 0, 12)                                              # the rolled blanket
    for x in (-0.3, 0.3): cyl(bm, (x, 0, 0.13), (x + 0.02, 0, 0.13), 0.14, 3, 12)
    box(bm, (0.15, 0.45, 0.2), (0.45, 0.25, 0.4), 2)                                                   # the pack
    box(bm, (0.15, 0.45, 0.42), (0.47, 0.27, 0.06), 1)
    for x in (-0.35, -0.18):                                                                           # a pair of boots on top
        box(bm, (x, 0.4, 0.27), (0.12, 0.26, 0.08), 1)
        box(bm, (x, 0.32, 0.38), (0.12, 0.11, 0.22), 1)
    return finish(ob, bm, 0.006)

def build_all():
    for o in [o for o in bpy.data.objects if o.type in ('MESH',)]: bpy.data.objects.remove(o, do_unlink=True)
    M = base_mats()
    objs = [map_spread(M), map_board(M), crates(M), sacks(M), bedroll(M)]
    for i, o in enumerate(objs): o.location = (i * 2.2 - 4.4, 0, 0)
    return [o.name for o in objs]

def render_all():
    sc = bpy.context.scene; sc.render.resolution_x = 1400; sc.render.resolution_y = 700
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    cam = bpy.data.objects.get("PrevCam") or bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("PrevSun") or bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN'))
    if sun.name not in sc.collection.objects: sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 4
    sc.camera = cam; cam.data.lens = 30
    cam.location = (0.0, -7.5, 3.6); d = Vector((0, 0, 0.45)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, "base_props.png")
    bpy.ops.render.render(write_still=True)
    return sc.render.filepath
