# Chapter VII, the Wildwood's people (2026-10-29, build plan step C8), on the Pit people's tools (ch6_staff.py ->
# ch6_prisoners.py -> ch6_people.py -> act3_people.py: a KayKit body on the shared V rig, its palette recoloured,
# accessories parented to bones). The body faces -Y; T-pose hands at x = +-0.88, z ~ 1.05.
#   the hunters    ww_adventurer (a bounty hunter: leathers, a red bounty sash, a coil of rope; sword and shield)
#                  ww_archer (a bounty archer: forest green, a longbow, a quiver)
#                  ww_volunteer (a village volunteer: a commoner with a pitchfork)
#                  ww_guard (a road warden: the watch in olive, a yellow band)
#                  ww_tracker (a fur mantle, a hatchet, rope)
#                  ww_traveller (a merchant with a pack on his back)
#   Varek Thorne   varek (tall, a long dark-green hooded cloak, a bow on his back, a scar across his cheek)
#   the hamlet     maren (Maren Grau, the chief: an old assassin, grey hair and beard, scars, charcoal, a dagger)
#                  rogue_runner (grey-green, a satchel), rogue_archer (the trader: plum, a bow, a quiver, a satchel),
#                  rogue_thief (the young thief: a rag hood, a knife)
#   the rebuild    ww_runner (2026-11-10: a bounty runner, the hunt's fast foot: light leathers, a red headband, the
#                  bounty sash, a horn at the hip), ww_eelcatcher (Ysbet of the Fenmire: old, a wide reed hat, a mud-brown
#                  shawl, an eel basket on her back, grey hair)
#   the council    council (a ruler in shadow: near black robes, a high collar), messenger (grey, a sealed scroll)
# Run headless with Blender/Nyx.blend (its preview camera and lights):
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch7_people.py').read()); people_sheet()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch6_staff.py").read())

def wild_mats():
    for name, spec in (("cloak_green", ((0.09, 0.16, 0.1), 0.9, 0)), ("fur_brown", ((0.36, 0.27, 0.18), 0.95, 0)),
                       ("sash_red", ((0.55, 0.1, 0.08), 0.85, 0)), ("rope_hemp", ((0.58, 0.47, 0.3), 0.9, 0)),
                       ("band_yellow", ((0.8, 0.65, 0.15), 0.8, 0)), ("tabard_olive", ((0.24, 0.29, 0.14), 0.9, 0)), ("canvas_pack", ((0.5, 0.42, 0.28), 0.95, 0)),
                       ("robe_black", ((0.03, 0.03, 0.035), 0.85, 0)), ("paper_seal", ((0.86, 0.8, 0.64), 0.9, 0)),
                       ("wax_red", ((0.6, 0.08, 0.07), 0.6, 0)), ("charcoal", ((0.13, 0.13, 0.14), 0.9, 0)),
                       ("bowstring", ((0.85, 0.82, 0.72), 0.8, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2])

# ---------------------------------------------------------------- pieces

def _bow(bm, c, up=Vector((0, 0, 1)), side=Vector((0, 1, 0)), L=1.5, bend=0.18):
    """a longbow's stave through c along 'up', bowed toward 'side'; the string straight between its tips"""
    pts = []
    for k in range(9):
        t = k / 8 - 0.5
        pts.append(c + up * (t * L) + side * (bend * (1 - (2 * t) ** 2)))
    for a, b in zip(pts, pts[1:]): cyl(bm, a, b, 0.022, 0.022, 6)
    return pts[0], pts[-1]

@piece
def longbow_l(npc):
    """a longbow held in the left hand, upright"""
    part(npc, "bow", "handslot.l", lambda bm: _bow(bm, Vector((0.88, -0.05, 1.05)), side=Vector((0, -1, 0))), "wood")
    part(npc, "bowstring", "handslot.l", lambda bm: cyl(bm, Vector((0.88, -0.05, 1.8)), Vector((0.88, -0.05, 0.3)), 0.006, 0.006, 4), "bowstring")

@piece
def bow_back(npc):
    """the bow slung across the back, diagonal"""
    d = Vector((0.6, 0, 0.8)).normalized()
    part(npc, "bow_back", "chest", lambda bm: _bow(bm, Vector((0, 0.36, 1.05)), up=d, side=Vector((0, 1, 0)), L=1.45, bend=0.12), "wood")

@piece
def quiver(npc):
    def build(bm):
        a, b = Vector((-0.18, 0.36, 0.75)), Vector((0.05, 0.36, 1.35))
        cyl(bm, a, b, 0.09, 0.1, 8)
        for k in range(5):
            o = Vector(((k - 2) * 0.025, 0.36 + (k % 2) * 0.02, 0))
            cyl(bm, b + o - Vector((0, 0, 0.05)), b + o + Vector((0.03, 0, 0.18)), 0.008, 0.008, 4)
    part(npc, "quiver", "chest", build, "leather")
    part(npc, "fletch", "chest", lambda bm: [ball(bm, Vector((0.05 + (k - 2) * 0.025 + 0.03, 0.36 + (k % 2) * 0.02, 1.52)), (0.02, 0.008, 0.04)) for k in range(5)], "feather_w")

@piece
def bounty_sash(npc):
    part(npc, "sash", "chest", lambda bm: box(bm, Vector((0, -0.02, 0.92)), (0.12, 0.48, 0.95), rot=(0, math.radians(-38), 0)), "sash_red")

@piece
def rope_coil(npc):
    part(npc, "rope", "hips", lambda bm: (torus(bm, Vector((-0.34, 0.0, 0.66)), 0.13, 0.03, 14, 5, tilt=math.radians(90)),
                                          torus(bm, Vector((-0.35, 0.0, 0.66)), 0.11, 0.03, 14, 5, tilt=math.radians(80))), "rope_hemp")

@piece
def pitchfork(npc):
    def build(bm):
        cyl(bm, Vector((-0.88, 0.0, 0.0)), Vector((-0.88, 0.0, 2.0)), 0.025, 0.025, 6)
        cyl(bm, Vector((-0.98, 0.0, 2.0)), Vector((-0.78, 0.0, 2.0)), 0.02, 0.02, 5)
        for x in (-0.98, -0.88, -0.78): cyl(bm, Vector((x, 0.0, 2.0)), Vector((x, 0.0, 2.32)), 0.012, 0.004, 5)
    part(npc, "pitchfork", "handslot.r", build, "wood")

@piece
def warden_band(npc):
    p = bone_at(npc, "upperarm.l") + Vector((0.12, 0, 0))
    part(npc, "warden_band", "upperarm.l", lambda bm: ring_x(bm, p, 0.115, 0.03, 16, 6), "band_yellow")

@piece
def warden_tabard(npc):
    """the road wardens' olive tabard over the armour, a yellow band across it (the watch of the roads)"""
    part(npc, "tabard", "chest", lambda bm: apron_sheet(bm, top_z=1.32, bottom_z=0.42, front_y=-0.36, width=0.6, flare=0.12), "tabard_olive")
    part(npc, "tabard_back", "chest", lambda bm: apron_sheet(bm, top_z=1.32, bottom_z=0.45, front_y=0.3, width=0.6, flare=0.12), "tabard_olive")
    part(npc, "tabard_band", "chest", lambda bm: box(bm, Vector((0, -0.42, 0.95)), (0.62, 0.03, 0.09)), "band_yellow")

@piece
def fur_mantle(npc):
    part(npc, "mantle", "chest", lambda bm: cloak(bm, 1.38, 0.95, 0.3, 0.75, 0.25), "fur_brown")

@piece
def hatchet(npc):
    part(npc, "hatchet", "handslot.r", lambda bm: (cyl(bm, Vector((-0.88, 0.12, 1.05)), Vector((-0.88, -0.45, 1.05)), 0.03, 0.03, 6)), "wood")
    part(npc, "hatchet_head", "handslot.r", lambda bm: box(bm, Vector((-0.88, -0.42, 1.12)), (0.025, 0.12, 0.18)), "steel")

@piece
def backpack(npc):
    def build(bm):
        box(bm, Vector((0, 0.36, 1.0)), (0.48, 0.26, 0.6))
        ball(bm, Vector((0, 0.36, 1.32)), (0.25, 0.14, 0.1))
    part(npc, "pack", "chest", build, "canvas_pack")
    part(npc, "pack_roll", "chest", lambda bm: cyl(bm, Vector((-0.28, 0.4, 0.66)), Vector((0.28, 0.4, 0.66)), 0.09, 0.09, 8), "blanket_brown")

@piece
def satchel(npc):
    part(npc, "satchel", "hips", lambda bm: box(bm, Vector((0.32, -0.08, 0.66)), (0.08, 0.3, 0.26)), "leather")
    part(npc, "satchel_strap", "chest", lambda bm: box(bm, Vector((0, -0.02, 0.98)), (0.06, 0.48, 0.9), rot=(0, math.radians(38), 0)), "leather")

@piece
def green_hood(npc):
    part(npc, "hood", "head", hood, "cloak_green")
    o = bpy.data.objects["A_" + npc + "_hood"]
    for p_ in o.data.polygons: p_.use_smooth = True

@piece
def long_green_cloak(npc):
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.42, 0.12, 0.34, 0.85, 0.35), "cloak_green")

@piece
def scar_cheek(npc):
    c, h = head_box(npc)
    part(npc, "scar", "head", lambda bm: box(bm, Vector((-h.x * 0.42, -h.y * 0.98, c.z - h.z * 0.15)), (0.03, 0.02, 0.34), rot=(0, math.radians(-30), 0)), "blood_dry")

@piece
def dagger_hip(npc):
    part(npc, "dagger", "hips", lambda bm: (box(bm, Vector((-0.33, -0.05, 0.55)), (0.03, 0.05, 0.28)),
                                            box(bm, Vector((-0.33, -0.05, 0.71)), (0.04, 0.14, 0.03))), "steel")
    part(npc, "dagger_grip", "hips", lambda bm: cyl(bm, Vector((-0.33, -0.05, 0.72)), Vector((-0.33, -0.05, 0.84)), 0.022, 0.022, 6), "leather_black")

@piece
def knife_r(npc):
    part(npc, "knife", "handslot.r", lambda bm: box(bm, Vector((-0.88, -0.3, 1.05)), (0.022, 0.3, 0.05)), "steel")

@piece
def charcoal_cloak(npc):
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.4, 0.35, 0.33, 0.8, 0.25), "charcoal")

@piece
def robe_to_ground(npc):
    part(npc, "robe", "chest", lambda bm: cloak(bm, 1.45, 0.02, 0.32, 0.95, 0.5), "robe_black")

@piece
def high_collar(npc):
    c, h = head_box(npc)
    part(npc, "collar", "chest", lambda bm: cyl(bm, Vector((0, 0.02, 1.38)), Vector((0, 0.06, 1.62)), 0.3, 0.38, 14), "robe_black")

@piece
def sealed_scroll(npc):
    part(npc, "scroll", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, -0.2, 0.95)), Vector((-0.88, -0.2, 1.2)), 0.04, 0.04, 8), "paper_seal")
    part(npc, "seal", "handslot.r", lambda bm: ball(bm, Vector((-0.88, -0.245, 1.07)), (0.035, 0.015, 0.035)), "wax_red")

@piece
def red_headband(npc):
    """the runners' red band round the brow, its two tails behind"""
    c, h = head_box(npc)
    part(npc, "headband", "head", lambda bm: torus(bm, Vector((c.x, c.y, c.z + h.z * 0.2)), h.x * 0.9, 0.04, 20, 5), "sash_red")
    part(npc, "headband_tails", "head", lambda bm: [box(bm, Vector((s * 0.06, c.y + h.y * 0.95, c.z + h.z * 0.2 - 0.14)), (0.07, 0.02, 0.3), rot=(math.radians(-18), 0, s * 0.25)) for s in (-1, 1)], "sash_red")

@piece
def horn_hip(npc):
    """a signalling horn slung at the right hip (the runner's call brings the hunt)"""
    def build(bm):
        pts = [Vector((-0.36, -0.1, 0.72)), Vector((-0.38, -0.02, 0.64)), Vector((-0.39, 0.1, 0.6)), Vector((-0.39, 0.22, 0.62))]
        rs = [0.02, 0.035, 0.05, 0.07]
        for k in range(3): cyl(bm, pts[k], pts[k + 1], rs[k], rs[k + 1], 8)
    part(npc, "horn", "hips", build, "horn_bone")
    part(npc, "horn_rim", "hips", lambda bm: cyl(bm, Vector((-0.39, 0.21, 0.62)), Vector((-0.39, 0.235, 0.622)), 0.075, 0.075, 8), "band_yellow")
    part(npc, "horn_strap", "chest", lambda bm: box(bm, Vector((0, -0.02, 0.98)), (0.05, 0.48, 0.9), rot=(0, math.radians(-38), 0)), "leather")

@piece
def leg_wraps(npc):
    """cloth wound up the shins for running"""
    for s, side in ((1, "l"), (-1, "r")):
        part(npc, "wrap_" + side, "lowerleg." + side, lambda bm, s=s: [torus(bm, Vector((s * 0.17, 0.0, 0.14 + 0.07 * k)), 0.135, 0.028, 14, 4) for k in range(4)], "canvas_pack")

@piece
def reed_hat(npc):
    """a wide, shallow hat plaited of reeds, tied under the chin"""
    c, h = head_box(npc)
    top = c.z + h.z * 0.62
    part(npc, "reed_hat", "head", lambda bm: (cyl(bm, Vector((c.x, c.y, top - 0.02)), Vector((c.x, c.y, top + 0.2)), 0.68, 0.16, 14),
                                              cyl(bm, Vector((c.x, c.y, top + 0.2)), Vector((c.x, c.y, top + 0.27)), 0.16, 0.05, 10)), "reed_straw")
    part(npc, "reed_hat_rim", "head", lambda bm: torus(bm, Vector((c.x, c.y, top - 0.02)), 0.68, 0.025, 20, 4), "reed_dark")
    part(npc, "reed_hat_band", "head", lambda bm: torus(bm, Vector((c.x, c.y, top + 0.1)), 0.42, 0.02, 16, 4), "reed_dark")

@piece
def fen_shawl(npc):
    """a mud-brown shawl over the shoulders, knotted in front"""
    part(npc, "shawl", "chest", lambda bm: cloak(bm, 1.38, 0.7, 0.3, 0.8, 0.2), "shawl_mud")
    part(npc, "shawl_front", "chest", lambda bm: [cyl(bm, Vector((s * 0.36, -0.2, 1.3)), Vector((0, -0.4, 1.02)), 0.1, 0.06, 8) for s in (-1, 1)], "shawl_mud")
    part(npc, "shawl_knot", "chest", lambda bm: ball(bm, Vector((0, -0.42, 1.0)), (0.08, 0.06, 0.08), 1), "shawl_mud")
    part(npc, "shawl_ends", "chest", lambda bm: [box(bm, Vector((s * 0.05, -0.43, 0.86)), (0.07, 0.03, 0.22), rot=(0, s * 0.25, 0)) for s in (-1, 1)], "shawl_mud")

@piece
def eel_basket(npc):
    """a long wicker eel trap on her back, its strap across the chest; an eel's tail out of its mouth"""
    def build(bm):
        a, b = Vector((-0.2, 0.42, 0.6)), Vector((0.16, 0.42, 1.35))
        d = (b - a)
        cyl(bm, a, a + d * 0.75, 0.1, 0.17, 10); cyl(bm, a + d * 0.75, b, 0.17, 0.12, 10)
    part(npc, "eel_basket", "chest", build, "reed_straw")
    def hoops(bm):
        a, b = Vector((-0.2, 0.42, 0.6)), Vector((0.16, 0.42, 1.35))
        for t, r in ((0.15, 0.115), (0.45, 0.145), (0.75, 0.175), (0.97, 0.125)):
            q = a.lerp(b, t); cyl(bm, q - (b - a).normalized() * 0.015, q + (b - a).normalized() * 0.015, r + 0.012, r + 0.012, 10)
    part(npc, "eel_basket_hoops", "chest", hoops, "reed_dark")
    part(npc, "eel_tail", "chest", lambda bm: (cyl(bm, Vector((0.16, 0.42, 1.35)), Vector((0.24, 0.44, 1.5)), 0.035, 0.03, 6),
                                               cyl(bm, Vector((0.24, 0.44, 1.5)), Vector((0.34, 0.4, 1.52)), 0.03, 0.008, 6)), "eel_skin")
    part(npc, "eel_strap", "chest", lambda bm: box(bm, Vector((0, -0.02, 0.98)), (0.05, 0.48, 0.9), rot=(0, math.radians(38), 0)), "rope_hemp")

@piece
def grey_bun(npc):
    """grey hair drawn back under the hat: a cap of it and a knot at the nape"""
    c, h = head_box(npc)
    part(npc, "grey_bun", "head", lambda bm: ball(bm, Vector((c.x, c.y + h.y * 1.05, c.z - h.z * 0.25)), (0.13, 0.11, 0.12), 1), "hair_grey")

@piece
def wading_boots(npc):
    """tall mud-dark boots for the fen"""
    for s, side in ((1, "l"), (-1, "r")):
        part(npc, "wboot_" + side, "foot." + side, lambda bm, s=s: ball(bm, Vector((s * 0.17, -0.1, 0.1)), (0.18, 0.27, 0.14), 2), "boot_mud")
        part(npc, "wshaft_" + side, "lowerleg." + side, lambda bm, s=s: cyl(bm, Vector((s * 0.17, 0.0, 0.06)), Vector((s * 0.17, 0.0, 0.4)), 0.15, 0.17, 12), "boot_mud")

def rebuild_mats():
    for name, spec in (("horn_bone", ((0.82, 0.76, 0.6), 0.6, 0)), ("reed_straw", ((0.66, 0.58, 0.34), 0.95, 0)), ("reed_dark", ((0.4, 0.34, 0.2), 0.95, 0)),
                       ("shawl_mud", ((0.19, 0.15, 0.11), 0.95, 0)), ("eel_skin", ((0.16, 0.2, 0.16), 0.35, 0)), ("boot_mud", ((0.09, 0.075, 0.06), 0.8, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2])

# ---------------------------------------------------------------- recipes: (base, its gear to drop, recolour rules, pieces)

BLUE, RED, SKIN_HAIR = (170, 270), (330, 14), (15, 45)
WILD = {
    "ww_adventurer": ("warrior_m", ("Knight_Helmet", "badge"), [(170, 270, 0.2, (0.36, 0.25, 0.14)), (330, 14, 0.25, (0.22, 0.3, 0.16))], ("bounty_sash", "rope_coil")),
    "ww_archer":     ("rogue_f", ("mask", "badge", "Knife"), [(330, 14, 0.25, (0.2, 0.32, 0.18)), (170, 270, 0.2, (0.3, 0.22, 0.14))], ("longbow_l", "quiver")),
    "ww_volunteer":  ("commoner_m", (), [(170, 270, 0.2, (0.45, 0.38, 0.25))], ("pitchfork",)),
    "ww_guard":      ("guard", (), [(170, 270, 0.2, (0.24, 0.3, 0.15))], ("warden_tabard",)),
    "ww_tracker":    ("warrior_b", ("2H_Axe", "badge"), [(170, 270, 0.2, (0.33, 0.24, 0.15)), (330, 14, 0.25, (0.3, 0.22, 0.13))], ("fur_mantle", "hatchet", "rope_coil")),
    "ww_traveller":  ("merchant", (), [], ("backpack",)),
    "varek":         ("rogue_m", ("badge", "Knife", "cloak", "mask"), [(15, 45, 0.5, (0.12, 0.09, 0.07)), (330, 14, 0.25, (0.12, 0.2, 0.12))],
                      ("long_green_cloak", "green_hood", "bow_back", "quiver", "scar_cheek")),
    "maren":         ("mage_m", ("2H_Staff", "Spellbook", "Mage_Hat", "badge"), [(170, 270, 0.2, (0.13, 0.13, 0.14)), (330, 14, 0.25, (0.28, 0.08, 0.08))],
                      ("charcoal_cloak", "long_grey_beard", "grey_mop", "scars", "dagger_hip")),
    "rogue_runner":  ("rogue_m", ("badge", "Knife"), [(330, 14, 0.25, (0.28, 0.32, 0.26))], ("satchel",)),
    "rogue_archer":  ("rogue_f", ("badge", "Knife"), [(330, 14, 0.25, (0.32, 0.17, 0.3))], ("longbow_l", "quiver", "satchel")),
    "rogue_thief":   ("commoner_m", ("cap", "peak"), rags((0.35, 0.28, 0.2)), ("rag_hood", "knife_r")),
    "ww_runner":     ("commoner_m", ("cap", "peak"), [(170, 270, 0.2, (0.36, 0.28, 0.17)), (60, 170, 0.2, (0.3, 0.24, 0.16))],
                      ("red_headband", "bounty_sash", "horn_hip", "leg_wraps")),
    "ww_eelcatcher": ("commoner_f", ("apron", "scarf"), [(36, 62, 0.3, (0.62, 0.62, 0.6)), (170, 270, 0.15, (0.24, 0.3, 0.26)), (330, 14, 0.2, (0.33, 0.28, 0.2)), (62, 160, 0.2, (0.27, 0.31, 0.22))],
                      ("grey_bun", "reed_hat", "fen_shawl", "eel_basket", "wading_boots")),
    "council":       ("noble_m", ("chain", "feather", "hatbrim", "hatcrown", "medal"), [(45, 14, 0.12, (0.05, 0.05, 0.06))], ("robe_to_ground", "high_collar")),
    "messenger":     ("official", (), [(170, 270, 0.15, (0.32, 0.32, 0.34)), (330, 14, 0.2, (0.22, 0.22, 0.24))], ("sealed_scroll",)),
}

def wild_one(name):
    base, drops, rules, pieces = WILD[name]
    BASES[name] = base
    load(name)
    if drops: drop(name, *drops)
    prison_mats(); ink_mats(); wild_mats(); rebuild_mats()
    recolor(name, rules)   # its own copy of the palette (unchanged when there are no rules)
    for p in pieces: PIECES[p](name)

for _n in WILD: PEOPLE[_n] = (lambda n=_n: wild_one(n))

def people_sheet(names=None, cell=360, cols=5):
    """each person three-quarter, one review sheet: Blender/previews/ch7_people.png"""
    import numpy as np
    tag = "ch7_people" if not names else "ch7_people_" + "_".join(n.replace("ww_", "") for n in names)
    names = names or list(WILD)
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
    out = bpy.data.images.new("C7Sheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, tag + ".png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path
