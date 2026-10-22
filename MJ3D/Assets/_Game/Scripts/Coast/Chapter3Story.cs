using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// The second half of Saltreach, driven by the clock and the story flags (so a load or a rewind always lands right):
    /// <list type="bullet">
    /// <item>"Mending the Light" / "Oil for the Lamp": dialogue and cutscenes; here only the lamp flag matters.</item>
    /// <item>"Shore Leave": the dawn after you agree, Tobias leaves his tower and walks — all day — to your camp; he
    /// spends the night there (a full moon, sea fog, the fishmen frenzied and after him), and the next day too.</item>
    /// <item>"The Long Way Home": late that afternoon he remembers himself and sets off alone; get him to his stair.</item>
    /// <item>The dawn after he is home, a ship comes in to the quay (<see cref="RescueShip"/>).</item>
    /// </list>
    /// If Tobias dies, everything goes back (to the moment he set off home, or to the start of that dusk).
    /// </summary>
    public class Chapter3Story : MonoBehaviour
    {
        public const string PartsQuest = "q_ch3_lamp_parts", OilQuest = "q_ch3_lamp_oil", ShoreQuest = "q_ch3_shore_leave",
                            HomeQuest = "q_ch3_way_home", ShipQuest = "q_ch3_passage";
        public const string Walking = "ch3_keeper_walking", AtCamp = "ch3_keeper_at_camp", NightDone = "ch3_keeper_night_done",
                            Homeward = "ch3_keeper_homeward", Home = "ch3_keeper_home", MoonSeen = "ch3_fullmoon_seen",
                            ShipHere = "ch3_ship_here", MetCaptain = "met_captain", Boarded = "ch3_boarded";
        const string CampDayKey = "ch3_camp_day", HomeDayKey = "ch3_home_day";
        /// <summary>Late in the day after the camp night (80% of the daylight gone) he must go home.</summary>
        public const float HomewardHour = 15.6f;

        public static Chapter3Story Current { get; private set; }
        /// <summary>A frenzied night: Tobias is out in the town and the fishmen know it.</summary>
        public static bool Frenzy { get; private set; }
        /// <summary>Who they are all after on a frenzied night (null otherwise).</summary>
        public static Transform FrenzyFocus { get; private set; }
        /// <summary>The full-moon night by the tent: the fishmen come up changed (see <see cref="FishmanTide"/>).</summary>
        public static bool MoonNight { get; private set; }

        float next, moon;
        bool mapWarmed;
        bool rewinding;

        void Awake() => Current = this;
        void OnDestroy()
        {
            if (Current != this) return;
            Survival.HeroSurvival.FatigueCap = 1f;
            CoastWeather.StoryRain = false;
            Current = null; Frenzy = false; FrenzyFocus = null; MoonNight = false;
            DayNightLighting.FullMoon = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Frenzy = false; FrenzyFocus = null; MoonNight = false; }

        static GameSession S => GameSession.Current;
        static bool Has(string f) => S != null && S.Flags.Has(f);
        static QuestState Q(string id) => S != null ? S.Quests.StateOf(id) : QuestState.Unavailable;

        /// <summary>Set a story flag and let Flag objectives see it.</summary>
        public static void Mark(string flag)
        {
            var s = S; if (s == null) return;
            s.Flags.Set(flag, true);
            s.Quests.OnKeyEvent(ObjectiveKind.Flag, flag);
            if (flag == Boarded)
            {
                // aboard: "Passage Out" is done (whether or not you'd spoken to the captain first)
                if (!s.Flags.Has(MetCaptain)) { s.Flags.Set(MetCaptain, true); s.Quests.OnKeyEvent(ObjectiveKind.Flag, MetCaptain); }
                TurnInIfDone(ShipQuest);
            }
        }

        static void TurnInIfDone(string quest)
        {
            if (Q(quest) == QuestState.Complete) S.CompleteQuest(quest);
        }

        void Update()
        {
            var s = S;
            if (s == null || s.Clock == null || Hero.Current == null || s.IsTraveling || rewinding) return;
            float hour = s.Clock.Hour;
            bool dark = CoastTime.IsDark(hour);

            bool campNight = Has(AtCamp) && !Has(NightDone);
            bool homeward = Has(Homeward) && !Has(Home);
            // the night by the tent is a full moon: bright and blue instead of black, fog lying on the sea
            moon = Mathf.MoveTowards(moon, campNight && dark ? 1f : 0f, Time.deltaTime * 0.25f);
            DayNightLighting.FullMoon = moon;
            SeaFog.Amount = moon;
            Frenzy = dark && (campNight || homeward);
            MoonNight = dark && campNight;
            // escorting him there, the night by the tent and the way home: no sleep, and no running out of energy either
            Survival.HeroSurvival.FatigueCap = NoSleep ? 0.5f : 1f;
            // his long walk to your camp is made in the rain
            CoastWeather.StoryRain = Has(Walking) && !Has(AtCamp);
            FrenzyFocus = Frenzy && KeeperEscort.Current != null && KeeperEscort.Current.Alive ? KeeperEscort.Current.transform : null;

            if (Cinematics.Cutscene.Active || Time.time < next) return;
            next = Time.time + 0.25f;
            GiveSketchMap(s);
            if (!mapWarmed && UI.SketchMap.HeroHasMap()) { mapWarmed = true; UI.SketchMap.Prewarm(); }
            DriveKeeper(s, hour, dark, campNight, homeward);
            DriveBeats(s, hour, dark, campNight);
        }

        void DriveKeeper(GameSession s, float hour, bool dark, bool campNight, bool homeward)
        {
            var st = Q(ShoreQuest);
            // he leaves at first light the morning after you agree (he's asleep by day otherwise)
            if (st == QuestState.Active && !Has(Walking) && !Has(AtCamp) && hour >= CoastTime.DayStart && hour < CoastTime.DuskStart)
            {
                Mark(Walking);
                UIMessageEvent.Show("First light. Somewhere up in the lighthouse an old man is lacing his boots...", new Color(0.8f, 0.85f, 0.95f));
            }
            var npc = KeeperEscort.FindKeeper();
            if (npc == null) return;
            var esc = npc.GetComponent<KeeperEscort>();
            if (Has(Walking) && !Has(AtCamp))
            {
                esc = KeeperEscort.Take(npc);
                if (esc.Current_Mode != KeeperEscort.Mode.Outbound) esc.SetMode(KeeperEscort.Mode.Outbound, ArrivedAtCamp);
            }
            else if (Has(AtCamp) && !Has(Homeward))
            {
                esc = KeeperEscort.Take(npc);
                if (esc.Current_Mode != KeeperEscort.Mode.Camp)
                {
                    if ((npc.transform.position - KeeperEscort.CampSpot()).sqrMagnitude > 9f) esc.PlaceAtCamp();   // loaded / rewound into it
                    esc.SetMode(KeeperEscort.Mode.Camp);
                }
            }
            else if (homeward)
            {
                esc = KeeperEscort.Take(npc);
                if (esc.Current_Mode != KeeperEscort.Mode.Homeward && !esc.OnStairs)
                {
                    if (npc.transform.position.y > 6f) esc.PlaceAtCamp();   // a rewind put him back in his tower: he left from the camp
                    esc.SetMode(KeeperEscort.Mode.Homeward, null, ReachedHome);
                }
            }
            else if (esc != null && esc.Current_Mode != KeeperEscort.Mode.None && !esc.OnStairs)
            {
                esc.SetMode(KeeperEscort.Mode.None);
                Destroy(esc);
            }
        }

        /// <summary>Saves where "Mending the Light" was already under way before the map existed: hand it over once.</summary>
        static void GiveSketchMap(GameSession s)
        {
            if (Q(PartsQuest) != QuestState.Active || s.Flags.Has("ch3_sketch_given")) return;
            s.Flags.Set("ch3_sketch_given", true);
            var inv = Hero.Current.GetComponent<HeroInventory>();
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return;
            foreach (var it in inv.AllItems()) if (it.Definition.id == UI.SketchMap.ItemId) return;
            var def = db.FindItem(UI.SketchMap.ItemId);
            if (def != null && inv.Add(new Items.ItemInstance(def, 1)) > 0)
                UIMessageEvent.Show("Tobias's sketch map of the town is in your bag — five houses circled in red (Tab, or left-click it).", new Color(0.85f, 0.8f, 0.65f));
        }

        void ArrivedAtCamp()
        {
            var s = S; if (s == null) return;
            Mark(AtCamp);
            s.Flags.SetNumber(CampDayKey, s.Clock.Day);
            UIMessageEvent.Show("Tobias lowers himself down by your fire with a groan. \"Ah. Water you can hear running. I'd forgotten.\"", new Color(0.85f, 0.85f, 0.75f));
            if (s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.7f, 0.8f, 0.9f));
        }

        void ReachedHome()
        {
            var s = S; if (s == null) return;
            Mark(Home);
            s.Flags.SetNumber(HomeDayKey, s.Clock.Day);
            s.ClearCoastCheckpoint();
            TurnInIfDone(HomeQuest);
            UIMessageEvent.Show("Tobias is on his stair — and nothing follows him up. He made it.", new Color(0.75f, 0.9f, 0.8f));
            UIMessageEvent.Show("\"Go and sleep,\" he calls down. \"I'll keep the lamp burning all night. If there's a ship out there, it'll see us by morning.\"", new Color(0.85f, 0.85f, 0.75f));
        }

        void DriveBeats(GameSession s, float hour, bool dark, bool campNight)
        {
            int day = s.Clock.Day;
            // the full moon: the moment it is up over the night by the tent (and the fog with it)
            if (campNight && !Has(MoonSeen) && dark && moon > 0.9f && (hour >= CoastTime.DuskStart || hour < 5f)) { Cinematics.StoryCutscenes.Play(Cinematics.StoryCutscenes.FullMoon); return; }
            // through the night: dawn ends Shore Leave
            if (campNight && day > s.Flags.Number(CampDayKey, day) && hour >= CoastTime.DayStart && hour < CoastTime.DuskStart)
            {
                Mark(NightDone);
                TurnInIfDone(ShoreQuest);
                UIMessageEvent.Show("Dawn. Tobias is grey with tiredness — and alive. \"What a night,\" he says. \"What a sea.\"", new Color(0.85f, 0.85f, 0.75f));
                s.SaveGame();
                return;
            }
            // the afternoon after: he remembers his lamp (wherever you are)
            if (Has(NightDone) && !Has(Homeward) && (hour >= HomewardHour || hour < CoastTime.DayStart))
            {
                // slept (or idled) past it: he'd be setting off in the dark, with the whole sea after him, and every
                // rewind would land back there. Turn the clock back to the afternoon — he wakes you in good time.
                if (hour > HomewardHour + 0.25f || hour < CoastTime.DayStart)
                {
                    int d = hour < CoastTime.DayStart ? day - 1 : day;
                    s.Clock.SetTotalMinutes((d - 1) * Survival.GameClock.MinutesPerDay + HomewardHour * 60.0);
                    UIMessageEvent.Show("Tobias shakes you awake. \"Up! The sun's going down — I have a lamp to light.\"", new Color(0.85f, 0.85f, 0.75f));
                }
                s.TakeCoastCheckpoint();   // dying from here on (him or you) comes back to this moment
                Cinematics.StoryCutscenes.Play(Cinematics.StoryCutscenes.KeeperHomeward);
                return;
            }
            // the morning after he's home: a ship
            if (Has(Home) && !Has(ShipHere) && day > s.Flags.Number(HomeDayKey, day) && hour >= CoastTime.DayStart && hour < 14f)
            {
                Cinematics.StoryCutscenes.Play(Cinematics.StoryCutscenes.ShipArrives);
                return;
            }
        }

        /// <summary>Tobias is on the road or by your fire for the night: no going to bed.</summary>
        public static bool NoSleep =>
            (Has(Walking) && !Has(AtCamp)) || (Has(AtCamp) && !Has(NightDone)) || (Has(Homeward) && !Has(Home));
        public const string NoSleepLine = "Not now — Tobias is counting on you to keep watch.";

        /// <summary>The day after the camp night, sleep by day ends just before Tobias sets off home (not at dusk).</summary>
        public static bool WakeForHomeward(float now, out float wakeHour)
        {
            wakeHour = HomewardHour - 0.1f;
            return Has(NightDone) && !Has(Homeward) && now >= CoastTime.DayStart && now < wakeHour;
        }

        /// <summary>Tobias has fallen: back to the checkpoint (or the start of this dusk).</summary>
        public void KeeperDown()
        {
            if (rewinding) return;
            var s = S; if (s == null) return;
            rewinding = true;
            UIMessageEvent.Warn("Tobias falls... No. Not like this.");
            StartCoroutine(Rewind(s));
        }

        System.Collections.IEnumerator Rewind(GameSession s)
        {
            yield return new WaitForSeconds(2.2f);
            if (!s.RewindCoast("Again. Keep them off Tobias this time.")) { rewinding = false; if (KeeperEscort.Current != null) KeeperEscort.Current.HealFully(); }
        }

        // ---------------- cutscene ends ----------------

        /// <summary>The homeward cutscene is over (or skipped): off he goes.</summary>
        public static void BeginHomeward()
        {
            Mark(Homeward);
            if (Q(HomeQuest) == QuestState.Unavailable) S.StartQuest(HomeQuest);
        }

        public static void ShipArrived()
        {
            Mark(ShipHere);
            if (Q(ShipQuest) == QuestState.Unavailable) S.StartQuest(ShipQuest);
            S.SaveGame();
        }
    }
}
