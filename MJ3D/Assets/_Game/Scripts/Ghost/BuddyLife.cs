using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The survivor's own life on the galleon, run on the game clock (it catches up over sleeps and loads):
    /// his food and his energy; what he catches (every waking hour, 0–3 fish as his luck runs — less when he's worn
    /// out) goes into his basket, and he eats from it first until he's full. What's left he hands over when you talk to
    /// him. Out of fish and out of food he collapses at the rail: talk to him and pick something to feed him, and an
    /// hour later he's back on his feet. Four hours on the deck unfed and he dies.
    /// Everything is kept in the save's story flags (numbers).
    /// </summary>
    public class BuddyLife : MonoBehaviour
    {
        public const string FoodKey = "c4_bfood", EnergyKey = "c4_benergy", BasketKey = "c4_bbasket", TimeKey = "c4_btime";
        public const string DownKey = "c4_bdown", RecoverKey = "c4_brecover";
        public const string DownFlag = "c4_buddy_down", FedFlag = "c4_buddy_fed", DeadFlag = "c4_buddy_dead";
        public const string FeedService = "c4_feed";
        public const int BasketMax = 40;
        const float FoodPerHour = 0.045f, EnergyPerHour = 0.06f, EnergyBackPerHour = 0.125f, FishFills = 0.22f;
        const float EatBelow = 0.65f, EatUntil = 0.9f, CollapseAt = 0.01f, DeathHours = 4f, RecoverHours = 1f;

        static GameSession S => GameSession.Current;
        GhostShipManager M => GhostShipManager.Current;
        bool started;
        bool shownDown, shownDead;

        public float Food => Num(FoodKey, 800) / 1000f;
        public float Energy => Num(EnergyKey, 800) / 1000f;
        public int Basket => Num(BasketKey, 0);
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
            started = true;
        }

        void Update()
        {
            var m = M;
            if (m == null || !m.CampUp || S == null) return;
            if (!started) Begin();
            if (Cinematics.Cutscene.Active) return;
            Simulate();
            Show();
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
            int basket = Basket;
            if (!asleep)
            {
                // a cast every few minutes; on the hour, what bit: 0–3 (fewer when he's worn out)
                if (at % 60 < 10)
                {
                    var rng = new System.Random(at * 31 + 7);
                    double r = rng.NextDouble();
                    int n = r < 0.42 ? 0 : r < 0.77 ? 1 : r < 0.94 ? 2 : 3;
                    if (energy < 0.15f) n /= 2;
                    basket = Mathf.Min(BasketMax, basket + n);
                }
                // he feeds himself first: from the basket until he's full
                if (food < EatBelow) while (basket > 0 && food < EatUntil) { basket--; food = Mathf.Min(1f, food + FishFills); }
            }
            SetNum(FoodKey, Mathf.RoundToInt(food * 1000f));
            SetNum(EnergyKey, Mathf.RoundToInt(energy * 1000f));
            SetNum(BasketKey, basket);
            if (food <= CollapseAt) Collapse(at);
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
        }

        /// <summary>Talk: he eats his fill from the basket, and you get the rest.</summary>
        public void GiveCatch()
        {
            var hero = Hero.Current;
            if (hero == null || S == null) return;
            Simulate();
            string who = M != null ? M.BuddyName : "He";
            var col = new Color(0.95f, 0.85f, 0.7f);
            float food = Food; int basket = Basket;
            while (basket > 0 && food < 0.97f) { basket--; food = Mathf.Min(1f, food + FishFills); }
            SetNum(FoodKey, Mathf.RoundToInt(food * 1000f));
            if (basket <= 0)
            {
                SetNum(BasketKey, 0);
                UIMessageEvent.Show(who + ": \"" + (food < 0.4f ? "Nothing to spare. I've eaten what bit, and I'm still hungry." : "Nothing left over. What bit, I ate — come back later.") + "\"", col);
                return;
            }
            string[] kinds = { "item_fish_herring_raw", "item_fish_mackerel_raw", "item_fish_cod_raw", "item_fish_herring_raw", "item_fish_eel_raw" };
            var inv = hero.GetComponent<HeroInventory>();
            if (!Services.TryGet(out GameDatabase db) || inv == null) return;
            int given = 0;
            var rng = new System.Random((int)Now * 13 + basket);
            for (int i = 0; i < basket; i++)
            {
                var d = db.FindItem(kinds[rng.Next(kinds.Length)]);
                if (d != null && inv.Bag.Add(new ItemInstance(d, 1)) > 0) given++;
                else break;
            }
            SetNum(BasketKey, basket - given);
            string line = given >= 8 ? given + " of them — the fog brings them up! I've had my fill." : given == 1 ? "Just the one to spare. Better than none." : given + " to spare. Not bad, for a dead sea.";
            UIMessageEvent.Show(who + ": \"" + line + "\"" + (given < basket ? "  (Your bag is full — he keeps the other " + (basket - given) + ".)" : ""), col);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 1f, hero.transform.position);
        }

        /// <summary>How much this would fill him (a share of his food bar), or 0 if it isn't food. Raw fish counts too — he's past caring.</summary>
        public static float Nourishes(ItemDefinition d)
        {
            if (d == null) return 0f;
            if (d.restoreHunger > 0f) return d.restoreHunger;
            if (d.cooksInto != null && d.cooksInto.restoreHunger > 0f) return d.cooksInto.restoreHunger * 0.7f;
            return 0f;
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
                    UIMessageEvent.Warn(m.BuddyName + " is dead. Nobody fed him.");
                    foreach (var c in m.Buddy.GetComponentsInChildren<Collider>()) c.enabled = false;
                    foreach (var b in m.Buddy.GetComponentsInChildren<Billboard>(true)) b.ForceHidden = true;
                }
            }
            if (down != shownDown)
            {
                shownDown = down;
                if (down && Time.timeSinceLevelLoad > 2f) UIMessageEvent.Warn(m.BuddyName + " has collapsed by the rail! He hasn't eaten — he needs food.");
                if (!down && !dead) { if (Time.timeSinceLevelLoad > 2f) UIMessageEvent.Show(m.BuddyName + " gets to his feet, shaky, and picks up his rod again.", new Color(0.75f, 0.9f, 0.8f)); m.PutBuddyAtRail(); }
            }
            var fisher = m.Buddy.GetComponent<BuddyFisher>();
            if (fisher != null) fisher.Lying = down || dead;
        }
    }
}
