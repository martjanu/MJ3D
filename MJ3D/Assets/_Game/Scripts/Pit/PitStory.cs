using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Chapter VI's story: its flags, quests and Nyx's state (all kept in the story flags, so the save carries them).
    /// <list type="bullet">
    /// <item>Old Corvin Ash on floor 1 tells you about the Bottom: quest <see cref="QuestBottom"/>.</item>
    /// <item>At the Bottom, Nyx: poisoned through (<see cref="NyxPoisonKey"/> 100) and starving (<see cref="NyxFoodKey"/> 0).
    /// You feed her in talk from your hands (<see cref="QuestNyx"/>); at poison 0 and a full stomach she stands, and
    /// teaches you Shadowstep. Each night she sheds a little poison and gets hungrier, like everyone.</item>
    /// <item>Then out (<see cref="QuestEscape"/>): the platform up past floor 1 to floor 0, Nyx through the staff, out by the staff door.</item>
    /// </list>
    /// Ids are permanent (saves).
    /// </summary>
    public static class PitStory
    {
        public const string Started = "chapter6_started", Done = "chapter6_done";
        public const string MetCorvin = "ch6_met_corvin", BottomReached = "ch6_bottom_reached", NyxMet = "ch6_nyx_met", NyxUp = "ch6_nyx_up",
                            Taught = "ch6_shadowstep_taught", Floor0 = "ch6_floor0", Escaped = "ch6_escaped";
        /// <summary>For the achievements: a blind fish caught, the dead eaten, all four of the Pit's spells learned.</summary>
        public const string FishCaught = "ch6_fish_caught", AteTheDead = "ch6_ate_dead", AllPitSpells = "ch6_all_pit_spells";
        /// <summary>Corvin's rope traded for food (2026-11-06).</summary>
        public const string GotRope = "ch6_got_rope";
        /// <summary>What Corvin asks for his rope, in portions of food (clean or not; never the meat of the dead).</summary>
        public const int RopePrice = 2;
        public const string NyxPoisonKey = "ch6_nyx_poison", NyxFoodKey = "ch6_nyx_food";
        /// <summary>Her health (2026-11-07, the user): 1 when he finds her; it mends in the dark once she's clean and fed.</summary>
        public const string NyxHealthKey = "ch6_nyx_health";
        /// <summary>Her thirst (2026-11-08, the user): water, 1 when he finds her, as her food.</summary>
        public const string NyxWaterKey = "ch6_nyx_water";
        /// <summary>Fed enough to mend and to stand (a full stomach is two portions; the night takes some).</summary>
        public const int NyxFedEnough = 50;
        /// <summary>Below this much food or water in her she doesn't mend at all.</summary>
        public const int NyxMendsFrom = 25;
        /// <summary>How fast she mends in the dark: whole in about eight game hours from nothing.</summary>
        public const float NyxHealPerMinute = 100f / (8f * 60f);
        public const string QuestBottom = "q_ch6_bottom", QuestNyx = "q_ch6_nyx", QuestEscape = "q_ch6_escape";
        public const string CorvinNpc = "npc_corvin", NyxNpc = "npc_nyx";
        public const string Shadowstep = "skill_pit_shadowstep";

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag)
        {
            if (S == null || S.Flags.Has(flag)) return;
            S.Flags.Set(flag, true);
            S.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, flag);
        }

        /// <summary>Hand a quest in on the spot (its objective is met by the story, not by walking back to the giver).</summary>
        public static void TurnIn(string questId)
        {
            if (S == null) return;
            var st = S.Quests.StateOf(questId);
            if (st == Quests.QuestState.Active || st == Quests.QuestState.Complete) S.CompleteQuest(questId);
        }

        public static int NyxPoison => S != null ? S.Flags.Number(NyxPoisonKey, 100) : 100;
        public static int NyxFood => Mathf.Max(1, S != null ? S.Flags.Number(NyxFoodKey, 1) : 1);   // (never below 1 %: 2026-11-08, the user)
        public static int NyxWater => Mathf.Max(1, S != null ? S.Flags.Number(NyxWaterKey, 1) : 1);
        public static int NyxHealth => S != null ? S.Flags.Number(NyxHealthKey, 1) : 1;

        // ------------------------------------------------------------------ Nyx's care (dialogue actions)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            DialogueActions.Register("nyx_feed_main", () => Feed(true));
            DialogueActions.Register("nyx_feed_off", () => Feed(false));
            DialogueActions.Register("nyx_feed_pocket1", () => Feed(UI.HandPlace.Pocket1));
            DialogueActions.Register("nyx_feed_pocket2", () => Feed(UI.HandPlace.Pocket2));
            DialogueActions.Register("nyx_status", Status);
            DialogueActions.Register("nyx_window", PitNyxPanel.Open);   // her care in a window (2026-11-07)
            DialogueActions.Register("nyx_teach", Teach);
            DialogueActions.Register("corvin_rope", TradeRope);
            DialogueActions.Register("corvin_feed", FeedCorvin);
        }

        static void CorvinSays(string line) => UIMessageEvent.Show("Old Corvin Ash: “" + line + "”", new Color(0.85f, 0.8f, 0.7f));

        // ------------------------------------------------------------------ Old Corvin's fate (2026-11-07, the user)

        /// <summary>Set while he's weak from going unfed (his talk opens on it; <see cref="PitWorld.CorvinWeak"/>).</summary>
        public const string CorvinWeakFlag = "ch6_corvin_weak", CorvinGone = "ch6_corvin_gone";

        public static bool CorvinAlive(PitWorld w)
        {
            if (w == null) return true;
            foreach (var p in w.Data.prisoners) if (p.id == PitWorld.CorvinId) return p.alive;
            return true;
        }

        /// <summary>The weak flag follows the days (called each night and on arrival).</summary>
        public static void CorvinDay(PitWorld w)
        {
            if (S == null || w == null) return;
            S.Flags.Set(CorvinWeakFlag, CorvinAlive(w) && w.CorvinWeak);
        }

        /// <summary>A portion of the hero's food for the old man: he lives on (the count of unfed days starts again).</summary>
        public static void FeedCorvin()
        {
            var pm = PitManager.Current;
            if (pm == null || S == null) return;
            var d = pm.World.Data;
            foreach (UI.HandPlace p in PitItems.HandsFirst)
            {
                var h = PitItems.At(d, p);
                if (PitItems.IsEmpty(h) || h.id == PitItems.Corpse || PitItems.UseOf(h.id) != PitUse.Eat) continue;
                h.portions -= 1f;
                if (h.portions <= 0.001f) PitItems.Drop(d, p);
                d.corvinFedDay = d.day; d.corvinFed = true;
                CorvinDay(pm.World);
                pm.HandsChanged();
                Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
                CorvinSays(Random.value < 0.5f ? "Ah. Warm, almost. You're a strange one, feeding the old. Thank you." : "Bless you. I'll last a while yet on that.");
                return;
            }
            CorvinSays("Kind words don't fill a belly. Bring a portion, if you've one to spare.");
        }

        /// <summary>Will the rope have a place once he's paid (the user, 2026-11-07: it goes only to a free hand or pocket,
        /// never to the floor)? A place is free now, or the payment empties it (the food is paid in the same order).</summary>
        public static bool RoomForRope(PitData d)
        {
            float owed = RopePrice;
            foreach (UI.HandPlace p in System.Enum.GetValues(typeof(UI.HandPlace)))
            {
                var h = PitItems.At(d, p);
                if (PitItems.IsEmpty(h)) return true;
                if (owed <= 0.001f || h.id == PitItems.Corpse || PitItems.UseOf(h.id) != PitUse.Eat) continue;
                float take = Mathf.Min(owed, h.portions);
                owed -= take;
                if (h.portions - take <= 0.001f) return true;
            }
            return false;
        }

        /// <summary>Corvin's rope for two portions of food from the hero's hands and pockets (2026-11-06, the user): into a
        /// free hand first, then a pocket; with no room he keeps it (and the food).</summary>
        public static void TradeRope()
        {
            var pm = PitManager.Current;
            if (pm == null || S == null || Has(GotRope)) return;
            var d = pm.World.Data;
            float food = 0f;
            foreach (UI.HandPlace p in System.Enum.GetValues(typeof(UI.HandPlace)))
            {
                var h = PitItems.At(d, p);
                if (!PitItems.IsEmpty(h) && h.id != PitItems.Corpse && PitItems.UseOf(h.id) == PitUse.Eat) food += h.portions;
            }
            if (food < RopePrice - 0.001f) { CorvinSays("Two portions. Bread, stew, anything that isn't a man. Come back when you've got them."); return; }
            if (!RoomForRope(d)) { CorvinSays("And where would you carry it? Your hands are full and so are your pockets. Free one, then we'll talk."); return; }
            float owed = RopePrice;
            foreach (UI.HandPlace p in System.Enum.GetValues(typeof(UI.HandPlace)))
            {
                if (owed <= 0.001f) break;
                var h = PitItems.At(d, p);
                if (PitItems.IsEmpty(h) || h.id == PitItems.Corpse || PitItems.UseOf(h.id) != PitUse.Eat) continue;
                float take = Mathf.Min(owed, h.portions);
                h.portions -= take; owed -= take;
                if (h.portions <= 0.001f) PitItems.Drop(d, p);
            }
            if (PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 }, PitItems.HandsFirst) == null) return;   // (RoomForRope said there'd be room)
            Mark(GotRope);
            pm.HandsChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            CorvinSays("Thirty years I've carried that, waiting to be young enough to use it. Hook it on the edge, climb down a floor. Two tugs and it comes down after you.");
        }

        /// <summary>Give her what a hand holds: food fills her (half a stomach a portion), an antidote takes 40 of her
        /// poison, water and a healing potion help her bear it; spoiled food poisons her as it would you.</summary>
        public static void Feed(bool main) => Feed(main ? UI.HandPlace.Main : UI.HandPlace.Off);

        public static void Feed(UI.HandPlace place)
        {
            var pm = PitManager.Current;
            if (pm == null || S == null) return;
            var d = pm.World.Data;
            var h = PitItems.At(d, place);
            if (PitItems.IsEmpty(h)) { Say(PitItems.IsPocket(place) ? "Nothing in that pocket. Nothing in my stomach either." : "Your hand's empty. So is my stomach."); return; }
            var use = PitItems.UseOf(h.id);
            if (h.id == PitItems.Corpse) { Say("Not that. Never that. I'd rather die down here."); return; }
            int food = NyxFood, poison = NyxPoison;
            switch (use)
            {
                case PitUse.Eat:
                    if (food >= 100) { Say("I'm full. Keep it for yourself."); return; }
                    food = Mathf.Min(100, food + Mathf.RoundToInt(pm.World.Tuning.portionSatiety * 100f));
                    poison = Mathf.Min(100, poison + Mathf.RoundToInt(h.poison * 100f));
                    Say(h.poison > 0.001f ? "It's off... I can taste it. I'll eat it anyway." : "Clean. Gods. It's clean.");
                    break;
                case PitUse.Antidote:
                    if (poison <= 0) { Say("There's nothing left in me to cure."); return; }
                    poison = Mathf.Max(0, poison - Mathf.RoundToInt(pm.World.CureOf(h.id) * 100f));
                    Say(poison <= 0 ? "...It's gone. The poison's gone." : "Bitter. It burns going down. ...Thank you.");
                    break;
                case PitUse.Drink:
                    if (NyxWater >= 100) { Say("Enough. My stomach's sloshing."); return; }
                    S.Flags.SetNumber(NyxWaterKey, Mathf.Min(100, NyxWater + Mathf.RoundToInt(PitItems.DrinkWater * 100f)));
                    Say(NyxWater >= PitStory.NyxFedEnough ? "Water. I'd forgotten how it tastes." : "More. Please.");
                    break;
                case PitUse.Heal:
                    if (NyxHealth >= 100) { Say("I'm whole. Keep it."); return; }
                    S.Flags.SetNumber(NyxHealthKey, Mathf.Min(100, NyxHealth + Mathf.RoundToInt(pm.World.Tuning.potionHeal * 100f)));
                    Say(poison > 0 ? "It keeps me alive. It won't get me up while the poison's in me." : "Warm. That helps.");
                    break;
                default:
                    Say("What would I do with that?"); return;
            }
            PitItems.UseOne(d, place, out _, out _);
            pm.HandsChanged();
            S.Flags.SetNumber(NyxFoodKey, food);
            S.Flags.SetNumber(NyxPoisonKey, poison);
            CheckUp();
        }

        public static void Status()
        {
            int p = NyxPoison, f = NyxFood;
            string body = p >= 75 ? "The poison's in everything. My hands won't close." : p >= 40 ? "Better. The shaking's less." : p > 0 ? "Nearly clean. Nearly." : "The poison's gone. I can feel my legs.";
            string belly = f <= 0 ? "And I haven't eaten in days." : f < 50 ? "Still hungry. Always hungry." : f < 100 ? "A little more, and I could stand." : "I'm fed.";
            Say(body + " " + belly);
            UIMessageEvent.Show("Nyx — poison " + p + " %, hunger " + (100 - f) + " %", new Color(0.75f, 0.68f, 0.85f));
        }

        /// <summary>Clean, fed and whole: she stands (2026-11-07, the user: and then her scene, thanks and the way out).</summary>
        public static void CheckUp()
        {
            if (S == null || Has(NyxUp) || !Has(NyxMet) || NyxPoison > 0 || NyxFood < NyxFedEnough || NyxWater < NyxFedEnough || NyxHealth < 100) return;
            var pm = PitManager.Current;
            if (pm == null || pm.World == null || pm.HeroFloor < pm.World.Bottom) return;   // she stands with him there to see it
            Mark(NyxUp);
            TurnIn(QuestNyx);
            S.StartQuest(QuestEscape);
            UIMessageEvent.Show("Nyx gets to her feet.", new Color(0.85f, 0.75f, 1f));
            if (PitManager.Current != null) PitManager.Current.NyxStood();
        }

        static void Teach()
        {
            if (Has(Taught)) return;
            Mark(Taught);
            PitHero.Learn(Hero.Current, Shadowstep);
        }

        /// <summary>She mends in the dark (her passive, 2026-11-07, the user): only clean and with something in her; whole, she
        /// stands. <paramref name="minutes"/> of game time; the fraction is carried by the caller.</summary>
        public static void NyxMends(ref float carry, float minutes)
        {
            if (S == null || !Has(NyxMet) || Has(NyxUp) || NyxPoison > 0 || NyxFood < NyxMendsFrom || NyxWater < NyxMendsFrom) { carry = 0f; return; }
            int h = NyxHealth;
            if (h >= 100) { CheckUp(); return; }
            carry += minutes * NyxHealPerMinute;
            int add = Mathf.FloorToInt(carry);
            if (add <= 0) return;
            carry -= add;
            S.Flags.SetNumber(NyxHealthKey, Mathf.Min(100, h + add));
            if (h + add >= 100) CheckUp();
        }

        /// <summary>The Pit's night for her: hungrier, a little less poisoned (until she's up: then she heals in the dark).</summary>
        public static void NyxNight(PitTuning t)
        {
            if (S == null || !Has(NyxMet) || Has(NyxUp)) return;
            S.Flags.SetNumber(NyxFoodKey, Mathf.Max(1, NyxFood - Mathf.RoundToInt(t.satietyPerDay * 100f)));
            S.Flags.SetNumber(NyxWaterKey, Mathf.Max(1, NyxWater - Mathf.RoundToInt(t.satietyPerDay * 100f)));   // thirst as hunger
            S.Flags.SetNumber(NyxPoisonKey, Mathf.Max(0, NyxPoison - Mathf.RoundToInt(t.poisonShedPerSleep * 100f)));
        }

        static void Say(string line) => UIMessageEvent.Show("Nyx: “" + line + "”", new Color(0.8f, 0.72f, 0.9f));
    }
}
