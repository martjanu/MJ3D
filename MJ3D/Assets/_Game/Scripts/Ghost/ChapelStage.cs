using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The ship's chapel (hold floor 12) and its puzzle. Four statues of the old watch stand against the walls —
    /// the Lookout (north), the Gunner (east), the Helmsman (south) and the Chaplain (west), who holds the manuscript.
    /// A round rope carpet with a brass compass rose lies in the middle, a brazier between it and each statue, a floor
    /// plate at each compass point. Three coloured lamp-glasses are hidden about the side rooms, and three letters
    /// and the manuscript say what to do with them:
    ///  1. the red glass in the Lookout's brazier, the blue in the Gunner's, the gold in the Helmsman's; the Chaplain's stays dark;
    ///  2. turn every statue to face the compass (click a statue to turn it a quarter);
    ///  3. walk the plates as the watch was called: Lookout, Gunner, Helmsman, Chaplain (N, E, S, W).
    /// A wrong plate puts the lights out (−5 sanity) and starts the walk over. Solved, the compass opens and the
    /// Gunner's Flint rises on its pedestal.
    /// </summary>
    public class ChapelStage : MonoBehaviour
    {
        public const string DoneFlag = "c4_chapel_done";
        const string GlassKey = "c4_chapel_glass", FaceKey = "c4_chapel_face";   // numbers: glass<i> = colour in brazier i (0 none, 1 red, 2 blue, 3 gold); face<i> = statue facing 0..3
        public static readonly string[] GlassIds = { "item_glass_red", "item_glass_blue", "item_glass_gold" };
        static readonly Color[] GlassColors = { Color.black, new Color(1f, 0.25f, 0.15f), new Color(0.3f, 0.5f, 1f), new Color(1f, 0.8f, 0.3f) };
        static readonly int[] Wanted = { 1, 2, 3, 0 };   // N red, E blue, S gold, W dark
        static readonly int[] Order = { 0, 1, 2, 3 };
        /// <summary>Which glass (index into <see cref="GlassIds"/>) each side room hides: 0 the Lookout's room (red, sea-chest),
        /// 1 the Helmsman's cabin (gold, on the hook), 2 the Gunner's store (blue, behind the powder crates).</summary>
        static readonly int[] RoomGlass = { 0, 2, 1 };

        FloorLayout L;
        readonly Light[] fires = new Light[4];
        readonly Renderer[] flames = new Renderer[4];
        readonly Transform[] statues = new Transform[4];
        readonly Renderer[] plates = new Renderer[4];
        readonly Material[] plateMats = new Material[4];
        int step;
        bool live, done;
        float lastPlate;

        static World.GameSession S => World.GameSession.Current;
        int Glass(int i) => S != null ? S.Flags.Number(GlassKey + i, 0) : 0;
        int Facing(int i) => S != null ? S.Flags.Number(FaceKey + i, (i * 7 + 1) % 4) : 0;

        public static ChapelStage Build(FloorLayout L, ShipHoldLook look, Transform parent)
        {
            var go = new GameObject("Chapel");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<ChapelStage>();
            st.L = L;
            st.Setup(look);
            return st;
        }

        static Material Unlit(Color c) => Core.RuntimeMaterials.Unlit(c);

        void Setup(ShipHoldLook look)
        {
            var s = S;
            done = s != null && s.Flags.Has(DoneFlag);
            Vector3 centre = L.CellToWorld(Chapel.Centre);
            // the carpet and the compass rose
            if (World.PropModels.Place("Galleon/GL_ChapelRose", transform, centre, Quaternion.identity) == null)   // the carpet and the brass rose (Blender), north red
            {
                var carpet = PropFactory.Primitive(PrimitiveType.Cylinder, "Carpet", transform, Vector3.zero, new Vector3(9f, 0.02f, 9f), new Color(0.4f, 0.3f, 0.2f));
                carpet.transform.position = centre + Vector3.up * 0.01f;
                if (look != null && look.rope != null) { var r = carpet.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = look.rope; }
                var rose = PropFactory.Primitive(PrimitiveType.Cylinder, "Compass Rose", transform, Vector3.zero, new Vector3(2.4f, 0.015f, 2.4f), new Color(0.6f, 0.48f, 0.25f));
                rose.transform.position = centre + Vector3.up * 0.03f;
                for (int k = 0; k < 4; k++)
                {
                    var pt = PropFactory.Primitive(PrimitiveType.Cube, "Point", transform, Vector3.zero, new Vector3(0.18f, 0.012f, 1.1f), k == 0 ? new Color(0.85f, 0.2f, 0.15f) : new Color(0.25f, 0.2f, 0.14f));
                    pt.transform.position = centre + Vector3.up * 0.045f + Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward * 0.6f;
                    pt.transform.rotation = Quaternion.Euler(0f, k * 90f, 0f);
                }
            }
            // statues, braziers, plates
            for (int i = 0; i < 4; i++)
            {
                Statue(i, look);
                Brazier(i, look);
                Plate(i);
            }
            // the side rooms: a table with a letter in each, the glasses hidden about them
            for (int r = 0; r < 3; r++) SideRoom(r, look);
            // the flint's pedestal: closed until the compass opens
            RelicPedestal.Make(transform, centre, Seals.All[3].relicId, "c4_flint_taken", DoneFlag, Seals.All[3].glow).name = "Compass Pedestal";
            foreach (Transform c in transform) if (c.name == "Compass Pedestal") { c.gameObject.SetActive(done); pedestal = c.gameObject; }
            // candle light so the room reads at all
            var l = new GameObject("Chapel Light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = centre + Vector3.up * 4f;
            l.type = LightType.Point; l.color = new Color(0.9f, 0.75f, 0.55f); l.intensity = 1.1f; l.range = 16f; l.shadows = LightShadows.None;
            Refresh();
        }
        GameObject pedestal;

        // ---------------- the room ----------------

        /// <summary>The statue models in Resources/ChapelStatues, in <c>Chapel.StatueNames</c> order.</summary>
        static readonly string[] StatueModels = { "CS_Lookout", "CS_Gunner", "CS_Helmsman", "CS_Chaplain" };

        void Statue(int i, ShipHoldLook look)
        {
            Vector3 p = L.CellToWorld(Chapel.Statues[i]);
            var root = PropFactory.InteractableRoot(Chapel.StatueNames[i], transform, p, new Vector3(1.4f, 3f, 1.4f));
            // the stone statue on its plinth (Blender, approved 2026-10-28); the old primitive figure only if it's missing
            var model = Resources.Load<GameObject>("ChapelStatues/" + StatueModels[i]);
            if (model != null)
            {
                var m = Instantiate(model, root.transform, false);
                m.name = "Statue"; m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);   // the root's own box is the click target
                root.transform.rotation = Quaternion.Euler(0f, Facing(i) * 90f, 0f);
                statues[i] = root.transform;
                var ms = root.AddComponent<ChapelStatue>(); ms.stage = this; ms.index = i;
                return;
            }
            var stone = new Color(0.55f, 0.53f, 0.5f);
            PropFactory.Primitive(PrimitiveType.Cube, "Plinth", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.3f, 0.6f, 1.3f), new Color(0.35f, 0.33f, 0.3f));
            var fig = new GameObject("Figure").transform; fig.SetParent(root.transform, false); fig.localPosition = Vector3.up * 0.6f;
            PropFactory.Primitive(PrimitiveType.Capsule, "Body", fig, new Vector3(0f, 1f, 0f), new Vector3(0.7f, 0.85f, 0.5f), stone);
            PropFactory.Primitive(PrimitiveType.Sphere, "Head", fig, new Vector3(0f, 2.05f, 0f), Vector3.one * 0.42f, stone);
            switch (i)
            {
                case 0: PropFactory.Primitive(PrimitiveType.Cylinder, "Spyglass", fig, new Vector3(0.25f, 1.95f, 0.45f), new Vector3(0.1f, 0.3f, 0.1f), stone).transform.localRotation = Quaternion.Euler(80f, 0f, 0f); break;
                case 1: PropFactory.Primitive(PrimitiveType.Cylinder, "Linstock", fig, new Vector3(0.4f, 1.1f, 0.2f), new Vector3(0.08f, 1.1f, 0.08f), stone); break;
                case 2: PropFactory.Primitive(PrimitiveType.Cylinder, "Wheel", fig, new Vector3(0f, 1.1f, 0.5f), new Vector3(0.9f, 0.04f, 0.9f), stone).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); break;
                case 3:
                    var book = PropFactory.Primitive(PrimitiveType.Cube, "Manuscript", fig, new Vector3(0f, 1.25f, 0.45f), new Vector3(0.5f, 0.06f, 0.4f), new Color(0.85f, 0.8f, 0.65f));
                    book.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                    break;
            }
            root.transform.rotation = Quaternion.Euler(0f, Facing(i) * 90f, 0f);
            statues[i] = root.transform;
            var st = root.AddComponent<ChapelStatue>(); st.stage = this; st.index = i;
        }

        void Brazier(int i, ShipHoldLook look)
        {
            Vector3 p = L.CellToWorld(Chapel.Braziers[i]);
            var root = PropFactory.InteractableRoot("Brazier of " + Chapel.StatueNames[i].Substring(4), transform, p, new Vector3(1f, 1.6f, 1f));
            var iron = look != null ? look.iron : null;
            if (World.PropModels.Local("Galleon/GL_Brazier", root.transform, Vector3.zero, Quaternion.identity, Vector3.one * 0.92f) == null)   // its rim at 1.06
            {
                PropFactory.Primitive(PrimitiveType.Cylinder, "Leg", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.12f, 0.5f, 0.12f), new Color(0.15f, 0.15f, 0.16f));
                var bowl = PropFactory.Primitive(PrimitiveType.Cylinder, "Bowl", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.7f, 0.12f, 0.7f), new Color(0.15f, 0.15f, 0.16f));
                if (iron != null) { var r = bowl.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = iron; }
            }
            var flame = PropFactory.Primitive(PrimitiveType.Sphere, "Flame", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.6f, 0.5f), Color.white);
            flames[i] = flame.GetComponent<Renderer>(); flames[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fires[i] = new GameObject("Fire").AddComponent<Light>(); fires[i].transform.SetParent(root.transform, false); fires[i].transform.localPosition = new Vector3(0f, 1.8f, 0f);
            fires[i].type = LightType.Point; fires[i].range = 9f; fires[i].shadows = LightShadows.None;
            var b = root.AddComponent<ChapelBrazier>(); b.stage = this; b.index = i;
        }

        void Plate(int i)
        {
            Vector3 p = L.CellToWorld(Chapel.Plates[i]);
            // the bronze plate (Blender); its face is the part that lights up
            var g = World.PropModels.Place("Galleon/GL_CompassPlate", transform, p, Quaternion.identity);
            var face = World.PropModels.Part(g, "GL_CompassPlate_Face");
            if (face != null) { g.name = "Plate " + i; plates[i] = face; }
            else
            {
                if (g != null) Destroy(g);
                g = PropFactory.Primitive(PrimitiveType.Cylinder, "Plate " + i, transform, Vector3.zero, new Vector3(1.3f, 0.03f, 1.3f), new Color(0.5f, 0.45f, 0.3f));
                g.transform.position = p + Vector3.up * 0.05f;
                plates[i] = g.GetComponent<Renderer>();
            }
            plateMats[i] = Unlit(new Color(0.4f, 0.35f, 0.25f));
            plates[i].SetPropertyBlock(null); plates[i].sharedMaterial = plateMats[i];
            var t = g.AddComponent<ChapelPlate>(); t.stage = this; t.index = i;
        }

        static readonly string[] Letters =
        {
            "— from the Lookout's sea-chest —\n\nTo whoever reads this: we hid the glasses when the quartermaster began his work. Mine, the RED, I put in the chest under my hammock, here. The Gunner's BLUE is in the stern store, behind the crates — you'll have to shift them. The Helmsman's GOLD hangs on the hook in his cabin.\n\nLight the braziers as the Chaplain's book says, and the compass will open. God keep you.",
            "— the Helmsman's hand —\n\nShe was turning into the gold of the sunset when it happened. I will not write what. Turn the four of us to face the compass again — the quartermaster turned us away from each other, so we could not see.\n\nThe gold glass is on the hook by my cot.",
            "— scratched on a board, the Gunner's —\n\nBLUE for me, behind the powder crates. Shift the crates. Then walk the rose as the watch was called, one plate each, and not one out of turn: the one who SEES first, the one who ANSWERS, the one who STEERS, and last the one who PRAYS.",
        };

        public const string Manuscript =
            "Four stood the last watch when she went down.\nThe Lookout saw the red sky first;\nthe Gunner answered it with blue fire;\nthe Helmsman turned her into the gold of the sunset;\nand the Chaplain prayed in the dark.\n\nLight them so, each at his own feet, and the Chaplain's unlit, and turn their faces to the compass, that they may see one another again.\n\nThen walk the rose as the watch was called: the one who sees, the one who answers, the one who steers, and last the one who prays.\n\nAnd the compass shall open, and give up what the Gunner left in it.";

        void SideRoom(int r, ShipHoldLook look)
        {
            var room = Chapel.Rooms[r];
            Vector3 c = new Vector3((room.xMin + room.xMax) * 0.5f * L.cellSize, 0f, (room.yMin + room.yMax) * 0.5f * L.cellSize);
            var wood = look != null ? look.wood : null;
            // a table with a letter on it
            if (World.PropModels.Place("Galleon/GL_ChapelTable", transform, c, Quaternion.identity) == null)
            {
                var table = PropFactory.Primitive(PrimitiveType.Cube, "Table", transform, Vector3.zero, new Vector3(1.4f, 0.08f, 0.9f), new Color(0.4f, 0.3f, 0.2f));
                table.transform.position = c + Vector3.up * 0.8f;
                if (wood != null) { var rr = table.GetComponent<Renderer>(); rr.SetPropertyBlock(null); rr.sharedMaterial = wood; }
                foreach (var o in new[] { new Vector3(-0.6f, 0f, -0.35f), new Vector3(0.6f, 0f, -0.35f), new Vector3(-0.6f, 0f, 0.35f), new Vector3(0.6f, 0f, 0.35f) })
                    PropFactory.Primitive(PrimitiveType.Cube, "Leg", transform, Vector3.zero, new Vector3(0.08f, 0.8f, 0.08f), new Color(0.3f, 0.22f, 0.15f)).transform.position = c + o + Vector3.up * 0.4f;
            }
            var paper = PropFactory.InteractableRoot("Letter", transform, c + Vector3.up * 0.85f, new Vector3(0.6f, 0.2f, 0.5f));
            if (World.PropModels.Local("Galleon/GL_Letter", paper.transform, Vector3.zero, Quaternion.Euler(0f, 15f, 0f)) == null)
                PropFactory.Primitive(PrimitiveType.Cube, "Page", paper.transform, Vector3.zero, new Vector3(0.4f, 0.01f, 0.5f), new Color(0.9f, 0.86f, 0.72f)).transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
            var pg = paper.AddComponent<ReadablePage>(); pg.title = "A letter"; pg.text = Letters[r];
            var cl = new GameObject("Candle").AddComponent<Light>(); cl.transform.SetParent(transform, false); cl.transform.position = c + Vector3.up * 1.6f;
            cl.type = LightType.Point; cl.color = new Color(1f, 0.75f, 0.45f); cl.intensity = 1f; cl.range = 6f; cl.shadows = LightShadows.None;
            // the glass hidden here
            var s = S;
            string flag = "c4_glass_" + r + "_taken";
            if (s != null && s.Flags.Has(flag)) return;
            Vector3 at;
            if (r == 0) { at = c + new Vector3(-1.6f, 0f, 1.2f); Chest(at, look); at += Vector3.up * 0.75f; }
            else if (r == 1) { at = c + new Vector3(1.5f, 1.5f, -1.2f); if (World.PropModels.Place("Galleon/GL_WallHook", transform, at + Vector3.up * 0.2f, Quaternion.identity) == null) PropFactory.Primitive(PrimitiveType.Cube, "Hook", transform, Vector3.zero, new Vector3(0.05f, 0.05f, 0.25f), new Color(0.2f, 0.2f, 0.2f)).transform.position = at + Vector3.up * 0.2f; }
            else { at = c + new Vector3(1.3f, 0f, 1.0f); Crates(at + new Vector3(-0.9f, 0f, -0.3f), look, r); at += Vector3.up * 0.3f; }
            var glass = PropFactory.InteractableRoot("Lamp Glass", transform, at, new Vector3(0.5f, 0.5f, 0.5f));
            int gi = RoomGlass[r];   // as the letters say: the Lookout's red, the Helmsman's gold on his hook, the Gunner's blue behind the crates
            // drawn as the item's own icon, floating and glowing in its colour
            if (Services.TryGet(out GameDatabase gdb) && gdb.FindItem(GlassIds[gi]) is ItemDefinition gdef && gdef.Icon != null)
            {
                var mk = new GameObject("Icon").transform; mk.SetParent(glass.transform, false); mk.localPosition = new Vector3(0f, -0.75f, 0f); mk.localScale = Vector3.one * 0.7f;
                var gc = GlassColors[gi + 1];
                mk.gameObject.AddComponent<ChartFindMarker>().Show(gdef.Icon, Color.Lerp(gc, Color.white, 0.25f), new Color(gc.r, gc.g, gc.b, 0.45f));
            }
            var gl = new GameObject("Glow").AddComponent<Light>(); gl.transform.SetParent(glass.transform, false); gl.transform.localPosition = Vector3.up * 0.3f;
            gl.type = LightType.Point; gl.color = GlassColors[gi + 1]; gl.intensity = 0.7f; gl.range = 2.5f; gl.shadows = LightShadows.None;
            var pick = glass.AddComponent<GlassPickup>(); pick.itemId = GlassIds[gi]; pick.flag = flag; pick.blockedBy = r == 2 ? crateBlock : null;
        }
        GameObject crateBlock;

        void Chest(Vector3 at, ShipHoldLook look)
        {
            if (World.PropModels.Place("Galleon/GL_SeaChestOpen", transform, at, Quaternion.identity) != null) return;   // the Lookout's chest, standing open
            var box = PropFactory.Primitive(PrimitiveType.Cube, "Sea-Chest", transform, Vector3.zero, new Vector3(1.1f, 0.7f, 0.75f), new Color(0.3f, 0.22f, 0.14f));
            box.transform.position = at + Vector3.up * 0.35f;
            var lid = PropFactory.Primitive(PrimitiveType.Cube, "Lid", transform, Vector3.zero, new Vector3(1.15f, 0.1f, 0.8f), new Color(0.2f, 0.18f, 0.16f));
            lid.transform.position = at + Vector3.up * 0.95f + Vector3.back * 0.3f; lid.transform.rotation = Quaternion.Euler(-70f, 0f, 0f);
        }

        void Crates(Vector3 at, ShipHoldLook look, int r)
        {
            // powder crates in front of the glass: click to shove them aside
            var root = PropFactory.InteractableRoot("Powder Crates", transform, at, new Vector3(1.4f, 1.4f, 1.2f));
            if (World.PropModels.Local("Galleon/GL_PowderCrates", root.transform) == null)   // three marked powder crates (Blender)
                for (int k = 0; k < 3; k++)
                {
                    var g = PropFactory.Primitive(PrimitiveType.Cube, "Crate", root.transform, new Vector3((k % 2) * 0.5f - 0.25f, 0.4f + (k / 2) * 0.8f, (k % 2) * 0.1f), Vector3.one * 0.8f, new Color(0.38f, 0.3f, 0.2f));
                    if (look != null && look.wood != null) { var rr = g.GetComponent<Renderer>(); rr.SetPropertyBlock(null); rr.sharedMaterial = look.wood; }
                }
            var block = root.AddComponent<UnityEngine.AI.NavMeshObstacle>(); block.carving = true; block.size = new Vector3(1.3f, 1.4f, 1f); block.center = new Vector3(0f, 0.7f, 0f);
            root.AddComponent<PushableCrates>();
            crateBlock = root;
        }

        // ---------------- the puzzle ----------------

        public void Refresh()
        {
            bool allGlass = true, allFacing = true;
            for (int i = 0; i < 4; i++)
            {
                int g = Glass(i);
                if (g != Wanted[i]) allGlass = false;
                if (Facing(i) != 0) allFacing = false;   // 0 = facing the compass (each statue's forward is toward the centre at facing 0)
                var c = GlassColors[g];
                bool lit = g != 0;
                if (fires[i] != null) { fires[i].enabled = lit; fires[i].color = c; fires[i].intensity = 2.2f; }
                if (flames[i] != null) { flames[i].enabled = lit; flames[i].sharedMaterial = Unlit(c); }
                if (statues[i] != null) statues[i].rotation = Quaternion.LookRotation(Dir(i)) * Quaternion.Euler(0f, Facing(i) * 90f, 0f);
            }
            live = allGlass && allFacing && !done;
            for (int i = 0; i < 4; i++)
                if (plateMats[i] != null) plateMats[i].SetColor("_BaseColor", done ? new Color(1f, 0.9f, 0.6f) : live ? (i < step ? new Color(1f, 0.85f, 0.4f) : new Color(0.75f, 0.65f, 0.4f)) : new Color(0.3f, 0.27f, 0.2f));
            if (live && step == 0 && !announcedLive) { announcedLive = true; UIMessageEvent.Show("The four look at one another across the compass, and the plates at its points glow faintly. Walk them as the watch was called.", new Color(1f, 0.9f, 0.7f)); }
        }
        bool announcedLive;

        Vector3 Dir(int i)
        {
            Vector3 centre = L.CellToWorld(Chapel.Centre), p = L.CellToWorld(Chapel.Statues[i]);
            Vector3 d = centre - p; d.y = 0f; return d.normalized;
        }

        public void TurnStatue(int i)
        {
            if (done) return;
            if (S != null) S.Flags.SetNumber(FaceKey + i, (Facing(i) + 1) % 4);
            AudioDirector.Play(SfxKind.Lever, 0.8f, 0.6f, statues[i].position);
            step = 0;
            Refresh();
            if (Facing(i) == 0) UIMessageEvent.Show(Chapel.StatueNames[i] + " faces the compass.", new Color(0.9f, 0.88f, 0.8f));
        }

        /// <summary>Put a glass in (or take the one out of) brazier i.</summary>
        public void UseBrazier(int i, Hero hero)
        {
            if (done || hero == null) return;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            int have = Glass(i);
            if (have != 0)
            {
                var back = db.FindItem(GlassIds[have - 1]);
                if (back != null && inv.Bag.Add(new ItemInstance(back, 1)) > 0) { S.Flags.SetNumber(GlassKey + i, 0); step = 0; Refresh(); UIMessageEvent.Show("You lift the " + back.displayName.ToLowerInvariant() + " out. The brazier goes dark.", new Color(0.85f, 0.85f, 0.8f)); }
                return;
            }
            // which glasses do you carry? the first one in the bag goes in (take it out again to swap)
            for (int g = 0; g < 3; g++)
            {
                var d = db.FindItem(GlassIds[g]);
                if (d != null && inv.CountOf(d) > 0)
                {
                    inv.RemoveItems(d, 1);
                    S.Flags.SetNumber(GlassKey + i, g + 1);
                    AudioDirector.Play(SfxKind.HitMagic, 0.6f, 1.2f, fires[i].transform.position);
                    step = 0;
                    Refresh();
                    UIMessageEvent.Show("You set the " + d.displayName.ToLowerInvariant() + " over the coals. " + (g == 0 ? "Red" : g == 1 ? "Blue" : "Gold") + " light fills that side of the chapel.", GlassColors[g + 1]);
                    return;
                }
            }
            UIMessageEvent.Show("An iron brazier, cold. A coloured lamp-glass would sit in it. (The letters in the side rooms say where they are.)", new Color(0.8f, 0.8f, 0.75f));
        }

        public void StepPlate(int i)
        {
            if (done || Time.time - lastPlate < 0.6f) return;
            lastPlate = Time.time;
            if (!live) return;
            if (i == Order[step])
            {
                step++;
                AudioDirector.Play(SfxKind.UiConfirm, 0.8f, 0.8f + step * 0.1f);
                if (step >= 4) StartCoroutine(Solve());
                else Refresh();
            }
            else
            {
                step = 0;
                AudioDirector.Play(SfxKind.Whisper, 1f, 0.7f);
                var mind = HeroSanity.Current;
                if (mind != null) mind.Fright(5f, "The lights go out, all four at once, and a whisper goes round the walls. Wrong. Begin again.", false);
                StartCoroutine(Flicker());
            }
        }

        IEnumerator Flicker()
        {
            for (int k = 0; k < 4; k++) if (fires[k] != null) fires[k].enabled = false;
            yield return new WaitForSeconds(1.2f);
            Refresh();
        }

        IEnumerator Solve()
        {
            done = true;
            World.GameSession.Mark(DoneFlag);
            Refresh();
            AudioDirector.Play(SfxKind.Victory, 0.8f, 1f);
            Vector3 centre = L.CellToWorld(Chapel.Centre);
            for (int k = 0; k < 4; k++) if (fires[k] != null) { fires[k].enabled = true; fires[k].color = Color.white; fires[k].intensity = 4f; }
            VFX.SpellVfx.HolyLight(centre + Vector3.up * 0.3f, 5f);
            UIMessageEvent.Show("All four braziers flare white. The compass rose turns, sinks — and rises again as a pedestal, the Gunner's Flint lying on it.", new Color(1f, 0.95f, 0.8f));
            yield return new WaitForSeconds(1.2f);
            if (pedestal != null) pedestal.SetActive(true);
            Refresh();
        }
    }

    public class ChapelStatue : MonoBehaviour, IInteractable
    {
        public ChapelStage stage; public int index;
        public const string BookReadFlag = "c4_chapel_book_read";
        public float InteractRange => 2.4f; public Vector3 InteractPoint => transform.position; public bool CanInteract => true;
        public void Interact(Hero hero)
        {
            if (hero == null) return;
            hero.Movement.Stop();
            // the Chaplain holds his book: the first click reads it, after that he turns like the others
            var ss = World.GameSession.Current;
            if (index == 3 && ss != null && !ss.Flags.Has(BookReadFlag))
            {
                ss.Flags.Set(BookReadFlag, true);
                ReadablePage.Show("The Chaplain's Book", ChapelStage.Manuscript);
                UIMessageEvent.Show("(Click the Chaplain again to turn him; Shift+click him to read his book.)", new Color(0.85f, 0.85f, 0.8f));
                return;
            }
            if (index == 3 && Core.GameInput.ShiftHeld) { ReadablePage.Show("The Chaplain's Book", ChapelStage.Manuscript); return; }
            stage.TurnStatue(index);
        }
    }

    public class ChapelBrazier : MonoBehaviour, IInteractable
    {
        public ChapelStage stage; public int index;
        public float InteractRange => 2f; public Vector3 InteractPoint => transform.position; public bool CanInteract => true;
        public void Interact(Hero hero) { if (hero == null) return; hero.Movement.Stop(); stage.UseBrazier(index, hero); }
    }

    public class ChapelPlate : MonoBehaviour
    {
        public ChapelStage stage; public int index;
        bool on;
        void Update()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            bool now = d.sqrMagnitude < 0.9f * 0.9f;
            if (now && !on) stage.StepPlate(index);
            on = now;
        }
    }

    public class GlassPickup : MonoBehaviour, IInteractable
    {
        public string itemId, flag; public GameObject blockedBy;
        public float InteractRange => 2f; public Vector3 InteractPoint => transform.position; public bool CanInteract => true;
        public void Interact(Hero hero)
        {
            if (hero == null) return;
            if (blockedBy != null) { UIMessageEvent.Show("Powder crates are stacked in front of it. Shift them first.", new Color(0.85f, 0.85f, 0.8f)); return; }
            if (!Services.TryGet(out GameDatabase db)) return;
            var d = db.FindItem(itemId); var inv = hero.GetComponent<HeroInventory>();
            if (d == null || inv == null) return;
            if (inv.Bag.Add(new ItemInstance(d, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full."); return; }
            World.GameSession.Current?.Flags.Set(flag, true);
            AudioDirector.Play(SfxKind.Pickup, 0.7f, 1.1f, transform.position);
            UIMessageEvent.Show("You take the " + d.displayName.ToLowerInvariant() + ".", new Color(0.95f, 0.9f, 0.75f));
            Destroy(gameObject);
        }
    }

    public class PushableCrates : MonoBehaviour, IInteractable
    {
        bool moved;
        public float InteractRange => 2f; public Vector3 InteractPoint => transform.position; public bool CanInteract => !moved;
        public void Interact(Hero hero)
        {
            if (moved || hero == null) return;
            moved = true;
            StartCoroutine(Shove());
        }
        IEnumerator Shove()
        {
            AudioDirector.Play(SfxKind.Creak, 0.8f, 1.1f, transform.position);
            Vector3 a = transform.position, b = a + Vector3.back * 1.6f;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.2f) { transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            transform.position = b;
            foreach (var g in FindObjectsByType<GlassPickup>(FindObjectsSortMode.None)) if (g.blockedBy == gameObject) g.blockedBy = null;
            UIMessageEvent.Show("You put your shoulder to the crates and shove them aside. Behind them, blue light.", new Color(0.85f, 0.85f, 0.8f));
            gameObject.layer = 0;
        }
    }

    /// <summary>A letter, a page, a book: click it and the page fills the screen to be read. Esc or a click closes it.</summary>
    public class ReadablePage : MonoBehaviour, IInteractable
    {
        public string title, text;
        public float InteractRange => 2f; public Vector3 InteractPoint => transform.position; public bool CanInteract => true;
        public void Interact(Hero hero) { if (hero != null) hero.Movement.Stop(); Show(title, text); }

        static GameObject open;
        /// <summary>A page is up (Esc puts it down, it doesn't open the pause menu).</summary>
        public static bool IsOpen => open != null;
        public static void Show(string title, string text)
        {
            if (open != null) Destroy(open);
            var canvas = UI.MenuStyle.CreateCanvas("Page", 60);
            open = canvas.gameObject;
            var dim = UI.UIFactory.Image("Dim", canvas.transform, new Color(0f, 0f, 0f, 0.55f), true);
            var dr = dim.rectTransform; dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
            var page = UI.UIFactory.Image("Paper", canvas.transform, new Color(0.9f, 0.85f, 0.7f), true);
            var pr = page.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.pivot = new Vector2(0.5f, 0.5f); pr.sizeDelta = new Vector2(560f, 620f);
            var t = UI.MenuStyle.Label("Text", page.transform, text, UI.MenuStyle.BodyItalic, 24, new Color(0.18f, 0.12f, 0.08f), TextAnchor.UpperLeft);
            var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(40f, 40f); tr.offsetMax = new Vector2(-40f, -70f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var h = UI.MenuStyle.Label("Title", page.transform, title, UI.MenuStyle.Display, 26, new Color(0.3f, 0.2f, 0.1f), TextAnchor.UpperCenter);
            var hr = h.rectTransform; hr.anchorMin = new Vector2(0f, 1f); hr.anchorMax = new Vector2(1f, 1f); hr.pivot = new Vector2(0.5f, 1f); hr.anchoredPosition = new Vector2(0f, -22f); hr.sizeDelta = new Vector2(0f, 36f);
            var hint = UI.MenuStyle.Label("Hint", canvas.transform, "click or Esc to put it down", UI.MenuStyle.Body, 18, new Color(1f, 1f, 1f, 0.7f), TextAnchor.LowerCenter);
            var hintR = hint.rectTransform; hintR.anchorMin = new Vector2(0f, 0f); hintR.anchorMax = new Vector2(1f, 0f); hintR.pivot = new Vector2(0.5f, 0f); hintR.anchoredPosition = new Vector2(0f, 24f); hintR.sizeDelta = new Vector2(0f, 30f);
            var closer = canvas.gameObject.AddComponent<PageCloser>();
            dim.gameObject.AddComponent<Button>().onClick.AddListener(closer.Close);
            page.gameObject.AddComponent<Button>().onClick.AddListener(closer.Close);
            GameInput.GameplayBlocked = true;
            AudioDirector.Play(SfxKind.UiOpen, 0.6f, 0.9f);
        }

        class PageCloser : MonoBehaviour
        {
            void Update() { var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && k.escapeKey.wasPressedThisFrame) { UI.GameWindow.ConsumeEsc(); Close(); } }
            public void Close() { GameInput.GameplayBlocked = false; AudioDirector.Play(SfxKind.UiClose, 0.6f, 0.9f); Destroy(gameObject); }
            void OnDestroy() { GameInput.GameplayBlocked = false; }
        }
    }
}
