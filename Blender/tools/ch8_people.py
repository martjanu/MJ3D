# Chapter VIII, the Greyspine's people (2026-10-29), on Chapter VII's tools (ch7_people.py -> ch6 -> act3: a KayKit
# body on the shared V rig, its palette recoloured, accessories parented to bones, in materials the Unity side knows).
#   Wren Morne   wren: Vaelor's younger sister, a mage of Emberfall's tower: the young rogue body (no beard, unlike
#                mage_f), recoloured in the tower's deep blue and warm brown, a long lapis cloak, a satchel of a
#                mage's things, a blue crystal at her throat
# Run headless with Blender/Nyx.blend (its preview camera and lights):
#   blender -b Blender/Nyx.blend --python-expr "exec(open(r'...\ch8_people.py').read()); people_sheet8()"
exec(open(r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools\ch7_people.py").read())

@piece
def lapis_cloak(npc):
    part(npc, "cloak", "chest", lambda bm: cloak(bm, 1.4, 0.22, 0.33, 0.8, 0.3), "lapis")

@piece
def crystal_pendant(npc):
    part(npc, "pendant_cord", "chest", lambda bm: box(bm, Vector((0, -0.33, 1.3)), (0.012, 0.012, 0.12)), "leather_black")
    part(npc, "pendant", "chest", lambda bm: ball(bm, Vector((0, -0.355, 1.2)), (0.035, 0.025, 0.055)), "ice_crystal")

EIGHT = {
    "wren": ("commoner_f", ("apron", "scarf"), [(170, 270, 0.15, (0.16, 0.24, 0.48)), (330, 14, 0.2, (0.42, 0.3, 0.2)), (45, 160, 0.2, (0.2, 0.3, 0.55))],
             ("lapis_cloak", "satchel", "crystal_pendant")),
}

for _n in EIGHT:
    WILD[_n] = EIGHT[_n]
    PEOPLE[_n] = (lambda n=_n: wild_one(n))

def people_sheet8():
    """Wren from the front three-quarter and the back: Blender/previews/ch8_people.png"""
    import numpy as np
    files = []
    for n in EIGHT:
        make(n); render(n)
        files += [os.path.join(PREV, n + "_34.png"), os.path.join(PREV, n + "_back.png")]
    imgs = [bpy.data.images.load(f, check_existing=False) for f in files]
    w, h = imgs[0].size
    big = np.zeros((h, w * len(imgs), 4), dtype=np.float32)
    for k, img in enumerate(imgs):
        big[:, k * w:(k + 1) * w] = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        bpy.data.images.remove(img)
    out = bpy.data.images.new("C8Sheet", w * len(imgs), h); out.pixels = big.ravel()
    path = os.path.join(PREV, "ch8_people.png")
    out.filepath_raw = path; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return path
