using Ashvale.Core;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>The Still Hall brought to life: the stacks of cargo to creep between, the Chaplain on his rounds, the
    /// dais with the rosary, and a few bombs' worth of sailcloth and oil in a sea-chest near the stairs.</summary>
    public class StillHallStage : MonoBehaviour
    {
        public static StillHallStage Build(FloorLayout L, ShipHoldLook look, Transform parent)
        {
            var go = new GameObject("Still Hall");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<StillHallStage>();
            st.Setup(L, look);
            return st;
        }

        void Setup(FloorLayout L, ShipHoldLook look)
        {
            float cs = L.cellSize;
            var wood = look != null ? look.wood : null;
            var sack = look != null ? look.sack : null;
            int i = 0;
            foreach (var c in StillHall.Cover)
            {
                var centre = new Vector3((c.xMin + c.xMax) * 0.5f * cs, 0f, (c.yMin + c.yMax) * 0.5f * cs);
                var size = new Vector3(c.width * cs - 0.3f, 0f, c.height * cs - 0.3f);
                // a stack: crates and bales to shoulder height, one taller crate on top (Blender, fitted to the space)
                var topSize = new Vector3(Mathf.Min(1.4f, size.x * 0.6f), 1.1f, Mathf.Min(1.4f, size.z * 0.6f));
                if (World.PropModels.Place(i % 2 == 0 ? "Galleon/GL_CargoCrates" : "Galleon/GL_CargoBales", transform, centre, Quaternion.identity, new Vector3(size.x / 2.4f, 1f, size.z / 2.4f)) != null)
                {
                    World.PropModels.Place("Galleon/GL_Crate", transform, centre + Vector3.up * 1.8f, Quaternion.Euler(0f, i * 23f, 0f), topSize);
                    i++;
                    continue;
                }
                var g = PropFactory.Primitive(PrimitiveType.Cube, "Cargo", transform, Vector3.zero, new Vector3(size.x, 1.8f, size.z), new Color(0.32f, 0.26f, 0.18f));
                g.transform.position = centre + Vector3.up * 0.9f;
                if ((i % 2 == 0 ? wood : sack) != null) { var r = g.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = i % 2 == 0 ? wood : sack; }
                var top = PropFactory.Primitive(PrimitiveType.Cube, "Crate", transform, Vector3.zero, new Vector3(Mathf.Min(1.4f, size.x * 0.6f), 1.1f, Mathf.Min(1.4f, size.z * 0.6f)), new Color(0.38f, 0.3f, 0.2f));
                top.transform.position = centre + Vector3.up * 2.35f; top.transform.rotation = Quaternion.Euler(0f, i * 23f, 0f);
                if (wood != null) { var r = top.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = wood; }
                i++;
            }
            // the Chaplain's rounds, and the rosary on the dais at the far end
            RelicPedestal.Make(transform, L.CellToWorld(StillHall.Dais), Seals.All[2].relicId, "c4_rosary_taken", GreatGhost.KilledFlag, Seals.All[2].glow);
            GreatGhost.Spawn(L, transform);
            // a sea-chest by the stairs with the makings of a few bombs
            var s = World.GameSession.Current;
            if (s != null && !s.Flags.Has("c4_still_chest"))
            {
                var chest = PropFactory.InteractableRoot("Sea-Chest", transform, L.CellToWorld(StillHall.StairsUp + new Vector2Int(2, -3)), new Vector3(1.2f, 1f, 0.9f));
                if (World.PropModels.Local("Galleon/GL_SeaChest", chest.transform) == null)
                {
                    PropFactory.Primitive(PrimitiveType.Cube, "Box", chest.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 0.75f), new Color(0.3f, 0.22f, 0.14f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Lid", chest.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.15f, 0.12f, 0.8f), new Color(0.2f, 0.18f, 0.16f));
                }
                var loot = chest.AddComponent<Interaction.Corpse>();
                loot.Fill(null, "Sea-Chest");
                if (Services.TryGet(out Items.GameDatabase db))
                {
                    var cloth = db.FindItem(HolyBomb.ClothId); var oil = db.FindItem("item_lantern_oil"); var salt = db.FindItem(HolyBomb.SaltId); var bomb = db.FindItem(HolyBomb.ItemId);
                    if (cloth != null) loot.AddItem(new Items.ItemInstance(cloth, 3));
                    if (oil != null) loot.AddItem(new Items.ItemInstance(oil, 2));
                    if (salt != null) loot.AddItem(new Items.ItemInstance(salt, 2));
                    if (bomb != null) loot.AddItem(new Items.ItemInstance(bomb, 2));
                }
                loot.Changed += () => { if (loot.IsEmpty) s.Flags.Set("c4_still_chest", true); };
            }
            // lockers along both long walls, every few metres: somewhere to vanish from the great one's sight
            int placedL = 0;
            for (int x = 8; x < L.width - 8; x += 6)
                for (int side = 0; side < 2; side++)
                {
                    int cx = x + (side == 0 ? 0 : 3), y = -1;
                    if (cx >= L.width) continue;
                    // the open cell nearest that long wall (the hall's floor doesn't start at the map's edge)
                    if (side == 0) { for (int yy = 0; yy < L.height; yy++) if (L.IsOpen(cx, yy)) { y = yy; break; } }
                    else { for (int yy = L.height - 1; yy >= 0; yy--) if (L.IsOpen(cx, yy)) { y = yy; break; } }
                    if (y < 0) continue;
                    var c = new Vector2Int(cx, y);
                    Vector3 wall = !L.IsOpen(c.x, c.y - 1) ? Vector3.back : !L.IsOpen(c.x, c.y + 1) ? Vector3.forward : Vector3.zero;
                    if (wall == Vector3.zero) continue;
                    SilentDeckStage.MakeLocker(transform, L.CellToWorld(c) + wall * (L.cellSize * 0.5f - 0.35f), -wall, look);
                    placedL++;
                }
            if (SilentDeckStage.Eye.Instance == null) new GameObject("Stealth Eye").AddComponent<SilentDeckStage.Eye>();
        }
    }
}
