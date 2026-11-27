using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Chapter IX's end at the hero's own homestead (build plan step 10): somebody has made it the revolutionaries'
    /// base. Dresses the place (maps on the table and the wall, crates, sacks by the fence, someone's things on his
    /// bed), brings out Ezra, Nyx and Vaelor, plays the arrival and the table, opens the four-way talk
    /// (<see cref="TableTalk"/>), runs the nine lessons (Vaelor's <see cref="VaelorLessons"/>, Ezra's
    /// <see cref="EzraLessons"/>, Nyx's <see cref="NyxLessons"/>), keeps the three of them on their own days about the
    /// place once the talk is done (<see cref="HomeDay"/>), and the last scene. Added by
    /// <see cref="Homestead.HomesteadManager"/> in place of Chapter 0's tutorial when the save is in Chapter IX.
    /// No dying here: the lessons hold the hero up.
    /// </summary>
    public class HomeBase : MonoBehaviour
    {
        public static HomeBase Current { get; private set; }

        // where they sit and stand (the house's door is on its south side; the table in the middle)
        public static readonly Vector3 EzraSeat = new Vector3(-1.15f, 0f, 0.4f), VaelorSeat = new Vector3(1.15f, 0f, 0.4f), NyxCorner = new Vector3(-3.7f, 0f, -2.7f);
        public static readonly Vector3 HeroAtTable = new Vector3(0f, 0f, -0.75f), YardSpot = new Vector3(4f, 0f, -7f);

        NpcDefinition ezraDef, nyxDef, vaelorDef;
        EnemyDefinition duelDef, illusionDef, ezraDuelDef, ezraKnivesDef;
        EnemyAI prefab;
        public NpcBrain Ezra { get; private set; }
        public NpcBrain Nyx { get; private set; }
        public NpcBrain Vaelor { get; private set; }
        public EnemyAI EnemyPrefab => prefab;
        public EnemyDefinition DuelDef => duelDef;
        public EnemyDefinition IllusionDef => illusionDef;
        public EnemyDefinition EzraDuelDef => ezraDuelDef;
        public EnemyDefinition EzraKnivesDef => ezraKnivesDef;

        public void Configure(NpcDefinition ezra, NpcDefinition nyx, NpcDefinition vaelor, EnemyAI enemyPrefab, EnemyDefinition duel, EnemyDefinition illusion,
                              EnemyDefinition ezraDuel = null, EnemyDefinition ezraKnives = null)
        {
            ezraDef = ezra; nyxDef = nyx; vaelorDef = vaelor; prefab = enemyPrefab; duelDef = duel; illusionDef = illusion;
            ezraDuelDef = ezraDuel; ezraKnivesDef = ezraKnives;
        }

        void Awake()
        {
            Current = this;
            gameObject.AddComponent<VaelorLessons>(); gameObject.AddComponent<EzraLessons>(); gameObject.AddComponent<NyxLessons>();
            NpcBrain.AdjustSchedule = HomeDay.Adjust;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            if (NpcBrain.AdjustSchedule == (System.Func<NpcDefinition, float, ScheduleEntry, ScheduleEntry>)HomeDay.Adjust) NpcBrain.AdjustSchedule = null;
        }

        IEnumerator Start()
        {
            yield return null;
            var s = GameSession.Current;
            string id = s != null && !string.IsNullOrEmpty(s.ArrivalId) ? s.ArrivalId : HomecomingStory.ArriveHome;
            if (s != null && id == GameSession.ArriveLoad) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else GameSession.PlaceHero(Homestead.HomesteadMap.RoadOut + new Vector3(-2f, 0f, 3f), -35f);
            Survival.HeroDesertNeeds.ThirstOnly = true;
            Dress();
            HomeDay.Places(transform);
            People();
            if (s == null) yield break;
            bool first = !HomecomingStory.Has(HomecomingStory.ReachedHome);
            HomecomingStory.Mark(HomecomingStory.ReachedHome);
            s.Arrived("The Homestead", first ? "Home... more or less" : "The base");
            if (id != GameSession.ArriveLoad && !Cinematics.CutsceneGallery.Testing) { yield return null; if (s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f)); }
            if (Cinematics.CutsceneGallery.Testing) yield break;
            // a save made at the chapter's end: its card again, whose Continue goes on to Chapter X
            if (HomecomingStory.Has(HomecomingStory.Done) && !HomecomingStory.Has(Canopy.CanopyStory.Started)) { UI.StoryScreen.ShowChapterNineEnding(); yield break; }
            if (!HomecomingStory.Has(HomecomingStory.Talked))
            {
                if (first) Cinematics.HomeArrivalScene.Play();   // then the table, then the talk
                else UIMessageEvent.Show("They're waiting at the table. Talk to Vaelor.", new Color(0.95f, 0.85f, 0.6f));
            }
            else if (HomecomingStory.Has(HomecomingStory.TrainedCourse) && HomecomingStory.Has(HomecomingStory.TrainedDuel) && HomecomingStory.Has(HomecomingStory.TrainedFocus) && !HomecomingStory.Has(HomecomingStory.Teleported))
                UIMessageEvent.Show("Vaelor's waiting in the yard. Tell him you're ready.", new Color(0.95f, 0.85f, 0.6f));
        }

        // ---------------------------------------------------------------- the place

        static GameObject Prop(string name, Vector3 at, float yaw, float scale = 1f)
        {
            var src = Resources.Load<GameObject>("HomeBase/" + name);
            if (src == null) { Debug.LogWarning("[HomeBase] missing prop " + name); return null; }
            var g = Instantiate(src, at, Quaternion.Euler(0f, yaw, 0f));
            g.transform.localScale = Vector3.one * scale;
            g.name = name;
            return g;
        }

        void Dress()
        {
            var root = new GameObject("The Base").transform;
            root.SetParent(transform, false);
            void Put(GameObject g) { if (g != null) g.transform.SetParent(root, true); }
            var t = Homestead.HomesteadMap.Table;
            Put(Prop("HB_MapSpread", t + new Vector3(0f, 0.765f, 0f), 0f, 0.92f));
            Put(Prop("HB_MapBoard", new Vector3(1.6f, 0.9f, Homestead.HomesteadMap.HouseD / 2f - 0.42f), 180f));
            Put(Prop("HB_Crates", new Vector3(3.2f, 0f, -2.4f), 90f));
            Put(Prop("HB_Crates", new Vector3(8.5f, 0f, -3.5f), 15f));
            Put(Prop("HB_Sacks", new Vector3(-9.6f, 0f, -9.2f), 20f));
            Put(Prop("HB_Sacks", new Vector3(9.3f, 0f, -9.3f), 200f));
            Put(Prop("HB_Bedroll", Homestead.HomesteadMap.Bed + new Vector3(0f, 0.67f, -0.2f), 90f));
            // no horse now: she went with him at Chapter 0's end; the meadow stands empty (the user, 2026-11-26)
            foreach (var thing in FindObjectsByType<Homestead.HomesteadThing>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (thing.id == "horse") thing.gameObject.SetActive(false);
                else if (thing.id == "well")
                {
                    // the well draws water: drink, or fill a waterskin (the fountain's window, "The Well")
                    var go = thing.gameObject;
                    Destroy(thing);
                    var sp = go.AddComponent<ServicePoint>(); sp.serviceId = ServicePoint.Fountain; sp.label = ServicePoint.WellLabel; sp.range = 2.8f;
                }
            }
            Larder();
            // a light over the table (the plans are read by candle)
            var l = new GameObject("Table Candle").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.position = t + new Vector3(-0.4f, 1.2f, 0.3f);
            l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.4f); l.range = 6f; l.intensity = 1.6f; l.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- the larder in the stable

        /// <summary>The stable's larder (the user, 2026-11-26: "the little house by the paddock: I should be able to go in,
        /// there'd be food there"; his choice: a day's food, refilled every morning while he's home): bread, smoked meat,
        /// apples and water for four. What's taken is remembered (a hut stash); a new day clears that.</summary>
        public const string LarderId = "c9_larder", LarderDayKey = "ch9_larder_day";
        static readonly string[] LarderFood = { "item_bread", "item_cooked_meat", "item_red_apple", "item_waterskin" };
        static readonly int[] LarderCounts = { 4, 4, 6, 2 };
        /// <summary>The larder's spot in the stable model's own frame (against its east wall, clear of the stall and hay).</summary>
        static readonly Vector3 LarderAt = new Vector3(-3.95f, 0f, -1.6f);
        GameObject larder;
        int larderDay = -1;

        void Larder()
        {
            var model = GameObject.Find("Stable (model)");
            var s = GameSession.Current;
            if (model == null || s == null || !Services.TryGet(out Items.GameDatabase db)) return;
            int day = s.Clock.Day;
            if (s.Flags.Number(LarderDayKey) != day)
            {
                s.Flags.SetNumber(LarderDayKey, day);
                s.Flags.SetNumber(Wildwood.HutStash.KeyPrefix + LarderId, 0);   // a new day: the larder full again
            }
            larderDay = day;
            if (larder != null) Destroy(larder);
            larder = Prop("HB_Larder", model.transform.TransformPoint(LarderAt), model.transform.eulerAngles.y + 90f);
            if (larder == null) return;
            larder.transform.SetParent(transform, true);
            larder.layer = LayerMask.NameToLayer("Interactable");
            var col = larder.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.98f, 0f); col.size = new Vector3(1.9f, 1.95f, 0.6f);
            larder.AddComponent<Interaction.Corpse>();
            var stash = larder.AddComponent<Wildwood.HutStash>();
            stash.id = LarderId;
            stash.items = System.Array.ConvertAll(LarderFood, id => db.FindItem(id));
            stash.counts = LarderCounts; stash.gold = 0;
            var ob = larder.AddComponent<NavMeshObstacle>(); ob.center = col.center; ob.size = col.size; ob.carving = true;
        }

        float nextLarderLook;

        void Update()
        {
            // the morning's food: a new day refills the larder while he's home
            if (Time.time < nextLarderLook) return;
            nextLarderLook = Time.time + 5f;
            var s = GameSession.Current;
            if (s == null || larderDay < 0 || s.Clock.Day == larderDay || s.Clock.Hour < 6f) return;
            Larder();
        }

        void People()
        {
            Ezra = Seat(ezraDef, EzraSeat, VaelorSeat);
            Vaelor = Seat(vaelorDef, VaelorSeat, EzraSeat);
            Nyx = Seat(nyxDef, NyxCorner, Homestead.HomesteadMap.Table);
            // (before the talk they sit at the table; after it, each keeps a day of his own: HomeDay)
        }

        NpcBrain Seat(NpcDefinition def, Vector3 at, Vector3 look)
        {
            if (def == null) return null;
            var n = NpcSpawner.Spawn(def, transform, at, false);
            if (n == null) return null;
            Vector3 d = look - at; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) n.transform.rotation = Quaternion.LookRotation(d);
            return n;
        }

        // ---------------------------------------------------------------- the talk

        /// <summary>The arrival and the table are over (or Vaelor is asked to sit again): the talk round the table.</summary>
        public void OpenTalk()
        {
            if (UI.TableTalkWindow.IsOpen || HomecomingStory.Has(HomecomingStory.Talked)) return;
            var hero = Hero.Current;
            if (hero != null) GameSession.PlaceHero(HeroAtTable, 0f);
            var talked = new List<string>();
            foreach (var t in TableTalk.Topics) if (HomecomingStory.Has(TableTalk.Flag(t.label))) talked.Add(t.label);
            UI.TableTalkWindow.Show(TableTalk.Topics, talked, TableTalk.Colours, label => HomecomingStory.Mark(TableTalk.Flag(label)), AgreedToJoin);
        }

        void AgreedToJoin()
        {
            var s = GameSession.Current;
            if (s == null) return;
            HomecomingStory.Mark(HomecomingStory.Talked);
            if (s.Quests.StateOf(HomecomingStory.QuestTraining) == Quests.QuestState.Unavailable) s.StartQuest(HomecomingStory.QuestTraining);
            UIMessageEvent.Show("Three of them, three lessons each. Find Vaelor, Ezra and Nyx about the place and ask.", new Color(0.95f, 0.85f, 0.6f));
            if (!Cinematics.CutsceneGallery.Testing && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }

        // ---------------------------------------------------------------- the lessons and the end

        /// <summary>A lesson is passed: its flag, a save at the camp.</summary>
        public void Passed(string flag)
        {
            HomecomingStory.Mark(flag);
            var s = GameSession.Current;
            bool vaelors = HomecomingStory.Has(HomecomingStory.TrainedCourse) && HomecomingStory.Has(HomecomingStory.TrainedDuel) && HomecomingStory.Has(HomecomingStory.TrainedFocus);
            if (vaelors) HomecomingStory.Mark(HomecomingStory.TrainedAll);
            int done = 0; foreach (var f in HomecomingStory.AllLessons) if (HomecomingStory.Has(f)) done++;
            UIMessageEvent.Show(HomecomingStory.AllNine ? "That's all nine lessons. Tell Vaelor when you're ready, and you'll set off."
                                                        : "Lesson passed (" + done + " of " + HomecomingStory.AllLessons.Length + ").", new Color(0.85f, 0.75f, 1f));
            if (s != null && !Cinematics.CutsceneGallery.Testing && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }

        /// <summary>Ready: the government at its War Council (once), then the last scene (out through the gate, Vaelor's
        /// circle, the horizon), then the Chapter IX card.</summary>
        public void SetOff()
        {
            if (HomecomingStory.Has(Cinematics.WarCouncilScene.SeenFlag)) Cinematics.HorizonScene.Play();
            else Cinematics.WarCouncilScene.Play(Cinematics.HorizonScene.Play);
        }

        /// <summary>The last scene's end: the chapter is done and saved at its end; the card.</summary>
        public static void EndChapter()
        {
            var s = GameSession.Current;
            if (s == null) return;
            HomecomingStory.Mark(HomecomingStory.Teleported);
            if (s.Quests.StateOf(HomecomingStory.QuestTraining) == Quests.QuestState.Active || s.Quests.StateOf(HomecomingStory.QuestTraining) == Quests.QuestState.Complete) s.CompleteQuest(HomecomingStory.QuestTraining);
            HomecomingStory.Mark(HomecomingStory.Done);
            s.SaveAtChapterEnd();
            UI.StoryScreen.ShowChapterNineEnding();
        }
    }
}
