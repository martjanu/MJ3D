# Chapter VI: the Pit's staff on floor 0 and Old Corvin Ash (2026-10-28, build plan step G), on the prisoners' tools:
#   pit_guard  the guard's body in a charcoal uniform, his helmet kept, a dark red armband, an iron-studded club, keys
#   pit_cook   a commoner in a cook's dirty whites: a soft cap, a long apron with old blood on it, a cleaver
#   corvin     Old Corvin Ash (floor 1, the oldest prisoner): a commoner gone sallow and grey, a long grey beard, a blanket
#              round his shoulders, a walking stick
# Run headless (background Blender, Blender/Nyx.blend): exec(open(r"...\ch6_staff.py").read()); make("pit_guard"); ...
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch6_prisoners.py").read())

@piece
def armband(npc):
    p = bone_at(npc, "upperarm.l") + Vector((0.12, 0, 0))
    part(npc, "armband", "upperarm.l", lambda bm: ring_x(bm, p, 0.115, 0.03, 16, 6), "cape_darkred")

@piece
def studded_club(npc):
    def build(bm):
        cyl(bm, Vector((-0.88, 0.15, 1.05)), Vector((-0.88, -0.7, 1.05)), 0.045, 0.075, 8)
        for k in range(4):
            y = -0.4 - k * 0.09
            for a in (0, 90, 180, 270):
                d = Vector((math.cos(math.radians(a)), 0, math.sin(math.radians(a))))
                ball(bm, Vector((-0.88, y, 1.05)) + d * 0.07, (0.025, 0.025, 0.025))
    part(npc, "club", "handslot.r", build, "wood")
    part(npc, "club_band", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, -0.68, 1.05)), Vector((-0.88, -0.74, 1.05)), 0.08, 0.08, 8), "steel")

@piece
def key_ring(npc):
    part(npc, "keys", "hips", lambda bm: (torus(bm, Vector((0.33, -0.12, 0.62)), 0.06, 0.012, 12, 4, tilt=math.radians(90)),
                                          box(bm, Vector((0.33, -0.13, 0.52)), (0.025, 0.012, 0.12)),
                                          box(bm, Vector((0.36, -0.13, 0.53)), (0.025, 0.012, 0.1), rot=(0, math.radians(20), 0))), "steel")

def apron_sheet(bm, top_z=0.93, bottom_z=0.26, front_y=-0.33, width=0.56, flare=0.18):
    """an apron hanging in front: a sheet bowed out over the belly, a little wider and further out at the hem"""
    rows, cols = 6, 8
    grid = []
    for i in range(rows + 1):
        t = i / rows; z = top_z + (bottom_z - top_z) * t; w = width * (1 + flare * t)
        grid.append([(sj * w, front_y - 0.05 * math.cos(sj * math.pi) - 0.05 * t, z) for sj in [j / cols - 0.5 for j in range(cols + 1)]])
    vf = [[bm.verts.new(Vector(q)) for q in row] for row in grid]
    vb = [[bm.verts.new(Vector((q[0], q[1] + 0.025, q[2]))) for q in row] for row in grid]
    for i in range(rows):
        for j in range(cols):
            bm.faces.new((vf[i][j], vf[i + 1][j], vf[i + 1][j + 1], vf[i][j + 1]))
            bm.faces.new((vb[i][j], vb[i][j + 1], vb[i + 1][j + 1], vb[i + 1][j]))
    for i in range(rows):
        for j in (0, cols):
            bm.faces.new((vf[i][j], vb[i][j], vb[i + 1][j], vf[i + 1][j]))
    for j in range(cols):
        bm.faces.new((vf[rows][j], vf[rows][j + 1], vb[rows][j + 1], vb[rows][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

@piece
def cook_apron(npc):
    part(npc, "apron", "chest", apron_sheet, "apron_cream")
    part(npc, "apron_tie", "chest", lambda bm: cyl(bm, Vector((0, 0, 0.9)), Vector((0, 0, 0.94)), 0.33, 0.33, 16), "apron_cream")
    part(npc, "apron_blood", "chest", lambda bm: (ball(bm, Vector((0.12, -0.385, 0.58)), (0.1, 0.02, 0.13)),
                                                  ball(bm, Vector((-0.15, -0.39, 0.44)), (0.06, 0.02, 0.05))), "blood_dry")

@piece
def cook_cap(npc):
    c, h = head_box(npc)
    part(npc, "cook_cap", "head", lambda bm: (ball(bm, c + Vector((0, 0.05, h.z * 0.95)), (h.x * 0.95, h.y * 0.9, h.z * 0.45), sub=2),
                                              cyl(bm, Vector((0, 0, c.z + h.z * 0.55)), Vector((0, 0, c.z + h.z * 0.75)), h.x * 1.02, h.x * 1.02, 16)), "apron_cream")

@piece
def cleaver(npc):
    part(npc, "cleaver_blade", "handslot.r", lambda bm: box(bm, Vector((-0.88, -0.42, 0.98)), (0.025, 0.32, 0.2)), "steel")
    part(npc, "cleaver_handle", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, 0.12, 1.05)), Vector((-0.88, -0.27, 1.05)), 0.035, 0.035, 6), "wood")

@piece
def grey_mop(npc):
    """thin grey hair over the base's own: the crown, the back and the sides, the face clear"""
    c, h = head_box(npc)
    part(npc, "grey_mop", "head", lambda bm: (ball(bm, c + Vector((0, h.y * 0.12, h.z * 0.18)), (h.x * 1.07, h.y * 1.0, h.z * 0.9), sub=2),
                                              ball(bm, c + Vector((0, h.y * 0.45, -h.z * 0.25)), (h.x * 0.95, h.y * 0.62, h.z * 0.75), sub=2)), "hair_grey")

@piece
def walking_stick(npc):
    part(npc, "stick", "handslot.l", lambda bm: (cyl(bm, Vector((0.88, 0.0, 1.2)), Vector((0.88, 0.0, 0.0)), 0.035, 0.03, 6),
                                                 ball(bm, Vector((0.88, 0.0, 1.22)), (0.05, 0.05, 0.05))), "wood")

STAFF = {
    "pit_guard": ("guard", ("spear", "spearhead"), [(45, 14, 0.2, (0.17, 0.16, 0.16))], ("armband", "studded_club", "key_ring")),
    "pit_cook":  ("commoner_m", ("cap", "peak"), [(45, 14, 0.2, (0.68, 0.64, 0.55))], ("cook_apron", "cook_cap", "cleaver")),
    "corvin":    ("commoner_m", ("cap", "peak"), [(15, 45, 0.5, (0.6, 0.59, 0.57)), (15, 45, 0.15, (0.8, 0.71, 0.62))] + rags((0.37, 0.34, 0.29)),
                  ("long_grey_beard", "blanket", "walking_stick")),   # his own brown hair turned grey
}
PRISONERS.update(STAFF)
for _n in STAFF: PEOPLE[_n] = (lambda n=_n: prisoner(n))
