using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// Chapter IV: the Hold Chart — an old logbook found in a sea-chest on the Gun Deck, with that deck drawn in it.
    /// Each deck further down is a leaf you find down there ("Chart Leaf: The Orlop"…); the survivor on deck copies a
    /// leaf into the book (his crafting window), and from then on that deck has a page. A page shows only where you
    /// came in, where the way on is and where the safe corner is — and the rooms you have walked through yourself.
    /// What's in the book lives in the save's story flags: which decks it covers (a bitmask) and, per deck, which
    /// 4×4-cell blocks you've seen (kept between visits; the hold itself is rebuilt fresh every time you go down).
    /// </summary>
    public static class HoldChart
    {
        /// <summary>The chart opens as a book; a loose leaf waits for the crewmate on deck.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse()
        {
            ItemUse.Register(ItemId, (inv, i) => UI.HoldChartWindow.ToggleBook());
            ItemUse.Register(d => LeafFloor(d.id) > 0, (inv, i) => UIMessageEvent.Show("Your crewmate on deck can copy this leaf into the Hold Chart (ask what he can make)."));
        }

        public const string ItemId = "item_hold_chart", LeafPrefix = "item_chart_leaf_f";
        public const string FloorsKey = "c4_chart_floors", FoundFlag = "c4_chart_found";
        const string SeenKey = "c4_seen_f";
        /// <summary>A page remembers what you've seen in blocks of this many cells a side.</summary>
        public const int Block = 4;
        /// <summary>A leaf drops from this share of the monsters of a deck you have no page or leaf of yet.</summary>
        public const float LeafDropChance = 0.05f;

        static Dialogue.StoryFlags F => GameSession.Current != null ? GameSession.Current.Flags : null;

        public static string LeafId(int floor) => LeafPrefix + floor;

        /// <summary>The floor a chart leaf belongs to (0 if the id isn't a leaf).</summary>
        public static int LeafFloor(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith(LeafPrefix)) return 0;
            return int.TryParse(id.Substring(LeafPrefix.Length), out int f) ? f : 0;
        }

        public static int Mask => F != null ? F.Number(FloorsKey, 0) : 0;
        public static bool Covers(int floor) => floor >= 1 && floor <= 30 && (Mask & (1 << floor)) != 0;

        public static void Cover(int floor)
        {
            var f = F;
            if (f == null || floor < 1 || floor > 30) return;
            f.SetNumber(FloorsKey, f.Number(FloorsKey, 0) | (1 << floor));
        }

        /// <summary>The decks the book has pages for, in floor order.</summary>
        public static List<int> Covered()
        {
            var l = new List<int>();
            int m = Mask;
            for (int f = 1; f <= HoldFloors.Count; f++) if ((m & (1 << f)) != 0) l.Add(f);
            return l;
        }

        public static bool Owns(HeroInventory inv)
        {
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it != null && it.Definition != null && it.Definition.id == ItemId) return true;
            return false;
        }

        public static bool HasLeaf(HeroInventory inv, int floor)
        {
            if (inv == null) return false;
            string id = LeafId(floor);
            foreach (var it in inv.AllItems()) if (it != null && it.Definition != null && it.Definition.id == id) return true;
            foreach (var it in WorldStash.Buddy) if (it != null && it.Definition != null && it.Definition.id == id) return true;
            return false;
        }

        /// <summary>Does this deck still want its leaf found (no page yet, no leaf in hand)?</summary>
        public static bool LeafWanted(int floor, HeroInventory inv) => floor >= 2 && floor <= HoldFloors.Count && !Covers(floor) && !HasLeaf(inv, floor);

        /// <summary>Picked up: the book itself (its first page is the Gun Deck).</summary>
        public static void OnPickedUp(string id)
        {
            var f = F;
            if (f == null) return;
            if (id == ItemId && !f.Has(FoundFlag))
            {
                f.Set(FoundFlag, true);
                Cover(1);
                UIMessageEvent.Show("The Hold Chart: the Gun Deck is drawn in it. Press Tab to read it; bring your crewmate the torn leaves of the other decks.", new Color(0.95f, 0.88f, 0.7f));
            }
            else if (LeafFloor(id) > 0)
                UIMessageEvent.Show("A torn leaf of a logbook: " + HoldFloors.Label(LeafFloor(id)) + ", drawn in faded ink. Your crewmate could copy it into the chart.", new Color(0.95f, 0.88f, 0.7f));
        }

        // ---------------- what you've seen, kept per deck ----------------

        static int BlocksWide(FloorLayout L) => (L.width + Block - 1) / Block;
        static string Key(int floor, int word) => SeenKey + floor + "_" + word;

        /// <summary>Remember that the block around this cell has been seen (only the change is written).</summary>
        public static void MarkSeen(int floor, FloorLayout L, int x, int y)
        {
            var f = F;
            if (f == null || L == null || !L.InBounds(x, y)) return;
            int bit = (y / Block) * BlocksWide(L) + x / Block;
            string k = Key(floor, bit >> 5);
            int v = f.Number(k, 0), b = 1 << (bit & 31);
            if ((v & b) == 0) f.SetNumber(k, v | b);
        }

        /// <summary>The seen-blocks of a deck, read once for drawing.</summary>
        public static int[] SeenWords(int floor, FloorLayout L)
        {
            int words = (BlocksWide(L) * ((L.height + Block - 1) / Block) + 31) / 32;
            var w = new int[words];
            var f = F;
            if (f != null) for (int i = 0; i < words; i++) w[i] = f.Number(Key(floor, i), 0);
            return w;
        }

        public static bool Seen(int[] words, FloorLayout L, int x, int y)
        {
            int bit = (y / Block) * BlocksWide(L) + x / Block;
            int i = bit >> 5;
            return i < words.Length && (words[i] & (1 << (bit & 31))) != 0;
        }

        // ---------------- landmarks: drawn in once you've been close ----------------

        const string MarkKey = "c4_mark_f";
        /// <summary>How close you must come to a stair or a chest for it to go into the chart.</summary>
        public const float NoticeRange = 6f;
        public const int SlotUp = 0, SlotDown = 1, SlotSafe = 4, SlotChest = 8;
        public enum Mark { StairsUp, StairsDown, Safe, Chest }

        public struct Landmark { public int slot; public Mark kind; public Vector2Int cell; public int chestId; }

        /// <summary>Every landmark of a deck: the stairs up, the way(s) down, the safe corner, the chests.</summary>
        public static List<Landmark> Landmarks(int floor, FloorLayout L)
        {
            var l = new List<Landmark>();
            if (L == null) return l;
            l.Add(new Landmark { slot = SlotUp, kind = Mark.StairsUp, cell = L.stairsUp });
            var extra = ExtraStairs(floor);
            if (extra.Length > 0) for (int i = 0; i < extra.Length && i < 3; i++) l.Add(new Landmark { slot = SlotDown + i, kind = Mark.StairsDown, cell = extra[i] });
            else if (HoldFloors.Down(floor) > 0 && L.stairsDown != L.stairsUp) l.Add(new Landmark { slot = SlotDown, kind = Mark.StairsDown, cell = L.stairsDown });
            if (L.HasSafeZone) l.Add(new Landmark { slot = SlotSafe, kind = Mark.Safe, cell = L.safeZoneCell });
            foreach (var c in L.chests) l.Add(new Landmark { slot = SlotChest + c.id, kind = Mark.Chest, cell = c.cell, chestId = c.id });
            return l;
        }

        static string MarkWord(int floor, int slot) => MarkKey + floor + "_" + (slot >> 5);

        public static bool Noticed(int floor, int slot)
        {
            var f = F;
            return f != null && slot >= 0 && (f.Number(MarkWord(floor, slot), 0) & (1 << (slot & 31))) != 0;
        }

        static void Notice(int floor, int slot)
        {
            var f = F;
            if (f == null || slot < 0) return;
            string k = MarkWord(floor, slot);
            int v = f.Number(k, 0), b = 1 << (slot & 31);
            if ((v & b) == 0) f.SetNumber(k, v | b);
        }

        static readonly Dictionary<int, List<Landmark>> liveMarks = new Dictionary<int, List<Landmark>>();
        static FloorLayout liveLayout;

        /// <summary>Called a few times a second below decks: whatever landmark you're close to goes into the chart.</summary>
        public static void NoticeNear(int floor, FloorLayout L, Vector3 heroPos)
        {
            if (L == null) return;
            if (L != liveLayout) { liveMarks.Clear(); liveLayout = L; }
            if (!liveMarks.TryGetValue(floor, out var marks)) liveMarks[floor] = marks = Landmarks(floor, L);
            float r2 = NoticeRange * NoticeRange;
            foreach (var m in marks)
            {
                var w = L.CellToWorld(m.cell);
                float dx = w.x - heroPos.x, dz = w.z - heroPos.z;
                if (dx * dx + dz * dz <= r2) Notice(floor, m.slot);
            }
        }

        // ---------------- the decks' plans ----------------

        /// <summary>The hold's master seed: the live hold's when below, else the one it will be built from.</summary>
        public static int MasterSeed()
        {
            var dm = DungeonManager.Current;
            if (dm != null && dm.IsHold && dm.State != null) return dm.State.MasterSeed;
            var s = GameSession.Current;
            int ws = s != null ? s.WorldSeed : 0;
            return ws ^ StableHash.Fnv1a("expedition:hold");
        }

        public static DungeonConfig Config()
        {
            var dm = DungeonManager.Current;
            if (dm != null && dm.IsHold) return dm.Config;
            var c = AI.Chapter4Content.Get();
            return c != null ? c.holdConfig : null;
        }

        /// <summary>The hold's three ways down out of the Chained Hall (cells), or none for other decks.</summary>
        public static Vector2Int[] ExtraStairs(int floor) => floor == ChainedHall.Floor ? ChainedHall.Branches : new Vector2Int[0];
    }

    /// <summary>A find lying on a deck of the hold: its icon floats over it, glowing faintly (no real light), and bobs.</summary>
    public class ChartFindMarker : MonoBehaviour
    {
        Transform icon, ring;
        float phase;
        static Sprite disc;

        public void Show(Sprite sprite) => Show(sprite, new Color(1f, 0.93f, 0.72f), new Color(1f, 0.85f, 0.45f, 0.55f));

        /// <summary>An item lying in the world, drawn as its own icon (tinted) over a soft glow — never a bare cube.</summary>
        public void Show(Sprite sprite, Color tint, Color glow)
        {
            phase = Random.value * 6f;
            var go = new GameObject("Icon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            go.transform.localScale = Vector3.one * 0.85f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            icon = go.transform;
            if (disc == null) disc = MakeDisc();
            var rg = new GameObject("Glow");
            rg.transform.SetParent(transform, false);
            rg.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            rg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rg.transform.localScale = Vector3.one * 1.4f;
            var rr = rg.AddComponent<SpriteRenderer>();
            rr.sprite = disc;
            rr.color = glow;
            ring = rg.transform;
        }

        void LateUpdate()
        {
            if (icon == null) return;
            var cam = Camera.main;
            float t = Time.time + phase;
            icon.localPosition = new Vector3(0f, 1.1f + Mathf.Sin(t * 2f) * 0.08f, 0f);
            if (cam != null) icon.rotation = Quaternion.LookRotation(icon.position - cam.transform.position, cam.transform.up);
            if (ring != null) ring.localScale = Vector3.one * (1.3f + Mathf.Sin(t * 3f) * 0.12f);
        }

        static Sprite MakeDisc()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r > 1f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(r - 0.75f) / 0.25f) * 0.9f + Mathf.Clamp01(1f - r) * 0.25f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }
}
