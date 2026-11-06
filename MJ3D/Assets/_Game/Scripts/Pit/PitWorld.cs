using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Pit
{
    public enum PitZone { Ledge, Drip, Rot, Hungry, Bottom }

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
        public static readonly string[] Weapons = { "pit_shiv", "pit_bone_club", "pit_chain" };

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
            if (rng.Chance(armed)) p.mainHand = rng.Pick(Weapons);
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
            float target = Tuning.dailyFood * (1f + Tuning.dailyFoodSpread * (rng.Float01() * 2f - 1f));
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
            for (int i = rng.RangeInclusive(0, 2); i > 0; i--) Data.platform.Add(new DishData { id = Antidote, sector = rng.Range(0, 6), portions = 1 });
            for (int i = rng.RangeInclusive(0, 2); i > 0; i--) Data.platform.Add(new DishData { id = HealPotion, sector = rng.Range(0, 6), portions = 1 });
            if (rng.Chance(0.15f)) Data.platform.Add(new DishData { id = rng.Pick(Scrolls), sector = rng.Range(0, 6), portions = 1 });
            var wr = new SeededRandom(Data.seed, "pit/load-weapon:" + Data.day);   // its own stream: the rest of the load is as it was
            if (wr.Chance(Tuning.weaponChance)) Data.platform.Add(new DishData { id = wr.Pick(Weapons), sector = wr.Range(0, 6), portions = 1 });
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
                if (PitItems.IsWeapon(d.id) ? mainFree : offFree) return i;
            }
            return -1;
        }

        void Grab(PrisonerData p, int i)
        {
            var d = Data.platform[i];
            if (PitItems.IsWeapon(d.id)) p.mainHand = d.id; else p.offHand = d.id;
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
            if (p.offHand == Antidote && p.poison > 0.3f) { p.poison = Mathf.Max(0f, p.poison - Tuning.antidoteCure); p.offHand = ""; }
            else if (p.offHand == HealPotion && p.health < 0.6f) { p.health = Mathf.Min(MaxHealthFactor(p.poison), p.health + Tuning.potionHeal); p.offHand = ""; }
        }

        void Die(PrisonerData p)
        {
            p.alive = false;
            p.corpseMeat = Tuning.corpsePortions;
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
        public void EndDay()
        {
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
            Data.day++;
            if (Data.day - Data.lastMoveDay >= Tuning.moveEveryDays) Gas();
        }

        /// <summary>The gas: every living prisoner wakes on a random floor with what they hold; the hero on the next floor
        /// of the fixed order. Nobody at the Bottom is touched, and nobody is carried there. Old Corvin stays on floor 1.
        /// While everyone sleeps the guards carry out the dead and bring new prisoners in their places, so the Pit stays
        /// full (and hungry).</summary>
        public void Gas()
        {
            var rng = new SeededRandom(Data.seed, "pit/gas:" + Data.day);
            int dead = Data.prisoners.RemoveAll(p => !p.alive && p.id != CorvinId);
            foreach (var p in Data.prisoners)
                if (p.alive && p.floor < Bottom && p.id != CorvinId) p.floor = FloorFor(p.temper, rng);
            for (int i = 0; i < dead; i++) Data.prisoners.Add(NewPrisoner(rng, rng.RangeInclusive(1, Tuning.floors), false));
            if (Data.heroFloor < Bottom)
            {
                Data.heroFloor = Tuning.heroOrder[Data.heroMoves % Tuning.heroOrder.Length];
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
            for (int z = 0; z < 4; z++) { if (r < w[z] || z == 3) return rng.RangeInclusive(from[z], to[z]); r -= w[z]; }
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
