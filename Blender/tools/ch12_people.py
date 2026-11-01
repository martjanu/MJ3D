# Chapter XII's people (2026-11-01), on Chapter XI's tools (ch11_people.py -> ch10 -> ch9 -> ch7 -> ch6 -> act3: a KayKit
# body on the shared V rig, its palette recoloured, accessories parented to bones). The looks are the design's
# (ashvale-chapter12-design.md; build plan §11):
#   c12_royal_guard     the Royal Guard: elite halberdiers in white and gold, a white plume
#   c12_guard_captain   their captain at the Great Doors: white and gold, a gold cape, a halberd, a scar
#   c12_caddoc          Ser Caddoc the Unbroken, champion knight: steel plate under a white surcoat, his helm, sword and shield
#   c12_severine        Mother Severine, the inquisitor: a grey hood and robe, chains at her belt, a branding iron
#   c12_kestrel         Kestrel Dunne: a young, fast battle-mage in black and violet, violet lightning at her hands
#   c12_vane            High Sovereign Aurelian Vane: white and gold robes, a gold cape and chain, a gold crown
#   c12_juror           a spectral juror of Graive's court: a grey robe and hood, no face to see (the game tints it pale)
#   c12_morwen_ember    Morwen Aldane with the Ember of Night awake: her dark robe gone black, violet crystal growing out of
#                       her shoulders and forearms, the amulet burning at her throat
#   c12_morwen_young    Morwen at about twenty-five: dark hair in a knot, a plain grey-blue gown
#   c12_morwen_forty    Morwen at about forty: the dark robe, the first grey in her hair, the silver ring
#   c12_morwen_girl     Morwen as a girl in the ruined palace: a plain gown, dark hair (the game shows her smaller)
#   c12_nyx_scarred     Nyx after "The Opening": her own look, one eye shut under a fresh scar
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch12_people.py').read()); people_sheet12()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch11_people.py").read())

def twelve_mats():
    eleven_mats()
    for name, spec in (("hair_dark", ((0.12, 0.09, 0.08), 0.8, 0)), ("scar_red", ((0.45, 0.12, 0.1), 0.7, 0)),
                       ("lid_skin", ((0.78, 0.58, 0.46), 0.7, 0)), ("brand_glow", ((1.0, 0.45, 0.15), 0.3, 0.0, (1.0, 0.4, 0.1))),
                       ("crystal_violet", ((0.62, 0.38, 1.0), 0.15, 0.0, (0.5, 0.25, 1.0))), ("robe_grey", ((0.45, 0.45, 0.47), 0.85, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)

@piece
def crown_gold(npc):
    """a gold crown: a band round the brow and five points"""
    c, h = head_box(npc)
    top = c + Vector((0, 0, h.z * 0.74))
    def build(bm):
        torus(bm, top, h.x * 0.9, 0.035, 16, 4)
        for k in range(5):
            a = 2 * math.pi * k / 5
            p = top + Vector((math.cos(a) * h.x * 0.9, math.sin(a) * h.y * 0.9, 0.04))
            cyl(bm, p, p + Vector((0, 0, 0.12)), 0.035, 0.004, 4)
    part(npc, "crown", "head", build, "gov_gold")

@piece
def brand_r(npc):
    """Mother Severine's branding iron: a black iron rod, its head glowing"""
    def build(bm): cyl(bm, Vector((-0.88, 0.0, 0.0)), Vector((-0.88, 0.0, 0.9)), 0.022, 0.022, 6)
    part(npc, "brand", "handslot.r", build, "iron_dark")
    part(npc, "brand_head", "handslot.r", lambda bm: box(bm, Vector((-0.88, 0.0, 0.94)), (0.12, 0.04, 0.1)), "brand_glow")

@piece
def chain_belt(npc):
    part(npc, "chainbelt", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 11 * 2 * math.pi) * 0.33, math.cos(k / 11 * 2 * math.pi) * 0.3 - 0.02, 0.62)), 0.045, 0.01, 8, 4) for k in range(11)], "steel")

@piece
def robe_grey_hood(npc):
    c, h = head_box(npc)
    def build(bm):
        ball(bm, c + Vector((0, 0.06, h.z * 0.18)), (h.x * 1.18, h.y * 1.15, h.z * 1.12))
        box(bm, c + Vector((0, h.y * 0.6, -h.z * 0.75)), (h.x * 1.1, h.y * 0.5, h.z * 0.6))
    part(npc, "greyhood", "head", build, "robe_grey")

@piece
def hair_knot_dark(npc):
    c, h = head_box(npc)
    def build(bm):
        ball(bm, c + Vector((0, h.y * 0.95, -h.z * 0.15)), (h.x * 0.32, h.y * 0.32, h.z * 0.3))
        box(bm, c + Vector((0, h.y * 0.55, h.z * 0.45)), (h.x * 0.9, h.y * 0.5, 0.05))
    part(npc, "hair_knot", "head", build, "hair_dark")

@piece
def ember_amulet(npc):
    part(npc, "ember", "chest", lambda bm: ball(bm, Vector((0, -0.46, 1.3)), (0.1, 0.06, 0.12)), "crystal_violet")
    part(npc, "ember_chain", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 7 * math.pi - math.pi / 2) * 0.16, -0.36, 1.48 - math.cos(k / 7 * math.pi - math.pi / 2) * 0.12)), 0.02, 0.006, 6, 3) for k in range(8)], "silver")

@piece
def crystal_growths(npc):
    """violet crystal pushing out through her shoulders and forearms (the Ember of Night awake)"""
    def shard(bm, base, d, L, r):
        cyl(bm, base, base + d.normalized() * L, r, 0.004, 5)
    def shoulders(bm):
        for s in (-1, 1):
            for k, (dx, dz, L) in enumerate(((0.05, 0.22, 0.32), (0.12, 0.12, 0.24), (-0.04, 0.16, 0.2))):
                shard(bm, Vector((s * 0.36, 0.0, 1.45)), Vector((s * (0.4 + dx), 0.05 * k, dz + 0.4)), L * 1.8, 0.09)
    part(npc, "crystal_shoulders", "chest", shoulders, "crystal_violet")
    for b in ("hand.l", "hand.r"):
        p = bone_at(npc, b)
        part(npc, "crystal_" + b, b, lambda bm, p=p: [shard(bm, p + Vector((0, 0, 0.1 + k * 0.1)), Vector((0.3 * (k - 1), -0.4, 0.6)), 0.3, 0.055) for k in range(3)], "crystal_violet")

@piece
def eye_scar_left(npc):
    """Nyx's left eye shut under a fresh scar running from brow to cheek"""
    c, h = head_box(npc)
    eye = c + Vector((h.x * 0.36, -h.y * 1.0, h.z * 0.08))
    part(npc, "lid", "head", lambda bm: box(bm, eye + Vector((0, -0.012, 0)), (h.x * 0.36, 0.025, h.z * 0.16)), "lid_skin")
    part(npc, "scar", "head", lambda bm: box(bm, eye + Vector((0, -0.04, 0)), (0.035, 0.02, h.z * 0.75), rot=(0, math.radians(-12), 0)), "scar_red")

BLACK2, VIOL, STEELG = (0.06, 0.05, 0.07), (0.32, 0.18, 0.48), (0.6, 0.62, 0.66)
TWELVE = {
    "c12_royal_guard":   ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "halberd_r", "white_plume")),
    "c12_guard_captain": ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "gold_cape", "halberd_r", "white_plume", "scar_cheek")),
    "c12_caddoc":        ("warrior_m", ("badge",), [(170, 270, 0.15, STEELG), (330, 14, 0.2, WHITE)], ("gov_surcoat", "white_plume")),
    "c12_severine":      ("mage_f", ("hatbrim", "hatcrown", "feather", "1H_Wand", "badge"), [(40, 360, 0.1, (0.42, 0.42, 0.44)), (0, 8, 0.3, (0.42, 0.42, 0.44))], ("robe_to_ground", "robe_grey_hood", "chain_belt", "brand_r")),
    "c12_kestrel":       ("mage_f", ("hatbrim", "hatcrown", "feather", "badge"), [(40, 360, 0.1, BLACK2), (0, 8, 0.3, VIOL)], ("gold_collar", "violet_hands")),
    "c12_vane":          ("official", ("emblem", "medal"), [(40, 360, 0.1, WHITE), (0, 8, 0.3, GOLD)], ("white_robe", "gold_cape", "gold_chain", "crown_gold")),
    "c12_juror":         ("official", ("emblem", "medal", "chain"), [(0, 360, 0.0, (0.5, 0.52, 0.56))], ("robe_to_ground", "high_collar", "deep_hood")),
    "c12_morwen_ember":  ("noble_f", ("badge",), [(40, 360, 0.1, BLACK2), (0, 8, 0.3, BLACK2), (30, 40, 0.45, (0.6, 0.58, 0.56))], ("robe_to_ground", "high_collar", "hair_knot_grey", "silver_ring", "crystal_growths", "ember_amulet", "violet_hands")),
    "c12_morwen_young":  ("noble_f", ("badge",), [(40, 360, 0.1, (0.36, 0.42, 0.5)), (0, 8, 0.3, (0.36, 0.42, 0.5)), (30, 40, 0.45, (0.14, 0.1, 0.08))], ("robe_to_ground", "hair_knot_dark")),
    "c12_morwen_forty":  ("noble_f", ("badge",), [(40, 360, 0.1, DARK), (0, 8, 0.3, DARK), (30, 40, 0.45, (0.3, 0.26, 0.24))], ("robe_to_ground", "high_collar", "hair_knot_dark", "silver_ring")),
    "c12_morwen_girl":   ("noble_f", ("badge",), [(40, 360, 0.1, (0.52, 0.48, 0.58)), (0, 8, 0.3, (0.52, 0.48, 0.58)), (30, 40, 0.45, (0.14, 0.1, 0.08))], ("hair_knot_dark",)),
}

def twelve_one(name):
    base, drops, rules, pieces = TWELVE[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); twelve_mats()
    recolor(name, rules)
    for p in pieces:
        if p in PIECES: PIECES[p](name)

for _n in TWELVE: PEOPLE[_n] = (lambda n=_n: twelve_one(n))

def nyx_scarred():
    """Nyx as she is built (ch6_people.nyx), under her own name, with the scar"""
    npc = "c12_nyx_scarred"; BASES[npc] = "rogue_f"; load(npc)
    drop(npc, "mask", "badge", "cloak", "Knife")
    ink_mats(); twelve_mats()
    recolor(npc, [(15, 45, 0.5, (0.09, 0.08, 0.09)), (335, 12, 0.45, (0.3, 0.17, 0.38))])
    part(npc, "hood", "head", hood, "cloak_ink")
    part(npc, "mask", "head", mask, "mask_slate")
    part(npc, "cloak", "chest", cloak_wrap, "cloak_ink")
    part(npc, "scarf", "head", scarf_tail, "scarf_dusk")
    part(npc, "clasp", "chest", clasp, "silver")
    for n in ("hood", "cloak", "scarf", "mask"):
        o = bpy.data.objects["A_" + npc + "_" + n]
        for p in o.data.polygons: p.use_smooth = True
    PIECES["eye_scar_left"](npc)

PEOPLE["c12_nyx_scarred"] = nyx_scarred
ALL12 = list(TWELVE) + ["c12_nyx_scarred"]

def people_sheet12(names=None, cell=360, cols=4):
    """each person three-quarter: Blender/previews/ch12_people.png (and a close look at Nyx's face)"""
    import numpy as np
    names = names or ALL12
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
    out = bpy.data.images.new("C12Sheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch12_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path

def export12(names=None):
    out = {}
    for n in names or ALL12:
        make(n); out[n] = export(n)
    return out
