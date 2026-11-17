using System.Collections.Generic;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>
    /// Where things the hero isn't carrying live:
    /// <list type="bullet">
    /// <item>The Adventurers' Guild storage chest — safe forever, 5 gold per stack put in (<see cref="Storage"/>).</item>
    /// <item>Sacks left lying around in town or the desert. They survive trips to other places, but after a game
    /// day somebody walks off with them (quietly, when the hero isn't looking). Dungeon drops are not kept.</item>
    /// </list>
    /// Saved with the game.
    /// </summary>
    public static class WorldStash
    {
        public const int DepositFee = 5;
        public const int StorageSlots = 36;
        public const double PileLifetimeMinutes = 24 * 60;

        public static readonly List<ItemInstance> Storage = new List<ItemInstance>();
        /// <summary>The Chapter IV crewmate's own things (<see cref="Ghost.BuddyLife"/>), saved with the game.</summary>
        public static readonly List<ItemInstance> Buddy = new List<ItemInstance>();
        public const int BuddySlots = 12;
        /// <summary>Chapter IV: Ezra's own things up on deck (<see cref="Ghost.EzraLife"/>), the same 12 slots.</summary>
        public static readonly List<ItemInstance> Ezra = new List<ItemInstance>();
        /// <summary>Chapter IV: the two sea-chests in the galleon's deckhouse, 4×3 slots each — safe for good.</summary>
        public static readonly List<ItemInstance>[] DeckChests = { new List<ItemInstance>(), new List<ItemInstance>() };
        public const int DeckChestSlots = 12;
        /// <summary>Chapter V's end: what the city took from the hero (<see cref="Confiscate"/>), saved for Chapter VI.</summary>
        public static readonly List<ItemInstance> Confiscated = new List<ItemInstance>();
        public static int ConfiscatedGold { get; private set; }

        /// <summary>What the hero hid when taken (at most <see cref="PitCacheSize"/>): back in his hands after the Pit.</summary>
        public static readonly List<ItemInstance> PitCache = new List<ItemInstance>();
        public const int PitCacheSize = 5;

        /// <summary>Take everything the hero has into the confiscated store (gone for the player, kept in the save) — but
        /// the things in <paramref name="keep"/>, which go into the hidden cache instead (the user, 2026-11-01).</summary>
        public static int Confiscate(Player.Hero hero, ICollection<ItemInstance> keep = null)
        {
            if (hero == null || !hero.TryGetComponent(out Player.HeroInventory inv)) return 0;
            var taken = inv.TakeEverything(out int gold);
            foreach (var it in taken)
            {
                bool hidden = false;
                if (keep != null && PitCache.Count < PitCacheSize) foreach (var k in keep) if (ReferenceEquals(k, it)) { hidden = true; break; }
                if (hidden) PitCache.Add(it); else Confiscated.Add(it);
            }
            ConfiscatedGold += gold;
            return taken.Count;
        }

        /// <summary>Out of the Pit: the hidden things back in the bag (what won't fit is set down at his feet). Returns how many.</summary>
        public static int ReturnPitCache(Player.Hero hero)
        {
            if (hero == null || PitCache.Count == 0 || !hero.TryGetComponent(out Player.HeroInventory inv)) return 0;
            int n = 0;
            foreach (var it in PitCache)
            {
                if (inv.Bag.CanAddAll(it)) inv.Add(it);
                else Interaction.DroppedPile.Drop(hero.transform.position, hero.transform.forward, it);
                n++;
            }
            PitCache.Clear();
            return n;
        }
        static readonly List<PileData> piles = new List<PileData>();
        static bool skipSnapshot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Storage.Clear(); Buddy.Clear(); Ezra.Clear(); foreach (var c in DeckChests) c.Clear(); Confiscated.Clear(); ConfiscatedGold = 0; PitCache.Clear(); piles.Clear(); skipSnapshot = false; SceneManager.sceneLoaded -= OnSceneLoaded; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded; }

        public static double Now => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.TotalMinutes : 0d;

        /// <summary>Scenes whose ground keeps dropped sacks between visits.</summary>
        public static bool KeepsPiles(string scene) => scene == GameSession.TownScene || scene == GameSession.DesertScene || scene == GameSession.CoastScene || scene == GameSession.GhostShipScene
                                                        || scene == GameSession.GreyspineScene;   // (the Greyspine: a felled tree's logs left lying stay for good, 2026-11-18)
        /// <summary>Scenes where what's left lying never goes missing (no thieves out there).</summary>
        public static bool KeepsPilesForGood(string scene) => scene == GameSession.GhostShipScene || scene == GameSession.GreyspineScene;

        public static void Clear() { Storage.Clear(); Buddy.Clear(); Ezra.Clear(); foreach (var c in DeckChests) c.Clear(); piles.Clear(); }

        // ---------------- storage ----------------

        public static bool Deposit(ItemInstance it)
        {
            if (it == null) return false;
            foreach (var s in Storage)
                if (s.CanStackWith(it) && s.Count + it.Count <= s.Definition.maxStack) { s.Count += it.Count; return true; }
            if (Storage.Count >= StorageSlots) return false;
            Storage.Add(it);
            return true;
        }

        // ---------------- piles ----------------

        /// <summary>Remember the sacks of the scene being left (called before every scene change).</summary>
        public static void SnapshotScene(string scene)
        {
            if (skipSnapshot) { skipSnapshot = false; return; }
            if (!KeepsPiles(scene)) return;
            piles.RemoveAll(p => p.scene == scene);
            foreach (var pile in DroppedPile.All)
                if (pile != null) piles.Add(ToData(pile, scene));
            foreach (var l in GroundLantern.All) if (l != null && l.Item != null) piles.Add(LanternData(l, scene));
        }

        /// <summary>A set-down lantern rides along with the scene's sacks (marked by its title).</summary>
        static PileData LanternData(GroundLantern l, string scene)
        {
            var pos = l.transform.position;
            var d = new PileData { scene = scene, title = GroundLantern.PileTitle, x = pos.x, y = pos.y, z = pos.z, droppedAt = Now };
            d.items.Add(GameStateMapper.ToData(l.Item));
            return d;
        }

        static PileData ToData(DroppedPile pile, string scene)
        {
            var pos = pile.transform.position;
            var d = new PileData { scene = scene, title = pile.Container.Title, x = pos.x, y = pos.y, z = pos.z, droppedAt = pile.DroppedAt };
            foreach (var it in pile.Container.Items) d.items.Add(GameStateMapper.ToData(it));
            return d;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!KeepsPiles(scene.name) || piles.Count == 0) return;
            Core.Services.TryGet(out GameDatabase db);
            double now = Now;
            foreach (var p in piles.ToArray())
            {
                if (p.scene != scene.name) continue;
                piles.Remove(p);
                bool lantern = p.title == GroundLantern.PileTitle;
                // someone took it while you were away (not on the galleon: there's nobody aboard to take it — the planks you
                // stacked on her deck stay put, the user 2026-11-01)
                if (!lantern && !KeepsPilesForGood(p.scene) && now - p.droppedAt >= PileLifetimeMinutes) continue;
                var items = new List<ItemInstance>();
                foreach (var d in p.items) { var it = GameStateMapper.FromData(d, db); if (it != null) items.Add(it); }
                if (items.Count == 0) continue;
                if (lantern) { GroundLantern.Place(items[0], new Vector3(p.x, p.y, p.z)); continue; }
                DroppedPile.Restore(new Vector3(p.x, p.y, p.z), p.title, items, p.droppedAt);
            }
        }

        // ---------------- save ----------------

        public static void Capture(SaveData data)
        {
            data.storage.Clear();
            foreach (var it in Storage) data.storage.Add(GameStateMapper.ToData(it));
            if (data.buddyItems == null) data.buddyItems = new List<ItemData>();
            data.buddyItems.Clear();
            foreach (var it in Buddy) data.buddyItems.Add(GameStateMapper.ToData(it));
            if (data.ezraItems == null) data.ezraItems = new List<ItemData>();
            data.ezraItems.Clear();
            foreach (var it in Ezra) data.ezraItems.Add(GameStateMapper.ToData(it));
            if (data.deckChestA == null) data.deckChestA = new List<ItemData>();
            if (data.deckChestB == null) data.deckChestB = new List<ItemData>();
            data.deckChestA.Clear(); data.deckChestB.Clear();
            foreach (var it in DeckChests[0]) data.deckChestA.Add(GameStateMapper.ToData(it));
            foreach (var it in DeckChests[1]) data.deckChestB.Add(GameStateMapper.ToData(it));
            if (data.confiscated == null) data.confiscated = new List<ItemData>();
            data.confiscated.Clear();
            foreach (var it in Confiscated) data.confiscated.Add(GameStateMapper.ToData(it));
            data.confiscatedGold = ConfiscatedGold;
            if (data.pitCache == null) data.pitCache = new List<ItemData>();
            data.pitCache.Clear();
            foreach (var it in PitCache) data.pitCache.Add(GameStateMapper.ToData(it));
            data.piles.Clear();
            data.piles.AddRange(piles);
            string scene = SceneManager.GetActiveScene().name;
            if (KeepsPiles(scene))
            {
                data.piles.RemoveAll(p => p.scene == scene);
                foreach (var pile in DroppedPile.All) if (pile != null) data.piles.Add(ToData(pile, scene));
                foreach (var l in GroundLantern.All) if (l != null && l.Item != null) data.piles.Add(LanternData(l, scene));
            }
        }

        /// <summary>Load: replace storage and remembered sacks. The scene about to be left must not overwrite them.</summary>
        public static void Apply(SaveData data)
        {
            Core.Services.TryGet(out GameDatabase db);
            Storage.Clear();
            if (data.storage != null)
                foreach (var d in data.storage) { var it = GameStateMapper.FromData(d, db); if (it != null) Storage.Add(it); }
            Buddy.Clear();
            if (data.buddyItems != null)
                foreach (var d in data.buddyItems) { var it = GameStateMapper.FromData(d, db); if (it != null) Buddy.Add(it); }
            Ezra.Clear();
            if (data.ezraItems != null)
                foreach (var d in data.ezraItems) { var it = GameStateMapper.FromData(d, db); if (it != null) Ezra.Add(it); }
            for (int c = 0; c < DeckChests.Length; c++)
            {
                DeckChests[c].Clear();
                var src = c == 0 ? data.deckChestA : data.deckChestB;
                if (src != null) foreach (var d in src) { var it = GameStateMapper.FromData(d, db); if (it != null) DeckChests[c].Add(it); }
            }
            Confiscated.Clear();
            if (data.confiscated != null) foreach (var d in data.confiscated) { var it = GameStateMapper.FromData(d, db); if (it != null) Confiscated.Add(it); }
            ConfiscatedGold = data.confiscatedGold;
            PitCache.Clear();
            if (data.pitCache != null) foreach (var d in data.pitCache) { var it = GameStateMapper.FromData(d, db); if (it != null) PitCache.Add(it); }
            piles.Clear();
            if (data.piles != null) piles.AddRange(data.piles);
            skipSnapshot = true;
        }
    }
}
