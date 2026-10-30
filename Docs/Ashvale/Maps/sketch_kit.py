"""Shared helpers for Ashvale's hand-drawn planning sheets: parchment, wobbly ink lines, labels, rendering.

Standard library only. Sheets are SVG; render() turns one into a PNG with headless Chrome.
"""
import math
import os
import random
import subprocess

INK = "#3b2a1a"
INK_SOFT = "#6b5238"
PAPER = "#efe2c4"
WATER = "#a9bcc0"
WATER_INK = "#4f6b78"
WALL = "#4a3626"
PATROL = "#9b2d1f"
GOLD = "#a87a1e"
VIOLET = "#7b4fa3"

CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"


class Sheet:
    def __init__(self, w=1600, h=1200, seed=1):
        self.w, self.h = w, h
        self.rng = random.Random(seed)
        self.out = []
        self.emit(f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">')
        self.emit(
            '<defs>'
            '<style>@import url("https://fonts.googleapis.com/css2?family=IM+Fell+English:ital@0;1&amp;family=IM+Fell+English+SC&amp;display=block");</style>'
            '<filter id="paper" x="0" y="0" width="100%" height="100%">'
            '<feTurbulence type="fractalNoise" baseFrequency="0.012" numOctaves="4" seed="3" result="n"/>'
            '<feColorMatrix in="n" type="matrix" values="0 0 0 0 0.93  0 0 0 0 0.86  0 0 0 0 0.70  0 0 0 -1.1 1.05" result="tint"/>'
            '<feTurbulence type="fractalNoise" baseFrequency="0.7" numOctaves="2" seed="8" result="g"/>'
            '<feColorMatrix in="g" type="matrix" values="0 0 0 0 0.35  0 0 0 0 0.25  0 0 0 0 0.12  0 0 0 0.18 -0.04" result="grain"/>'
            '<feMerge><feMergeNode in="tint"/><feMergeNode in="grain"/></feMerge></filter>'
            '<radialGradient id="vignette" cx="50%" cy="50%" r="72%">'
            '<stop offset="60%" stop-color="#7a5a32" stop-opacity="0"/><stop offset="100%" stop-color="#5a3f20" stop-opacity="0.55"/></radialGradient>'
            '<pattern id="hatch" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">'
            f'<line x1="0" y1="0" x2="0" y2="7" stroke="{INK_SOFT}" stroke-width="1" opacity="0.55"/></pattern>'
            '<pattern id="waves" width="40" height="18" patternUnits="userSpaceOnUse">'
            f'<path d="M4,10 q5,-5 10,0 t10,0" fill="none" stroke="{WATER_INK}" stroke-width="0.9" opacity="0.5"/></pattern>'
            '<pattern id="tiles" width="24" height="24" patternUnits="userSpaceOnUse">'
            f'<path d="M0,0 H24 V24" fill="none" stroke="{INK_SOFT}" stroke-width="0.5" opacity="0.35"/></pattern>'
            '</defs>')
        self.emit(f'<rect width="{w}" height="{h}" fill="#e9d9b4"/>')
        self.emit(f'<rect width="{w}" height="{h}" filter="url(#paper)" opacity="0.9"/>')

    # ------------------------------------------------------------ basics
    def emit(self, s):
        self.out.append(s)

    def jitter(self, pts, amp=1.2, closed=False, step=9.0):
        if closed:
            pts = list(pts) + [pts[0]]
        r = self.rng
        res = []
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step))
            for i in range(n):
                t = i / n
                res.append((x0 + (x1 - x0) * t + r.uniform(-amp, amp), y0 + (y1 - y0) * t + r.uniform(-amp, amp)))
        res.append((pts[-1][0] + r.uniform(-amp, amp), pts[-1][1] + r.uniform(-amp, amp)))
        return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in res) + (" Z" if closed else "")

    def line(self, pts, stroke=INK, w=1.6, amp=1.0, closed=False, fill="none", dash=None, twice=True, opacity=1.0):
        da = f' stroke-dasharray="{dash}"' if dash else ""
        self.emit(f'<path d="{self.jitter(pts, amp, closed)}" fill="{fill}" stroke="{stroke}" stroke-width="{w}" '
                  f'stroke-linecap="round" stroke-linejoin="round" opacity="{opacity}"{da}/>')
        if twice and not dash:
            self.emit(f'<path d="{self.jitter(pts, amp * 1.2, closed)}" fill="none" stroke="{stroke}" '
                      f'stroke-width="{w * 0.45:.2f}" stroke-linecap="round" opacity="{0.55 * opacity:.2f}"/>')

    def poly_fill(self, pts, fill, opacity=1.0, amp=0.6):
        self.emit(f'<path d="{self.jitter(pts, amp, True)}" fill="{fill}" opacity="{opacity}"/>')

    def label(self, x, y, text, size=16, style="italic", anchor="middle", color=INK, rot=0, sc=False, weight="normal", spacing=0, halo=True):
        fam = "'IM Fell English SC'" if sc else "'IM Fell English'"
        text = text.replace("&", "&amp;")
        tr = f' transform="rotate({rot} {x:.1f} {y:.1f})"' if rot else ""
        hl = f' stroke="{PAPER}" stroke-width="3.5" paint-order="stroke"' if halo else ""
        self.emit(f'<text x="{x:.1f}" y="{y:.1f}" font-family="{fam}, \'Palatino Linotype\', Georgia, serif" font-size="{size}" '
                  f'font-style="{style}" font-weight="{weight}" letter-spacing="{spacing}" text-anchor="{anchor}" fill="{color}"{hl}{tr}>{text}</text>')

    def note(self, x, y, lines, size=14, color=INK_SOFT, gap=19, anchor="start"):
        for i, t in enumerate(lines):
            self.label(x, y + i * gap, t, size, anchor=anchor, color=color)

    # ------------------------------------------------------------ plan symbols
    def column(self, x, y, r=6):
        self.line(circle(x, y, r, 12), w=1.2, amp=0.3, closed=True, fill="#8f7558", twice=False)

    def stairs(self, x, y, w, h, steps=8, up=True, vertical=True, text=None):
        self.line(rect(x, y, w, h), w=1.6, amp=0.4, closed=True, fill="#e3d2aa")
        for i in range(1, steps):
            if vertical:
                yy = y - h / 2 + h * i / steps
                self.line([(x - w / 2, yy), (x + w / 2, yy)], w=0.8, amp=0.2, twice=False)
            else:
                xx = x - w / 2 + w * i / steps
                self.line([(xx, y - h / 2), (xx, y + h / 2)], w=0.8, amp=0.2, twice=False)
        if vertical:
            a, b = (x, y + h / 2 - 6), (x, y - h / 2 + 6)
        else:
            a, b = (x - w / 2 + 6, y), (x + w / 2 - 6, y)
        if not up:
            a, b = b, a
        self.arrow(a, b, INK)
        if text:
            self.label(x, y + h / 2 + 18 if vertical else y + h / 2 + 16, text, 13)

    def arrow(self, a, b, color=INK, w=1.6):
        self.line([a, b], stroke=color, w=w, amp=0.3, twice=False)
        ang = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
        self.emit(f'<path d="M-8,-5 L2,0 L-8,5" fill="none" stroke="{color}" stroke-width="{w + 0.4}" '
                  f'transform="translate({b[0]:.1f},{b[1]:.1f}) rotate({ang:.1f})"/>')

    def door(self, x, y, horizontal=True, size=26):
        """A gap in a wall with a door leaf swing."""
        if horizontal:
            self.emit(f'<rect x="{x - size / 2:.1f}" y="{y - 6:.1f}" width="{size}" height="12" fill="#e3d2aa"/>')
            self.emit(f'<path d="M{x - size / 2:.1f},{y:.1f} A{size},{size} 0 0 1 {x + size / 2:.1f},{y - size * 0.86:.1f}" '
                      f'fill="none" stroke="{INK_SOFT}" stroke-width="0.8" stroke-dasharray="3 3"/>')
            self.line([(x - size / 2, y), (x + size / 2, y - size * 0.86)], w=1.2, amp=0.2, twice=False)
        else:
            self.emit(f'<rect x="{x - 6:.1f}" y="{y - size / 2:.1f}" width="12" height="{size}" fill="#e3d2aa"/>')
            self.line([(x, y - size / 2), (x + size * 0.86, y + size / 2)], w=1.2, amp=0.2, twice=False)

    def secret_door(self, x, y, horizontal=True, size=24):
        if horizontal:
            self.emit(f'<rect x="{x - size / 2:.1f}" y="{y - 6:.1f}" width="{size}" height="12" fill="#e3d2aa"/>')
            self.line([(x - size / 2, y), (x + size / 2, y)], stroke=PATROL, w=2.2, amp=0.2, dash="4 3", twice=False)
        else:
            self.emit(f'<rect x="{x - 6:.1f}" y="{y - size / 2:.1f}" width="12" height="{size}" fill="#e3d2aa"/>')
            self.line([(x, y - size / 2), (x, y + size / 2)], stroke=PATROL, w=2.2, amp=0.2, dash="4 3", twice=False)
        self.label(x, y - 12, "S", 13, color=PATROL, style="normal", sc=True)

    def guard_post(self, x, y):
        self.emit(f'<path d="M{x:.1f},{y - 7:.1f} L{x + 6.5:.1f},{y + 5:.1f} L{x - 6.5:.1f},{y + 5:.1f} Z" '
                  f'fill="{PATROL}" stroke="{INK}" stroke-width="0.8"/>')

    def boss(self, x, y, text, color=PATROL, r=16):
        """A circled skull-ish mark for a boss or lieutenant fight."""
        self.line(circle(x, y, r, 20), stroke=color, w=2.2, amp=0.5, closed=True, fill=PAPER, twice=False)
        self.line(circle(x, y, r + 5, 24), stroke=color, w=0.8, amp=0.5, closed=True, twice=False, dash="3 3")
        self.emit(f'<circle cx="{x - 4:.1f}" cy="{y - 2:.1f}" r="2.6" fill="{color}"/><circle cx="{x + 4:.1f}" cy="{y - 2:.1f}" r="2.6" fill="{color}"/>'
                  f'<path d="M{x - 5:.1f},{y + 6:.1f} h10" stroke="{color}" stroke-width="1.6"/>')
        if text:
            self.label(x, y + r + 22, text, 14, color=color, sc=True, style="normal")

    def patrol(self, pts, closed=False, arrows=3):
        pts = list(pts) + ([pts[0]] if closed else [])
        self.line(pts, stroke=PATROL, w=1.8, amp=0.4, dash="7 6", twice=False, opacity=0.85)
        total = len(pts) - 1
        for k in range(arrows):
            i = int((k + 0.5) * total / arrows)
            (x0, y0), (x1, y1) = pts[i], pts[min(i + 1, total)]
            a = math.degrees(math.atan2(y1 - y0, x1 - x0))
            self.emit(f'<path d="M-6,-4 L3,0 L-6,4" fill="none" stroke="{PATROL}" stroke-width="2" '
                      f'transform="translate({x0:.1f},{y0:.1f}) rotate({a:.1f})"/>')

    def route(self, pts):
        """The player's intended path through a floor."""
        self.line(pts, stroke=GOLD, w=3.0, amp=0.6, dash="1 8", twice=False)
        self.emit(f'<circle cx="{pts[0][0]:.1f}" cy="{pts[0][1]:.1f}" r="5" fill="{GOLD}"/>')
        a, b = pts[-2], pts[-1]
        self.arrow(a, b, GOLD, 2.2)

    def hatch_ellipse(self, cx, cy, rx, ry, n=10, color=INK_SOFT):
        for i in range(1, n):
            t = -1 + 2 * i / n
            dx = rx * math.sqrt(max(0, 1 - t * t))
            self.line([(cx - dx, cy + t * ry), (cx + dx, cy + t * ry)], stroke=color, w=0.6, amp=0.3, twice=False, opacity=0.6)

    # ------------------------------------------------------------ frame furniture
    def cartouche(self, title, subtitle, x=40, y=34, w=560, h=98):
        self.line(rect(x + w / 2, y + h / 2, w, h), w=2.0, amp=0.8, closed=True, fill=PAPER)
        self.line(rect(x + w / 2, y + h / 2, w - 16, h - 16), w=0.8, amp=0.5, closed=True, twice=False)
        self.label(x + w / 2, y + 52, title, 30, style="normal", sc=True, spacing=3, weight="bold")
        self.label(x + w / 2, y + 80, subtitle, 16)

    def legend(self, x, y, rows, w=330, title="LEGEND"):
        h = 52 + len(rows) * 30
        self.line(rect(x + w / 2, y + h / 2, w, h), w=1.8, amp=0.8, closed=True, fill=PAPER)
        self.label(x + w / 2, y + 30, title, 18, style="normal", sc=True, spacing=3)
        for i, (draw, text) in enumerate(rows):
            yy = y + 62 + i * 30
            draw(self, x + 34, yy)
            self.label(x + 64, yy + 5, text, 14, anchor="start")

    def compass(self, x, y, r=46):
        self.line(circle(x, y, r, 40), w=1.1, amp=0.4, closed=True, twice=False)
        for ang, ln, fill in ((0, r + 14, INK), (90, r - 4, PAPER), (180, r - 4, PAPER), (270, r - 4, PAPER)):
            a = math.radians(ang - 90)
            tip = (x + math.cos(a) * ln, y + math.sin(a) * ln)
            l = (x + math.cos(a - 1.3) * 8, y + math.sin(a - 1.3) * 8)
            rr = (x + math.cos(a + 1.3) * 8, y + math.sin(a + 1.3) * 8)
            self.emit(f'<path d="M{l[0]:.1f},{l[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f} L{rr[0]:.1f},{rr[1]:.1f} Z" fill="{fill}" stroke="{INK}" stroke-width="1"/>')
        self.label(x, y - r - 22, "N", 20, style="normal", sc=True, weight="bold")

    def scale_bar(self, x, y, px_per_m, metres=20, step=5):
        n = metres // step
        for k in range(n):
            self.emit(f'<rect x="{x + k * step * px_per_m:.1f}" y="{y:.1f}" width="{step * px_per_m:.1f}" height="7" '
                      f'fill="{INK if k % 2 == 0 else PAPER}" stroke="{INK}" stroke-width="1"/>')
        self.label(x, y - 8, "0", 13)
        self.label(x + metres * px_per_m, y - 8, f"{metres} m", 13)

    def finish(self, path):
        w, h = self.w, self.h
        self.emit(f'<rect width="{w}" height="{h}" fill="url(#vignette)"/>')
        self.line(rect(w / 2, h / 2, w - 28, h - 28), w=3.0, amp=1.0, closed=True)
        self.line(rect(w / 2, h / 2, w - 48, h - 48), w=1.0, amp=0.8, closed=True, twice=False)
        self.emit('</svg>')
        with open(path, "w", encoding="utf-8") as f:
            f.write("\n".join(self.out))
        render(path, w, h)


def render(svg_path, w, h):
    png = os.path.splitext(svg_path)[0] + ".png"
    url = "file:///" + os.path.abspath(svg_path).replace("\\", "/")
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--virtual-time-budget=8000",
                    f"--window-size={w},{h}", f"--screenshot={os.path.abspath(png)}", url],
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False)
    return png


def circle(cx, cy, r, n=48, a0=0.0, a1=math.tau):
    return [(cx + math.cos(a0 + (a1 - a0) * i / n) * r, cy + math.sin(a0 + (a1 - a0) * i / n) * r) for i in range(n + 1)]


def rect(cx, cy, w, h):
    return [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)]
