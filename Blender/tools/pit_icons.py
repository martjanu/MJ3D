# Chapter VI's icons (2026-11-06, the user: "make new ones, keep one style, no icon repeated"): the Pit's five spells and
# the prisoner's eight-piece set. Drawn here from shapes (signed distances), no downloaded glyphs, in the two styles the
# game's other icons have (measured from them):
#   spells  Art/Resources/SkillIcons/<skill id>.png: a dark rounded badge, a thin gold frame, the element's colour glowing
#           from the middle, the glyph light in that colour with a dark edge
#   items   Art/Resources/Icons/<item id>.png: a white glyph shaded top to bottom, a dark brown outline and a drop shadow on
#           transparency (the inventory tints it with the item's colour)
#   things  the Pit's dishes, jug, potions, scrolls and weapons in the hands and pockets (2026-11-06), the item style
# Run headless: blender -b --python Blender/tools/pit_icons.py   (writes them all; previews/pit_icons.png is a contact sheet)
import bpy, math, os
import numpy as np

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
RES = ROOT + r"\MJ3D\Assets\_Game\Art\Resources"
PREV = ROOT + r"\Blender\previews"
N = 128            # the icon's size
SS = 4             # drawn 4x larger, then averaged down (smooth edges)
S = N * SS
_y, _x = np.mgrid[0:S, 0:S]
X = (_x + 0.5) / S; Y = (_y + 0.5) / S   # 0..1, y down

# ---------------------------------------------------------------- shapes: signed distance in icon units (<0 inside)

def circle(cx, cy, r): return np.hypot(X - cx, Y - cy) - r

def ellipse(cx, cy, rx, ry, rot=0.0):
    c, s = math.cos(rot), math.sin(rot)
    px, py = (X - cx) * c + (Y - cy) * s, -(X - cx) * s + (Y - cy) * c
    return (np.hypot(px / rx, py / ry) - 1.0) * min(rx, ry)

def capsule(ax, ay, bx, by, r):
    pax, pay, bax, bay = X - ax, Y - ay, bx - ax, by - ay
    h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h) - r

def box(x0, y0, x1, y1, r=0.0):
    cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2 - r, (y1 - y0) / 2 - r
    qx, qy = np.abs(X - cx) - hx, np.abs(Y - cy) - hy
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r

def poly(pts):
    d = np.full(X.shape, 1e9); inside = np.zeros(X.shape, bool)
    n = len(pts)
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % n]
        pax, pay, bax, bay = X - ax, Y - ay, bx - ax, by - ay
        h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-12), 0, 1)
        d = np.minimum(d, np.hypot(pax - bax * h, pay - bay * h))
        cond = ((ay > Y) != (by > Y)) & (X < (bx - ax) * (Y - ay) / (by - ay + 1e-12) + ax)
        inside ^= cond
    return np.where(inside, -d, d)

def ring(cx, cy, r, w): return np.abs(np.hypot(X - cx, Y - cy) - r) - w

def arc(cx, cy, r, w, a0, a1):
    """part of a ring from angle a0 to a1 (radians, y down), round ends"""
    a = np.arctan2(Y - cy, X - cx)
    on = ((a - a0) % (2 * math.pi)) <= ((a1 - a0) % (2 * math.pi))
    d = np.where(on, np.abs(np.hypot(X - cx, Y - cy) - r) - w, 1e9)
    for t in (a0, a1): d = np.minimum(d, circle(cx + r * math.cos(t), cy + r * math.sin(t), w))
    return d

def U(*ds):
    d = ds[0]
    for e in ds[1:]: d = np.minimum(d, e)
    return d

def smooth_u(a, b, k=0.03):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)

def cut(a, *bs): return np.maximum(a, -U(*bs))

def teardrop(cx, cy, r, tip_y):
    """a drop: round at the bottom, pointed at the top"""
    return smooth_u(circle(cx, cy, r), poly([(cx - r * 0.86, cy - r * 0.45), (cx, tip_y), (cx + r * 0.86, cy - r * 0.45)]), 0.02)

# ---------------------------------------------------------------- the glyphs

def g_ember():   # a flame kept on a cupped palm
    flame = teardrop(0.5, 0.5, 0.15, 0.12)
    flame = cut(flame, teardrop(0.5, 0.56, 0.065, 0.36))
    palm = cut(ellipse(0.5, 0.71, 0.3, 0.13), box(0, 0, 1, 0.69))
    thumb = capsule(0.2, 0.72, 0.13, 0.6, 0.045)
    fingers = capsule(0.8, 0.72, 0.87, 0.62, 0.04)
    sparks = U(circle(0.3, 0.3, 0.025), circle(0.72, 0.24, 0.02), circle(0.7, 0.42, 0.018))
    return U(flame, palm, thumb, fingers, sparks)

def g_purge():   # a poisoned drop wrung out: droplets thrown off either side
    drop = teardrop(0.5, 0.6, 0.21, 0.14)
    drop = cut(drop, capsule(0.36, 0.62, 0.64, 0.58, 0.022), capsule(0.4, 0.7, 0.6, 0.67, 0.018))
    flung = U(teardrop(0.17, 0.48, 0.05, 0.36), teardrop(0.83, 0.5, 0.05, 0.38), teardrop(0.24, 0.8, 0.035, 0.71), teardrop(0.77, 0.82, 0.035, 0.73))
    return U(drop, flung)

def g_stillness():   # a raised hand, and the ring that holds the one it points at
    palm = box(0.37, 0.44, 0.63, 0.74, 0.07)
    fingers = U(*[capsule(x, 0.47, x, top, 0.034) for x, top in ((0.405, 0.27), (0.475, 0.22), (0.545, 0.23), (0.61, 0.29))])
    thumb = capsule(0.39, 0.62, 0.27, 0.47, 0.038)
    hand = U(palm, fingers, thumb)
    halo = cut(ring(0.5, 0.5, 0.4, 0.022), U(hand, box(0.42, 0.85, 0.58, 1)) - 0.035)
    return U(hand, halo)

def g_ratsense():   # a rat's head in profile, sniffing
    head = smooth_u(ellipse(0.58, 0.56, 0.25, 0.17, -0.12), poly([(0.4, 0.45), (0.14, 0.62), (0.42, 0.7)]), 0.04)
    ear = cut(circle(0.67, 0.34, 0.11), circle(0.68, 0.35, 0.06))
    rat = cut(U(head, ear), circle(0.46, 0.51, 0.03))
    nose = circle(0.15, 0.62, 0.03)
    whiskers = U(capsule(0.22, 0.6, 0.07, 0.5, 0.009), capsule(0.22, 0.63, 0.05, 0.63, 0.009), capsule(0.22, 0.66, 0.08, 0.76, 0.009))
    scent = U(arc(0.12, 0.3, 0.07, 0.012, math.radians(200), math.radians(340)), arc(0.2, 0.22, 0.05, 0.011, math.radians(200), math.radians(340)))
    return U(rat, nose, whiskers, scent)

def g_shadowstep():   # a crescent of shadow and the blade that comes out of it
    moon = cut(circle(0.47, 0.52, 0.31), circle(0.6, 0.43, 0.27))
    blade = poly([(0.36, 0.7), (0.4, 0.74), (0.8, 0.2), (0.82, 0.14), (0.76, 0.16)])
    guard = capsule(0.3, 0.66, 0.44, 0.79, 0.022)
    grip = capsule(0.33, 0.76, 0.22, 0.88, 0.03)
    pommel = circle(0.2, 0.9, 0.035)
    return U(moon, blade, guard, grip, pommel)

def g_head_rag():   # sacking knotted over a scalp, two tails hanging
    dome = cut(ellipse(0.48, 0.58, 0.3, 0.3), box(0, 0.6, 1, 1))
    band = capsule(0.18, 0.6, 0.78, 0.6, 0.05)
    knot = circle(0.8, 0.6, 0.075)
    tails = U(poly([(0.8, 0.62), (0.9, 0.62), (0.95, 0.88), (0.88, 0.9)]), poly([(0.75, 0.64), (0.83, 0.66), (0.79, 0.92), (0.72, 0.9)]))
    rag = U(dome, band, knot, tails)
    return cut(rag, poly([(0.36, 0.36), (0.44, 0.4), (0.38, 0.47)]), capsule(0.24, 0.6, 0.7, 0.6, 0.008))

def g_mouth_rag():   # a rag tied over nose and mouth, frayed at the bottom
    cloth = poly([(0.27, 0.36), (0.73, 0.36), (0.7, 0.7), (0.3, 0.7)])
    cloth = cut(cloth, *[poly([(x - 0.035, 0.72), (x, 0.63), (x + 0.035, 0.72)]) for x in (0.36, 0.46, 0.56, 0.66)])
    cloth = cut(cloth, capsule(0.34, 0.47, 0.66, 0.47, 0.01), capsule(0.36, 0.56, 0.64, 0.56, 0.008))
    ties = U(capsule(0.28, 0.4, 0.1, 0.3, 0.025), capsule(0.28, 0.46, 0.12, 0.55, 0.022), capsule(0.72, 0.4, 0.9, 0.3, 0.025), capsule(0.72, 0.46, 0.88, 0.55, 0.022))
    return U(cloth, ties)

def g_rags():   # a sackcloth shirt, torn hem, a patch, a rope belt
    shirt = poly([(0.39, 0.16), (0.61, 0.16), (0.86, 0.29), (0.8, 0.46), (0.69, 0.41), (0.69, 0.86), (0.31, 0.86), (0.31, 0.41), (0.2, 0.46), (0.14, 0.29)])
    shirt = cut(shirt, circle(0.5, 0.14, 0.085))
    shirt = cut(shirt, *[poly([(x - 0.04, 0.88), (x, 0.79), (x + 0.04, 0.88)]) for x in (0.37, 0.5, 0.62)])
    shirt = cut(shirt, capsule(0.31, 0.6, 0.69, 0.6, 0.012), capsule(0.31, 0.64, 0.69, 0.64, 0.008))
    patch_seam = np.abs(box(0.52, 0.27, 0.64, 0.38, 0.01)) - 0.008   # the patch's outline, cut in
    return cut(shirt, patch_seam)

def g_manacles():   # two iron cuffs, the chain between them snapped
    cuffs = U(ring(0.28, 0.44, 0.14, 0.045), ring(0.72, 0.44, 0.14, 0.045))
    rivets = U(circle(0.28, 0.26, 0.035), circle(0.72, 0.26, 0.035))
    links = U(ring(0.4, 0.6, 0.04, 0.013), ring(0.45, 0.68, 0.04, 0.013), ring(0.6, 0.6, 0.04, 0.013), ring(0.57, 0.69, 0.035, 0.012))
    return U(cuffs, rivets, links)

def g_foot_wraps():   # a bare foot bound in strips, a loose end
    foot = poly([(0.3, 0.16), (0.47, 0.16), (0.49, 0.56), (0.8, 0.64), (0.88, 0.72), (0.86, 0.82), (0.3, 0.84), (0.25, 0.7), (0.27, 0.5)])
    foot = smooth_u(foot, circle(0.3, 0.76, 0.08), 0.03)
    foot = cut(foot, *[capsule(0.2, y, 0.95, y + 0.1, 0.011) for y in (0.26, 0.38, 0.5, 0.62)])
    loose = capsule(0.44, 0.18, 0.6, 0.06, 0.028)
    return U(foot, loose)

def g_tag():   # a dented tin plate on a cord, the number punched in
    plate = cut(box(0.25, 0.4, 0.75, 0.82, 0.05), circle(0.5, 0.47, 0.035), poly([(0.75, 0.66), (0.7, 0.7), (0.75, 0.74)]))
    number = U(box(0.36, 0.57, 0.39, 0.74), box(0.44, 0.57, 0.47, 0.74), box(0.55, 0.57, 0.58, 0.74), capsule(0.6, 0.74, 0.66, 0.57, 0.016))
    cord = U(capsule(0.5, 0.45, 0.3, 0.12, 0.02), capsule(0.5, 0.45, 0.7, 0.12, 0.02), capsule(0.3, 0.12, 0.7, 0.12, 0.02))
    return U(cut(plate, number), cut(cord, box(0.25, 0.4, 0.75, 0.82, 0.05)))   # the cord goes behind the plate

def g_twine_ring():   # a loop of knotted twine
    loop = ring(0.5, 0.56, 0.25, 0.055)
    loop = cut(loop, *[capsule(0.5 + 0.2 * math.cos(a) - 0.04 * math.sin(a + 0.6), 0.56 + 0.2 * math.sin(a) + 0.04 * math.cos(a + 0.6),
                               0.5 + 0.3 * math.cos(a) + 0.04 * math.sin(a + 0.6), 0.56 + 0.3 * math.sin(a) - 0.04 * math.cos(a + 0.6), 0.008)
                       for a in [k * math.pi / 7 for k in range(14)]])
    knot = U(circle(0.5, 0.3, 0.075), ring(0.4, 0.22, 0.05, 0.02), ring(0.6, 0.22, 0.05, 0.02))
    ends = U(capsule(0.48, 0.34, 0.4, 0.46, 0.02), capsule(0.53, 0.34, 0.62, 0.45, 0.02))
    return U(loop, knot, ends)

def g_nail_ring():   # a nail bent round into a ring: its flat head at one end, its point at the other
    shank = arc(0.5, 0.54, 0.26, 0.045, math.radians(-50), math.radians(230))
    h = math.radians(-50); hx, hy, ux, uy = 0.5 + 0.26 * math.cos(h), 0.54 + 0.26 * math.sin(h), math.cos(h), math.sin(h)
    head = capsule(hx - 0.1 * ux, hy - 0.1 * uy, hx + 0.1 * ux, hy + 0.1 * uy, 0.032)   # the flat head, across the shank
    a = math.radians(230); tx, ty = 0.5 + 0.26 * math.cos(a), 0.54 + 0.26 * math.sin(a)
    point = poly([(tx - 0.045, ty + 0.035), (tx + 0.045, ty - 0.035), (tx + 0.1, ty + 0.1)])
    rust = U(circle(0.3, 0.7, 0.018), circle(0.66, 0.78, 0.015))
    return cut(U(shank, head, point), rust)

# ---------------------------------------------------------------- the Pit's things (the hands and pockets, 2026-11-06)

def bowl(): return cut(ellipse(0.5, 0.6, 0.34, 0.22), box(0, 0, 1, 0.6))

def g_stew():   # a bowl, chunks above the rim, steam
    rim = capsule(0.17, 0.6, 0.83, 0.6, 0.03)
    chunks = U(circle(0.38, 0.55, 0.06), circle(0.52, 0.53, 0.07), circle(0.64, 0.56, 0.05))
    steam = U(*[arc(x, 0.3, 0.06, 0.016, math.radians(100), math.radians(260)) for x in (0.36, 0.52, 0.68)],
              *[arc(x + 0.02, 0.18, 0.05, 0.014, math.radians(-80), math.radians(80)) for x in (0.36, 0.52, 0.68)])
    return U(bowl(), rim, chunks, steam)

def g_porridge():   # a bowl filled flat to the rim, a spoon standing in it
    filled = U(bowl(), ellipse(0.5, 0.6, 0.33, 0.07))
    filled = cut(filled, np.abs(ellipse(0.5, 0.6, 0.27, 0.045)) - 0.008)   # the porridge's surface inside the rim
    spoon = U(capsule(0.56, 0.58, 0.76, 0.16, 0.025), ellipse(0.79, 0.12, 0.06, 0.08, -0.45))
    return U(filled, spoon)

def g_bread():   # a round loaf, scored across the top
    loaf = cut(ellipse(0.5, 0.58, 0.36, 0.26), box(0, 0.76, 1, 1))
    base = capsule(0.17, 0.75, 0.83, 0.75, 0.04)
    return cut(U(loaf, base), *[capsule(x - 0.06, 0.45, x + 0.06, 0.6, 0.014) for x in (0.36, 0.5, 0.64)])

def g_meat():   # a joint on the bone
    meat = smooth_u(ellipse(0.42, 0.42, 0.24, 0.2, 0.7), circle(0.5, 0.5, 0.15), 0.05)
    bone = U(capsule(0.55, 0.56, 0.75, 0.76, 0.045), circle(0.76, 0.84, 0.045), circle(0.84, 0.76, 0.045))
    return U(cut(meat, arc(0.4, 0.4, 0.12, 0.012, math.radians(200), math.radians(330))), bone)

def fish_body(cx, cy, length, height):
    body = ellipse(cx, cy, length / 2, height / 2)
    tail = poly([(cx + length * 0.42, cy), (cx + length * 0.68, cy - height * 0.55), (cx + length * 0.62, cy), (cx + length * 0.68, cy + height * 0.55)])
    return U(body, tail)

def g_fish():   # a salted fish: an eye, the salt crust scored across it
    f = fish_body(0.44, 0.5, 0.62, 0.3)
    f = cut(f, circle(0.24, 0.47, 0.025), capsule(0.32, 0.38, 0.32, 0.62, 0.008))
    return cut(f, *[capsule(x, 0.4, x + 0.08, 0.6, 0.008) for x in (0.4, 0.5, 0.6)])

def g_blind_fish():   # long, eyeless, barbels at its mouth, its back fin a frill
    body = smooth_u(ellipse(0.46, 0.55, 0.3, 0.1, 0.15), poly([(0.72, 0.6), (0.92, 0.5), (0.9, 0.72)]), 0.03)
    frill = U(*[circle(0.3 + 0.07 * k, 0.43 + 0.01 * k, 0.03) for k in range(6)])
    barbels = U(capsule(0.18, 0.52, 0.06, 0.42, 0.01), capsule(0.18, 0.56, 0.07, 0.66, 0.01))
    return U(body, frill, barbels)

def g_corpse_meat():   # a raw slab, the round of a bone through it, a drip
    slab = poly([(0.2, 0.35), (0.62, 0.24), (0.84, 0.42), (0.78, 0.7), (0.4, 0.78), (0.18, 0.6)])
    slab = cut(slab, ring(0.6, 0.48, 0.07, 0.02), arc(0.38, 0.55, 0.12, 0.01, math.radians(150), math.radians(260)))
    drip = teardrop(0.5, 0.9, 0.035, 0.81)
    return U(slab, drip)

def g_jug():   # a clay jug with a handle and a lip
    body = smooth_u(ellipse(0.48, 0.62, 0.24, 0.24), box(0.38, 0.22, 0.58, 0.45, 0.04), 0.05)
    lip = capsule(0.34, 0.22, 0.62, 0.22, 0.035)
    handle = arc(0.72, 0.48, 0.12, 0.03, math.radians(-90), math.radians(90))
    return cut(U(body, lip, handle), capsule(0.32, 0.6, 0.64, 0.6, 0.01))

def g_antidote():   # a round flask, a leaf cut into it
    flask = smooth_u(circle(0.5, 0.63, 0.24), box(0.43, 0.2, 0.57, 0.45), 0.04)
    cork = box(0.41, 0.12, 0.59, 0.22, 0.02)
    leaf = U(ellipse(0.5, 0.63, 0.06, 0.12, 0.6), capsule(0.44, 0.72, 0.56, 0.54, 0.008))
    return cut(U(flask, cork), leaf)

def g_antidote_pure():   # the round flask, a star cut into it (2026-11-07)
    flask = smooth_u(circle(0.5, 0.63, 0.24), box(0.43, 0.2, 0.57, 0.45), 0.04)
    cork = box(0.41, 0.12, 0.59, 0.22, 0.02)
    pts = []
    for k in range(10):
        a = math.pi / 2 + k * math.pi / 5; r = 0.13 if k % 2 == 0 else 0.055
        pts.append((0.5 + r * math.cos(a), 0.64 - r * math.sin(a)))
    return cut(U(flask, cork), poly(pts))

def g_bitter_moss():   # a tuft of moss, seed-tips standing out of it (2026-11-07)
    mat = U(ellipse(0.5, 0.7, 0.3, 0.13), circle(0.33, 0.62, 0.11), circle(0.5, 0.58, 0.12), circle(0.67, 0.63, 0.1))
    tips = U(*[capsule(x, 0.56, x + dx, 0.28, 0.016) for x, dx in ((0.34, -0.06), (0.45, -0.02), (0.55, 0.02), (0.66, 0.07))],
             *[circle(x + dx, 0.27, 0.035) for x, dx in ((0.34, -0.06), (0.45, -0.02), (0.55, 0.02), (0.66, 0.07))])
    return U(mat, tips)

def g_heal_potion():   # a tall bottle, a cross cut into it
    bottle = smooth_u(box(0.34, 0.38, 0.66, 0.86, 0.07), box(0.44, 0.18, 0.56, 0.4), 0.04)
    cork = box(0.42, 0.1, 0.58, 0.2, 0.02)
    cross = U(box(0.46, 0.5, 0.54, 0.76), box(0.38, 0.59, 0.62, 0.67))
    return cut(U(bottle, cork), cross)

def scroll(emblem):
    sheet = box(0.24, 0.2, 0.76, 0.8, 0.02)
    rolls = U(capsule(0.18, 0.2, 0.82, 0.2, 0.06), capsule(0.18, 0.8, 0.82, 0.8, 0.06))
    return cut(U(sheet, rolls), capsule(0.2, 0.2, 0.8, 0.2, 0.012), capsule(0.2, 0.8, 0.8, 0.8, 0.012), emblem)

def g_scroll_ember(): return scroll(U(np.abs(teardrop(0.5, 0.56, 0.11, 0.3)) - 0.014, teardrop(0.5, 0.6, 0.045, 0.46)))   # a flame drawn in outline, its heart inside
def g_scroll_purge(): return scroll(U(teardrop(0.5, 0.56, 0.09, 0.34), teardrop(0.34, 0.6, 0.03, 0.52), teardrop(0.66, 0.6, 0.03, 0.52)))
def g_scroll_stillness(): return scroll(U(box(0.43, 0.48, 0.57, 0.66, 0.03), *[capsule(x, 0.5, x, 0.36, 0.016) for x in (0.45, 0.49, 0.53, 0.57)], capsule(0.44, 0.6, 0.38, 0.5, 0.017)))
def g_scroll_ratsense(): return scroll(U(ellipse(0.53, 0.53, 0.13, 0.08), poly([(0.44, 0.48), (0.3, 0.56), (0.44, 0.6)]), circle(0.6, 0.42, 0.05)))

def g_shiv():   # a crude blade, its grip wound in rag
    blade = poly([(0.27, 0.68), (0.4, 0.8), (0.86, 0.14), (0.72, 0.22)])   # a broad crude edge to a point
    guard = capsule(0.25, 0.7, 0.4, 0.84, 0.03)
    grip = U(capsule(0.3, 0.8, 0.17, 0.92, 0.055), guard)
    return cut(U(blade, grip), *[capsule(0.22 + 0.04 * k, 0.8 + 0.035 * k, 0.29 + 0.04 * k, 0.9 + 0.035 * k, 0.008) for k in range(3)])

def g_bone_club():   # a great thigh bone, knobbed at both ends
    shaft = capsule(0.28, 0.72, 0.68, 0.3, 0.06)
    knobs = U(circle(0.66, 0.22, 0.09), circle(0.77, 0.33, 0.09), circle(0.21, 0.73, 0.07), circle(0.29, 0.82, 0.07))
    return cut(U(shaft, knobs), circle(0.46, 0.53, 0.02))

def g_chain():   # four links, rusted, hanging on the slant
    links = []
    for k in range(4):
        c = 0.22 + 0.185 * k
        ang = math.radians(45 if k % 2 == 0 else -45)   # each link turned across the last
        links.append(np.abs(ellipse(c, c, 0.13, 0.075 if k % 2 == 0 else 0.05, ang)) - 0.036)
    return U(*links)

THINGS = {"pit_stew": g_stew, "pit_porridge": g_porridge, "pit_bread": g_bread, "pit_meat": g_meat, "pit_fish": g_fish,
          "pit_cheese": None, "pit_fruit": None, "pit_blind_fish": g_blind_fish, "pit_corpse_meat": g_corpse_meat,
          "pit_water": g_jug, "pit_antidote": g_antidote, "pit_heal_potion": g_heal_potion,
          "pit_antidote_pure": g_antidote_pure, "pit_bitter_moss": g_bitter_moss,
          "pit_scroll_ember": g_scroll_ember, "pit_scroll_purge": g_scroll_purge, "pit_scroll_stillness": g_scroll_stillness,
          "pit_scroll_ratsense": g_scroll_ratsense, "pit_shiv": g_shiv, "pit_bone_club": g_bone_club, "pit_chain": g_chain}

def g_cheese():   # a wedge, holes through it
    wedge = poly([(0.16, 0.7), (0.76, 0.36), (0.86, 0.52), (0.86, 0.72)])
    rind = capsule(0.17, 0.72, 0.85, 0.72, 0.02)
    return cut(U(wedge, rind), circle(0.5, 0.6, 0.045), circle(0.68, 0.55, 0.035), circle(0.74, 0.66, 0.025), circle(0.36, 0.67, 0.025))

def g_fruit():   # two wrinkled apples, stems and a leaf
    apples = U(circle(0.38, 0.6, 0.18), circle(0.64, 0.66, 0.16))
    apples = cut(apples, arc(0.36, 0.62, 0.1, 0.01, math.radians(200), math.radians(300)), arc(0.62, 0.7, 0.09, 0.01, math.radians(220), math.radians(320)))
    stems = U(capsule(0.38, 0.43, 0.42, 0.3, 0.018), capsule(0.64, 0.5, 0.66, 0.4, 0.016), ellipse(0.5, 0.3, 0.08, 0.035, -0.4))
    return U(apples, stems)

def g_rope():   # Corvin's rope: a coil, and the three-pronged hook lying over it
    coil = U(ring(0.42, 0.58, 0.24, 0.035), ring(0.42, 0.58, 0.15, 0.03))
    coil = cut(coil, *[capsule(0.42 + 0.3 * math.cos(a), 0.58 + 0.3 * math.sin(a), 0.42 + 0.1 * math.cos(a + 0.5), 0.58 + 0.1 * math.sin(a + 0.5), 0.008) for a in [k * math.pi / 5 for k in range(10)]])
    shank = capsule(0.62, 0.46, 0.82, 0.24, 0.03)
    eye = ring(0.6, 0.49, 0.045, 0.016)
    prongs = U(capsule(0.82, 0.24, 0.84, 0.15, 0.022),
               arc(0.75, 0.2, 0.08, 0.02, math.radians(150), math.radians(260)), arc(0.92, 0.2, 0.08, 0.02, math.radians(-80), math.radians(30)))
    return U(coil, shank, eye, prongs)

THINGS["pit_cheese"] = g_cheese; THINGS["pit_fruit"] = g_fruit; THINGS["pit_rope"] = g_rope

# 2026-11-07, the user: the arms made in the Pit
def g_glass_knife():   # a long jagged shard, its broad end bound in rag
    shard = poly([(0.3, 0.6), (0.48, 0.66), (0.6, 0.5), (0.68, 0.46), (0.9, 0.1), (0.58, 0.3), (0.5, 0.4), (0.34, 0.44)])   # broad, jagged
    shard = cut(shard, capsule(0.46, 0.52, 0.66, 0.34, 0.007), capsule(0.55, 0.45, 0.5, 0.36, 0.005))   # cracks
    grip = capsule(0.12, 0.88, 0.34, 0.6, 0.065)
    return cut(U(shard, grip), *[capsule(0.12 + 0.065 * k, 0.8 - 0.075 * k, 0.24 + 0.065 * k, 0.9 - 0.075 * k, 0.009) for k in range(3)])

def g_bone_spear():   # two bones lashed end to end, a ground point
    shaft = U(capsule(0.12, 0.88, 0.52, 0.48, 0.035), capsule(0.5, 0.5, 0.78, 0.22, 0.032))
    point = poly([(0.74, 0.22), (0.8, 0.28), (0.93, 0.07)])
    knobs = U(circle(0.11, 0.89, 0.045), circle(0.51, 0.49, 0.05))
    lashing = U(*[np.abs(capsule(0.45 + 0.035 * k, 0.6 - 0.035 * k, 0.53 + 0.035 * k, 0.52 - 0.035 * k, 0.001)) - 0.012 for k in range(3)])
    return U(shaft, point, knobs, lashing)

def g_chain_flail():   # a stick, three links, a stone in a rope cradle
    stick = capsule(0.1, 0.9, 0.36, 0.64, 0.045)
    links = U(*[np.abs(ellipse(0.42 + 0.1 * k, 0.58 - 0.1 * k, 0.065, 0.035 if k % 2 == 0 else 0.022, math.radians(-45))) - 0.022 for k in range(3)])
    stone = circle(0.74, 0.27, 0.15)
    cradle = U(ring(0.74, 0.27, 0.15, 0.015), capsule(0.6, 0.27, 0.88, 0.27, 0.012))
    return U(stick, links, cut(stone, capsule(0.6, 0.27, 0.88, 0.27, 0.02)), cradle)

def g_pot_lid():   # a dented round lid, a knob on top (seen from the side and above)
    lid = cut(ellipse(0.5, 0.58, 0.38, 0.2), box(0, 0.62, 1, 1))
    rim = capsule(0.12, 0.6, 0.88, 0.6, 0.035)
    knob = U(circle(0.5, 0.34, 0.07), capsule(0.5, 0.38, 0.5, 0.42, 0.03))
    dent = circle(0.66, 0.5, 0.05)
    return cut(U(lid, rim, knob), dent)

THINGS["pit_glass_knife"] = g_glass_knife; THINGS["pit_bone_spear"] = g_bone_spear
THINGS["pit_chain_flail"] = g_chain_flail; THINGS["pit_pot_lid"] = g_pot_lid

SPELLS = {"skill_pit_ember": (g_ember, (1.0, 0.55, 0.2)), "skill_pit_purge": (g_purge, (0.72, 0.95, 0.3)),
          "skill_pit_stillness": (g_stillness, (0.72, 0.8, 1.0)), "skill_pit_ratsense": (g_ratsense, (0.98, 0.78, 0.38)),
          "skill_pit_shadowstep": (g_shadowstep, (0.72, 0.5, 1.0))}
ITEMS = {"item_prisoner_head_rag": g_head_rag, "item_prisoner_mouth_rag": g_mouth_rag, "item_prisoner_rags": g_rags,
         "item_prisoner_manacles": g_manacles, "item_prisoner_foot_wraps": g_foot_wraps, "item_prisoner_tag": g_tag,
         "item_prisoner_twine_ring": g_twine_ring, "item_prisoner_nail_ring": g_nail_ring}

# ---------------------------------------------------------------- the two styles

PX = 1.0 / S   # one supersampled pixel in icon units

def cover(d, soft=1.5): return np.clip(0.5 - d / (soft * PX), 0, 1)

def shift(a, dx, dy):
    out = np.zeros_like(a); dx, dy = int(dx), int(dy)
    out[max(dy, 0):S + min(dy, 0), max(dx, 0):S + min(dx, 0)] = a[max(-dy, 0):S - max(dy, 0), max(-dx, 0):S - max(dx, 0)]
    return out

def over(dst, rgb, a):
    """paint rgb (a colour, or a per-pixel colour array) over dst with coverage a; dst is premultiplied-free RGBA"""
    a = a[..., None]
    rgb = np.asarray(rgb)
    if rgb.ndim == 1: rgb = rgb[None, None, :]
    out_a = dst[..., 3:] + a * (1 - dst[..., 3:])
    dst[..., :3] = (dst[..., :3] * dst[..., 3:] * (1 - a) + rgb * a) / np.maximum(out_a, 1e-6)
    dst[..., 3:] = out_a
    return dst

def shade(d):
    """top-to-bottom shade over the glyph's own height (1 at its top, 0 at its bottom)"""
    ys = np.nonzero((d < 0).any(axis=1))[0]
    y0, y1 = ys.min() / S, ys.max() / S
    return np.clip((y1 - Y) / max(y1 - y0, 1e-3), 0, 1)

def item_icon(d):
    img = np.zeros((S, S, 4))
    edge = cover(d - 3 * SS * PX)                  # the dark outline, 3 px
    shadow = shift(edge, 3 * SS, 4 * SS) * 0.6
    img = over(img, (0.05, 0.04, 0.04), shadow)
    img = over(img, (0.09, 0.07, 0.05), edge)
    t = shade(d)[..., None]
    fill = (0.7 + 0.27 * t) * np.ones((S, S, 3))
    rim = np.clip(1 + d / (5 * SS * PX), 0, 1)[..., None]   # a little darker toward its own edge
    fill = fill * (1 - 0.1 * rim)
    return over(img, fill, cover(d))

def badge(col):
    col = np.asarray(col)
    img = np.zeros((S, S, 4))
    outer = box(0.02, 0.02, 0.98, 0.98, 0.1)
    img = over(img, (0.79, 0.64, 0.36), cover(outer))
    inner = box(0.045, 0.045, 0.955, 0.955, 0.08)
    r = np.hypot(X - 0.5, Y - 0.5)
    bg = np.array([0.05, 0.045, 0.08])[None, None, :] + col[None, None, :] * (0.2 * np.exp(-(r / 0.28) ** 2))[..., None]
    return over(img, bg, cover(inner)), inner

def spell_icon(d, col):
    col = np.asarray(col)
    img, inner = badge(col)
    clip = cover(inner)
    glow = np.exp(-np.maximum(d, 0) / 0.03) * 0.55 * clip
    img = over(img, col, glow)
    img = over(img, (0.03, 0.025, 0.05), cover(d - 1.5 * SS * PX) * clip)
    t = shade(d)[..., None]
    light = col * 0.5 + 0.5
    fill = light[None, None, :] * (0.78 + 0.22 * t)
    return over(img, fill, cover(d) * clip)

def save(px, path):
    # averaged down with the colour weighted by alpha, so edges don't darken
    pm = np.concatenate([px[..., :3] * px[..., 3:], px[..., 3:]], axis=2)
    small = pm.reshape(N, SS, N, SS, 4).mean(axis=(1, 3))
    rgb = small[..., :3] / np.maximum(small[..., 3:], 1e-6)
    out = np.concatenate([np.clip(rgb, 0, 1), small[..., 3:]], axis=2)
    img = bpy.data.images.new("icon", N, N, alpha=True)
    img.pixels = out[::-1].ravel()
    img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(img)
    return out

def run():
    tiles = []
    for sid, (g, col) in SPELLS.items():
        tiles.append(save(spell_icon(g(), col), os.path.join(RES, "SkillIcons", sid + ".png")))
    for iid, g in list(ITEMS.items()) + list(THINGS.items()):
        tiles.append(save(item_icon(g()), os.path.join(RES, "Icons", iid + ".png")))
    # a contact sheet on a mid-grey, for review
    cols = 7; rows = (len(tiles) + cols - 1) // cols
    sheet = np.ones((rows * N, cols * N, 4)) * np.array([0.3, 0.3, 0.32, 1.0])
    for k, t in enumerate(tiles):
        r, c = divmod(k, cols)
        a = t[..., 3:]
        sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] = sheet[r * N:(r + 1) * N, c * N:(c + 1) * N, :3] * (1 - a) + t[..., :3] * a
    img = bpy.data.images.new("sheet", cols * N, rows * N, alpha=True)
    img.pixels = sheet[::-1].ravel(); img.filepath_raw = os.path.join(PREV, "pit_icons.png"); img.file_format = 'PNG'; img.save()
    print("ICONS DONE", len(tiles))

run()
