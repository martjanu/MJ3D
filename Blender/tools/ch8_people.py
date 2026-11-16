# Chapter VIII, the Greyspine's people (2026-10-29), on Chapter VII's tools (ch7_people.py -> ch6 -> act3: a KayKit
# body on the shared V rig, its palette recoloured, accessories parented to bones, in materials the Unity side knows).
#   Wren Morne   wren: Vaelor's younger sister, a mage of Emberfall's tower: the young rogue body (no beard, unlike
#                mage_f), recoloured in the tower's deep blue and warm brown, a long lapis cloak, a satchel of a
#                mage's things, a blue crystal at her throat
# Run headless with Blender/Nyx.blend (its preview camera and lights):
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch8_people.py').read()); people_sheet8()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch7_people.py").read())

@piece
def lapis_cloak(npc):
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.4, 0.22, 0.33, 0.8, 0.3), "lapis")

@piece
def crystal_pendant(npc):
    part(npc, "pendant_cord", "chest", lambda bm: box(bm, Vector((0, -0.33, 1.3)), (0.012, 0.012, 0.12)), "leather_black")
    part(npc, "pendant", "chest", lambda bm: ball(bm, Vector((0, -0.355, 1.2)), (0.035, 0.025, 0.055)), "ice_crystal")

# ---------------------------------------------------------------- Emberfall in winter (2026-11-17)
# The user: "the NPC models must look warmly dressed"; "an NPC needn't have every warm thing: the mage can keep his
# mage's hat, others other accessories". So each of the village's people gets a few pieces of their own over the body
# they had: fur hats and knitted caps, a fur-trimmed hood, a fur collar or a capelet over the shoulders, a scarf,
# mittens, fur boots, a long coat's back. All built here, on the bones.

def winter_mats():
    for name, spec in (("fur_white", ((0.86, 0.84, 0.78), 0.95, 0)), ("fur_grey", ((0.46, 0.45, 0.43), 0.95, 0)), ("fur_dark", ((0.2, 0.16, 0.12), 0.95, 0)),
                       ("hide_tan", ((0.52, 0.4, 0.26), 0.9, 0)), ("wool_red", ((0.5, 0.14, 0.12), 0.95, 0)), ("wool_green", ((0.2, 0.32, 0.2), 0.95, 0)),
                       ("wool_cream", ((0.8, 0.75, 0.63), 0.95, 0)), ("wool_grey", ((0.36, 0.36, 0.38), 0.95, 0)), ("wool_blue", ((0.16, 0.24, 0.48), 0.95, 0)),
                       ("wool_ochre", ((0.62, 0.45, 0.16), 0.95, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2])

def _smooth(npc, name):
    o = bpy.data.objects["A_" + npc + "_" + name]
    for p_ in o.data.polygons: p_.use_smooth = True

def fur_hat(npc, mat, flaps=True):
    """a round fur cap pulled down to the brows, a thick band round it, flaps over the ears"""
    c, h = head_box(npc)
    part(npc, "furhat", "head", lambda bm: ball(bm, Vector((c.x, c.y, c.z + h.z * 0.42)), (h.x * 1.07, h.y * 1.07, h.z * 0.72), 2), mat); _smooth(npc, "furhat")
    part(npc, "furhat_band", "head", lambda bm: torus(bm, Vector((c.x, c.y, c.z + h.z * 0.36)), h.x * 1.04, 0.1, 20, 6), mat); _smooth(npc, "furhat_band")
    if flaps:
        part(npc, "furhat_flaps", "head", lambda bm: [ball(bm, Vector((c.x + s_ * h.x * 1.02, c.y + 0.03, c.z - h.z * 0.12)), (0.09, 0.2, 0.3), 2) for s_ in (-1, 1)], mat); _smooth(npc, "furhat_flaps")

def knit_cap(npc, mat, band, bobble=True):
    """a knitted cap, its turned-up band in another wool, a bobble on top"""
    c, h = head_box(npc)
    part(npc, "cap", "head", lambda bm: ball(bm, Vector((c.x, c.y, c.z + h.z * 0.45)), (h.x * 1.05, h.y * 1.05, h.z * 0.7), 2), mat); _smooth(npc, "cap")
    part(npc, "cap_band", "head", lambda bm: torus(bm, Vector((c.x, c.y, c.z + h.z * 0.4)), h.x * 1.03, 0.07, 20, 5), band)
    if bobble: part(npc, "cap_bobble", "head", lambda bm: ball(bm, Vector((c.x, c.y, c.z + h.z * 1.2)), (0.1, 0.1, 0.1), 1), band)

def trimmed_hood(npc, mat, trim):
    """a wool hood up over the head, a roll of fur round the face"""
    c, h = head_box(npc)
    part(npc, "hood", "head", hood, mat); _smooth(npc, "hood")
    part(npc, "hood_trim", "head", lambda bm: torus(bm, Vector((0, -h.y * 0.92, c.z + 0.0)), h.x * 0.86, 0.085, 22, 6, tilt=math.radians(90)), trim); _smooth(npc, "hood_trim")

def fur_collar(npc, mat):
    part(npc, "collar", "chest", lambda bm: torus(bm, Vector((0, 0.02, 1.2)), 0.3, 0.1, 18, 6), mat); _smooth(npc, "collar")

def capelet(npc, mat, trim=None):
    """a short cape over both shoulders, front and back, closed at the throat"""
    part(npc, "capelet", "chest", lambda bm: cyl(bm, Vector((0, 0.02, 0.86)), Vector((0, 0.02, 1.24)), 0.52, 0.24, 16), mat); _smooth(npc, "capelet")
    part(npc, "capelet_trim", "chest", lambda bm: torus(bm, Vector((0, 0.02, 0.87)), 0.52, 0.055, 22, 5), trim or mat)
    part(npc, "capelet_neck", "chest", lambda bm: torus(bm, Vector((0, 0.02, 1.22)), 0.26, 0.08, 16, 5), trim or mat)

def scarf(npc, mat):
    part(npc, "wscarf", "chest", lambda bm: torus(bm, Vector((0, 0.0, 1.19)), 0.28, 0.085, 18, 6), mat); _smooth(npc, "wscarf")
    part(npc, "wscarf_end", "chest", lambda bm: box(bm, Vector((0.13, -0.33, 0.98)), (0.13, 0.05, 0.36), rot=(math.radians(8), 0, math.radians(-6))), mat)

def mittens(npc, mat, cuff):
    for s_, side in ((1, "l"), (-1, "r")):
        part(npc, "mitt_" + side, "hand." + side, lambda bm, s_=s_: (ball(bm, Vector((s_ * 0.9, 0.0, 1.09)), (0.15, 0.12, 0.12), 2),
                                                                    ball(bm, Vector((s_ * 0.88, -0.1, 1.1)), (0.06, 0.07, 0.05), 1)), mat)
        _smooth(npc, "mitt_" + side)
        part(npc, "mittcuff_" + side, "hand." + side, lambda bm, s_=s_: ring_x(bm, Vector((s_ * 0.76, 0.0, 1.1)), 0.1, 0.045, 14, 6), cuff)

def fur_boots(npc, mat, cuff):
    for s_, side in ((1, "l"), (-1, "r")):
        part(npc, "fboot_" + side, "foot." + side, lambda bm, s_=s_: ball(bm, Vector((s_ * 0.17, -0.1, 0.1)), (0.18, 0.27, 0.14), 2), mat)
        part(npc, "fshaft_" + side, "lowerleg." + side, lambda bm, s_=s_: cyl(bm, Vector((s_ * 0.17, 0.0, 0.06)), Vector((s_ * 0.17, 0.0, 0.34)), 0.15, 0.17, 12), mat)
        part(npc, "fcuff_" + side, "lowerleg." + side, lambda bm, s_=s_: torus(bm, Vector((s_ * 0.17, 0.0, 0.35)), 0.17, 0.055, 14, 5), cuff)

def coat_back(npc, mat):
    part(npc, "coat", "chest", lambda bm: cloak(bm, 1.18, 0.22, 0.28, 0.78, 0.3), mat)

def wp(name, fn): PIECES[name] = fn

wp("bram_hat", lambda n: fur_hat(n, "fur_brown")); wp("bram_cape", lambda n: capelet(n, "fur_brown")); wp("bram_coat", lambda n: coat_back(n, "hide_tan"))
wp("bram_mitts", lambda n: mittens(n, "hide_tan", "fur_brown")); wp("bram_boots", lambda n: fur_boots(n, "hide_tan", "fur_brown"))
wp("hilde_hood", lambda n: trimmed_hood(n, "wool_red", "fur_white")); wp("hilde_cape", lambda n: capelet(n, "fur_white")); wp("hilde_mitts", lambda n: mittens(n, "fur_white", "fur_white"))
wp("hilde_boots", lambda n: fur_boots(n, "hide_tan", "fur_white"))
wp("odran_hat", lambda n: fur_hat(n, "fur_dark")); wp("odran_collar", lambda n: fur_collar(n, "fur_dark")); wp("odran_boots", lambda n: fur_boots(n, "hide_tan", "fur_dark"))
wp("sefa_cap", lambda n: knit_cap(n, "wool_green", "wool_cream")); wp("sefa_scarf", lambda n: scarf(n, "wool_cream")); wp("sefa_mitts", lambda n: mittens(n, "wool_green", "wool_cream"))
wp("sefa_boots", lambda n: fur_boots(n, "hide_tan", "fur_grey"))
wp("ilvane_collar", lambda n: fur_collar(n, "fur_white")); wp("ilvane_cloak", lambda n: coat_back(n, "wool_blue")); wp("ilvane_mitts", lambda n: mittens(n, "wool_blue", "fur_white"))
wp("gerd_hat", lambda n: fur_hat(n, "fur_grey", flaps=False)); wp("gerd_scarf", lambda n: scarf(n, "wool_ochre")); wp("gerd_coat", lambda n: coat_back(n, "fur_grey"))
wp("gerd_mitts", lambda n: mittens(n, "hide_tan", "fur_grey"))
wp("tomas_cap", lambda n: knit_cap(n, "wool_grey", "wool_red", bobble=False)); wp("tomas_scarf", lambda n: scarf(n, "wool_red")); wp("tomas_mitts", lambda n: mittens(n, "wool_grey", "wool_grey"))
wp("agna_hood", lambda n: trimmed_hood(n, "wool_grey", "wool_cream")); wp("agna_boots", lambda n: fur_boots(n, "hide_tan", "fur_grey"))
wp("wren_collar", lambda n: fur_collar(n, "fur_white")); wp("wren_mitts", lambda n: mittens(n, "lapis", "fur_white")); wp("wren_boots", lambda n: fur_boots(n, "hide_tan", "fur_white"))

EIGHT = {
    "wren": ("commoner_f", ("apron", "scarf"), [(170, 270, 0.15, (0.16, 0.24, 0.48)), (330, 14, 0.2, (0.42, 0.3, 0.2)), (45, 160, 0.2, (0.2, 0.3, 0.55))],
             ("lapis_cloak", "satchel", "crystal_pendant", "wren_collar", "wren_mitts", "wren_boots")),
    # Bram Coldwater, headman and mountain guide: furs head to foot, a coil of rope
    "c8_bram":   ("merchant", ("feather", "hatbrim", "hatcrown", "purse"), [(170, 270, 0.2, (0.3, 0.24, 0.16)), (330, 14, 0.25, (0.26, 0.2, 0.14))],
                  ("bram_hat", "bram_cape", "bram_coat", "bram_mitts", "bram_boots", "rope_coil")),
    # Hilde Varn, the furrier: her own best work on her back (white fur), a red hood
    "c8_hilde":  ("commoner_f", ("apron", "scarf", "scarftail"), [(170, 270, 0.15, (0.45, 0.18, 0.15)), (330, 14, 0.2, (0.4, 0.3, 0.2))],
                  ("hilde_hood", "hilde_cape", "hilde_mitts", "hilde_boots")),
    # Odran Kell, the smith: the forge keeps him warm; a fur cap and collar, his apron and hammer, bare hands
    "c8_odran":  ("smith", (), [], ("odran_hat", "odran_collar", "odran_boots")),
    # Sefa Lind, the gear-maker: a knitted cap and scarf, mittens, a coil of her own rope
    "c8_sefa":   ("rogue_f", ("mask", "badge", "Knife", "Knife_Offhand"), [(330, 14, 0.25, (0.24, 0.3, 0.22))], ("sefa_cap", "sefa_scarf", "sefa_mitts", "sefa_boots", "rope_coil")),
    # Master Ilvane, the tower's mage: he keeps his mage's hat and staff; a white fur collar, a long blue cloak, mittens
    "c8_ilvane": ("mage_m", ("Spellbook", "badge"), [(330, 14, 0.25, (0.16, 0.24, 0.48))], ("ilvane_collar", "ilvane_cloak", "ilvane_mitts")),
    # Gerd Ashby, the trader: a grey fur hat and coat, an ochre scarf, his purse still at his belt
    "c8_gerd":   ("merchant", ("feather", "hatbrim", "hatcrown"), [(170, 270, 0.2, (0.34, 0.3, 0.26))], ("gerd_hat", "gerd_scarf", "gerd_coat", "gerd_mitts")),
    # Tomas, a refugee from the lowlands: what he was given: a knitted cap, a red scarf, mittens, wraps on his legs
    "c8_tomas":  ("commoner_m", ("cap", "peak"), [(170, 270, 0.2, (0.36, 0.3, 0.22))], ("tomas_cap", "tomas_scarf", "tomas_mitts", "leg_wraps")),
    # Agna, once a prisoner in the mine: grey hair under a grey wool hood, a blanket shawl knotted in front
    "c8_agna":   ("commoner_f", ("apron", "scarf", "scarftail"), [(36, 62, 0.3, (0.62, 0.62, 0.6)), (170, 270, 0.15, (0.3, 0.3, 0.32)), (330, 14, 0.2, (0.33, 0.28, 0.24))],
                  ("agna_hood", "fen_shawl", "agna_boots")),
}

_wild_one = wild_one
def wild_one(name):
    winter_mats()
    _wild_one(name)

for _n in EIGHT:
    WILD[_n] = EIGHT[_n]
    PEOPLE[_n] = (lambda n=_n: wild_one(n))

def export_all8(names=None):
    """every one of Emberfall's people to Art/Chapter5 (V_<name>.fbx, Textures/vm_<name>.png)"""
    for n in (names or list(EIGHT)):
        make(n); print("EXPORTED", n, export(n))

def people_sheet8(cell=420, cols=5):
    """Emberfall's people, three-quarter and from the back, on one sheet: Blender/previews/ch8_people.png"""
    import numpy as np
    names = list(EIGHT)
    for n in names:
        make(n); render(n)
    tiles = [(n, v) for v in ("34", "back") for n in names]
    per = cols; rows = (len(tiles) + per - 1) // per
    big = np.zeros((rows * cell, per * cell, 4), dtype=np.float32); big[..., 3] = 1
    for k, (n, v) in enumerate(tiles):
        img = bpy.data.images.load(os.path.join(PREV, n + "_" + v + ".png"), check_existing=False)
        w, h = img.size; hh = int(cell * h / w)
        img.scale(cell, hh)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(hh, cell, 4)
        bpy.data.images.remove(img)
        y_off = max(0, (hh - cell) // 2); px = px[y_off:y_off + cell]
        r, c = divmod(k, per); y0 = (rows - 1 - r) * cell
        big[y0:y0 + px.shape[0], c * cell:(c + 1) * cell] = px
    out = bpy.data.images.new("C8Sheet", per * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch8_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path
