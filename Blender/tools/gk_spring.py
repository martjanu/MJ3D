# The Greyspine's springs (Chapter VIII; the user, 2026-11-16: "the mountains must have springs to fill up with water",
# some clean and some poisoned by the crystal, so you look at which one you drink from). Running water doesn't freeze:
# a cleft in a rock outcrop, a thread of water falling into a basin ringed with stones, a runnel leading off.
#   GK_Spring          clean: clear blue water, moss on the wet stones, icicles under the lip, snow on top
#   GK_SpringPoisoned  the crystal's runoff: violet water, crystal dust on the stones, two shards, dead grass, no moss
# About 2.6 x 2.6 m, 1.5 m high; the basin's middle is at (0, -0.45), its water at 0.2 m; front faces -Y (= Unity +Z).
# Loads greyspine_kit.py (and through it forest_kit.py's helpers and colours); the two water colours are in GK_SPEC.
# Run headless: blender -b --factory-startup --python gk_spring.py -- build render export
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()

def _spring(name, bad):
    p = P(name); rnd = random.Random(1616)
    water = "spring_water_bad" if bad else "spring_water"
    # the outcrop the water comes out of
    lump(p, (0.0, 0.75, 0.6), (1.25, 0.8, 0.95), "stone_grey", 1601, 0.2)
    lump(p, (-0.95, 0.55, 0.4), (0.7, 0.65, 0.6), "stone_dark", 1602, 0.22)
    lump(p, (0.9, 0.6, 0.35), (0.6, 0.6, 0.5), "stone", 1603, 0.22)
    box(p, (0.0, 0.1, 0.9), (0.6, 0.5, 0.1), "stone_dark", (0.12, 0, 0.1))               # the slab the water runs out under
    # the basin: a ring of stones, the water inside, the thread falling into it
    cx, cy = 0.0, -0.45
    for i in range(11):
        a = 2 * math.pi * i / 11 + 0.2
        if 1.2 < a < 1.95: continue                                                      # open at the back, under the fall
        r = 0.78 + rnd.uniform(-0.05, 0.05)
        key = rnd.choice(("stone", "stone_dark", "stone_grey"))
        lump(p, (cx + math.cos(a) * r, cy + math.sin(a) * r, 0.14), (rnd.uniform(0.2, 0.3), rnd.uniform(0.18, 0.26), rnd.uniform(0.16, 0.24)), key, 1610 + i, 0.2)
    disc(p, (cx, cy, 0.0), 0.72, 0.68, "stone_dark", 1630, 14, 0.08, 0.06)              # the bed
    disc(p, (cx, cy, 0.0), 0.68, 0.64, water, 1631, 14, 0.06, 0.2)                      # the water
    box(p, (0.0, -0.06, 0.53), (0.15, 0.03, 0.68), water, (0.16, 0, 0))                  # the water falling: a thin sheet
    box(p, (0.0, -0.04, 0.53), (0.26, 0.03, 0.7), "stone_dark", (0.16, 0, 0))            # the wet, dark rock behind it
    disc(p, (0.0, -0.14, 0.0), 0.16, 0.14, "snow" if not bad else "crystal_dust", 1632, 8, 0.2, 0.215)   # where it lands: foam
    # the runnel leading off downhill, between two stones
    box(p, (0.25, -1.45, 0.03), (0.3, 0.9, 0.04), water, (0, 0, 0.25))
    lump(p, (-0.05, -1.3, 0.08), (0.2, 0.26, 0.12), "stone", 1640, 0.2)
    lump(p, (0.6, -1.5, 0.07), (0.22, 0.2, 0.11), "stone_dark", 1641, 0.2)
    if not bad:
        snowcap(p, (0.0, 0.85, 1.5), (0.95, 0.6, 0.16), 1650)
        snowcap(p, (-0.95, 0.6, 0.95), (0.5, 0.45, 0.1), 1651)
        for (x, y, z, r) in ((-0.5, 0.1, 0.5, 0.2), (0.45, 0.12, 0.42, 0.17), (-0.7, -0.35, 0.3, 0.13), (0.72, -0.5, 0.3, 0.12), (0.1, 0.05, 0.6, 0.12)):
            lump(p, (x, y, z), (r, r * 0.8, r * 0.45), "moss" if rnd.random() < 0.6 else "moss_light", int(x * 100 + y * 37) + 1700, 0.25)
        for x in (-0.3, -0.16, 0.18, 0.31):                                              # icicles under the lip
            h = rnd.uniform(0.14, 0.3)
            cyl(p, (x, 0.0, 0.82), (x, 0.0, 0.82 - h), 0.03, "ice", 5, 0.0)
        for i in range(7):                                                               # green at the water's edge
            a = rnd.uniform(-2.6, -0.5); r = 0.98
            blade(p, (cx + math.cos(a) * r, cy + math.sin(a) * r, 0.02), rnd.uniform(0.18, 0.32), 0.05, rnd.uniform(0.05, 0.14), a, "grass" if i % 2 else "sedge")
    else:
        snowcap(p, (0.0, 0.85, 1.5), (0.95, 0.6, 0.16), 1650)
        for (x, y, z, r) in ((-0.5, 0.1, 0.5, 0.24), (0.45, 0.12, 0.42, 0.2), (-0.7, -0.35, 0.3, 0.16), (0.72, -0.5, 0.3, 0.15), (0.1, 0.05, 0.6, 0.14), (0.3, -1.05, 0.1, 0.16)):
            lump(p, (x, y, z), (r, r * 0.8, r * 0.3), "crystal_dust", int(x * 100 + y * 37) + 1700, 0.25)   # the stain it leaves
        for (x, y, h, lean) in ((-0.62, 0.05, 0.6, 0.14), (0.55, -0.02, 0.45, -0.12), (-0.78, -0.2, 0.3, -0.06)):    # shards grown out of the wet rock
            cyl(p, (x, y, 0.3), (x + lean, y - 0.05, 0.3 + h), 0.09, "crystal", 5, 0.0)
        for i in range(9):                                                               # what grew here is dead
            a = rnd.uniform(-2.8, -0.3); r = rnd.uniform(0.98, 1.2)
            blade(p, (cx + math.cos(a) * r, cy + math.sin(a) * r, 0.02), rnd.uniform(0.16, 0.34), 0.05, rnd.uniform(0.12, 0.3), a, "dead_grass" if i % 3 else "wither")
    return finish(p)

@piece("spring", (0, 110, 0))
def GK_Spring(): return _spring("GK_Spring", False)

@piece("spring", (6, 110, 0))
def GK_SpringPoisoned(): return _spring("GK_SpringPoisoned", True)

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("SPRING faces", build()); bpy.context.view_layer.update()
    if "render" in args:
        setup_render(); render_cards("spring", cols=2, w=800, h=640)
    if "export" in args:
        export_all()
