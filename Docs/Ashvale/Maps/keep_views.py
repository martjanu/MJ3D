"""Hand-drawn eye-level views of the Keep's six levels (Chapter XII planning).

One-point perspective ink sketches, one per level, written to Keep/view_<n>_<name>.svg + .png.
Units are metres; the viewer stands at z = 0 with the eye 1.7 m up, looking north down +z.
"""
import math
import os

from sketch_kit import Sheet, circle, rect, INK, INK_SOFT, PAPER, WATER, WATER_INK, WALL, PATROL, GOLD, VIOLET

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "Keep")

VX, VY, F, EYE = 800, 540, 760, 1.7
FRAME = (60, 60, 1540, 1040)


class View(Sheet):
    def __init__(self, seed, eye=EYE):
        super().__init__(seed=seed)
        self.eye = eye
        x0, y0, x1, y1 = FRAME
        self.emit(f'<clipPath id="frame"><rect x="{x0}" y="{y0}" width="{x1 - x0}" height="{y1 - y0}"/></clipPath>')
        self.emit('<g clip-path="url(#frame)">')

    def p(self, x, y, z):
        z = max(z, 0.05)
        return VX + F * x / z, VY - F * (y - self.eye) / z

    def seg(self, a, b, w=1.4, stroke=INK, opacity=1.0, twice=False, dash=None):
        self.line([self.p(*a), self.p(*b)], stroke=stroke, w=w, amp=0.8, twice=twice, opacity=opacity, dash=dash)

    def quad(self, pts, fill, stroke=INK, w=1.4, opacity=1.0):
        q = [self.p(*v) for v in pts]
        self.line(q, stroke=stroke, w=w, amp=0.7, closed=True, fill=fill, twice=False, opacity=opacity)

    def curve(self, fn, n=24, w=1.4, stroke=INK, fill="none", closed=False, opacity=1.0):
        pts = [self.p(*fn(i / n)) for i in range(n + 1)]
        self.line(pts, stroke=stroke, w=w, amp=0.6, closed=closed, fill=fill, twice=False, opacity=opacity)

    def hatch_quad(self, a, b, c, d, n=8, opacity=0.5):
        """Shade a face with lines from edge a-b to edge d-c."""
        for i in range(1, n):
            t = i / n
            s0 = tuple(a[k] + (b[k] - a[k]) * t for k in range(3))
            s1 = tuple(d[k] + (c[k] - d[k]) * t for k in range(3))
            self.seg(s0, s1, w=0.6, stroke=INK_SOFT, opacity=opacity)

    # ------------------------------------------------------------ room parts
    def room(self, w, h, z0, z1, floor="#d9c49a", wall="#d2bb92", back="#c9b089", ceiling=None):
        self.quad([(-w, 0, z0), (w, 0, z0), (w, 0, z1), (-w, 0, z1)], floor, w=1.0)
        self.quad([(-w, 0, z0), (-w, 0, z1), (-w, h, z1), (-w, h, z0)], wall, w=1.6)
        self.quad([(w, 0, z0), (w, 0, z1), (w, h, z1), (w, h, z0)], wall, w=1.6)
        self.quad([(-w, h, z0), (w, h, z0), (w, h, z1), (-w, h, z1)], ceiling or "#bfa47c", w=1.2)
        self.quad([(-w, 0, z1), (w, 0, z1), (w, h, z1), (-w, h, z1)], back, w=1.8)
        # stone courses on the side walls
        for y in range(1, int(h), 1):
            for side in (-w, w):
                self.seg((side, y, z0), (side, y, z1), w=0.5, stroke=INK_SOFT, opacity=0.35)

    def floor_tiles(self, w, z0, z1, step=2.0, opacity=0.4):
        x = -w
        while x <= w + 0.01:
            self.seg((x, 0, z0), (x, 0, z1), w=0.6, stroke=INK_SOFT, opacity=opacity)
            x += step
        z = z0
        while z < z1:
            self.seg((-w, 0, z), (w, 0, z), w=0.6, stroke=INK_SOFT, opacity=opacity)
            z += step

    def column(self, x, z, h, r=0.5, fill="#c7ad84", capital=True):
        a, b, c, d = (x - r, 0, z), (x + r, 0, z), (x + r, h, z), (x - r, h, z)
        self.quad([a, b, c, d], fill, w=1.6)
        shade_left = x > 0
        e0, e1 = ((x - r, 0, z), (x - r * 0.2, 0, z)) if shade_left else ((x + r * 0.2, 0, z), (x + r, 0, z))
        self.hatch_quad(e0, e1, (e1[0], h, z), (e0[0], h, z), n=4, opacity=0.6)
        if capital:
            self.quad([(x - r * 1.5, h - 0.4, z), (x + r * 1.5, h - 0.4, z), (x + r * 1.5, h, z), (x - r * 1.5, h, z)], fill, w=1.4)
            self.quad([(x - r * 1.5, 0, z), (x + r * 1.5, 0, z), (x + r * 1.5, 0.35, z), (x - r * 1.5, 0.35, z)], fill, w=1.2)

    def arch_along(self, x, za, zb, h, w=1.4):
        """An arch over the aisle line x, springing from column tops at za and zb."""
        zc, rr = (za + zb) / 2, (zb - za) / 2
        self.curve(lambda t: (x, h + math.sin(t * math.pi) * rr * 0.9, zc - math.cos(t * math.pi) * rr), 20, w=w)

    def arch_across(self, xa, xb, z, h, w=1.6, fill="none"):
        xc, rr = (xa + xb) / 2, (xb - xa) / 2
        self.curve(lambda t: (xc - math.cos(t * math.pi) * rr, h + math.sin(t * math.pi) * rr * 0.8, z), 28, w=w, fill=fill)

    def banner(self, x, y, z, w=0.9, hgt=3.0, fill=PATROL):
        self.quad([(x - w / 2, y, z), (x + w / 2, y, z), (x + w / 2, y - hgt, z), (x, y - hgt - 0.4, z), (x - w / 2, y - hgt, z)], fill, w=1.2)
        self.seg((x - w * 0.6, y, z), (x + w * 0.6, y, z), w=2.0)

    def box(self, x0, x1, y0, y1, z0, z1, fill="#b89068", top="#c9a678"):
        """A solid block; draws the faces the viewer can see."""
        self.quad([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], fill)
        if y1 < self.eye:
            self.quad([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], top)
        if x1 < 0:
            self.quad([(x1, y0, z0), (x1, y0, z1), (x1, y1, z1), (x1, y1, z0)], fill)
        if x0 > 0:
            self.quad([(x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0)], fill)

    def ellipse(self, cx, y, cz, r, fill, w=1.4, stroke=INK, n=48):
        self.curve(lambda t: (cx + math.cos(t * math.tau) * r, y, cz + math.sin(t * math.tau) * r), n, w=w, fill=fill, closed=True, stroke=stroke)

    def glow(self, x, y, z, r=60, color="#f3c66a", opacity=0.5):
        px, py = self.p(x, y, z)
        gid = f"g{len(self.out)}"
        self.emit(f'<radialGradient id="{gid}"><stop offset="0" stop-color="{color}" stop-opacity="{opacity}"/>'
                  f'<stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>')
        self.emit(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="{r * 6 / z:.1f}" fill="url(#{gid})"/>')

    def figure(self, x, z, h=1.8, fill="#3b2a1a", y0=0.0):
        """A small silhouette for scale."""
        hx, hy = self.p(x, y0 + h - 0.15, z)
        bx0, by0 = self.p(x - 0.25, y0, z)
        bx1, _ = self.p(x + 0.25, y0, z)
        sx0, sy0 = self.p(x - 0.22, y0 + h - 0.35, z)
        sx1, _ = self.p(x + 0.22, y0 + h - 0.35, z)
        r = F * 0.14 / z
        self.emit(f'<path d="M{bx0:.1f},{by0:.1f} L{sx0:.1f},{sy0:.1f} L{sx1:.1f},{sy0:.1f} L{bx1:.1f},{by0:.1f} Z" fill="{fill}"/>'
                  f'<circle cx="{hx:.1f}" cy="{hy:.1f}" r="{r:.1f}" fill="{fill}"/>')

    # ------------------------------------------------------------ caption and frame
    def done(self, name, level, title, lines):
        self.emit('</g>')
        x0, y0, x1, y1 = FRAME
        self.line(rect((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0), w=2.6, amp=0.8, closed=True)
        self.label(x0 + 10, 1094, f"THE KEEP · {level}", 30, anchor="start", style="normal", sc=True, spacing=3, weight="bold")
        self.label(x0 + 10, 1130, title, 20, anchor="start")
        for i, t in enumerate(lines):
            self.label(x1 - 10, 1086 + i * 24, t, 16, anchor="end", color=INK_SOFT)
        self.finish(os.path.join(OUT, name + ".svg"))


# =================================================================== views
def cisterns():
    v = View(201)
    v.emit(f'<rect x="60" y="60" width="1480" height="980" fill="#2e3438"/>')
    W, H = 12, 6.5
    v.room(W, H, 1.5, 44, floor="#2c4148", wall="#7d7564", back="#2a2f33", ceiling="#5d574b")
    # water ripples
    for k in range(160):
        z = v.rng.uniform(2, 40)
        x = v.rng.uniform(-W, W)
        if abs(x) < 1.2:
            continue
        a, b = v.p(x, 0, z), v.p(x + 0.8, 0, z)
        v.emit(f'<path d="M{a[0]:.1f},{a[1]:.1f} q{(b[0] - a[0]) / 2:.1f},{-3 * 6 / z:.1f} {b[0] - a[0]:.1f},0" fill="none" stroke="#8fb0b6" stroke-width="0.9" opacity="0.6"/>')
    # walkway down the middle
    v.quad([(-1.2, 0.35, 1.5), (1.2, 0.35, 1.5), (1.2, 0.35, 44), (-1.2, 0.35, 44)], "#a99a7c", w=1.4)
    v.quad([(-1.2, 0, 1.5), (-1.2, 0.35, 1.5), (-1.2, 0.35, 44), (-1.2, 0, 44)], "#7d7564", w=1.0)
    v.quad([(1.2, 0, 1.5), (1.2, 0.35, 1.5), (1.2, 0.35, 44), (1.2, 0, 44)], "#7d7564", w=1.0)
    v.floor_tiles(1.2, 1.5, 44, 1.2, 0.3)
    # columns and vaults, far to near
    for z in range(40, 2, -4):
        for x in (-8, -4, 4, 8):
            v.column(x, z, H - 2.2, 0.45, fill="#9c917a", capital=False)
            ra, rb = v.p(x, 0, z), v.p(x, 0, z)
            v.emit(f'<path d="{v.jitter([(ra[0], ra[1] + 2), (ra[0] + 3, ra[1] + 40 * 6 / z)], 1.5)}" stroke="#9c917a" stroke-width="{F * 0.5 / z:.1f}" opacity="0.25" fill="none"/>')
        for xa, xb in ((-8, -4), (-4, 4), (4, 8)):
            v.arch_across(xa, xb, z, H - 2.2, w=1.6)
        for x in (-8, -4, 4, 8):
            v.arch_along(x, z, z + 4, H - 2.2, w=1.0)
    # lanterns on the walkway and a far lamp
    for z in (8, 20, 32):
        v.glow(0.9, 1.6, z, 90)
        lx, ly = v.p(0.9, 1.6, z)
        v.emit(f'<rect x="{lx - 60 / z:.1f}" y="{ly - 90 / z:.1f}" width="{120 / z:.1f}" height="{150 / z:.1f}" fill="#f3c66a" stroke="{INK}" stroke-width="1"/>')
    v.figure(-0.4, 14, 1.8, "#1d1a17")
    v.done("view_0_cisterns", "LEVEL −1", "The Cisterns",
           ["Columns stand in black water; only the walkways are dry.",
            "Lanterns mark the guards' path. Sound carries far."])


def great_hall():
    v = View(202)
    W, H = 11, 13
    v.room(W, H, 2, 50)
    v.floor_tiles(W, 2, 50, 2.2)
    v.quad([(-1.4, 0.01, 2), (1.4, 0.01, 2), (1.4, 0.01, 46), (-1.4, 0.01, 46)], "#a8473a", w=1.2)
    # grand staircase at the back, rising to a landing
    for i in range(14):
        z = 46 + i * 0.3
        v.quad([(-4, i * 0.3, z), (4, i * 0.3, z), (4, i * 0.3 + 0.3, z), (-4, i * 0.3 + 0.3, z)], "#cdb48a", w=1.0)
    v.quad([(-11, 4.2, 50), (11, 4.2, 50), (11, 13, 50), (-11, 13, 50)], "#c9b089", w=1.4)
    v.arch_across(-3.5, 3.5, 49.9, 7.5, w=2.2, fill="#e9dbb8")
    v.quad([(-3.5, 4.2, 49.9), (3.5, 4.2, 49.9), (3.5, 7.5, 49.9), (-3.5, 7.5, 49.9)], "#e9dbb8", w=2.0)
    for x in (-2.3, -1.15, 0, 1.15, 2.3):
        v.seg((x, 4.2, 49.8), (x, 9.8 - abs(x) * 0.7, 49.8), w=1.0)
    # two rows of columns with arches and banners
    for z in range(42, 3, -6):
        for x in (-6, 6):
            v.column(x, z, 9, 0.65)
            v.banner(x + (0.95 if x < 0 else -0.95), 8.4, z - 0.02, 1.0, 3.2)
        v.arch_across(-6, 6, z, 9, w=1.4)
        for x in (-6, 6):
            v.arch_along(x, z, z + 6, 9, w=1.2)
    # chandeliers
    for z in (12, 24, 36):
        cx, cy = v.p(0, 9.2, z)
        v.emit(f'<line x1="{cx:.1f}" y1="{v.p(0, H, z)[1]:.1f}" x2="{cx:.1f}" y2="{cy:.1f}" stroke="{INK}" stroke-width="1"/>')
        v.ellipse(0, 9.2, z, 1.4, "none", w=1.4)
        v.glow(0, 9.0, z, 120)
    for x, z in ((-2.2, 10), (2.4, 12), (-4.5, 20), (3.8, 26)):
        v.figure(x, z)
    v.done("view_1_great_hall", "LEVEL 0", "The Great Hall",
           ["From the vestibule: columns, banners, the long carpet,",
            "and the Grand Staircase rising at the far end."])


def war_floor():
    v = View(203, eye=4.2)
    W, H = 10, 9
    v.room(W, H, 2, 22, back="#bfa37b")
    v.floor_tiles(W, 2, 22, 2.0)
    # the big map on the back wall, banners and racks on the sides
    v.quad([(-5, 2.2, 21.95), (5, 2.2, 21.95), (5, 6.6, 21.95), (-5, 6.6, 21.95)], "#e3cfa0", w=2.0)
    for k in range(9):
        a = v.p(-4.6 + k * 1.1, 2.6 + (k % 3) * 1.2, 21.9)
        b = v.p(-4.0 + k * 1.0, 5.8 - (k % 2) * 1.4, 21.9)
        v.line([a, b], stroke=INK_SOFT, w=0.8, amp=1.6, twice=False)
    for z in (6, 10, 14, 18):
        for side in (-1, 1):
            v.banner(side * 9.98, 7.2, z, 1.2, 3.4, PATROL if z % 8 else "#5a4a6a")
    for z in range(5, 21, 2):
        for side in (-1, 1):
            v.seg((side * 9.95, 0.3, z), (side * 9.95, 2.6, z + 0.3), w=1.6)
            v.seg((side * 9.95, 2.6, z + 0.3), (side * 9.95, 2.9, z + 0.1), w=2.4)
    # the round council table with its map, and chairs
    for k in range(10):
        a = k / 10 * math.tau
        x, z = math.cos(a) * 4.0, 12 + math.sin(a) * 4.0
        if z > 12:
            v.box(x - 0.3, x + 0.3, 0, 1.15, z - 0.2, z + 0.2, fill="#8f6a46")
    v.quad([(-3.4, 0, 12), (3.4, 0, 12), (3.4, 1.0, 12), (-3.4, 1.0, 12)], "#8a6640", w=1.6)
    v.ellipse(0, 1.0, 12, 3.4, "#9b7650", w=2.2)
    v.ellipse(0, 1.02, 12, 2.8, "#e3cfa0", w=1.0)
    for k in range(7):
        a = v.p(-2 + k * 0.6, 1.03, 10.2 + (k % 3))
        b = v.p(-1.4 + k * 0.5, 1.03, 12.8 - (k % 2))
        v.line([a, b], stroke=PATROL if k % 3 == 0 else INK_SOFT, w=1.0, amp=1.0, twice=False)
    for k in range(10):
        a = k / 10 * math.tau
        x, z = math.cos(a) * 4.0, 12 + math.sin(a) * 4.0
        if z <= 12:
            v.box(x - 0.3, x + 0.3, 0, 1.15, z - 0.2, z + 0.2, fill="#8f6a46")
    for z in (19, 13, 7):
        for x in (-7.5, 7.5):
            v.column(x, z, H, 0.5)
    cx, cy = v.p(0, 6.2, 12)
    v.emit(f'<line x1="{cx:.1f}" y1="{v.p(0, H, 12)[1]:.1f}" x2="{cx:.1f}" y2="{cy:.1f}" stroke="{INK}" stroke-width="1"/>')
    v.ellipse(0, 6.2, 12, 1.6, "none", w=1.6)
    v.glow(0, 6.0, 12, 160)
    v.figure(0.4, 16.8, 2.0, "#4a1a14")
    v.done("view_2_war", "LEVEL 1", "The War Council",
           ["The round table and its campaign map; the War Governor",
            "waits behind it. Weapon racks and banners line the walls."])


def law_floor():
    v = View(204, eye=3.2)
    W, H = 10, 11
    v.room(W, H, 2, 28, back="#c2a982")
    v.floor_tiles(W, 2, 28, 2.0)
    # tall windows on both walls
    for z in (8, 14, 20):
        for side in (-1, 1):
            v.quad([(side * 9.98, 3.5, z - 1), (side * 9.98, 3.5, z + 1), (side * 9.98, 8.5, z + 1), (side * 9.98, 8.5, z - 1)], "#e9dbb8", w=1.6)
            v.seg((side * 9.98, 3.5, z), (side * 9.98, 8.5, z), w=0.8)
    # the judge's bench, high at the back, and the seat behind it
    v.box(-5.5, 5.5, 0, 3.2, 23, 25.5, fill="#7e5a3a", top="#9b7650")
    v.box(-1.2, 1.2, 3.2, 7.4, 25.5, 26.2, fill="#5e4028")
    v.arch_across(-1.2, 1.2, 25.5, 7.4, w=1.6, fill="#5e4028")
    # scales of justice on the back wall
    sx, sy = v.p(0, 9.2, 27.9)
    v.emit(f'<g stroke="{GOLD}" stroke-width="2.4" fill="none"><line x1="{sx:.1f}" y1="{sy - 34:.1f}" x2="{sx:.1f}" y2="{sy + 30:.1f}"/>'
           f'<line x1="{sx - 52:.1f}" y1="{sy - 22:.1f}" x2="{sx + 52:.1f}" y2="{sy - 22:.1f}"/>'
           f'<path d="M{sx - 66:.1f},{sy + 6:.1f} q14,16 28,0 M{sx + 38:.1f},{sy + 6:.1f} q14,16 28,0"/>'
           f'<path d="M{sx - 52:.1f},{sy - 22:.1f} L{sx - 66:.1f},{sy + 6:.1f} M{sx - 52:.1f},{sy - 22:.1f} L{sx - 38:.1f},{sy + 6:.1f} '
           f'M{sx + 52:.1f},{sy - 22:.1f} L{sx + 38:.1f},{sy + 6:.1f} M{sx + 52:.1f},{sy - 22:.1f} L{sx + 66:.1f},{sy + 6:.1f}"/></g>')
    # rows of benches with an aisle
    for z in range(20, 8, -2):
        for x0, x1 in ((-8.5, -1.5), (1.5, 8.5)):
            v.box(x0, x1, 0, 1.1, z + 0.5, z + 0.6, fill="#7e5a3a")
            v.box(x0, x1, 0, 0.5, z, z + 0.55, fill="#8f6a46")
    v.figure(0, 23.0, 2.0, "#2a1d12", y0=3.2)
    v.glow(0, 6, 24, 140, "#f3dc9a")
    v.done("view_3_law", "LEVEL 2", "The Courtroom",
           ["The governor judges from the high bench under the scales;",
            "rows of benches, tall windows, the Archives through the left door."])


def magic_floor():
    v = View(205)
    v.emit(f'<rect x="60" y="60" width="1480" height="980" fill="#262b45"/>')
    # the dome: a starry half-sphere behind and above
    for k in range(260):
        x, y = v.rng.uniform(60, 1540), v.rng.uniform(60, 620)
        v.emit(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{v.rng.uniform(0.6, 2.2):.1f}" fill="#efe2c4" opacity="{v.rng.uniform(0.4, 1):.2f}"/>')
    for k in range(9):
        a0 = math.pi + k * math.pi / 8
        pts = [(VX + math.cos(a0) * 900 * (1 - t), VY + 60 - math.sin(t * math.pi / 2) * 520) for t in [i / 20 for i in range(21)]]
        v.line(pts, stroke="#c9b37a", w=1.0, amp=0.6, twice=False, opacity=0.6)
    for r in (300, 520, 760):
        v.curve(lambda t, r=r: (math.cos(math.pi * t) * r / 40, EYE + 1 + math.sin(math.pi * t) * r / 90, 18), 40, w=0.9, stroke="#c9b37a", opacity=0.6)
    # the floor: a star mosaic
    v.quad([(-14, 0, 2), (14, 0, 2), (14, 0, 30), (-14, 0, 30)], "#3a3f5c", stroke="#c9b37a", w=1.0)
    v.ellipse(0, 0.01, 14, 9, "#2f3550", stroke="#c9b37a", w=1.6)
    v.ellipse(0, 0.01, 14, 5, "none", stroke="#c9b37a", w=1.0)
    for k in range(12):
        a = k / 12 * math.tau
        v.seg((math.cos(a) * 5, 0.01, 14 + math.sin(a) * 5), (math.cos(a) * 9, 0.01, 14 + math.sin(a) * 9), stroke="#c9b37a", w=0.8)
    # the great telescope
    base = [(-1.2, 0, 15), (1.2, 0, 15), (0.9, 2.2, 15), (-0.9, 2.2, 15)]
    v.quad(base, "#6b5238", stroke="#c9b37a", w=1.6)
    a, b = v.p(0, 2.4, 15), v.p(5, 11, 22)
    v.emit(f'<path d="M{a[0] - 18:.1f},{a[1]:.1f} L{b[0] - 30:.1f},{b[1]:.1f} L{b[0] + 26:.1f},{b[1] + 18:.1f} L{a[0] + 18:.1f},{a[1] + 6:.1f} Z" fill="#a87a1e" stroke="{INK}" stroke-width="2"/>')
    for t in (0.25, 0.5, 0.75):
        x0, y0 = a[0] - 18 + (b[0] - 30 - a[0] + 18) * t, a[1] + (b[1] - a[1]) * t
        x1, y1 = a[0] + 18 + (b[0] + 26 - a[0] - 18) * t, a[1] + 6 + (b[1] + 18 - a[1] - 6) * t
        v.emit(f'<line x1="{x0:.1f}" y1="{y0:.1f}" x2="{x1:.1f}" y2="{y1:.1f}" stroke="{INK}" stroke-width="2"/>')
    # violet crystals rising from the floor on both sides
    for x, z, h in ((-9, 10, 4.5), (-11, 18, 6), (-6.5, 22, 3), (8.5, 9, 5), (11, 17, 7), (6, 24, 3.5)):
        tip, l, r_ = v.p(x, h, z), v.p(x - h * 0.2, h * 0.55, z), v.p(x + h * 0.2, h * 0.55, z)
        bl, br, bot = v.p(x - h * 0.14, 0, z), v.p(x + h * 0.14, 0, z), v.p(x, 0, z)
        v.emit(f'<path d="M{tip[0]:.1f},{tip[1]:.1f} L{r_[0]:.1f},{r_[1]:.1f} L{br[0]:.1f},{br[1]:.1f} L{bl[0]:.1f},{bl[1]:.1f} L{l[0]:.1f},{l[1]:.1f} Z" fill="#b48bd6" stroke="#4b2a6e" stroke-width="2"/>'
               f'<path d="M{tip[0]:.1f},{tip[1]:.1f} L{bot[0]:.1f},{bot[1]:.1f}" stroke="#e3c9ff" stroke-width="1.2"/>')
        v.glow(x, h * 0.5, z, 120, "#b48bd6", 0.45)
    v.figure(-1.8, 13, 1.9, "#120f1f")
    v.glow(-1.8, 1.2, 13, 80, "#b48bd6", 0.6)
    v.done("view_4_magic", "LEVEL 3", "The Observatory",
           ["Under the painted dome, the great telescope; violet crystals",
            "grow from the floor. The Magic Governor stands on the star mosaic."])


def throne_floor():
    v = View(206)
    W, H = 9, 16
    v.room(W, H, 2, 62, back="#b89d74")
    v.floor_tiles(W, 2, 62, 2.4)
    v.quad([(-1.6, 0.01, 2), (1.6, 0.01, 2), (1.6, 0.01, 54), (-1.6, 0.01, 54)], "#a8473a", w=1.2)
    # the rose window behind the throne
    rx, ry = v.p(0, 10.5, 61.9)
    rr = F * 4.2 / 61.9
    v.emit(f'<circle cx="{rx:.1f}" cy="{ry:.1f}" r="{rr:.1f}" fill="#e9dbb8" stroke="{INK}" stroke-width="2.4"/>')
    for k in range(12):
        a = k * math.pi / 6
        v.emit(f'<line x1="{rx:.1f}" y1="{ry:.1f}" x2="{rx + math.cos(a) * rr:.1f}" y2="{ry + math.sin(a) * rr:.1f}" stroke="{INK}" stroke-width="1.2"/>')
    v.emit(f'<circle cx="{rx:.1f}" cy="{ry:.1f}" r="{rr * 0.35:.1f}" fill="#d9b85a" stroke="{INK}" stroke-width="1.6"/>')
    v.glow(0, 9, 61, 260, "#f3dc9a", 0.6)
    # the dais and the throne
    for i in range(6):
        z = 54 + i * 0.5
        v.box(-5 + i * 0.4, 5 - i * 0.4, i * 0.3, i * 0.3 + 0.3, z, z + 0.5, fill="#cdb48a", top="#dcc79c")
    v.box(-1.5, 1.5, 1.8, 3.0, 57.4, 58.6, fill="#a87a1e", top="#c99a3a")
    v.box(-1.3, 1.3, 3.0, 7.5, 58.4, 58.8, fill="#8f6418")
    v.arch_across(-1.3, 1.3, 58.4, 7.5, w=1.8, fill="#8f6418")
    v.figure(0, 57.8, 2.6, "#2a1d12")
    # the faint outline of a door behind the throne
    v.quad([(-0.8, 1.8, 61.95), (0.8, 1.8, 61.95), (0.8, 4.2, 61.95), (-0.8, 4.2, 61.95)], "none", stroke=PATROL, w=1.0, opacity=0.6)
    # columns, banners
    for z in range(50, 3, -6):
        for x in (-5.5, 5.5):
            v.column(x, z, 12, 0.7)
            v.banner(x + (1.05 if x < 0 else -1.05), 11.4, z - 0.02, 1.0, 4.2, PATROL)
        v.arch_across(-5.5, 5.5, z, 12, w=1.2)
    for x, z in ((-3.5, 30), (3.5, 30), (-3.5, 42), (3.5, 42), (-3, 52), (3, 52)):
        v.figure(x, z, 2.0, "#4a1a14")
    v.done("view_5_throne", "LEVEL 4", "The Throne Hall",
           ["Royal Guards line the carpet to the dais; Aurelian Vane on the",
            "throne under the rose window. Behind it: a door no one mentions."])


if __name__ == "__main__":
    cisterns()
    great_hall()
    war_floor()
    law_floor()
    magic_floor()
    throne_floor()
    print("views done")
