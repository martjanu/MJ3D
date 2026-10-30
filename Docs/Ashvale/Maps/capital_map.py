"""Hand-drawn style map of the Capital island (Chapters XI-XII planning).

Writes capital_island_map.svg next to this file; render it to PNG with headless Chrome:
  chrome --headless --screenshot=capital_island_map.png --window-size=1600,1200 capital_island_map.svg
Standard library only. Every wobble is seeded, so the drawing is the same each run.
"""
import math
import os
import random

W, H = 1600, 1200
CX, CY = 800, 620
rng = random.Random(11)

INK = "#3b2a1a"
INK_SOFT = "#6b5238"
WATER_INK = "#4f6b78"
WALL = "#4a3626"
PATROL = "#9b2d1f"
BOAT = "#2f4f63"
GOLD = "#a87a1e"

out = []


def emit(s):
    out.append(s)


def jitter_path(pts, amp=1.4, closed=False, step=9.0):
    """Subdivide a polyline and nudge each point, so straight lines look drawn by hand."""
    if closed:
        pts = pts + [pts[0]]
    res = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        d = math.hypot(x1 - x0, y1 - y0)
        n = max(1, int(d / step))
        for i in range(n):
            t = i / n
            res.append((x0 + (x1 - x0) * t + rng.uniform(-amp, amp),
                        y0 + (y1 - y0) * t + rng.uniform(-amp, amp)))
    res.append((pts[-1][0] + rng.uniform(-amp, amp), pts[-1][1] + rng.uniform(-amp, amp)))
    d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in res)
    return d + (" Z" if closed else "")


def line(pts, stroke=INK, w=1.6, amp=1.2, closed=False, fill="none", dash=None, twice=True, opacity=1.0, extra=""):
    da = f' stroke-dasharray="{dash}"' if dash else ""
    emit(f'<path d="{jitter_path(pts, amp, closed)}" fill="{fill}" stroke="{stroke}" stroke-width="{w}" '
         f'stroke-linecap="round" stroke-linejoin="round" opacity="{opacity}"{da} {extra}/>')
    if twice and not dash:
        emit(f'<path d="{jitter_path(pts, amp * 1.2, closed)}" fill="none" stroke="{stroke}" '
             f'stroke-width="{w * 0.45:.2f}" stroke-linecap="round" opacity="{0.55 * opacity:.2f}"/>')


def blob(cx, cy, rx, ry, n=90, rough=0.06, seed=0, harmonics=(3, 5, 7)):
    r = random.Random(seed)
    phases = [r.uniform(0, 6.28) for _ in harmonics]
    amps = [r.uniform(0.3, 1.0) for _ in harmonics]
    pts = []
    for i in range(n):
        a = i / n * math.tau
        k = 1 + rough * sum(am * math.sin(h * a + ph) for h, am, ph in zip(harmonics, amps, phases)) / len(harmonics) * 2
        pts.append((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k))
    return pts


def circle_pts(cx, cy, r, n=72, a0=0, a1=math.tau):
    return [(cx + math.cos(a0 + (a1 - a0) * i / n) * r, cy + math.sin(a0 + (a1 - a0) * i / n) * r) for i in range(n + 1)]


def polar(r, deg):
    a = math.radians(deg - 90)  # 0 deg = north, clockwise
    return CX + math.cos(a) * r, CY + math.sin(a) * r


def label(x, y, text, size=16, style="italic", anchor="middle", color=INK, rot=0, family="Fell", weight="normal", spacing=0):
    fam = "'IM Fell English', 'Palatino Linotype', Georgia, serif" if family == "Fell" else \
          "'IM Fell English SC', 'Palatino Linotype', Georgia, serif"
    tr = f' transform="rotate({rot} {x:.1f} {y:.1f})"' if rot else ""
    emit(f'<text x="{x:.1f}" y="{y:.1f}" font-family="{fam}" font-size="{size}" font-style="{style}" '
         f'font-weight="{weight}" letter-spacing="{spacing}" text-anchor="{anchor}" fill="{color}" '
         f'stroke="#efe2c4" stroke-width="3" paint-order="stroke"{tr}>{text}</text>')


def house(x, y, w, h, rot, fill="#c9a77a"):
    """A small building: a rough rectangle with a roof ridge and hatching on one side."""
    a = math.radians(rot)
    ca, sa = math.cos(a), math.sin(a)

    def p(u, v):
        return x + u * ca - v * sa, y + u * sa + v * ca

    corners = [p(-w / 2, -h / 2), p(w / 2, -h / 2), p(w / 2, h / 2), p(-w / 2, h / 2)]
    line(corners, w=1.1, amp=0.5, closed=True, fill=fill, twice=False)
    line([p(-w / 2, 0), p(w / 2, 0)], w=0.7, amp=0.3, twice=False, opacity=0.8)
    for i in range(1, int(w / 3)):
        u = -w / 2 + i * 3
        line([p(u, 0), p(u, h / 2)], stroke=INK_SOFT, w=0.5, amp=0.2, twice=False, opacity=0.6)


def tree(x, y, r=6):
    pts = blob(x, y, r, r, n=14, rough=0.25, seed=int(x * 7 + y * 13))
    line(pts, stroke="#3d4a26", w=0.9, amp=0.4, closed=True, fill="#8c9a5b", twice=False)
    emit(f'<path d="M{x - r * 0.3:.1f},{y + r * 0.2:.1f} q{r * 0.3:.1f},{-r * 0.5:.1f} {r * 0.6:.1f},0" '
         f'fill="none" stroke="#3d4a26" stroke-width="0.6"/>')


def tower(x, y, r=7, fill="#b89a74"):
    line(circle_pts(x, y, r, 16), stroke=WALL, w=1.5, amp=0.4, closed=True, fill=fill, twice=False)
    line(circle_pts(x, y, r * 0.45, 10), stroke=WALL, w=0.8, amp=0.2, closed=True, twice=False)


def wall_ring(r, width, gates, towers, name_fill):
    """A ring wall with gaps at gate angles and towers along it."""
    gap = math.degrees(26 / r)
    angles = sorted(gates)
    for i, g in enumerate(angles):
        g2 = angles[(i + 1) % len(angles)] + (360 if i == len(angles) - 1 else 0)
        a0, a1 = g + gap, g2 - gap
        n = max(8, int((a1 - a0) / 3))
        outer = [polar(r + width / 2, a0 + (a1 - a0) * k / n) for k in range(n + 1)]
        inner = [polar(r - width / 2, a1 - (a1 - a0) * k / n) for k in range(n + 1)]
        line(outer + inner, stroke=WALL, w=2.0, amp=0.7, closed=True, fill=name_fill)
        # crenellation ticks on the outer face
        for k in range(0, n * 3):
            ang = a0 + (a1 - a0) * k / (n * 3)
            x0, y0 = polar(r + width / 2, ang)
            x1, y1 = polar(r + width / 2 + 3.5, ang)
            if k % 2 == 0:
                emit(f'<line x1="{x0:.1f}" y1="{y0:.1f}" x2="{x1:.1f}" y2="{y1:.1f}" stroke="{WALL}" stroke-width="1.6"/>')
    for t in towers:
        tower(*polar(r, t), r=width * 0.9)
    for g in gates:
        for s in (-1, 1):
            tower(*polar(r, g + s * gap * 1.05), r=width * 1.05, fill="#a8865e")


def gate_label(r, ang, text, dr=34, size=14):
    x, y = polar(r + dr, ang)
    label(x, y, text, size=size, color=WALL, family="SC")


def patrol(points, closed=False, arrows=4):
    pts = points + ([points[0]] if closed else [])
    line(pts, stroke=PATROL, w=1.8, amp=0.6, dash="7 6", twice=False, opacity=0.85)
    total = len(pts) - 1
    for k in range(arrows):
        i = int((k + 0.5) * total / arrows)
        (x0, y0), (x1, y1) = pts[i], pts[min(i + 1, total)]
        a = math.degrees(math.atan2(y1 - y0, x1 - x0))
        emit(f'<path d="M-6,-4 L3,0 L-6,4" fill="none" stroke="{PATROL}" stroke-width="2" '
             f'transform="translate({x0:.1f},{y0:.1f}) rotate({a:.1f})"/>')


def guard_post(x, y):
    emit(f'<path d="M{x:.1f},{y - 6:.1f} L{x + 5.5:.1f},{y + 4:.1f} L{x - 5.5:.1f},{y + 4:.1f} Z" '
         f'fill="{PATROL}" stroke="{INK}" stroke-width="0.8"/>')


def boat(x, y, rot, s=1.0):
    emit(f'<g transform="translate({x:.1f},{y:.1f}) rotate({rot}) scale({s})">'
         f'<path d="M-11,0 Q-8,5 0,5 Q8,5 12,-1 L-11,0 Z" fill="#8a6a45" stroke="{INK}" stroke-width="1"/>'
         f'<line x1="0" y1="2" x2="0" y2="-14" stroke="{INK}" stroke-width="1"/>'
         f'<path d="M1,-13 Q9,-7 1,-1 Z" fill="#efe2c4" stroke="{INK}" stroke-width="0.8"/></g>')


# ---------------------------------------------------------------- canvas
emit(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">')
emit('<defs>'
     '<style>@import url("https://fonts.googleapis.com/css2?family=IM+Fell+English:ital@0;1&amp;family=IM+Fell+English+SC&amp;display=block");</style>'
     '<filter id="paper" x="0" y="0" width="100%" height="100%">'
     '<feTurbulence type="fractalNoise" baseFrequency="0.012" numOctaves="4" seed="3" result="n"/>'
     '<feColorMatrix in="n" type="matrix" values="0 0 0 0 0.93  0 0 0 0 0.86  0 0 0 0 0.70  0 0 0 -1.1 1.05" result="tint"/>'
     '<feTurbulence type="fractalNoise" baseFrequency="0.7" numOctaves="2" seed="8" result="g"/>'
     '<feColorMatrix in="g" type="matrix" values="0 0 0 0 0.35  0 0 0 0 0.25  0 0 0 0 0.12  0 0 0 0.18 -0.04" result="grain"/>'
     '<feMerge><feMergeNode in="tint"/><feMergeNode in="grain"/></feMerge></filter>'
     '<radialGradient id="vignette" cx="50%" cy="50%" r="72%">'
     '<stop offset="60%" stop-color="#7a5a32" stop-opacity="0"/><stop offset="100%" stop-color="#5a3f20" stop-opacity="0.55"/></radialGradient>'
     '<pattern id="waves" width="46" height="22" patternUnits="userSpaceOnUse">'
     f'<path d="M4,12 q5,-5 10,0 t10,0" fill="none" stroke="{WATER_INK}" stroke-width="0.9" opacity="0.45"/></pattern>'
     '<pattern id="hedge" width="6" height="6" patternUnits="userSpaceOnUse">'
     '<circle cx="3" cy="3" r="1.6" fill="#5f7340"/></pattern>'
     '<pattern id="cobble" width="8" height="8" patternUnits="userSpaceOnUse">'
     f'<circle cx="2" cy="2" r="0.8" fill="{INK_SOFT}" opacity="0.45"/><circle cx="6" cy="6" r="0.8" fill="{INK_SOFT}" opacity="0.45"/></pattern>'
     '</defs>')

# parchment
emit(f'<rect width="{W}" height="{H}" fill="#e9d9b4"/>')
emit(f'<rect width="{W}" height="{H}" filter="url(#paper)" opacity="0.9"/>')

# ---------------------------------------------------------------- lake and mainland
lake = blob(CX, CY - 10, 700, 520, n=160, rough=0.10, seed=4, harmonics=(2, 3, 5, 9))
emit(f'<path d="{jitter_path(lake, 1.5, True)}" fill="#b9c6b8" opacity="0.75"/>')
emit(f'<path d="{jitter_path(lake, 1.5, True)}" fill="url(#waves)"/>')
# shore ripple lines (classic engraved coastlines)
for k, off in enumerate((0, -9, -18, -28)):
    ring = blob(CX, CY - 10, 700 + off, 520 + off * 0.75, n=160, rough=0.10, seed=4, harmonics=(2, 3, 5, 9))
    line(ring, stroke=WATER_INK if k else INK, w=2.2 if k == 0 else 0.8, amp=0.8, closed=True,
         twice=(k == 0), opacity=1.0 if k == 0 else 0.6 - k * 0.12)

# mainland trees around the shore (outside the lake)
for i in range(260):
    a = rng.uniform(0, math.tau)
    rr = rng.uniform(1.06, 1.35)
    x, y = CX + math.cos(a) * 700 * rr, CY - 10 + math.sin(a) * 520 * rr
    if 20 < x < W - 20 and 20 < y < H - 20 and not (y > H - 230 and x < 430) and not (y < 150 and x > W - 420):
        tree(x, y, rng.uniform(5, 8))

# mainland piers: south (the ferry landing) and east (supply barges)
for px, py, ang in ((800, 1170, 0), (1490, 620, 90)):
    label_off = 0
    line([(px - 30, py), (px + 30, py)] if ang == 0 else [(px, py - 30), (px, py + 30)], w=2.2)
ferry = (800, 1160)
barge = (1478, 620)
label(800, 1150, "Ferry Landing", 15, color=INK)
label(1480, 590, "Barge Quay", 15, color=INK)

# ---------------------------------------------------------------- the island
island = blob(CX, CY, 455, 400, n=140, rough=0.07, seed=21, harmonics=(3, 4, 6, 11))
# carve the harbour cove in the south: pull the shore in around 180 deg
isl = []
for x, y in island:
    ang = (math.degrees(math.atan2(y - CY, x - CX)) + 90) % 360
    d = abs(ang - 180)
    if d < 22:
        k = 1 - 0.13 * math.cos(d / 22 * math.pi / 2)
        x, y = CX + (x - CX) * k, CY + (y - CY) * k
    isl.append((x, y))
for k, off in enumerate((26, 14)):
    ring = [(CX + (x - CX) * (1 + off / 430), CY + (y - CY) * (1 + off / 380)) for x, y in isl]
    line(ring, stroke=WATER_INK, w=0.8, amp=0.8, closed=True, twice=False, opacity=0.35 + k * 0.15)
line(isl, stroke=INK, w=2.6, amp=1.0, closed=True, fill="#d9c49a")
# rocky shore stipple
for i in range(320):
    x, y = isl[i % len(isl)]
    t = rng.uniform(0.94, 0.99)
    sx, sy = CX + (x - CX) * t, CY + (y - CY) * t
    emit(f'<circle cx="{sx:.1f}" cy="{sy:.1f}" r="{rng.uniform(0.6, 1.4):.1f}" fill="{INK_SOFT}" opacity="0.5"/>')

R1, R2, R3 = 345, 222, 132   # wall radii: Harbour Wall, Iron Wall, Golden Wall
G_WATER, G_SUPPLY, G_IRON, G_GOLD = 180, 90, 180, 180

# ---------------------------------------------------------------- ring 1: the city
# ring road and radial streets
ring_road = circle_pts(CX, CY, 290, 120)
emit(f'<path d="{jitter_path(ring_road, 0.8, True)}" fill="none" stroke="#c7ad7e" stroke-width="16" opacity="0.8"/>')
line(circle_pts(CX, CY, 298, 120), stroke=INK_SOFT, w=0.8, amp=0.5, twice=False)
line(circle_pts(CX, CY, 282, 120), stroke=INK_SOFT, w=0.8, amp=0.5, twice=False)
for ang in (180, 90, 0, 270, 135, 225, 45, 315):
    a, b = polar(R2 + 14, ang), polar(R1 + (60 if ang in (180,) else 4), ang)
    emit(f'<path d="{jitter_path([a, b], 0.8)}" fill="none" stroke="#c7ad7e" stroke-width="{14 if ang in (180, 90) else 9}" opacity="0.8"/>')

# houses: fill ring 1 in blocks, leaving the named squares open
open_spots = [(270, 290, 60), (0, 285, 55), (90, 300, 45), (180, 300, 70)]   # (deg, r, radius)


def is_open(x, y):
    for deg, r, rad in open_spots:
        ox, oy = polar(r, deg)
        if math.hypot(x - ox, y - oy) < rad:
            return True
    return False


for i in range(520):
    ang = rng.uniform(0, 360)
    r = rng.uniform(R2 + 24, R1 - 18)
    if abs(r - 290) < 14:
        continue
    near_street = any(abs(((ang - s) + 180) % 360 - 180) * math.pi / 180 * r < 11 for s in (180, 90, 0, 270, 135, 225, 45, 315))
    if near_street:
        continue
    x, y = polar(r, ang)
    if is_open(x, y):
        continue
    house(x, y, rng.uniform(9, 15), rng.uniform(7, 10), ang + rng.uniform(-6, 6))

# Market Square (west)
mx, my = polar(290, 270)
line(blob(mx, my, 52, 40, 30, 0.08, 5), stroke=INK, w=1.4, amp=0.6, closed=True, fill="url(#cobble)")
for k in range(6):
    sx, sy = mx - 30 + k * 12, my + rng.uniform(-14, 14)
    emit(f'<rect x="{sx:.1f}" y="{sy:.1f}" width="8" height="6" fill="#d8a96a" stroke="{INK}" stroke-width="0.7"/>')
emit(f'<circle cx="{mx:.1f}" cy="{my:.1f}" r="6" fill="#a7bfc4" stroke="{INK}" stroke-width="1"/>')
label(mx, my - 50, "Market Square", 17)

# Temple of the Sovereign Dawn (north)
tx, ty = polar(285, 0)
line([(tx - 26, ty + 18), (tx + 26, ty + 18), (tx + 26, ty - 10), (tx, ty - 28), (tx - 26, ty - 10)],
     w=1.6, amp=0.5, closed=True, fill="#cdb08a")
line(circle_pts(tx, ty - 2, 11, 18), w=1.2, amp=0.3, closed=True, fill="#e3cfa4", twice=False)
label(tx, ty + 44, "Temple of the Dawn", 15)

# Warehouses by the Supply Gate (east)
wx, wy = polar(300, 90)
for k in range(3):
    house(wx - 18 + k * 18, wy - 22, 14, 30, 0, fill="#b8946a")
    house(wx - 18 + k * 18, wy + 24, 14, 26, 0, fill="#b8946a")
label(wx - 4, wy + 62, "Warehouses", 15)

# Harbour (south cove): the water gate opens on the docks
hx, hy = polar(R1 + 10, 180)
for k in (-1, 0, 1):
    line([(hx + k * 34, hy + 4), (hx + k * 34, hy + 52)], w=3.0, amp=0.4)
line([(hx - 60, hy + 2), (hx + 60, hy + 2)], w=3.2, amp=0.6)
label(hx + 120, hy + 40, "Harbour", 18)
fx, fy = polar(300, 180)
label(*polar(312, 158), "Fish Market", 14)

# district names along ring 1
label(*polar(R1 - 40, 235), "Lantern Row", 14, color=INK_SOFT)
label(*polar(R1 - 40, 135), "Tanners' Steps", 14, color=INK_SOFT)
label(*polar(R1 - 42, 315), "Old Quarter", 14, color=INK_SOFT)
label(*polar(R1 - 42, 45), "Guildhall Lane", 14, color=INK_SOFT)

# ---------------------------------------------------------------- ring 2: the garrison
emit(f'<path d="{jitter_path(circle_pts(CX, CY, R2 - 6, 90), 0.6, True)}" fill="none"/>')
r2_fill = blob(CX, CY, R2 - 8, R2 - 8, 90, 0.0, 1)
inner2 = circle_pts(CX, CY, R3 + 8, 90)
emit(f'<path d="{jitter_path(r2_fill, 0.5, True)} {jitter_path(inner2[::-1], 0.5, True)}" fill="#cbb48a" fill-rule="evenodd" opacity="0.8"/>')

# Barracks (north): long blocks
for k, ang in enumerate((-30, -12, 6, 24)):
    x, y = polar(180, ang)
    house(x, y, 36, 13, ang, fill="#b39069")
label(*polar(158, 0), "Barracks", 15, color=INK)

# Drill Yard (west): open square
dx, dy = polar(180, 270)
line([(dx - 24, dy - 30), (dx + 22, dy - 30), (dx + 22, dy + 30), (dx - 24, dy + 30)], w=1.4, amp=0.6, closed=True, fill="#e0cc9f")
for k in range(4):
    for j in range(3):
        emit(f'<circle cx="{dx - 14 + j * 14:.1f}" cy="{dy - 18 + k * 12:.1f}" r="1.6" fill="{INK}"/>')
label(dx, dy + 46, "Drill Yard", 15)

# Arsenal & Forge (east)
ax, ay = polar(178, 90)
house(ax, ay - 14, 30, 18, 90, fill="#a98260")
house(ax + 2, ay + 22, 18, 14, 90, fill="#a98260")
emit(f'<path d="M{ax + 10:.1f},{ay + 16:.1f} q6,-10 0,-20 q8,8 4,20" fill="#d06a2c" stroke="{INK}" stroke-width="0.6"/>')
label(ax, ay + 52, "Arsenal", 15)

# Mage Towers (north-east): two round towers
for ang in (40, 58):
    x, y = polar(180, ang)
    line(circle_pts(x, y, 12, 20), w=1.6, amp=0.4, closed=True, fill="#b6a2c4")
    emit(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="3.5" fill="#7b4fa3"/>')
label(*polar(158, 49), "Mage Towers", 14)

# Stables (north-west)
sx, sy = polar(180, 312)
house(sx, sy, 32, 14, 312, fill="#bf9c6c")
line(circle_pts(sx - 6, sy + 28, 14, 20), stroke=INK_SOFT, w=1.0, amp=0.5, dash="3 3", twice=False)
label(*polar(152, 300), "Stables", 13)

# Prison (south-west): a square with a yard
px_, py_ = polar(180, 222)
line([(px_ - 22, py_ - 20), (px_ + 22, py_ - 20), (px_ + 22, py_ + 20), (px_ - 22, py_ + 20)], w=2.0, amp=0.5, closed=True, fill="#9c8a72")
line([(px_ - 10, py_ - 8), (px_ + 10, py_ - 8), (px_ + 10, py_ + 8), (px_ - 10, py_ + 8)], w=1.0, amp=0.3, closed=True, fill="#d8c49c", twice=False)
label(px_ - 6, py_ + 38, "Prison", 15)

# Kennels and the guard hall (south-east, by the Iron Gate)
kx, ky = polar(180, 140)
house(kx, ky, 26, 12, 140, fill="#b39069")
label(*polar(160, 124), "Kennels", 13)

# ---------------------------------------------------------------- ring 3: the gardens
garden = circle_pts(CX, CY, R3 - 6, 90)
emit(f'<path d="{jitter_path(garden, 0.5, True)}" fill="#a9b77a" opacity="0.85"/>')
# hedge maze (west)
mzx, mzy = polar(92, 270)
for k in range(4):
    rr = 8 + k * 7
    line(circle_pts(mzx, mzy, rr, 26, math.radians(30 + k * 70), math.radians(330 + k * 70)),
         stroke="#3f5a2a", w=3.0, amp=0.2, twice=False)
label(mzx, mzy - 38, "Hedge Maze", 13)
# fountains (east) and pond
fx2, fy2 = polar(92, 90)
line(blob(fx2, fy2, 24, 16, 24, 0.1, 9), stroke=WATER_INK, w=1.2, amp=0.4, closed=True, fill="#a7bfc4")
emit(f'<circle cx="{fx2:.1f}" cy="{fy2:.1f}" r="3" fill="#efe2c4" stroke="{INK}" stroke-width="0.8"/>')
label(fx2, fy2 + 36, "Fountains", 13)
# chapel (north)
chx, chy = polar(98, 0)
line([(chx - 10, chy + 9), (chx + 10, chy + 9), (chx + 10, chy - 5), (chx, chy - 14), (chx - 10, chy - 5)], w=1.2, amp=0.3, closed=True, fill="#e3cfa4")
label(chx + 34, chy - 10, "Chapel", 13)
# trees dotted through the gardens
for i in range(60):
    ang = rng.uniform(0, 360)
    r = rng.uniform(70, R3 - 16)
    x, y = polar(r, ang)
    if math.hypot(x - mzx, y - mzy) < 40 or math.hypot(x - fx2, y - fy2) < 32 or abs(((ang - 180) + 180) % 360 - 180) < 9:
        continue
    tree(x, y, rng.uniform(3.5, 5.5))
# processional avenue from the Golden Gate to the keep
a0, a1 = polar(R3 + 4, 180), polar(62, 180)
emit(f'<path d="{jitter_path([a0, a1], 0.4)}" stroke="#e7d6ad" stroke-width="12" fill="none"/>')
for t in range(6):
    x, y = polar(70 + t * 11, 180)
    tree(x - 11, y, 3)
    tree(x + 11, y, 3)

# ---------------------------------------------------------------- walls (drawn over the districts)
wall_ring(R1, 10, [G_WATER, G_SUPPLY], [i * 22.5 + 11 for i in range(16)], "#bfa27a")
wall_ring(R2, 9, [G_IRON], [i * 30 + 15 for i in range(12)], "#a9906c")
wall_ring(R3, 8, [G_GOLD], [i * 45 + 22.5 for i in range(8)], "#d4b25e")
gate_label(R1, G_WATER, "Water Gate", dr=-28, size=13)
gate_label(R1, G_SUPPLY, "Supply Gate", dr=-56, size=13)
gate_label(R2, G_IRON, "Iron Gate", dr=-26, size=13)
gate_label(R3, G_GOLD, "Golden Gate", dr=-22, size=12)

# wall names, set along the walls
for r, ang, text in ((R1 + 26, 330, "THE HARBOUR WALL"),):
    x, y = polar(r, ang)
    label(x, y, text, 12, style="normal", color=WALL, rot=ang - 90 if ang < 180 else ang + 90, family="SC", spacing=2)

# ---------------------------------------------------------------- the keep
kp = []
for i in range(16):
    ang = i * 22.5
    kp.append(polar(58 if i % 2 == 0 else 38, ang))
line(kp, stroke=INK, w=2.4, amp=0.5, closed=True, fill="#cbb79a")
line([polar(30, a) for a in range(0, 360, 45)], w=1.6, amp=0.3, closed=True, fill="#b9a587")
line(circle_pts(CX, CY, 15, 20), w=1.4, amp=0.2, closed=True, fill="#d9b85a")
emit(f'<path d="M{CX:.1f},{CY - 14:.1f} l4,7 l-4,-2 l-4,2 z" fill="{GOLD}"/>')
label(CX, CY - 72, "THE KEEP", 19, style="normal", color=INK, family="SC", spacing=2, weight="bold")

# ---------------------------------------------------------------- patrols and guard posts
patrol(circle_pts(CX, CY, 268, 60), closed=True, arrows=6)                       # city watch, ring road
patrol([polar(R1 - 2, a) for a in range(200, 341, 4)], arrows=3)                # harbour wall walk (west)
patrol([polar(R1 - 2, a) for a in range(20, 161, 4)], arrows=3)                 # harbour wall walk (east)
patrol(circle_pts(CX, CY, 200, 60), closed=True, arrows=6)                       # garrison loop
patrol(circle_pts(CX, CY, 150, 60, math.radians(0), math.radians(170)), arrows=3)
patrol(circle_pts(CX, CY, R3 - 2, 60), closed=True, arrows=8)                    # golden wall walk
patrol(circle_pts(CX, CY, 72, 40), closed=True, arrows=4)                        # keep guard
for ang in range(0, 360, 45):
    guard_post(*polar(R1 - 16, ang + 22))
for ang in range(0, 360, 30):
    guard_post(*polar(R2 - 14, ang))
for ang in range(0, 360, 22):
    guard_post(*polar(R3 - 12, ang + 11))

# ---------------------------------------------------------------- boats and routes on the lake
route = [ferry, (790, 1080), (802, 1040), polar(R1 + 58, 180)]
line(route, stroke=BOAT, w=1.6, amp=0.8, dash="2 7", twice=False)
route2 = [barge, (1380, 640), (1300, 628), polar(R1 + 40, 90)]
line(route2, stroke=BOAT, w=1.6, amp=0.8, dash="2 7", twice=False)
for x, y, r, s in ((812, 1100, 0, 1.2), (1340, 622, 180, 1.1), (430, 380, 30, 0.9), (1180, 300, -20, 0.9),
                   (360, 760, 10, 0.9), (1230, 900, -10, 1.0), (760, 1012, 0, 1.0)):
    boat(x, y, r, s)
label(600, 1060, "patrol cutters", 13, color=BOAT)
emit(f'<path d="M640,1066 q40,8 70,-20" fill="none" stroke="{BOAT}" stroke-width="0.9"/>')

# lake name
label(330, 600, "THE CROWN MERE", 22, style="normal", color=WATER_INK, rot=-70, family="SC", spacing=6)
label(1300, 420, "the deep water", 16, color=WATER_INK, rot=28)

# ---------------------------------------------------------------- cartouche, legend, compass, scale
emit('<g>')
line([(40, 34), (560, 34), (560, 132), (40, 132)], w=2.0, amp=0.8, closed=True, fill="#efe2c4")
line([(48, 42), (552, 42), (552, 124), (48, 124)], w=0.8, amp=0.5, closed=True, twice=False)
label(300, 84, "THE CAPITAL", 34, style="normal", family="SC", spacing=4, weight="bold")
label(300, 112, "Seat of the World Government, upon its isle", 17)
emit('</g>')

LX, LY = 1240, 860
line([(LX, LY), (LX + 330, LY), (LX + 330, LY + 300), (LX, LY + 300)], w=1.8, amp=0.8, closed=True, fill="#efe2c4")
label(LX + 165, LY + 30, "LEGEND", 18, style="normal", family="SC", spacing=3)
rows = [
    ("wall", "Wall with towers"),
    ("gate", "Gate"),
    ("patrol", "Patrol route"),
    ("post", "Guard post"),
    ("boat", "Boat route"),
    ("ring1", "Ring I · the city (Harbour Wall)"),
    ("ring2", "Ring II · the garrison (Iron Wall)"),
    ("ring3", "Ring III · the gardens (Golden Wall)"),
]
for i, (kind, text) in enumerate(rows):
    y = LY + 62 + i * 30
    x = LX + 34
    if kind == "wall":
        line([(x - 16, y), (x + 16, y)], stroke=WALL, w=6, amp=0.3, twice=False)
        tower(x + 16, y, 5)
    elif kind == "gate":
        tower(x - 10, y, 6, fill="#a8865e")
        tower(x + 10, y, 6, fill="#a8865e")
    elif kind == "patrol":
        line([(x - 18, y), (x + 18, y)], stroke=PATROL, w=1.8, amp=0.3, dash="7 6", twice=False)
    elif kind == "post":
        guard_post(x, y)
    elif kind == "boat":
        line([(x - 18, y), (x + 18, y)], stroke=BOAT, w=1.6, amp=0.3, dash="2 7", twice=False)
    else:
        fill = {"ring1": "#d9c49a", "ring2": "#cbb48a", "ring3": "#a9b77a"}[kind]
        line([(x - 14, y - 9), (x + 14, y - 9), (x + 14, y + 9), (x - 14, y + 9)], w=1.0, amp=0.4, closed=True, fill=fill, twice=False)
    label(x + 30, y + 5, text, 14, anchor="start")

# compass rose
CRX, CRY = 1430, 170
line(circle_pts(CRX, CRY, 62, 48), w=1.2, amp=0.5, closed=True, twice=False)
line(circle_pts(CRX, CRY, 54, 48), w=0.7, amp=0.4, closed=True, twice=False)
for ang, ln, fill in ((0, 78, INK), (90, 60, "#efe2c4"), (180, 60, "#efe2c4"), (270, 60, "#efe2c4"),
                      (45, 36, "#efe2c4"), (135, 36, "#efe2c4"), (225, 36, "#efe2c4"), (315, 36, "#efe2c4")):
    a = math.radians(ang - 90)
    tip = (CRX + math.cos(a) * ln, CRY + math.sin(a) * ln)
    l = (CRX + math.cos(a - 1.4) * 9, CRY + math.sin(a - 1.4) * 9)
    r = (CRX + math.cos(a + 1.4) * 9, CRY + math.sin(a + 1.4) * 9)
    emit(f'<path d="M{l[0]:.1f},{l[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f} L{r[0]:.1f},{r[1]:.1f} Z" fill="{fill}" stroke="{INK}" stroke-width="1.1"/>')
label(CRX, CRY - 86, "N", 22, style="normal", family="SC", weight="bold")

# scale bar: the isle is about 600 m across (smaller than Vellmark)
SX, SY = 60, 1140
px_per_m = 910 / 600
for k in range(4):
    x0 = SX + k * 50 * px_per_m
    emit(f'<rect x="{x0:.1f}" y="{SY:.1f}" width="{50 * px_per_m:.1f}" height="7" fill="{INK if k % 2 == 0 else "#efe2c4"}" stroke="{INK}" stroke-width="1"/>')
label(SX, SY - 8, "0", 13, anchor="middle")
label(SX + 100 * px_per_m, SY - 8, "100", 13)
label(SX + 200 * px_per_m, SY - 8, "200 m", 13)

# vignette and border
emit(f'<rect width="{W}" height="{H}" fill="url(#vignette)"/>')
line([(14, 14), (W - 14, 14), (W - 14, H - 14), (14, H - 14)], w=3.0, amp=1.0, closed=True)
line([(24, 24), (W - 24, 24), (W - 24, H - 24), (24, H - 24)], w=1.0, amp=0.8, closed=True, twice=False)
emit('</svg>')

here = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(here, "capital_island_map.svg"), "w", encoding="utf-8") as f:
    f.write("\n".join(out))
print("ok", len(out))
