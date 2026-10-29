using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Chapter VIII's scene (Scenes/Chapter8 Greyspine/Greyspine.unity): the four mountain regions as
    /// <see cref="GreyspineRegion"/> roots, only the hero's one active. Region changes go both ways (a story save at each
    /// arrival). Nobody hunts him here: food, water and the cold are what matter (the cold through the region's
    /// <see cref="MountainClimate"/>). Death loads the last save (a region's arrival, the village, his campfire).
    /// </summary>
    public class GreyspineManager : MonoBehaviour
    {
        public static GreyspineManager Current { get; private set; }

        public int Region => GreyspineStory.Region;
        public GreyspineRegion ActiveRegion { get; private set; }

        GreyspineRegion[] regions;
        bool changing;

        void Awake()
        {
            Current = this;
            regions = GetComponentsInChildren<GreyspineRegion>(true);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        IEnumerator Start()
        {
            yield return null;   // the hero rig and UI finish their Start
            var s = GameSession.Current;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            var host = FindFirstObjectByType<UI.ShopWindow>(FindObjectsInactive.Include);
            UI.EmberfallCraftWindow.Ensure(host != null ? host.gameObject : gameObject);
            Activate(Region);
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            bool fromMine = s != null && s.ArrivalId == MineEntrance.ExitArrival;
            bool fromLake = s != null && s.ArrivalId == WaterfallExit.Arrival;
            bool chapterStart = s != null && s.ArrivalId == GameSession.ArriveChapter8;
            if (fromMine || fromLake)
            {
                // back up out of the mine (entry 2, at the mouth) or out of the lake below the waterfall (entry 3)
                s.Flags.SetNumber(GreyspineStory.RegionKey, GreyspineStory.Plateau);
                Activate(GreyspineStory.Plateau);
            }
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else PlaceAt(fromMine ? 2 : fromLake ? 3 : 0);
            if (s == null) yield break;
            if (s.Quests.StateOf(GreyspineStory.QuestCrossing) == Quests.QuestState.Unavailable) s.StartQuest(GreyspineStory.QuestCrossing);
            s.Arrived("The Greyspine", GreyspineStory.RegionName(Region));
            if (fromLake)
            {
                UIMessageEvent.Show("The current spits you out into a mountain lake. Emberfall's lights are close. You're soaked — get to a fire.", new Color(0.75f, 0.85f, 1f));
                if (Hero.Current != null && Hero.Current.TryGetComponent(out Survival.HeroWetness w)) w.Soak(1f);
            }
            if (!loading && !fromMine) { yield return null; s.SaveCheckpoint(); }   // the chapter's first story save (and each arrival)
            if (chapterStart && !GreyspineStory.Has(GreyspineStory.SawEntry) && !Cinematics.CutsceneGallery.Testing)
            {
                GreyspineStory.Mark(GreyspineStory.SawEntry);
                Cinematics.EnterMountainsScene.Play();
            }
        }

        float nextCheck;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 2f;
            // Bram's manifest: everything on it carried or worn
            if (GreyspineStory.Has(GreyspineStory.ManifestGiven) && !GreyspineStory.Has(GreyspineStory.ManifestDone) && HasAll(EmberfallCrafts.Manifest))
            {
                GreyspineStory.Mark(GreyspineStory.ManifestDone);
                UIMessageEvent.Show("Everything on Bram's list, in your pack or on your back. The high crossing is waiting.", new Color(0.85f, 0.9f, 1f));
            }
        }

        /// <summary>Does the hero carry or wear one of each of these?</summary>
        public static bool HasAll(string[] ids)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var id in ids)
            {
                bool found = false;
                foreach (var it in inv.AllItems()) if (it.Definition.id == id) { found = true; break; }
                if (!found) return false;
            }
            return true;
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
        }

        void PlaceAt(int entry)
        {
            if (ActiveRegion == null || ActiveRegion.entries == null || ActiveRegion.entries.Length == 0) return;
            entry = Mathf.Clamp(entry, 0, ActiveRegion.entries.Length - 1);
            var t = ActiveRegion.entries[entry];
            if (t == null) return;
            GameSession.PlaceHero(t.position, ActiveRegion.entryYaws != null && ActiveRegion.entryYaws.Length > entry ? ActiveRegion.entryYaws[entry] : 0f);
        }

        /// <summary>The hero walked into a pass: on to <paramref name="region"/>, arriving at its <paramref name="entry"/>.</summary>
        public void GoTo(int region, int entry)
        {
            if (changing || region == Region || Cinematics.Cutscene.Active) return;
            // the first time on to the high crossing with Vaelor's map: a last look back at Emberfall
            if (region == GreyspineStory.Crossing && GreyspineStory.Has(GreyspineStory.MapGiven) && !GreyspineStory.Has(GreyspineStory.LeftEmberfall) && !Cinematics.CutsceneGallery.Testing)
            {
                changing = true;
                Cinematics.LeaveEmberfallScene.Play(() => { changing = false; if (this != null) StartCoroutine(Change(region, entry)); });
                return;
            }
            StartCoroutine(Change(region, entry));
        }

        IEnumerator Change(int region, int entry)
        {
            changing = true;
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (hero != null) { hero.Movement.Stop(); hero.Movement.AcceptInput = false; }
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.2f);
            if (s != null) s.Flags.SetNumber(GreyspineStory.RegionKey, region);
            Activate(region);
            PlaceAt(entry);
            yield return null;
            if (hero != null) hero.Movement.AcceptInput = true;
            EventBus.Publish(new FadeRequestEvent { dark = false });
            changing = false;
            if (s != null) { s.Arrived("The Greyspine", GreyspineStory.RegionName(region)); s.SaveCheckpoint(); }
            if (region == GreyspineStory.HighPass && !GreyspineStory.Has(GreyspineStory.FirstSnow) && !Cinematics.CutsceneGallery.Testing)
            {
                GreyspineStory.Mark(GreyspineStory.FirstSnow);
                Cinematics.FirstSnowScene.Play();
            }
        }
    }
}
