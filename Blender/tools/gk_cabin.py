# Emberfall's own cabin (Chapter VIII; the interiors audit, the user, 2026-11-09). The hero's house in Emberfall was the
# forest kit's log hut with its bed, hearth and chest (Chapter VII's pieces). These are the Greyspine's own, in the
# village's style (GK_House): a fieldstone footing, cold-plaster panels in dark timber framing, a steep slate roof with
# snow, a stone chimney over the hearth. Same envelope as what they replace, so the builder's wall blocks still fit:
#   GK_Cabin        inside 5 x 4 m, walls 2.4 m, the door gap (1.1 m) in the -Y wall (= Unity +Z), origin at the floor
#   GK_CabinBed     0.95 x 2.0 (long along Y), 0.5 high
#   GK_CabinHearth  1.74 wide, 2.45 high, ~1 deep, its front toward -Y; the chimney breast against the back
#   GK_CabinChest   0.92 x 0.6, 0.6 high
# Loads greyspine_kit.py (and through it forest_kit.py's helpers and colours). Runner: build(), render_cards("cabin"),
# export_all() (only these four: the kit's other pieces are cleared from PIECES first).
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()

@piece("cabin", (0, 90, 0))
def GK_Cabin():
    p = P("GK_Cabin"); W, D, H, T = 5.0, 4.0, 2.4, 0.3
    box(p, (0, 0, 0.05), (W, D, 0.1), "plank")
    gap = 1.1
    def wall(c, along_x, length, door=False):
        """one wall: a fieldstone footing to 0.9 m, plaster panels in timber framing above, a top plate"""
        segs = [(-length / 2, length / 2)] if not door else [(-length / 2, -gap / 2), (gap / 2, length / 2)]
        for a, b in segs:
            mid, ln = (a + b) / 2, b - a
            pos = lambda u, z: (c[0] + u, c[1], z) if along_x else (c[0], c[1] + u, z)
            size = lambda l, t, h: (l, t, h) if along_x else (t, l, h)
            box(p, pos(mid, 0.45), size(ln, T + 0.06, 0.9), "stone_grey")
            rnd = random.Random(int(abs(c[0] * 7 + c[1] * 13 + mid * 5)) + 1)
            u = a + 0.02
            while u < b - 0.1:                                             # proud stones on both faces
                w = min(rnd.uniform(0.28, 0.5), b - u - 0.02)
                for zc in (0.22, 0.62):
                    for side in (-1, 1):
                        off = side * (T / 2 + 0.035)
                        pp = (c[0] + u + w / 2, c[1] + off, zc) if along_x else (c[0] + off, c[1] + u + w / 2, zc)
                        box(p, pp, size(w - 0.04, 0.04, 0.34), rnd.choice(("stone", "stone_dark", "stone_grey")))
                u += w
            box(p, pos(mid, 1.65), size(ln, T, 1.5), "plaster_cold")
            box(p, pos(mid, H - 0.06), size(ln + 0.1, T + 0.08, 0.12), "timber_dark")          # top plate
            box(p, pos(mid, 0.93), size(ln + 0.06, T + 0.08, 0.1), "timber_dark")               # sill beam
            n = max(1, int(ln / 1.2))
            for i in range(n + 1):                                                               # posts
                uu = a + 0.06 + i * (ln - 0.12) / n
                box(p, pos(uu, 1.65), size(0.12, T + 0.06, 1.5), "timber_dark")
    wall((0, D / 2), True, W + T)                     # back
    wall((-W / 2, 0), False, D)                       # sides
    wall((W / 2, 0), False, D)
    wall((0, -D / 2), True, W + T, door=True)         # front, with the door gap
    box(p, (0, -D / 2, 2.2), (gap + 0.3, T + 0.1, 0.4), "plaster_cold")
    box(p, (0, -D / 2, 2.0), (gap + 0.4, T + 0.12, 0.14), "timber_dark")                      # the lintel
    for s in (-1, 1): box(p, (s * (gap / 2 + 0.05), -D / 2, 1.0), (0.1, T + 0.12, 2.0), "timber_dark")
    _window(p, W / 2 + 0.16, 0.6, 1.6, face=1) if False else None
    box(p, (W / 2 + 0.17, 0.6, 1.6), (0.04, 0.5, 0.6), "lamp_glass"); box(p, (W / 2 + 0.16, 0.6, 1.6), (0.06, 0.64, 0.74), "timber_dark")
    box(p, (-W / 2 - 0.17, -0.8, 1.6), (0.04, 0.5, 0.6), "lamp_glass"); box(p, (-W / 2 - 0.16, -0.8, 1.6), (0.06, 0.64, 0.74), "timber_dark")
    # the roof: steep slate with snow, ridge along X, gables of plaster
    _roof(p, W + 0.3, D + 0.3, H, 1.6, "slate")
    _gables(p, W + 0.3, D + 0.3, H, 1.6, "plaster_cold")
    box(p, (-1.6, 1.55, H + 1.2), (0.7, 0.6, 2.6), "stone_grey")                                 # the chimney, over the hearth
    box(p, (-1.6, 1.55, H + 2.55), (0.8, 0.7, 0.12), "slate")
    box(p, (-1.6, 1.55, H + 2.64), (0.6, 0.5, 0.08), "snow")
    return finish(p)

@piece("cabin", (8, 90, 0))
def GK_CabinBed():
    p = P("GK_CabinBed")
    box(p, (0, 0, 0.2), (0.95, 2.0, 0.1), "timber_dark")
    for x in (-0.43, 0.43):
        box(p, (x, 0, 0.2), (0.08, 2.0, 0.26), "timber_dark")
        for y in (-0.95, 0.95): box(p, (x, y, 0.22), (0.1, 0.1, 0.44), "timber_dark")
    box(p, (0, 0.95, 0.42), (0.95, 0.08, 0.3), "timber_dark")                          # the headboard
    box(p, (0, 0.02, 0.3), (0.84, 1.86, 0.12), "straw")
    box(p, (0, -0.25, 0.38), (0.86, 1.2, 0.06), "blanket")
    box(p, (0.05, -0.3, 0.42), (0.7, 0.9, 0.04), "leather")                           # a fur over it
    box(p, (0, 0.72, 0.4), (0.55, 0.3, 0.1), "canvas")                                # the pillow
    return finish(p)

@piece("cabin", (12, 90, 0))
def GK_CabinHearth():
    p = P("GK_CabinHearth"); rnd = random.Random(808)
    box(p, (0, 0.0, 1.22), (1.74, 0.6, 2.45), "stone_grey")                           # the breast up to the roof
    box(p, (0, -0.32, 0.45), (1.6, 0.5, 0.9), "stone_grey")                           # the firebox surround
    box(p, (0, -0.36, 0.38), (0.9, 0.46, 0.62), "char")                               # the firebox
    box(p, (0, -0.42, 0.9), (1.74, 0.2, 0.12), "slate")                               # the mantel
    for i in range(10):                                                                 # proud stones on the face
        x = rnd.uniform(-0.75, 0.75); z = rnd.uniform(1.05, 2.35)
        box(p, (x, -0.31, z), (rnd.uniform(0.2, 0.32), 0.04, rnd.uniform(0.14, 0.22)), rnd.choice(("stone", "stone_dark")))
    box(p, (0, -0.52, 0.04), (1.3, 0.3, 0.08), "stone_dark")                          # the hearthstone
    for k in range(3): cyl(p, (-0.25, -0.36 - k * 0.04, 0.12 + k * 0.03), (0.25, -0.3 - k * 0.04, 0.14), 0.05, "bark_dark", 5)
    disc(p, (0, -0.38, 0.1), 0.32, 0.18, "ash", 5)
    cyl(p, (0.35, -0.35, 0.1), (0.35, -0.35, 0.72), 0.015, "iron", 4)                  # the crane and its pot
    cyl(p, (0.35, -0.35, 0.7), (0.05, -0.35, 0.7), 0.012, "iron", 4)
    cyl(p, (0.05, -0.35, 0.36), (0.05, -0.35, 0.56), 0.15, "iron", 8)
    return finish(p)

@piece("cabin", (16, 90, 0))
def GK_CabinChest():
    p = P("GK_CabinChest")
    box(p, (0, 0, 0.25), (0.9, 0.58, 0.46), "plank_old")
    box(p, (0, 0, 0.53), (0.92, 0.6, 0.12), "timber_dark")
    for x in (-0.32, 0.32): box(p, (x, 0, 0.3), (0.06, 0.62, 0.58), "iron")
    for x in (-0.15, 0.15): box(p, (x, -0.305, 0.4), (0.05, 0.02, 0.3), "leather")
    box(p, (0, -0.31, 0.45), (0.12, 0.03, 0.12), "brass")
    cyl(p, (-0.35, 0.05, 0.64), (0.35, 0.05, 0.64), 0.06, "blanket", 8)               # a rolled blanket on top
    return finish(p)
