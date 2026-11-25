# Every spell its own icon (the user, 2026-11-24: "every spell must have its own unique icon and its own visual effect,
# never reused, not a recolour of the same shape"). Twenty-one spells shared an icon with another (the builders copied
# one spell's icon for the next); each gets its own glyph here, drawn with the Pit icons' tools in the same spell badge
# (pit_icons.py: a dark rounded badge, a thin gold frame, the element's colour glowing round a light glyph).
# Written to Blender/previews/spell_icons/ and a sheet previews/spell_icons_unique.png; "-- install" copies them to
# Art/Resources/SkillIcons/<skill id>.png.
# Run headless: blender -b --python Blender/tools/spell_icons_unique.py -- install
import sys, shutil
_src = open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\pit_icons.py", encoding="utf-8").read()
exec(_src[:_src.rindex("\nrun()")])

FIRE, ICE, VIOLET, STONE, GREEN, RED, TEAL, GOLD, GREY, DUST, WARM, WATER = \
    (1.0, 0.5, 0.18), (0.62, 0.86, 1.0), (0.72, 0.45, 1.0), (0.72, 0.62, 0.5), (0.55, 0.95, 0.3), (0.95, 0.22, 0.2), \
    (0.45, 1.0, 0.88), (1.0, 0.82, 0.4), (0.7, 0.72, 0.76), (0.85, 0.75, 0.42), (1.0, 0.62, 0.25), (0.4, 0.75, 1.0)

def arrow(x0, y, x1, w=0.05, head=0.12):
    return U(capsule(x0, y, x1 - head * 0.6, y, w), poly([(x1 - head, y - head * 0.9), (x1, y), (x1 - head, y + head * 0.9)]))

def g_charge():        # bull's horns over a rushing arrow, speed streaks behind
    horns = U(capsule(0.3, 0.42, 0.22, 0.24, 0.045), capsule(0.22, 0.24, 0.3, 0.16, 0.03), capsule(0.7, 0.42, 0.78, 0.24, 0.045), capsule(0.78, 0.24, 0.7, 0.16, 0.03))
    head = ellipse(0.5, 0.48, 0.2, 0.13)
    run = arrow(0.18, 0.74, 0.86, 0.045, 0.13)
    streaks = U(capsule(0.1, 0.64, 0.3, 0.64, 0.018), capsule(0.08, 0.84, 0.28, 0.84, 0.018))
    return U(horns, head, run, streaks)

def g_tunnel_rush():   # a pick head driving forward, dust streaks and a broken stone behind it
    pick = U(capsule(0.2, 0.78, 0.6, 0.38, 0.035), *[capsule(a, b, c, d, 0.04) for a, b, c, d in ((0.42, 0.22, 0.6, 0.36), (0.6, 0.36, 0.84, 0.44))])
    streaks = U(capsule(0.1, 0.5, 0.34, 0.5, 0.018), capsule(0.08, 0.62, 0.3, 0.62, 0.018), capsule(0.14, 0.38, 0.32, 0.38, 0.016))
    stone = cut(poly([(0.66, 0.66), (0.82, 0.62), (0.88, 0.78), (0.72, 0.86)]), capsule(0.7, 0.7, 0.84, 0.8, 0.008))
    return U(pick, streaks, stone)

def g_fold():          # a square of air folded over on itself, a swirl where the corners meet
    sheet = poly([(0.18, 0.2), (0.82, 0.2), (0.82, 0.82), (0.18, 0.82)])
    flap = poly([(0.82, 0.2), (0.82, 0.82), (0.36, 0.36)])
    swirl = U(ring(0.52, 0.52, 0.1, 0.022), ring(0.52, 0.52, 0.2, 0.016))
    return U(cut(sheet, U(flap, ellipse(0.52, 0.52, 0.24, 0.24))), cut(flap, capsule(0.82, 0.2, 0.36, 0.36, 0.012)), swirl)

def g_poison_cut():    # a curved knife, three drops of venom off its edge
    blade = cut(ellipse(0.46, 0.42, 0.3, 0.12, -0.7), ellipse(0.52, 0.36, 0.28, 0.1, -0.7))
    grip = capsule(0.2, 0.7, 0.32, 0.58, 0.04)
    drops = U(*[U(ellipse(x, y, 0.035, 0.05), poly([(x - 0.03, y - 0.02), (x, y - 0.09), (x + 0.03, y - 0.02)])) for x, y in ((0.62, 0.66), (0.72, 0.78), (0.54, 0.84))])
    return U(blade, grip, drops)

def g_bloodletter():   # a sickle-edged blade above a large drop of blood
    blade = cut(ring(0.42, 0.42, 0.24, 0.05), box(0, 0.42, 1, 1, 0))
    handle = capsule(0.66, 0.42, 0.78, 0.6, 0.04)
    drop = U(ellipse(0.5, 0.72, 0.12, 0.13), poly([(0.4, 0.68), (0.5, 0.48), (0.6, 0.68)]))
    return U(blade, handle, cut(drop, ellipse(0.46, 0.72, 0.03, 0.05)))

def g_ice_spike():     # a long spear of ice flying on the slant, facets, splinters breaking off its tail
    spear = poly([(0.14, 0.86), (0.24, 0.7), (0.84, 0.14), (0.3, 0.78)])
    facet = capsule(0.26, 0.74, 0.8, 0.18, 0.008)
    splinters = U(poly([(0.12, 0.6), (0.2, 0.56), (0.16, 0.66)]), poly([(0.3, 0.92), (0.38, 0.86), (0.36, 0.95)]), poly([(0.06, 0.78), (0.12, 0.74), (0.1, 0.82)]))
    return U(cut(spear, facet), splinters)

def g_crystal_lance(): # three crystal spikes breaking up out of the ground in a row, rising in size
    ground = box(0.08, 0.8, 0.92, 0.86, 0.01)
    spikes = U(poly([(0.14, 0.8), (0.22, 0.6), (0.3, 0.8)]), poly([(0.34, 0.8), (0.46, 0.42), (0.56, 0.8)]), poly([(0.58, 0.8), (0.74, 0.18), (0.86, 0.8)]))
    facets = U(capsule(0.46, 0.44, 0.48, 0.78, 0.008), capsule(0.74, 0.2, 0.76, 0.78, 0.008))
    return U(cut(spikes, facets), ground)

def g_shadow_lance():  # a black spear-head trailing ragged smoke
    head = poly([(0.86, 0.14), (0.62, 0.3), (0.7, 0.38)])
    shaft = capsule(0.66, 0.34, 0.28, 0.72, 0.03)
    smoke = U(ellipse(0.24, 0.76, 0.1, 0.07), ellipse(0.14, 0.84, 0.08, 0.06), ellipse(0.32, 0.86, 0.07, 0.05), ellipse(0.18, 0.66, 0.06, 0.05))
    return U(head, shaft, cut(smoke, U(ring(0.24, 0.76, 0.05, 0.008), ring(0.14, 0.84, 0.04, 0.008))))

def g_hearthglow():    # a hearth's arch with a flame in it, warmth rising in waves above
    arch = cut(box(0.2, 0.42, 0.8, 0.86, 0.04), U(ellipse(0.5, 0.62, 0.2, 0.22), box(0.3, 0.62, 0.7, 0.86, 0)))
    flame = U(ellipse(0.5, 0.72, 0.1, 0.12), poly([(0.4, 0.72), (0.5, 0.46), (0.6, 0.72)]))
    waves = U(*[cut(ring(0.5, 0.34 - k * 0.1, 0.12 + k * 0.05, 0.016), box(0, 0.34 - k * 0.1, 1, 1, 0)) for k in range(2)])
    return U(arch, flame, waves)

def g_mending_rain():  # a small cloud, drops falling from it onto a heart
    cloud = U(ellipse(0.4, 0.3, 0.16, 0.12), ellipse(0.58, 0.26, 0.16, 0.14), ellipse(0.5, 0.36, 0.26, 0.1))
    drops = U(*[capsule(x, 0.5, x - 0.03, 0.58, 0.018) for x in (0.32, 0.5, 0.68)])
    heart = U(ellipse(0.44, 0.72, 0.08, 0.07), ellipse(0.56, 0.72, 0.08, 0.07), poly([(0.36, 0.74), (0.5, 0.9), (0.64, 0.74)]))
    return U(cloud, drops, heart)

def g_war_cry():       # a war horn with sound waves bursting from its mouth
    horn = poly([(0.14, 0.62), (0.26, 0.56), (0.56, 0.36), (0.56, 0.66), (0.26, 0.68)])
    mouth = ellipse(0.56, 0.51, 0.05, 0.16)
    waves = U(*[cut(ring(0.56, 0.51, 0.16 + k * 0.1, 0.02), box(0, 0, 0.6, 1, 0)) for k in range(3)])
    return U(cut(horn, capsule(0.24, 0.6, 0.5, 0.5, 0.008)), mouth, waves)

def g_hailstorm():     # a heavy cloud, hailstones falling out of it on the slant
    cloud = U(ellipse(0.34, 0.28, 0.16, 0.12), ellipse(0.56, 0.24, 0.2, 0.15), ellipse(0.48, 0.34, 0.3, 0.1))
    stones = U(*[ellipse(x, y, 0.045, 0.045) for x, y in ((0.3, 0.56), (0.48, 0.62), (0.66, 0.54), (0.38, 0.78), (0.58, 0.82), (0.74, 0.72))])
    lines = U(*[capsule(x + 0.04, y - 0.1, x + 0.01, y - 0.05, 0.01) for x, y in ((0.3, 0.56), (0.48, 0.62), (0.66, 0.54))])
    return U(cloud, stones, lines)

def g_ground_slam():   # a fist coming down, the ground cracking out from under it
    fist = U(box(0.36, 0.18, 0.64, 0.46, 0.06), capsule(0.38, 0.2, 0.38, 0.42, 0.035))
    ground = box(0.08, 0.66, 0.92, 0.72, 0.01)
    cracks = U(capsule(0.5, 0.7, 0.3, 0.88, 0.016), capsule(0.5, 0.7, 0.7, 0.88, 0.016), capsule(0.5, 0.7, 0.5, 0.92, 0.016))
    impact = U(capsule(0.22, 0.56, 0.3, 0.6, 0.016), capsule(0.78, 0.56, 0.7, 0.6, 0.016))
    return U(cut(fist, capsule(0.44, 0.3, 0.6, 0.3, 0.008)), cut(ground, cracks), cracks, impact)

def g_frozen_ground(): # the floor sheeted in ice, short spikes standing up, a snowflake above
    ice = box(0.1, 0.72, 0.9, 0.82, 0.02)
    spikes = U(*[poly([(x - 0.05, 0.72), (x, 0.52 + (0.06 if k % 2 else 0)), (x + 0.05, 0.72)]) for k, x in enumerate((0.2, 0.36, 0.52, 0.68, 0.82))])
    flake = U(*[capsule(0.5 + 0.12 * math.cos(a), 0.28 + 0.12 * math.sin(a), 0.5 - 0.12 * math.cos(a), 0.28 - 0.12 * math.sin(a), 0.018) for a in (0, math.pi / 3, 2 * math.pi / 3)])
    return U(cut(ice, U(*[capsule(x, 0.76, x + 0.06, 0.78, 0.006) for x in (0.18, 0.46, 0.7)])), spikes, flake)

def g_rockbreaker():   # a boulder split by a jagged crack, chips flying off
    rock = poly([(0.22, 0.7), (0.26, 0.38), (0.46, 0.24), (0.7, 0.3), (0.8, 0.56), (0.66, 0.78), (0.36, 0.8)])
    crack = U(capsule(0.48, 0.24, 0.44, 0.44, 0.02), capsule(0.44, 0.44, 0.56, 0.58, 0.02), capsule(0.56, 0.58, 0.5, 0.8, 0.02))
    chips = U(poly([(0.82, 0.2), (0.9, 0.24), (0.84, 0.3)]), poly([(0.12, 0.3), (0.2, 0.26), (0.18, 0.36)]), poly([(0.86, 0.72), (0.94, 0.76), (0.88, 0.84)]))
    return U(cut(rock, crack), chips)

def g_smoke():         # three rolling puffs of smoke, one rising from the next
    puffs = U(ellipse(0.32, 0.72, 0.18, 0.13), ellipse(0.6, 0.68, 0.2, 0.15), ellipse(0.48, 0.46, 0.18, 0.14), ellipse(0.62, 0.26, 0.13, 0.1))
    curls = U(ring(0.32, 0.72, 0.08, 0.012), ring(0.6, 0.68, 0.09, 0.012), ring(0.48, 0.46, 0.08, 0.012))
    return cut(puffs, curls)

def g_chokedust():     # a low choking dust cloud full of grit, a cough-mark over it
    cloud = U(ellipse(0.3, 0.66, 0.2, 0.12), ellipse(0.56, 0.62, 0.24, 0.15), ellipse(0.76, 0.7, 0.14, 0.1))
    grit = U(*[ellipse(x, y, 0.016, 0.016) for x, y in ((0.3, 0.64), (0.42, 0.7), (0.56, 0.58), (0.62, 0.7), (0.74, 0.66), (0.48, 0.62))])
    marks = U(capsule(0.36, 0.34, 0.44, 0.24, 0.022), capsule(0.5, 0.32, 0.52, 0.2, 0.022), capsule(0.64, 0.34, 0.6, 0.24, 0.022))
    return U(cut(cloud, grit), marks)

def g_soul_tether():   # a soul torn toward the caster: a ghost-wisp on the right, a hand-ring on the left, a wavering thread
    ghost = U(ellipse(0.72, 0.34, 0.12, 0.13), poly([(0.6, 0.36), (0.84, 0.36), (0.8, 0.62), (0.72, 0.54), (0.64, 0.62)]))
    eyes = U(ellipse(0.68, 0.32, 0.02, 0.03), ellipse(0.76, 0.32, 0.02, 0.03))
    ringc = ring(0.24, 0.68, 0.1, 0.03)
    thread = U(*[capsule(0.3 + 0.08 * k, 0.62 - 0.05 * k + (0.03 if k % 2 else -0.03), 0.38 + 0.08 * k, 0.57 - 0.05 * k + (-0.03 if k % 2 else 0.03), 0.014) for k in range(4)])
    return U(cut(ghost, eyes), ringc, thread)

def g_portal_shield(): # a kite shield standing inside a turning ring of light, gaps in the ring
    shield = U(box(0.36, 0.26, 0.64, 0.52, 0.03), poly([(0.36, 0.52), (0.5, 0.78), (0.64, 0.52)]))
    ringc = cut(ring(0.5, 0.5, 0.36, 0.03), U(box(0.46, 0, 0.54, 0.2, 0), box(0.46, 0.8, 0.54, 1, 0), box(0, 0.46, 0.18, 0.54, 0), box(0.82, 0.46, 1, 0.54, 0)))
    return U(cut(shield, capsule(0.5, 0.3, 0.5, 0.66, 0.012)), ringc)

def g_cave_in():       # a tunnel's arch, the roof stones coming down inside it
    arch = cut(box(0.14, 0.2, 0.86, 0.86, 0.06), U(ellipse(0.5, 0.6, 0.26, 0.3), box(0.24, 0.6, 0.76, 0.86, 0)))
    rocks = U(poly([(0.4, 0.4), (0.48, 0.36), (0.5, 0.46), (0.42, 0.48)]), poly([(0.54, 0.52), (0.64, 0.5), (0.62, 0.6), (0.54, 0.6)]), poly([(0.38, 0.66), (0.46, 0.64), (0.46, 0.74), (0.36, 0.74)]))
    return U(arch, rocks)

def g_warmth_aura():   # a figure in a glowing circle of warmth, short rays round it
    figure = U(ellipse(0.5, 0.36, 0.07, 0.07), poly([(0.4, 0.68), (0.44, 0.46), (0.56, 0.46), (0.6, 0.68)]))
    halo = ring(0.5, 0.52, 0.26, 0.02)
    rays = U(*[capsule(0.5 + 0.3 * math.cos(a), 0.52 + 0.3 * math.sin(a), 0.5 + 0.38 * math.cos(a), 0.52 + 0.38 * math.sin(a), 0.02) for a in [k * math.pi / 4 for k in range(8)]])
    return U(figure, halo, rays)

UNIQUE = {
    "skill_c11_charge": (g_charge, FIRE), "skill_c8m_tunnel_rush": (g_tunnel_rush, STONE), "skill_c9_fold": (g_fold, VIOLET),
    "skill_c11_poison_cut": (g_poison_cut, GREEN), "skill_c8m_bloodletter": (g_bloodletter, RED),
    "skill_c8_ice_spike": (g_ice_spike, ICE), "skill_c8m_crystal_lance": (g_crystal_lance, VIOLET), "skill_ww_shadow_lance": (g_shadow_lance, (0.62, 0.42, 0.85)),
    "skill_c8m_hearthglow": (g_hearthglow, WARM), "skill_ww_mending_rain": (g_mending_rain, WATER),
    "skill_c11_war_cry": (g_war_cry, RED),
    "skill_ww_hailstorm": (g_hailstorm, ICE), "skill_c11_ground_slam": (g_ground_slam, FIRE), "skill_c8_frozen_ground": (g_frozen_ground, ICE), "skill_c8m_rockbreaker": (g_rockbreaker, STONE),
    "skill_c11_smoke": (g_smoke, GREY), "skill_c8m_chokedust": (g_chokedust, DUST),
    "skill_soul_tether": (g_soul_tether, TEAL), "skill_c11_portal_shield": (g_portal_shield, VIOLET),
    "skill_c8m_cave_in": (g_cave_in, STONE), "skill_c8_warmth_aura": (g_warmth_aura, WARM),
}

def run_unique(install=False):
    out = os.path.join(PREV, "spell_icons"); os.makedirs(out, exist_ok=True)
    tiles = []
    for sid, (g, col) in UNIQUE.items():
        tiles.append(save(spell_icon(g(), col), os.path.join(out, sid + ".png")))
        if install: shutil.copyfile(os.path.join(out, sid + ".png"), os.path.join(RES, "SkillIcons", sid + ".png"))
    cols = 7
    rows = (len(tiles) + cols - 1) // cols
    sheet = np.ones((rows * N, cols * N, 4)) * np.array([0.3, 0.3, 0.32, 1.0])
    for k, t in enumerate(tiles):
        r, c = divmod(k, cols); a = t[..., 3:]
        sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] = sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] * (1 - a) + t[..., :3] * a
    img = bpy.data.images.new("sheet", cols * N, rows * N, alpha=True)
    img.pixels = sheet[::-1].ravel(); img.filepath_raw = os.path.join(PREV, "spell_icons_unique.png"); img.file_format = 'PNG'; img.save()
    print("UNIQUE SPELL ICONS DONE", len(tiles), "installed" if install else "preview only")

run_unique("--" in sys.argv and "install" in sys.argv[sys.argv.index("--") + 1:])
