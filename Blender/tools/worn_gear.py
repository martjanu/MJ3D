# The hero's worn gear as real models (2026-11-04, backlog 31; replaces Player/WornGearVisuals' primitive shapes): every
# hat, helmet, mask, coat, robe, cloak, glove, boot and pendant in the game, built round the hero's own KayKit body
# (Art/Chapter5/V_hero.fbx, rest pose) on the people tools' helpers and parented to the bones they move with (head, chest,
# hips, hand.l/r, lowerleg.l/r, foot.l/r). Each item is exported alone with the rig to Art/Resources/Worn/<item id>.fbx;
# the game moves its pieces onto the same bones of the hero it dresses. Colours from each item's icon colour
# (worn_gear_items.json, read from Data/Items). Previews: Blender/previews/worn_<slot>.png.
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\worn_gear.py').read()); sheets()"      (previews)
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\worn_gear.py').read()); export_all()"  (FBX)
import json
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch12_people.py").read())

ITEMS = json.load(open(ROOT + r"\Blender\tools\worn_gear_items.json"))
WORN_OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Worn"
NPC = "worn"
BASES[NPC] = "hero"

# the hero's body in rest pose (measured from V_hero.fbx): the head (hair included), the torso, the limbs
HC, HR = Vector((0.0, -0.01, 1.68)), Vector((0.56, 0.52, 0.51))
BROW = 1.86
TORSO_TOP, WAIST, HIP = 1.25, 0.62, 0.40
TX, TY_FRONT, TY_BACK = 0.42, -0.375, 0.33

def mix(c, k, to=(0, 0, 0)): return tuple(c[i] * (1 - k) + to[i] * k for i in range(3))

def wmat(name, c, rough=0.7, metal=0.0, emit=None):
    """a material for this item (registered with the people tools' cache so part() finds it)"""
    MATS[name] = acc_mat(name, c, rough, metal, emit)
    return name

def item_mats(item):
    c = tuple(ITEMS[item]["color"])
    metal = any(k in item for k in ("iron", "chain", "steel", "deepguard", "guard_", "cuirass", "crown"))
    gold = any(k in item for k in ("c11_guard", "cuirass", "crown"))
    m = dict(
        main=wmat("WG_" + item + "_main", c, 0.35 if metal else 0.75, 0.85 if metal else 0.0),
        dark=wmat("WG_" + item + "_dark", mix(c, 0.38), 0.5 if metal else 0.8, 0.7 if metal else 0.0),
        light=wmat("WG_" + item + "_light", mix(c, 0.3, (1, 1, 1)), 0.6, 0.0),
        leather=wmat("WG_leather", (0.32, 0.2, 0.12), 0.8), leather_dark=wmat("WG_leather_dark", (0.16, 0.1, 0.07), 0.8),
        gold=wmat("WG_gold", (0.9, 0.7, 0.28), 0.3, 0.9), silver=wmat("WG_silver", (0.8, 0.82, 0.86), 0.3, 0.9),
        steel=wmat("WG_steel", (0.56, 0.58, 0.62), 0.35, 0.85), fur=wmat("WG_" + item + "_fur", mix(c, 0.25, (1, 1, 1)), 0.95),
        cloth_white=wmat("WG_cloth_white", (0.9, 0.88, 0.82), 0.85), rope=wmat("WG_rope", (0.62, 0.5, 0.32), 0.9),
        glass=wmat("WG_" + item + "_glass", mix(c, 0.2, (1, 1, 1)), 0.1, 0.0, mix(c, 0.4, (1, 1, 1))),
        lamp=wmat("WG_lamp", (1.0, 0.86, 0.5), 0.3, 0.0, (1.0, 0.8, 0.4)), violet=wmat("WG_violet", (0.62, 0.38, 1.0), 0.15, 0.0, (0.5, 0.25, 1.0)),
        red=wmat("WG_red", (0.62, 0.12, 0.1), 0.8), plume=wmat("WG_plume_white", (0.95, 0.95, 0.92), 0.9),
        barnacle=wmat("WG_barnacle", (0.78, 0.76, 0.66), 0.9), weed=wmat("WG_weed", (0.25, 0.42, 0.28), 0.9), black=wmat("WG_black", (0.05, 0.05, 0.06), 0.9))
    return m

def P(name, bone, build, mat): return part(NPC, name, bone, build, mat)

def smooth_all():
    for o in bpy.data.objects:
        if o.name.startswith("A_" + NPC + "_") and o.type == 'MESH':
            for poly in o.data.polygons: poly.use_smooth = True

# ---------------------------------------------------------------- shapes round the body

def shell(bm, z0, z1, rx0, ry0, rx1, ry1, n=20, rows=6, yc=-0.02, dome_top=False):
    """a closed tube round the body from z0 up to z1, elliptical, its radius eased from (rx0, ry0) to (rx1, ry1)"""
    rings = []
    for i in range(rows + 1):
        t = i / rows; z = z0 + (z1 - z0) * t
        rx, ry = rx0 + (rx1 - rx0) * t, ry0 + (ry1 - ry0) * t
        rings.append([bm.verts.new((math.cos(2 * math.pi * k / n) * rx, yc + math.sin(2 * math.pi * k / n) * ry, z)) for k in range(n)])
    if dome_top:   # round over the shoulders to the neck instead of a flat lid
        for kk, (f, dz) in enumerate(((0.82, 0.05), (0.55, 0.08))):
            rings.append([bm.verts.new((math.cos(2 * math.pi * k / n) * rx1 * f, yc + math.sin(2 * math.pi * k / n) * ry1 * f, z1 + dz)) for k in range(n)])
    for i in range(len(rings) - 1):
        for k in range(n): bm.faces.new((rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k]))
    bm.faces.new(list(reversed(rings[0]))); bm.faces.new(rings[-1])

def torso_shell(bm, z0=0.5, z1=1.2, k=1.0):
    shell(bm, z0, min(z1, 1.2), (TX + 0.03) * k, 0.38 * k, (TX + 0.02) * k, 0.37 * k, dome_top=True)

def sleeves(name, m, mat, length=0.24, k=1.0):
    """short sleeves over the upper arms (the T-pose arms run along X at shoulder height)"""
    for s, side in ((1, "l"), (-1, "r")):
        P(name + "_" + side, "upperarm." + side, lambda bm, s=s: cyl(bm, Vector((s * 0.2, 0, 1.105)), Vector((s * (0.2 + length), 0, 1.105)), 0.17 * k, 0.15 * k, 16), mat)

def skirt(bm, z_top, z_bottom, flare=1.25, k=1.0):
    shell(bm, z_bottom, z_top, (TX + 0.04) * flare * k, 0.4 * flare * k, (TX + 0.04) * k, 0.4 * k)

def belt(bm, z, r=0.02):
    shell(bm, z - 0.035, z + 0.035, TX + 0.06, 0.41, TX + 0.06, 0.41, rows=1)

def collar_ring(bm, z=1.26, R=0.33, r=0.06):
    torus(bm, Vector((0, -0.03, z)), R, r, 18, 6)

def shoulder(bm, s, r=(0.2, 0.22, 0.14)):
    ball(bm, Vector((s * 0.4, -0.02, 1.22)), r, 2)

def hood_back(bm):
    ball(bm, Vector((0, 0.36, 1.3)), (0.36, 0.18, 0.16), 2)

def cape(bm, bottom=0.25, width=0.95, flare=0.35):
    cloak(bm, 1.28, bottom, TY_BACK + 0.06, width, flare)

# ---------------------------------------------------------------- the head

def dome(bm, z=1.82, k=1.0, depth=0.42):
    """a cap over the top of the head, down to the brow"""
    ball(bm, Vector((0, HC.y + 0.01, z)), (HR.x * 1.04 * k, HR.y * 1.05 * k, depth * k), 2)

def brim(bm, z, R, thick=0.03, y=0.0):
    cyl(bm, Vector((0, HC.y + y, z)), Vector((0, HC.y + y, z + thick)), R, R, 28)

def band(bm, z, R=None, r=0.035):
    torus(bm, Vector((0, HC.y, z)), R or HR.x * 1.03, r, 24, 6)

def hat(item, m):
    i = item
    if i == "item_iron_helm":
        P("helm", "head", lambda bm: dome(bm, 1.86, 1.06, 0.5), m["main"])
        P("rim", "head", lambda bm: band(bm, BROW - 0.04, HR.x * 1.07, 0.05), m["dark"])
        P("nasal", "head", lambda bm: box(bm, Vector((0, -HR.y * 1.12, BROW - 0.12)), (0.07, 0.05, 0.3)), m["main"])
    elif i == "item_c5_fest_plumed_helm":   # Chapter V's festival armourer (2026-11-06): a Highmoor parade helm, red-plumed
        P("helm", "head", lambda bm: dome(bm, 1.93, 1.07, 0.5), m["main"])
        P("rim", "head", lambda bm: band(bm, BROW + 0.03, HR.x * 1.08, 0.05), m["dark"])
        P("cheeks", "head", lambda bm: [box(bm, Vector((s * HR.x * 0.99, 0.02, BROW - 0.2)), (0.05, 0.26, 0.26)) for s in (-1, 1)], m["main"])
        P("crest", "head", lambda bm: box(bm, Vector((0, HC.y, 2.3)), (0.06, 0.62, 0.1)), m["dark"])
        P("plume", "head", lambda bm: [ball(bm, Vector((0, HC.y + 0.2 - 0.14 * k, 2.42 + 0.03 * k)), (0.08, 0.16, 0.12), 2) for k in range(4)], m["red"])
    elif i == "item_warden_cap":   # Chapter VII (2026-11-10): the road wardens' boiled-leather cap, a yellow band, a short peak, a neck flap
        yellow = wmat("WG_warden_yellow", (0.82, 0.66, 0.14), 0.8)
        P("cap", "head", lambda bm: dome(bm, 1.91, 1.04, 0.42), m["main"])
        P("band", "head", lambda bm: band(bm, BROW + 0.03, HR.x * 1.06, 0.045), yellow)
        P("peak", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.98, BROW + 0.0)), (0.34, 0.2, 0.04), 2), m["dark"])
        P("flap", "head", lambda bm: box(bm, Vector((0, HR.y * 0.92, BROW - 0.2)), (0.62, 0.05, 0.36), rot=(math.radians(-10), 0, 0)), m["dark"])
        P("knob", "head", lambda bm: ball(bm, Vector((0, HC.y + 0.01, 2.33)), (0.05, 0.05, 0.04), 1), m["dark"])
    elif i == "item_leather_cap":
        P("cap", "head", lambda bm: dome(bm, 1.9, 1.02, 0.4), m["main"])
        P("peak", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.95, BROW + 0.02)), (0.32, 0.18, 0.04), 2), m["dark"])
        P("seam", "head", lambda bm: band(bm, BROW + 0.02, HR.x * 1.04, 0.03), m["dark"])
    elif i == "item_wool_cap":
        P("cap", "head", lambda bm: dome(bm, 1.92, 1.03, 0.42), m["main"])
        P("cuff", "head", lambda bm: band(bm, BROW + 0.04, HR.x * 1.06, 0.07), m["dark"])
        P("pompom", "head", lambda bm: ball(bm, Vector((0, HC.y, 2.36)), (0.12, 0.12, 0.11), 2), m["light"])
    elif i == "item_fur_hat":
        P("crown", "head", lambda bm: dome(bm, 1.95, 1.06, 0.42), m["main"])
        P("fur", "head", lambda bm: band(bm, BROW + 0.03, HR.x * 1.1, 0.11), m["fur"])
        for s in (-1, 1): P("flap" + str(s), "head", lambda bm, s=s: ball(bm, Vector((s * HR.x * 1.02, HC.y, 1.62)), (0.12, 0.26, 0.24), 2), m["fur"])
    elif i == "item_miner_hat":
        P("shell", "head", lambda bm: dome(bm, 1.88, 1.06, 0.46), m["main"])
        P("brim", "head", lambda bm: brim(bm, BROW - 0.02, HR.x * 1.25), m["dark"])
        P("lamp", "head", lambda bm: cyl(bm, Vector((0, -HR.y * 1.02, 2.02)), Vector((0, -HR.y * 1.18, 2.02)), 0.09, 0.1, 14), m["steel"])
        P("lamp_glass", "head", lambda bm: cyl(bm, Vector((0, -HR.y * 1.18, 2.02)), Vector((0, -HR.y * 1.2, 2.02)), 0.08, 0.08, 14), m["lamp"])
    elif i == "item_salt_tricorn":
        P("crown", "head", lambda bm: dome(bm, 1.98, 1.0, 0.36), m["main"])
        for k in range(3):
            a = math.radians(90 + k * 120)
            P("brim" + str(k), "head", lambda bm, a=a: box(bm, Vector((math.cos(a) * 0.48, HC.y - math.sin(a) * 0.48, BROW + 0.1)), (0.75, 0.06, 0.24), rot=(0, 0, -a + math.pi / 2)), m["main"])
        P("salt", "head", lambda bm: [ball(bm, Vector((math.cos(k) * 0.5, HC.y + math.sin(k) * 0.5, BROW + 0.22)), (0.05, 0.05, 0.03), 1) for k in range(7)], m["cloth_white"])
    elif i == "item_harbourmaster_cap":
        P("crown", "head", lambda bm: cyl(bm, Vector((0, HC.y + 0.03, BROW - 0.02)), Vector((0, HC.y + 0.03, 2.18)), HR.x * 1.02, HR.x * 1.14, 24), m["main"])
        P("visor", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.98, BROW)), (0.34, 0.2, 0.04), 2), m["black"])
        P("band", "head", lambda bm: band(bm, BROW + 0.06, HR.x * 1.04, 0.04), m["black"])
        P("badge", "head", lambda bm: ball(bm, Vector((0, -HR.y * 1.06, BROW + 0.16)), (0.07, 0.03, 0.06), 1), m["gold"])
    elif i == "item_scholars_hat":
        P("brim", "head", lambda bm: brim(bm, BROW + 0.02, HR.x * 1.4), m["main"])
        P("cone", "head", lambda bm: cyl(bm, Vector((0, HC.y, BROW + 0.02)), Vector((0.04, HC.y + 0.12, 2.75)), HR.x * 0.95, 0.03, 20), m["main"])
        P("band", "head", lambda bm: band(bm, BROW + 0.1, HR.x * 0.92, 0.04), m["gold"])
    elif i == "item_shadow_mask":
        P("hood", "head", lambda bm: ball(bm, HC + Vector((0, 0.05, 0.08)), (HR.x * 1.15, HR.y * 1.15, HR.z * 1.12), 2), m["main"])
        P("mask", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.9, 1.45)), (HR.x * 0.82, 0.12, 0.2), 2), m["dark"])
    elif i == "item_sou_wester":
        P("crown", "head", lambda bm: dome(bm, 1.88, 1.05, 0.44), m["main"])
        P("brim", "head", lambda bm: ball(bm, Vector((0, HC.y + 0.12, BROW - 0.02)), (HR.x * 1.4, HR.y * 1.55, 0.04), 2), m["main"])
        P("tie", "head", lambda bm: band(bm, BROW + 0.02, HR.x * 1.06, 0.025), m["dark"])
    elif i == "item_sun_hat":
        P("brim", "head", lambda bm: ball(bm, Vector((0, HC.y, BROW + 0.01)), (HR.x * 1.75, HR.y * 1.75, 0.05), 2), m["main"])
        P("crown", "head", lambda bm: dome(bm, 1.95, 0.98, 0.36), m["main"])
        P("band", "head", lambda bm: band(bm, BROW + 0.1, HR.x * 0.99, 0.045), m["red"])
    elif i == "item_witchlight_hood":
        P("hood", "head", lambda bm: (ball(bm, HC + Vector((0, 0.06, 0.1)), (HR.x * 1.15, HR.y * 1.18, HR.z * 1.14), 2),
                                      cyl(bm, HC + Vector((0, HR.y * 0.9, 0.35)), HC + Vector((0, HR.y * 1.5, 0.72)), 0.2, 0.02, 10)), m["main"])
        P("light", "head", lambda bm: ball(bm, HC + Vector((0, HR.y * 1.52, 0.74)), (0.07, 0.07, 0.07), 2), m["glass"])
    elif i == "item_c11_guard_helm":
        P("helm", "head", lambda bm: dome(bm, 1.86, 1.07, 0.5), m["main"])
        P("rim", "head", lambda bm: band(bm, BROW - 0.04, HR.x * 1.08, 0.05), m["dark"])
        P("crest", "head", lambda bm: box(bm, Vector((0, HC.y + 0.05, 2.26)), (0.06, 0.7, 0.14)), m["main"])
        P("plume", "head", lambda bm: ball(bm, Vector((0, HC.y + 0.28, 2.38)), (0.08, 0.36, 0.14), 2), m["plume"])
    elif i == "item_c9_deepguard_helm":
        P("helm", "head", lambda bm: ball(bm, HC + Vector((0, 0.0, 0.06)), (HR.x * 1.1, HR.y * 1.12, HR.z * 1.12), 2), m["main"])
        P("visor", "head", lambda bm: [box(bm, Vector((s * 0.2, -HR.y * 1.12, 1.66)), (0.26, 0.04, 0.05)) for s in (-1, 1)], m["black"])
        P("fin", "head", lambda bm: cyl(bm, Vector((0, HC.y, 2.2)), Vector((0, HC.y + 0.5, 2.0)), 0.1, 0.02, 6), m["dark"])
    elif i == "item_prisoner_head_rag":   # Chapter VI (2026-11-06): a strip of the same sacking knotted over the head
        P("rag", "head", lambda bm: dome(bm, 1.98, 1.05, 0.36), m["main"])
        P("hem", "head", lambda bm: band(bm, BROW + 0.07, HR.x * 1.03, 0.04), m["dark"])
        P("knot", "head", lambda bm: ball(bm, Vector((0, HC.y + HR.y * 0.98, BROW + 0.06)), (0.09, 0.06, 0.07), 1), m["main"])
        P("tails", "head", lambda bm: [box(bm, Vector((s * 0.07, HC.y + HR.y * 0.98, BROW - 0.08)), (0.08, 0.025, 0.24), rot=(0.25, 0, s * 0.25)) for s in (-1, 1)], m["dark"])
        P("tear", "head", lambda bm: box(bm, Vector((0.26, -HR.y * 0.74, BROW + 0.17)), (0.09, 0.025, 0.07), rot=(0.6, 0, 0.4)), m["dark"])
    elif i == "item_c12_crown":
        P("band", "head", lambda bm: band(bm, BROW + 0.1, HR.x * 0.98, 0.045), m["main"])
        P("points", "head", lambda bm: [cyl(bm, Vector((math.cos(2 * math.pi * k / 7) * HR.x * 0.98, HC.y + math.sin(2 * math.pi * k / 7) * HR.y * 0.98, BROW + 0.12)),
                                             Vector((math.cos(2 * math.pi * k / 7) * HR.x * 0.98, HC.y + math.sin(2 * math.pi * k / 7) * HR.y * 0.98, BROW + 0.32)), 0.05, 0.005, 6) for k in range(7)], m["main"])
        P("stone", "head", lambda bm: ball(bm, Vector((0, -HR.y * 1.0, BROW + 0.12)), (0.05, 0.03, 0.06), 1), m["violet"])

def face(item, m):
    i = item
    eye_z = 1.62
    if i in ("item_snow_goggles", "item_sand_goggles"):
        P("strap", "head", lambda bm: band(bm, eye_z, HR.x * 1.03, 0.04), m["leather_dark"] if i == "item_sand_goggles" else m["dark"])
        for s in (-1, 1):
            P("lens" + str(s), "head", lambda bm, s=s: cyl(bm, Vector((s * 0.2, -HR.y * 0.98, eye_z)), Vector((s * 0.2, -HR.y * 1.1, eye_z)), 0.13, 0.12, 16), m["main"] if i == "item_snow_goggles" else m["gold"])
            P("glass" + str(s), "head", lambda bm, s=s: cyl(bm, Vector((s * 0.2, -HR.y * 1.1, eye_z)), Vector((s * 0.2, -HR.y * 1.12, eye_z)), 0.1, 0.1, 16), m["glass"] if i == "item_snow_goggles" else m["black"])
    elif i == "item_salt_mask":
        P("mask", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.92, 1.45)), (HR.x * 0.8, 0.13, 0.22), 2), m["main"])
        P("crust", "head", lambda bm: [ball(bm, Vector((-0.3 + k * 0.1, -HR.y * 1.04, 1.4 + 0.06 * (k % 3))), (0.035, 0.02, 0.035), 1) for k in range(7)], m["cloth_white"])
        P("strap", "head", lambda bm: band(bm, 1.5, HR.x * 1.02, 0.025), m["leather_dark"])
    elif i == "item_sand_veil":
        P("veil", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.9, 1.43)), (HR.x * 0.86, 0.14, 0.26), 2), m["main"])
        P("wrap", "head", lambda bm: band(bm, 1.5, HR.x * 1.03, 0.06), m["main"])
        P("tail", "head", lambda bm: box(bm, Vector((0.15, HR.y * 0.95, 1.3)), (0.22, 0.05, 0.4), rot=(0.2, 0, 0.1)), m["dark"])
    elif i == "item_prisoner_mouth_rag":   # Chapter VI: a rag tied over nose and mouth against the Pit's stink
        P("rag", "head", lambda bm: ball(bm, Vector((0, -HR.y * 0.97, 1.42)), (HR.x * 0.8, 0.11, 0.15), 2), m["main"])
        P("tie", "head", lambda bm: band(bm, 1.5, HR.x * 1.0, 0.022), m["main"])
        P("knot", "head", lambda bm: ball(bm, Vector((0, HR.y * 0.96, 1.5)), (0.06, 0.04, 0.05), 1), m["main"])
        P("ends", "head", lambda bm: [box(bm, Vector((s * 0.05, HR.y * 0.97, 1.4)), (0.05, 0.02, 0.16), rot=(0.2, 0, s * 0.3)) for s in (-1, 1)], m["dark"])
        P("stain", "head", lambda bm: ball(bm, Vector((0.1, -HR.y * 1.17, 1.4)), (0.06, 0.008, 0.045), 1), m["dark"])

# ---------------------------------------------------------------- the torso

def chest(item, m):
    i = item
    robe = "robe" in i
    if i == "item_padded_tunic":
        P("tunic", "chest", lambda bm: torso_shell(bm, 0.5, 1.27), m["main"])
        P("quilt", "chest", lambda bm: [shell(bm, z - 0.012, z + 0.012, TX + 0.045, 0.395, TX + 0.045, 0.395, rows=1) for z in (0.75, 0.9, 1.05)], m["dark"])
        P("skirt", "hips", lambda bm: skirt(bm, 0.56, 0.32, 1.12), m["main"])
        P("belt", "hips", lambda bm: belt(bm, 0.56), m["leather"])
        P("collar", "chest", lambda bm: collar_ring(bm, 1.26, 0.3, 0.05), m["dark"])
        sleeves("sleeve", m, m["main"])
    elif i == "item_warden_tabard":   # Chapter VII: the road watch's olive tabard over a padded coat, its yellow band across the chest
        yellow = wmat("WG_warden_yellow", (0.82, 0.66, 0.14), 0.8)
        coat = wmat("WG_warden_coat", (0.36, 0.3, 0.2), 0.9)
        P("coat", "chest", lambda bm: torso_shell(bm, 0.5, 1.27), coat)
        sleeves("sleeve", m, coat)
        # the tabard hugs the coat: a shell a finger wider than it, the coat's own sleeves out at its sides
        P("tabard", "chest", lambda bm: shell(bm, 0.58, 1.2, TX + 0.055, 0.405, TX + 0.045, 0.395, dome_top=True), m["main"])
        P("skirt_f", "hips", lambda bm: box(bm, Vector((0, TY_FRONT - 0.03, 0.47)), (0.52, 0.035, 0.3), rot=(math.radians(5), 0, 0)), m["main"])
        P("skirt_b", "hips", lambda bm: box(bm, Vector((0, TY_BACK + 0.03, 0.47)), (0.52, 0.035, 0.3), rot=(math.radians(-5), 0, 0)), m["main"])
        P("band", "chest", lambda bm: shell(bm, 0.93, 1.03, TX + 0.067, 0.417, TX + 0.065, 0.415, rows=1), yellow)
        P("hem", "hips", lambda bm: box(bm, Vector((0, TY_FRONT - 0.05, 0.345)), (0.53, 0.02, 0.05)), yellow)
        P("belt", "hips", lambda bm: belt(bm, 0.56), m["leather"])
        P("buckle", "hips", lambda bm: box(bm, Vector((0, TY_FRONT - 0.09, 0.56)), (0.1, 0.03, 0.09)), m["steel"])
    elif i == "item_studded_vest":
        P("vest", "chest", lambda bm: torso_shell(bm, 0.52, 1.27), m["main"])
        P("opening", "chest", lambda bm: box(bm, Vector((0, TY_FRONT - 0.02, 0.98)), (0.16, 0.02, 0.62)), m["dark"])
        P("studs", "chest", lambda bm: [ball(bm, Vector((s * (0.14 + 0.1 * c), TY_FRONT - 0.03, 0.75 + 0.15 * r)), (0.03, 0.02, 0.03), 1) for s in (-1, 1) for c in range(2) for r in range(4)], m["steel"])
        P("belt", "hips", lambda bm: belt(bm, 0.56), m["leather"])
    elif i == "item_c5_fest_scale_hauberk":   # Highmoor scale: rows of overlapping steel scales over leather
        P("leather", "chest", lambda bm: torso_shell(bm, 0.48, 1.27, 1.0), m["leather"])
        P("scales", "chest", lambda bm: [shell(bm, z - 0.05, z + 0.03, TX + 0.03 + 0.004 * k, 0.39, TX + 0.02 + 0.004 * k, 0.385, rows=1) for k, z in enumerate((0.58, 0.82, 1.06))], m["main"])
        P("scales_dark", "chest", lambda bm: [shell(bm, z - 0.05, z + 0.03, TX + 0.03 + 0.004 * k, 0.39, TX + 0.02 + 0.004 * k, 0.385, rows=1) for k, z in enumerate((0.7, 0.94, 1.18))], m["dark"])
        P("skirt", "hips", lambda bm: skirt(bm, 0.56, 0.22, 1.2), m["main"])
        P("belt", "hips", lambda bm: belt(bm, 0.56), m["leather_dark"])
        P("collar", "chest", lambda bm: collar_ring(bm, 1.26, 0.31, 0.05), m["dark"])
        for s in (-1, 1): P("pauldron" + str(s), "chest", lambda bm, s=s: shoulder(bm, s), m["main"])
    elif i in ("item_chainmail", "item_c9_deepguard_hauberk"):
        P("mail", "chest", lambda bm: torso_shell(bm, 0.48, 1.27, 1.02), m["main"])
        P("skirt", "hips", lambda bm: skirt(bm, 0.56, 0.24, 1.16), m["main"])
        P("belt", "hips", lambda bm: belt(bm, 0.56), m["leather"])
        for s in (-1, 1): P("pauldron" + str(s), "chest", lambda bm, s=s: shoulder(bm, s), m["dark"])
        sleeves("sleeve", m, m["main"], 0.3)
        if i == "item_c9_deepguard_hauberk":
            P("plate", "chest", lambda bm: ball(bm, Vector((0, TY_FRONT - 0.02, 1.0)), (0.34, 0.08, 0.26), 2), m["dark"])
            P("collar", "chest", lambda bm: cyl(bm, Vector((0, -0.03, 1.22)), Vector((0, -0.03, 1.36)), 0.36, 0.32, 18), m["dark"])
    elif i == "item_c11_golden_cuirass":
        P("cuirass", "chest", lambda bm: torso_shell(bm, 0.56, 1.27, 1.04), m["main"])
        sleeves("sleeve", m, m["cloth_white"], 0.26)
        P("plate", "chest", lambda bm: ball(bm, Vector((0, TY_FRONT - 0.02, 0.98)), (0.38, 0.1, 0.3), 2), m["main"])
        for s in (-1, 1): P("pauldron" + str(s), "chest", lambda bm, s=s: shoulder(bm, s, (0.22, 0.24, 0.16)), m["main"])
        P("skirt", "hips", lambda bm: skirt(bm, 0.58, 0.28, 1.15), m["cloth_white"])
        P("belt", "hips", lambda bm: belt(bm, 0.58), m["dark"])
    elif robe or i == "item_desert_robe":
        P("robe", "chest", lambda bm: torso_shell(bm, 0.5, 1.27), m["main"])
        sleeves("sleeve", m, m["main"], 0.4, 1.1)
        P("skirt", "hips", lambda bm: skirt(bm, 0.58, 0.05, 1.38), m["main"])
        P("sash", "hips", lambda bm: belt(bm, 0.58), m["red"] if i == "item_desert_robe" else m["dark"])
        if i == "item_c11_white_robe":
            P("trim", "hips", lambda bm: shell(bm, 0.05, 0.11, (TX + 0.04) * 1.38 + 0.01, 0.4 * 1.38 + 0.01, (TX + 0.04) * 1.36 + 0.01, 0.4 * 1.36 + 0.01, rows=1), m["gold"])
            P("collar", "chest", lambda bm: collar_ring(bm, 1.26, 0.32, 0.06), m["gold"])
        elif i == "item_c12_graive_robe":
            P("collar", "chest", lambda bm: cyl(bm, Vector((0, 0.0, 1.2)), Vector((0, 0.04, 1.48)), 0.36, 0.46, 18), m["main"])
            P("chain", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 9 * math.pi - math.pi / 2) * 0.24, TY_FRONT - 0.02, 1.2 - math.cos(k / 9 * math.pi - math.pi / 2) * 0.2)), 0.03, 0.008, 8, 4) for k in range(10)], m["silver"])
        elif i == "item_c9_rootweave_robe":
            P("roots", "chest", lambda bm: [cyl(bm, Vector((math.cos(a) * 0.45, -0.02 + math.sin(a) * 0.42, 0.55)), Vector((math.cos(a + 0.8) * 0.44, -0.02 + math.sin(a + 0.8) * 0.41, 1.15)), 0.03, 0.02, 6) for a in (0.3, 2.2, 4.1, 5.4)], m["leather"])
        elif i == "item_apprentice_robe":
            P("hood", "chest", hood_back, m["main"])
        elif i == "item_desert_robe":
            P("hood", "chest", hood_back, m["main"])
    elif i in ("item_oilskin_coat", "item_drowned_officers_coat", "item_bosuns_oilcloth"):
        long_ = i != "item_bosuns_oilcloth"
        P("coat", "chest", lambda bm: torso_shell(bm, 0.5, 1.27, 1.03), m["main"])
        sleeves("sleeve", m, m["main"], 0.42)
        P("skirt", "hips", lambda bm: skirt(bm, 0.58, 0.18 if long_ else 0.36, 1.22), m["main"])
        P("collar", "chest", lambda bm: cyl(bm, Vector((0, -0.01, 1.2)), Vector((0, 0.01, 1.4)), 0.36, 0.42, 18), m["dark"])
        P("buttons", "chest", lambda bm: [ball(bm, Vector((0.08, TY_FRONT - 0.04, 1.12 - k * 0.14)), (0.035, 0.02, 0.035), 1) for k in range(4)], m["gold"] if i == "item_drowned_officers_coat" else m["black"])
        if i == "item_drowned_officers_coat":
            for s in (-1, 1): P("epaulette" + str(s), "chest", lambda bm, s=s: ball(bm, Vector((s * 0.4, -0.02, 1.27)), (0.18, 0.16, 0.05), 2), m["gold"])
            P("barnacles", "chest", lambda bm: [ball(bm, Vector((0.3 * math.cos(k * 1.9), -0.02 + 0.38 * math.sin(k * 1.9), 0.65 + 0.07 * (k % 4))), (0.04, 0.04, 0.03), 1) for k in range(9)], m["barnacle"])
        if i == "item_bosuns_oilcloth": P("belt", "hips", lambda bm: belt(bm, 0.58), m["rope"])
    elif i in ("item_fur_cloak", "item_wool_cloak", "item_yeti_cloak"):
        P("tunic", "chest", lambda bm: torso_shell(bm, 0.5, 1.27), m["dark"])
        sleeves("sleeve", m, m["dark"], 0.3)
        P("cloak", "chest", lambda bm: cape(bm, 0.12, 1.0, 0.4), m["main"])
        if i == "item_wool_cloak":
            P("hood", "chest", hood_back, m["main"])
            P("clasp", "chest", lambda bm: ball(bm, Vector((0, TY_FRONT - 0.04, 1.22)), (0.06, 0.03, 0.06), 1), m["silver"])
        else:
            P("collar", "chest", lambda bm: torus(bm, Vector((0, -0.02, 1.27)), 0.34, 0.12, 18, 6), m["fur"])
        if i == "item_yeti_cloak":
            P("shag", "chest", lambda bm: [ball(bm, Vector((-0.4 + k * 0.1, TY_BACK + 0.2 + 0.05 * (k % 2), 0.2 + 0.1 * (k % 3))), (0.07, 0.05, 0.12), 1) for k in range(9)], m["fur"])
    elif i == "item_prisoner_rags":
        P("shirt", "chest", lambda bm: torso_shell(bm, 0.46, 1.27), m["main"])
        sleeves("sleeve", m, m["main"], 0.2)
        P("tatters", "hips", lambda bm: [box(bm, Vector((0.42 * math.cos(a), -0.02 + 0.4 * math.sin(a), 0.4 - 0.06 * (k % 3))), (0.14, 0.04, 0.16), rot=(0, 0, a + math.pi / 2)) for k, a in enumerate([j * 0.7 for j in range(9)])], m["main"])
        P("patch", "chest", lambda bm: box(bm, Vector((0.18, TY_FRONT - 0.03, 0.95)), (0.14, 0.02, 0.14)), m["dark"])
        P("rope", "hips", lambda bm: belt(bm, 0.56), m["rope"])

# ---------------------------------------------------------------- hands and feet

def glove(item, m):
    i = item
    for s, side in ((1, "l"), (-1, "r")):
        hand = Vector((s * 0.88, 0.0, 1.1))
        big = 1.25 if i in ("item_fur_mittens", "item_iron_gauntlets", "item_barnacle_gauntlets", "item_c11_guard_gauntlets", "item_c9_deepguard_gauntlets", "item_c5_fest_steel_gauntlets") else 1.1
        mat = m["main"]
        if i == "item_thief_wraps":
            P("wraps_" + side, "hand." + side, lambda bm, s=s: [ring_x(bm, Vector((s * (0.66 + k * 0.06), 0, 1.1)), 0.15, 0.02, 14, 4) for k in range(5)], mat)
            continue
        if i == "item_prisoner_manacles":   # Chapter VI: rusted iron cuffs, the chain between them snapped, a few links left on each
            iron = wmat("WG_prisoner_iron", (0.2, 0.16, 0.13), 0.6, 0.55)
            P("cuff_" + side, "hand." + side, lambda bm, s=s: cyl(bm, Vector((s * 0.67, 0, 1.1)), Vector((s * 0.77, 0, 1.1)), 0.16, 0.16, 16), mat)
            P("rims_" + side, "hand." + side, lambda bm, s=s: [ring_x(bm, Vector((s * x, 0, 1.1)), 0.16, 0.018, 16, 4) for x in (0.67, 0.77)], iron)
            P("hinge_" + side, "hand." + side, lambda bm, s=s: box(bm, Vector((s * 0.72, 0, 1.1 - 0.18)), (0.08, 0.06, 0.05)), iron)
            P("links_" + side, "hand." + side, lambda bm, s=s: [torus(bm, Vector((s * (0.79 + 0.075 * k), 0, 1.1 - 0.2)), 0.045, 0.014, 10, 4, tilt=(math.pi / 2 if k % 2 else 0.0)) for k in range(4)], iron)
            continue
        fingerless = i == "item_chaplains_mitts"
        P("glove_" + side, "hand." + side, lambda bm, s=s, hand=hand, big=big: ball(bm, hand + Vector((s * (-0.02 if fingerless else 0.01), 0, 0)), (0.13 * big if not fingerless else 0.1, 0.15 * big, 0.15 * big), 2), mat)
        cuff_len = 0.28 if i == "item_silk_gloves" else 0.12
        flare = 1.3 if "gauntlet" in i else 1.0
        P("cuff_" + side, "hand." + side, lambda bm, s=s, cl=cuff_len, fl=flare, big=big: cyl(bm, Vector((s * 0.78, 0, 1.1)), Vector((s * (0.78 - cl), 0, 1.1)), 0.15 * big, 0.15 * big * fl, 16), m["dark"] if i != "item_fur_mittens" else m["fur"])
        if i == "item_warden_gloves":   # Chapter VII: stiff gauntlet gloves, a long olive cuff edged in the watch's yellow
            olive = wmat("WG_warden_olive", (0.26, 0.31, 0.15), 0.9); yellow = wmat("WG_warden_yellow", (0.82, 0.66, 0.14), 0.8)
            P("gauntlet_" + side, "hand." + side, lambda bm, s=s: cyl(bm, Vector((s * 0.79, 0, 1.1)), Vector((s * 0.65, 0, 1.1)), 0.165, 0.2, 16), olive)
            P("edge_" + side, "hand." + side, lambda bm, s=s: ring_x(bm, Vector((s * 0.65, 0, 1.1)), 0.195, 0.022, 16, 4), yellow)
        if i == "item_barnacle_gauntlets":
            P("barnacles_" + side, "hand." + side, lambda bm, s=s: [ball(bm, Vector((s * (0.82 + 0.04 * k), 0.12 * math.cos(k * 2.1), 1.1 + 0.12 * math.sin(k * 2.1))), (0.035, 0.035, 0.035), 1) for k in range(5)], m["barnacle"])
        if i == "item_c9_deepguard_gauntlets":
            P("spikes_" + side, "hand." + side, lambda bm, s=s: [cyl(bm, Vector((s * (0.7 + 0.06 * k), 0, 1.24)), Vector((s * (0.7 + 0.06 * k), 0, 1.34)), 0.03, 0.0, 6) for k in range(3)], m["dark"])
        if i == "item_c5_fest_steel_gauntlets":   # jointed plates over the knuckles
            P("plates_" + side, "hand." + side, lambda bm, s=s: [box(bm, Vector((s * (0.8 + 0.07 * k), 0, 1.24)), (0.06, 0.2, 0.04)) for k in range(3)], m["dark"])
        if i == "item_chaplains_mitts":
            P("stitch_" + side, "hand." + side, lambda bm, s=s: box(bm, Vector((s * 0.86, 0, 1.25)), (0.12, 0.03, 0.03)), m["gold"])

def boot(item, m):
    i = item
    if i == "item_prisoner_foot_wraps":   # Chapter VI: bare feet bound in strips of sacking, the strips wound up the shins
        for s, side in ((1, "l"), (-1, "r")):
            x = s * 0.17
            P("wrap_" + side, "foot." + side, lambda bm, x=x: ball(bm, Vector((x, -0.08, 0.08)), (0.14, 0.21, 0.09), 2), m["main"])
            P("strips_" + side, "foot." + side, lambda bm, x=x, s=s: [box(bm, Vector((x, -0.2 + 0.09 * k, 0.15)), (0.27, 0.05, 0.03), rot=(0, 0, s * (0.35 - 0.2 * k))) for k in range(3)], m["dark"])
            P("shin_" + side, "lowerleg." + side, lambda bm, x=x: [torus(bm, Vector((x, 0.0, 0.12 + 0.07 * k)), 0.14, 0.03, 16, 4) for k in range(4)], m["main"])
            P("shin_dark_" + side, "lowerleg." + side, lambda bm, x=x: [torus(bm, Vector((x, 0.0, 0.155 + 0.07 * k)), 0.135, 0.02, 16, 4) for k in range(3)], m["dark"])
            P("end_" + side, "lowerleg." + side, lambda bm, x=x, s=s: box(bm, Vector((x + s * 0.13, 0.04, 0.3)), (0.03, 0.06, 0.16), rot=(0, s * 0.3, 0)), m["dark"])
        return
    tall = {"item_sea_boots": 0.46, "item_boarding_boots": 0.42, "item_fur_boots": 0.36, "item_crampons": 0.36, "item_iron_greaves": 0.46, "item_c11_guard_boots": 0.42,
            "item_c9_deepguard_boots": 0.44, "item_c5_fest_riding_boots": 0.46, "item_furlined_boots": 0.32, "item_leather_boots": 0.28, "item_warden_boots": 0.4, "item_swift_boots": 0.3, "item_soft_slippers": 0.0}[i]
    for s, side in ((1, "l"), (-1, "r")):
        x = s * 0.17
        P("shoe_" + side, "foot." + side, lambda bm, x=x: ball(bm, Vector((x, -0.08, 0.08)), (0.14, 0.21, 0.1 if i != "item_soft_slippers" else 0.08), 2), m["main"])
        P("sole_" + side, "foot." + side, lambda bm, x=x: box(bm, Vector((x, -0.08, 0.012)), (0.26, 0.4, 0.025)), m["dark"] if i != "item_soft_slippers" else m["light"])
        if tall > 0:
            P("shaft_" + side, "lowerleg." + side, lambda bm, x=x: cyl(bm, Vector((x, 0.0, 0.06)), Vector((x, 0.0, tall)), 0.14, 0.15 if i != "item_sea_boots" else 0.17, 16), m["main"])
            furry = "fur" in i or i == "item_crampons"
            top = m["fur"] if furry else m["dark"]
            P("top_" + side, "lowerleg." + side, lambda bm, x=x, furry=furry: torus(bm, Vector((x, 0.0, tall)), 0.15, 0.04 if not furry else 0.07, 16, 6), top)
        if i == "item_crampons":   # Chapter VIII (2026-11-25): the fur boots with Odran's crampons riveted under them
            P("frame_" + side, "foot." + side, lambda bm, x=x: box(bm, Vector((x, -0.08, -0.005)), (0.24, 0.38, 0.02)), m["steel"])
            P("spikes_" + side, "foot." + side, lambda bm, x=x: [cyl(bm, Vector((x + dx, -0.08 + dy, -0.01)), Vector((x + dx, -0.08 + dy, -0.07)), 0.022, 0.0, 6) for dx in (-0.09, 0.09) for dy in (-0.15, -0.05, 0.05, 0.15)], m["steel"])
            P("front_" + side, "foot." + side, lambda bm, x=x: [cyl(bm, Vector((x + dx, -0.27, 0.0)), Vector((x + dx, -0.33, -0.04)), 0.02, 0.0, 6) for dx in (-0.05, 0.05)], m["steel"])
            P("straps_" + side, "foot." + side, lambda bm, x=x: [box(bm, Vector((x, -0.08 + dy, 0.13)), (0.31, 0.05, 0.035)) for dy in (-0.12, 0.06)], m["leather_dark"])
        if i == "item_warden_boots":   # Chapter VII: heavy road boots, nailed soles, an olive turn-down at the knee
            olive = wmat("WG_warden_olive", (0.26, 0.31, 0.15), 0.9)
            P("fold_" + side, "lowerleg." + side, lambda bm, x=x: cyl(bm, Vector((x, 0.0, 0.3)), Vector((x, 0.0, 0.41)), 0.165, 0.175, 16), olive)
            P("strap_" + side, "lowerleg." + side, lambda bm, x=x: torus(bm, Vector((x, 0.0, 0.16)), 0.148, 0.022, 16, 4), m["dark"])
            P("nails_" + side, "foot." + side, lambda bm, x=x: [ball(bm, Vector((x + dx, -0.08 + dy, 0.0)), (0.022, 0.022, 0.012), 1) for dx in (-0.07, 0.07) for dy in (-0.14, 0.0, 0.14)], m["steel"])
        if i == "item_boarding_boots": P("buckle_" + side, "lowerleg." + side, lambda bm, x=x: box(bm, Vector((x, -0.15, 0.24)), (0.08, 0.02, 0.06)), m["steel"])
        if i == "item_c5_fest_riding_boots": P("shin_" + side, "lowerleg." + side, lambda bm, x=x: ball(bm, Vector((x, -0.13, 0.3)), (0.12, 0.05, 0.15), 2), m["steel"])
        if i == "item_iron_greaves": P("plate_" + side, "lowerleg." + side, lambda bm, x=x: ball(bm, Vector((x, -0.13, 0.28)), (0.13, 0.05, 0.16), 2), m["dark"])
        if i == "item_swift_boots": P("wing_" + side, "lowerleg." + side, lambda bm, x=x, s=s: [cyl(bm, Vector((x + s * 0.13, 0.03, 0.24)), Vector((x + s * 0.24, 0.12 + 0.04 * k, 0.32 + 0.05 * k)), 0.035, 0.005, 5) for k in range(3)], m["plume"])
        if i == "item_soft_slippers": P("pompom_" + side, "foot." + side, lambda bm, x=x: ball(bm, Vector((x, -0.24, 0.14)), (0.05, 0.05, 0.05), 1), m["light"])

def neck(item, m):
    i = item
    if i == "item_wool_wrap":
        P("wrap", "chest", lambda bm: torus(bm, Vector((0, -0.02, 1.27)), 0.32, 0.1, 18, 8), m["main"])
        P("tail", "chest", lambda bm: box(bm, Vector((0.16, TY_FRONT - 0.06, 1.02)), (0.16, 0.05, 0.42), rot=(0.1, 0, 0.12)), m["main"])
        P("knot", "chest", lambda bm: ball(bm, Vector((0.14, TY_FRONT - 0.08, 1.24)), (0.1, 0.08, 0.09), 2), m["dark"])
        return
    cord = m["gold"] if i in ("item_drowned_signet", "item_c12_mire_amulet", "item_c5_fest_lion_amulet") else m["silver"] if i in ("item_c5_fest_moonstone_pendant", "item_c5_fest_hawkeye_charm") else m["rope"] if i == "item_prisoner_tag" else m["leather_dark"]
    P("cord", "chest", lambda bm: [ring_x(bm, Vector((math.sin(k / 9 * math.pi - math.pi / 2) * 0.24, TY_FRONT - 0.01, 1.27 - math.cos(k / 9 * math.pi - math.pi / 2) * 0.16)), 0.02, 0.007, 6, 3) for k in range(10)], cord)
    at = Vector((0, TY_FRONT - 0.05, 1.08))
    if i == "item_bone_amulet": P("charm", "chest", lambda bm: cyl(bm, at + Vector((0, 0, 0.06)), at - Vector((0, 0, 0.12)), 0.04, 0.005, 8), m["main"])
    elif i == "item_coral_charm": P("charm", "chest", lambda bm: (cyl(bm, at + Vector((0, 0, 0.05)), at - Vector((0, 0, 0.1)), 0.025, 0.02, 6), cyl(bm, at - Vector((0, 0, 0.02)), at + Vector((0.07, 0, -0.08)), 0.018, 0.01, 6), cyl(bm, at, at + Vector((-0.06, 0, -0.07)), 0.018, 0.01, 6)), m["main"])
    elif i == "item_drowned_signet": P("charm", "chest", lambda bm: ring_x(bm, at, 0.06, 0.018, 12, 5), m["main"])
    elif i == "item_c5_fest_lion_amulet":   # Chapter V's festival jeweller: a gold lion's head
        P("head", "chest", lambda bm: ball(bm, at, (0.07, 0.035, 0.075), 2), m["gold"])
        P("mane", "chest", lambda bm: torus(bm, at + Vector((0, 0.005, 0)), 0.075, 0.025, 12, 5, tilt=math.pi / 2), m["dark"])
    elif i == "item_c5_fest_moonstone_pendant":
        P("setting", "chest", lambda bm: torus(bm, at + Vector((0, -0.005, 0)), 0.06, 0.012, 14, 5, tilt=math.pi / 2), m["silver"])
        P("stone", "chest", lambda bm: ball(bm, at, (0.05, 0.03, 0.065), 2), m["glass"])
    elif i == "item_c5_fest_hawkeye_charm":
        P("setting", "chest", lambda bm: ring_x(bm, at, 0.055, 0.014, 12, 5), m["silver"])
        P("eye", "chest", lambda bm: ball(bm, at + Vector((0, -0.005, 0)), (0.042, 0.03, 0.042), 2), m["glass"])
        P("pupil", "chest", lambda bm: ball(bm, at + Vector((0, -0.03, 0)), (0.012, 0.01, 0.03), 1), m["black"])
    elif i == "item_prisoner_tag":   # Chapter VI: a dented tin plate, his number punched into it
        P("plate", "chest", lambda bm: box(bm, at + Vector((0, 0, -0.02)), (0.15, 0.015, 0.11), rot=(0, 0.08, 0)), m["main"])
        P("number", "chest", lambda bm: [box(bm, at + Vector((-0.04 + 0.04 * k, -0.01, -0.02)), (0.012, 0.008, 0.06 if k != 1 else 0.045)) for k in range(3)], m["black"])
        P("hole", "chest", lambda bm: ring_x(bm, at + Vector((0, 0, 0.045)), 0.012, 0.005, 8, 3), m["dark"])
    elif i == "item_c12_mire_amulet":
        P("setting", "chest", lambda bm: torus(bm, at + Vector((0, -0.01, 0)), 0.07, 0.018, 14, 5, tilt=math.pi / 2), m["gold"])
        P("eye", "chest", lambda bm: ball(bm, at, (0.055, 0.035, 0.055), 2), m["violet"])
    else: P("charm", "chest", lambda bm: ball(bm, at, (0.055, 0.03, 0.075), 2), m["glass"])

SLOT_BUILD = {3: hat, 9: face, 4: chest, 5: glove, 6: boot, 8: neck}

def strip_body():
    """the hero's own body meshes go (the gear is exported alone with the rig)"""
    for o in list(bpy.data.objects):
        if o.parent == rig(NPC) and o.type == 'MESH' and not o.name.startswith("A_"): bpy.data.objects.remove(o, do_unlink=True)

def body_texture():
    """the hero's palette on its body (the FBX comes without its texture): previews only"""
    img = bpy.data.images.get("hero_palette") or bpy.data.images.load(os.path.join(TEX, "hero.png"), check_existing=True)
    img.name = "hero_palette"
    for o in bpy.data.objects:
        if o.parent == rig(NPC) and o.type == 'MESH' and not o.name.startswith("A_"):
            for sl in o.material_slots:
                if sl.material and sl.material.use_nodes:
                    for n in sl.material.node_tree.nodes:
                        if n.type == 'TEX_IMAGE': n.image = img

def make_item(item, keep_body=True):
    load(NPC)
    if keep_body: body_texture()
    if not keep_body: strip_body()
    else:
        for o in list(bpy.data.objects):   # the base's own knife and the like
            if o.parent == rig(NPC) and o.type == 'MESH' and ("Knife" in o.name or "badge" in o.name): bpy.data.objects.remove(o, do_unlink=True)
    m = item_mats(item)
    SLOT_BUILD[ITEMS[item]["slot"]](item, m)
    smooth_all()

def sheets(cell=300, cols=9, only=None):
    """a sheet a slot, the hero wearing each item, three-quarter: Blender/previews/worn_<slot>.png"""
    import numpy as np
    names = {3: "heads", 9: "faces", 4: "torsos", 5: "hands", 6: "feet", 8: "necks"}
    out = []
    for slot, label in names.items():
        if only and slot not in only: continue
        items = sorted(k for k, v in ITEMS.items() if v["slot"] == slot)
        for it in items:
            make_item(it); render(NPC, views=((it, (2.4, -6.0, 2.6)),))
        rows = (len(items) + cols - 1) // cols
        big = np.zeros((rows * cell, cols * cell, 4), dtype=np.float32); big[..., 3] = 1
        for k, it in enumerate(items):
            f = os.path.join(PREV, NPC + "_" + it + ".png")
            img = bpy.data.images.load(f, check_existing=False)
            w, h = img.size; hh = int(cell * h / w); img.scale(cell, hh)
            px = np.array(img.pixels[:], dtype=np.float32).reshape(hh, cell, 4); bpy.data.images.remove(img); os.remove(f)
            y_off = max(0, (hh - cell) // 2); px = px[y_off:y_off + cell]
            r, c = divmod(k, cols); y0 = (rows - 1 - r) * cell
            big[y0:y0 + px.shape[0], c * cell:(c + 1) * cell] = px
        img = bpy.data.images.new("WG", cols * cell, rows * cell); img.pixels = big.ravel()
        p = os.path.join(PREV, "worn_" + label + ".png"); img.filepath_raw = p; img.file_format = 'PNG'; img.save(); bpy.data.images.remove(img)
        out.append(p)
    return out

def export_item(item):
    make_item(item, keep_body=False)
    os.makedirs(WORN_OUT, exist_ok=True)
    r = rig(NPC)
    if r.animation_data: r.animation_data.action = None
    bpy.ops.object.select_all(action='DESELECT')
    r.select_set(True)
    for o in bpy.data.objects:
        if o.name.startswith("A_" + NPC + "_"): o.select_set(True)
    bpy.context.view_layer.objects.active = r
    bpy.ops.export_scene.fbx(filepath=os.path.join(WORN_OUT, item + ".fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=False,
                             use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', bake_anim=False)
    return item

def export_all():
    return [export_item(i) for i in sorted(ITEMS)]
