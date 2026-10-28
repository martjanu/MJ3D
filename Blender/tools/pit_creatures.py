# Chapter VI, the Pit (2026-10-28): the cave centipede, the blind fish and the bat.
# Run in Blender: exec(open(path).read()); build_all()   (Blender/PitCreatures.blend)
# Same conventions and helpers as ch2_creatures.py (exec'd below): an empty root named after the creature; "Body";
# legs "Leg_L0".."Leg_L5" / "Leg_R0".. (pivot at the hip); "Tail" (pivot at its base); the bat's wings are Leg_L0 /
# Leg_R0 (pivot at the shoulder, flapped about the forward axis, like the vulture's). Front is -Y, up is Z, feet on
# Z = 0; materials whose names start with Chitin / Hide / Fur are tinted with the enemy's colour in game.
import bpy, bmesh, math, os
# the shared helpers (mat, Mesh, root, collection, V): the .blend lives in Blender/, the tools beside it
exec(open(os.path.join(os.path.dirname(os.path.abspath(bpy.data.filepath)), "tools", "ch2_creatures.py")).read())
from mathutils import Vector

def sheet(mesh, m, pts):
    """A thin flat membrane through a ring of points, faced both ways (wings, fins: no back-face holes in Unity)."""
    vs = [mesh.bm.verts.new(Vector(p)) for p in pts]
    vs2 = [mesh.bm.verts.new(Vector(p)) for p in pts]
    mesh.bm.faces.new(vs); mesh.bm.faces.new(vs2[::-1])
    mesh._tag(vs + vs2, m, False)

# ============================================================== cave centipede

def centipede(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    chit = mat("Chitin_Centipede", (0.36, 0.13, 0.06), 0.4)
    band = mat("Centipede_Band", (0.10, 0.04, 0.025), 0.45)
    leg = mat("Centipede_Leg", (0.80, 0.52, 0.20), 0.5)
    fang = mat("Centipede_Fang", (0.08, 0.06, 0.05), 0.3)
    eye = mat("Eye_Dull", (0.02, 0.02, 0.02), 0.2)
    N = 12                                   # body segments, head to tail
    seg = lambda i: ox + V(0.035 * math.sin(i * 0.55), -0.50 + i * 0.095, 0.085)   # a slow S down its length
    b = Mesh("Body")
    for i in range(N):
        p = seg(i); w = 0.105 - 0.03 * max(0, i - 8) / 3
        b.ellipsoid(chit, p, (w, 0.058, 0.042), seg=(14, 8))
        b.ellipsoid(band, p + V(0, 0.03, 0.022), (w * 0.92, 0.012, 0.022), seg=(12, 6))   # the dark seam between plates
    head = seg(0) + V(0, -0.085, 0.004)
    b.ellipsoid(chit, head, (0.09, 0.07, 0.04), seg=(14, 8))
    for s in (-1, 1):
        b.ellipsoid(eye, head + V(s * 0.055, -0.03, 0.025), (0.013, 0.013, 0.013), seg=(8, 6))
        # antennae: long, forward and out, drooping at the ends
        b.tube(leg, [head + V(s * 0.03, -0.05, 0.02), head + V(s * 0.06, -0.14, 0.08), head + V(s * 0.13, -0.24, 0.10), head + V(s * 0.21, -0.31, 0.07), head + V(s * 0.26, -0.34, 0.03)],
               [0.009, 0.007, 0.005, 0.004, 0.002], n=6)
        # the forcipules: the venom claws curling in under the head
        b.tube(fang, [head + V(s * 0.05, -0.04, -0.015), head + V(s * 0.08, -0.10, -0.02), head + V(s * 0.03, -0.14, -0.025)], [0.018, 0.012, 0.003], n=6)
    b.build(r, ox, c)
    # legs: a pair on every segment but the head's, two segments to each animated leg (12 → 6 a side)
    for k in range(6):
        for s, side in ((-1, "L"), (1, "R")):
            g = Mesh("Leg_%s%d" % (side, k))
            hip0 = None
            for j in range(2):
                i = 1 + k * 2 - (1 if k == 5 and j == 1 else 0) + j   # (the last leg takes segments 10 and 11)
                i = min(i, N - 1)
                p = seg(i)
                w = 0.105 - 0.03 * max(0, i - 8) / 3
                hip = p + V(s * w * 0.9, 0, -0.01)
                if hip0 is None: hip0 = hip
                knee = hip + V(s * 0.09, -0.01, 0.05)
                foot = hip + V(s * 0.17, -0.03 + 0.012 * (k - 2.5), -0.075)
                g.tube(leg, [hip, knee], [0.012, 0.010], n=6)
                g.tube(leg, [knee, foot], [0.010, 0.004], n=6)
            g.build(r, hip0, c)
    # the tail: the last legs, long and trailing, held up off the ground
    t = Mesh("Tail")
    tb = seg(N - 1) + V(0, 0.05, 0.0)
    for s in (-1, 1):
        t.tube(leg, [tb + V(s * 0.02, 0, 0), tb + V(s * 0.08, 0.12, 0.03), tb + V(s * 0.12, 0.26, 0.02)], [0.011, 0.008, 0.003], n=6)
    t.ellipsoid(chit, tb + V(0, 0.01, 0), (0.05, 0.035, 0.03), seg=(10, 6))
    t.build(r, tb, c)
    return r

# ============================================================== blind fish

def blind_fish(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    skin = mat("Hide_BlindFish", (0.93, 0.84, 0.80), 0.35)
    flush = mat("BlindFish_Flush", (0.92, 0.55, 0.58), 0.4)      # the blood showing pink through the gills
    fin = mat("BlindFish_Fin", (0.86, 0.80, 0.78), 0.3)
    scar = mat("BlindFish_EyeSpot", (0.78, 0.68, 0.66), 0.5)     # skin grown over where the eyes were
    z = 0.10
    b = Mesh("Body")
    pts = [ox + V(0, -0.20, z - 0.005), ox + V(0, -0.16, z), ox + V(0, -0.08, z + 0.005), ox + V(0, 0.02, z + 0.005), ox + V(0, 0.10, z), ox + V(0, 0.15, z)]
    b.tube(skin, pts, [0.010, 0.028, 0.036, 0.034, 0.022, 0.010], n=14, flat=1.35)   # long and slim, deeper than wide
    b.ellipsoid(skin, ox + V(0, -0.18, z - 0.006), (0.022, 0.03, 0.026), seg=(12, 8))   # the blunt head
    for s in (-1, 1):
        b.ellipsoid(scar, ox + V(s * 0.019, -0.172, z + 0.01), (0.006, 0.008, 0.006), seg=(8, 6))
        b.ellipsoid(flush, ox + V(s * 0.026, -0.135, z - 0.004), (0.006, 0.016, 0.03), seg=(8, 6))
        # pectoral fins, spread out and back
        sheet(b, fin, [ox + V(s * 0.028, -0.11, z - 0.02), ox + V(s * 0.085, -0.07, z - 0.035), ox + V(s * 0.07, -0.045, z - 0.03), ox + V(s * 0.028, -0.08, z - 0.02)])
    # the long dorsal and anal fins
    sheet(b, fin, [ox + V(0, -0.04, z + 0.042), ox + V(0, 0.0, z + 0.07), ox + V(0, 0.09, z + 0.04), ox + V(0, 0.11, z + 0.02), ox + V(0, 0.02, z + 0.045)])
    sheet(b, fin, [ox + V(0, 0.02, z - 0.04), ox + V(0, 0.06, z - 0.06), ox + V(0, 0.12, z - 0.03), ox + V(0, 0.10, z - 0.022)])
    b.build(r, ox, c)
    t = Mesh("Tail")
    tb = ox + V(0, 0.14, z)
    sheet(t, fin, [tb, tb + V(0, 0.09, 0.07), tb + V(0, 0.07, 0.0), tb + V(0, 0.09, -0.07)])
    t.ellipsoid(skin, tb + V(0, 0.005, 0), (0.01, 0.025, 0.016), seg=(8, 6))
    t.build(r, tb, c)
    return r

# ============================================================== bat

def bat(name, at):
    c = collection("C_" + name)
    ox = V(*at); r = root(name, c, ox)
    fur = mat("Fur_Bat", (0.25, 0.20, 0.17), 0.9)
    skin = mat("Bat_Skin", (0.16, 0.11, 0.10), 0.7)
    membrane = mat("Bat_Membrane", (0.20, 0.13, 0.12), 0.75)
    pink = mat("Pink_Bat", (0.62, 0.36, 0.34), 0.6)
    tooth = mat("Bat_Fang", (0.92, 0.90, 0.84), 0.3)
    eye = mat("Eye_Glow_Red", (1.0, 0.25, 0.1), 0.3, emit=(1.0, 0.25, 0.1))
    H = 1.4
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.02, H), (0.085, 0.13, 0.08))
    head = ox + V(0, -0.13, H + 0.03)
    b.ellipsoid(fur, head, (0.065, 0.06, 0.06))
    b.ellipsoid(skin, head + V(0, -0.055, -0.01), (0.03, 0.035, 0.025), seg=(10, 8))        # the snout
    b.ellipsoid(pink, head + V(0, -0.09, 0.0), (0.016, 0.01, 0.012), seg=(8, 6))            # the nose leaf
    for s in (-1, 1):
        b.cone(skin, head + V(s * 0.035, 0.0, 0.04), head + V(s * 0.075, 0.02, 0.15), 0.035, n=8)   # big ears
        b.cone(pink, head + V(s * 0.036, -0.006, 0.05), head + V(s * 0.07, 0.012, 0.13), 0.02, n=6)
        b.ellipsoid(eye, head + V(s * 0.03, -0.045, 0.02), (0.011, 0.011, 0.011), seg=(8, 6))
        b.cone(tooth, head + V(s * 0.012, -0.075, -0.025), head + V(s * 0.012, -0.078, -0.05), 0.006, n=5)   # fangs
        # the feet, hooked claws hanging behind
        b.tube(skin, [ox + V(s * 0.04, 0.10, H - 0.04), ox + V(s * 0.05, 0.16, H - 0.08)], [0.012, 0.008], n=6)
    b.build(r, ox, c)
    # wings: arm to the wrist, three long fingers fanning out, the membrane stretched between them down to the ankle
    for s, side in ((-1, "L"), (1, "R")):
        sh = ox + V(s * 0.07, -0.04, H + 0.03)
        g = Mesh("Leg_%s0" % side)
        elbow = sh + V(s * 0.16, 0.06, 0.03); wrist = sh + V(s * 0.30, -0.02, 0.05)
        tips = [wrist + V(s * 0.20, -0.10, 0.02), wrist + V(s * 0.26, 0.05, 0.0), wrist + V(s * 0.18, 0.20, -0.02), wrist + V(s * 0.06, 0.24, -0.03)]
        g.tube(skin, [sh, elbow, wrist], [0.014, 0.011, 0.009], n=6)
        for tp in tips: g.tube(skin, [wrist, tp], [0.007, 0.003], n=5)
        g.cone(skin, wrist, wrist + V(s * 0.02, -0.05, 0.02), 0.008, n=5)   # the thumb claw
        ankle = ox + V(s * 0.05, 0.14, H - 0.05)
        ring = [sh, elbow, wrist, tips[0], wrist + V(s * 0.22, -0.02, 0.01), tips[1], wrist + V(s * 0.21, 0.13, -0.01), tips[2],
                wrist + V(s * 0.11, 0.22, -0.02), tips[3], ankle + V(s * 0.06, 0.02, 0.0), ankle]
        # the trailing edge scallops in between the fingers; faced both ways so it reads from above and below
        for k in range(1, len(ring) - 1): sheet(g, membrane, [sh, ring[k], ring[k + 1]])
        g.build(r, sh, c)
    t = Mesh("Tail")
    tb = ox + V(0, 0.13, H - 0.01)
    sheet(t, membrane, [tb + V(-0.05, 0.02, -0.03), tb + V(0, 0.13, -0.02), tb + V(0.05, 0.02, -0.03), tb])
    t.tube(skin, [tb, tb + V(0, 0.12, -0.02)], [0.006, 0.003], n=5)
    t.build(r, tb, c)
    return r

def build_all():
    out = [centipede("Centipede", (0, 0, 0)), blind_fish("BlindFish", (1.5, 0, 0)), bat("Bat", (3, 0, 0))]
    return [o.name for o in out]

def export_pit(folder):
    import os
    done = []
    for name in ("Centipede", "BlindFish", "Bat"):
        r = bpy.data.objects[name]
        for o in r.children_recursive:
            base = o.name.split(".")[0]
            if o.name == base: continue
            other = bpy.data.objects.get(base)
            if other is not None: other.name = base + "~" + (other.parent.name if other.parent else "x")
            o.name = base
        keep = r.location.copy(); r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keep
        done.append(name)
    return done
