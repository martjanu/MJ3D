# Chapter X, the canopy kit's second pass (2026-11-09, the interiors audit): the last plain shapes the camp still drew
# (ring posts, zip and lift ropes, the zip line's foot post, plank walks and the storeroom floor, the howler resin, the
# jungle floor a kilometre below). Same style and helpers as canopy_kit.py; its own .blend.
# Blender: X right, Y back (front faces -Y = Unity +Z), Z up; origins at the foot.
#   CK_RingPost   a sparring-ring post: 0.9 m stake, a rope lashing, a strip of red cloth
#   CK_Rope       10 m of twisted rope along +Z, radius 0.04 (scaled to each zip line and the lift)
#   CK_ZipPost    the foot of a zip line: a stake, the rope tied off, a sack bumper to stop on
#   CK_Boardwalk  1 m of plank walk (along Y), 1 m wide, its top at z 0 (tiled along walks, landings, floors)
#   CK_ResinLump  amber resin oozing from a patch of bark (the howler apes' tree)
#   CK_JungleFloor 200 m of the forest floor: low hills of mud, moss and leaf litter, roots
# Run: blender -b --factory-startup --python canopy_kit_extra.py -- build render   (after the user's approval: -- export)
import bpy, math, os, random, sys
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forest_kit as fk
from forest_kit import P, box, cyl, lump, finish

ROOT = fk.ROOT
OUT_CANOPY = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Canopy"
BLEND = ROOT + r"\Blender\CanopyKitExtra.blend"

fk.SPEC.update({
    "bark_jungle": ((0.34, 0.26, 0.19), 0.9), "bark_pale": ((0.46, 0.39, 0.3), 0.9), "liana": ((0.22, 0.32, 0.14), 0.9),
    "jungle_leaf": ((0.18, 0.45, 0.16), 0.85), "jungle_dark": ((0.08, 0.2, 0.1), 0.85),
    "amber": ((0.95, 0.55, 0.12), 0.25), "cloth_red": ((0.55, 0.12, 0.08), 0.95), "sack": ((0.5, 0.42, 0.28), 0.95),
    "litter": ((0.32, 0.22, 0.12), 0.95), "soil_dark": ((0.16, 0.12, 0.08), 0.95),
})
NAMES = []

def piece(at):
    def deco(fn):
        fk.PIECES[fn.__name__] = ("canopy_extra", fn); fk.HOME[fn.__name__] = Vector(at); NAMES.append(fn.__name__); return fn
    return deco

@piece((0, 0, 0))
def CK_RingPost():
    p = P("CK_RingPost"); rnd = random.Random(501)
    cyl(p, (0, 0, -0.1), (0, 0, 0.8), 0.08, "beam", 6, 0.07)
    cyl(p, (0, 0, 0.8), (0, 0, 0.92), 0.07, "beam", 6, 0.0)          # the cut point
    for z in (0.52, 0.6): cyl(p, (0, 0, z), (0, 0, z + 0.05), 0.095, "rope", 6)
    cyl(p, (0.09, 0, 0.56), (0.12, -0.02, 0.3), 0.012, "rope", 4)    # the loose end
    box(p, (0, -0.085, 0.7), (0.07, 0.02, 0.22), "cloth_red", (0.15, 0, rnd.uniform(-0.1, 0.1)))
    return finish(p)

@piece((3, 0, 0))
def CK_Rope():
    """three strands twisting round each other: flat-shaded, it reads as a laid rope even stretched"""
    p = P("CK_Rope")
    seg, turns = 40, 18.0
    for s in range(3):
        bm = p.bm; rings = []
        for i in range(seg + 1):
            z = 10.0 * i / seg; a = 2 * math.pi * (turns * i / seg + s / 3.0)
            c = Vector((math.cos(a) * 0.018, math.sin(a) * 0.018, z))
            rings.append([bm.verts.new(c + Vector((math.cos(2 * math.pi * k / 5 + a) * 0.024, math.sin(2 * math.pi * k / 5 + a) * 0.024, 0))) for k in range(5)])
        for i in range(seg):
            for k in range(5): bm.faces.new((rings[i][k], rings[i][(k + 1) % 5], rings[i + 1][(k + 1) % 5], rings[i + 1][k]))
        bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
        fk._tag(p, [v for r in rings for v in r], "rope")
    return finish(p)

@piece((6, 0, 0))
def CK_ZipPost():
    p = P("CK_ZipPost")
    cyl(p, (0, 0, -0.2), (0, 0, 2.4), 0.13, "beam", 7, 0.11)
    cyl(p, (0, 0, 2.4), (0, 0, 2.5), 0.11, "beam", 7, 0.05)
    for z in (0.5, 2.1): cyl(p, (0, 0, z), (0, 0, z + 0.1), 0.16, "rope", 7)
    cyl(p, (0, -0.12, 2.15), (0, -0.5, 2.2), 0.03, "rope", 4)        # the line, tied off on the uphill side
    lump(p, (0, -0.2, 1.3), (0.24, 0.18, 0.34), "sack", 511, 0.15)   # a stuffed sack to stop on
    cyl(p, (0, -0.15, 1.62), (0, -0.05, 2.1), 0.015, "rope", 4)
    return finish(p)

@piece((9, 0, 0))
def CK_Boardwalk():
    p = P("CK_Boardwalk"); rnd = random.Random(521)
    for i in range(4):
        y = -0.375 + i * 0.25
        box(p, (rnd.uniform(-0.02, 0.02), y, -0.04), (1.0, 0.23, 0.08), "plank" if i % 3 else "plank_old", (0, 0, rnd.uniform(-0.03, 0.03)))
    for x in (-0.38, 0.38): box(p, (x, 0, -0.13), (0.1, 1.0, 0.1), "beam")
    for x in (-0.38, 0.38): box(p, (x, 0.3 if x < 0 else -0.3, 0.002), (0.05, 0.05, 0.01), "iron")   # nail heads
    return finish(p)

@piece((12, 0, 0))
def CK_ResinLump():
    p = P("CK_ResinLump"); rnd = random.Random(531)
    lump(p, (0, 0.04, 0.3), (0.4, 0.06, 0.36), "bark_jungle", 532, 0.15)     # a lifted plate of bark
    lump(p, (0, -0.04, 0.32), (0.22, 0.12, 0.2), "amber", 533, 0.25)
    for i in range(4):
        x = rnd.uniform(-0.2, 0.2); z = rnd.uniform(0.1, 0.45)
        lump(p, (x, -0.06, z), (0.06, 0.05, 0.08), "amber", 534 + i, 0.2)
    for i in range(3):                                                          # drips running down
        x = rnd.uniform(-0.15, 0.15)
        cyl(p, (x, -0.05, 0.25), (x + rnd.uniform(-0.03, 0.03), -0.06, 0.02), 0.025, "amber", 5, 0.015)
    return finish(p)

def _noise(x, y, seed):
    """smooth value noise from a few sines (no extra modules in Blender)"""
    r = random.Random(seed); s = 0.0
    for k in range(5):
        fx, fy, ph = r.uniform(0.01, 0.06) * (k + 1), r.uniform(0.01, 0.06) * (k + 1), r.uniform(0, 6.28)
        s += math.sin(x * fx + ph) * math.cos(y * fy - ph) / (k + 1)
    return s

@piece((0, 300, 0))
def CK_JungleFloor():
    p = P("CK_JungleFloor"); rnd = random.Random(541); bm = p.bm
    n, size = 48, 200.0; step = size / n
    def h(x, y): return 3.5 * _noise(x, y, 542) + 1.2 * _noise(x * 3.1, y * 2.7, 544)
    def edge(i, j): return i in (0, n) or j in (0, n)
    vs = [[bm.verts.new(((i - n / 2) * step + (0 if edge(i, j) else rnd.uniform(-0.6, 0.6)),
                         (j - n / 2) * step + (0 if edge(i, j) else rnd.uniform(-0.6, 0.6)),
                         0.0 if edge(i, j) else h(i * step, j * step)))
           for j in range(n + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(n):
            q = (vs[i][j], vs[i + 1][j], vs[i + 1][j + 1], vs[i][j + 1])
            v = _noise(i * step * 0.6 + 37, j * step * 0.6 - 11, 543) + rnd.uniform(-0.12, 0.12)
            wet = h(i * step, j * step) < -2.2
            key = "mud" if wet else "litter" if v < -0.15 else "moss" if v < 0.6 else "jungle_dark"
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3])):
                f = bm.faces.new(tri); f.material_index = p.mi(key)
    def ground(x, y): return h(x + 100, y + 100)
    # giant buttress roots and fallen trunks, sized to read from a kilometre up
    for k in range(18):
        x, y = rnd.uniform(-85, 85), rnd.uniform(-85, 85); a = rnd.uniform(0, 6.28); L = rnd.uniform(14, 30); r = rnd.uniform(1.2, 2.4)
        x2, y2 = x + math.cos(a) * L, y + math.sin(a) * L
        cyl(p, (x, y, ground(x, y) + r * 0.5), (x2, y2, ground(x2, y2) + r * 0.4), r, "bark_jungle", 7, r * 0.7)
    # thickets of undergrowth
    for k in range(60):
        x, y = rnd.uniform(-95, 95), rnd.uniform(-95, 95)
        lump(p, (x, y, ground(x, y) + 0.8), (rnd.uniform(3, 7), rnd.uniform(3, 7), rnd.uniform(1.5, 3)), rnd.choice(("jungle_leaf", "jungle_dark", "jungle_dark")), 600 + k, 0.3)
    ob = finish(p)
    # finish() recalculates normals, which can turn an open sheet face-down (Blender draws back faces; Unity doesn't):
    # the ground's triangles come first, so point every one of them up
    import bmesh as _bm
    b = _bm.new(); b.from_mesh(ob.data); b.faces.ensure_lookup_table()
    down = [f for f in b.faces[:n * n * 2] if f.normal.z < 0]
    _bm.ops.reverse_faces(b, faces=down); b.to_mesh(ob.data); b.free()
    return ob

# ================================================================ run

def render_mine():
    fk.setup_render()
    fk.render_cards("canopy_extra", cols=3)
    # in place: a stretch of walk with a ring post and a zip foot post on the rope, as the game's camera sees them
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    made = []
    def put(name, loc, rz=0.0, s=(1, 1, 1), rx=0.0):
        o = bpy.data.objects[name].copy(); bpy.context.scene.collection.objects.link(o)
        o.location = Vector(loc); o.rotation_euler = (rx, 0, rz); o.scale = s; o.hide_render = False; made.append(o); return o
    c = Vector((0, -300, 0))
    for k in range(6): put("CK_Boardwalk", c + Vector((0, k * 1.0, 0)), (k % 2) * math.pi, (2.2, 1, 1))
    for k in range(8): a = k * math.tau / 8; put("CK_RingPost", c + Vector((5 + math.cos(a) * 3.6, 2 + math.sin(a) * 3.6, 0)))
    put("CK_ZipPost", c + Vector((-3, 1, 0)))
    put("CK_Rope", c + Vector((-3, 0.5, 2.2)), 0, (0.6, 0.6, 0.8), math.radians(-70))
    put("CK_ResinLump", c + Vector((2, -1.5, 0.4)))
    fk._shoot("canopy_extra_place", tuple(c + Vector((9, -9, 7))), tuple(c + Vector((1, 1.5, 0.5))), lens=35)
    for o in made: bpy.data.objects.remove(o, do_unlink=True)
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o.name != "CK_JungleFloor"
    fk._shoot("canopy_extra_floor", (0, 160, 120), (0, 300, 0), lens=30)

def export_mine():
    os.makedirs(OUT_CANOPY, exist_ok=True)
    for n in NAMES:
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_CANOPY, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    import json
    if "build" in args:
        fk.clear(); faces = fk.build(NAMES); bpy.ops.wm.save_as_mainfile(filepath=BLEND); print("CANOPYEXTRA faces", json.dumps(faces))
    elif "export" in args or "render" in args:
        bpy.ops.wm.open_mainfile(filepath=BLEND)
    if "render" in args: render_mine()
    if "export" in args: export_mine()
