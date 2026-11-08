using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Pit
{
    public enum PitZone { Ledge, Drip, Rot, Hungry, Bottom }
    public enum PrisonerSkill { None, Brawler, Chain, Poisoner, Thief, Mad }
    /// <summary>What sets a floor apart (2026-11-07, the user: about one in eight): flooded, half fallen in, a shrine, cages.</summary>
    public enum FloorKind { Plain, Flooded, Collapsed, Shrine, Cages }

    /// <summary>How a prisoner meets the hero (saved as an int: never reorder).</summary>
    public enum Reaction { Talks, Ignores, Wary, Attacks }

    /// <summary>
    /// Chapter VI's rules over <see cref="PitData"/>, plain C# (no scene objects), deterministic from the Pit's seed and the
    /// day. The hero's floor is played in real time by the scene; every other floor is worked out here in one step:
    /// <list type="bullet">
    /// <item>Each morning the platform is loaded anew (<see cref="LoadPlatform"/>): different dishes in its 6 sectors, but
    /// nearly the same amount of food. It comes down from the top and stops only where someone is alive
    /// (<see cref="Stops"/>); off-screen floors eat in one step as it passes (<see cref="EatAt"/>), so the food thins
    /// out going down.</item>
    /// <item>Each night (<see cref="EndDay"/>) stomachs empty, the starving weaken, poison sheds a little in sleep, a
    /// cruel prisoner may kill a weak floor-mate, the starving eat the dead (poisoning themselves), the desperate ride
    /// the platform further down; every
    /// <see cref="PitTuning.moveEveryDays"/> days everyone alive is gassed and woken on a random floor
    /// (<see cref="Gas"/>), the hero by the fixed order; the Bottom is never gassed.</item>
    /// </list>
    /// </summary>
    public class PitWorld
    {
        public readonly PitData Data;
        public readonly PitTuning Tuning;

        public PitWorld(PitData data, PitTuning tuning = null)
        {
            Data = data;
            Tuning = tuning ?? new PitTuning();
            if (Data != null && Data.started && !Data.ropesDealt) DealRopes();
            if (Data != null && Data.ropeFloor >= 0)
            {
                // an older save's one hanging rope joins the list (2026-11-08)
                if (Data.hung == null) Data.hung = new List<HungRope>();
                Data.hung.Add(new HungRope { floor = Data.ropeFloor, x = Data.ropeX, z = Data.ropeZ });
                if (Data.ropeNotes == null) Data.ropeNotes = new List<int>();
                if (!Data.ropeNotes.Contains(Data.ropeFloor)) Data.ropeNotes.Add(Data.ropeFloor);
                Data.ropeFloor = -1;
            }
            if (Data != null && Data.started && !Data.curesDealt) DealCures();
        }

        /// <summary>The Bottom, below the last floor (Nyx's place).</summary>
        public int Bottom => Tuning.floors + 1;

        // ------------------------------------------------------------------ the catalogue (ids are permanent)

        public struct DishKind
        {
            public string id;
            public bool food;
            public int minPortions, maxPortions;
            public float weight, spoilChance;
            public DishKind(string id, bool food, int min, int max, float weight, float spoilChance)
            { this.id = id; this.food = food; minPortions = min; maxPortions = max; this.weight = weight; this.spoilChance = spoilChance; }
        }

        public static readonly DishKind[] Dishes =
        {
            new DishKind("pit_stew", true, 6, 10, 3f, 0.12f),
            new DishKind("pit_porridge", true, 4, 6, 3f, 0.08f),
            new DishKind("pit_bread", true, 2, 4, 4f, 0.1f),
            new DishKind("pit_meat", true, 2, 4, 2f, 0.25f),
            new DishKind("pit_fish", true, 1, 2, 2f, 0.3f),
            new DishKind("pit_cheese", true, 2, 3, 1.5f, 0.15f),
            new DishKind("pit_fruit", true, 1, 3, 1.5f, 0.2f),
        };
        public const string Water = "pit_water", Antidote = "pit_antidote", HealPotion = "pit_heal_potion";
        /// <summary>The rare antidote that takes all the poison (2026-11-07), and the bitter moss of the deep walls (a little).</summary>
        public const string PureAntidote = "pit_antidote_pure", BitterMoss = "pit_bitter_moss";
        public const float PureCure = 1f, MossCure = 0.15f;
        /// <summary>How much of the poison one dose takes away.</summary>
        public float CureOf(string id) => id == PureAntidote ? PureCure : id == BitterMoss ? MossCure : Tuning.antidoteCure;
        public static bool IsCure(string id) => id == Antidote || id == PureAntidote || id == BitterMoss;
        /// <summary>About half the floors of the Rot and the Hungry have bitter moss on a wall (fixed by the seed).</summary>
        public bool HasMoss(int floor)
        {
            var z = Zone(floor);
            return (z == PitZone.Rot || z == PitZone.Hungry) && new SeededRandom(Data.seed, "pit/moss:" + floor).Chance(0.5f);
        }
        /// <summary>Scrolls that ride the platform now and then (the chapter's simple spells).</summary>
        public static readonly string[] Scrolls = { "pit_scroll_ember", "pit_scroll_purge", "pit_scroll_stillness", "pit_scroll_ratsense" };

        /// <summary>The 20 prisoner types (Blender/tools/ch6_prisoners.py), by kind.</summary>
        public static readonly string[][] Looks =
        {
            new[] { "pr_worn_1", "pr_worn_2", "pr_worn_3", "pr_worn_4", "pr_worn_5" },
            new[] { "pr_beaten_1", "pr_beaten_2", "pr_beaten_3", "pr_beaten_4", "pr_beaten_5" },
            new[] { "pr_mad_1", "pr_mad_2", "pr_mad_3", "pr_mad_4", "pr_mad_5" },
            new[] { "pr_killer_1", "pr_killer_2", "pr_killer_3", "pr_killer_4", "pr_killer_5" },
        };
        public const string CorvinId = "npc_corvin";
        /// <summary>Every weapon a hand can hold in the Pit (ids are permanent: saves). 2026-11-07, the user: the glass knife,
        /// the bone spear and the chain flail, carried by prisoners and traded, never on the platform.</summary>
        public static readonly string[] Weapons = { "pit_shiv", "pit_bone_club", "pit_chain", "pit_glass_knife", "pit_bone_spear", "pit_chain_flail" };
        /// <summary>What the platform brings now and then (the first three).</summary>
        public static readonly string[] PlatformWeapons = { "pit_shiv", "pit_bone_club", "pit_chain" };
        /// <summary>The pot lid: held in the off hand it takes a quarter off every blow. Not a weapon.</summary>
        public const string PotLid = "pit_pot_lid";

        /// <summary>A weapon for a prisoner on this floor: the deeper, the likelier the heavy ones (weights: shiv, club, chain,
        /// glass knife, spear, flail; shallow → deep).</summary>
        public string ArmFor(int floor, SeededRandom rng)
        {
            float k = Mathf.Clamp01((floor - 1) / (float)Mathf.Max(1, Tuning.floors - 1));
            var w = new[] { Mathf.Lerp(3f, 1f, k), Mathf.Lerp(2.5f, 1.5f, k), Mathf.Lerp(2f, 1.5f, k), Mathf.Lerp(1f, 2f, k), Mathf.Lerp(0.5f, 2f, k), Mathf.Lerp(0.2f, 2f, k) };
            return Weapons[rng.WeightedIndex(w)];
        }

        public static bool IsFood(string dishId)
        {
            foreach (var d in Dishes) if (d.id == dishId) return d.food;
            return false;
        }

        // ------------------------------------------------------------------ zones and the new Pit

        /// <summary>A tap in the wall (2026-11-06, the user): about one floor in four, more often in the Drip where water
        /// already runs down the walls; never at the Bottom or on floor 0. Fixed by the Pit's seed (its own stream, so
        /// nothing else on the floor moves).</summary>
        public bool HasTap(int floor)
        {
            if (floor < 1 || floor >= Bottom) return false;
            if (KindOf(floor) == FloorKind.Flooded) return true;   // the flood comes from somewhere (2026-11-07)
            return new SeededRandom(Data.seed, "pit/tap:" + floor).Chance(Zone(floor) == PitZone.Drip ? 0.45f : 0.2f);
        }

        /// <summary>A real bed (2026-11-06, the user): about one floor in six, most often near the top, rarely deep down;
        /// never at the Bottom or on floor 0. Its own seed stream, like the tap's.</summary>
        public bool HasBed(int floor)
        {
            if (floor < 1 || floor >= Bottom) return false;
            var z = Zone(floor);
            float chance = z == PitZone.Ledge ? 0.3f : z == PitZone.Drip ? 0.2f : z == PitZone.Rot ? 0.12f : 0.08f;
            return new SeededRandom(Data.seed, "pit/bed:" + floor).Chance(chance);
        }

        /// <summary>How far along the south wall the bed stands (room space x), its head to the wall.</summary>
        public float BedX(int floor)
        {
            var r = new SeededRandom(Data.seed, "pit/bed:" + floor);
            r.Chance(0.5f);   // (the draw HasBed made)
            return r.Range(-(PitRoom.RoomHalf - 3f), PitRoom.RoomHalf - 3f);
        }

        /// <summary>Where the floor's tap is: on the east or west wall, how far along it (room space).</summary>
        public (bool east, float z) TapSpot(int floor)
        {
            var r = new SeededRandom(Data.seed, "pit/tap:" + floor);
            r.Chance(0.5f);   // (the draw HasTap made)
            return (r.Chance(0.5f), r.Range(-(PitRoom.RoomHalf - 3f), PitRoom.RoomHalf - 3f));
        }

        // ------------------------------------------------------------------ the prisoners' tricks (2026-11-07, the user)

        /// <summary>What a prisoner can do in a fight beyond a plain blow (<see cref="PrisonerSkills"/>). Worked out from who
        /// they are (seed, id, temper, depth, what they hold, how they look), so nothing new is saved.</summary>
        public PrisonerSkill SkillOf(PrisonerData p)
        {
            if (p == null || p.id == CorvinId) return PrisonerSkill.None;
            if (p.mainHand == "pit_chain") return PrisonerSkill.Chain;
            if (p.mad) return PrisonerSkill.Mad;
            var rng = new SeededRandom(Data.seed, "pit/skill:" + p.id);
            float r = rng.Float01();
            if (p.look != null && p.look.StartsWith("pr_mad")) return r < 0.6f ? PrisonerSkill.Mad : PrisonerSkill.None;
            var zone = Zone(p.floor);
            bool deep = zone == PitZone.Rot || zone == PitZone.Hungry;
            if (p.temper == 0) return PrisonerSkill.None;
            if (deep && r < 0.3f) return PrisonerSkill.Poisoner;
            r = rng.Float01();
            if (p.temper == 2) return r < 0.45f ? PrisonerSkill.Brawler : r < 0.6f ? PrisonerSkill.Thief : PrisonerSkill.None;
            return r < 0.2f ? PrisonerSkill.Thief : r < 0.35f ? PrisonerSkill.Brawler : PrisonerSkill.None;
        }

        // ------------------------------------------------------------------ special floors (2026-11-07, the user)

        /// <summary>The share of floors that are special.</summary>
        public const float SpecialShare = 0.125f;

        /// <summary>What this floor is: about one in eight is special, the kind by the zone (the Drip floods, the Hungry
        /// hangs its cages, the Ledge keeps its shrines). Floor 1, floor 0 and the Bottom are always plain.</summary>
        public FloorKind KindOf(int floor)
        {
            if (floor <= 1 || floor >= Bottom) return FloorKind.Plain;
            var rng = new SeededRandom(Data.seed, "pit/kind:" + floor);
            if (!rng.Chance(SpecialShare)) return FloorKind.Plain;
            float[] w;   // flooded, collapsed, shrine, cages
            switch (Zone(floor))
            {
                case PitZone.Ledge: w = new[] { 0.5f, 1f, 3f, 0.5f }; break;
                case PitZone.Drip: w = new[] { 3f, 1f, 1f, 0.5f }; break;
                case PitZone.Rot: w = new[] { 1.5f, 2f, 0.5f, 1.5f }; break;
                default: w = new[] { 0.5f, 2f, 0.3f, 3f }; break;
            }
            return (FloorKind)(1 + rng.WeightedIndex(w));
        }

        /// <summary>Whether a living prisoner hangs in one of a cage floor's cages, begging to be let out (until he is).</summary>
        public bool CagedPrisoner(int floor) => KindOf(floor) == FloorKind.Cages && !Data.cagesOpened.Contains(floor)
                                                 && new SeededRandom(Data.seed, "pit/caged:" + floor).Chance(0.7f);

        /// <summary>Let out of his cage: a kind prisoner who owes the hero (he joins the floor, and the Pit, like any other).</summary>
        public PrisonerData FreeCaged(int floor)
        {
            if (!Data.cagesOpened.Contains(floor)) Data.cagesOpened.Add(floor);
            var rng = new SeededRandom(Data.seed, "pit/freed:" + floor);
            var p = NewPrisoner(rng, floor, true);
            p.temper = 0; p.reaction = (int)Reaction.Talks; p.sadist = false; p.favour = 6; p.satiety = 0.15f; p.health = 0.5f;
            p.offHand = ""; p.mainHand = "";
            Data.prisoners.Add(p);
            return p;
        }

        /// <summary>What lies hidden behind a collapsed floor's rubble (once): a cure, a potion, a spare weapon or a lid.</summary>
        public string StashOf(int floor)
        {
            var rng = new SeededRandom(Data.seed, "pit/stash:" + floor);
            float r = rng.Float01();
            return r < 0.3f ? HealPotion : r < 0.55f ? Antidote : r < 0.8f ? ArmFor(floor, rng) : PotLid;
        }

        /// <summary>The first prisoner's entries, scratched on the way down years ago (2026-11-07, the user): the floor of
        /// each (the last at the Bottom).</summary>
        public int[] DiaryFloors => new[] { 3, 10, 18, 26, 34, 42, 50, 58, 66, 74, Bottom };
        public int DiaryIndex(int floor) => System.Array.IndexOf(DiaryFloors, floor);

        // ------------------------------------------------------------------ Old Corvin (2026-11-07, the user)

        /// <summary>Old Corvin, never fed by the hero, grows weak (from day <see cref="CorvinWeakDays"/>) and dies (from day
        /// <see cref="CorvinDays"/>; never in front of the hero, only while he's on another floor). Fed once, he lives.</summary>
        public const int CorvinWeakDays = 2, CorvinDays = 11;
        public bool CorvinWeak => !Data.corvinFed && Data.day >= CorvinWeakDays;

        void CorvinAges()
        {
            if (Data.heroFloor == 1 || Data.corvinFed) return;
            foreach (var p in Data.prisoners)
                if (p.id == CorvinId && p.alive && Data.day >= CorvinDays) { Die(p); p.corpseMeat = 0f; }
        }

        /// <summary>How much tougher a prisoner is at this depth (health and blows): 1 on floor 1, 1.8 on the last.</summary>
        public float Toughness(int floor) => 1f + 0.8f * Mathf.Clamp01((floor - 1) / (float)Mathf.Max(1, Tuning.floors - 1));

        /// <summary>A prisoner's health factor here: <see cref="Toughness"/> times his zone's step (backlog 59).</summary>
        public float HealthFactor(int floor) => Toughness(floor) * ZoneStep(Tuning.zoneHealth, floor);
        /// <summary>A prisoner's damage factor here: <see cref="Toughness"/> times his zone's step (backlog 59).</summary>
        public float DamageFactor(int floor) => Toughness(floor) * ZoneStep(Tuning.zoneDamage, floor);

        float ZoneStep(float[] steps, int floor)
        {
            int z = Mathf.Min((int)Zone(floor), (int)PitZone.Hungry);   // the Bottom fights as the Hungry
            return steps != null && z < steps.Length ? steps[z] : 1f;
        }

        public PitZone Zone(int floor) =>
            floor >= Bottom ? PitZone.Bottom : floor <= Tuning.ledgeEnd ? PitZone.Ledge : floor <= Tuning.dripEnd ? PitZone.Drip :
            floor <= Tuning.rotEnd ? PitZone.Rot : PitZone.Hungry;

        /// <summary>Chances of friendly / neutral / cruel by zone: friendly near the top, cruel deep down.</summary>
        static readonly float[][] TemperOdds = { new[] { 0.7f, 0.25f, 0.05f }, new[] { 0.3f, 0.55f, 0.15f }, new[] { 0.1f, 0.5f, 0.4f }, new[] { 0f, 0.25f, 0.75f } };

        /// <summary>Chances of talks / ignores / wary / attacks by temper: some cruel ones only watch, some neutral ones strike.</summary>
        static readonly float[][] ReactionOdds = { new[] { 0.6f, 0.3f, 0.1f, 0f }, new[] { 0.15f, 0.45f, 0.25f, 0.15f }, new[] { 0f, 0.2f, 0.1f, 0.7f } };

        /// <summary>A fresh Pit on the hero's arrival: every floor with its prisoners (Old Corvin Ash one of floor 1's).</summary>
        public static PitData NewPit(int seed, PitTuning tuning = null)
        {
            var t = tuning ?? new PitTuning();
            var d = new PitData { started = true, seed = seed, day = 0, lastMoveDay = 0, heroFloor = 1 };
            var w = new PitWorld(d, t);
            var rng = new SeededRandom(seed, "pit/new");
            for (int f = 1; f <= t.floors; f++)
                for (int k = 0; k < t.prisonersPerFloor; k++)
                {
                    if (f == 1 && k == 0) d.prisoners.Add(new PrisonerData { id = CorvinId, look = CorvinId, floor = 1, temper = 0, satiety = 0.7f });
                    else d.prisoners.Add(w.NewPrisoner(rng, f, true));
                }
            return d;
        }

        /// <summary>A prisoner on a floor: temper by its zone, a look to match, the deeper and crueller the likelier a
        /// weapon in hand. Those already living in the Pit start hungrier and more poisoned the deeper they are; a new
        /// arrival comes fed and clean.</summary>
        PrisonerData NewPrisoner(SeededRandom rng, int floor, bool settled)
        {
            var zone = Zone(floor);
            int temper = rng.WeightedIndex(TemperOdds[(int)zone]);
            var p = new PrisonerData
            {
                id = "pr" + (++Data.nextId).ToString("000"),
                look = LookFor(temper, rng),
                floor = floor, temper = temper,
                reaction = rng.WeightedIndex(ReactionOdds[temper]),
                sadist = rng.Chance(Tuning.sadistShare[temper]),
                satiety = settled ? rng.Range(0.4f, 0.9f) : 0.8f,
                poison = !settled || zone == PitZone.Ledge ? 0f : zone == PitZone.Drip ? rng.Range(0f, 0.1f) : zone == PitZone.Rot ? rng.Range(0.1f, 0.3f) : rng.Range(0.2f, 0.5f),
            };
            float armed = temper == 2 ? 0.25f + 0.6f * floor / Tuning.floors : temper == 1 ? 0.15f * floor / Tuning.floors : 0f;
            if (rng.Chance(armed)) p.mainHand = ArmFor(floor, rng);
            // now and then a spare, to trade (2026-11-07): a weapon or a pot lid kept in the off hand (its own stream, so the
            // rest of the Pit comes out as before)
            var spare = new SeededRandom(Data.seed, "pit/spare:" + p.id);
            if (temper < 2 && spare.Chance(0.1f)) p.offHand = spare.Chance(0.35f) ? PotLid : ArmFor(floor, spare);
            p.rope = new SeededRandom(Data.seed, "pit/rope:" + p.id).Chance(RopeChance(floor));
            GiveCures(p);
            return p;
        }

        /// <summary>Friendly: worn or beaten; neutral: any but killers; cruel: mostly killers, some mad.</summary>
        static string LookFor(int temper, SeededRandom rng)
        {
            int kind = temper == 0 ? rng.Range(0, 2) : temper == 1 ? rng.Range(0, 3) : (rng.Chance(0.75f) ? 3 : 2);
            return rng.Pick(Looks[kind]);
        }

        // ------------------------------------------------------------------ the platform

        /// <summary>The platform stops where anyone is alive: a prisoner, the hero; and always at the Bottom (Nyx).</summary>
        public bool Stops(int floor)
        {
            if (floor >= Bottom || floor == Data.heroFloor) return true;
            foreach (var p in Data.prisoners) if (p.alive && p.floor == floor) return true;
            return false;
        }

        /// <summary>The floors it stops at, top to bottom, the Bottom last.</summary>
        public List<int> StopsInOrder()
        {
            var list = new List<int>();
            for (int f = 1; f <= Bottom; f++) if (Stops(f)) list.Add(f);
            return list;
        }

        /// <summary>This morning's load: dishes drawn anew into the 6 sectors up to a near-fixed amount of food, plus water
        /// jugs, sometimes an antidote, a healing potion or a scroll. Some food has gone off (poison per portion).</summary>
        public void LoadPlatform()
        {
            var rng = new SeededRandom(Data.seed, "pit/load:" + Data.day);
            Data.platform.Clear();
            Data.platformFloor = 0;
            float target = Tuning.dailyFood * (1f + Tuning.dailyFoodSpread * (rng.Float01() * 2f - 1f)) * SeasonFactor(Data.day);
            var weights = new List<float>();
            foreach (var k in Dishes) weights.Add(k.weight);
            float total = 0f;
            while (total < target)
            {
                var kind = Dishes[rng.WeightedIndex(weights)];
                float portions = rng.RangeInclusive(kind.minPortions, kind.maxPortions);
                if (total + portions > target)
                {
                    portions = target - total;   // the last dish only part full: the day's amount stays in its band
                    if (portions < 0.5f) break;
                }
                total += portions;
                Data.platform.Add(new DishData
                {
                    id = kind.id, sector = rng.Range(0, 6), portions = portions,
                    poison = rng.Chance(kind.spoilChance) ? rng.Range(0.04f, 0.12f) : 0f,
                });
            }
            for (int i = rng.RangeInclusive(3, 5); i > 0; i--) Data.platform.Add(new DishData { id = Water, sector = rng.Range(0, 6), portions = 4 });
            rng.RangeInclusive(0, 2); rng.RangeInclusive(0, 2);   // (the old cure draws, so the rest of the load comes out as before)
            // many more cures (2026-11-07, the user: everyone needs them): 6-10 antidotes, 5-8 potions, now and then a pure one
            var cr = new SeededRandom(Data.seed, "pit/load-cures:" + Data.day);
            for (int i = cr.RangeInclusive(6, 10); i > 0; i--) Data.platform.Add(new DishData { id = Antidote, sector = cr.Range(0, 6), portions = 1 });
            for (int i = cr.RangeInclusive(5, 8); i > 0; i--) Data.platform.Add(new DishData { id = HealPotion, sector = cr.Range(0, 6), portions = 1 });
            if (cr.Chance(0.25f)) Data.platform.Add(new DishData { id = PureAntidote, sector = cr.Range(0, 6), portions = 1 });
            if (rng.Chance(0.15f)) Data.platform.Add(new DishData { id = rng.Pick(Scrolls), sector = rng.Range(0, 6), portions = 1 });
            var wr = new SeededRandom(Data.seed, "pit/load-weapon:" + Data.day);   // its own stream: the rest of the load is as it was
            if (wr.Chance(Tuning.weaponChance)) Data.platform.Add(new DishData { id = wr.Pick(PlatformWeapons), sector = wr.Range(0, 6), portions = 1 });
            Data.lastRunDay = Data.day;
        }

        /// <summary>Food portions still on the platform.</summary>
        public float FoodOnPlatform()
        {
            float s = 0f;
            foreach (var d in Data.platform) if (IsFood(d.id)) s += d.portions;
            return s;
        }

        /// <summary>The platform at an off-screen floor: its living prisoners eat, the cruel first and greediest, the
        /// hungriest next; then they grab what else lies there (potions, antidotes, scrolls) into a free hand, so the
        /// deeper the floor, the less of it is left. Returns the portions eaten.</summary>
        public float EatAt(int floor)
        {
            Data.platformFloor = floor;
            var here = new List<PrisonerData>();
            foreach (var p in Data.prisoners) if (p.alive && p.floor == floor) here.Add(p);
            here.Sort((a, b) => a.temper != b.temper ? b.temper.CompareTo(a.temper) : a.satiety.CompareTo(b.satiety));
            float eaten = 0f;
            foreach (var p in here)
            {
                float greed = p.temper == 2 ? Tuning.cruelGreed : p.temper == 1 ? 1.2f : 1f;
                float want = (1f - p.satiety) / Tuning.portionSatiety * greed;
                for (int i = 0; i < Data.platform.Count && want > 0.01f; i++)
                {
                    var d = Data.platform[i];
                    if (!IsFood(d.id) || d.portions <= 0f) continue;
                    float take = Mathf.Min(want, d.portions);
                    d.portions -= take; want -= take; eaten += take;
                    p.satiety = Mathf.Min(1f, p.satiety + take * Tuning.portionSatiety);
                    p.poison = Mathf.Min(1f, p.poison + take * d.poison);
                }
            }
            var rng = new SeededRandom(Data.seed, "pit/grab:" + Data.day + ":" + floor);
            foreach (var p in here)
            {
                if (Grabbable(p) < 0 || !rng.Chance(Tuning.grabChance[p.temper])) continue;
                Grab(p, Grabbable(p));
            }
            Data.platform.RemoveAll(d => d.portions <= 0.001f);
            return eaten;
        }

        /// <summary>While the platform waits at the hero's floor, his floor-mates take from it a portion at a time (the race:
        /// whoever is quicker eats). Returns the dish taken from, or null when they're full or nothing is left.</summary>
        public DishData PrisonerTakesOne(PrisonerData p)
        {
            if (p == null || !p.alive) return null;
            float greed = p.temper == 2 ? Tuning.cruelGreed : p.temper == 1 ? 1.2f : 1f;
            if (p.satiety >= Mathf.Min(1f, 0.55f * greed)) return null;
            foreach (var d in Data.platform)
            {
                if (!IsFood(d.id) || d.portions <= 0.001f) continue;
                float take = Mathf.Min(1f, d.portions);
                d.portions -= take;
                p.satiety = Mathf.Min(1f, p.satiety + take * Tuning.portionSatiety);
                p.poison = Mathf.Min(1f, p.poison + take * d.poison);
                return d;
            }
            return null;
        }

        /// <summary>What on the platform a prisoner would grab into a free hand (a weapon into the main hand; a potion, an
        /// antidote or a scroll into the off hand), or -1.</summary>
        public int Grabbable(PrisonerData p)
        {
            if (p == null || !p.alive) return -1;
            bool mainFree = string.IsNullOrEmpty(p.mainHand), offFree = string.IsNullOrEmpty(p.offHand);
            for (int i = 0; i < Data.platform.Count; i++)
            {
                var d = Data.platform[i];
                if (IsFood(d.id) || d.id == Water || d.portions <= 0.001f) continue;
                if (PitItems.IsWeapon(d.id)) { if (mainFree) return i; continue; }
                // the cures they take only when they need them (2026-11-07, the user: so some reach the deep), up to four
                bool cure = IsCure(d.id), heal = d.id == HealPotion;
                if (cure && p.poison < 0.05f) continue;
                if (heal && p.health > 0.8f) continue;
                if (offFree || ((cure || heal) && p.offHand == d.id && OffCount(p) < 4)) return i;
            }
            return -1;
        }

        void Grab(PrisonerData p, int i)
        {
            var d = Data.platform[i];
            if (PitItems.IsWeapon(d.id)) p.mainHand = d.id; else AddOff(p, d.id);
            d.portions -= 1f;
            UseHeld(p);
        }

        /// <summary>On his own floor, a floor-mate at the platform grabs one thing off it (2026-11-06, the user: they take
        /// the potions and the weapon there too, not only off-screen), the cruel the likeliest (<see cref="PitTuning.grabChance"/>
        /// a try). Returns what was taken, or null.</summary>
        public DishData PrisonerGrabs(PrisonerData p, float roll)
        {
            int i = Grabbable(p);
            if (i < 0 || roll >= Tuning.grabChance[Mathf.Clamp(p.temper, 0, 2)]) return null;
            var d = Data.platform[i];
            var taken = new DishData { id = d.id, portions = 1f, poison = d.poison, sector = d.sector };
            Grab(p, i);
            Data.platform.RemoveAll(x => x.portions <= 0.001f);
            return taken;
        }

        /// <summary>A prisoner drinks what they hold when they need it: an antidote when poison bites, a potion when hurt.</summary>
        void UseHeld(PrisonerData p)
        {
            if (IsCure(p.offHand) && p.poison > 0.3f) { p.poison = Mathf.Max(0f, p.poison - CureOf(p.offHand)); TakeOff(p); }
            else if (p.offHand == HealPotion && p.health < 0.6f) { p.health = Mathf.Min(MaxHealthFactor(p.poison), p.health + Tuning.potionHeal); TakeOff(p); }
        }

        void Die(PrisonerData p)
        {
            p.alive = false;
            p.corpseMeat = Tuning.corpsePortions;
            DropRope(p, 0f, 0f);
        }

        /// <summary>A dead man's rope lies where he fell, for anyone (the hero, or the next who needs one).</summary>
        public void DropRope(PrisonerData p, float x, float z)
        {
            if (p == null || !p.rope) return;
            p.rope = false;
            if (x == 0f && z == 0f) { var r = new SeededRandom(Data.seed, "pit/ropefall:" + p.id); x = r.Range(-8f, 8f); z = r.Range(5f, 9f) * (r.Chance(0.5f) ? 1f : -1f); }
            Data.floorItems.Add(new FloorItemData { floor = p.floor, x = x, z = z, item = new DishData { id = PitItems.Rope, portions = 1f, sector = -1 } });
        }

        /// <summary>A whole run with nobody playing: loaded at the top, every stop eats (the hero's floor too is just
        /// passed: the scene plays that one).</summary>
        public void RunPlatformOffscreen()
        {
            LoadPlatform();
            for (int f = 1; f < Bottom; f++)
                if (f != Data.heroFloor && Stops(f)) EatAt(f);
            Data.platformFloor = Bottom;
        }

        // ------------------------------------------------------------------ the night

        /// <summary>The night off-screen, then the next day; gassing day moves everyone (<see cref="Gas"/>).</summary>
        // ------------------------------------------------------------------ lean and feast (2026-11-07, the user)

        public enum Season { Normal, Lean, Feast }
        /// <summary>The food comes in runs of <see cref="SeasonDays"/> days: lean, normal or a feast, the same for every
        /// floor (the kitchen's mood, the supply carts). On average as much as before.</summary>
        public const int SeasonDays = 4;
        public Season SeasonOf(int day)
        {
            var rng = new SeededRandom(Data.seed, "pit/season:" + Mathf.Max(0, day) / SeasonDays);
            float r = rng.Float01();
            return r < 0.3f ? Season.Lean : r < 0.7f ? Season.Normal : Season.Feast;
        }
        public float SeasonFactor(int day) { var s = SeasonOf(day); return s == Season.Lean ? 0.6f : s == Season.Feast ? 1.4f : 1f; }
        /// <summary>The first day of a run (the day it's noticed).</summary>
        public bool SeasonTurns(int day) => day % SeasonDays == 0;

        // ------------------------------------------------------------------ moods (2026-11-07, the user: hunger changes them)

        /// <summary>A night's change of heart: hunger turns the neutral against everyone and makes the kind wary; a full
        /// stomach calms all but the sadists. (What a prisoner thinks of the hero is <see cref="PrisonerData.favour"/>.)</summary>
        void Moods()
        {
            var rng = new SeededRandom(Data.seed, "pit/mood:" + Data.day);
            foreach (var p in Data.prisoners)
            {
                if (!p.alive || p.id == CorvinId || p.floor > Tuning.floors) continue;
                var r = (Reaction)p.reaction;
                if (p.satiety < 0.25f)
                {
                    if (p.temper == 1 && r != Reaction.Attacks && rng.Chance(0.35f)) p.reaction = (int)Reaction.Attacks;
                    else if (p.temper == 0 && r == Reaction.Talks && rng.Chance(0.3f)) p.reaction = (int)Reaction.Wary;
                }
                else if (p.satiety >= 0.75f && r == Reaction.Attacks && !p.sadist)
                {
                    if (rng.Chance(p.temper == 2 ? 0.2f : 0.5f)) p.reaction = (int)Reaction.Ignores;
                }
                else if (p.satiety >= 0.75f && p.temper == 0 && r == Reaction.Wary && rng.Chance(0.5f)) p.reaction = (int)Reaction.Talks;
            }
        }

        public void EndDay()
        {
            Moods();   // how the day went (fed or not) decides the night's mood
            Data.mossPicked.Clear();   // the moss grows back overnight
            CorvinAges();
            var rng = new SeededRandom(Data.seed, "pit/night:" + Data.day);
            foreach (var p in Data.prisoners)
            {
                if (!p.alive) continue;
                p.satiety = Mathf.Max(0f, p.satiety - Tuning.satietyPerDay);
                if (p.satiety <= 0f) p.health -= Tuning.starveDamagePerDay;
                p.poison = Mathf.Max(0f, p.poison - Tuning.poisonShedPerSleep);
                p.health = Mathf.Min(p.health, MaxHealthFactor(p.poison));
                if (p.health <= 0f) Die(p);
                else UseHeld(p);
            }
            // the starving eat the dead: food, but the meat poisons (the friendly only when there's nothing left in them)
            for (int f = 1; f <= Tuning.floors; f++)
                foreach (var p in Data.prisoners)
                {
                    if (!p.alive || p.floor != f || p.satiety >= (p.temper == 0 ? 0.01f : 0.2f)) continue;
                    foreach (var body in Data.prisoners)
                    {
                        if (body.alive || body.floor != f || body.corpseMeat <= 0f) continue;
                        float take = Mathf.Min(body.corpseMeat, (1f - p.satiety) / Tuning.portionSatiety);
                        body.corpseMeat -= take;
                        p.satiety = Mathf.Min(1f, p.satiety + take * Tuning.portionSatiety);
                        p.poison = Mathf.Min(1f, p.poison + take * Tuning.corpsePoison);
                        if (p.satiety >= 0.99f) break;
                    }
                }
            // the ones cruel for fun hurt a floor-mate, fed or not
            for (int f = 1; f <= Tuning.floors; f++)
                foreach (var p in Data.prisoners)
                {
                    if (!p.alive || p.floor != f || !p.sadist || !rng.Chance(Tuning.tormentChance)) continue;
                    foreach (var v in Data.prisoners)
                        if (v != p && v.alive && v.floor == f && v.id != CorvinId)
                        {
                            v.health -= Tuning.tormentDamage;
                            if (v.health <= 0f) Die(v);
                            break;
                        }
                }
            // a cruel prisoner kills a weak floor-mate now and then
            for (int f = 1; f <= Tuning.floors; f++)
            {
                PrisonerData killer = null, weakest = null;
                foreach (var p in Data.prisoners)
                {
                    if (!p.alive || p.floor != f || p.id == CorvinId) continue;
                    if (p.temper == 2 && killer == null) killer = p;
                    else if (p.satiety < 0.25f && (weakest == null || p.health < weakest.health)) weakest = p;
                }
                if (killer != null && weakest != null && rng.Chance(Tuning.murderChance)) Die(weakest);
            }
            // the desperate jump onto the platform and ride it a few floors down
            foreach (var p in Data.prisoners)
                if (p.alive && p.id != CorvinId && p.floor <= Tuning.floors && p.satiety < 0.25f && rng.Chance(0.1f))
                    p.floor = Mathf.Min(Tuning.floors, p.floor + rng.RangeInclusive(1, 3));
            RopeNight();
            Data.day++;
            if (Data.day - Data.lastMoveDay >= Tuning.moveEveryDays) Gas();
        }

        // ------------------------------------------------------------------ ropes (2026-11-07, the user)

        /// <summary>The share of prisoners owning a rope: rare (about one in twenty), a little more in the middle depths.</summary>
        public float RopeChance(int floor)
        {
            var z = Zone(floor);
            return z == PitZone.Drip || z == PitZone.Rot ? 0.07f : z == PitZone.Bottom ? 0f : 0.03f;
        }

        /// <summary>An older save's prisoners get their ropes the first time it loads (the same ones every time).</summary>
        void DealRopes()
        {
            Data.ropesDealt = true;
            foreach (var p in Data.prisoners)
                if (p.alive && p.id != CorvinId && !p.rope) p.rope = new SeededRandom(Data.seed, "pit/rope:" + p.id).Chance(RopeChance(p.floor));
        }

        public const float LeftRopeTaken = 0.5f, CruelGoesDown = 0.25f, CruelHuntsHero = 0.5f, HungryForRope = 0.35f;

        /// <summary>The night's ropes. A rope left behind doesn't vanish (the user): one the hero left hanging, or lying on a
        /// floor, is taken by someone there now and then, and it's theirs. Then those with ropes move: the hungry climb a
        /// floor up, nearer the food; the cruel now and then climb a floor down to the weaker ones (more likely onto the
        /// hero's floor). Never up onto floor 0, never down to the Bottom.</summary>
        void RopeNight()
        {
            var rng = new SeededRandom(Data.seed, "pit/ropes:" + Data.day);
            // his rope, hanging where he's no longer near it
            for (int i = Data.hung.Count - 1; i >= 0; i--)
            {
                var r = Data.hung[i];
                if (Data.heroFloor == r.floor || Data.heroFloor == r.floor + 1 || !rng.Chance(LeftRopeTaken)) continue;
                var taker = RopeTaker(r.floor, r.floor + 1);
                if (taker != null) { taker.rope = true; Data.hung.RemoveAt(i); }   // (his note of it stays: he doesn't know)
            }
            // ropes lying on the floors
            for (int i = Data.floorItems.Count - 1; i >= 0; i--)
            {
                var fi = Data.floorItems[i];
                if (fi.item == null || fi.item.id != PitItems.Rope || !rng.Chance(LeftRopeTaken)) continue;
                var taker = RopeTaker(fi.floor, fi.floor);
                if (taker == null) continue;
                taker.rope = true;
                fi.item.portions -= 1f;
                if (fi.item.portions <= 0.001f) Data.floorItems.RemoveAt(i);
            }
            // and those with ropes go where they want to be
            foreach (var p in Data.prisoners)
            {
                if (!p.alive || !p.rope || p.id == CorvinId || p.floor >= Bottom) continue;
                if (p.satiety < HungryForRope) { if (p.floor > 1) p.floor--; }
                else if (p.temper == 2 && p.floor < Tuning.floors && rng.Chance(p.floor + 1 == Data.heroFloor ? CruelHuntsHero : CruelGoesDown)) p.floor++;
            }
        }

        /// <summary>Someone on one of these floors without a rope of their own (not Old Corvin), or null.</summary>
        PrisonerData RopeTaker(int a, int b)
        {
            foreach (var p in Data.prisoners)
                if (p.alive && !p.rope && p.id != CorvinId && (p.floor == a || p.floor == b)) return p;
            return null;
        }

        // ------------------------------------------------------------------ what they hold, four of a kind (2026-11-07)

        public static int OffCount(PrisonerData p) => p == null || string.IsNullOrEmpty(p.offHand) ? 0 : Mathf.Max(1, p.offCount);
        /// <summary>One more of a thing into the off hand (onto the same, or into an empty hand).</summary>
        public static void AddOff(PrisonerData p, string id)
        {
            if (p.offHand == id) p.offCount = Mathf.Min(4, OffCount(p) + 1);
            else { p.offHand = id; p.offCount = 1; }
        }
        /// <summary>One of the off hand's things gone (used, given, sold); the hand empties with the last.</summary>
        public static void TakeOff(PrisonerData p)
        {
            int n = OffCount(p) - 1;
            if (n <= 0) { p.offHand = ""; p.offCount = 0; } else p.offCount = n;
        }

        /// <summary>The deep ones carry cures (2026-11-07, the user): in the Rot and the Hungry, with an empty hand, a share
        /// hold one to four antidotes, a few a pure one. Fixed by their id.</summary>
        void GiveCures(PrisonerData p)
        {
            if (p == null || p.id == CorvinId || !string.IsNullOrEmpty(p.offHand)) return;
            var z = Zone(p.floor);
            if (z != PitZone.Rot && z != PitZone.Hungry) return;
            var r = new SeededRandom(Data.seed, "pit/cures:" + p.id);
            if (r.Chance(0.06f)) { p.offHand = PureAntidote; p.offCount = 1; }
            else if (r.Chance(z == PitZone.Hungry ? 0.35f : 0.25f)) { p.offHand = Antidote; p.offCount = r.RangeInclusive(1, 4); }
        }

        void DealCures()
        {
            Data.curesDealt = true;
            foreach (var p in Data.prisoners) if (p.alive) GiveCures(p);
        }

        /// <summary>How many gassings there have been (one every <see cref="PitTuning.moveEveryDays"/> days from day 0).</summary>
        public int GasesSoFar => Data.lastMoveDay / Mathf.Max(1, Tuning.moveEveryDays);

        /// <summary>Per gassing, the chance anyone gets one step crueller, growing with every gassing (the Pit wears
        /// everyone down, 2026-11-07, the user): 3 % a gassing, at most 40 %.</summary>
        public static float AngerChance(int gases) => Mathf.Min(0.4f, 0.03f * gases);
        public const float LedgeCalms = 0.35f, RotHardens = 0.3f, HungryHardens = 0.4f, HungryMaddens = 0.25f;

        /// <summary>Where the gas woke them changes them (2026-11-07, the user): the long wear of the Pit first (<see
        /// cref="AngerChance"/>), then the floor: up on the Ledge, with light and food, they soften a step; in the Rot they
        /// harden; in the Hungry they harden more, and some go mad.</summary>
        void Settle(PrisonerData p, int gases, SeededRandom rng)
        {
            int before = p.temper;
            if (p.temper < 2 && rng.Chance(AngerChance(gases))) p.temper++;
            switch (Zone(p.floor))
            {
                case PitZone.Ledge: if (p.temper > 0 && rng.Chance(LedgeCalms)) p.temper--; break;
                case PitZone.Rot: if (p.temper < 2 && rng.Chance(RotHardens)) p.temper++; break;
                case PitZone.Hungry:
                    if (p.temper < 2 && rng.Chance(HungryHardens)) p.temper++;
                    if (!p.mad && rng.Chance(HungryMaddens)) { p.mad = true; p.look = rng.Pick(Looks[2]); }
                    break;
            }
            if (p.temper != before)
            {
                // how they meet the hero follows the new temper (what they think of him, favour, stays)
                p.reaction = rng.WeightedIndex(ReactionOdds[p.temper]);
                if (p.temper == 2 && !p.sadist) p.sadist = rng.Chance(Tuning.sadistShare[2]);
                if (p.temper < 2) p.sadist = false;
            }
        }

        /// <summary>The floor whose wall always teaches Ember (the second of the hero's gas floors, 2026-11-07, the user).</summary>
        public const int EmberFloor = 30;

        /// <summary>The floor the gas wakes him on at his <paramref name="move"/>-th gassing: the fixed order, then a random
        /// floor (never the one he's on, never the Bottom; backlog 64). Older saves that wrapped the order just go on from
        /// where they are.</summary>
        public int HeroGasFloor(int move, SeededRandom rng)
        {
            var o = Tuning.heroOrder;
            if (o != null && move < o.Length) return o[move];
            int f;
            do f = rng.RangeInclusive(1, Tuning.floors); while (f == Data.heroFloor && Tuning.floors > 1);
            return f;
        }

        /// <summary>Whether the gas has ever woken the hero on this floor (his gas floors so far, <see cref="PitTuning.heroOrder"/>).</summary>
        public bool GassedTo(int floor)
        {
            var o = Tuning.heroOrder;
            if (o == null || o.Length == 0) return false;
            for (int i = 0; i < Data.heroMoves && i < o.Length; i++) if (o[i] == floor) return true;
            return false;
        }

        /// <summary>Whether the gas has come at least once (from then on the HUD tells when it comes next, 2026-11-07).</summary>
        public bool GasSeen => Data.lastMoveDay > 0;
        /// <summary>How many midnights until the next gassing (1 = tonight).</summary>
        public int NightsToGas => Mathf.Max(1, Data.lastMoveDay + Tuning.moveEveryDays - Data.day);

        /// <summary>The gas: every living prisoner wakes on a random floor with what they hold; the hero on the next floor
        /// of the fixed order. Nobody at the Bottom is touched, and nobody is carried there. Old Corvin stays on floor 1.
        /// While everyone sleeps the guards carry out the dead and bring new prisoners in their places, so the Pit stays
        /// full (and hungry).</summary>
        public void Gas()
        {
            var rng = new SeededRandom(Data.seed, "pit/gas:" + Data.day);
            int dead = Data.prisoners.RemoveAll(p => !p.alive && p.id != CorvinId);
            int gases = GasesSoFar + 1;
            foreach (var p in Data.prisoners)
            {
                if (!p.alive || p.floor >= Bottom || p.id == CorvinId) continue;
                // anywhere at all (2026-11-07, the user: "they scatter at random"); a cruel one sent to a shrine floor is
                // sent on, half the time
                p.floor = rng.RangeInclusive(1, Tuning.floors);
                if (p.temper == 2 && KindOf(p.floor) == FloorKind.Shrine && rng.Chance(0.5f)) p.floor = rng.RangeInclusive(1, Tuning.floors);
                Settle(p, gases, rng);
            }
            for (int i = 0; i < dead; i++) Data.prisoners.Add(NewPrisoner(rng, rng.RangeInclusive(1, Tuning.floors), false));
            if (Data.heroFloor < Bottom)
            {
                Data.heroFloor = HeroGasFloor(Data.heroMoves, rng);
                Data.heroMoves++;
            }
            Data.lastMoveDay = Data.day;
        }

        /// <summary>Where the gas wakes a prisoner of this temper (2026-11-06, the user: the kind stay near the top, the cruel
        /// go deep, as in a new Pit — scattering them evenly had put the deep's killers on floor 1). A zone by how likely
        /// that temper is there (<see cref="TemperOdds"/> × the zone's floors), then any floor in it.</summary>
        public int FloorFor(int temper, SeededRandom rng)
        {
            temper = Mathf.Clamp(temper, 0, 2);
            int[] from = { 1, Tuning.ledgeEnd + 1, Tuning.dripEnd + 1, Tuning.rotEnd + 1 };
            int[] to = { Tuning.ledgeEnd, Tuning.dripEnd, Tuning.rotEnd, Tuning.floors };
            var w = new float[4]; float sum = 0f;
            for (int z = 0; z < 4; z++) { w[z] = TemperOdds[z][temper] * Mathf.Max(0, to[z] - from[z] + 1); sum += w[z]; }
            float r = rng.Float01() * sum;
            for (int z = 0; z < 4; z++)
            {
                if (r < w[z] || z == 3)
                {
                    int f = rng.RangeInclusive(from[z], to[z]);
                    // a shrine floor keeps its kind: a cruel one sent there is sent on, half the time (2026-11-07)
                    if (temper == 2 && KindOf(f) == FloorKind.Shrine && rng.Chance(0.5f)) f = rng.RangeInclusive(from[z], to[z]);
                    return f;
                }
                r -= w[z];
            }
            return rng.RangeInclusive(1, Tuning.floors);
        }

        /// <summary>A day with nobody playing: the platform's run, then the night.</summary>
        public void SimulateDay()
        {
            RunPlatformOffscreen();
            EndDay();
        }

        // ------------------------------------------------------------------ poison

        /// <summary>Share of max health left at this poison: 1 at none, nothing at full (the hero keeps 1 HP:
        /// <see cref="EffectiveMaxHealth"/>).</summary>
        public static float MaxHealthFactor(float poison) => Mathf.Clamp01(1f - poison);

        /// <summary>Max health under poison: base × (1 − poison), never below 1 (100 % poison = 1 HP).</summary>
        public static float EffectiveMaxHealth(float baseMax, float poison) => Mathf.Max(1f, baseMax * MaxHealthFactor(poison));

        public int AliveCount()
        {
            int n = 0;
            foreach (var p in Data.prisoners) if (p.alive) n++;
            return n;
        }
    }
}
