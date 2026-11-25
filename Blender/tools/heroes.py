# The ten heroes to choose from (backlog 1, 2026-11-25): 5 men and 5 women, all on today's hero's own KayKit Rogue body
# (Art/Chapter5/V_hero.fbx, the shared V rig), so every move, cutscene and the 62 worn-gear models fit them unchanged.
# hero_01 is today's hero (V_hero, untouched). hero_02..hero_10 are built here:
#   * the palette is recoloured cell by cell (the 8x8 KayKit palette: hair, skin, coat, leather, trousers), keeping each
#     pixel's shade, so skin, hair and clothes are each hero's own;
#   * hair and beards are pieces parented to the head bone. Pieces named "A_<npc>_hairtop*" sit on top of the head: the
#     game hides them while a hat or helmet is worn (WornGearVisuals), so nothing pokes through.
# Run headless with Blender/Nyx.blend:
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\heroes.py').read()); hero_sheet()"     (previews)
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\heroes.py').read()); export_heroes()"  (FBX)
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch12_people.py").read())

# palette cells (column, row of 8x8) of the hero's texture, by what they colour
CELLS = {
    "hair":    [(1, 7), (1, 6)],
    "skin":    [(0, 6), (0, 7)],
    "coat":    [(0, 4), (0, 5)],
    "leather": [(1, 5), (1, 4)],
    "dark":    [(5, 2), (5, 3), (6, 6), (6, 7), (5, 6), (5, 7)],
    "pants":   [(3, 3)],
}

SKIN = {"fair": (0.97, 0.78, 0.66), "pale": (0.98, 0.84, 0.76), "light": (0.93, 0.72, 0.56), "tan": (0.82, 0.58, 0.40),
        "brown": (0.58, 0.38, 0.24), "dark": (0.40, 0.25, 0.16)}
HAIR = {"black": (0.07, 0.06, 0.06), "dark": (0.16, 0.10, 0.07), "brown": (0.28, 0.16, 0.09), "blond": (0.86, 0.68, 0.36),
        "red": (0.62, 0.22, 0.08), "auburn": (0.45, 0.16, 0.08), "silver": (0.86, 0.86, 0.88)}

#           sex, skin,   hair,     coat,                  leather,              dark,                 pants,                pieces
HEROES = {
    "hero_02": ("m", "tan",   "black",  (0.16, 0.22, 0.38), (0.40, 0.27, 0.15), (0.12, 0.10, 0.10), (0.22, 0.20, 0.20), ("beard_short",)),
    "hero_03": ("m", "fair",  "blond",  (0.20, 0.34, 0.20), (0.48, 0.33, 0.18), (0.20, 0.14, 0.09), (0.30, 0.25, 0.18), ("moustache",)),
    "hero_04": ("m", "dark",  "black",  (0.48, 0.14, 0.12), (0.56, 0.40, 0.18), (0.16, 0.11, 0.08), (0.20, 0.17, 0.15), ("hairtop_curls", "beard_full")),
    "hero_05": ("m", "fair",  "red",    (0.33, 0.36, 0.40), (0.52, 0.38, 0.22), (0.18, 0.13, 0.10), (0.26, 0.22, 0.18), ("beard_full", "freckles")),
    "hero_06": ("f", "light", "black",  (0.55, 0.10, 0.12), (0.38, 0.24, 0.14), (0.14, 0.10, 0.08), (0.20, 0.16, 0.14), ("braid_long", "earrings_gold")),
    "hero_07": ("f", "fair",  "blond",  (0.30, 0.48, 0.66), (0.50, 0.36, 0.22), (0.18, 0.14, 0.12), (0.30, 0.28, 0.26), ("ponytail", "side_locks")),
    "hero_08": ("f", "pale",  "auburn", (0.14, 0.38, 0.38), (0.42, 0.28, 0.16), (0.14, 0.12, 0.10), (0.24, 0.22, 0.20), ("bun_low", "side_locks", "freckles")),
    "hero_09": ("f", "brown", "black",  (0.62, 0.46, 0.14), (0.36, 0.22, 0.12), (0.14, 0.10, 0.08), (0.22, 0.18, 0.16), ("hairtop_curls", "curls_long", "earrings_gold")),
    "hero_10": ("f", "light", "silver", (0.36, 0.20, 0.40), (0.30, 0.20, 0.14), (0.12, 0.10, 0.12), (0.20, 0.18, 0.22), ("hair_long", "side_locks", "earrings_silver")),
}
ALLH = ["hero_01"] + list(HEROES)

def recolor_cells(npc, targets):
    """copy the hero palette; each named cell group takes its target colour, keeping each pixel's shade against the
    cell's mean (a cell's light-to-dark detail survives)"""
    import numpy as np
    base = bpy.data.images.load(os.path.join(TEX, "hero.png"), check_existing=False)
    w, h = base.size; cw, ch = w // 8, h // 8
    px = np.array(base.pixels[:], dtype=np.float32).reshape(h, w, 4)
    for group, tgt in targets.items():
        if tgt is None: continue
        for (cx, cy) in CELLS[group]:
            blk = px[cy * ch:(cy + 1) * ch, cx * cw:(cx + 1) * cw, :3]
            lum = blk.mean(axis=2, keepdims=True); m = max(float(lum.mean()), 1e-3)
            k = np.clip(lum / m, 0.55, 1.6)
            px[cy * ch:(cy + 1) * ch, cx * cw:(cx + 1) * cw, :3] = np.clip(np.array(tgt, dtype=np.float32) * k, 0, 1)
    bpy.data.images.remove(base)
    img = bpy.data.images.get("vm_" + npc) or bpy.data.images.new("vm_" + npc, w, h)
    img.scale(w, h); img.pixels[:] = px.ravel()
    img.filepath_raw = os.path.join(TEX, npc + ".png"); img.file_format = 'PNG'; img.save()
    m = body_mat(npc)
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE': n.image = img
    return img

def hero_mats(npc, hair, img=None):
    c = HAIR[hair]
    if img is not None:
        import numpy as np
        w, h = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        cx, cy = CELLS["hair"][0]; cw, ch = w // 8, h // 8
        c = tuple(float(v) ** 2.2 for v in px[cy * ch:(cy + 1) * ch, cx * cw:(cx + 1) * cw, :3].reshape(-1, 3).mean(axis=0))   # the palette is sRGB, a material's colour linear
    MATS.pop("hair_" + npc, None)
    MATS["hair_" + npc] = acc_mat("hair_" + npc, c, 0.95, 0.0)
    for n in ("gold", "silver"): M(n)
    if "freckle" not in MATS: MATS["freckle"] = acc_mat("freckle", (0.55, 0.30, 0.18), 0.8, 0.0)
    return "hair_" + npc

# ---------------------------------------------------------------- hair and face pieces (head box: centre c, half size h;
# the face looks to -Y)

def H(npc): return head_box(npc)

def tube(bm, pts, rx, ry=None, n=14):
    """one smooth tapering tube through the points: rx/ry are the half widths (across x, along y) at each point"""
    ry = ry or rx
    rings = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = Vector((1, 0, 0)); up = d.cross(side).normalized(); side = up.cross(d).normalized()
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n
            ring.append(bm.verts.new(p + side * math.cos(a) * rx[i] + up * math.sin(a) * ry[i]))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(n):
            bm.faces.new((rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k]))
    # rounded ends: a fan to a point just beyond each end ring (no flat caps)
    for ring, p, q in ((rings[0], pts[0], pts[1]), (rings[-1], pts[-1], pts[-2])):
        tip = bm.verts.new(p + (p - q).normalized() * 0.6 * (rx[0] if ring is rings[0] else rx[-1]))
        for k in range(n):
            f = (ring[k], ring[(k + 1) % n], tip)
            bm.faces.new(f if ring is rings[-1] else tuple(reversed(f)))

def beard_short(npc, mat):
    c, h = H(npc)
    def build(bm):
        ball(bm, Vector((0, FACE_Y + 0.05, c.z - h.z * 0.62)), (h.x * 0.58, 0.12, 0.17), 2)
        for s in (-1, 1):
            ball(bm, Vector((s * h.x * 0.5, FACE_Y + 0.14, c.z - h.z * 0.5)), (0.1, 0.1, 0.16), 2)
    part(npc, "beard", "head", build, mat)

def beard_full(npc, mat):
    c, h = H(npc)
    def build(bm):
        ball(bm, Vector((0, FACE_Y + 0.05, c.z - h.z * 0.66)), (h.x * 0.66, 0.15, 0.26), 2)
        ball(bm, Vector((0, FACE_Y + 0.03, c.z - h.z * 0.95)), (h.x * 0.38, 0.13, 0.17), 2)
        for s in (-1, 1):
            ball(bm, Vector((s * h.x * 0.55, FACE_Y + 0.16, c.z - h.z * 0.45)), (0.11, 0.12, 0.22), 2)
        for s in (-1, 1):   # the moustache over it
            ball(bm, Vector((s * 0.11, FACE_Y - 0.03, c.z - h.z * 0.36)), (0.13, 0.06, 0.05))
    part(npc, "beard", "head", build, mat)

def moustache(npc, mat):
    c, h = H(npc)
    def build(bm):
        for s in (-1, 1):
            ball(bm, Vector((s * 0.12, FACE_Y - 0.03, c.z - h.z * 0.36)), (0.14, 0.055, 0.05))
            ball(bm, Vector((s * 0.25, FACE_Y - 0.01, c.z - h.z * 0.44)), (0.05, 0.045, 0.07))
    part(npc, "moustache", "head", build, mat)

def hairtop_curls(npc, mat):
    """tight curls over the crown and back (hidden under hats in the game)"""
    c, h = H(npc)
    def build(bm):
        rnd = random.Random(len(npc) * 13)
        for k in range(90):
            a = rnd.uniform(0, 2 * math.pi); e = rnd.uniform(0.0, 1.5)
            d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
            if d.y < -0.2 and d.z < 0.6: continue                         # the face stays clear
            p = c + Vector((d.x * h.x, d.y * h.y, d.z * h.z)) * 0.97
            r = rnd.uniform(0.075, 0.1)
            ball(bm, p, (r, r, r), 2)
    part(npc, "hairtop_curls", "head", build, mat)

def curls_long(npc, mat):
    """curls falling to the shoulders at the back and sides"""
    c, h = H(npc)
    def build(bm):
        rnd = random.Random(len(npc) * 29)
        for k in range(70):
            a = rnd.uniform(-0.25 * math.pi, 1.25 * math.pi)             # sides and back (+Y is the back)
            x = math.cos(a) * h.x * 0.9; y = math.sin(a) * h.y * 0.95
            if y < -h.y * 0.25: continue
            z = c.z - h.z * rnd.uniform(0.2, 1.05)
            r = rnd.uniform(0.08, 0.11)
            ball(bm, Vector((x, c.y + y, z)), (r, r, r), 2)
    part(npc, "curls_long", "head", build, mat)

def ponytail(npc, mat):
    c, h = H(npc)
    top = Vector((0, c.y + h.y * 0.85, c.z + h.z * 0.12))
    def build(bm):
        pts, r = [], []
        for k in range(9):
            t = k / 8.0
            pts.append(top + Vector((0, 0.04 + 0.3 * t - 0.32 * t * t, -0.9 * t)))
            r.append(0.12 * (1 - 0.6 * t) + 0.04 * math.sin(math.pi * t))
        tube(bm, pts, r, [x * 0.85 for x in r])
    part(npc, "ponytail", "head", build, mat)
    part(npc, "ponytail_tie", "head", lambda bm: torus(bm, top + Vector((0, 0.1, -0.06)), 0.115, 0.03, 12, 4, tilt=math.radians(60)), "leather")

def braid_long(npc, mat):
    c, h = H(npc)
    def build(bm):
        p = Vector((0, c.y + h.y * 0.95, c.z - h.z * 0.25))
        for k in range(9):
            s = 0.13 - 0.007 * k
            ball(bm, p + Vector((0, 0.02 * k, -0.105 * k)), (s, s * 0.9, s * 1.05))
        cyl(bm, p + Vector((0, 0.18, -0.95)), p + Vector((0, 0.19, -1.12)), 0.07, 0.02, 6)
    part(npc, "braid", "head", build, mat)
    part(npc, "braid_tie", "head", lambda bm: torus(bm, Vector((0, c.y + h.y * 0.95 + 0.17, c.z - h.z * 0.25 - 0.9)), 0.07, 0.025, 10, 4), "gold")

def bun_low(npc, mat):
    c, h = H(npc)
    part(npc, "bun", "head", lambda bm: ball(bm, Vector((0, c.y + h.y * 1.05, c.z - h.z * 0.35)), (0.24, 0.2, 0.22), 2), mat)

def side_locks(npc, mat):
    """a lock of hair down each side of the face, to the jaw"""
    c, h = H(npc)
    def build(bm):
        for sx in (-1, 1):
            pts, r = [], []
            for k in range(7):
                t = k / 6.0
                pts.append(Vector((sx * h.x * (0.9 - 0.05 * t), c.y - h.y * 0.33, c.z + h.z * (0.3 - 1.05 * t))))
                r.append(0.085 - 0.04 * t)
            tube(bm, pts, r, [x * 0.75 for x in r], 10)
    part(npc, "side_locks", "head", build, mat)

def hair_long(npc, mat):
    """long straight hair falling from under the head's own hair at the nape to the shoulder blades"""
    c, h = H(npc)
    def build(bm):
        pts, rx, ry = [], [], []
        for k in range(9):
            t = k / 8.0
            pts.append(Vector((0, c.y + h.y * (0.55 + 0.5 * t - 0.4 * t * t), c.z + h.z * (-0.1 - 1.25 * t))))
            rx.append(h.x * (0.78 - 0.25 * t * t)); ry.append(0.16 * (1 - t) + 0.07)
        tube(bm, pts, rx, ry, 16)
    part(npc, "hair_long", "head", build, mat)

FACE_Y = -0.44                 # the face's front on the KayKit Rogue head (measured: the eyes' UV cell, rest pose)
EYE_X, EYE_TOP = 0.26, -0.007   # the eyes' outer edge and top, from the head box's centre

def lashes(npc):
    """a short dark flick at the outer corner of each eye"""
    c, h = H(npc)
    if "lash" not in MATS: MATS["lash"] = acc_mat("lash", (0.03, 0.03, 0.03), 0.9, 0.0)
    def build(bm):
        for s in (-1, 1):
            box(bm, Vector((s * (EYE_X + 0.02), FACE_Y + 0.02, c.z + EYE_TOP - 0.005)), (0.07, 0.025, 0.022), rot=(0, s * math.radians(-28), 0))
    part(npc, "lashes", "head", build, "lash")

def earrings(npc, mat):
    c, h = H(npc)
    def build(bm):
        for s in (-1, 1):
            torus(bm, Vector((s * h.x * 0.98, c.y + 0.02, c.z - h.z * 0.38)), 0.045, 0.012, 12, 4, tilt=math.radians(90))
    part(npc, "earrings", "head", build, mat)

def freckles(npc, mat="freckle"):
    c, h = H(npc)
    def build(bm):
        rnd = random.Random(7)
        for s in (-1, 1):
            for k in range(5):
                x = s * (0.24 + rnd.uniform(-0.05, 0.05)); z = c.z - 0.17 + rnd.uniform(-0.03, 0.03)
                ball(bm, Vector((x, FACE_Y + 0.012, z)), (0.014, 0.008, 0.014))
    part(npc, "freckles", "head", build, mat)

HERO_PIECES = {"beard_short": beard_short, "beard_full": beard_full, "moustache": moustache, "hairtop_curls": hairtop_curls,
               "curls_long": curls_long, "ponytail": ponytail, "braid_long": braid_long, "bun_low": bun_low,
               "side_locks": side_locks, "hair_long": hair_long,
               "earrings_gold": lambda n, m: earrings(n, "gold"), "earrings_silver": lambda n, m: earrings(n, "silver"),
               "freckles": lambda n, m: freckles(n)}

def hero_one(npc):
    BASES[npc] = "hero"
    load(npc)
    if npc == "hero_01":
        img = bpy.data.images.load(os.path.join(TEX, "hero.png"), check_existing=True)
        for n in body_mat(npc).node_tree.nodes:
            if n.type == 'TEX_IMAGE': n.image = img
        return
    sex, skin, hair, coat, leather, dark, pants, pieces = HEROES[npc]
    img = recolor_cells(npc, {"hair": HAIR[hair], "skin": SKIN[skin], "coat": coat, "leather": leather, "dark": dark, "pants": pants})
    M("leather")
    hm = hero_mats(npc, hair, img)
    if sex == "f": lashes(npc)
    for p in pieces: HERO_PIECES[p](npc, hm)
    for o in bpy.data.objects:
        if o.name.startswith("A_" + npc) and o.type == 'MESH':
            for p in o.data.polygons: p.use_smooth = True

for _n in ALLH: PEOPLE[_n] = (lambda n=_n: hero_one(n))

def hero_sheet(names=None, cell=420, cols=5):
    """front three-quarter, back and a face close-up of each: Blender/previews/heroes_{34,back,face}.png"""
    import numpy as np
    names = names or ALLH
    views = {"34": ((2.6, -6.4, 2.6), (0, 0, 1.2)), "back": ((-2.6, 6.0, 2.4), (0, 0, 1.2)), "face": ((1.1, -3.0, 1.95), (0, 0, 1.62))}
    sc = bpy.context.scene; cam = bpy.data.objects["PrevCam"]; sc.camera = cam
    for n in names:
        make(n)
        for o in bpy.data.objects:
            if o.type in ('ARMATURE', 'MESH'): o.hide_render = not (o.name.startswith("V_" + n) or o.name.startswith("A_" + n))
        for tag, (pos, look) in views.items():
            cam.location = Vector(pos); cam.rotation_euler = (Vector(look) - cam.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(PREV, n + "_" + tag + ".png")
            bpy.ops.render.render(write_still=True)
    paths = []
    for tag in views:
        rows = (len(names) + cols - 1) // cols
        big = np.zeros((rows * cell, cols * cell, 4), dtype=np.float32); big[..., 3] = 1
        for k, n in enumerate(names):
            img = bpy.data.images.load(os.path.join(PREV, n + "_" + tag + ".png"), check_existing=False)
            w, h = img.size; hh = int(cell * h / w); img.scale(cell, hh)
            px = np.array(img.pixels[:], dtype=np.float32).reshape(hh, cell, 4)
            bpy.data.images.remove(img)
            y_off = max(0, (hh - cell) // 2); px = px[y_off:y_off + cell]
            r, c = divmod(k, cols); y0 = (rows - 1 - r) * cell
            big[y0:y0 + px.shape[0], c * cell:(c + 1) * cell] = px
        out = bpy.data.images.new("HeroSheet", cols * cell, rows * cell); out.pixels = big.ravel()
        p = os.path.join(PREV, "heroes_" + tag + ".png")
        out.filepath_raw = p; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out); paths.append(p)
    return paths

def export_heroes(names=None):
    out = {}
    for n in names or list(HEROES):
        make(n); out[n] = export(n)
    return out

PORTRAITS = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\HeroPortraits"

def portraits(names=None, size=256):
    """each hero's face on a clear background, square: Art/Resources/HeroPortraits/hero_NN.png (the menus' portraits)"""
    os.makedirs(PORTRAITS, exist_ok=True)
    sc = bpy.context.scene; cam = bpy.data.objects["PrevCam"]; sc.camera = cam
    old = (sc.render.resolution_x, sc.render.resolution_y, sc.render.film_transparent, sc.render.resolution_percentage)
    sc.render.resolution_x = sc.render.resolution_y = size; sc.render.resolution_percentage = 100; sc.render.film_transparent = True
    sc.render.image_settings.color_mode = 'RGBA'
    for n in names or ALLH:
        make(n)
        for o in bpy.data.objects:
            if o.type in ('ARMATURE', 'MESH'): o.hide_render = not (o.name.startswith("V_" + n) or o.name.startswith("A_" + n))
        cam.location = Vector((0.9, -3.3, 1.75)); cam.rotation_euler = (Vector((0, 0, 1.58)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PORTRAITS, n + ".png")
        bpy.ops.render.render(write_still=True)
    sc.render.resolution_x, sc.render.resolution_y, sc.render.film_transparent, sc.render.resolution_percentage = old

def hair_colours():
    """the hair pieces' colours, for the Unity builder's accessory materials"""
    out = {}
    for n in HEROES:
        make(n)
        m = MATS["hair_" + n]; c = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
        out["hair_" + n] = [round(c[0], 4), round(c[1], 4), round(c[2], 4)]
    return out
