# The old mine's miners' crates (Chapter VIII; the user, 2026-11-19: "there must be chests, the workers' crates, with oil,
# food, water in them, and now and then better loot"). The mine's chests are these, not the dungeon kit's chest:
#   GK_MinerCrate   a miner's tool and kit crate left in the drifts: a plank box (about 1.0 x 0.6 x 0.55 m) with iron
#                   corner straps and a hasp, rope handles at the ends, a stencilled pick on the lid, a pick-handle and a
#                   tin flask lashed on top, crystal dust in the cracks
# Loads greyspine_kit.py. Run headless: blender -b --factory-startup --python gk_crate.py -- build render export
import sys
_a = sys.argv[:]; sys.argv = [sys.argv[0]]
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\greyspine_kit.py").read())
sys.argv = _a
PIECES.clear(); HOME.clear()

@piece("crate", (0, 130, 0))
def GK_MinerCrate():
    p = P("GK_MinerCrate"); rnd = random.Random(4417)
    W, D, H = 1.0, 0.6, 0.5
    # the box: planks on their edges, a slightly darker bottom board
    for i in range(4):
        z = 0.07 + i * 0.12
        box(p, (0, -D / 2 + 0.012, z), (W, 0.024, 0.115), "plank" if i % 2 else "plank_old")    # front
        box(p, (0, D / 2 - 0.012, z), (W, 0.024, 0.115), "plank_old" if i % 2 else "plank")     # back
        box(p, (-W / 2 + 0.012, 0, z), (0.024, D - 0.04, 0.115), "plank")                       # ends
        box(p, (W / 2 - 0.012, 0, z), (0.024, D - 0.04, 0.115), "plank_old")
    box(p, (0, 0, 0.012), (W, D, 0.024), "timber_dark")
    # corner posts and the iron straps round the corners
    for x in (-W / 2 + 0.03, W / 2 - 0.03):
        for y in (-D / 2 + 0.03, D / 2 - 0.03):
            box(p, (x, y, H / 2), (0.05, 0.05, H), "timber_dark")
    for z in (0.08, H - 0.06):
        for x in (-W / 2 + 0.06, W / 2 - 0.06):
            box(p, (x, -D / 2 - 0.002, z), (0.12, 0.012, 0.05), "iron")
            box(p, (x, D / 2 + 0.002, z), (0.12, 0.012, 0.05), "iron")
    # the lid: three boards, a batten across each end, a little open at one corner (the last man in a hurry)
    for k, y in enumerate((-0.2, 0.0, 0.2)):
        box(p, (0, y, H + 0.02), (W + 0.04, 0.195, 0.035), "plank" if k != 1 else "plank_old", (0, 0, 0))
    for x in (-W / 2 + 0.07, W / 2 - 0.07): box(p, (x, 0, H + 0.05), (0.07, D, 0.025), "timber_dark")
    # the hasp and a staple at the front, a nail-head here and there
    box(p, (0, -D / 2 - 0.008, H - 0.04), (0.07, 0.012, 0.12), "iron")
    cyl(p, (0, -D / 2 - 0.02, H - 0.1), (0, -D / 2 - 0.035, H - 0.1), 0.022, "rust", 8)
    for i in range(10):
        x = rnd.uniform(-W / 2 + 0.1, W / 2 - 0.1); z = rnd.choice((0.07, 0.19, 0.31, 0.43))
        cyl(p, (x, -D / 2 - 0.001, z), (x, -D / 2 - 0.008, z), 0.008, "iron", 6)
    # rope handles on the ends
    for s in (-1, 1):
        x = s * (W / 2 + 0.01)
        cyl(p, (x, -0.13, 0.36), (x + s * 0.05, -0.1, 0.3), 0.014, "rope", 6)
        cyl(p, (x + s * 0.05, -0.1, 0.3), (x + s * 0.05, 0.1, 0.3), 0.014, "rope", 6)
        cyl(p, (x + s * 0.05, 0.1, 0.3), (x, 0.13, 0.36), 0.014, "rope", 6)
    # the mine's mark stencilled on the front: a pick, in old red
    box(p, (0, -D / 2 - 0.003, 0.25), (0.035, 0.004, 0.22), "rag_red", (0, 0.5, 0))
    box(p, (0.0, -D / 2 - 0.004, 0.33), (0.2, 0.004, 0.03), "rag_red", (0, 0.25, 0))
    # lashed on the lid: a spare pick-handle and a tin water flask
    cyl(p, (-0.42, 0.08, H + 0.085), (0.38, -0.02, H + 0.085), 0.022, "beam", 8)
    cyl(p, (0.22, 0.17, H + 0.07), (0.22, 0.17, H + 0.2), 0.06, "iron", 10)
    cyl(p, (0.22, 0.17, H + 0.2), (0.22, 0.17, H + 0.24), 0.022, "leather", 8)
    for x in (-0.18, 0.3):
        cyl(p, (x, -D / 2 - 0.005, H + 0.09), (x, D / 2 + 0.005, H + 0.09), 0.012, "rope", 6)
    # crystal grit and rock dust caught in the cracks
    for i in range(5):
        lump(p, (rnd.uniform(-0.45, 0.45), -D / 2 - 0.01, rnd.uniform(0.02, 0.06)), (0.05, 0.03, 0.03), "crystal_dust", 4420 + i, 0.3)
    lump(p, (-0.3, -0.1, H + 0.06), (0.1, 0.08, 0.015), "crystal_dust", 4430, 0.3)
    return finish(p)

if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args or "render" in args or "export" in args:
        clear(); print("CRATE faces", build()); bpy.context.view_layer.update()
    if "render" in args:
        setup_render(); render_cards("crate", cols=1, w=640, h=520); os.replace(os.path.join(PREV, "forestkit_crate.png"), os.path.join(PREV, "gk_miner_crate.png"))
    if "export" in args:
        export_all(["GK_MinerCrate"])
