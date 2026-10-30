# Chapter IX, the government's army and her true colours (2026-10-30), on Chapter VII's tools (ch7_people.py -> ch6
# -> act3: a KayKit body on the shared V rig, its palette recoloured, accessories parented to bones).
# The government's uniform (the design: white and gold with Aurelian Vane's sign, apart from the town watches):
#   c9_soldier       sword and shield, white surcoat with a gold band and Vane's eye on the breast, a steel helm
#   c9_army_archer   white and gold over leather, a longbow, a quiver, the eye on the breast
#   c9_battle_mage   a long white robe trimmed in gold, a high collar, the eye, a staff
#   c9_commander     the soldier's kit in heavier white and gold, a long gold cape, a white plume, the eye in gold
#   c9_elin_mage, c9_lira_mage   Elin or Lira with the plain clothes thrown off: the government's battle mage in white
#                    and gold, golden chains of light coiled round both forearms, the eye at the throat
# Run headless with Blender/Nyx.blend (its preview camera and lights):
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch9_people.py').read()); people_sheet9()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch7_people.py").read())

def army_mats():
    for name, spec in (("gov_white", ((0.86, 0.85, 0.8), 0.7, 0)), ("gov_gold", ((0.85, 0.65, 0.22), 0.35, 0.85)),
                       ("chain_light", ((1.0, 0.85, 0.35), 0.3, 0.6, (1.0, 0.75, 0.25)))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2], spec[3] if len(spec) > 3 else None)

WHITE, GOLD = (0.86, 0.85, 0.8), (0.82, 0.62, 0.2)

# ---------------------------------------------------------------- pieces

def _eye(bm, c, s=1.0):
    """Vane's sign: an open eye in a ring (a flat badge facing -Y)"""
    torus(bm, c, 0.075 * s, 0.012 * s, 18, 5, tilt=math.radians(90))
    ball(bm, c + Vector((0, -0.01, 0)), (0.05 * s, 0.012 * s, 0.028 * s))
    ball(bm, c + Vector((0, -0.02, 0)), (0.018 * s, 0.01 * s, 0.018 * s))

@piece
def gov_surcoat(npc):
    """a white surcoat to the knee over the armour, a gold band at the hem and the eye on the breast"""
    part(npc, "surcoat", "chest", lambda bm: apron_sheet(bm, top_z=1.3, bottom_z=0.38, front_y=-0.37, width=0.62, flare=0.14), "gov_white")
    part(npc, "surcoat_back", "chest", lambda bm: apron_sheet(bm, top_z=1.3, bottom_z=0.42, front_y=0.31, width=0.62, flare=0.14), "gov_white")
    part(npc, "surcoat_hem", "chest", lambda bm: box(bm, Vector((0, -0.4, 0.45)), (0.7, 0.03, 0.06)), "gov_gold")
    part(npc, "eye", "chest", lambda bm: _eye(bm, Vector((0, -0.43, 1.0))), "gov_gold")

@piece
def gov_eye_small(npc):
    part(npc, "eye", "chest", lambda bm: _eye(bm, Vector((0, -0.4, 1.02)), 0.8), "gov_gold")

@piece
def gold_cape(npc):
    part(npc, "cape", "chest", lambda bm: cloak(bm, 1.42, 0.12, 0.34, 0.9, 0.4), "gov_gold")

@piece
def white_plume(npc):
    c, h = head_box(npc)
    top = c + Vector((0, 0.0, h.z * 1.05))
    part(npc, "plume", "head", lambda bm: [ball(bm, top + Vector((0, 0.1 + k * 0.1, 0.12 - k * 0.05)), (0.09, 0.14, 0.12)) for k in range(4)], "feather_w")

@piece
def white_robe(npc):
    part(npc, "robe", "chest", lambda bm: cloak(bm, 1.42, 0.03, 0.33, 0.92, 0.45), "gov_white")
    part(npc, "robe_trim", "chest", lambda bm: box(bm, Vector((0, 0.38, 0.08)), (0.95, 0.06, 0.06)), "gov_gold")

@piece
def gold_collar(npc):
    part(npc, "collar", "chest", lambda bm: cyl(bm, Vector((0, 0.02, 1.38)), Vector((0, 0.06, 1.56)), 0.28, 0.34, 14), "gov_white")
    part(npc, "collar_rim", "chest", lambda bm: torus(bm, Vector((0, 0.06, 1.56)), 0.34, 0.02, 16, 5), "gov_gold")

@piece
def light_chains(npc):
    """golden chains of light coiled round both forearms (her chain magic)"""
    for side, b in ((1, "lowerarm.l"), (-1, "lowerarm.r")):
        p = bone_at(npc, b)
        def build(bm, p=p, side=side):
            for k in range(6):   # links coiled from the elbow to the wrist, a little proud of the sleeve
                ring_x(bm, p + Vector((side * (0.04 + k * 0.055), 0, 0)), 0.115, 0.024, 12, 5)
        part(npc, "chains_" + ("l" if side > 0 else "r"), b, build, "chain_light")

@piece
def throat_eye(npc):
    part(npc, "eye", "chest", lambda bm: _eye(bm, Vector((0, -0.31, 1.3)), 0.6), "gov_gold")

# ---------------------------------------------------------------- recipes

NINE = {
    # (base, its gear to drop, recolour rules (hue from, hue to, min saturation, rgb), pieces)
    "c9_soldier":     ("warrior_m", ("badge",), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat",)),
    "c9_army_archer": ("rogue_f", ("mask", "badge", "Knife"), [(330, 14, 0.25, WHITE), (170, 270, 0.2, GOLD)], ("gov_surcoat", "longbow_l", "quiver")),
    "c9_battle_mage": ("mage_m", ("badge", "Spellbook", "Mage_Hat"), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("white_robe", "gold_collar", "gov_eye_small")),
    "c9_commander":   ("warrior_m", ("badge",), [(170, 270, 0.15, WHITE), (330, 14, 0.2, GOLD)], ("gov_surcoat", "gold_cape", "white_plume")),
    "c9_elin_mage":   ("c1_elin", ("basket", "herb", "scarf"), [(60, 170, 0.15, WHITE), (170, 270, 0.15, WHITE), (330, 14, 0.25, GOLD)], ("white_robe", "light_chains", "throat_eye")),
    "c9_lira_mage":   ("c1_lira", ("Spellbook", "badge", "ledger"), [(170, 270, 0.15, WHITE), (60, 170, 0.15, WHITE), (330, 14, 0.25, GOLD)], ("white_robe", "light_chains", "throat_eye")),
}

def nine_one(name):
    base, drops, rules, pieces = NINE[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); army_mats()
    recolor(name, rules)
    for p in pieces: PIECES[p](name)

for _n in NINE: PEOPLE[_n] = (lambda n=_n: nine_one(n))

def list_parts(base):
    """what a base brings with it (names to drop)"""
    BASES["probe"] = base
    r = load("probe")
    return sorted(o.name for o in bpy.data.objects if o.parent == r)

def people_sheet9(names=None, cell=360, cols=3):
    """each person three-quarter: Blender/previews/ch9_people.png"""
    import numpy as np
    names = names or list(NINE)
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
    out = bpy.data.images.new("C9Sheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch9_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path

def export9(names=None):
    """V_<npc>.fbx and Textures/vm_<npc>.png for each (after the user approves the sheet)"""
    out = {}
    for n in names or list(NINE):
        make(n); out[n] = export(n)
    return out
