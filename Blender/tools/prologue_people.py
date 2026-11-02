# The world prologue's people (2026-11-02), on Chapter XII's tools (ch12_people.py -> ch11 -> ... -> act3: a KayKit
# body on the shared V rig, its palette recoloured, accessories parented to bones). The looks follow
# Docs/Ashvale/ashvale-prologue-plan.md: four councillors, each from his own part of Aldane and dressed for it, all four
# with the council's silver circlet; and the hooded figure, whose face is never seen (a cowl over a black void, a violet
# gleam inside that the game can switch on: the "A_<npc>_gleam" child).
#   c0p_councillor_plains     the west (the plains and the lake): green and brown, a fur mantle, a grey beard, a gold chain
#   c0p_councillor_mountains  the north (the Greyspine): steel grey, a white fur mantle, a dark beard, an iron belt
#   c0p_councillor_sands      the south (the Sunscar): ochre robes to the ground, a gold collar, a sand veil over the mouth
#   c0p_councillor_sea        the east (the Pale Sea and Vellmark): navy and silver, a lapis cloak, a silver chain
#   c0p_hooded                the figure: a black cowl and robe to the ground, the face a void
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\prologue_people.py').read()); people_sheet_prologue()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch12_people.py").read())

def prologue_mats():
    twelve_mats()
    for name, spec in (("fur_white", ((0.86, 0.85, 0.82), 0.95, 0)), ("robe_green", ((0.2, 0.32, 0.16), 0.85, 0)),
                       ("robe_ochre", ((0.72, 0.52, 0.26), 0.85, 0)), ("robe_navy", ((0.1, 0.15, 0.3), 0.85, 0)),
                       ("veil_sand", ((0.84, 0.74, 0.56), 0.9, 0)), ("iron_dark", ((0.2, 0.2, 0.22), 0.5, 0.8)),
                       ("hood_black", ((0.045, 0.04, 0.05), 0.9, 0)), ("hood_void", ((0.0, 0.0, 0.0), 1.0, 0)),
                       ("hood_lining", ((0.1, 0.06, 0.14), 0.85, 0)),
                       ("gleam_violet", ((0.7, 0.45, 1.0), 0.2, 0.0, (0.65, 0.35, 1.0)))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)

def long_robe(npc, mat):
    part(npc, "longrobe", "chest", lambda bm: cloak(bm, 1.45, 0.02, 0.32, 0.95, 0.5), mat)

@piece
def council_circlet(npc):
    """the council's mark: a thin silver band round the brow with one stone"""
    c, h = head_box(npc)
    band = c + Vector((0, -h.y * 0.05, h.z * 0.18))
    part(npc, "circlet", "head", lambda bm: torus(bm, band, h.x * 1.04, 0.026, 24, 4), "silver")
    part(npc, "circlet_stone", "head", lambda bm: ball(bm, band + Vector((0, -h.y * 1.06, 0.0)), (0.035, 0.02, 0.04)), "lapis")

@piece
def mantle_white(npc):
    part(npc, "mantle", "chest", lambda bm: cloak(bm, 1.38, 0.95, 0.3, 0.75, 0.25), "fur_white")
    part(npc, "mantle_collar", "chest", lambda bm: torus(bm, Vector((0, -0.02, 1.36)), 0.3, 0.08, 16, 6), "fur_white")

@piece
def iron_belt(npc):
    part(npc, "ironbelt", "chest", lambda bm: torus(bm, Vector((0, -0.02, 0.72)), 0.36, 0.035, 18, 4), "iron_dark")
    part(npc, "ironbuckle", "chest", lambda bm: box(bm, Vector((0, -0.38, 0.72)), (0.09, 0.03, 0.08)), "iron_dark")

@piece
def dark_beard(npc): scraggly_beard(npc, "hair_dark")

@piece
def sand_veil(npc):
    """a sand-coloured veil over the mouth and down the chest; the eyes stay clear"""
    c, h = head_box(npc)
    part(npc, "sandveil", "head", lambda bm: box(bm, c + Vector((0, -h.y * 0.98, -h.z * 0.45)), (h.x * 0.8, 0.03, h.z * 0.38)), "veil_sand")
    part(npc, "sandwrap", "head", lambda bm: ball(bm, c + Vector((0, 0.04, h.z * 0.22)), (h.x * 1.08, h.y * 1.08, h.z * 1.0)), "veil_sand")

@piece
def silver_chain(npc):
    part(npc, "silverchain", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 9 * math.pi - math.pi / 2) * 0.22, -0.34, 1.32 - math.cos(k / 9 * math.pi - math.pi / 2) * 0.18)), 0.03, 0.008, 8, 4) for k in range(10)], "silver")

@piece
def hooded_cowl(npc):
    """a deep cowl: a shell over the head, open at the front onto a black void, and a violet gleam inside it"""
    c, h = head_box(npc)
    def shell(bm):
        ball(bm, c + Vector((0, 0.05, h.z * 0.12)), (h.x * 1.28, h.y * 1.3, h.z * 1.25))
        cyl(bm, c + Vector((0, 0.1, -h.z * 0.7)), c + Vector((0, 0.1, -h.z * 1.4)), h.x * 1.2, h.x * 1.45, 16)   # the drape onto the shoulders
    part(npc, "cowl", "head", shell, "hood_black")
    # the opening: a black disc just inside the cowl's front, so the head behind it never shows
    part(npc, "void", "head", lambda bm: ball(bm, c + Vector((0, -h.y * 1.18, -h.z * 0.02)), (h.x * 0.82, 0.05, h.z * 0.88)), "hood_void")
    part(npc, "lining", "head", lambda bm: torus(bm, c + Vector((0, -h.y * 1.24, 0)), h.x * 0.86, 0.022, 20, 6, tilt=math.radians(90)), "hood_lining")
    # the gleam (the game keeps it off until the throne)
    part(npc, "gleam", "head", lambda bm: [ball(bm, c + Vector((s * h.x * 0.3, -h.y * 1.26, h.z * 0.12)), (0.035, 0.012, 0.022)) for s in (-1, 1)], "gleam_violet")

PLAINS, MOUNT, SANDS, SEA_ = (0.25, 0.38, 0.2), (0.42, 0.44, 0.48), (0.7, 0.5, 0.26), (0.12, 0.18, 0.34)
PROLOGUE = {
    "c0p_councillor_plains":    ("noble_m", ("chain", "feather", "hatbrim", "hatcrown", "medal"), [(45, 14, 0.12, PLAINS)], ("fur_mantle", "gold_chain", "long_grey_beard", "council_circlet")),
    "c0p_councillor_mountains": ("warrior_m", ("badge", "1H_Sword", "Round_Shield", "Helmet", "helmet"), [(170, 270, 0.12, MOUNT), (330, 14, 0.2, (0.3, 0.3, 0.33))], ("mantle_white", "iron_belt", "dark_beard", "council_circlet")),
    "c0p_councillor_sands":     ("noble_f", ("badge",), [(40, 360, 0.1, SANDS), (0, 8, 0.3, SANDS)], ("robe_ochre_long", "gold_collar", "sand_veil", "council_circlet")),
    "c0p_councillor_sea":       ("mage_m", ("Spellbook", "Mage_Hat", "badge", "hatbrim", "hatcrown", "feather", "Staff", "Wand", "staff", "wand"), [(40, 360, 0.1, SEA_), (0, 8, 0.3, SEA_)], ("lapis_cloak", "silver_chain", "council_circlet")),
    "c0p_hooded":               ("noble_f", ("badge",), [(0, 360, 0.0, (0.06, 0.055, 0.07))], ("robe_black_long", "high_collar", "hooded_cowl")),
}
PIECES["robe_ochre_long"] = lambda npc: long_robe(npc, "robe_ochre")
PIECES["robe_black_long"] = lambda npc: long_robe(npc, "hood_black")

def prologue_one(name):
    base, drops, rules, pieces = PROLOGUE[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); prologue_mats()
    recolor(name, rules)
    for p in pieces:
        if p in PIECES: PIECES[p](name)
    for o in bpy.data.objects:
        if o.name.startswith("A_" + name + "_") and o.type == 'MESH':
            for poly in o.data.polygons: poly.use_smooth = True

for _n in PROLOGUE: PEOPLE[_n] = (lambda n=_n: prologue_one(n))
ALLP = list(PROLOGUE)

def people_sheet_prologue(names=None, cell=360, cols=5):
    """each person three-quarter and from the front: Blender/previews/prologue_people.png"""
    import numpy as np
    names = names or ALLP
    tags = ("34", "front")
    for n in names:
        make(n); render(n, views=(("34", (2.6, -6.4, 2.6)), ("front", (0.0, -6.6, 1.9))))
    rows = len(tags)
    big = np.zeros((rows * cell, cols * cell, 4), dtype=np.float32); big[..., 3] = 1
    for k, n in enumerate(names):
        for r, t in enumerate(tags):
            img = bpy.data.images.load(os.path.join(PREV, n + "_" + t + ".png"), check_existing=False)
            w, h = img.size; hh = int(cell * h / w)
            img.scale(cell, hh)
            px = np.array(img.pixels[:], dtype=np.float32).reshape(hh, cell, 4)
            bpy.data.images.remove(img)
            y_off = max(0, (hh - cell) // 2); px = px[y_off:y_off + cell]
            y0 = (rows - 1 - r) * cell
            big[y0:y0 + px.shape[0], k * cell:(k + 1) * cell] = px
    out = bpy.data.images.new("ProSheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "prologue_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path

def export_prologue(names=None):
    out = {}
    for n in names or ALLP:
        make(n); out[n] = export(n)
    return out
