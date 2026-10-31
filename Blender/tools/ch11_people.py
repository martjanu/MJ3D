# Chapter XI's people (2026-10-31), on Chapter X's tools (ch10_people.py -> ch9 -> ch7 -> ch6 -> act3: a KayKit body on
# the shared V rig, its palette recoloured, accessories parented to bones). The looks are the design's (ashvale-chapter11-
# design.md, build plan §11):
#   c11_ruler           the woman behind the government: about sixty, grey-streaked hair pulled back in a knot, no crown,
#                       a plain dark robe to the ground, a high collar, one silver ring
#   c11_guard_spear     the Capital's guard: gold and white over mail, a long spear
#   c11_guard_crossbow  the same colours, a crossbow, a quiver of bolts
#   c11_guard_sergeant  gold and white, a gold cape, his helm and round shield kept
#   c11_guard_bell      the Harbour Wall's bell guard: a plain white tabard, a lantern-bearer's look, no helm
#   c11_knight          a Capital knight: steel plate under the white surcoat, helm and shield
#   c11_battle_mage     the Capital's battle-mage: a white robe to the ground, a gold collar
#   c11_iron_captain    the captain of the Iron Gate: dark iron plate, a huge two-handed maul
#   c11_warden_knight   the Golden Knight: gold armour, a tall tower shield and a halberd
#   c11_warden_mage     the Lightbinder: white and gold, chains of light at her hands, a white plume
#   c11_warden_archer   the Gatewatch: white and gold over leather, a heavy crossbow
#   c11_runner          the runner at the War Council: the government's white and gold, light, no weapon
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch11_people.py').read()); people_sheet11()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch10_people.py").read())

def eleven_mats():
    ten_mats()
    for n in ("gold", "silver", "steel", "wood", "leather", "leather_black"): M(n)
    for name, spec in (("iron_dark", ((0.16, 0.16, 0.18), 0.45, 0.85)), ("hair_grey", ((0.62, 0.6, 0.58), 0.8, 0)),
                       ("light_gold", ((1.0, 0.86, 0.45), 0.3, 0.3, (1.0, 0.8, 0.35)))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)

@piece
def silver_ring(npc):
    p = bone_at(npc, "hand.l")
    part(npc, "ring", "hand.l", lambda bm: torus(bm, p + Vector((0.04, -0.02, 0)), 0.03, 0.008, 12, 4, tilt=math.radians(90)), "silver")

@piece
def hair_knot_grey(npc):
    """grey-streaked hair pulled back into a knot at the nape"""
    c, h = head_box(npc)
    def build(bm):
        ball(bm, c + Vector((0, h.y * 0.95, -h.z * 0.15)), (h.x * 0.32, h.y * 0.32, h.z * 0.3))
        box(bm, c + Vector((0, h.y * 0.55, h.z * 0.45)), (h.x * 0.9, h.y * 0.5, 0.05))
    part(npc, "hair_knot", "head", build, "hair_grey")

@piece
def spear_r(npc):
    def build(bm):
        cyl(bm, Vector((-0.88, 0.0, -0.1)), Vector((-0.88, 0.0, 2.1)), 0.025, 0.025, 6)
        cyl(bm, Vector((-0.88, 0.0, 2.1)), Vector((-0.88, 0.0, 2.45)), 0.05, 0.004, 6)
    part(npc, "spear", "handslot.r", build, "wood")
    part(npc, "spearhead", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, 0.0, 2.08)), Vector((-0.88, 0.0, 2.46)), 0.05, 0.004, 6), "steel")

@piece
def crossbow_r(npc):
    def build(bm):
        box(bm, Vector((-0.88, -0.35, 0.75)), (0.09, 0.95, 0.1))
        box(bm, Vector((-0.88, -0.75, 0.8)), (0.85, 0.07, 0.07))
    part(npc, "crossbow", "handslot.r", build, "wood")
    part(npc, "crossbow_steel", "handslot.r", lambda bm: box(bm, Vector((-0.88, -0.78, 0.8)), (0.88, 0.03, 0.03)), "steel")

@piece
def maul_r(npc):
    def build(bm):
        cyl(bm, Vector((-0.88, 0.0, 0.0)), Vector((-0.88, 0.0, 1.6)), 0.035, 0.035, 8)
    part(npc, "maul_haft", "handslot.r", build, "wood")
    part(npc, "maul_head", "handslot.r", lambda bm: box(bm, Vector((-0.88, 0.0, 1.62)), (0.42, 0.26, 0.26)), "iron_dark")

@piece
def tower_shield_l(npc):
    def build(bm):
        box(bm, Vector((0.92, -0.18, 0.95)), (0.12, 0.62, 1.25))
    part(npc, "tower_shield", "handslot.l", build, "gov_gold")
    part(npc, "tower_shield_boss", "handslot.l", lambda bm: ball(bm, Vector((0.99, -0.18, 1.0)), (0.05, 0.12, 0.12)), "gov_white")

@piece
def halberd_r(npc):
    def build(bm):
        cyl(bm, Vector((-0.88, 0.0, -0.1)), Vector((-0.88, 0.0, 2.3)), 0.028, 0.028, 6)
    part(npc, "halberd_haft", "handslot.r", build, "wood")
    def head(bm):
        box(bm, Vector((-0.88, -0.14, 2.05)), (0.04, 0.26, 0.3))
        cyl(bm, Vector((-0.88, 0.0, 2.3)), Vector((-0.88, 0.0, 2.6)), 0.04, 0.004, 6)
    part(npc, "halberd_head", "handslot.r", head, "gold")

@piece
def light_chain_hands(npc):
    for b in ("hand.l", "hand.r"):
        p = bone_at(npc, b)
        part(npc, "chainlight_" + b, b, lambda bm, p=p: [torus(bm, p + Vector((0, 0, -0.08 - k * 0.07)), 0.04, 0.01, 10, 4, tilt=math.radians(90 * (k % 2))) for k in range(4)], "light_gold")

DARK = (0.12, 0.11, 0.14)
ELEVEN = {
    "c11_ruler":          ("noble_f", ("badge",), [(40, 360, 0.1, DARK), (0, 8, 0.3, DARK), (30, 40, 0.45, (0.6, 0.58, 0.56))], ("robe_to_ground", "high_collar", "hair_knot_grey", "silver_ring")),
    "c11_guard_spear":    ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "spear_r")),
    "c11_guard_crossbow": ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "crossbow_r", "quiver")),
    "c11_guard_sergeant": ("warrior_m", ("badge",), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "gold_cape")),
    "c11_guard_bell":     ("guard", ("badge",), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat",)),
    "c11_knight":         ("warrior_m", ("badge",), [(170, 270, 0.15, (0.62, 0.64, 0.68)), (330, 14, 0.2, GOLD)], ("gov_surcoat", "white_plume")),
    "c11_battle_mage":    ("mage_m", ("Spellbook", "Mage_Hat", "badge", "hatbrim", "hatcrown", "feather"), [(40, 360, 0.1, WHITE), (0, 8, 0.3, WHITE)], ("white_robe", "gold_collar")),
    "c11_iron_captain":   ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(0, 360, 0.12, (0.2, 0.2, 0.23))], ("maul_r", "scar_cheek")),
    "c11_warden_knight":  ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(0, 14, 0.0, GOLD), (42, 360, 0.0, GOLD)], ("gold_cape", "tower_shield_l", "halberd_r", "white_plume")),   # all of him gold but his face
    "c11_warden_mage":    ("mage_f", ("hatbrim", "hatcrown", "feather", "1H_Wand", "badge"), [(40, 360, 0.1, WHITE), (0, 8, 0.3, GOLD)], ("white_robe", "gold_collar", "light_chain_hands", "white_plume")),
    "c11_warden_archer":  ("warrior_m", ("badge", "1H_Sword", "Round_Shield"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD), (45, 170, 0.12, GOLD)], ("gov_surcoat", "crossbow_r", "quiver", "gold_cape", "white_plume")),
    "c11_runner":         ("commoner_m", ("badge",), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD), (60, 170, 0.15, WHITE)], ("gov_surcoat",)),
}

def eleven_one(name):
    base, drops, rules, pieces = ELEVEN[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); eleven_mats()
    recolor(name, rules)
    for p in pieces:
        if p in PIECES: PIECES[p](name)

for _n in ELEVEN: PEOPLE[_n] = (lambda n=_n: eleven_one(n))

def people_sheet11(names=None, cell=360, cols=4):
    """each person three-quarter: Blender/previews/ch11_people.png"""
    import numpy as np
    names = names or list(ELEVEN)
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
    out = bpy.data.images.new("C11Sheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch11_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path

def export11(names=None):
    out = {}
    for n in names or list(ELEVEN):
        make(n); out[n] = export(n)
    return out
