using System.Collections.Generic;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Skills;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.Save
{
    /// <summary>
    /// Copies live game state into <see cref="SaveData"/> and back. Used for the save file and for the
    /// in-memory snapshot taken when entering the dungeon (the death reset).
    /// </summary>
    public static class GameStateMapper
    {
        // ---------------- capture ----------------

        public static SaveData Capture(Hero hero, GameClock clock, DungeonState dungeon, GameStatistics stats)
        {
            var d = new SaveData { scene = SceneManager.GetActiveScene().name };
            var dm = DungeonManager.Current;
            d.floor = dm != null ? dm.CurrentFloor : 0;
            if (clock != null) d.clockMinutes = clock.TotalMinutes;
            if (hero != null)
            {
                var p = hero.transform.position;
                d.posX = p.x; d.posY = p.y; d.posZ = p.z;
                d.yaw = hero.transform.eulerAngles.y;
                CaptureHero(hero, d.hero);
                if (hero.TryGetComponent(out HeroInventory inv)) CaptureInventory(inv, d.inventory);
                if (hero.TryGetComponent(out HeroSurvival sv) && sv.Needs != null)
                {
                    d.survival.satiety = sv.Needs.Satiety;
                    d.survival.fatigue = sv.Needs.Fatigue;
                    if (hero.TryGetComponent(out HeroDesertNeeds dn)) { d.survival.bodyTemp = dn.BodyTemp; d.survival.water = dn.Water; }
                    if (hero.TryGetComponent(out HeroSanity sn)) d.survival.sanity = sn.Value;
                    if (hero.TryGetComponent(out HeroPoison pz)) d.survival.poison = pz.Value;
                }
            }
            d.dungeon = CaptureDungeon(dungeon);
            if (stats != null) d.statistics = stats.ToData();
            d.wildHunt = Wildwood.SearchDirector.CaptureHunt() ?? new WildHuntData();
            return d;
        }

        static void CaptureHero(Hero hero, HeroData h)
        {
            var st = hero.Stats;
            h.level = st.Level; h.xp = st.Xp; h.unspentPoints = st.UnspentPoints;
            h.attributes = st.CopyBaseAttributes();
            h.health = hero.Damageable.Health.Current;
            h.mana = hero.Mana.Current;
            h.stamina = hero.Stamina.Current;
            h.killIds.Clear(); h.killCounts.Clear();
            if (hero.TryGetComponent(out HeroProgression prog))
                foreach (var kv in prog.Kills) { h.killIds.Add(kv.Key); h.killCounts.Add(kv.Value); }
            h.skillSlots.Clear();
            h.learnedSkills.Clear();
            if (hero.TryGetComponent(out SkillCaster caster))
            {
                foreach (var s in caster.Learned) if (s != null) h.learnedSkills.Add(s.id);
                for (int i = 0; i < SkillCaster.SlotCount; i++)
                {
                    var s = caster.GetSlot(i);
                    h.skillSlots.Add(s != null ? s.id : "");
                }
            }
        }

        static void CaptureInventory(HeroInventory inv, InventoryData d)
        {
            d.gold = inv.Bag.Gold;
            d.capacity = inv.Bag.Capacity;
            d.bag.Clear(); d.worn.Clear();
            if (d.bags == null) d.bags = new List<SlotItemData>();
            d.bags.Clear();
            for (int b = 0; b < HeroInventory.BagSlotCount; b++)
                if (inv.WornBag(b) != null) d.bags.Add(new SlotItemData { slot = b, item = ToData(inv.WornBag(b)) });
            for (int i = 0; i < inv.Bag.Capacity; i++)
                if (inv.Bag[i] != null) d.bag.Add(new SlotItemData { slot = i, item = ToData(inv.Bag[i]) });
            d.quick = inv.QuickIds();
            d.quickCounts = inv.QuickCounts();
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = inv.Gear[(WornSlot)i];
                if (it != null) d.worn.Add(new SlotItemData { slot = i, item = ToData(it) });
            }
        }

        public static ItemData ToData(ItemInstance it) => new ItemData
        {
            id = it.Definition.id,
            count = it.Count,
            rarity = (int)it.Rarity,
            durability = it.Definition.Breakable ? it.Durability : -1f,
            upgrade = it.Upgrade,
            tag = it.Tag,
            affixes = new List<Stats.StatBonus>(it.Affixes)
        };

        public static DungeonData CaptureDungeon(DungeonState s)
        {
            var d = new DungeonData();
            if (s == null) return d;
            d.exists = true;
            d.masterSeed = s.MasterSeed;
            d.safeZoneFloors.AddRange(s.SafeZoneFloors);
            d.safeZoneFloors.Sort();
            foreach (var kv in s.Floors)
            {
                var f = kv.Value;
                var fd = new FloorData { floor = kv.Key, visits = f.visits, totalEnemies = f.totalEnemies, cleared = f.cleared };
                fd.killed.AddRange(f.killed); fd.killed.Sort();
                fd.lootedChests.AddRange(f.lootedChests); fd.lootedChests.Sort();
                fd.openedDoors.AddRange(f.openedDoors); fd.openedDoors.Sort();
                fd.takenKeys.AddRange(f.takenKeys); fd.takenKeys.Sort();
                fd.gatheredNodes.AddRange(f.gatheredNodes); fd.gatheredNodes.Sort();
                foreach (var g in fd.gatheredNodes) fd.gatheredDays.Add(f.gatheredDay.TryGetValue(g, out int gd) ? gd : -1);
                fd.clearedDay = f.clearedDay;
                fd.refillDay = f.refillDay; fd.lastKillDay = f.lastKillDay;
                fd.revealedSecrets.AddRange(f.revealedSecrets); fd.revealedSecrets.Sort();
                fd.dugVeins.AddRange(f.dugVeins); fd.dugVeins.Sort();
                fd.smashedWood.AddRange(f.smashedWood); fd.smashedWood.Sort();
                foreach (var l in f.lanterns) { fd.lanternItems.Add(l.Key); fd.lanternPos.Add(l.Value.x); fd.lanternPos.Add(l.Value.y); fd.lanternPos.Add(l.Value.z); }
                fd.explored.AddRange(f.explored); fd.explored.Sort();
                foreach (var cl in f.chestLeft) { fd.chestLeftIds.Add(cl.Key); fd.chestLeftItems.Add(cl.Value); }
                d.floors.Add(fd);
            }
            d.floors.Sort((a, b) => a.floor.CompareTo(b.floor));
            return d;
        }

        // ---------------- apply ----------------

        public static DungeonState RestoreDungeon(DungeonData d)
        {
            if (d == null || !d.exists) return null;
            var s = new DungeonState(d.masterSeed, d.safeZoneFloors);
            foreach (var fd in d.floors)
            {
                var f = s.Floor(fd.floor);
                f.visits = fd.visits; f.totalEnemies = fd.totalEnemies; f.cleared = fd.cleared;
                foreach (var k in fd.killed) f.killed.Add(k);
                foreach (var c in fd.lootedChests) f.lootedChests.Add(c);
                if (fd.openedDoors != null) foreach (var c in fd.openedDoors) f.openedDoors.Add(c);
                if (fd.takenKeys != null) foreach (var c in fd.takenKeys) f.takenKeys.Add(c);
                if (fd.gatheredNodes != null)
                    for (int gi = 0; gi < fd.gatheredNodes.Count; gi++)
                    {
                        f.gatheredNodes.Add(fd.gatheredNodes[gi]);
                        if (fd.gatheredDays != null && gi < fd.gatheredDays.Count) f.gatheredDay[fd.gatheredNodes[gi]] = fd.gatheredDays[gi];
                    }
                f.clearedDay = fd.cleared ? fd.clearedDay : -1;
                f.refillDay = fd.refillDay; f.lastKillDay = fd.lastKillDay;
                if (fd.revealedSecrets != null) foreach (var c in fd.revealedSecrets) f.revealedSecrets.Add(c);
                if (fd.dugVeins != null) foreach (var v in fd.dugVeins) f.dugVeins.Add(v);
                if (fd.smashedWood != null) foreach (var v in fd.smashedWood) f.smashedWood.Add(v);
                if (fd.lanternItems != null && fd.lanternPos != null)
                    for (int i = 0; i < fd.lanternItems.Count && i * 3 + 2 < fd.lanternPos.Count; i++)
                        f.lanterns.Add(new KeyValuePair<string, Vector3>(fd.lanternItems[i], new Vector3(fd.lanternPos[i * 3], fd.lanternPos[i * 3 + 1], fd.lanternPos[i * 3 + 2])));
                if (fd.explored != null) foreach (var c in fd.explored) f.explored.Add(c);
                if (fd.chestLeftIds != null && fd.chestLeftItems != null)
                    for (int i = 0; i < fd.chestLeftIds.Count && i < fd.chestLeftItems.Count; i++) f.chestLeft[fd.chestLeftIds[i]] = fd.chestLeftItems[i];
            }
            return s;
        }

        /// <summary>Items taken out of the game, and what an old save's copy becomes (the user, 2026-11-24: "the wool cap and
        /// cloak don't exist: where I have wool, make it fur"). The ids stay in the database for old saves.</summary>
        public static readonly Dictionary<string, string> Retired = new Dictionary<string, string>
        {
            { "item_wool_cap", "item_fur_hat" }, { "item_wool_cloak", "item_fur_cloak" },
        };

        /// <summary>The id an old save's item loads as (itself, unless it was retired).</summary>
        public static string CurrentId(string id) => id != null && Retired.TryGetValue(id, out var now) ? now : id;

        public static ItemInstance FromData(ItemData d, GameDatabase db)
        {
            var def = db != null ? db.FindItem(CurrentId(d.id)) : null;
            if (def == null) { Debug.LogWarning("[Save] Unknown item id '" + d.id + "' skipped."); return null; }
            return new ItemInstance(def, d.count, (Rarity)d.rarity, d.affixes != null ? new List<Stats.StatBonus>(d.affixes) : null, d.durability, d.upgrade) { Tag = d.tag };
        }

        /// <summary>Put the hero exactly into the saved state (alive, stats, gear, bag, skills, needs).</summary>
        public static void ApplyHero(SaveData d, Hero hero, GameDatabase db)
        {
            if (hero == null || d == null) return;
            hero.ReviveForLoad();
            var h = d.hero;
            hero.Stats.SetState(h.level, h.xp, h.unspentPoints, h.attributes);

            if (hero.TryGetComponent(out HeroInventory inv))
            {
                var bag = new List<KeyValuePair<int, ItemInstance>>();
                foreach (var s in d.inventory.bag)
                {
                    var it = FromData(s.item, db);
                    if (it != null) bag.Add(new KeyValuePair<int, ItemInstance>(s.slot, it));
                }
                var worn = new List<ItemInstance>();
                foreach (var s in d.inventory.worn)
                {
                    var it = FromData(s.item, db);
                    if (it != null) worn.Add(it);
                }
                var wornBags = new List<KeyValuePair<int, ItemInstance>>();
                if (d.inventory.bags != null)
                    foreach (var s in d.inventory.bags)
                    {
                        var it = FromData(s.item, db);
                        if (it != null) wornBags.Add(new KeyValuePair<int, ItemInstance>(s.slot, it));
                    }
                inv.RestoreContents(d.inventory.gold, bag, worn, d.inventory.capacity, wornBags);
                inv.RestoreQuick(d.inventory.quick != null && d.inventory.quick.Length > 0 ? d.inventory.quick : null, d.inventory.quickCounts);
            }

            if (hero.TryGetComponent(out HeroProgression prog)) prog.RestoreKills(h.killIds, h.killCounts);

            if (hero.TryGetComponent(out SkillCaster caster) && h.skillSlots != null && h.skillSlots.Count > 0)
            {
                for (int i = 0; i < SkillCaster.SlotCount; i++)
                    caster.SetSlot(i, i < h.skillSlots.Count && db != null ? db.FindSkill(h.skillSlots[i]) : null);
                var known = new List<SkillDefinition>();
                if (h.learnedSkills != null && db != null) foreach (var id in h.learnedSkills) { var s = db.FindSkill(id); if (s != null) known.Add(s); }
                caster.RestoreLearned(known);
            }

            if (hero.TryGetComponent(out HeroSurvival sv)) sv.Restore(d.survival.satiety, d.survival.fatigue);
            if (hero.TryGetComponent(out HeroDesertNeeds dneeds)) dneeds.Restore(d.survival.bodyTemp, d.survival.water);
            if (hero.TryGetComponent(out HeroSanity sanity)) sanity.Restore(d.survival.sanity);
            if (hero.TryGetComponent(out HeroPoison poison)) poison.Restore(d.survival.poison);

            // Max values now include gear bonuses; set current values last.
            hero.Damageable.Health.SetCurrent(Mathf.Max(1f, h.health));
            hero.Mana.SetCurrent(h.mana);
            hero.Stamina.SetCurrent(h.stamina);
        }
    }
}
