# Ashvale's own interior furniture (Chapter I; backlog 1, the interiors audit, 2026-11-09). Until now the town's five
# walk-in buildings borrowed Saltreach's counters, tables, hearth, bench and painting (InteriorSwap.FitShellPieces) and
# Kenney's chairs, barrels, chests, pots, potions, shields, weapons, banners, lanterns and benches (TownInteriorsPass).
# These are Ashvale's own: a warm village look, honey pine and oak, wrought iron, fieldstone, the town's red, green and
# guild-blue cloth. Every building has its own counter.
# Uses the mesh builder of vellmark_interiors.py (P, V, R, export_fbx; Unity coordinates, mapped to Blender on the way).
# Pieces: origin on the floor at their middle, front toward Unity +z. The swap (Editor/AshvaleOwnInteriors.cs) fits
# each one into the box or the Kenney model it replaces, so the proportions follow those.
# Run in Blender (headless is fine):
#   g = {}; exec(open(".../vellmark_interiors.py").read(), g); exec(open(".../av_interiors_own.py").read(), g)
#   g["build_pieces"](); g["export_pieces"](); g["render_sheets"]()
import bpy, math, os, random
from mathutils import Vector

OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Ashvale\Interiors\Own"
PREVIEWS = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"
COLL = "AVO_Pieces"

# ------------------------------------------------------------------ Ashvale's palette (its own material names)

def avmat(name, srgb, rough=0.85, metal=0.0, glow=0.0):
    name = "AVO_" + name
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    lin = tuple(c ** 2.2 for c in srgb)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin + (1,)
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if glow > 0:
        b.inputs["Emission Color"].default_value = lin + (1,); b.inputs["Emission Strength"].default_value = glow
    m.diffuse_color = lin + (1,)
    return m

def avmats():
    c = {
        "pine": ((0.72, 0.53, 0.32),), "pineDark": ((0.55, 0.38, 0.22),), "oak": ((0.45, 0.3, 0.17),), "oakDark": ((0.3, 0.19, 0.1),),
        "walnut": ((0.22, 0.13, 0.08),), "ash": ((0.66, 0.58, 0.44),), "plum": ((0.3, 0.16, 0.3),), "plumDark": ((0.2, 0.1, 0.2),),
        "paintGreen": ((0.24, 0.42, 0.26),), "paintGreenDark": ((0.16, 0.3, 0.18),), "navy": ((0.14, 0.2, 0.38),), "navyDark": ((0.09, 0.13, 0.26),),
        "iron": ((0.16, 0.16, 0.17), 0.55, 0.6), "ironDark": ((0.09, 0.09, 0.1), 0.6, 0.6), "brass": ((0.76, 0.58, 0.26), 0.4, 0.7),
        "gold": ((0.85, 0.66, 0.26), 0.35, 0.8), "steel": ((0.66, 0.68, 0.7), 0.3, 0.85), "copper": ((0.68, 0.38, 0.2), 0.4, 0.7),
        "field": ((0.55, 0.52, 0.47),), "fieldLight": ((0.68, 0.65, 0.58),), "fieldDark": ((0.36, 0.34, 0.31),), "soot": ((0.1, 0.09, 0.085),),
        "clay": ((0.68, 0.38, 0.24),), "clayDark": ((0.48, 0.25, 0.16),), "cork": ((0.62, 0.46, 0.3),), "corkBoard": ((0.58, 0.42, 0.26),),
        "red": ((0.62, 0.15, 0.12),), "green": ((0.22, 0.42, 0.22),), "blue": ((0.18, 0.3, 0.6),), "cream": ((0.9, 0.84, 0.7),),
        "leather": ((0.42, 0.24, 0.12),), "leatherDark": ((0.26, 0.15, 0.08),), "rope": ((0.62, 0.52, 0.34),), "linen": ((0.85, 0.8, 0.7),),
        "glass": ((0.62, 0.78, 0.74), 0.15), "potion": ((0.82, 0.18, 0.22), 0.2, 0.0, 0.8), "wax": ((0.94, 0.9, 0.78),),
        "flame": ((1.0, 0.66, 0.26), 0.5, 0.0, 3.0), "ember": ((1.0, 0.36, 0.1), 0.5, 0.0, 2.5), "lantern": ((1.0, 0.8, 0.45), 0.3, 0.0, 2.5),
        "ink": ((0.1, 0.09, 0.08),), "paper": ((0.9, 0.85, 0.7),),
    }
    X = {}
    for k, v in c.items():
        col = v[0]; rough = v[1] if len(v) > 1 else 0.85; metal = v[2] if len(v) > 2 else 0.0; glow = v[3] if len(v) > 3 else 0.0
        X[k] = avmat(k[0].upper() + k[1:], col, rough, metal, glow)
    return X

# ------------------------------------------------------------------ small helpers

def legs4(p, m, w, d, h, r=0.04, inset=0.06, n=6):
    for sx in (-1, 1):
        for sz in (-1, 1): p.rod(m, V(sx * (w / 2 - inset), 0, sz * (d / 2 - inset)), V(sx * (w / 2 - inset), h, sz * (d / 2 - inset)), r, n)

def planks(p, m, c, w, d, t, n, alt=None, along_x=True):
    for i in range(n):
        mm = alt if (alt is not None and i % 2) else m
        if along_x: p.box(mm, c + V(0, 0, -d / 2 + (i + 0.5) * d / n), (w, t, d / n - 0.012), bev=0.008)
        else: p.box(mm, c + V(-w / 2 + (i + 0.5) * w / n, 0, 0), (w / n - 0.012, t, d), bev=0.008)

def nail_heads(p, m, pts, r=0.014):
    for q in pts: p.ball(m, q, r, sub=0)

def counter_body(p, X, w, h, d, body, top, trim, front_panels=3, top_over=0.06):
    """a counter: a solid body, a planked top that overhangs the front, a plinth; its front (+z) panelled"""
    p.box(body, V(0, h / 2 - 0.03, 0), (w, h - 0.06, d - 0.04))
    p.box(trim, V(0, 0.05, 0.01), (w + 0.04, 0.1, d - 0.02), bev=0.01)
    planks(p, top, V(0, h - 0.03, top_over / 2), w + 0.1, d + top_over, 0.06, 3)
    pw = (w - 0.16) / front_panels
    for i in range(front_panels):
        x = -w / 2 + 0.08 + (i + 0.5) * pw
        p.box(trim, V(x, h * 0.5, d / 2 - 0.01), (pw - 0.1, h * 0.58, 0.03), bev=0.01)
    for sx in (-1, 1): p.box(trim, V(sx * (w / 2 - 0.03), h / 2 - 0.03, d / 2 - 0.005), (0.07, h - 0.06, 0.05))

# ------------------------------------------------------------------ the buildings' counters (each its own)

def inn_bar(p, X):
    """the Inn's bar: honey pine, a brass foot-rail, two taps and a drip tray, mugs hung on pegs at the back"""
    w, h, d = 4.0, 1.1, 0.8
    counter_body(p, X, w, h, d, X["pineDark"], X["pine"], X["oak"], 4)
    p.rod(X["brass"], V(-w / 2 + 0.15, 0.18, d / 2 + 0.12), V(w / 2 - 0.15, 0.18, d / 2 + 0.12), 0.025, 8)
    for x in (-1.5, 0.0, 1.5): p.rod(X["brass"], V(x, 0.12, d / 2 + 0.01), V(x, 0.18, d / 2 + 0.12), 0.015, 5)
    for x in (-0.6, -0.3):
        p.cyl(X["brass"], V(x, h + 0.03, -0.15), 0.03, 0.26, n=8)
        p.rod(X["brass"], V(x, h + 0.25, -0.15), V(x, h + 0.25, 0.0), 0.015, 5)
        p.box(X["oakDark"], V(x, h + 0.36, -0.15), (0.03, 0.14, 0.03))
    p.box(X["iron"], V(-0.45, h + 0.035, -0.02), (0.5, 0.012, 0.16))
    for x in (0.6, 0.85, 1.1):
        p.rod(X["oak"], V(x, h - 0.15, -d / 2), V(x, h - 0.15, -d / 2 - 0.08), 0.012, 4)
        p.cyl(X["pine"], V(x, h - 0.3, -d / 2 - 0.1), 0.045, 0.12, n=8)

def guild_desk(p, X):
    """the Adventurers' Guild's registration desk: guild-navy front, gold trim, the crest, a green leather writing top"""
    w, h, d = 5.0, 1.1, 0.9
    counter_body(p, X, w, h, d, X["navyDark"], X["oakDark"], X["navy"], 5)
    p.box(X["gold"], V(0, h - 0.1, d / 2 + 0.005), (w - 0.1, 0.03, 0.02))
    p.box(X["gold"], V(0, 0.12, d / 2 + 0.03), (w + 0.02, 0.03, 0.02))
    p.box(X["green"], V(0.6, h + 0.005, 0.02), (1.8, 0.012, 0.55))
    # the crest: a gold-rimmed shield with crossed swords, on the middle panel
    c = V(0, h * 0.52, d / 2 + 0.04)
    p.prism(X["gold"], [(-0.22, 0.2), (0.22, 0.2), (0.22, -0.02), (0.0, -0.26), (-0.22, -0.02)], 0.03, Matrix_T(c))
    p.prism(X["blue"], [(-0.18, 0.17), (0.18, 0.17), (0.18, -0.01), (0.0, -0.21), (-0.18, -0.01)], 0.03, Matrix_T(c + V(0, 0, 0.012)))
    for s in (-1, 1): p.box(X["steel"], c + V(0, 0, 0.03), (0.035, 0.42, 0.012), rot=R(0, 0, s * 35))
    p.box(X["gold"], V(-1.6, h + 0.02, 0.1), (0.3, 0.03, 0.22))       # a brass bell plate
    p.ball(X["brass"], V(-1.6, h + 0.07, 0.1), (0.06, 0.05, 0.06), sub=1)

def smith_counter(p, X):
    """the Blacksmith's counter: a thick oak slab on soot-dark trestles, iron straps, horseshoes nailed for luck"""
    w, h, d = 3.2, 1.0, 0.8
    for sx in (-1, 1):
        p.box(X["walnut"], V(sx * (w / 2 - 0.25), h / 2 - 0.06, 0), (0.18, h - 0.12, d - 0.1))
        p.box(X["ironDark"], V(sx * (w / 2 - 0.25), 0.04, 0), (0.26, 0.08, d - 0.02), bev=0.01)
    p.box(X["oakDark"], V(0, h * 0.45, 0.0), (w - 0.6, h * 0.62, d - 0.14))
    for i in range(5): p.box(X["walnut"], V(-w / 2 + 0.45 + i * (w - 0.9) / 4, h * 0.45, d / 2 - 0.06), (0.04, h * 0.62, 0.02))
    p.box(X["oak"], V(0, h - 0.06, 0.03), (w + 0.12, 0.12, d + 0.06), bev=0.02)
    for x in (-1.1, 0.0, 1.1):
        p.box(X["iron"], V(x, h - 0.06, 0.03), (0.07, 0.13, d + 0.08))
        nail_heads(p, X["ironDark"], [V(x, h - 0.005, -0.25), V(x, h - 0.005, 0.25)], 0.016)
    for x in (-0.55, 0.55):
        q = V(x, h * 0.5, d / 2 - 0.035)
        p.torus(X["iron"], q, 0.1, 0.018, n=10, k=4, rot=R(0, 90, 0))
        p.box(X["oakDark"], q + V(0, -0.1, -0.01), (0.24, 0.07, 0.03))   # the gap at its heel, filled by the board

def alch_counter(p, X):
    """the Alchemist's counter: plum-stained wood, gold moons and stars inlaid in the front, a glass jar on top"""
    w, h, d = 3.2, 1.0, 0.8
    counter_body(p, X, w, h, d, X["plumDark"], X["walnut"], X["plum"], 3)
    for i, x in enumerate((-1.0, 0.0, 1.0)):
        q = V(x, h * 0.5, d / 2 + 0.025)
        if i == 1:
            p.cyl(X["gold"], q, 0.13, 0.02, n=14, rot=R(0, 90, 0)); p.cyl(X["plum"], q + V(0.05, 0.03, 0.002), 0.11, 0.02, n=14, rot=R(0, 90, 0))
        else:
            for k in range(5):
                a = math.radians(90 + k * 72)
                p.box(X["gold"], q + V(math.cos(a) * 0.06, math.sin(a) * 0.06, 0), (0.025, 0.12, 0.012), rot=R(0, 0, k * 72))
    p.box(X["gold"], V(0, h - 0.07, d / 2 + 0.03), (w - 0.06, 0.025, 0.012))
    p.cyl(X["glass"], V(1.1, h, 0.05), 0.1, 0.24, n=10)
    p.cyl(X["cork"], V(1.1, h + 0.24, 0.05), 0.07, 0.05, n=8)
    for k in range(4): p.ball(X["green"], V(1.08 + (k % 2) * 0.04, h + 0.06 + k * 0.04, 0.05), 0.04, sub=0)

def trader_counter(p, X):
    """the General Trader's counter: painted green, a row of drawers with brass knobs, a ledger slot, a measuring rule"""
    w, h, d = 3.2, 1.0, 0.8
    p.box(X["paintGreenDark"], V(0, h / 2 - 0.03, 0), (w, h - 0.06, d - 0.04))
    p.box(X["oakDark"], V(0, 0.05, 0.01), (w + 0.04, 0.1, d - 0.02), bev=0.01)
    planks(p, X["pine"], V(0, h - 0.03, 0.03), w + 0.1, d + 0.06, 0.06, 3)
    n = 6; dw = (w - 0.12) / n
    for row in range(2):
        for i in range(n):
            x = -w / 2 + 0.06 + (i + 0.5) * dw; y = h * (0.72 - row * 0.32)
            p.box(X["paintGreen"], V(x, y, d / 2 - 0.01), (dw - 0.04, h * 0.26, 0.03), bev=0.008)
            p.ball(X["brass"], V(x, y, d / 2 + 0.015), 0.022, sub=0)
    p.box(X["ash"], V(0, h + 0.005, d / 2 - 0.02), (1.0, 0.01, 0.05))
    for k in range(10): p.box(X["ink"], V(-0.45 + k * 0.1, h + 0.012, d / 2 - 0.02), (0.006, 0.004, 0.03))

# ------------------------------------------------------------------ the Inn and the Guild

def inn_table(p, X):
    """a square tavern table on crossed (X) legs, thick pine top with breadboard ends"""
    s, h = 1.6, 0.8
    planks(p, X["pine"], V(0, h - 0.04, 0), s - 0.12, s, 0.07, 4, alt=X["pineDark"])
    for sx in (-1, 1): p.box(X["oak"], V(sx * (s / 2 - 0.04), h - 0.04, 0), (0.08, 0.08, s), bev=0.01)
    for sz in (-1, 1):
        for sgn in (-1, 1):
            p.rod(X["oak"], V(-0.55 * sgn, 0.0, sz * 0.55), V(0.55 * sgn, h - 0.08, sz * 0.55), 0.045, 6)
        p.box(X["oakDark"], V(0, 0.36, sz * 0.55), (0.14, 0.14, 0.09))
    p.box(X["oakDark"], V(0, 0.36, 0), (0.08, 0.08, 1.1))

def inn_hearth(p, X):
    """the Inn's hearth: rounded fieldstones, a dark firebox, an oak mantel beam with a row of plates, a swinging crane"""
    w, h, d = 3.0, 2.2, 1.0
    rng = random.Random(4)
    p.box(X["fieldDark"], V(0, h / 2, -0.05), (w, h, d - 0.1))
    for row in range(9):
        y = 0.12 + row * 0.24
        x = -w / 2
        first = True
        while x < w / 2 - 0.06:
            sw = rng.uniform(0.28, 0.42)
            if first and row % 2: sw = 0.17
            first = False
            sw = min(sw, w / 2 - x)
            if not (abs(x + sw / 2) < 0.75 and y < 1.15):
                p.box(X[rng.choice(["field", "fieldLight", "field"])], V(x + sw / 2, y, d / 2 - 0.08), (sw - 0.03, 0.21, 0.08), bev=0.03)
            x += sw
    p.box(X["soot"], V(0, 0.58, d / 2 - 0.25), (1.4, 1.1, 0.5))                       # the firebox
    p.box(X["fieldLight"], V(0, 0.05, d / 2 + 0.1), (1.9, 0.1, 0.5), bev=0.02)        # the hearthstone
    p.box(X["oak"], V(0, 1.25, d / 2 - 0.02), (2.2, 0.18, 0.24), bev=0.02)            # the mantel beam
    for k in range(4):
        p.cyl(X["clay"] if k % 2 else X["cream"], V(-0.75 + k * 0.5, 1.34, d / 2 - 0.08), 0.12, 0.02, n=10, rot=R(0, 70, 0))
    p.rod(X["iron"], V(0.6, 0.15, d / 2 - 0.15), V(0.6, 1.0, d / 2 - 0.15), 0.02, 5)  # the crane
    p.rod(X["iron"], V(0.6, 0.95, d / 2 - 0.15), V(0.05, 0.95, d / 2 - 0.15), 0.015, 5)

def guild_bench(p, X):
    """the Guild's waiting bench: oak with a slatted back, iron studs, a blue cushion along the seat (long side z)"""
    L, h, d = 3.0, 0.5, 0.6
    planks(p, X["oak"], V(0, 0.45, 0), d, L, 0.05, 3, along_x=False)
    p.box(X["blue"], V(0.02, 0.5, 0), (d - 0.12, 0.05, L - 0.2), bev=0.02)
    for z in (-L / 2 + 0.12, 0.0, L / 2 - 0.12):
        p.box(X["oakDark"], V(0, 0.21, z), (d - 0.06, 0.42, 0.08))
        nail_heads(p, X["iron"], [V(d / 2 - 0.03, 0.3, z), V(-d / 2 + 0.03, 0.3, z)], 0.015)
    for y in (0.62, 0.8, 0.98): p.box(X["oak"], V(-d / 2 + 0.03, y, 0), (0.05, 0.1, L - 0.1), bev=0.01)
    for z in (-L / 2 + 0.06, L / 2 - 0.06): p.box(X["oakDark"], V(-d / 2 + 0.03, 0.75, z), (0.07, 0.6, 0.07))

def notice_board(p, X):
    """the Guild's notice board: a cork field in an oak frame with a little shingled hood (notices are pinned separately)"""
    w, h, t = 3.0, 1.8, 0.1
    p.box(X["corkBoard"], V(0, h / 2, 0), (w - 0.16, h - 0.16, t * 0.6))
    for sx in (-1, 1): p.box(X["oakDark"], V(sx * (w / 2 - 0.04), h / 2, 0.01), (0.08, h, t), bev=0.01)
    for sy in (0, 1): p.box(X["oakDark"], V(0, 0.04 + sy * (h - 0.08), 0.01), (w, 0.08, t), bev=0.01)
    p.box(X["oak"], V(0, h + 0.04, 0.0), (w + 0.2, 0.05, t + 0.16), rot=R(0, 12, 0))   # the hood
    for (x, y) in ((-1, -1), (-1, 1), (1, -1), (1, 1)): p.ball(X["iron"], V(x * (w / 2 - 0.04), 0.04 + (y + 1) / 2 * (h - 0.08), t / 2 + 0.01), 0.02, sub=0)
    p.box(X["navy"], V(0, h - 0.18, t / 2 + 0.005), (0.9, 0.16, 0.01))                # the title strip
    p.box(X["gold"], V(0, h - 0.18, t / 2 + 0.01), (0.7, 0.03, 0.005))

# ------------------------------------------------------------------ in place of Kenney's (their proportions)

def barrel(p, X):
    """squat (0.52 x 0.48): a bellied pine body, dark stave seams, three iron hoops, a bung"""
    r, h = 0.26, 0.48
    p.cyl(X["pine"], V(0, 0, 0), r * 0.86, h / 2, n=16, r2=r)
    p.cyl(X["pine"], V(0, h / 2, 0), r, h / 2, n=16, r2=r * 0.86)
    p.cyl(X["pineDark"], V(0, h - 0.004, 0), r * 0.8, 0.008, n=16)
    for k in range(12):
        a = 2 * math.pi * k / 12
        for (y0, y1, rr0, rr1) in ((0.0, h / 2, r * 0.87, r * 1.005), (h / 2, h, r * 1.005, r * 0.87)):
            p.rod(X["oakDark"], V(math.cos(a) * rr0, y0 + 0.01, math.sin(a) * rr0), V(math.cos(a) * rr1, y1 - 0.01, math.sin(a) * rr1), 0.004, 3)
    for y, rr in ((0.06, r * 0.9), (h / 2, r * 1.0), (h - 0.06, r * 0.9)): p.torus(X["iron"], V(0, y, 0), rr + 0.006, 0.012, n=16, k=4)
    p.cyl(X["oakDark"], V(0.08, h - 0.01, 0.0), 0.035, 0.02, n=6)

def chair(p, X):
    """a ladder-back village chair: rush seat, three rungs at the back (back toward -z)"""
    w, d = 0.35, 0.38
    for sx in (-1, 1):
        p.rod(X["oak"], V(sx * 0.15, 0, 0.16), V(sx * 0.15, 0.24, 0.16), 0.016, 6)
        p.rod(X["oak"], V(sx * 0.15, 0, -0.16), V(sx * 0.15, 0.48, -0.17), 0.018, 6)
    p.box(X["rope"], V(0, 0.245, 0.0), (w, 0.03, d - 0.03), bev=0.006)
    for y in (0.33, 0.39, 0.45): p.box(X["oak"], V(0, y, -0.17), (0.29, 0.035, 0.018), bev=0.004)
    p.rod(X["oakDark"], V(-0.15, 0.08, 0.16), V(0.15, 0.08, 0.16), 0.01, 4)

def chest(p, X):
    """an iron-bound chest with a domed lid and a hasp (front +z)"""
    w, h = 0.5, 0.45
    p.box(X["oak"], V(0, 0.15, 0), (w, 0.3, w * 0.9), bev=0.01)
    p.box(X["oak"], V(0, 0.33, 0), (w, 0.06, w * 0.9), bev=0.01)
    p.cyl(X["oakDark"], V(-w / 2, 0.36, 0), w * 0.42, w, n=10, rot=R(0, 0, -90))
    for x in (-0.18, 0.18):
        p.box(X["iron"], V(x, 0.18, 0), (0.035, 0.32, w * 0.92))
    p.box(X["brass"], V(0, 0.3, w * 0.45 + 0.01), (0.07, 0.09, 0.02))

def pot(p, X):
    """a fat clay storage pot with two lug handles (wider across x, like the one it replaces)"""
    p.cyl(X["clay"], V(0, 0, 0), 0.14, 0.08, n=12, r2=0.2)
    p.cyl(X["clay"], V(0, 0.08, 0), 0.2, 0.22, n=12, r2=0.17)
    p.cyl(X["clayDark"], V(0, 0.3, 0), 0.17, 0.08, n=12, r2=0.12)
    p.torus(X["clayDark"], V(0, 0.38, 0), 0.12, 0.02, n=12, k=4)
    for sx in (-1, 1): p.torus(X["clayDark"], V(sx * 0.23, 0.24, 0), 0.05, 0.016, n=8, k=4, rot=R(0, 90, 0))
    p.box(X["cream"], V(0, 0.18, 0.2), (0.16, 0.04, 0.01))

def potion(p, X):
    """a round flask, red brew, a long neck and a cork, a string tag"""
    p.ball(X["potion"], V(0, 0.14, 0), (0.15, 0.14, 0.15), sub=2)
    p.ball(X["glass"], V(0, 0.15, 0), (0.16, 0.15, 0.16), sub=2)
    p.cyl(X["glass"], V(0, 0.27, 0), 0.05, 0.09, n=8)
    p.cyl(X["cork"], V(0, 0.35, 0), 0.055, 0.05, n=8)
    p.box(X["paper"], V(0.09, 0.27, 0.06), (0.05, 0.06, 0.005), rot=R(30))

def shield_round(p, X):
    """a round plank shield (faces +z): painted halves, an iron rim and boss"""
    r = 0.19
    p.cyl(X["pine"], V(0, 0, -0.02), r, 0.04, n=18, rot=R(0, 90, 0))
    for x in (-r / 2, 0.0, r / 2):
        hh = 2 * math.sqrt(max(r * r - x * x, 0.0)) * 0.96
        p.box(X["pineDark"], V(x, 0, -0.021), (0.008, hh, 0.006))
    p.cyl(X["green"], V(0, 0, 0.021), r * 0.86, 0.006, n=16, rot=R(0, 90, 0))
    p.box(X["cream"], V(0, 0, 0.025), (2 * r * 0.84, 0.05, 0.006))
    p.torus(X["iron"], V(0, 0, 0), r, 0.016, n=18, k=4, rot=R(0, 90, 0))
    p.ball(X["iron"], V(0, 0, 0.04), (0.06, 0.06, 0.045), sub=1)

def shield_rect(p, X):
    """a tall rectangular town-guard shield (faces +z): oak, red field with a cream stripe, iron edging"""
    w, h = 0.28, 0.3
    p.box(X["oak"], V(0, h / 2, 0), (w, h, 0.04), bev=0.008)
    p.box(X["red"], V(0, h / 2, 0.021), (w - 0.04, h - 0.04, 0.006))
    p.box(X["cream"], V(0, h / 2, 0.025), (0.05, h - 0.04, 0.006))
    for sx in (-1, 1): p.box(X["iron"], V(sx * w / 2, h / 2, 0), (0.016, h, 0.05))
    for sy in (0, 1): p.box(X["iron"], V(0, sy * h, 0), (w, 0.016, 0.05))
    p.ball(X["iron"], V(0, h / 2, 0.045), (0.04, 0.04, 0.03), sub=1)

def sword(p, X):
    """an arming sword, point up (blade along y, guard along x)"""
    p.box(X["steel"], V(0, 0.25, 0), (0.045, 0.36, 0.01))
    p.prism(X["steel"], [(-0.0225, 0.0), (0.0225, 0.0), (0.0, 0.05)], 0.01, Matrix_T(V(0, 0.43, 0)))
    p.box(X["iron"], V(0, 0.065, 0), (0.23, 0.025, 0.03), bev=0.006)
    p.box(X["leather"], V(0, 0.0, 0), (0.03, 0.11, 0.03))
    p.ball(X["brass"], V(0, -0.065, 0), 0.025, sub=1)

def spear(p, X):
    """an ash-shafted spear with a leaf blade and a lashing (point up)"""
    p.rod(X["ash"], V(0, 0, 0), V(0, 0.46, 0), 0.012, 6)
    p.prism(X["steel"], [(0.0, 0.0), (0.035, 0.06), (0.0, 0.14), (-0.035, 0.06)], 0.012, Matrix_T(V(0, 0.46, 0)))
    p.cyl(X["rope"], V(0, 0.42, 0), 0.016, 0.05, n=6)
    for x in (-0.06, 0.06): p.box(X["red"], V(x * 0.5, 0.43, 0.03), (0.06, 0.04, 0.005), rot=R(0, 0, 30 if x > 0 else -30))

def table(p, X):
    """a low work table (0.88 x 0.31 x 0.65 like the one it replaces): planked top, square legs, a shelf"""
    w, h, d = 0.88, 0.31, 0.65
    planks(p, X["pine"], V(0, h - 0.02, 0), w, d, 0.04, 3, alt=X["pineDark"])
    legs4(p, X["oak"], w, d, h - 0.04, 0.022, 0.05, 4)
    p.box(X["oakDark"], V(0, 0.08, 0), (w - 0.1, 0.02, d - 0.1))

def banner_guild(p, X):
    """the Guild's banner on a crossbar (cloth thin along z, hung 0.48 out from its bracket like the one it replaces)"""
    z = -0.48
    p.rod(X["oakDark"], V(-0.3, 0.87, z), V(0.3, 0.87, z), 0.015, 6)
    for sx in (-1, 1): p.ball(X["brass"], V(sx * 0.31, 0.87, z), 0.022, sub=0)
    p.prism(X["navy"], [(-0.25, 0.85), (0.25, 0.85), (0.25, 0.32), (0.0, 0.22), (-0.25, 0.32)], 0.02, Matrix_T(V(0, 0, z)))
    p.prism(X["gold"], [(-0.25, 0.36), (0.25, 0.36), (0.25, 0.32), (0.0, 0.22), (-0.25, 0.32)], 0.025, Matrix_T(V(0, 0, z)))
    for sgn in (-1, 1): p.box(X["gold"], V(0, 0.6, z + 0.012), (0.03, 0.3, 0.006), rot=R(0, 0, sgn * 38))   # crossed swords
    for sgn in (-1, 1): p.box(X["gold"], V(sgn * 0.075, 0.69, z + 0.014), (0.1, 0.02, 0.006), rot=R(0, 0, -sgn * 52))
    p.rod(X["iron"], V(0, 0.87, z), V(0, 0.87, 0.0), 0.01, 4)

def _wall_banner(p, X, cloth, emblem):
    """a cloth hung from a wall bracket (thin along x, hanging 0.4 off the wall like the one it replaces)"""
    x = -0.4
    p.rod(X["iron"], V(0, 0.98, 0), V(x, 0.98, 0), 0.01, 4)
    p.rod(X["oakDark"], V(x, 0.98, -0.25), V(x, 0.98, 0.25), 0.014, 6)
    p.prism(cloth, [(-0.24, 0.96), (0.24, 0.96), (0.24, 0.26), (0.0, 0.16), (-0.24, 0.26)], 0.02, Matrix_T(V(x, 0, 0)) @ R(90))
    p.ball(emblem, V(x + 0.015, 0.62, 0), (0.008, 0.09, 0.09), sub=1)

def banner_red(p, X): _wall_banner(p, X, X["red"], X["cream"])
def banner_green(p, X): _wall_banner(p, X, X["green"], X["gold"])

def lantern(p, X):
    """a hanging lantern on its rod (tall: the rod is most of it), a candle glowing behind horn panes"""
    p.rod(X["iron"], V(0, 0.36, 0), V(0, 1.5, 0), 0.012, 5)
    p.torus(X["iron"], V(0, 1.52, 0), 0.03, 0.008, n=8, k=4, rot=R(0, 90, 0))
    p.cyl(X["iron"], V(0, 0.0, 0), 0.09, 0.04, n=8)
    p.cyl(X["lantern"], V(0, 0.04, 0), 0.075, 0.22, n=8)
    for k in range(4):
        a = math.radians(45 + k * 90)
        p.rod(X["iron"], V(math.cos(a) * 0.09, 0.04, math.sin(a) * 0.09), V(math.cos(a) * 0.09, 0.26, math.sin(a) * 0.09), 0.008, 4)
    p.cyl(X["iron"], V(0, 0.26, 0), 0.1, 0.06, n=8, r2=0.03)

def stall_bench(p, X):
    """a plain plank bench, long along z (0.26 x 0.23 x 0.94 like the one it replaces)"""
    planks(p, X["pine"], V(0, 0.21, 0), 0.26, 0.94, 0.035, 2, along_x=False)
    for z in (-0.38, 0.38):
        p.box(X["oak"], V(0, 0.1, z), (0.22, 0.2, 0.05))
    p.box(X["oakDark"], V(0, 0.07, 0), (0.04, 0.03, 0.72))

def Matrix_T(c):
    from mathutils import Matrix
    return Matrix.Translation(Vector(c))

# ------------------------------------------------------------------ the list

PIECES = [
    ("AV_OwnInnBar", inn_bar), ("AV_OwnGuildDesk", guild_desk), ("AV_OwnSmithCounter", smith_counter),
    ("AV_OwnAlchCounter", alch_counter), ("AV_OwnTraderCounter", trader_counter),
    ("AV_OwnInnTable", inn_table), ("AV_OwnInnHearth", inn_hearth), ("AV_OwnGuildBench", guild_bench), ("AV_OwnNoticeBoard", notice_board),
    ("AV_OwnBarrel", barrel), ("AV_OwnChair", chair), ("AV_OwnChest", chest), ("AV_OwnPot", pot), ("AV_OwnPotion", potion),
    ("AV_OwnShieldRound", shield_round), ("AV_OwnShieldRect", shield_rect), ("AV_OwnSword", sword), ("AV_OwnSpear", spear),
    ("AV_OwnTable", table), ("AV_OwnBannerGuild", banner_guild), ("AV_OwnBannerRed", banner_red), ("AV_OwnBannerGreen", banner_green),
    ("AV_OwnLantern", lantern), ("AV_OwnStallBench", stall_bench),
]

def build_pieces(names=None):
    X = avmats(); coll = collection(COLL)
    out, errors = {}, {}
    for i, (name, fn) in enumerate(PIECES):
        if names and name not in names: continue
        try:
            p = P(name); fn(p, X); ob = p.build(coll)
            ob.location = ((i % 8) * -4.0, (i // 8) * 4.0, 0)
            out[name] = len(ob.data.polygons)
        except Exception:
            import traceback; errors[name] = traceback.format_exc()[-700:]
    return {"built": out, "errors": errors}

def export_pieces(names=None):
    for ob in list(bpy.data.collections[COLL].objects):
        if names and ob.name not in names: continue
        loc = ob.location.copy(); ob.location = (0, 0, 0)
        export_fbx([ob], os.path.join(OUT, ob.name + ".fbx"))
        ob.location = loc

def render_row(names, path, gap=0.5, res=(1600, 900)):
    """a row of pieces from the front-left and above (fronts face Blender -Y)"""
    sc, cam = _setup_render(res)
    coll = bpy.data.collections[COLL]
    for c in bpy.context.scene.collection.children: c.hide_render = c.name != COLL
    saved = {o.name: (o.location.copy(), o.hide_render) for o in coll.objects}
    for o in coll.objects: o.hide_render = o.name not in names
    obs = [coll.objects[n] for n in names]
    widths = [max(o.dimensions.x, 0.35) for o in obs]
    total = sum(widths) + gap * (len(obs) - 1); x = -total / 2
    hmax = max(o.dimensions.z for o in obs)
    for o, wd in zip(obs, widths): o.location = (x + wd / 2, 0, 0); x += wd + gap
    span = max(total, hmax * 1.8)
    _look(cam, (0, 0, hmax * 0.4), (-span * 0.08, -span * 1.05 - 0.6, span * 0.38 + hmax * 0.5), 35)
    fill = bpy.data.objects.get("VI_Fill")
    if fill is None:
        fill = bpy.data.objects.new("VI_Fill", bpy.data.lights.new("VI_Fill", 'SUN')); sc.collection.objects.link(fill)
    fill.data.energy = 1.2; fill.rotation_euler = (math.radians(60), 0, math.radians(-150))
    bg = sc.world.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.32, 0.3, 0.28, 1)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in coll.objects: o.location, o.hide_render = saved[o.name]
    for c in bpy.context.scene.collection.children: c.hide_render = False
    return path

def render_sheets():
    a = ["AV_OwnInnBar", "AV_OwnGuildDesk", "AV_OwnSmithCounter", "AV_OwnAlchCounter", "AV_OwnTraderCounter"]
    b = ["AV_OwnInnTable", "AV_OwnInnHearth", "AV_OwnGuildBench", "AV_OwnNoticeBoard"]
    c = ["AV_OwnBarrel", "AV_OwnChair", "AV_OwnChest", "AV_OwnPot", "AV_OwnPotion", "AV_OwnTable", "AV_OwnStallBench", "AV_OwnLantern"]
    d = ["AV_OwnShieldRound", "AV_OwnShieldRect", "AV_OwnSword", "AV_OwnSpear", "AV_OwnBannerGuild", "AV_OwnBannerRed", "AV_OwnBannerGreen"]
    out = []
    for nm, lst in (("av_own_counters", a), ("av_own_room", b), ("av_own_small", c), ("av_own_arms", d)):
        out.append(render_row(lst, os.path.join(PREVIEWS, nm + ".png")))
    return out
