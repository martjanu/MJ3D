# Chapter X's people (2026-10-30), on Chapter IX's tools (ch9_people.py -> ch7 -> ch6 -> act3: a KayKit body on the
# shared V rig, its palette recoloured, accessories parented to bones). The looks are the design's (the user approved
# the people and the governors' look table, 2026-10-30):
#   c10_dora       the Lowtown cook: apron, cap, cleaver, warm browns
#   c10_aldren     the deserter: the government's white-and-gold surcoat gone grey and torn, a scar on the cheek
#   c10_fenn       the old boatwright: sea blue and tar brown, a coil of rope, a stick
#   c10_merrow     the Saltreach survivor: a violet veil over the face, a hood, a pale robe
#   c10_kip        the young runner: green hood, a satchel, light and quick
#   c10_stroud     Marshal Garran Stroud: white-and-gold plate, a gold cape, a scar on the cheek; no helm, sword or shield
#                  (indoors at the council; the play test found the closed helm hid his face)
#   c10_graive     Lord Chancellor Cassius Graive: black robes to the ground, a high collar, a gold chain, spectacles
#   c10_mire       Archmagister Lucan Mire: a long violet-grey robe, a high collar, violet light at the hands
#   c10_silhouette the woman in the shadows: a tall dark hooded figure, no face to see
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch10_people.py').read()); people_sheet10()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch9_people.py").read())

def ten_mats():
    army_mats()
    for name, spec in (("veil_violet", ((0.36, 0.2, 0.5), 0.8, 0)), ("robe_black", ((0.07, 0.07, 0.08), 0.7, 0)),
                       ("violet_light", ((0.7, 0.45, 1.0), 0.3, 0.0, (0.6, 0.35, 1.0))), ("shadow_cloth", ((0.04, 0.035, 0.045), 0.9, 0)),
                       ("glass_lens", ((0.75, 0.82, 0.85), 0.1, 0.3)), ("grey_surcoat", ((0.62, 0.6, 0.56), 0.85, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)

@piece
def face_veil(npc):
    """a violet veil from the hood's brow to the chin, hiding the face"""
    c, h = head_box(npc)
    part(npc, "veil", "head", lambda bm: box(bm, c + Vector((0, -h.y * 1.02, -h.z * 0.42)), (h.x * 1.25, 0.03, h.z * 0.55)), "veil_violet")

@piece
def spectacles(npc):
    c, h = head_box(npc)
    def build(bm):
        for s in (-1, 1): torus(bm, c + Vector((s * h.x * 0.35, -h.y * 1.03, h.z * 0.1)), 0.06, 0.01, 12, 4, tilt=math.radians(90))
        box(bm, c + Vector((0, -h.y * 1.03, h.z * 0.1)), (h.x * 0.2, 0.012, 0.012))
    part(npc, "spectacles", "head", build, "gov_gold")

@piece
def gold_chain(npc):
    part(npc, "chain", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 9 * math.pi - math.pi / 2) * 0.22, -0.34, 1.32 - math.cos(k / 9 * math.pi - math.pi / 2) * 0.18)), 0.03, 0.008, 8, 4) for k in range(10)], "gov_gold")

@piece
def torn_surcoat(npc):
    """the government's surcoat after a year in the jungle: grey, the hem in rags, the eye cut off the breast"""
    part(npc, "surcoat", "chest", lambda bm: apron_sheet(bm, top_z=1.3, bottom_z=0.55, front_y=-0.37, width=0.62, flare=0.1), "grey_surcoat")
    part(npc, "surcoat_back", "chest", lambda bm: apron_sheet(bm, top_z=1.3, bottom_z=0.6, front_y=0.31, width=0.62, flare=0.1), "grey_surcoat")
    part(npc, "rags", "chest", lambda bm: [box(bm, Vector((-0.27 + k * 0.11, -0.38, 0.5 - (k % 2) * 0.06)), (0.08, 0.02, 0.12)) for k in range(6)], "grey_surcoat")
    part(npc, "cut", "chest", lambda bm: box(bm, Vector((0, -0.4, 1.0)), (0.16, 0.01, 0.14)), "robe_black")

@piece
def violet_hands(npc):
    for side, b in ((1, "hand.l"), (-1, "hand.r")):
        p = bone_at(npc, b)
        part(npc, "glow_" + ("l" if side > 0 else "r"), b, lambda bm, p=p: ball(bm, p, (0.07, 0.07, 0.07)), "violet_light")

@piece
def deep_hood(npc):
    c, h = head_box(npc)
    part(npc, "hood", "head", lambda bm: ball(bm, c + Vector((0, 0.04, h.z * 0.12)), (h.x * 0.78, h.y * 0.78, h.z * 0.78)), "shadow_cloth")

GREY, BLACK, VIOLET, SHADOW = (0.55, 0.53, 0.5), (0.08, 0.08, 0.09), (0.4, 0.33, 0.5), (0.05, 0.045, 0.055)
LOWTOWN, SEA, GREEN = (0.45, 0.3, 0.2), (0.22, 0.33, 0.45), (0.25, 0.42, 0.22)

TEN = {
    "c10_dora":       ("commoner_f", ("badge",), [(170, 270, 0.15, LOWTOWN), (60, 170, 0.15, LOWTOWN)], ("cook_apron", "cook_cap", "cleaver")),
    "c10_aldren":     ("warrior_m", ("badge",), [(170, 270, 0.15, GREY), (330, 14, 0.2, GREY)], ("torn_surcoat", "scar_cheek", "dagger_hip")),
    "c10_fenn":       ("commoner_m", ("badge",), [(180, 280, 0.12, SEA), (60, 170, 0.15, LOWTOWN)], ("rope_coil", "walking_stick")),
    "c10_merrow":     ("mage_f", ("hatbrim", "hatcrown", "feather", "1H_Wand", "badge"), [(170, 270, 0.15, (0.75, 0.72, 0.78)), (330, 14, 0.2, VIOLET)], ("green_hood", "face_veil", "crystal_pendant")),
    "c10_kip":        ("rogue_m", ("mask", "badge"), [(330, 14, 0.2, GREEN), (170, 270, 0.15, LOWTOWN)], ("green_hood", "satchel")),
    "c10_stroud":     ("warrior_m", ("badge", "Knight_Helmet", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "gold_cape", "scar_cheek")),
    "c10_graive":     ("official", ("emblem", "medal", "chain"), [(40, 360, 0.1, BLACK), (0, 8, 0.3, BLACK)], ("robe_to_ground", "high_collar", "gold_chain", "spectacles")),
    "c10_mire":       ("mage_m", ("Spellbook", "Mage_Hat", "badge", "hatbrim", "hatcrown", "feather", "1H_Wand"), [(40, 360, 0.1, VIOLET), (0, 8, 0.3, VIOLET)], ("robe_to_ground", "high_collar", "violet_hands")),
    "c10_silhouette": ("noble_f", ("badge",), [(0, 360, 0.0, SHADOW)], ("charcoal_cloak", "deep_hood")),
}

def ten_one(name):
    base, drops, rules, pieces = TEN[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); ten_mats()
    recolor(name, rules)
    for p in pieces:
        if p in PIECES: PIECES[p](name)

def list_parts_safe(name):
    r = bpy.data.objects.get(name)
    return [o.name for o in bpy.data.objects if r is not None and o.parent == r] if r else []

for _n in TEN: PEOPLE[_n] = (lambda n=_n: ten_one(n))

def people_sheet10(names=None, cell=360, cols=3):
    """each person three-quarter: Blender/previews/ch10_people.png"""
    import numpy as np
    names = names or list(TEN)
    for n in names:
        make(n); render(n, views=(("34", (2.6, -6.4, 2.6)),))
    rows = (len(names) + cols - 1) // cols
    big = np.zeros((rows * cell, cols * cell, 4), dtype=np.float32); big[..., 3] = 1
    for k, n in enumerate(names):
        img = bpy.data.images.load(os.path.join(PREV, n + "_34.png"), check_existing=False)
        w, h = img.size; hh = int(cell * h / w)
        img.scale(cell, hh)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(hh, cell, 4)
        bpy.data.images.remove(img)
        y_off = max(0, (hh - cell) // 2); px = px[y_off:y_off + cell]
        r, c = divmod(k, cols); y0 = (rows - 1 - r) * cell
        big[y0:y0 + px.shape[0], c * cell:(c + 1) * cell] = px
    out = bpy.data.images.new("C10Sheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch10_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path

def export10(names=None):
    out = {}
    for n in names or list(TEN):
        make(n); out[n] = export(n)
    return out
