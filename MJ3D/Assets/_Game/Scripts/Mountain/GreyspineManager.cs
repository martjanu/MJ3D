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
    /// <see cref="MountainClimate"/>). Death out of the village goes back to the moment he left
    /// Emberfall and wakes him there (<see cref="HomeCheckpoint"/>; before Emberfall: the start of the climb).
    /// </summary>
    public class GreyspineManager : MonoBehaviour
    {
        public static GreyspineManager Current { get; private set; }

        public int Region => GreyspineStory.Region;

        /// <summary>
        /// Where he may change the skills on his keys in the mountains (the user, 2026-11-16): anywhere in the foothills,
        /// on the high pass and on the high crossing (there's no town to go back to), but on the Snowfields only inside
        /// Emberfall (<see cref="InsideEmberfall"/>). The mine and the caves are dungeons: not there.
        /// </summary>
        public static bool SkillsChangeHere => Current != null && (Current.Region != GreyspineStory.Plateau || InsideEmberfall);

        /// <summary>The hero stands inside Emberfall's palisade.</summary>
        public static bool InsideEmberfall
        {
            get
            {
                var hero = Hero.Current;
                if (Current == null || hero == null || Current.ActiveRegion == null) return false;
                var town = Current.ActiveRegion.GetComponentInChildren<EmberfallPeople>();
                if (town == null) return false;
                Vector3 d = hero.transform.position - town.transform.position; d.y = 0f;
                return d.magnitude <= town.radius;
            }
        }
        public GreyspineRegion ActiveRegion { get; private set; }

        GreyspineRegion[] regions;
        bool changing;

        void Awake()
        {
            Current = this;
            regions = GetComponentsInChildren<GreyspineRegion>(true);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            LeadToPack(false);
            Survival.HeroSurvival.NoRestHere = false; Survival.HeroSurvival.FatigueRateScale = 1f;
            var h = Hero.Current;
            if (h != null && h.Movement != null && h.Movement.Agent != null) h.Movement.Agent.areaMask = UnityEngine.AI.NavMesh.AllAreas;
        }

        /// <summary>
        /// He tires all through the chapter (the user, 2026-11-16: "fatigue doesn't fall; it must fall the whole
        /// chapter"): the mountains counted as a town, where tiredness only mends. As in the Pit and the Wildwood: from
        /// rested to collapsing in about one of the game's days, and only sleep takes it off (his bed in Emberfall, two
        /// hours at a time by a fire he lit). The caves under the mine do the same (<see cref="CavesManager"/>); the mine
        /// is a dungeon and tires him already.
        /// </summary>
        public static void Tiring()
        {
            Survival.HeroSurvival.NoRestHere = true;
            var s = GameSession.Current;
            var surv = Hero.Current != null ? Hero.Current.GetComponent<Survival.HeroSurvival>() : null;
            Survival.HeroSurvival.FatigueRateScale = surv != null && s != null && s.Clock != null ? Wildwood.WildwoodManager.TiringScale(surv.SecondsToCollapse, s.Clock.DayLengthSeconds) : 1f;
        }

        IEnumerator Start()
        {
            yield return null;   // the hero rig and UI finish their Start
            var s = GameSession.Current;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            var host = FindFirstObjectByType<UI.ShopWindow>(FindObjectsInactive.Include);
            UI.EmberfallCraftWindow.Ensure(host != null ? host.gameObject : gameObject);
            if (GetComponent<UI.QuestCompass>() == null) gameObject.AddComponent<UI.QuestCompass>();   // the arrow to the traveller's pack
            Activate(Region);
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            bool fromMine = s != null && s.ArrivalId == MineEntrance.ExitArrival;
            bool fromLake = s != null && s.ArrivalId == WaterfallExit.Arrival;
            bool chapterStart = s != null && s.ArrivalId == GameSession.ArriveChapter8;
            // after a death out there: in Emberfall, as he left it; or, never having reached it, where the climb began
            bool fell = s != null && s.ArrivalId == GameSession.ArriveGreyspineFell;
            bool scrolled = s != null && s.ArrivalId == GameSession.ArriveGreyspineScroll;   // read a scroll: Emberfall's square
            bool fellHome = (fell || scrolled) && GreyspineStory.Has(GreyspineStory.ReachedEmberfall);
            if (fellHome) { s.Flags.SetNumber(GreyspineStory.RegionKey, GreyspineStory.Plateau); Activate(GreyspineStory.Plateau); }
            else if (fell) { s.Flags.SetNumber(GreyspineStory.RegionKey, GreyspineStory.Foothills); Activate(GreyspineStory.Foothills); }
            if (fromMine)
            {
                // back up out of the mine (entry 2, at the mouth)
                s.Flags.SetNumber(GreyspineStory.RegionKey, GreyspineStory.Plateau);
                Activate(GreyspineStory.Plateau);
            }
            else if (fromLake)
            {
                // out of the lake below the waterfall (entry 3): at the foot of the mountain since 2026-11-24 (the user: "at
                // the start of chapter VIII a lake with a waterfall: through the whole cave, you come down into that pond")
                s.Flags.SetNumber(GreyspineStory.RegionKey, GreyspineStory.Foothills);
                Activate(GreyspineStory.Foothills);
            }
            var town = fellHome && ActiveRegion != null ? ActiveRegion.GetComponentInChildren<EmberfallPeople>() : null;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else if (town != null) GameSession.PlaceHero(town.transform.position + WakeInVillage, 135f);   // on the square, by the well
            else PlaceAt(fromMine ? 2 : fromLake ? 3 : 0);
            if (s == null) yield break;
            CrossingCheck(false);   // (the crossing is the last quest now, given when the rest are done: 2026-11-18)
            LeaveNyxMapBehind();
            Tiring();
            // once: an old axe left in the guest house's chest (the chest is the game's storage)
            if (!s.Flags.Has(EmberfallCrafts.OldAxeStored) && Core.Services.TryGet(out Items.GameDatabase oadb))
            {
                var od = oadb.FindItem(EmberfallCrafts.OldAxe);
                if (od != null && WorldStash.Deposit(new Items.ItemInstance(od, 1))) s.Flags.Set(EmberfallCrafts.OldAxeStored, true);
            }
            // the traders' own ways in under their counters aren't his
            if (Hero.Current != null && Hero.Current.Movement.Agent != null) Hero.Current.Movement.Agent.areaMask = UnityEngine.AI.NavMesh.AllAreas & ~(1 << EmberfallPeople.StaffArea);
            s.Arrived("The Greyspine", GreyspineStory.RegionName(Region));
            if (fromLake)
            {
                UIMessageEvent.Show("The current carries you through the mountain and spits you out over the falls into a pond at its foot, near where the climb began. You're soaked — get to a fire.", new Color(0.75f, 0.85f, 1f));
                if (Hero.Current != null && Hero.Current.TryGetComponent(out Survival.HeroWetness w)) w.Soak(1f);
            }
            if (fell && !string.IsNullOrEmpty(s.RewindReason)) { UIMessageEvent.Warn(s.RewindReason); s.RewindReason = null; }
            if (!loading && !fromMine) { yield return null; HomeCheckpoint(); s.SaveCheckpoint(); }
            ready = true;   // the chapter's first story save (and each arrival)
            if (chapterStart && !GreyspineStory.Has(GreyspineStory.SawEntry) && !Cinematics.CutsceneGallery.Testing)
            {
                GreyspineStory.Mark(GreyspineStory.SawEntry);
                Cinematics.EnterMountainsScene.Play();
            }
        }

        /// <summary>Where he wakes in Emberfall after a death (from the village's centre).</summary>
        static readonly Vector3 WakeInVillage = new Vector3(4.5f, 0f, -4.5f);
        bool ready;

        /// <summary>
        /// The moment a death goes back to (<see cref="GameSession.MarkGreyspineHome"/>): taken as he steps out of
        /// Emberfall (and, before he has reached it, as the climb begins), dropped while he is inside. So whatever he
        /// does out there is lost if he dies out there, and nothing is while he is in the village.
        /// </summary>
        void HomeCheckpoint()
        {
            var s = GameSession.Current; var hero = Hero.Current;
            if (s == null || hero == null || !hero.IsAlive || changing || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
            bool inside = GreyspineStory.Has(GreyspineStory.ReachedEmberfall) && InsideEmberfall;
            if (inside) { YetiLair.KillCarriedHome(s.Flags); if (s.HasGreyspineHome) s.ClearGreyspineHome(); }
            else if (!s.HasGreyspineHome) s.MarkGreyspineHome();
        }

        /// <summary>Every main quest of the chapter but the crossing is done: Bram's list, Wren's medallion, Emberfall's
        /// chain of jobs (<see cref="EmberfallJobs"/>).</summary>
        public static bool MainsDone(GameSession s) =>
            s != null && GreyspineStory.Has(GreyspineStory.ManifestDone) && GreyspineStory.Has(GreyspineStory.MedallionBrought) && EmberfallJobs.AllDone(s.Quests);

        /// <summary>
        /// "Over the Greyspine" (go on to the end) is the chapter's last quest (the user, 2026-11-18: "take out the mission to
        /// just go to the end; the last quest appears when all the main missions are done"; the arrow comes with it). Given
        /// once the rest are done; in a save from before, where it was in the log from the start, it is taken out until then.
        /// </summary>
        void CrossingCheck(bool say)
        {
            var s = GameSession.Current;
            if (s == null || Cinematics.CutsceneGallery.Testing) return;
            var st = s.Quests.StateOf(GreyspineStory.QuestCrossing);
            bool ready = MainsDone(s);
            if (ready && st == Quests.QuestState.Unavailable)
            {
                s.StartQuest(GreyspineStory.QuestCrossing);
                if (say) UIMessageEvent.Show("Everything Emberfall asked of you is done. The way over the Greyspine is open: the high crossing waits.", new Color(0.85f, 0.9f, 1f));
            }
            else if (!ready && st == Quests.QuestState.Active) s.Quests.RemoveWhere(id => id == GreyspineStory.QuestCrossing);
        }

        /// <summary>The next "go and speak with..." of Emberfall's chain, when it's due (<see cref="EmberfallJobs.TalkDue"/>);
        /// followed by the arrow from the start.</summary>
        void JobTalkCheck()
        {
            var s = GameSession.Current;
            if (s == null || Cinematics.CutsceneGallery.Testing || Cinematics.Cutscene.Active) return;
            int i = EmberfallJobs.TalkDue(s.Quests, GreyspineStory.Has(GreyspineStory.ReachedEmberfall));
            if (i < 0) return;
            s.StartQuest(EmberfallJobs.TalkId(i));
            City.QuestWaypoint.SetTracked(EmberfallJobs.TalkId(i), true);
            UIMessageEvent.Show(EmberfallJobs.GiverName(EmberfallJobs.Chain[i].giver) + " has work for you. (The gold arrow leads to them.)", new Color(1f, 0.85f, 0.45f));
        }

        /// <summary>Where Emberfall's chain wants him: the one he's to speak with, or the one to hand a finished job to.</summary>
        bool JobLead(GameSession s, out Vector3 at, out string title)
        {
            at = Vector3.zero; title = null;
            for (int i = 0; i < EmberfallJobs.Chain.Length; i++)
            {
                string talk = EmberfallJobs.TalkId(i), job = EmberfallJobs.QuestId(i);
                bool toTalk = s.Quests.StateOf(talk) == Quests.QuestState.Active && City.QuestWaypoint.IsTracked(talk);
                bool toHand = s.Quests.StateOf(job) == Quests.QuestState.Complete && (City.QuestWaypoint.IsTracked(job) || City.QuestWaypoint.IsTracked(talk));
                if (!toTalk && !toHand) continue;
                string who = EmberfallJobs.Chain[i].giver;
                foreach (var n in Npc.NpcBrain.All)
                    if (n != null && n.Definition != null && n.Definition.id == who && n.gameObject.scene == gameObject.scene)
                    { at = n.transform.position; title = (toTalk ? "Speak with " : "Bring it to ") + EmberfallJobs.GiverName(who); return true; }
            }
            return false;
        }

        float nextCheck, nextPack;
        bool leading;
        FoundItem startPack;

        /// <summary>The frozen traveller's pack by the foothills' start (flint and sticks: his first fire).</summary>
        public const string StartPackId = "start_pack", FlintItem = "item_flint";
        static readonly string[] Flint = { FlintItem };

        /// <summary>Said once, and the crossing followed from then on (he can stop following it in the log, J).</summary>
        public const string ArrowTold = "ch8_way_told";

        void LeadToPack(bool on) { if (!on) Lead(false, Vector3.zero, null); }

        void Lead(bool on, Vector3 at, string title)
        {
            if (on) { UI.QuestCompass.LeadAt = at; UI.QuestCompass.LeadTitle = title; UI.QuestCompass.Leading = true; leading = true; }
            else if (leading) { UI.QuestCompass.Leading = false; leading = false; }
        }

        /// <summary>
        /// Nyx's map of the Wildwood has nothing more to show once he's in the mountains (the user, 2026-11-16: "Nyx's
        /// map, if it's no longer used, must go from the inventory"): it's left behind, on every arrival (so a save made
        /// before this still loses it). The item's id stays.
        /// </summary>
        static void LeaveNyxMapBehind()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.TryGetComponent(out HeroInventory inv) || !Services.TryGet(out Items.GameDatabase db)) return;
            var map = db.FindItem(Wildwood.WildwoodStory.MapItem);
            if (map == null) return;
            int n = inv.CountOf(map);
            if (n > 0) inv.RemoveItems(map, n);
        }

        /// <summary>
        /// Where the crossing wants him next (the user, 2026-11-16: "after the pack the arrow didn't come back"): up the
        /// way to the next region; on the Snowfields to Emberfall, to Wren, to the old mine, back to Wren with the
        /// medallion, and with Vaelor's map on up; on the high crossing to the far edge.
        /// </summary>
        bool NextStep(out Vector3 at, out string title)
        {
            at = Vector3.zero; title = null;
            var region = ActiveRegion;
            if (region == null) return false;
            bool Pass(string name, out Vector3 where)
            {
                where = Vector3.zero;
                foreach (var p in region.GetComponentsInChildren<RegionPass>(true)) if (p.toRegion > region.index) { where = p.transform.position; return true; }
                return false;
            }
            bool Person(string id, out Vector3 where)
            {
                where = Vector3.zero;
                foreach (var n in Npc.NpcBrain.All) if (n != null && n.isActiveAndEnabled && n.Definition != null && n.Definition.id == id) { where = n.transform.position; return true; }
                return false;
            }
            switch (region.index)
            {
                case GreyspineStory.Foothills:
                case GreyspineStory.HighPass:
                    title = "The way up"; return Pass(title, out at);
                case GreyspineStory.Plateau:
                    if (!GreyspineStory.Has(GreyspineStory.ReachedEmberfall) || !GreyspineStory.Has(GreyspineStory.MetWren))
                    {
                        if (Person(GreyspineStory.WrenNpc, out at)) { title = GreyspineStory.Has(GreyspineStory.ReachedEmberfall) ? "Wren Morne" : "Emberfall"; return true; }
                        foreach (var w in region.GetComponentsInChildren<ServicePoint>(true)) if (w.serviceId == ServicePoint.Fountain) { at = w.transform.position; title = "Emberfall"; return true; }
                        return false;
                    }
                    if (GreyspineStory.Has(GreyspineStory.MapGiven)) { title = "The high crossing"; return Pass(title, out at); }
                    if (GreyspineStory.Has(GreyspineStory.MineCleared) || HasAll(Medallion)) { title = "Wren Morne"; return Person(GreyspineStory.WrenNpc, out at); }
                    foreach (var m in region.GetComponentsInChildren<MineEntrance>(true)) { at = m.transform.position; title = "The old mine"; return true; }
                    return false;
                default:
                    foreach (var f in region.GetComponentsInChildren<FinalDescent>(true)) { at = f.transform.position; title = "The far edge"; return true; }
                    return false;
            }
        }
        static readonly string[] Medallion = { GreyspineStory.MedallionItem };

        /// <summary>
        /// A gold arrow to the pack (the user, 2026-11-16: "add an arrow to the pack too"): in the foothills, until it's
        /// taken, while he carries no flint (without one he can't light a fire, and the cold higher up kills him).
        /// </summary>
        void TickPackArrow()
        {
            bool want = false;
            if (Region == GreyspineStory.Foothills && ActiveRegion != null && !changing && !GreyspineStory.Has("ch8_found_" + StartPackId))
            {
                if (startPack == null)
                    foreach (var f in ActiveRegion.GetComponentsInChildren<FoundItem>(true)) if (f.id == StartPackId) { startPack = f; break; }
                want = startPack != null && startPack.gameObject.activeInHierarchy && !HasAll(Flint);
            }
            if (want) { Lead(true, startPack.transform.position, "A traveller's pack"); return; }
            // Emberfall's chain: whom to speak with next, whom to hand a finished job to
            var sj = GameSession.Current;
            if (sj != null && !changing && !Cinematics.Cutscene.Active && JobLead(sj, out var jat, out var jtitle)) { Lead(true, jat, jtitle); return; }
            // then the crossing itself, while he follows it (from the first moment, once; J stops and starts it)
            var s = GameSession.Current;
            if (s == null || changing || Cinematics.Cutscene.Active || s.Quests.StateOf(GreyspineStory.QuestCrossing) != Quests.QuestState.Active) { Lead(false, Vector3.zero, null); return; }
            if (!s.Flags.Has(ArrowTold))
            {
                s.Flags.Set(ArrowTold, true);
                City.QuestWaypoint.SetTracked(GreyspineStory.QuestCrossing, true);
                UIMessageEvent.Show("The gold arrow at the screen's edge points the way over the mountains. (J: click the quest to stop or start following it.)", new Color(1f, 0.85f, 0.45f));
            }
            if (City.QuestWaypoint.IsTracked(GreyspineStory.QuestCrossing) && NextStep(out var at, out var title)) Lead(true, at, title);
            else Lead(false, Vector3.zero, null);
        }

        void Update()
        {
            if (Time.time >= nextPack) { nextPack = Time.time + 0.5f; TickPackArrow(); if (ready) HomeCheckpoint(); }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 2f;
            CrossingCheck(true);
            JobTalkCheck();
            // Bram's list: each thing is ticked off when it's carried or worn (the quest's to-do lines), then the whole
            if (GreyspineStory.Has(GreyspineStory.ManifestGiven) && !GreyspineStory.Has(GreyspineStory.ManifestDone))
            {
                // (a line is ticked only while he has the thing, carried or worn: sold or dropped, it's open again, and the
                // list is done only when all of it is with him at once; the user, 2026-11-24. No firewood on it any more.)
                bool all = true;
                var flags = GameSession.Current != null ? GameSession.Current.Flags : null;
                foreach (var item in EmberfallCrafts.Manifest)
                {
                    string flag = EmberfallCrafts.GotFlag(item);
                    // (the yeti's fur is trousers since 2026-11-24: it doesn't stand in for the cloak any more)
                    // (the fur boots with crampons are fur boots too, 2026-11-25)
                    bool have = Count(item) > 0 || (item == EmberfallCrafts.FurBoots && Count(EmberfallCrafts.Crampons) > 0);
                    if (have != GreyspineStory.Has(flag))
                    {
                        if (have) GreyspineStory.Mark(flag);
                        else if (flags != null) { flags.Set(flag, false); GameSession.Current.Quests.OnKeyCleared(Quests.ObjectiveKind.Flag, flag); }
                    }
                    if (!have) all = false;
                }
                if (all)
                {
                    GreyspineStory.Mark(GreyspineStory.ManifestDone);
                    UIMessageEvent.Show("Everything on Bram's list, in your pack or on your back. The high crossing is waiting.", new Color(0.85f, 0.9f, 1f));
                }
            }
            CatchUpMakings();
        }

        /// <summary>How many of an item the hero carries or wears.</summary>
        public static int Count(string id)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return 0;
            int n = 0;
            foreach (var it in inv.AllItems()) if (it.Definition.id == id) n += it.Count;
            return n;
        }

        public const string ShardsGiven = "ch8_heart_shards_given", IronsGiven = "ch8_morne_irons_given";

        /// <summary>The golem's heart-crystal: two shards, with the medallion (once).</summary>
        public static void GiveHeartShards()
        {
            if (GreyspineStory.Has(ShardsGiven)) return;
            if (Give(EmberfallCrafts.HeartShard, 2, "Two shards of the golem's heart are still warm in the rubble, hard as nothing you've held. Odran could put an edge on these."))
                GreyspineStory.Mark(ShardsGiven);
        }

        /// <summary>Vaelor's old climbing irons: two, with his map (once).</summary>
        public static void GiveMorneIrons()
        {
            if (GreyspineStory.Has(IronsGiven)) return;
            if (Give(EmberfallCrafts.MorneIrons, 2, "Wren puts two worn iron spikes on top of the map: her brother's old climbing irons. \"He'd want them on the mountain, not in a box.\""))
                GreyspineStory.Mark(IronsGiven);
        }

        static bool Give(string id, int count, string message)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return false;
            var def = db.FindItem(id);
            if (def == null || inv.Add(new Items.ItemInstance(def, count)) <= 0) return false;
            UIMessageEvent.Show(message, new Color(0.95f, 0.85f, 0.6f));
            return true;
        }

        /// <summary>A save made before the makings existed (the golem already dead, the map already given) still gets them.</summary>
        void CatchUpMakings()
        {
            if (Cinematics.Cutscene.Active) return;
            if (GreyspineStory.Has(GreyspineStory.MineCleared)) GiveHeartShards();
            if (GreyspineStory.Has(GreyspineStory.MapGiven)) GiveMorneIrons();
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

        /// <summary>Up on to the high crossing he climbs (the user, 2026-11-25: "going up into region 4 he must play a climbing
        /// animation"): the climb up as the region ends, and again as he comes over the edge on to the crossing.</summary>
        public static bool ClimbsInto(int from, int to) => to == GreyspineStory.Crossing && from < to;
        const float ClimbSeconds = 2.4f, ClimbOverSeconds = 1.6f;

        IEnumerator Change(int region, int entry)
        {
            changing = true;
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (hero != null) { hero.Movement.Stop(); hero.Movement.AcceptInput = false; }
            bool climb = hero != null && ClimbsInto(Region, region);
            if (climb) yield return Climb(hero, ClimbSeconds, true);
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.2f);
            if (s != null) s.Flags.SetNumber(GreyspineStory.RegionKey, region);
            Activate(region);
            PlaceAt(entry);
            yield return null;
            EventBus.Publish(new FadeRequestEvent { dark = false });
            if (climb) yield return Climb(hero, ClimbOverSeconds, false);   // over the top on to the crossing
            if (hero != null) hero.Movement.AcceptInput = true;
            changing = false;
            if (s != null) { s.Arrived("The Greyspine", GreyspineStory.RegionName(region)); s.SaveCheckpoint(); }
            if (region == GreyspineStory.HighPass && !GreyspineStory.Has(GreyspineStory.FirstSnow) && !Cinematics.CutsceneGallery.Testing)
            {
                GreyspineStory.Mark(GreyspineStory.FirstSnow);
                Cinematics.FirstSnowScene.Play();
            }
        }
        /// <summary>The climbing move for a while, with the scrape of boots and hands on rock, then back on his feet.</summary>
        IEnumerator Climb(Hero hero, float seconds, bool firstLeg)
        {
            if (hero == null) yield break;
            var anim = hero.GetComponentInChildren<Animator>();
            // (still climbing from the first leg: don't queue the move again, or it climbs on after "Stand")
            bool climbing = anim != null && (anim.GetCurrentAnimatorStateInfo(0).IsName(CutsceneMoves.ClimbUp) || anim.GetNextAnimatorStateInfo(0).IsName(CutsceneMoves.ClimbUp));
            if (!climbing) AnimCue.Fire(anim, CutsceneMoves.ClimbUp, "Interact");
            if (firstLeg) UIMessageEvent.Show("The way ends in a wall of rock and ice. You find holds for your hands and start to climb.", new Color(0.85f, 0.9f, 1f));
            for (float t = 0f; t < seconds; t += 0.6f)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.4f, Random.Range(0.7f, 0.9f), hero.transform.position);   // boots and hands on rock
                yield return new WaitForSeconds(Mathf.Min(0.6f, seconds - t));
            }
            if (!firstLeg && anim != null) { anim.ResetTrigger(CutsceneMoves.ClimbUp); AnimCue.Fire(anim, "Stand"); }   // up and on his feet
        }
    }
}
