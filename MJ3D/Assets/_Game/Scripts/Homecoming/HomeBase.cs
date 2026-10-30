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
    /// (<see cref="TableTalk"/>), runs Vaelor's three lessons (<see cref="VaelorLessons"/>) and the last scene. Added by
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
        EnemyDefinition duelDef, illusionDef;
        EnemyAI prefab;
        public NpcBrain Ezra { get; private set; }
        public NpcBrain Nyx { get; private set; }
        public NpcBrain Vaelor { get; private set; }
        public EnemyAI EnemyPrefab => prefab;
        public EnemyDefinition DuelDef => duelDef;
        public EnemyDefinition IllusionDef => illusionDef;

        public void Configure(NpcDefinition ezra, NpcDefinition nyx, NpcDefinition vaelor, EnemyAI enemyPrefab, EnemyDefinition duel, EnemyDefinition illusion)
        {
            ezraDef = ezra; nyxDef = nyx; vaelorDef = vaelor; prefab = enemyPrefab; duelDef = duel; illusionDef = illusion;
        }

        void Awake() { Current = this; gameObject.AddComponent<VaelorLessons>(); }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Survival.HeroDesertNeeds.ThirstOnly = false;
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
            // a light over the table (the plans are read by candle)
            var l = new GameObject("Table Candle").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.position = t + new Vector3(-0.4f, 1.2f, 0.3f);
            l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.4f); l.range = 6f; l.intensity = 1.6f; l.shadows = LightShadows.None;
        }

        void People()
        {
            Ezra = Seat(ezraDef, EzraSeat, VaelorSeat);
            Vaelor = Seat(vaelorDef, VaelorSeat, EzraSeat);
            Nyx = Seat(nyxDef, NyxCorner, Homestead.HomesteadMap.Table);
            if (HomecomingStory.Has(HomecomingStory.Talked) && Vaelor != null) Vaelor.transform.position = YardSpot;   // the lessons are out in the yard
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
            if (Vaelor != null && NavMesh.SamplePosition(YardSpot, out var hit, 2f, NavMesh.AllAreas)) Vaelor.transform.position = hit.position;
            UIMessageEvent.Show("Vaelor waits for you out in the yard. Three lessons.", new Color(0.95f, 0.85f, 0.6f));
            if (!Cinematics.CutsceneGallery.Testing && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }

        // ---------------------------------------------------------------- the lessons and the end

        /// <summary>A lesson is passed: its flag, a save at the camp.</summary>
        public void Passed(string flag)
        {
            HomecomingStory.Mark(flag);
            var s = GameSession.Current;
            bool all = HomecomingStory.Has(HomecomingStory.TrainedCourse) && HomecomingStory.Has(HomecomingStory.TrainedDuel) && HomecomingStory.Has(HomecomingStory.TrainedFocus);
            if (all) HomecomingStory.Mark(HomecomingStory.TrainedAll);
            UIMessageEvent.Show(all ? "Vaelor: “That's all three. You're strong enough — tell me when you're ready, and we'll set off.”" : "Vaelor: “Good. Next one when you're ready.”", new Color(0.85f, 0.75f, 1f));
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
