using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The survivor's own life on the galleon, run on the game clock (it catches up over sleeps and loads):
    /// his food and his energy; what he catches (0–5 fish a day as his luck runs, each at an hour of its own — none while he's worn
    /// out) goes into his things (<see cref="WorldStash.Buddy"/>: his waterskin, his fish, whatever you hand him —
    /// look in with "What have you got on you?" and take what you like). Hungry, he eats cooked food from them — yours
    /// first, if you gave him some — and when he's down to fewer than three cooked he takes his raw fish to the roaster
    /// and cooks them himself. Out of food altogether he collapses at the rail: feed him,
    /// and an hour later he's back on his feet. Eight hours on the deck unfed and he dies (two until 2026-10-31) — and with him your way off
    /// this ship: a short scene, and it counts as your own death (back to the last save, with at least half an hour
    /// left to feed him). His collapse plays a scene too (<see cref="Cinematics.BuddyFaintCutscene"/>).
    /// Numbers live in the save's story flags; his things in the save's buddy list.
    /// </summary>
    public class BuddyLife : MonoBehaviour
    {
        public const string FoodKey = "c4_bfood", EnergyKey = "c4_benergy", BasketKey = "c4_bbasket", TimeKey = "c4_btime";
        public const string DownKey = "c4_bdown", RecoverKey = "c4_brecover";
        public const string DownFlag = "c4_buddy_down", FedFlag = "c4_buddy_fed", DeadFlag = "c4_buddy_dead";
        public const string FeedService = "c4_feed";
        public const int BasketMax = 40;
        public const string StashSeededFlag = "c4_bstash_seeded";
        /// <summary>He keeps this many cooked fish in hand before he cooks again.</summary>
        const int CookedWanted = 3;
        static readonly string[] FishKinds = { "item_fish_herring_raw", "item_fish_mackerel_raw", "item_fish_cod_raw", "item_fish_herring_raw", "item_fish_eel_raw" };
        /// <summary>Set when he cooked during live play (not catch-up): the manager walks him to the roaster.</summary>
        public static bool CookedJustNow;
        const float FoodPerHour = 0.045f, EnergyPerHour = 0.06f, EnergyBackPerHour = 0.125f, FishFills = 0.22f;
        const float EatBelow = 0.65f, EatUntil = 1f, CollapseAt = 0.01f, DeathHours = 8f, RecoverHours = 1f;   // (the user, 2026-10-31: two hours left no time to fish him a meal)

        public const string FaintSeenKey = "c4_bfaint_seen";
        /// <summary>He got hungry (60 % or less): no making things for you until he's been fed full again (100 %).</summary>
        public const string HungryFlag = "c4_buddy_hungry", AsksFlag = "c4_buddy_asks";
        public const float HungryAt = 0.6f, FullAt = 0.98f;
        public bool Hungry => S != null && S.Flags.Has(HungryFlag);

        /// <summary>Food of any kind in his things (cooked or raw)?</summary>
        public static bool HasFood => CookedCount() + RawCount() > 0;

        /// <summary>The last <see cref="EatNow"/> cooked raw fish first.</summary>
        public static bool LastCooked;

        /// <summary>Can he eat this (cooked food, or raw fish he cooks himself)?</summary>
        public static bool IsFood(ItemDefinition d) => IsCooked(d) || IsRawFish(d);

        /// <summary>He's hungry and you've just handed him something: he eats now, until he's full or it's gone.</summary>
        public int EatNow()
        {
            if (Dead || Down) return 0;
            float food = Food; int ate = 0;
            // raw fish he cooks himself first, at the roaster (the manager walks him there)
            int raw = RawCount();
            if (raw > 0 && Cook(raw) > 0) { CookedJustNow = true; LastCooked = true; } else LastCooked = false;
            while (food < 1f && EatCooked(ref food)) ate++;
            SetNum(FoodKey, Mathf.RoundToInt(food * 1000f));
            UpdateHunger();
            return ate;
        }

        void UpdateHunger()
        {
            var s = S;
            if (s == null) return;
            float f = Food;
            if (f <= HungryAt && !s.Flags.Has(HungryFlag)) s.Flags.Set(HungryFlag, true);
            else if (f >= FullAt && s.Flags.Has(HungryFlag)) s.Flags.Set(HungryFlag, false);
        }
        /// <summary>He died during this session (not in a save loaded that way): the death scene and your own death are due.</summary>
        public static bool DeathPending;
        /// <summary>Set by the death scene: the reload that follows gives at least half an hour to feed him.</summary>
        public static bool MercyAfterReload;
        const float MercyMinutes = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { DeathPending = false; MercyAfterReload = false; CookedJustNow = false; Caught = null; }

        /// <summary>Game minutes he has left lying there unfed (0 if he isn't down, or someone fed him).</summary>
        public int MinutesLeft => Down && !Fed ? Mathf.Max(0, Mathf.RoundToInt(DeathHours * 60f - ((float)Now - Num(DownKey, (int)Now)))) : 0;

        static GameSession S => GameSession.Current;
        GhostShipManager M => GhostShipManager.Current;
        bool started;
        bool shownDown, shownDead;

        public float Food => Num(FoodKey, 800) / 1000f;
        public float Energy => Num(EnergyKey, 800) / 1000f;
        /// <summary>Raw fish he's carrying (his catch, in his things).</summary>
        public int Basket => RawCount();
        public bool Down => S != null && S.Flags.Has(DownFlag);
        public bool Fed => S != null && S.Flags.Has(FedFlag);
        public bool Dead => S != null && S.Flags.Has(DeadFlag);

        static int Num(string k, int fallback) => S != null ? S.Flags.Number(k, fallback) : fallback;
        static void SetNum(string k, int v) { if (S != null) S.Flags.SetNumber(k, v); }
        static double Now => S != null && S.Clock != null ? S.Clock.TotalMinutes : 0.0;

        /// <summary>Starts his clock (the camp is up).</summary>
        public void Begin()
        {
            var s = S;
            if (s == null) return;
            if (s.Flags.Number(TimeKey, -1) < 0)
            {
                SetNum(FoodKey, 850); SetNum(EnergyKey, 850); SetNum(BasketKey, 0);
                SetNum(TimeKey, (int)Now); SetNum(DownKey, -1); SetNum(RecoverKey, -1);
            }
            // he kept a waterskin for himself (the other one is yours)
            if (!s.Flags.Has(StashSeededFlag) && Services.TryGet(out GameDatabase db))
            {
                var skin = db.FindItem("item_refill_waterskin");
                if (skin != null) WorldStash.Buddy.Add(new ItemInstance(skin, 1));
                s.Flags.Set(StashSeededFlag, true);
            }
            // old saves: the catch was a number — turn it into fish in his things
            int oldBasket = Num(BasketKey, 0);
            if (oldBasket > 0) { AddFish(oldBasket, (int)Now); SetNum(BasketKey, 0); }
            // back from his death scene: the save loaded leaves him at least half an hour
            if (MercyAfterReload)
            {
                MercyAfterReload = false;
                if (Down && !Fed && !Dead)
                {
                    int latest = (int)Now - Mathf.RoundToInt(DeathHours * 60f - MercyMinutes);
                    if (Num(DownKey, latest) < latest) SetNum(DownKey, latest);
                }
            }
            started = true;
        }

        /// <summary>Below decks in the hold: his life runs on (nothing to show), and his collapse is told to you down there;
        /// its scene plays once you're back on deck (the user, 2026-10-31).</summary>
        bool away;
        const string WarnedKey = "c4_bfaint_warned";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HookHold()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name != GameSession.HoldScene || S == null || !S.Flags.Has(GhostShipManager.CampFlag)) return;
            var go = new GameObject("Buddy Life (below decks)");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BuddyLife>().away = true;
        }

        void UpdateAway()
        {
            if (S == null || S.IsTraveling || Cinematics.Cutscene.Active) return;
            if (EzraLife.Simulate())   // Ezra's hunger runs on below decks too (2026-10-31), and his death is yours
            {
                UIMessageEvent.Warn("Up on deck, Ezra is dead. Without him, there's no leaving this ship.");
                EzraLife.MercyAfterReload = true;
                var hero = Hero.Current;
                if (hero != null && hero.IsAlive) hero.Damageable.Kill();
                return;
            }
            if (S.Flags.Number(TimeKey, -1) < 0) return;   // his clock never started (the camp scene hasn't run)
            Simulate();
            if (Dead || !Down || Fed) return;
            int stamp = Num(DownKey, -1);
            if (stamp < 0 || Num(WarnedKey, -1) == stamp) return;
            SetNum(WarnedKey, stamp);
            int left = MinutesLeft;
            UIMessageEvent.Warn("Up on deck, your crewmate has collapsed at the rail — nothing left to eat. Get food into him: about " + (left >= 60 ? Mathf.FloorToInt(left / 60f) + " h " + (left % 60) + " min" : left + " min") + " before it's too late.");
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.6f, 0.8f);
        }

        void Update()
        {
            if (away) { UpdateAway(); return; }
            var m = M;
            if (m == null || !m.CampUp || S == null) return;
            if (!started) Begin();
            if (Cinematics.Cutscene.Active) return;
            Simulate();
            UpdateHunger();
            Show();
            Scenes();
        }

        /// <summary>His collapse (once each time he goes down) and his death play as short scenes when they can.</summary>
        void Scenes()
        {
            var s = S; var hero = Hero.Current;
            if (s == null || s.IsTraveling || hero == null || !hero.IsAlive || Time.timeSinceLevelLoad < 2.5f) return;
            if (hero.TryGetComponent(out Survival.HeroRest rest) && rest.IsBusy) return;
            if (DeathPending && Dead) { DeathPending = false; Cinematics.BuddyDeathCutscene.Play(); return; }
            if (Down && !Fed && !Dead)
            {
                int stamp = Num(DownKey, -1);
                if (stamp >= 0 && Num(FaintSeenKey, -1) != stamp)
                {
                    SetNum(FaintSeenKey, stamp);
                    Cinematics.BuddyFaintCutscene.Play(Now - stamp < 15.0, MinutesLeft);
                }
            }
        }

        /// <summary>Runs his life from where it was last left to now, ten game minutes at a time (three days at most).</summary>
        void Simulate()
        {
            int last = Num(TimeKey, (int)Now);
            int now = (int)Now;
            if (now - last > 3 * 1440) last = now - 3 * 1440;
            const int Step = 10;
            while (now - last >= Step)
            {
                last += Step;
                Tick(last, Step / 60f);
                if (Dead) { last = now; break; }
            }
            SetNum(TimeKey, last);
        }

        void Tick(int at, float hours)
        {
            if (Dead) return;
            float food = Food, energy = Energy;
            if (Down)
            {
                int rec = Num(RecoverKey, -1), down = Num(DownKey, at);
                if (rec >= 0 && at >= rec) { GetUp(); return; }
                if (rec < 0 && at - down >= DeathHours * 60f) { Die(); return; }
                return;
            }
            bool asleep = GhostShipManager.AsleepAt(at / 60.0);
            food = Mathf.Max(0f, food - FoodPerHour * hours);
            energy = Mathf.Clamp01(energy + (asleep ? EnergyBackPerHour : -EnergyPerHour) * hours);
            if (!asleep)
            {
                // a cast every few minutes; a day's luck is 0–5 fish all told, each biting at an hour of its own (none when he's worn out)
                if (at % 60 < 10 && energy >= 0.15f && BitesAt(at)) AddFish(1, at);
                // fewer than three cooked and raw fish to hand: every couple of hours he cooks a few at the roaster
                if (CookedCount() < CookedWanted && RawCount() > 0 && at % 120 < 10)
                {
                    int cooked = Cook(CookedWanted + 1);
                    if (cooked > 0 && Now - at < 20) CookedJustNow = true;
                }
                // hungry: cooked food from his own things (yours first), then — if he's starving — a raw fish
                if (food < EatBelow)
                {
                    while (food < EatUntil && EatCooked(ref food)) { }
                    if (food < 0.15f) while (food < 0.4f && TakeRaw() != null) food = Mathf.Min(1f, food + FishFills * 0.6f);
                }
            }
            SetNum(FoodKey, Mathf.RoundToInt(food * 1000f));
            SetNum(EnergyKey, Mathf.RoundToInt(energy * 1000f));
            if (food <= CollapseAt) Collapse(at);
        }

        /// <summary>A day's catch: 0–5 fish (fewer more often), each at one of the day's fishing hours (06–21), fixed per day.</summary>
        public const int MaxFishPerDay = 5;

        static bool BitesAt(int atMinute)
        {
            int day = atMinute / 1440, hour = (atMinute % 1440) / 60;
            var rng = new System.Random(day * 7919 + 13);
            double r = rng.NextDouble();
            int n = r < 0.12 ? 0 : r < 0.32 ? 1 : r < 0.56 ? 2 : r < 0.77 ? 3 : r < 0.92 ? 4 : MaxFishPerDay;
            var hours = new System.Collections.Generic.List<int>();
            for (int h = 6; h <= 21; h++) hours.Add(h);
            for (int i = 0; i < n && hours.Count > 0; i++)
            {
                int k = rng.Next(hours.Count);
                if (hours[k] == hour) return true;
                hours.RemoveAt(k);
            }
            return false;
        }

        // ---------------- his own things ----------------

        static bool IsCooked(ItemDefinition d) => d != null && d.restoreHunger > 0f && d.cooksInto == null;

        static int CookedCount()
        {
            int n = 0;
            foreach (var it in WorldStash.Buddy) if (it != null && IsCooked(it.Definition)) n += it.Count;
            return n;
        }

        /// <summary>Eat one cooked thing from his things (the one you gave him first — the first in the list). False if he has none.</summary>
        static bool EatCooked(ref float food)
        {
            var list = WorldStash.Buddy;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                if (it == null || !IsCooked(it.Definition)) continue;
                food = Mathf.Min(1f, food + Mathf.Max(0.15f, Nourishes(it.Definition)));
                if (it.Count > 1) it.Count--; else list.RemoveAt(i);
                return true;
            }
            return false;
        }

        static bool IsRawFish(ItemDefinition d) => d != null && d.cooksInto != null && d.cooksInto.restoreHunger > 0f;

        static int RawCount()
        {
            int n = 0;
            foreach (var it in WorldStash.Buddy) if (it != null && IsRawFish(it.Definition)) n += it.Count;
            return n;
        }

        /// <summary>Take one raw fish out of his things (null if he has none).</summary>
        static ItemDefinition TakeRaw()
        {
            var list = WorldStash.Buddy;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                if (it == null || !IsRawFish(it.Definition)) continue;
                var d = it.Definition;
                if (it.Count > 1) it.Count--; else list.RemoveAt(i);
                return d;
            }
            return null;
        }

        /// <summary>What bit goes into his things (if there's room — what doesn't fit he throws back).</summary>
        static void AddFish(int n, int at)
        {
            if (n <= 0 || !Services.TryGet(out GameDatabase db)) return;
            var rng = new System.Random(at * 13 + 5);
            for (int i = 0; i < n; i++)
            {
                var d = db.FindItem(FishKinds[rng.Next(FishKinds.Length)]);
                if (d == null || !AddTo(WorldStash.Buddy, new ItemInstance(d, 1))) break;
                if (Now - at < 30.0 && Caught != null) Caught(d.id);   // just now, not caught up from hours ago: he lands it in front of you
            }
        }

        /// <summary>He's just landed a fish (the item id): <see cref="BuddyFisher"/> plays it at the rail.</summary>
        public static event System.Action<string> Caught;

        /// <summary>Cook up to n of his raw fish into cooked ones. Returns how many he cooked.</summary>
        static int Cook(int n)
        {
            int done = 0;
            for (int i = 0; i < n; i++)
            {
                var raw = TakeRaw();
                if (raw == null) break;
                if (!AddTo(WorldStash.Buddy, new ItemInstance(raw.cooksInto, 1))) { AddTo(WorldStash.Buddy, new ItemInstance(raw, 1)); break; }
                done++;
            }
            return done;
        }

        /// <summary>Put an item in his things (stacking where it can). False when he has no room.</summary>
        public static bool AddTo(System.Collections.Generic.List<ItemInstance> list, ItemInstance it)
        {
            foreach (var s in list)
                if (s.CanStackWith(it) && s.Count + it.Count <= s.Definition.maxStack) { s.Count += it.Count; return true; }
            if (list.Count >= WorldStash.BuddySlots) return false;
            list.Add(it);
            return true;
        }

        void Collapse(int at)
        {
            var s = S;
            s.Flags.Set(DownFlag, true); s.Flags.Set(FedFlag, false);
            SetNum(DownKey, at); SetNum(RecoverKey, -1);
        }

        void GetUp()
        {
            var s = S;
            s.Flags.Set(DownFlag, false); s.Flags.Set(FedFlag, false);
            SetNum(DownKey, -1); SetNum(RecoverKey, -1);
            if (Food < 0.2f) SetNum(FoodKey, 200);
        }

        void Die()
        {
            var s = S;
            s.Flags.Set(DeadFlag, true); s.Flags.Set(DownFlag, false); s.Flags.Set(FedFlag, false);
            SetNum(RecoverKey, -1);
            DeathPending = true;
        }

        /// <summary>How much this would fill him (a share of his food bar), or 0 if it isn't food. Raw fish counts too — he's past caring.</summary>
        public static float Nourishes(ItemDefinition d)
        {
            if (d == null) return 0f;
            if (d.restoreHunger > 0f) return d.restoreHunger;
            if (d.cooksInto != null && d.cooksInto.restoreHunger > 0f) return d.cooksInto.restoreHunger * 0.7f;
            return 0f;
        }

        /// <summary>Feed him one of these from what he carries (food you handed him while he was down — it used to sit
        /// there, out of reach, 2026-10-31): an hour later he's back on his feet.</summary>
        public bool FeedFromHisThings(ItemDefinition d)
        {
            if (!Down || Fed || Dead) return false;
            float f = Nourishes(d);
            if (f <= 0f) return false;
            var list = WorldStash.Buddy;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                if (it == null || it.Definition != d) continue;
                if (it.Count > 1) it.Count--; else list.RemoveAt(i);
                SetNum(FoodKey, Mathf.RoundToInt(Mathf.Clamp01(Food + f) * 1000f));
                S.Flags.Set(FedFlag, true);
                SetNum(RecoverKey, (int)Now + Mathf.RoundToInt(RecoverHours * 60f));
                UIMessageEvent.Show("You get some " + d.displayName.ToLowerInvariant() + " into " + (M != null ? M.BuddyName : "him") + ". He chews slowly, eyes half-closed. Give him an hour.", new Color(0.75f, 0.9f, 0.8f));
                return true;
            }
            return false;
        }

        /// <summary>Feed him one of these while he's down: an hour later he's back on his feet.</summary>
        public bool Feed(ItemDefinition d)
        {
            var hero = Hero.Current;
            if (hero == null || !Down || Fed || Dead) return false;
            float f = Nourishes(d);
            if (f <= 0f) return false;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return false;
            for (int i = 0; i < inv.Bag.Capacity; i++)
            {
                var it = inv.Bag[i];
                if (it == null || it.Definition != d) continue;
                inv.Bag.RemoveAt(i, 1);
                SetNum(FoodKey, Mathf.RoundToInt(Mathf.Clamp01(Food + f) * 1000f));
                S.Flags.Set(FedFlag, true);
                SetNum(RecoverKey, (int)Now + Mathf.RoundToInt(RecoverHours * 60f));
                UIMessageEvent.Show("You get some " + d.displayName.ToLowerInvariant() + " into " + (M != null ? M.BuddyName : "him") + ". He chews slowly, eyes half-closed. Give him an hour.", new Color(0.75f, 0.9f, 0.8f));
                return true;
            }
            return false;
        }

        /// <summary>Lying at the rail (down or dead), or back at his rod.</summary>
        void Show()
        {
            var m = M;
            if (m == null || m.Buddy == null) return;
            bool down = Down, dead = Dead;
            if (dead != shownDead)
            {
                shownDead = dead;
                if (dead)
                {
                    // (his body can still be looked at: the bosun's whistle on its cord)
                    foreach (var b in m.Buddy.GetComponentsInChildren<Billboard>(true)) b.ForceHidden = true;
                }
            }
            if (down != shownDown)
            {
                shownDown = down;
                if (!down && !dead) { if (Time.timeSinceLevelLoad > 2f) UIMessageEvent.Show(m.BuddyName + " gets to his feet, shaky, and picks up his rod again.", new Color(0.75f, 0.9f, 0.8f)); m.PutBuddyAtRail(); }
            }
            var fisher = m.Buddy.GetComponent<BuddyFisher>();
            if (fisher != null) fisher.Lying = down || dead;
        }
    }
}
