# Chapter XII's props and held weapons (2026-11-01), in the game's chunky style (ashvale-chapter12-design.md; build plan §11):
#   item_c12_gravesong   Gravesong: a long dark blade with pale blue veins glowing down it, a black guard swept back like
#                        wings, a wrapped grip, a pommel like a closed eye
#   item_c12_sceptre     the Sceptre of Shades: a black rod banded in silver, a claw of black iron holding a violet crystal
#   KP_PillarBase/Drum/Cap  a pillar of the shadow host, in three kinds of drum (each 1.75 m, stacked four high: base,
#                        drum, drum, cap with a brazier bowl for the black flame)
#   KP_GreatDoors        the Keep's Great Doors: two tall oak leaves banded in iron, ring handles, in a gold stone arch
#   KP_GreatDoorsBroken  the same arch after Ezra: the leaves split and hanging, planks on the ground
#   KP_Throne            the throne: high-backed, gold and white, a red cushion
#   KP_RoseWindow        the rose window behind the throne: a stone wheel of tracery, violet, gold and red glass
#   TP_Crown             the crown of Aldane: a gold band, seven points, a violet stone
#   TP_EmberOfNight      the Ember of Night: a dark silver cage round a violet crystal
#   TP_CrystalSpike      a violet crystal spear out of the floor (2.4 m)
#   TP_Bouquet           a bunch of white and blue flowers, tied with a ribbon
# Built with ch9_weapons.py's helpers (each an empty named after the item, the foot or grip at the origin, up +Z, real
# size); preview Blender/previews/ch12_props.png; out to Art/Resources/HeldWeapons, /Keep, /ThroneProps; icons for the
# two held ones into Art/Resources/Icons.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch12_props.py -- build render export icons
import bpy, math, os, sys
from mathutils import Euler

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
_src = open(ROOT + r"\Blender\tools\ch9_weapons.py").read()
_src = _src[:_src.index('if "--" in sys.argv')]
exec(_src.replace("ch9_weapons.png", "ch12_props.png").replace('"c9w_"', '"c12p_"').replace('"W9"', '"P12"').replace('"I9"', '"I12"'))
SAVE = ROOT + r"\Blender\Ch12_Props.blend"
ART = ROOT + r"\MJ3D\Assets\_Game\Art\Resources"

def mats12():
    return dict(
        black=mat("P12_BlackSteel", (0.08, 0.08, 0.1), 0.3, 0.85), vein=mat("P12_Vein", (0.55, 0.75, 1.0), 0.2, 0.0, emit=(0.45, 0.7, 1.0)),
        silver=mat("P12_Silver", (0.78, 0.78, 0.82), 0.25, 0.95), violet=mat("P12_Violet", (0.62, 0.38, 1.0), 0.1, 0.0, emit=(0.5, 0.25, 1.0)),
        gold=mat("W11_Gold", (1.0, 0.76, 0.3), 0.3, 0.95), white=mat("W11_White", (0.92, 0.9, 0.85), 0.6),
        oak=mat("P12_Oak", (0.36, 0.22, 0.12), 0.8), iron=mat("W_Iron", (0.45, 0.46, 0.5), 0.45, 0.7),
        stone=mat("P12_DarkStone", (0.24, 0.22, 0.24), 0.85), gstone=mat("P12_GoldStone", (0.9, 0.8, 0.58), 0.7),
        red=mat("P12_Red", (0.6, 0.08, 0.07), 0.8), leather=mat("W_Leather", (0.3, 0.18, 0.1), 0.8), dark=mat("W_DarkLeather", (0.12, 0.1, 0.1), 0.8),
        gviolet=mat("P12_GlassViolet", (0.5, 0.3, 0.85), 0.1, 0.0, emit=(0.35, 0.2, 0.7)), ggold=mat("P12_GlassGold", (1.0, 0.8, 0.35), 0.1, 0.0, emit=(0.8, 0.6, 0.2)),
        gred=mat("P12_GlassRed", (0.85, 0.2, 0.18), 0.1, 0.0, emit=(0.6, 0.1, 0.08)), stem=mat("P12_Stem", (0.25, 0.45, 0.2), 0.8),
        bloom=mat("P12_Bloom", (0.95, 0.95, 0.92), 0.7), blue=mat("P12_BloomBlue", (0.45, 0.6, 0.9), 0.7))

def gravesong(at, M):
    c = collection("C_c12_gravesong"); ox = V(*at); r = root("item_c12_gravesong", c, ox)
    m = Mesh("Gravesong")
    m.tube(M["dark"], [ox + V(0, 0, -0.14), ox + V(0, 0, 0.14)], [0.025, 0.025], n=8)            # the wrapped grip
    for z in (-0.1, -0.04, 0.02, 0.08): m.tube(M["silver"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.012)], [0.028, 0.028], n=8)
    m.ellipsoid(M["black"], ox + V(0, 0, -0.18), (0.045, 0.03, 0.035), seg=(10, 6))              # the pommel, a closed eye
    m.box(M["vein"], ox + V(0, -0.03, -0.18), (0.05, 0.006, 0.008))
    for s in (-1, 1):                                                                            # the guard, swept back like wings
        m.tube(M["black"], [ox + V(0, 0, 0.16), ox + V(s * 0.12, 0, 0.15), ox + V(s * 0.2, 0, 0.1), ox + V(s * 0.23, 0, 0.04)], [0.035, 0.03, 0.022, 0.008], n=6)
    m.box(M["black"], ox + V(0, 0, 0.66), (0.075, 0.016, 0.96))                                  # the long dark blade
    m.cone(M["black"], ox + V(0, 0, 1.14), ox + V(0, 0, 1.27), 0.052, 4)
    for k in range(7):                                                                           # pale veins glowing down it
        x = 0.012 * math.sin(k * 1.7)
        m.box(M["vein"], ox + V(x, -0.009, 0.25 + k * 0.12), (0.01, 0.004, 0.09))
    m.build(r, ox, c); return r

def sceptre(at, M):
    c = collection("C_c12_sceptre"); ox = V(*at); r = root("item_c12_sceptre", c, ox)
    m = Mesh("Sceptre")
    m.tube(M["black"], [ox + V(0, 0, -0.3), ox + V(0, 0, 0.75)], [0.022, 0.02], n=8)
    for z in (-0.25, 0.1, 0.45, 0.7): m.tube(M["silver"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.03)], [0.03, 0.03], n=8)
    for k in range(4):                                                                           # the claw
        a = math.radians(k * 90 + 45)
        m.tube(M["black"], [ox + V(0, 0, 0.76), ox + V(math.cos(a) * 0.07, math.sin(a) * 0.07, 0.85), ox + V(math.cos(a) * 0.04, math.sin(a) * 0.04, 0.98)], [0.015, 0.012, 0.004], n=5)
    m.ellipsoid(M["violet"], ox + V(0, 0, 0.88), (0.055, 0.055, 0.08), seg=(6, 4))
    m.build(r, ox, c); return r

DRUM_H = 1.75

def pillar_part(name, at, M, kind):
    c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    if kind == "base":
        m.box(M["stone"], ox + V(0, 0, 0.3), (1.7, 1.7, 0.6))                                    # the plinth
        m.box(M["stone"], ox + V(0, 0, 0.66), (1.45, 1.45, 0.12))
        m.tube(M["stone"], [ox + V(0, 0, 0.72), ox + V(0, 0, DRUM_H)], [0.62, 0.58], n=12)
    else:
        m.tube(M["stone"], [ox + V(0, 0, 0.0), ox + V(0, 0, DRUM_H if kind == "drum" else 1.1)], [0.58, 0.58], n=12)
        for k in range(12):                                                                      # flutes
            a = 2 * math.pi * k / 12
            m.box(M["black"], ox + V(math.cos(a) * 0.585, math.sin(a) * 0.585, (DRUM_H if kind == "drum" else 1.1) / 2), (0.05, 0.05, (DRUM_H if kind == "drum" else 1.1) * 0.9), rot=(0, 0, a))
        if kind == "cap":
            m.tube(M["stone"], [ox + V(0, 0, 1.1), ox + V(0, 0, 1.3)], [0.66, 0.74], n=12)        # the capital
            m.tube(M["black"], [ox + V(0, 0, 1.3), ox + V(0, 0, 1.5), ox + V(0, 0, 1.75)], [0.5, 0.78, 0.86], n=14, cap=False)   # the brazier bowl
            m.tube(M["iron"], [ox + V(0, 0, 1.3), ox + V(0, 0, 1.36)], [0.52, 0.52], n=14)
    m.build(r, ox, c); return r

def great_doors(at, M, broken):
    name = "KP_GreatDoorsBroken" if broken else "KP_GreatDoors"
    c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh(name)
    for s in (-1, 1): m.box(M["gstone"], ox + V(s * 3.4, 0, 3.0), (0.8, 1.2, 6.0))              # the arch's jambs
    pts = [ox + V(3.4 * math.cos(math.pi * k / 10), 0, 5.6 + 1.4 * math.sin(math.pi * k / 10)) for k in range(11)]
    m.tube(M["gstone"], pts, [0.45] * 11, n=8)                                                  # the arch
    if not broken:
        for s in (-1, 1):
            m.box(M["oak"], ox + V(s * 1.5, 0.1, 2.75), (2.95, 0.28, 5.5))                       # the leaves
            for z in (0.8, 2.6, 4.4): m.box(M["iron"], ox + V(s * 1.5, -0.06, z), (2.9, 0.06, 0.16))   # iron bands
            m.tube(M["iron"], [ox + V(s * 0.45, -0.1, 2.5 + 0.18 * math.sin(math.pi * k / 6)) + V(0.18 * math.cos(math.pi * k / 6), 0, 0) for k in range(13)], [0.03] * 13, n=6, cap=False)   # ring handles
    else:
        m.box(M["oak"], ox + V(-2.2, 0.2, 2.2), (1.4, 0.28, 4.4), rot=(0, math.radians(8), math.radians(35)))   # a leaf hanging off one hinge
        m.box(M["oak"], ox + V(2.4, 0.5, 1.6), (1.2, 0.28, 3.2), rot=(math.radians(12), math.radians(-14), math.radians(-50)))
        for k in range(7):                                                                       # planks on the ground
            m.box(M["oak"], ox + V(-1.6 + k * 0.55, -1.2 - (k % 3) * 0.6, 0.12), (0.24, 1.6 - (k % 2) * 0.5, 0.12), rot=(0, 0, math.radians(k * 23)))
        m.box(M["iron"], ox + V(0.4, -1.8, 0.1), (2.2, 0.1, 0.12), rot=(0, 0, math.radians(18)))
    m.build(r, ox, c); return r

def throne(at, M):
    c = collection("C_KP_Throne"); ox = V(*at); r = root("KP_Throne", c, ox)
    m = Mesh("Throne")
    m.box(M["white"], ox + V(0, 0, 0.3), (1.3, 1.0, 0.6))                                         # the seat block
    m.box(M["red"], ox + V(0, -0.05, 0.64), (1.1, 0.8, 0.1))                                       # the cushion
    m.box(M["white"], ox + V(0, 0.42, 1.5), (1.3, 0.18, 2.4))                                      # the high back
    for s in (-1, 1):
        m.box(M["gold"], ox + V(s * 0.66, 0.0, 0.85), (0.14, 1.0, 0.18))                          # the arms
        m.tube(M["gold"], [ox + V(s * 0.66, 0.42, 0.0), ox + V(s * 0.66, 0.42, 2.85)], [0.08, 0.06], n=8)   # the gold posts
        m.cone(M["gold"], ox + V(s * 0.66, 0.42, 2.85), ox + V(s * 0.66, 0.42, 3.05), 0.08, 6)
    m.ellipsoid(M["gold"], ox + V(0, 0.52, 2.62), (0.22, 0.06, 0.22), seg=(12, 6))                # a sun on the back
    m.build(r, ox, c); return r

def rose_window(at, M):
    c = collection("C_KP_RoseWindow"); ox = V(*at); r = root("KP_RoseWindow", c, ox)
    m = Mesh("RoseWindow")
    ring = [ox + V(2.5 * math.cos(2 * math.pi * k / 24), 0, 2.5 + 2.5 * math.sin(2 * math.pi * k / 24)) for k in range(25)]
    m.tube(M["gstone"], ring, [0.22] * 25, n=8, cap=False)                                        # the stone wheel
    m.tube(M["gstone"], [ox + V(0, 0, 2.5) + V(0.6 * math.cos(2 * math.pi * k / 16), 0, 0.6 * math.sin(2 * math.pi * k / 16)) for k in range(17)], [0.1] * 17, n=6, cap=False)
    glass = (M["gviolet"], M["ggold"], M["gred"])
    for k in range(12):                                                                          # twelve petals of glass, spokes between
        a = 2 * math.pi * k / 12
        m.box(M["gstone"], ox + V(1.55 * math.cos(a), 0, 2.5 + 1.55 * math.sin(a)), (1.9, 0.12, 0.1), rot=(0, -a, 0))
        a2 = a + math.pi / 12
        m.ellipsoid(glass[k % 3], ox + V(1.55 * math.cos(a2), 0.02, 2.5 + 1.55 * math.sin(a2)), (0.62, 0.03, 0.3), seg=(10, 4), rot=Euler((0, -a2, 0)))
    m.ellipsoid(M["gviolet"], ox + V(0, 0.02, 2.5), (0.5, 0.03, 0.5), seg=(12, 4))
    m.build(r, ox, c); return r

def crown(at, M):
    c = collection("C_TP_Crown"); ox = V(*at); r = root("TP_Crown", c, ox)
    m = Mesh("Crown")
    m.tube(M["gold"], [ox + V(0, 0, 0), ox + V(0, 0, 0.06)], [0.11, 0.11], n=24, cap=False)
    m.tube(M["gold"], [ox + V(0, 0, 0), ox + V(0, 0, 0.06)], [0.1, 0.1], n=24, cap=False)
    for k in range(7):
        a = 2 * math.pi * k / 7
        m.cone(M["gold"], ox + V(0.105 * math.cos(a), 0.105 * math.sin(a), 0.06), ox + V(0.105 * math.cos(a), 0.105 * math.sin(a), 0.13), 0.022, 4)
        m.ellipsoid(M["gold"], ox + V(0.105 * math.cos(a), 0.105 * math.sin(a), 0.135), (0.01, 0.01, 0.01), seg=(6, 4))
    m.ellipsoid(M["violet"], ox + V(0, -0.11, 0.03), (0.02, 0.012, 0.025), seg=(6, 4))
    m.build(r, ox, c); return r

def ember(at, M):
    c = collection("C_TP_EmberOfNight"); ox = V(*at); r = root("TP_EmberOfNight", c, ox)
    m = Mesh("Ember")
    m.ellipsoid(M["violet"], ox + V(0, 0, 0.0), (0.035, 0.022, 0.05), seg=(6, 4))
    for k in range(4):
        a = math.radians(k * 90)
        m.tube(M["silver"], [ox + V(0, 0, -0.06), ox + V(math.cos(a) * 0.04, math.sin(a) * 0.026, 0), ox + V(0, 0, 0.06)], [0.006, 0.006, 0.006], n=4)
    m.tube(M["silver"], [ox + V(0, 0, 0.06), ox + V(0, 0, 0.08)], [0.01, 0.006], n=6)
    m.build(r, ox, c); return r

def spike(at, M):
    c = collection("C_TP_CrystalSpike"); ox = V(*at); r = root("TP_CrystalSpike", c, ox)
    m = Mesh("Spike")
    m.cone(M["violet"], ox + V(0, 0, 0), ox + V(0, 0, 2.4), 0.32, 6)
    for k, (dx, dy, h) in enumerate(((0.3, 0.1, 1.2), (-0.25, 0.2, 0.9), (0.05, -0.3, 1.4), (-0.2, -0.2, 0.7))):
        m.cone(M["violet"], ox + V(dx, dy, 0), ox + V(dx * 2.2, dy * 2.2, h), 0.14, 5)
    m.build(r, ox, c); return r

def bouquet(at, M):
    c = collection("C_TP_Bouquet"); ox = V(*at); r = root("TP_Bouquet", c, ox)
    m = Mesh("Bouquet")
    for k in range(9):
        a = 2 * math.pi * k / 9
        tip = ox + V(0.09 * math.cos(a), 0.09 * math.sin(a), 0.36 + 0.05 * (k % 3))
        m.tube(M["stem"], [ox + V(0.02 * math.cos(a), 0.02 * math.sin(a), 0.0), tip], [0.008, 0.006], n=4)
        m.ellipsoid(M["bloom"] if k % 3 else M["blue"], tip + V(0, 0, 0.02), (0.04, 0.04, 0.03), seg=(8, 5))
    m.tube(M["blue"], [ox + V(0, 0, 0.12), ox + V(0, 0, 0.16)], [0.035, 0.035], n=8)              # the ribbon
    m.build(r, ox, c)
    r.rotation_euler = (math.radians(80), 0, 0)    # lying on the grave
    return r

HELD = ("item_c12_gravesong", "item_c12_sceptre")
KEEP = ("KP_PillarBase", "KP_PillarDrum", "KP_PillarCap", "KP_GreatDoors", "KP_GreatDoorsBroken", "KP_Throne", "KP_RoseWindow")
THRONE = ("TP_Crown", "TP_EmberOfNight", "TP_CrystalSpike", "TP_Bouquet")
NAMES = HELD + KEEP + THRONE

def build12():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = mats12()
    gravesong((60, 0, 0), M); sceptre((62, 0, 0), M)
    pillar_part("KP_PillarBase", (64, 0, 0), M, "base"); pillar_part("KP_PillarDrum", (67, 0, 0), M, "drum"); pillar_part("KP_PillarCap", (70, 0, 0), M, "cap")
    great_doors((80, 0, 0), M, False); great_doors((95, 0, 0), M, True)
    throne((110, 0, 0), M); rose_window((120, 0, 0), M)
    crown((130, 0, 0), M); ember((132, 0, 0), M); spike((135, 0, 0), M); bouquet((140, 0, 0), M)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def export12():
    global OUT, NAMES
    keep = NAMES
    for group, folder in ((HELD, "HeldWeapons"), (KEEP, "Keep"), (THRONE, "ThroneProps")):
        OUT = os.path.join(ART, folder); NAMES = group
        export()
    NAMES = keep

def icons12():
    global NAMES
    keep = NAMES; NAMES = HELD
    icons()
    NAMES = keep

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build12()
    if "render" in args: render()
    if "export" in args: export12()
    if "icons" in args: icons12()
