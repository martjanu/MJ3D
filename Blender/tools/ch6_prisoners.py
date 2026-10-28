# Chapter VI prisoners (2026-10-28): the Pit holds 200 x 2 = 400 at the start, people fighting to stay alive. About 20
# types in four kinds; the game mixes them per prisoner (tint, size, pieces on or off) so no two side by side look alike:
#   worn    thin and tired: sallow skin, a blanket, a scraggly beard, a rag hood
#   beaten  bandages, a sling, a black eye, a crutch
#   mad     wild hair, chains wound round the body, shackles with a broken chain
#   killers scars, war paint, a sack mask, a shiv or a bone club
# Each: a KayKit base without its gear, its clothes turned to prison rags, pieces by kind (act3_people.py's tools).
# Run in Blender with Blender/Nyx.blend open: exec(open(r"...\ch6_prisoners.py").read()); prisoner_sheet()
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch6_people.py").read())

def prison_mats():
    for name, spec in (("rag_sack", ((0.4, 0.35, 0.27), 0.95, 0)), ("rag_grey", ((0.33, 0.33, 0.31), 0.95, 0)),
                       ("bandage", ((0.8, 0.76, 0.66), 0.9, 0)), ("blood_dry", ((0.33, 0.07, 0.06), 0.8, 0)),
                       ("iron_rust", ((0.3, 0.21, 0.15), 0.55, 0.5)), ("hair_dark", ((0.1, 0.08, 0.07), 0.9, 0)),
                       ("hair_grey", ((0.58, 0.57, 0.55), 0.9, 0)), ("bone_old", ((0.8, 0.75, 0.62), 0.8, 0)),
                       ("paint_black", ((0.04, 0.04, 0.05), 0.7, 0)), ("bruise", ((0.25, 0.16, 0.3), 0.8, 0)),
                       ("blanket_brown", ((0.3, 0.22, 0.15), 0.95, 0))):
        if name not in MATS: MATS[name] = acc_mat(name, spec[0], spec[1], spec[2])

# recolour rules (hue from, hue to, min saturation, target): every coloured cloth outside the skin/hair band -> rags;
# PALE turns the skin sallow and the hair dark, for the worn and the mad
def rags(tone=(0.42, 0.37, 0.29)): return [(45, 14, 0.25, tone)]
PALE = [(15, 45, 0.5, (0.17, 0.13, 0.1)),        # the hair first (more saturated): dark, unwashed
        (15, 45, 0.15, (0.8, 0.71, 0.62))]       # then the skin: sallow

def head_box(npc):
    hs = [o for o in bpy.data.objects if o.parent == rig(npc) and o.type == 'MESH' and "_Head" in o.name]
    vs = [hs[0].matrix_world @ v.co for v in hs[0].data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return (mn + mx) / 2, (mx - mn) / 2

def bone_at(npc, b):
    r = rig(npc); return r.matrix_world @ r.data.bones[b].head_local

def ring_x(bm, c, R, r, n=14, m=6):
    """a ring round the X axis (a shackle on a T-pose arm)"""
    vs = []
    for i in range(n):
        a = 2 * math.pi * i / n; row = []
        for j in range(m):
            b = 2 * math.pi * j / m
            row.append(bm.verts.new(c + Vector((r * math.sin(b), (R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a)))))
        vs.append(row)
    for i in range(n):
        for j in range(m):
            bm.faces.new((vs[i][j], vs[(i + 1) % n][j], vs[(i + 1) % n][(j + 1) % m], vs[i][(j + 1) % m]))

def chain_down(bm, top, links=4, size=0.05):
    for k in range(links):
        torus(bm, top - Vector((0, 0, k * size * 1.6)), size, size * 0.28, 10, 5, tilt=math.radians(90 if k % 2 else 0))

PIECES = {}
def piece(fn):
    PIECES[fn.__name__] = fn; return fn

@piece
def head_bandage(npc):
    c, h = head_box(npc)
    part(npc, "head_bandage", "head", lambda bm: (torus(bm, Vector((0, 0, c.z + h.z * 0.35)), h.x * 1.0, 0.06, 24, 6, tilt=math.radians(8)),
                                                  ball(bm, Vector((h.x * 0.55, -h.y * 0.85, c.z + h.z * 0.4)), (0.09, 0.04, 0.08))), "bandage")
    part(npc, "head_blood", "head", lambda bm: ball(bm, Vector((h.x * 0.6, -h.y * 0.93, c.z + h.z * 0.42)), (0.06, 0.03, 0.05)), "blood_dry")

@piece
def eye_bandage(npc):
    c, h = head_box(npc)
    part(npc, "eye_bandage", "head", lambda bm: torus(bm, Vector((0, 0, c.z - h.z * 0.12)), h.x * 1.0, 0.055, 24, 6, tilt=math.radians(-22)), "bandage")

@piece
def black_eye(npc):
    c, h = head_box(npc)
    part(npc, "bruise", "head", lambda bm: ball(bm, Vector((-h.x * 0.38, -h.y * 1.0, c.z - h.z * 0.05)), (0.11, 0.03, 0.09)), "bruise")

@piece
def sling(npc):
    part(npc, "sling", "chest", lambda bm: box(bm, Vector((0.05, -0.4, 0.95)), (0.14, 0.05, 0.9), rot=(0, math.radians(-40), 0)), "bandage")

@piece
def chest_wrap(npc):
    part(npc, "chest_wrap", "chest", lambda bm: cyl(bm, Vector((0, 0, 0.8)), Vector((0, 0, 0.98)), 0.42, 0.42, 16), "bandage")

@piece
def shackles(npc):
    for b in ("wrist.l", "wrist.r"):
        p = bone_at(npc, b)
        part(npc, "shackle_" + b, b, lambda bm, p=p: ring_x(bm, p, 0.14, 0.035), "iron_rust")
        part(npc, "chain_" + b, b, lambda bm, p=p: chain_down(bm, p - Vector((0, 0, 0.2)), 4), "iron_rust")

@piece
def body_chains(npc):
    part(npc, "body_chains", "chest", lambda bm: (torus(bm, Vector((0, 0, 0.95)), 0.45, 0.04, 20, 5, tilt=math.radians(25)),
                                                   torus(bm, Vector((0, 0, 0.75)), 0.47, 0.04, 20, 5, tilt=math.radians(-20))), "iron_rust")

@piece
def wild_hair(npc, mat="hair_dark"):
    c, h = head_box(npc)
    def build(bm):
        rnd = random.Random(len(npc) * 7 + len(mat))
        for k in range(16):
            a = rnd.uniform(0, 2 * math.pi); e = rnd.uniform(0.2, 1.1)
            d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e) * 0.9 + 0.15, math.sin(e)))
            if d.y < -0.35 and d.z < 0.6: d.y = 0.2       # keep the face clear
            p = c + Vector((d.x * h.x, d.y * h.y, d.z * h.z)) * 0.95
            q = c + Vector((d.x * h.x, d.y * h.y, d.z * h.z)) * rnd.uniform(1.25, 1.45)
            cyl(bm, p, q, 0.09, 0.0, 5)
    part(npc, "wild_hair", "head", build, mat)

@piece
def grey_wild_hair(npc): wild_hair(npc, "hair_grey")

@piece
def scraggly_beard(npc, mat="hair_dark"):
    c, h = head_box(npc)
    part(npc, "beard", "head", lambda bm: (ball(bm, Vector((0, -h.y * 0.82, c.z - h.z * 0.62)), (h.x * 0.55, 0.14, 0.24)),
                                           cyl(bm, Vector((0, -h.y * 0.82, c.z - h.z * 0.8)), Vector((0.05, -h.y * 0.85, c.z - h.z * 1.15)), 0.1, 0.0, 6)), mat)

@piece
def long_grey_beard(npc): scraggly_beard(npc, "hair_grey")

@piece
def scars(npc):
    c, h = head_box(npc)
    part(npc, "scar", "head", lambda bm: (box(bm, Vector((h.x * 0.35, -h.y * 1.0, c.z + h.z * 0.05)), (0.03, 0.02, 0.32), rot=(0, math.radians(25), 0)),
                                          box(bm, Vector((-h.x * 0.45, -h.y * 0.97, c.z - h.z * 0.35)), (0.2, 0.02, 0.025), rot=(0, math.radians(-15), 0))), "blood_dry")

@piece
def war_paint(npc):
    c, h = head_box(npc)
    part(npc, "paint", "head", lambda bm: [box(bm, Vector((x, -h.y * 0.98, c.z - h.z * 0.3)), (0.045, 0.02, 0.2), rot=(0, math.radians(a), 0)) for x, a in ((-h.x * 0.5, 12), (-h.x * 0.35, 12), (h.x * 0.35, -12), (h.x * 0.5, -12))], "paint_black")

@piece
def sack_mask(npc):
    c, h = head_box(npc)
    part(npc, "sack", "head", lambda bm: ball(bm, c + Vector((0, 0, h.z * 0.05)), (h.x * 1.08, h.y * 1.08, h.z * 1.1), sub=2), "rag_sack")
    part(npc, "sack_eyes", "head", lambda bm: [ball(bm, Vector((x, -h.y * 1.1, c.z + h.z * 0.05)), (0.08, 0.03, 0.06)) for x in (-h.x * 0.35, h.x * 0.35)], "paint_black")
    part(npc, "sack_rope", "head", lambda bm: torus(bm, Vector((0, 0, c.z - h.z * 0.7)), h.x * 0.85, 0.035, 20, 5), "blanket_brown")

@piece
def shiv(npc):
    part(npc, "shiv", "handslot.r", lambda bm: (box(bm, Vector((-0.88, -0.35, 1.05)), (0.025, 0.42, 0.06)),
                                                cyl(bm, Vector((-0.88, -0.1, 1.05)), Vector((-0.88, 0.12, 1.05)), 0.035, 0.035, 6)), "steel")
    part(npc, "shiv_wrap", "handslot.r", lambda bm: cyl(bm, Vector((-0.88, -0.08, 1.05)), Vector((-0.88, 0.1, 1.05)), 0.045, 0.045, 6), "rag_grey")

@piece
def bone_club(npc):
    part(npc, "club", "handslot.r", lambda bm: (cyl(bm, Vector((-0.88, 0.15, 1.05)), Vector((-0.88, -0.75, 1.05)), 0.05, 0.07, 8),
                                                ball(bm, Vector((-0.88, -0.82, 1.05)), (0.12, 0.13, 0.12))), "bone_old")

@piece
def blanket(npc):
    part(npc, "blanket", "chest", lambda bm: cloak(bm, 1.3, 0.55, 0.38, 0.9, 0.2), "blanket_brown")

@piece
def crutch(npc):
    part(npc, "crutch", "handslot.l", lambda bm: (cyl(bm, Vector((0.88, 0.0, 1.05)), Vector((0.88, 0.0, 0.0)), 0.04, 0.04, 6),
                                                  box(bm, Vector((0.88, 0.0, 1.12)), (0.06, 0.28, 0.06))), "wood")

@piece
def rag_hood(npc):
    c, h = head_box(npc)
    part(npc, "rag_hood", "head", lambda bm: ball(bm, c + Vector((0, h.y * 0.15, h.z * 0.25)), (h.x * 1.08, h.y * 1.0, h.z * 0.95), sub=2), "rag_grey")

@piece
def rag_doll(npc):
    """a little doll of knotted rags in the left hand (the mad keep strange company)"""
    part(npc, "doll", "handslot.l", lambda bm: (ball(bm, Vector((0.88, -0.12, 1.12)), (0.07, 0.07, 0.08)),
                                                ball(bm, Vector((0.88, -0.12, 0.97)), (0.08, 0.06, 0.11)),
                                                box(bm, Vector((0.88, -0.12, 0.98)), (0.24, 0.04, 0.04))), "rag_sack")

# name: (base, its gear to drop, recolour rules, pieces)
PRISONERS = {
    "pr_worn_1":   ("commoner_m", ("cap", "peak"), rags() + PALE, ("blanket", "scraggly_beard")),
    "pr_worn_2":   ("commoner_f", ("apron", "scarf"), rags((0.36, 0.34, 0.3)) + PALE, ("rag_hood",)),
    "pr_worn_3":   ("mage_m", ("2H_Staff", "Spellbook", "Mage_Hat", "badge"), rags() + PALE, ("long_grey_beard", "grey_wild_hair")),
    "pr_beaten_1": ("warrior_m", ("1H_Sword", "Round_Shield", "Knight_Helmet", "badge"), rags((0.38, 0.36, 0.33)), ("head_bandage", "sling", "black_eye")),
    "pr_beaten_2": ("rogue_f", ("mask", "badge", "cloak", "Knife"), rags(), ("eye_bandage", "chest_wrap")),
    "pr_beaten_3": ("sailor", ("bandana", "bandtail"), rags((0.35, 0.33, 0.3)), ("chest_wrap", "crutch", "black_eye")),
    "pr_mad_1":    ("beggar", ("patch",), rags() + PALE, ("wild_hair", "body_chains")),
    "pr_mad_2":    ("mage_f", ("1H_Wand", "badge", "feather", "hatbrim", "hatcrown"), rags((0.3, 0.3, 0.3)) + PALE, ("grey_wild_hair", "shackles")),
    "pr_mad_3":    ("fisherman", ("obrim", "ocrown", "rod"), rags() + PALE, ("shackles", "rag_hood", "scraggly_beard")),
    "pr_killer_1": ("warrior_b", ("2H_Axe", "badge"), rags((0.3, 0.27, 0.22)), ("scars", "war_paint", "shiv")),
    "pr_killer_2": ("rogue_m", ("badge", "cloak", "Knife"), rags((0.25, 0.25, 0.24)), ("sack_mask", "shiv")),
    "pr_killer_3": ("smith", ("apron", "hhandle", "hhead"), rags((0.34, 0.3, 0.25)), ("bone_club", "scars", "shackles")),
    # the second batch (approved first 12, 2026-10-28)
    "pr_worn_4":   ("priest", ("chain", "medal"), rags((0.38, 0.36, 0.32)) + PALE, ("blanket", "long_grey_beard")),
    "pr_worn_5":   ("noble_m", ("chain", "feather", "hatbrim", "hatcrown", "medal"), rags((0.34, 0.3, 0.27)) + PALE, ("rag_hood", "scraggly_beard", "shackles")),
    "pr_beaten_4": ("lamplighter", ("cap", "flame", "handlamp", "peak", "pole"), rags(), ("eye_bandage", "sling")),
    "pr_beaten_5": ("warrior_f", ("1H_Sword", "badge", "Rectangle_Shield"), rags((0.36, 0.35, 0.33)), ("head_bandage", "chest_wrap", "black_eye")),
    "pr_mad_4":    ("bard", ("feather", "hatbrim", "hatcrown", "lutebody", "luteneck"), rags() + PALE, ("wild_hair", "body_chains", "rag_doll")),
    "pr_mad_5":    ("merchant", ("feather", "hatbrim", "hatcrown", "purse"), rags((0.3, 0.28, 0.25)) + PALE, ("grey_wild_hair", "long_grey_beard", "blanket")),
    "pr_killer_4": ("guard", ("Knight_Helmet", "spear", "spearhead"), rags((0.28, 0.27, 0.25)), ("scars", "war_paint", "bone_club")),
    "pr_killer_5": ("dealer", ("purse",), rags((0.22, 0.21, 0.2)), ("shiv", "body_chains", "shackles")),
}

def prisoner(name):
    base, drops, rules, pieces = PRISONERS[name]
    BASES[name] = base
    load(name); drop(name, *drops); prison_mats(); ink_mats()
    recolor(name, rules)
    for p in pieces: PIECES[p](name)

for _n in PRISONERS: PEOPLE[_n] = (lambda n=_n: prisoner(n))

def prisoner_sheet(names=None, cell=320, cols=6):
    """renders each prisoner three-quarter, then one review sheet (Blender/previews/prisoners_sheet.png)"""
    import numpy as np
    names = names or list(PRISONERS)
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
    out = bpy.data.images.new("PSheet", cols * cell, rows * cell); out.pixels = big.ravel()
    path = os.path.join(PREV, "prisoners_sheet.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path
