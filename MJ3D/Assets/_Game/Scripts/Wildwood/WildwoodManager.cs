using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's scene (Scenes/Chapter7 Wildwood/Wildwood.unity): the four regions and the hidden hamlet as
    /// <see cref="WildwoodRegion"/> roots, only the hero's one active; the search level (<see cref="SearchLevel"/>);
    /// region changes (one way, a story save at the new start, half the stars kept); campfire saves at 0–1 stars.
    /// <list type="bullet">
    /// <item>Hunters tell it when they see him (<see cref="ReportSeen"/>); cover tells it when he's hidden
    /// (<see cref="InCover"/>). It sums that up once a frame.</item>
    /// <item>The stars live in the story flags (×100), so every save carries them; a menu save comes back with them.</item>
    /// <item>Death loads the last save (a campfire, a region's start or a menu save). Three deaths since that save make
    /// the searchers fewer and weaker (<see cref="Eased"/>).</item>
    /// </list>
    /// </summary>
    public class WildwoodManager : MonoBehaviour
    {
        public static WildwoodManager Current { get; private set; }
        /// <summary>The window for lying hidden to sleep (a thick bush, an empty hut).</summary>
        public const string HideSleepService = "c7_hide_sleep";

        [SerializeField] WildwoodTuning tuning = new WildwoodTuning();
        [Tooltip("7: the Wildwood. 9: Chapter IX's roads (the Westlands: west to Ashvale, then the flight home).")]
        [SerializeField] int chapter = 7;
        [Tooltip("Chapter IX: Vaelor, at the hero's side through the flight.")]
        [SerializeField] Npc.NpcDefinition companion;
        public int Chapter => chapter;
        bool Ninth => chapter == 9;
        public WildwoodTuning Tuning => tuning;
        public SearchLevel Search { get; private set; }
        public int Region => WildwoodStory.Region;
        public WildwoodRegion ActiveRegion { get; private set; }
        /// <summary>Something hides him this frame (a bush, tall grass, the dark): set by cover, cleared each frame.</summary>
        public bool InCover { get; set; }
        /// <summary>Varek Thorne's fight is on (region 4): the stars stand still and no searchers come.</summary>
        public bool BossFight { get; set; }
        /// <summary>0..1 rain (shortens sight, covers footsteps); set by the weather (step 3c).</summary>
        public float Rain { get; set; }
        /// <summary>Seen by anyone this frame / the last frame (the HUD pulses).</summary>
        public bool SeenNow { get; private set; }
        /// <summary>Three deaths since the last save: fewer, weaker searchers.</summary>
        public bool Eased
        {
            get
            {
                var s = GameSession.Current;
                return s != null && s.Statistics.Deaths - s.Flags.Number(WildwoodStory.DeathsAtSaveKey, s.Statistics.Deaths) >= tuning.easeAfterDeaths;
            }
        }

        /// <summary>XP for leaving a region without a single star (hiding pays).</summary>
        public const int UnseenRegionXp = 250;

        /// <summary>Where the hero was last seen, and when (Time.time; 0 = not yet). The searchers comb around it.</summary>
        public Vector3 LastKnown { get; private set; }
        public float LastKnownTime { get; private set; }
        /// <summary>His scent for the dogs; water breaks it.</summary>
        public HeroTrail Trail { get; } = new HeroTrail();
        public SearchDirector Director { get; private set; }

        WildwoodRegion[] regions;
        bool seenFlag, firstSightFlag, changing;
        int persisted = -1;

        void Awake()
        {
            Current = this;
            regions = GetComponentsInChildren<WildwoodRegion>(true);
            Director = GetComponent<SearchDirector>();
            pathIterationsBefore = UnityEngine.AI.NavMesh.pathfindingIterationsPerFrame;
            UnityEngine.AI.NavMesh.pathfindingIterationsPerFrame = PathIterations;
        }

        /// <summary>How much path-finding the forest does in a frame. Unity's own 100 steps a frame is one queue for
        /// everybody: on ground this wide, one beast asking the way to somewhere it can't reach (across Splitrock) searched
        /// the whole region first, hundreds of frames of it, and the hero's own click waited behind it: he stood still
        /// (the user, 2026-11-13: "I loaded my save and can't walk"; it was night, the wolves were out). Measured: 0.6 ms
        /// a frame with this.</summary>
        public const int PathIterations = 5000;
        int pathIterationsBefore = 100;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            UnityEngine.AI.NavMesh.pathfindingIterationsPerFrame = pathIterationsBefore;
            WildWay.Clear();
            Homecoming.NinthWay.Clear();
            if (StarTiers.On) { Survival.HeroSurvival.NoRestHere = false; Survival.HeroSurvival.FatigueRateScale = 1f; }
            Survival.HeroDesertNeeds.ThirstOnly = false;
            AI.EnemyAI.GlobalDamageMultiplier = 1f;
            Combat.Projectile.HugGround = false;
            if (StarTiers.On) { World.DayNightLighting.FullMoon = 0f; }
            Stealth.Moonlight = 0f;
            if (Hero.Current != null) Hero.Current.NoHealthRegen = false;
        }

        IEnumerator Start()
        {
            yield return null;   // the hero rig and UI finish their Start
            var s = GameSession.Current;
            Survival.HeroDesertNeeds.ThirstOnly = true;   // food and water count; no heat or cold in the forest
            var f = s != null ? s.Flags : null;
            Search = new SearchLevel(tuning, f != null ? f.Number(WildwoodStory.StarsKey) / 100f : 0f,
                f != null ? f.Number(WildwoodStory.PeakKey) / 100f : 0f, WildwoodStory.Has(WildwoodStory.AtFive));
            Search.ShookThemOff += () => WildwoodStory.Mark(WildwoodStory.ShookFive);
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            if (Ninth && s != null && s.ArrivalId == Homecoming.HomecomingStory.ArriveFlight)
            {
                // out of Ashvale at last: the flight begins at the Ashwood's edge, five stars and the army behind
                s.Flags.SetNumber(Homecoming.HomecomingStory.RegionKey, Homecoming.HomecomingStory.Woods);
                Search = new SearchLevel(tuning, WildwoodTuning.MaxStars, WildwoodTuning.MaxStars, true);
                Search.ShookThemOff += () => WildwoodStory.Mark(WildwoodStory.ShookFive);
            }
            Activate(Region);
            // a save from the old flat regions (before the hills of 2026-11-10): its place means nothing on the new
            // ground, so the region starts again from its start
            bool oldGround = loading && !Ninth && Region < WildwoodStory.Village && s.Flags.Number(WildwoodStory.LayoutKey) != WildwoodMap.Layout;
            if (loading && !oldGround) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else PlaceAtStart();
            if (!Ninth && s != null) s.Flags.SetNumber(WildwoodStory.LayoutKey, WildwoodMap.Layout);
            if (s == null) yield break;
            if (Ninth) { yield return StartNinth(s, loading); yield break; }
            if (WildwoodStory.Has(WildwoodStory.Done)) { UI.StoryScreen.ShowChapterSevenEnding(); yield break; }   // a save made at the chapter's end
            if (s.Quests.StateOf(WildwoodStory.QuestVillage) == Quests.QuestState.Unavailable) s.StartQuest(WildwoodStory.QuestVillage);
            if (Region >= WildwoodStory.Village) HamletStory.Reached();   // its people came out before the quest log was ready
            // Nyx's map and letter (the opening's last scene shows her handing them over)
            if (!loading) { Give(WildwoodStory.MapItem); Give(WildwoodStory.LetterItem); }
            s.Arrived("The Wildwood", WildwoodStory.RegionName(Region));
            if (!loading) { yield return null; SaveHere(Region * 10); }   // the region's story save (the chapter's first)
            if (Region == WildwoodStory.Road) Cinematics.WildwoodScenes.Opening();   // once a game: the council, the posters, the river, Nyx
        }

        /// <summary>Chapter IX's roads: the quests, the first story save, the opening (once), the flight's five stars.</summary>
        IEnumerator StartNinth(GameSession s, bool loading)
        {
            Survival.HeroDesertNeeds.ThirstOnly = true;
            bool flight = Homecoming.HomecomingStory.InFlight;
            string q = flight ? Homecoming.HomecomingStory.QuestEscape : Homecoming.HomecomingStory.QuestHome;
            if (s.Quests.StateOf(q) == Quests.QuestState.Unavailable) s.StartQuest(q);
            PinFlight();
            Companion();
            s.Arrived(flight ? "The Flight" : "West of the Greyspine", WildwoodStory.RegionName(Region));
            if (!loading) { yield return null; SaveHere(Region * 10); }
            if (!Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.SawOpening) && Region == Homecoming.HomecomingStory.Meadows)
                Cinematics.HomecomingScenes.Opening();
        }

        /// <summary>Chapter IX's flight: Vaelor beside the hero (brought out, or brought along into the next region).</summary>
        void Companion()
        {
            if (!Ninth || !Homecoming.HomecomingStory.InFlight || Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.ReachedHome)) return;
            Homecoming.VaelorCompanion.Join(companion, ActiveRegion != null ? ActiveRegion.transform : transform);
        }

        /// <summary>The flight (regions 3–5): five stars and no let-up until the river by night breaks the dogs' trail.</summary>
        void PinFlight()
        {
            if (Search == null) return;
            bool pinned = Ninth && Homecoming.HomecomingStory.InFlight && !Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.LostThem);
            if (pinned && Search.Floor < WildwoodTuning.MaxStars) Search.Pin(WildwoodTuning.MaxStars);
            else if (!pinned && Search.Floor > 0f) Search.Pin(0f);
            // the flight is fought, not hidden from: their blows are eased while the five stars hold (balance, 2026-10-30:
            // a squad at full strength took a level-90 hero in under 30 s, and three regions of it lie ahead)
            AI.EnemyAI.GlobalDamageMultiplier = pinned ? FlightDamage : 1f;
        }

        /// <summary>The army's and hunters' blows in the flight (five stars pinned).</summary>
        public const float FlightDamage = 0.6f;
        /// <summary>The flight's hunt (the user, 2026-11-26: "many more who chase us and see where we are"; then "always
        /// about 150 round me, no end to them: fight and they keep coming, so all that's left is to run"): searchers out at
        /// once, each fallen one replaced from out of sight; how often (s) and how near (m) word of where he is reaches
        /// them. They give no XP and no loot (<see cref="AI.EnemyAI.NoReward"/>).</summary>
        public const int FlightSearchers = 150;
        /// <summary>Parties sent a second while the crowd is short (it fills in about a minute, and refills as fast).</summary>
        public const int FlightPartiesPerTick = 6;
        public const float FlightWordEvery = 5f, FlightWordError = 4f;
        /// <summary>Chapter IX's flight with its five stars still pinned (until the river by night).</summary>
        public bool FlightHunt => Ninth && Homecoming.HomecomingStory.InFlight && !Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.LostThem);

        /// <summary>One of a story item into the bag, unless he has it already.</summary>
        static void Give(string id)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem(id);
            if (def == null) return;
            foreach (var it in inv.AllItems()) if (it.Definition == def) return;
            inv.Add(new Items.ItemInstance(def, 1));
        }

        void Activate(int region)
        {
            ActiveRegion = null;
            foreach (var r in regions)
            {
                bool on = r.index == region;
                if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
                if (on) ActiveRegion = r;
            }
            Trail.Break();
            LastKnownTime = 0f;
            strandedCheckAt = Time.time + 1.5f;   // (once he has been put where the save or the way in has him)
            if (Director != null) Director.RegionBegan(ActiveRegion);
            Combat.Projectile.HugGround = ActiveRegion != null && ActiveRegion.terrain != null;   // on the hills arrows and spells follow the ground
            Tiring(region);
            WaterEdge.Ensure(transform);       // drinking at any water he comes to
            ForageSpot.WatchWhatHeEats();      // (the pale caps)
        }

        /// <summary>On the run he tires (the user, 2026-11-13: "for some reason fatigue doesn't go down"): the forest
        /// counted as a town, where tiredness only ever mends, so his energy stood at full and the hiding places' sleep
        /// was for nothing. In Chapter VII's four regions he tires as in the Pit (rested to collapsing in about one of
        /// the game's days: <see cref="TiringScale"/>), and only sleep gives it back: a hiding place, a hidden camp, a
        /// hut. Not in Nyx's hamlet, and not on Chapter IX's roads (as they were).</summary>
        void Tiring(int region)
        {
            bool on = WildwoodTires(StarTiers.On, region);
            Survival.HeroSurvival.NoRestHere = on;
            var s = GameSession.Current;
            var surv = Hero.Current != null ? Hero.Current.GetComponent<Survival.HeroSurvival>() : null;
            Survival.HeroSurvival.FatigueRateScale = on && surv != null && s != null && s.Clock != null ? TiringScale(surv.SecondsToCollapse, s.Clock.DayLengthSeconds) : 1f;
        }

        /// <summary>He tires here (plain rule, for the tests): Chapter VII, in the wood itself.</summary>
        public static bool WildwoodTires(bool chapterSeven, int region) => chapterSeven && region >= WildwoodStory.Road && region < WildwoodStory.Village;
        /// <summary>How fast against the usual: from rested to collapsing in about one day of the game's clock.</summary>
        public static float TiringScale(float secondsToCollapse, float dayLengthSeconds) => Mathf.Clamp(secondsToCollapse / Mathf.Max(60f, dayLengthSeconds), 0.1f, 1f);

        void PlaceAtStart()
        {
            if (ActiveRegion == null || ActiveRegion.start == null) return;
            GameSession.PlaceHero(ActiveRegion.start.position, ActiveRegion.startYaw);
        }

        // ------------------------------------------------------------------ the search level

        /// <summary>A hunter (or anyone who'd call them) sees the hero this frame; <paramref name="firstSight"/>: just now.</summary>
        public void ReportSeen(bool firstSight)
        {
            seenFlag = true;
            if (firstSight) firstSightFlag = true;
        }

        /// <summary>A body (knocked out or dead) was found by someone.</summary>
        public void ReportBodyFound() { if (Search != null) Search.BodyFound(); Persist(); }
        /// <summary>The hero killed someone peaceful (a merchant, a carter, a hut's folk).</summary>
        public void ReportPeacefulKilled() { if (Search != null) Search.PeacefulKilled(); Persist(); WildwoodStory.Mark(HamletStory.KilledInnocent); }

        void LateUpdate()
        {
            if (Search == null) return;
            var hero = Hero.Current;
            var s = GameSession.Current;
            float dt = Time.deltaTime;
            SeenNow = seenFlag;
            if (hero != null && hero.IsAlive && !changing && !BossFight)
            {
                // no scent is laid where he lies hidden (it was: one mark, every frame, on the hiding place itself, and a
                // hound walked up to it and stood on him: the user, 2026-11-15, "some of them look stuck by my hiding place")
                if (WildwoodWater.HeroIn || HidingPlace.Inside != null || RoadCart.Riding != null || EelDoor.HeroInside || DellRefuge.HeroIn) Trail.Break();
                else Trail.Walk(hero.transform.position, Time.time);
                if (Time.frameCount % 60 == 0) Trail.Fade(Time.time);
                if (seenFlag) { Search.Seen(FenFire.Burning ? dt * 0.5f : dt, firstSightFlag);   // (the fen fire: everyone has worse to think about)
                    LastKnown = hero.transform.position; LastKnownTime = Time.time; }
                else
                {
                    var agent = hero.Movement != null ? hero.Movement.Agent : null;
                    bool still = agent == null || agent.velocity.sqrMagnitude < 0.09f;
                    // cover: a bush or tall grass, or the dark with no light in his hand
                    var light = hero.GetComponent<HeroLight>();
                    bool dark = Stealth.Daylight(s != null ? s.Clock.Hour : 12f) < 0.6f && (light == null || light.LitRange < 0.1f);
                    bool cover = InCover || WildwoodCover.HeroHidden || dark;
                    Search.Unseen(dt, cover ? LyingLow.InCover : still ? LyingLow.Still : LyingLow.Moving);
                }
            }
            seenFlag = false; firstSightFlag = false; InCover = false;
            Moon(s);
            Hints(hero);
            GearWord(hero);
            WildWay.Tick(this);   // the arrow to a task he has chosen to follow (J)
            if (Ninth) Homecoming.NinthWay.Tick(this);   // Chapter IX: the arrow to the way on
            // hunted, he doesn't mend (the user, 2026-11-10: "with stars on me, my health doesn't come back"): Chapter VII only
            if (hero != null) hero.NoHealthRegen = HealthHeldBack(Search.Stars, StarTiers.On);
            WordGetsRound(hero);
            DellRefuge.Tick(this, hero);
            // a star more: its own sound (two drum strokes; the user, 2026-11-16: "when the stars grow there seems to be
            // a little tin-tin-tin sound; if that is for the stars, give them a sound of their own": that was Varek's
            // bells, the stars had none below two)
            int starsNow = StarTiers.On && Search != null ? Search.Stars : 0;
            if (starsHeard >= 0 && starsNow > starsHeard && !changing && !Cinematics.Cutscene.Active) Audio.AudioDirector.Play(Audio.SfxKind.StarUp, 0.8f, 1f);
            starsHeard = starsNow;
            Zone(hero);
            if (strandedCheckAt > 0f && Time.time >= strandedCheckAt) { strandedCheckAt = 0f; Unstrand(hero); }
            if (Ninth && Time.frameCount % 20 == 0) RiverByNight(s);
            if (Time.frameCount % 15 == 0) Persist();
        }

        bool moonWas, moonKnown;
        float moonLight, realMoon;   // what lights the night (a scene's moon too), and the moon the hunters see by
        /// <summary>Chapter VII's nights are black, but for the full moon's (one night in <see cref="StarTiers.MoonCycle"/>):
        /// then the wood is silver, and anyone looking sees far. He's told as it rises.</summary>
        void Moon(GameSession s)
        {
            if (!StarTiers.On || s == null || s.Clock == null) return;
            float hour = s.Clock.Hour;
            bool night = hour >= 19f || hour < 6f;
            bool full = night && StarTiers.FullMoonNight(s.Clock.Day, hour);
            // a scene by night is lit as by a full moon whatever the night: black nights left "Across the River" a black
            // screen with two torches in it (seen 2026-11-13). The hunters' sight keeps to the real moon
            // (only a scene with an hour of its own, the opening's night: a scene played at the real hour is as dark as
            // the night round it, and its people carry torches: the user, 2026-11-14, "it's much lighter in the scene
            // though there's no fire or light: the scene must be the same hour, with real light sources")
            bool scene = Cinematics.Cutscene.Active && World.DayNightLighting.OverrideHour >= 0f;
            if (scene) moonLight = Mathf.MoveTowards(moonLight, 1f, Time.unscaledDeltaTime * 4f);
            // (the moon comes up through the evening and stays until daylight has taken over: no switch at 06:00)
            float moon = StarTiers.MoonStrength(s.Clock.Day, hour);
            if (!scene) moonLight = Mathf.MoveTowards(moonLight, moon, Time.deltaTime * (moonLight > realMoon + 0.01f && moonLight > moon ? 1.5f : 0.2f));
            realMoon = Mathf.MoveTowards(realMoon, moon, Time.deltaTime * 0.2f);
            World.DayNightLighting.FullMoon = moonLight;
            Stealth.Moonlight = realMoon;
            // a game loaded into a full-moon night says so too, a moment after he's in (the user, 2026-11-13, in a bright
            // night with shadows: "why is it so light at night?": nothing had told him the moon was full)
            if (!moonKnown) { if (Time.timeSinceLevelLoad < 4f || scene) return; moonKnown = true; moonWas = false; }
            if (moonKnown && full && !moonWas && !Cinematics.Cutscene.Active)
                UIMessageEvent.Show("A full moon tonight. The wood is silver, and you can see your way: so can everyone looking for you.", new Color(0.75f, 0.82f, 1f));
            if (moonKnown && !full && night && moonWas == false && hour >= 20.5f && hour < 20.6f && !saidBlack)
            { saidBlack = true; UIMessageEvent.Show("No moon tonight. Under the trees you can't see your own hand: a light shows the way, and shows you.", new Color(0.7f, 0.74f, 0.85f)); }
            if (hour > 7f && hour < 19f) saidBlack = false;
            moonWas = full; moonKnown = true;
        }
        bool saidBlack;

        float nextHint;
        int gearWas = -1; float nextGear;
        /// <summary>He's told when the warden's gear starts to work and when it stops (<see cref="WildTasks.GearWord"/>).</summary>
        void GearWord(Hero hero)
        {
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing || Time.time < nextGear) return;
            nextGear = Time.time + 0.5f;
            int now = WildTasks.PiecesWornNow;
            if (gearWas < 0)
            {
                if (Time.timeSinceLevelLoad < 6f) return;
                gearWas = now;
                if (now > 0 && now < 4) UIMessageEvent.Show(WildTasks.GearPartWord, new Color(0.9f, 0.8f, 0.6f));
                return;
            }
            string word = WildTasks.GearWord(gearWas, now);
            gearWas = now;
            if (word != null) UIMessageEvent.Show(word, new Color(0.9f, 0.8f, 0.6f));
        }

        /// <summary>How he keeps himself fed and watered out here, said once each when it first matters (the user,
        /// 2026-11-12: "make it clear how to get water and food").</summary>
        void Hints(Hero hero)
        {
            if (!StarTiers.On || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing || Time.time < nextHint) return;
            nextHint = Time.time + 3f;
            if (!WildwoodStory.Has(WaterHint) && hero.TryGetComponent(out Survival.HeroDesertNeeds dn) && dn.Water < 0.6f)
            {
                WildwoodStory.Mark(WaterHint);
                UIMessageEvent.Show("Thirsty. Any stream or river will do: go to the water's edge and click the drop that shows there. It fills your waterskin too. (The fen's standing water wants boiling at a hidden camp first.)", new Color(0.6f, 0.85f, 1f));
            }
            else if (!WildwoodStory.Has(FoodHint) && hero.TryGetComponent(out Survival.HeroSurvival sv) && sv.Needs != null && sv.Needs.Satiety < 0.6f)
            {
                WildwoodStory.Mark(FoodHint);
                UIMessageEvent.Show("Hungry. The wood feeds those who look: berry bushes and brown mushrooms (a small picture shows over them when you're near; leave the pale caps), deer and boar for meat to cook at a hidden camp's fire, and whatever the hunters carry.", new Color(0.8f, 0.9f, 0.7f));
            }
        }
        public const string WaterHint = "ch7_hint_water", FoodHint = "ch7_hint_food";

        /// <summary>His health stays where it is (plain rule, for the tests): Chapter VII, with any star.</summary>
        public static bool HealthHeldBack(int stars, bool chapterSeven) => chapterSeven && stars > 0;

        float nextWord;
        /// <summary>From three stars (<see cref="StarTiers"/>) the searchers hear where he is, however well he hid: closer
        /// and more often with every star. Not while he rides hidden in a cart, lies in a hiding place's hour, or the fen burns.</summary>
        /// <summary>Where the hunt believes he is (<see cref="StarTiers.ZoneRadius"/>): a circle he is somewhere inside,
        /// never at its middle; none at no stars. It moves after him every so often by the stars, and stays where it is
        /// while he lies hidden. <see cref="ZoneStamp"/> changes whenever it moves or goes.</summary>
        public bool ZoneOn { get; private set; }
        public Vector3 ZoneCentre { get; private set; }
        public float ZoneRadius { get; private set; }
        public int ZoneStamp { get; private set; }
        int zoneStars; float nextZone;

        int starsHeard = -1;
        float strandedCheckAt;

        /// <summary>Is he out past the edge of the part of the wood he may walk (plain rule, for the tests)? The square
        /// ends at <see cref="WildwoodMap.Half"/>; the hedge and the rim stand beyond it.</summary>
        public static bool PastTheEdge(Vector2 local) => Mathf.Abs(local.x) > WildwoodMap.Half || Mathf.Abs(local.y) > WildwoodMap.Half;

        static bool Joined(Vector3 from, Vector3 to)
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(from, out var a, 2f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var b, 2f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            var path = new UnityEngine.AI.NavMeshPath();
            return UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
        }

        /// <summary>He stands behind the hedge at the square's edge, on a strip of walkable ground with no way back in
        /// (the user, 2026-11-15: "I could walk about inside the bush but couldn't get out": coming out of a hedge
        /// bush had set him down behind the hedge, and his save kept him there). Checked when a region wakes and when
        /// he comes out of a hiding place: past the edge with no way to the ground just inside it, he is set down on
        /// that ground.</summary>
        public void Unstrand(Hero hero)
        {
            if (hero == null || !hero.IsAlive || ActiveRegion == null || hero.Movement == null || hero.Movement.Agent == null || !hero.Movement.Agent.enabled) return;
            if (HidingPlace.Inside != null || RoadCart.Riding != null || EelDoor.HeroInside || Cinematics.Cutscene.Active) return;
            Vector2 local = WildwoodGround.Local(ActiveRegion, hero.transform.position);
            if (!PastTheEdge(local)) return;
            // the ground inside the square, nearest him: a few steps in, then further if that is cut off too
            for (float inBy = 6f; inBy <= 60f; inBy += 4f)
            {
                float lim = WildwoodMap.Half - inBy;
                Vector3 p = WildwoodGround.At(ActiveRegion, Mathf.Clamp(local.x, -lim, lim), Mathf.Clamp(local.y, -lim, lim));
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (inBy <= 6f && Joined(hero.transform.position, hit.position)) return;   // he can walk in by himself
                Vector3 further = WildwoodGround.At(ActiveRegion, Mathf.Clamp(local.x, -lim + 12f, lim - 12f), Mathf.Clamp(local.y, -lim + 12f, lim - 12f));
                if (!Joined(hit.position, further)) continue;   // (not onto another scrap)
                hero.Movement.Warp(hit.position);
                UIMessageEvent.Show("You push back through the hedge onto open ground.", new Color(0.8f, 0.9f, 1f));
                return;
            }
        }

        void Zone(Hero hero)
        {
            int stars = StarTiers.On && Search != null && hero != null && hero.IsAlive && !BossFight && !changing ? Search.Stars : 0;
            if (stars <= 0) { if (ZoneOn) { ZoneOn = false; ZoneStamp++; } zoneStars = 0; return; }
            bool hidden = HidingPlace.Inside != null || RoadCart.Riding != null || EelDoor.HeroInside || DellRefuge.HeroIn;
            if (ZoneOn && stars == zoneStars && (hidden || Time.time < nextZone)) return;
            float r = StarTiers.ZoneRadius(stars);
            if (!ZoneOn || !hidden)
            {
                Vector2 off = Random.insideUnitCircle * r * 0.7f;
                ZoneCentre = WildwoodGround.Snap(hero.transform.position + new Vector3(off.x, 0f, off.y));
            }
            ZoneRadius = r; ZoneOn = true; zoneStars = stars; ZoneStamp++;
            nextZone = Time.time + StarTiers.ZoneEvery(stars);
        }

        void WordGetsRound(Hero hero)
        {
            bool flight = FlightHunt;
            if ((!StarTiers.On && !flight) || hero == null || !hero.IsAlive || changing || BossFight || FenFire.Burning || RoadCart.Riding != null || HidingPlace.Inside != null || EelDoor.HeroInside || DellRefuge.HeroIn) return;
            float every = flight ? FlightWordEvery : StarTiers.WordEvery(Search.Stars);
            if (every <= 0f) { nextWord = Time.time + 6f; return; }
            if (Time.time < nextWord) return;
            nextWord = Time.time + every;
            Vector2 off = Random.insideUnitCircle * (flight ? FlightWordError : StarTiers.WordError(Search.Stars));
            LastKnown = WildwoodGround.Snap(hero.transform.position + new Vector3(off.x, 0f, off.y));
            LastKnownTime = Time.time;
        }

        /// <summary>Chapter IX: wading the long river by night throws the dogs off; from then on the stars can fall.</summary>
        void RiverByNight(GameSession s)
        {
            if (Region != Homecoming.HomecomingStory.River || Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.LostThem)) return;
            if (s == null || !s.Clock.IsNight || !WildwoodWater.HeroIn) return;
            Homecoming.HomecomingStory.Mark(Homecoming.HomecomingStory.LostThem);
            Trail.Break();
            PinFlight();
            UIMessageEvent.Show("Through the black water, waist-deep, in the dark. Behind you the dogs run up and down the bank, baying at nothing. They've lost you.", new Color(0.75f, 0.85f, 1f));
        }

        /// <summary>The stars into the story flags (only when they changed), so any save carries them.</summary>
        public void Persist()
        {
            var s = GameSession.Current;
            if (s == null || Search == null) return;
            int v = Mathf.RoundToInt(Search.Value * 100f);
            if (v == persisted) return;
            persisted = v;
            s.Flags.SetNumber(WildwoodStory.StarsKey, v);
            s.Flags.SetNumber(WildwoodStory.PeakKey, Mathf.RoundToInt(Search.RegionPeak * 100f));
            if (Search.WasAtFive) s.Flags.Set(WildwoodStory.AtFive, true);
            else if (s.Flags.Has(WildwoodStory.AtFive)) s.Flags.Set(WildwoodStory.AtFive, false);
        }

        /// <summary>Slept somewhere hidden: the hours took the stars down.</summary>
        public void Slept(float hours) { if (Search != null) Search.Slept(hours); Persist(); }

        // ------------------------------------------------------------------ saving

        /// <summary>A save where he stands (a region's start, a campfire), remembering where and the death count then.</summary>
        bool SaveHere(int spot)
        {
            var s = GameSession.Current;
            if (s == null) return false;
            Persist();
            s.Flags.SetNumber(WildwoodStory.SavedAtKey, spot);
            s.Flags.SetNumber(WildwoodStory.DeathsAtSaveKey, s.Statistics.Deaths);
            return s.SaveCheckpoint();
        }

        /// <summary>A save under a roof that takes him in (the eel-catcher's house: <see cref="EelDoor"/>).</summary>
        public bool SaveAt(int spot) => SaveHere(spot);

        /// <summary>Sat down at a campfire: it saves at 0–1 stars (and says why not, above that).</summary>
        public void SitAt(WildwoodCampfire fire)
        {
            if (fire == null || Search == null) return;
            if (!Search.CampfireSaves)
            {
                UIMessageEvent.Show("Too many are out looking for you to make camp. Lie low first.", new Color(0.95f, 0.75f, 0.55f));
                return;
            }
            if (SaveHere(fire.spot)) UIMessageEvent.Show("You sit by the cold ring of stones a while. Game saved.", new Color(0.85f, 0.9f, 0.75f));
        }

        // ------------------------------------------------------------------ regions

        /// <summary>The hero walked out of <paramref name="from"/>: on to the next region (once; never back).</summary>
        public void LeaveRegion(WildwoodRegion from)
        {
            if (changing || from == null || from.index != Region) return;
            if (Ninth)
            {
                if (Region == Homecoming.HomecomingStory.Farmsteads) { LeaveFor(GameSession.AshvaleRuinsScene, Homecoming.HomecomingStory.ArriveFromRoad); return; }
                if (Region == Homecoming.HomecomingStory.LakeShore) { LeaveFor(GameSession.HomesteadScene, Homecoming.HomecomingStory.ArriveHome); return; }
                StartCoroutine(NextRegion(Region + 1));
                return;
            }
            if (Region >= WildwoodStory.Village) return;
            StartCoroutine(NextRegion(Region + 1));
        }

        /// <summary>Chapter IX: off the roads into another scene (Ashvale; home), saved where he stands first.</summary>
        void LeaveFor(string scene, string arrival)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene)) { UIMessageEvent.Show("The way on isn't built yet.", new Color(0.9f, 0.8f, 0.6f)); return; }
            changing = true;
            Persist();
            var s = GameSession.Current;
            if (s != null) s.Travel(scene, arrival);
        }

        IEnumerator NextRegion(int next)
        {
            changing = true;
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (hero != null) { hero.Movement.Stop(); hero.Movement.AcceptInput = false; }
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.2f);
            if (Search.RegionPeak <= 0.001f)
            {
                WildwoodStory.Mark(WildwoodStory.NobodySaw);
                var prog = hero != null ? hero.GetComponent<HeroProgression>() : null;
                if (prog != null) prog.GiveXp(UnseenRegionXp, hero.transform.position);
                UIMessageEvent.Show("Not one of them saw you the whole way through.", new Color(0.8f, 0.9f, 1f));
            }
            if (StarTiers.On) Search.NewRegion(StarTiers.RegionKeep); else Search.NewRegion();   // (Chapter IX keeps its half)
            if (s != null) s.Flags.SetNumber(WildwoodStory.RegionKey, next);
            persisted = -1;
            Activate(next);
            PlaceAtStart();
            yield return null;
            if (hero != null) hero.Movement.AcceptInput = true;
            EventBus.Publish(new FadeRequestEvent { dark = false });
            changing = false;
            if (s != null) s.Arrived(Ninth ? (Homecoming.HomecomingStory.InFlight ? "The Flight" : "West of the Greyspine") : "The Wildwood", WildwoodStory.RegionName(next));
            PinFlight();
            Companion();
            SaveHere(next * 10);
            if (!Ninth && next >= WildwoodStory.Pines && next <= WildwoodStory.OldForest) Cinematics.RegionScene.Play(next);   // and Varek behind him
        }
    }
}
