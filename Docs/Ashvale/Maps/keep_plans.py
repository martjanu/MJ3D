"""Hand-drawn floor plans of the Keep (Chapter XII planning), one sheet per level.

Writes Keep/plan_<n>_<name>.svg + .png next to this file. The keep is the eight-pointed star in the
centre of the Capital's island: a round core (48 m across) with eight bastions. North is up.
"""
import math
import os

from sketch_kit import (Sheet, circle, rect, INK, INK_SOFT, PAPER, WATER, WATER_INK, WALL, PATROL, GOLD, VIOLET)

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "Keep")
os.makedirs(OUT, exist_ok=True)

CX, CY = 700, 630
R = 330                 # the core's wall
STAR_IN, STAR_OUT = 372, 515
PX_PER_M = 2 * R / 48   # the core is 48 m across


def P(x, y):
    return CX + x, CY + y


def polar(r, deg):
    a = math.radians(deg - 90)
    return CX + math.cos(a) * r, CY + math.sin(a) * r


def star():
    pts = []
    for i in range(16):
        pts.append(polar(STAR_OUT if i % 2 == 0 else STAR_IN, i * 22.5))
    return pts


def base(s, level, title, subtitle):
    """Outer star wall, bastions, core wall and the furniture common to every sheet."""
    s.cartouche(f"THE KEEP · {level}", title)
    s.label(320, 162, subtitle, 15, color=INK_SOFT)
    # outer wall (thick) with a hatched wall body
    outer = star()
    s.poly_fill(outer, "#d6c19a")
    s.line(outer, stroke=WALL, w=3.0, amp=0.7, closed=True)
    inner_star = [(CX + (x - CX) * 0.94, CY + (y - CY) * 0.94) for x, y in outer]
    s.emit(f'<path d="{s.jitter(outer, 0.5, True)} {s.jitter(inner_star[::-1], 0.5, True)}" fill="url(#hatch)" fill-rule="evenodd"/>')
    s.line(inner_star, stroke=WALL, w=1.4, amp=0.5, closed=True, twice=False)
    # bastion dividing walls run from each inner star vertex to the core wall
    for i in range(8):
        ang = i * 45 + 22.5
        s.line([polar(R, ang), polar(STAR_IN * 0.95, ang)], stroke=WALL, w=3.0, amp=0.5)
    s.emit(f'<clipPath id="core"><circle cx="{CX}" cy="{CY}" r="{R - 2}"/></clipPath>')


def core_wall(s):
    s.line(circle(CX, CY, R, 120), stroke=WALL, w=5.0, amp=0.6, closed=True)
    s.line(circle(CX, CY, R - 9, 120), stroke=WALL, w=1.0, amp=0.5, closed=True, twice=False)


def rooms(s, spec):
    """spec: (x0, y0, x1, y1, fill). Fills and walls are clipped to the round core."""
    s.emit('<g clip-path="url(#core)">')
    s.emit(f'<circle cx="{CX}" cy="{CY}" r="{R}" fill="#dcc8a0"/>')
    for x0, y0, x1, y1, fill in spec:
        pts = [P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1)]
        s.poly_fill(pts, fill, amp=0.3)
        s.emit(f'<path d="{s.jitter(pts, 0.3, True)}" fill="url(#tiles)"/>')
    for x0, y0, x1, y1, fill in spec:
        s.line([P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1)], stroke=WALL, w=3.2, amp=0.5, closed=True)
    s.emit('</g>')


def bastion_door(s, deg):
    x, y = polar(R, deg)
    s.emit(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="13" fill="#e3d2aa"/>')
    s.line(circle(x, y, 13, 14), stroke=INK_SOFT, w=0.8, amp=0.2, closed=True, twice=False, dash="3 3")


def bastion_label(s, deg, text, size=14, r=430):
    x, y = polar(r, deg)
    s.label(x, y, text, size)


def L(s, x, y, text, size=15, **kw):
    s.label(CX + x, CY + y, text, size, **kw)


def standard_legend(s, extra=()):
    rows = [
        (lambda sh, x, y: sh.line([(x - 18, y), (x + 18, y)], stroke=WALL, w=4, amp=0.2, twice=False), "Wall"),
        (lambda sh, x, y: sh.door(x, y + 4, True, 22), "Door"),
        (lambda sh, x, y: sh.secret_door(x, y + 4, True, 22), "Secret door"),
        (lambda sh, x, y: sh.stairs(x, y, 30, 18, 5, True, False), "Stairs (arrow = up)"),
        (lambda sh, x, y: sh.column(x, y, 6), "Column"),
        (lambda sh, x, y: sh.guard_post(x, y), "Guard post"),
        (lambda sh, x, y: sh.patrol([(x - 18, y), (x + 18, y)], arrows=1), "Patrol route"),
        (lambda sh, x, y: sh.route([(x - 18, y), (x + 16, y)]), "The player's way"),
        (lambda sh, x, y: sh.boss(x, y, None, r=10), "Boss / lieutenant fight"),
    ] + list(extra)
    s.legend(1240, 230, rows)


def notes(s, lines, y=None):
    y = y or 230 + 52 + 30 * 9 + 60
    s.line(rect(1405, y + len(lines) * 10 + 10, 330, len(lines) * 21 + 44), w=1.4, amp=0.6, closed=True, fill=PAPER)
    s.label(1405, y + 24, "NOTES", 16, style="normal", sc=True, spacing=3)
    s.note(1256, y + 50, lines, 14, gap=21)


def finish(s, name):
    s.compass(1480, 120)
    s.scale_bar(60, 1140, PX_PER_M, 20, 5)
    s.finish(os.path.join(OUT, name + ".svg"))


# =================================================================== level -1: the cisterns
def cisterns():
    s = Sheet(seed=101)
    base(s, "LEVEL −1", "The Cisterns", "Water under the keep, fed from the lake")
    s.emit('<g clip-path="url(#core)">')
    s.emit(f'<circle cx="{CX}" cy="{CY}" r="{R}" fill="{WATER}"/>')
    s.emit(f'<circle cx="{CX}" cy="{CY}" r="{R}" fill="url(#waves)"/>')
    s.emit('</g>')
    # walkways: a ring and a cross
    ring_o, ring_i = circle(CX, CY, 286, 90), circle(CX, CY, 252, 90)
    s.emit(f'<path d="{s.jitter(ring_o, 0.5, True)} {s.jitter(ring_i[::-1], 0.5, True)}" fill="#d9c49a" fill-rule="evenodd"/>')
    s.line(ring_o, w=1.4, amp=0.5, closed=True, twice=False)
    s.line(ring_i, w=1.4, amp=0.5, closed=True, twice=False)
    for pts in ([P(-18, -252), P(18, -252), P(18, 252), P(-18, 252)], [P(-252, -18), P(252, -18), P(252, 18), P(-252, 18)]):
        s.poly_fill(pts, "#d9c49a")
        s.line(pts, w=1.4, amp=0.4, closed=True, twice=False)
    s.line(circle(CX, CY, 40, 30), w=1.4, amp=0.4, closed=True, fill="#cdb48a", twice=False)
    s.emit(f'<circle cx="{CX}" cy="{CY}" r="14" fill="{WATER}" stroke="{INK}" stroke-width="1.2"/>')
    L(s, 0, 66, "the great well", 13, color=WATER_INK)
    # pillar grid in the water
    for gx in range(-264, 265, 66):
        for gy in range(-264, 265, 66):
            d = math.hypot(gx, gy)
            if d < 236 and abs(gx) > 30 and abs(gy) > 30 and d > 60:
                s.column(CX + gx, CY + gy, 7)
    core_wall(s)
    # bastions: the lake inlet (SW), the sluice room (N), the stair up (E)
    for deg in range(0, 360, 45):
        if deg not in (0, 90, 225):
            x, y = polar(440, deg)
            s.label(x, y, "flooded", 13, color=WATER_INK)
    # the inlet canal through the SW bastion
    a0, a1 = polar(R - 10, 225), polar(STAR_OUT + 20, 225)
    s.emit(f'<path d="{s.jitter([a0, a1], 0.5)}" stroke="{WATER}" stroke-width="44" fill="none"/>')
    s.line([polar(R - 10, 221), polar(STAR_OUT, 221.5)], w=1.4, amp=0.4, twice=False)
    s.line([polar(R - 10, 229), polar(STAR_OUT, 228.5)], w=1.4, amp=0.4, twice=False)
    gx, gy = polar(STAR_IN + 30, 225)
    for k in range(-3, 4):
        x0, y0 = polar(STAR_IN + 30, 225 + k * 1.3)
        s.emit(f'<circle cx="{x0:.1f}" cy="{y0:.1f}" r="2.5" fill="{INK}"/>')
    s.label(gx - 70, gy + 30, "iron grate", 13, color=PATROL)
    bastion_label(s, 225, "Lake Inlet", 16, r=455)
    bastion_door(s, 225)
    # sluice room (N)
    sx, sy = polar(430, 0)
    s.line(circle(sx, sy + 10, 20, 16), w=1.6, amp=0.3, closed=True, fill="#b89a74")
    for k in range(6):
        a = k * math.pi / 3
        s.line([(sx, sy + 10), (sx + math.cos(a) * 20, sy + 10 + math.sin(a) * 20)], w=1.0, amp=0.2, twice=False)
    s.label(sx, sy - 22, "Sluice Room", 15)
    bastion_door(s, 0)
    s.guard_post(sx + 34, sy + 30)
    # stair up (E bastion) to the kitchens
    ex, ey = polar(440, 90)
    s.stairs(ex, ey, 70, 40, 8, up=True, vertical=False, text="up to the Kitchens")
    bastion_door(s, 90)
    s.guard_post(ex - 70, ey - 26)
    # patrols and the way
    s.patrol(circle(CX, CY, 269, 60), closed=True, arrows=6)
    s.route([polar(STAR_OUT + 10, 225), polar(300, 225), polar(269, 225), polar(269, 250), polar(269, 270),
             P(-200, 0), P(-60, 0), P(0, -40), P(60, 0), P(200, 0), polar(269, 90), (ex - 40, ey)])
    standard_legend(s)
    notes(s, ["A quiet way in: the boat slips",
              "under the island to the inlet.",
              "Cut the grate, then wade and",
              "climb to the walkways.",
              "Few guards; the danger is being",
              "heard (echo) or seen by lamps.",
              "The sluice can flood the walkways."])
    finish(s, "plan_0_cisterns")


# =================================================================== level 0: the great hall
def great_hall():
    s = Sheet(seed=102)
    base(s, "LEVEL 0", "The Great Hall", "The way in from the Golden Gate's avenue")
    rooms(s, [
        (-120, -200, 120, 200, "#e2cfa6"),     # great hall
        (-120, -330, 120, -200, "#d4bf95"),    # grand staircase
        (-80, 200, 80, 330, "#d4bf95"),        # vestibule
        (-330, -120, -120, 120, "#d8c39b"),    # guard hall
        (120, -120, 330, 120, "#d8c39b"),      # kitchens
        (-330, -330, -120, -120, "#cfb98f"),   # guard quarters
        (120, -330, 330, -120, "#cfb98f"),     # stores
        (-330, 120, -80, 330, "#cfb98f"),      # armoury
        (80, 120, 330, 330, "#cfb98f"),        # servants' hall
    ])
    # columns down the great hall, banners
    for y in range(-170, 190, 52):
        s.column(*P(-78, y), 8)
        s.column(*P(78, y), 8)
    s.emit(f'<rect x="{CX - 16}" y="{CY - 196}" width="32" height="392" fill="#9b2d1f" opacity="0.45"/>')
    # grand staircase
    s.stairs(*P(0, -262), 150, 90, 10, up=True, vertical=True)
    L(s, 0, -300, "Grand Staircase", 15)
    # kitchens: hearth, tables, the well stair down
    s.line([P(250, -110), P(320, -110), P(320, -70), P(250, -70)], w=1.4, amp=0.4, closed=True, fill="#a97b52")
    s.emit(f'<path d="M{CX + 275},{CY - 80} q6,-14 0,-24 q10,10 6,24" fill="#d06a2c"/>')
    for ty in (-30, 30):
        s.line([P(150, ty - 10), P(240, ty - 10), P(240, ty + 10), P(150, ty + 10)], w=1.2, amp=0.3, closed=True, fill="#b89068", twice=False)
    # guard hall: table, racks
    s.line([P(-280, -20), P(-170, -20), P(-170, 20), P(-280, 20)], w=1.2, amp=0.3, closed=True, fill="#b89068", twice=False)
    for k in range(5):
        s.line([P(-320, -100 + k * 14), P(-300, -100 + k * 14)], w=2, amp=0.2, twice=False)
    # doors
    for x, y, h in ((0, 330, True), (0, 200, True), (0, -200, True), (-120, 0, False), (120, 0, False),
                    (-225, -120, True), (225, -120, True), (-200, 120, True), (200, 120, True)):
        s.door(*P(x, y), h, 30 if (x, y) == (0, 330) else 26)
    # the south bastion is the porch with the great doors
    px, py = polar(430, 180)
    s.line([(px - 46, py - 70), (px + 46, py - 70)], w=1.0, amp=0.3, twice=False)
    s.label(px, py + 4, "Great Doors", 16)
    s.label(px, py + 24, "(from the Golden Gate)", 13, color=INK_SOFT)
    for deg in (180, 90, 270, 0):
        bastion_door(s, deg)
    # east bastion: stairs down to the cisterns
    ex, ey = polar(440, 90)
    s.stairs(ex, ey, 70, 40, 8, up=False, vertical=False, text="down to the Cisterns")
    bastion_label(s, 270, "Gatehouse Tower", 14)
    bastion_label(s, 0, "Bell Tower", 14)
    for deg in (45, 135, 225, 315):
        bastion_label(s, deg, "watch tower", 13)
    core_wall(s)
    # labels
    L(s, 0, -150, "THE GREAT HALL", 19, style="normal", sc=True, spacing=2)
    L(s, 0, 270, "Vestibule", 15)
    L(s, -225, 60, "Guard Hall", 16)
    L(s, 225, 60, "Kitchens", 16)
    L(s, -220, -230, "Guards' Quarters", 14)
    L(s, 220, -230, "Stores", 15)
    L(s, -200, 230, "Armoury", 15)
    L(s, 205, 230, "Servants' Hall", 14)
    # guards
    for x, y in ((-40, 230), (40, 230), (-100, -180), (100, -180), (-160, 0), (160, 0), (-60, -230), (60, -230)):
        s.guard_post(*P(x, y))
    s.patrol([P(-50, 170), P(-50, -170), P(50, -170), P(50, 170)], closed=True, arrows=4)
    s.patrol([P(-300, -90), P(-140, -90), P(-140, 90), P(-300, 90)], closed=True, arrows=2)
    # the way: in from the kitchens (cistern route) or through the great doors
    s.route([polar(STAR_OUT, 180), P(0, 300), P(0, 120), P(0, -150), P(0, -240)])
    s.route([(ex - 40, ey), P(260, 20), P(130, 0), P(30, -60), P(0, -230)])
    standard_legend(s)
    notes(s, ["Two ways in: the Great Doors",
              "(loud, a fight in the hall), or",
              "up from the cisterns into the",
              "Kitchens (quiet).",
              "The Grand Staircase leads to",
              "Level 1. The hall is the",
              "biggest open fight space."])
    finish(s, "plan_1_great_hall")


# =================================================================== level 1: war
def war_floor():
    s = Sheet(seed=103)
    base(s, "LEVEL 1", "The War Governor's Floor", "War council, banners, weapons")
    rooms(s, [
        (-120, -330, 120, -170, "#d4bf95"),    # landing
        (-330, -150, -130, 150, "#e2cfa6"),    # hall of banners
        (130, -150, 330, 0, "#d8c39b"),        # map room
        (130, 0, 330, 150, "#cfb98f"),         # officers
        (-130, 130, 130, 330, "#d8c39b"),      # weapons hall
        (-330, -330, -120, -150, "#cfb98f"),   # elite barracks
        (120, -330, 330, -150, "#cfb98f"),     # trophy hall
        (-330, 150, -130, 330, "#cfb98f"),     # armoury store
        (130, 150, 330, 330, "#cfb98f"),       # smithy
    ])
    # the war council: a round chamber inside the square middle
    s.emit('<g clip-path="url(#core)">')
    s.line(circle(CX, CY, 125, 60), stroke=WALL, w=3.4, amp=0.5, closed=True, fill="#e8d6ad")
    s.line(circle(CX, CY, 52, 40), w=1.6, amp=0.4, closed=True, fill="#b89068")
    s.line(circle(CX, CY, 40, 40), w=0.7, amp=0.4, closed=True, twice=False)
    for k in range(8):
        x, y = polar(70, k * 45 + 22.5)
        s.line(rect(x, y, 14, 14), w=1, amp=0.2, closed=True, fill="#a98260", twice=False)
    s.emit('</g>')
    s.stairs(*P(0, -262), 150, 90, 10, up=False, vertical=True)
    L(s, 0, -300, "Landing (from the Great Hall)", 14)
    # banners in the hall of banners, dueling ring
    for y in range(-130, 140, 40):
        s.line([P(-322, y), P(-310, y)], stroke=PATROL, w=6, amp=0.2, twice=False)
    s.line(circle(*P(-230, 0), 60, 40), stroke=INK_SOFT, w=1.0, amp=0.4, closed=True, dash="4 4", twice=False)
    # weapon racks
    for x in range(-110, 111, 30):
        s.line([P(x, 310), P(x + 18, 310)], w=2.4, amp=0.2, twice=False)
        s.line([P(x, 150), P(x + 18, 150)], w=2.4, amp=0.2, twice=False)
    # map table in the map room
    s.line([P(180, -110), P(290, -110), P(290, -40), P(180, -40)], w=1.4, amp=0.3, closed=True, fill="#c8ad80")
    # doors
    for x, y, h in ((0, -170, True), (-130, -100, False), (-125, 0, False), (125, 0, False), (0, 125, True),
                    (0, 330, True), (130, -75, False), (130, 75, False), (-220, -150, True), (220, -150, True),
                    (-230, 150, True), (230, 150, True)):
        s.door(*P(x, y), h)
    for deg in (0, 180):
        bastion_door(s, deg)
    sx, sy = polar(440, 180)
    s.stairs(sx, sy, 50, 74, 9, up=True, vertical=True)
    s.label(sx + 80, sy, "up to Level 2", 13)
    core_wall(s)
    L(s, -230, -110, "Hall of Banners", 16)
    L(s, 0, -80, "WAR COUNCIL", 15, style="normal", sc=True, spacing=2)
    L(s, 230, -125, "Map Room", 15)
    L(s, 230, 30, "Officers' Rooms", 14)
    L(s, 0, 290, "Weapons Hall", 16)
    L(s, -225, -240, "Elite Barracks", 14)
    L(s, 225, -240, "Trophy Hall", 15)
    L(s, -230, 240, "Armoury Store", 14)
    L(s, 230, 240, "Smithy", 15)
    s.boss(*P(-230, 30), "Champion Knight")
    s.boss(*P(0, 0), "")
    L(s, 0, 100, "THE WAR GOVERNOR", 14, color=PATROL, style="normal", sc=True)
    for x, y in ((-60, -200), (60, -200), (-150, -60), (150, -60), (-50, 160), (50, 160), (-90, 290), (90, 290)):
        s.guard_post(*P(x, y))
    s.patrol([P(-100, 200), P(100, 200), P(100, 280), P(-100, 280)], closed=True, arrows=2)
    s.route([P(0, -230), P(0, -190), P(-90, -150), P(-160, -100), P(-200, -40), P(-150, 0), P(-90, 0), P(0, 60),
             P(0, 170), P(0, 300), (sx, sy + 20)])
    standard_legend(s)
    notes(s, ["Lieutenant first: the Champion",
              "Knight's duel in the Hall of",
              "Banners. Then the War Governor",
              "at the council table (the table",
              "is cover; the governor calls the",
              "Elite Barracks for help).",
              "Stairs up in the south bastion."])
    finish(s, "plan_2_war")


# =================================================================== level 2: treasury and law
def law_floor():
    s = Sheet(seed=104)
    base(s, "LEVEL 2", "The Treasury & Law Governor's Floor", "Courtroom, archives, the vault")
    rooms(s, [
        (-130, 140, 130, 330, "#d4bf95"),      # hall of petitions
        (-330, 140, -130, 330, "#cbb38b"),     # interrogation
        (-330, -150, -140, 140, "#d8c39b"),    # archives
        (-140, -170, 140, 140, "#e2cfa6"),     # courtroom
        (140, -150, 330, 140, "#cdb58d"),      # vault
        (130, 140, 330, 330, "#cfb98f"),       # counting house
        (-330, -330, -120, -150, "#cfb98f"),   # records
        (-120, -330, 120, -170, "#d4bf95"),    # chambers / stair
        (120, -330, 330, -150, "#cfb98f"),     # seal room
    ])
    # courtroom: the bench in the north, benches in rows
    s.line([P(-90, -150), P(90, -150), P(90, -110), P(-90, -110)], w=1.8, amp=0.3, closed=True, fill="#a98260")
    s.line(rect(*P(0, -128), 34, 20), w=1.2, amp=0.2, closed=True, fill=GOLD, twice=False)
    for y in range(-10, 120, 26):
        s.line([P(-110, y), P(-25, y)], w=3, amp=0.3, twice=False)
        s.line([P(25, y), P(110, y)], w=3, amp=0.3, twice=False)
    # archive shelves: a maze of rows
    for k, y in enumerate(range(-130, 130, 26)):
        x0 = -320 if k % 2 == 0 else -290
        x1 = -170 if k % 2 == 0 else -150
        s.line([P(x0, y), P(x1, y)], w=4, amp=0.3, twice=False)
    # vault: round door, coin piles
    vx, vy = P(235, -10)
    s.line(circle(vx, vy, 44, 40), w=2.6, amp=0.4, closed=True, fill="#b8a07a")
    for k in range(8):
        a = k * math.pi / 4
        s.line([(vx, vy), (vx + math.cos(a) * 40, vy + math.sin(a) * 40)], w=1.0, amp=0.2, twice=False)
    for x, y in ((180, 90), (200, 110), (290, 100), (300, 70)):
        s.emit(f'<circle cx="{CX + x}" cy="{CY + y}" r="9" fill="{GOLD}" stroke="{INK}" stroke-width="0.8"/>')
    # interrogation: chair and cells
    s.line(rect(*P(-230, 240), 30, 30), w=1.4, amp=0.3, closed=True, fill="#8f7558")
    for x in (-310, -270):
        s.line([P(x, 160), P(x, 210)], w=1.2, amp=0.2, twice=False)
    # doors and stairs
    for x, y, h in ((0, 140, True), (-130, 230, False), (-140, 180, True), (-140, 0, False), (140, -20, False),
                    (130, 230, False), (-225, -150, True), (0, -170, True), (225, -150, True)):
        s.door(*P(x, y), h)
    s.secret_door(*P(140, 60), False)
    for deg in (180, 0):
        bastion_door(s, deg)
    sx, sy = polar(440, 180)
    s.stairs(sx, sy, 50, 74, 9, up=False, vertical=True)
    s.label(sx + 92, sy, "from Level 1", 13)
    s.stairs(*P(0, -262), 120, 80, 9, up=True, vertical=True)
    L(s, 0, -300, "Governor's stair, up to Level 3", 13)
    core_wall(s)
    L(s, 0, 300, "Hall of Petitions", 15)
    L(s, -230, 300, "Interrogation", 15)
    L(s, -235, 155, "", 1)
    L(s, -235, -132, "Archives", 16)
    L(s, 0, 124, "THE COURTROOM", 15, style="normal", sc=True, spacing=2)
    L(s, 235, -110, "The Vault", 16)
    L(s, 230, 240, "Counting House", 14)
    L(s, -225, -240, "Records", 15)
    L(s, 225, -240, "Seal Room", 15)
    s.boss(*P(-230, 190), "Inquisitor")
    s.boss(*P(0, -78), "")
    L(s, 0, -60, "", 1)
    s.label(CX, CY - 30, "THE TREASURY & LAW GOVERNOR", 13, color=PATROL, style="normal", sc=True)
    for x, y in ((-60, 170), (60, 170), (-110, -100), (110, -100), (170, -20), (-170, 0), (200, 200)):
        s.guard_post(*P(x, y))
    s.patrol([P(-300, -140), P(-170, -140), P(-170, 120), P(-300, 120)], closed=True, arrows=3)
    s.route([(sx, sy - 20), P(0, 300), P(-100, 230), P(-200, 230), P(-200, 170), P(-160, 140), P(-200, 60),
             P(-160, 0), P(-90, 0), P(0, -60), P(0, -230)])
    standard_legend(s)
    notes(s, ["The Inquisitor waits in the",
              "Interrogation rooms; the way",
              "goes on through the Archives'",
              "maze (patrolled) to the Court.",
              "The governor judges the hero from",
              "the bench, then fights. The Vault",
              "is optional: a secret door."])
    finish(s, "plan_3_law")


# =================================================================== level 3: magic
def magic_floor():
    s = Sheet(seed=105)
    base(s, "LEVEL 3", "The Magic Governor's Floor", "Observatory, violet crystals, the library")
    rooms(s, [
        (-120, -330, 120, -150, "#d4bf95"),    # antechamber of wards
        (130, -150, 330, 150, "#d6c4ae"),      # crystal chamber
        (-330, -150, -130, 150, "#d8c39b"),    # library
        (-130, 150, 130, 330, "#d4bf95"),      # summoning hall
        (-330, -330, -120, -150, "#cfb98f"),   # scriptorium
        (120, -330, 330, -150, "#cfb98f"),     # alchemy
        (-330, 150, -130, 330, "#cfb98f"),     # wardstones
        (130, 150, 330, 330, "#cfb98f"),       # mages' rooms
    ])
    s.emit('<g clip-path="url(#core)">')
    s.line(circle(CX, CY, 135, 70), stroke=WALL, w=3.4, amp=0.5, closed=True, fill="#2f3550")
    for k in range(70):
        a = s.rng.uniform(0, math.tau)
        r = s.rng.uniform(20, 128)
        s.emit(f'<circle cx="{CX + math.cos(a) * r:.1f}" cy="{CY + math.sin(a) * r:.1f}" r="{s.rng.uniform(0.8, 2.2):.1f}" fill="#efe2c4"/>')
    for k in range(12):
        x0, y0 = polar(60, k * 30)
        x1, y1 = polar(128, k * 30)
        s.line([(x0, y0), (x1, y1)], stroke="#c9b37a", w=0.7, amp=0.2, twice=False, opacity=0.7)
    s.line(circle(CX, CY, 60, 40), stroke="#c9b37a", w=1.2, amp=0.3, closed=True, twice=False)
    s.line([P(-14, 10), P(26, -34)], stroke="#c9b37a", w=8, amp=0.2, twice=False)
    s.emit('</g>')
    # crystals in the east chamber, rune circle
    cx_, cy_ = P(230, 0)
    s.line(circle(cx_, cy_, 70, 50), stroke=VIOLET, w=1.4, amp=0.4, closed=True, twice=False)
    s.line(circle(cx_, cy_, 58, 50), stroke=VIOLET, w=0.8, amp=0.4, closed=True, twice=False, dash="2 5")
    for x, y, h in ((170, -120, 30), (300, -110, 24), (300, 110, 34), (170, 120, 22), (230, -90, 18), (240, 100, 20)):
        X, Y = P(x, y)
        s.emit(f'<path d="M{X},{Y - h} L{X + h * 0.35},{Y} L{X},{Y + h * 0.3} L{X - h * 0.35},{Y} Z" fill="#b48bd6" stroke="{VIOLET}" stroke-width="1.4"/>')
    # library shelves
    for y in range(-130, 140, 34):
        s.line([P(-320, y), P(-220, y)], w=4, amp=0.3, twice=False)
    s.line(circle(*P(-170, 0), 26, 30), w=1.2, amp=0.3, closed=True, fill="#c8ad80", twice=False)
    # summoning hall: a big circle
    s.line(circle(*P(0, 240), 70, 50), stroke=PATROL, w=1.4, amp=0.4, closed=True, twice=False)
    s.line(star_pts(CX, CY + 240, 64, 5), stroke=PATROL, w=1.0, amp=0.3, closed=True, twice=False)
    # alchemy tables
    for x, y in ((170, -280), (260, -230)):
        s.line(rect(*P(x, y), 60, 24), w=1.2, amp=0.3, closed=True, fill="#b89068", twice=False)
    for x, y, h in ((0, -150, True), (130, -60, False), (-130, 0, False), (0, 150, True), (135, 40, False),
                    (-225, -150, True), (225, -150, True), (-230, 150, True), (230, 150, True)):
        s.door(*P(x, y), h)
    for deg in (0, 180):
        bastion_door(s, deg)
    nx, ny = polar(440, 0)
    s.stairs(nx, ny, 50, 74, 9, up=False, vertical=True)
    s.label(nx + 92, ny, "from Level 2", 13)
    sx, sy = polar(440, 180)
    s.stairs(sx, sy, 50, 74, 9, up=True, vertical=True)
    s.label(sx + 80, sy, "up to the Throne", 13)
    core_wall(s)
    L(s, 0, -280, "Antechamber of Wards", 14)
    L(s, 0, -95, "OBSERVATORY", 15, style="normal", sc=True, spacing=2, color=PAPER, halo=False)
    L(s, 235, -135, "Crystal Chamber", 15)
    L(s, -235, -135, "Library", 16)
    L(s, 0, 175, "Summoning Hall", 15)
    L(s, -225, -240, "Scriptorium", 14)
    L(s, 225, -195, "Alchemy", 15)
    L(s, -230, 240, "Wardstones", 15)
    L(s, 230, 240, "Mages' Rooms", 14)
    s.boss(*P(230, 0), "Battle-Mage", color=VIOLET)
    s.boss(*P(-40, 40), "", color=VIOLET)
    L(s, 0, 100, "THE MAGIC GOVERNOR", 13, color="#e3c9ff", style="normal", sc=True, halo=False)
    for x, y in ((-50, -200), (50, -200), (110, -110), (-50, 200), (50, 200)):
        s.guard_post(*P(x, y))
    s.patrol([P(-300, -120), P(-200, -120), P(-200, 120), P(-300, 120)], closed=True, arrows=2)
    s.route([(nx, ny + 20), P(0, -300), P(0, -200), P(80, -170), P(150, -60), P(200, 0), P(150, 40),
             P(100, 60), P(40, 60), P(0, 120), P(0, 300), (sx, sy - 20)])
    standard_legend(s, [(lambda sh, x, y: sh.emit(f'<path d="M{x},{y - 10} L{x + 4},{y} L{x},{y + 4} L{x - 4},{y} Z" fill="#b48bd6" stroke="{VIOLET}"/>'), "Violet crystal")])
    notes(s, ["The Battle-Mage holds the",
              "Crystal Chamber; break the",
              "crystals to weaken the wards.",
              "The governor fights under the",
              "dome; stars move with the fight.",
              "Wardstones (SW) keep the throne",
              "sealed until this floor falls."], y=230 + 52 + 30 * 10 + 60)
    finish(s, "plan_4_magic")


def star_pts(cx, cy, r, n):
    return [(cx + math.cos(math.radians(-90 + i * 144)) * r, cy + math.sin(math.radians(-90 + i * 144)) * r) for i in range(n)]


# =================================================================== level 4: the throne
def throne_floor():
    s = Sheet(seed=106)
    base(s, "LEVEL 4", "The Throne Hall", "Aurelian Vane, and the one behind him")
    rooms(s, [
        (-110, 200, 110, 330, "#d4bf95"),      # antechamber
        (-110, -250, 110, 200, "#e8d6ad"),     # throne hall
        (-110, -330, 110, -250, "#bfa6c4"),    # sanctum
        (-330, -150, -110, 150, "#d8c39b"),    # royal guard
        (110, -150, 330, 150, "#d8c39b"),      # gallery of sovereigns
        (-330, -330, -110, -150, "#cfb98f"),   # vane's chambers
        (110, -330, 330, -150, "#cfb98f"),     # crown room
        (-330, 150, -110, 330, "#cfb98f"),     # guard room
        (110, 150, 330, 330, "#cfb98f"),       # robing room
    ])
    s.emit(f'<rect x="{CX - 22}" y="{CY - 200}" width="44" height="400" fill="#9b2d1f" opacity="0.6"/>')
    for y in range(-210, 190, 50):
        s.column(*P(-80, y), 9)
        s.column(*P(80, y), 9)
    # dais and throne
    for k, w in enumerate((180, 140, 100)):
        s.line(rect(*P(0, -215 + k * 0), w, 60 - k * 14), w=1.2, amp=0.3, closed=True, fill="#d9c08a" if k else "#cdb48a", twice=False)
    s.line(rect(*P(0, -225), 34, 26), w=1.8, amp=0.3, closed=True, fill=GOLD)
    # the sanctum behind the throne
    s.secret_door(*P(0, -250), True, 30)
    s.line(circle(*P(0, -292), 22, 24), stroke=VIOLET, w=1.4, amp=0.4, closed=True, twice=False)
    # gallery portraits
    for y in range(-130, 140, 36):
        s.line([P(288, y - 10), P(288, y + 10)], stroke=GOLD, w=6, amp=0.2, twice=False)
    for x, y, h in ((0, 200, True), (0, 330, True), (-110, 0, False), (110, 0, False), (-220, -150, True),
                    (220, -150, True), (-220, 150, True), (220, 150, True)):
        s.door(*P(x, y), h)
    for deg in (180, 0):
        bastion_door(s, deg)
    sx, sy = polar(440, 180)
    s.stairs(sx, sy, 50, 74, 9, up=False, vertical=True)
    s.label(sx + 92, sy, "from Level 3", 13)
    s.line(circle(*polar(440, 0), 40, 30), stroke=VIOLET, w=1.4, amp=0.4, closed=True, twice=False, dash="4 4")
    bastion_label(s, 0, "Sanctum Tower", 14, r=480)
    for deg in (90, 270):
        x, y = polar(440, deg)
        s.label(x, y, "balcony", 13)
        bastion_door(s, deg)
    core_wall(s)
    L(s, 0, 280, "Antechamber", 15)
    L(s, 0, 130, "THE THRONE HALL", 15, style="normal", sc=True, spacing=2)
    L(s, 0, -300, "", 1)
    s.label(CX + 175, CY - 300, "The Sanctum", 15, color=VIOLET)
    L(s, -220, -110, "Royal Guard", 15)
    L(s, 220, -110, "Gallery of Sovereigns", 13)
    L(s, -220, -240, "Vane's Chambers", 14)
    L(s, 220, -240, "Crown Room", 15)
    L(s, -220, 240, "Guard Room", 15)
    L(s, 220, 240, "Robing Room", 15)
    s.boss(*P(0, -160), "Aurelian Vane")
    s.boss(*P(0, -292), "", color=VIOLET)
    s.label(CX - 170, CY - 290, "THE TRUE RULER", 13, color=VIOLET, style="normal", sc=True)
    for x, y in ((-40, 230), (40, 230), (-150, -60), (-150, 60), (-60, -150), (60, -150)):
        s.guard_post(*P(x, y))
    s.patrol([P(-300, -120), P(-140, -120), P(-140, 120), P(-300, 120)], closed=True, arrows=2)
    s.route([(sx, sy - 20), P(0, 300), P(0, 180), P(0, -120)])
    s.route([P(30, -180), P(30, -240), P(0, -270)])
    standard_legend(s)
    notes(s, ["Aurelian Vane fights from the",
              "throne with the Royal Guard.",
              "When he falls, the throne's",
              "secret door opens: the Sanctum,",
              "where the true ruler (a woman)",
              "has watched all along. The final",
              "fight spills into the hall."])
    finish(s, "plan_5_throne")


if __name__ == "__main__":
    cisterns()
    great_hall()
    war_floor()
    law_floor()
    magic_floor()
    throne_floor()
    print("plans done")
