using System.Collections;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Homestead
{
    /// <summary>
    /// Chapter 0, the tutorial: the hero's homestead in the forest. Places the hero, runs the quest "Itchy Feet" step by
    /// step (the morning in a fixed order, the day's chores in any order, the evening, the departure), and does what
    /// each thing on the homestead does when it's clicked. The scene is small and closed; the quest steps are flags on
    /// the session, so a save in the middle of the day carries on from where it was.
    /// </summary>
    public class HomesteadManager : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => ItemUse.Register(WhistleId, (inv, i) => Whistle(inv.Owner));

        public static HomesteadManager Current { get; private set; }

        // quest ids (Data/Quests, built by HomesteadBuilder) and the flags that tick their objectives
        public const string QWake = "q_ch0_wake", QBreakfast = "q_ch0_breakfast", QCellar = "q_ch0_cellar", QSpellbook = "q_ch0_spellbook", QPractice = "q_ch0_practice",
                            QChores = "q_ch0_chores", QBedtime = "q_ch0_bedtime", QDeparture = "q_ch0_departure",
                            QSupper = "q_ch0_supper", QWolves = "q_ch0_wolves";
        public const string FWoke = "ch0_woke", FAte = "ch0_ate", FTorch = "ch0_torch", FChest = "ch0_chest", FSlotted = "ch0_slotted", FSharp = "ch0_sharp",
                            FHit = "ch0_hit", FCast = "ch0_cast", FHarness = "ch0_harness", FApples = "ch0_apples", FHorse = "ch0_horse", FSlept = "ch0_slept",
                            FCalled = "ch0_called", FHitched = "ch0_hitched", FArrived = "ch0_arrived", FOpening = "ch0_opening",
                            FFished = "ch0_fished", FCooked = "ch0_cooked", FWolves = "ch0_wolves";
        /// <summary>Every step, in the order they hand in. The day's chores and the supper run side by side; dusk (the
        /// wolves) comes once both are done. Saves from before the supper and the wolves skip them.</summary>
        static readonly string[] Order = { QWake, QBreakfast, QCellar, QSpellbook, QPractice, QChores, QSupper, QWolves, QBedtime, QDeparture };

        const string BreadId = "item_bread", TorchId = "item_torch", FireballBookId = "item_book_skill_fireball_1", LightningBookId = "item_book_skill_chainlightning_1",
                     AppleId = "item_red_apple", HarnessId = "item_horse_harness", WhistleId = "item_horse_whistle";
        public const string TroutRawId = "item_fish_trout_raw", TroutCookedId = "item_fish_trout_cooked", BerriesId = "item_wild_berries";
        const string FBerries = "ch0_berries", FFence = "ch0_fence", FWood = "ch0_wood";
        /// <summary>The pond's surface (the water disc's top).</summary>
        const float PondWater = 0.06f;

        // wired by the builder (serialized: they must survive the scene save)
        public Damageable Dummy;
        public Transform Horse;
        public GameObject CellarRoof;
        public AI.EnemyAI enemyPrefab;
        public AI.EnemyDefinition wolf;
        [Header("Chapter IX: the revolutionaries' base")]
        public Npc.NpcDefinition ezraBase, nyxBase, vaelorBase;
        public AI.EnemyDefinition vaelorDuel, illusion;
        /// <summary>Chapter IX: Ezra's sabre in the duel lesson, and his knives in the drill (2026-11-27).</summary>
        public AI.EnemyDefinition ezraDuel, ezraKnives;

        GameSession S => GameSession.Current;
        bool ready, inCellar;
        int breadGiven;
        Coast.FishingSpot pierSpot;
        WolvesAtDusk dusk;

        void Awake()
        {
            Current = this;
            dusk = GetComponent<WolvesAtDusk>();
            if (dusk == null) dusk = gameObject.AddComponent<WolvesAtDusk>();
        }
        void OnDestroy() { if (Current == this) Current = null; DayNightLighting.Underground = 0f; }
        void OnEnable() => EventBus.Subscribe<FoodCookedEvent>(OnCooked);
        void OnDisable() => EventBus.Unsubscribe<FoodCookedEvent>(OnCooked);

        void OnCooked(FoodCookedEvent e)
        {
            if (Active(QSupper) && S.Flags.Has(FFished)) Mark(FCooked);
        }

        /// <summary>Fishing off the end of the pier, with the old rod that lives there.</summary>
        Coast.FishingSpot PierSpot()
        {
            if (pierSpot != null) return pierSpot;
            var go = new GameObject("Fishing (pier end)");
            go.transform.SetParent(transform, false);
            Vector3 dir = HomesteadMap.PierEnd - HomesteadMap.PierRoot; dir.y = 0f;
            go.transform.position = HomesteadMap.PierEnd + Vector3.up * 0.33f;
            go.transform.rotation = Quaternion.LookRotation(dir.normalized);
            pierSpot = go.AddComponent<Coast.FishingSpot>();
            pierSpot.label = "the pond"; pierSpot.water = Coast.FishingSpot.Water.Pond; pierSpot.waterLevel = PondWater;
            pierSpot.rodHere = true; pierSpot.castDistance = 5.5f; pierSpot.range = 3f;
            return pierSpot;
        }

        IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) yield break;   // scenery behind the title menu
            var s = S;
            if (s != null && Homecoming.HomecomingStory.Has(Homecoming.HomecomingStory.Started))
            {
                // Chapter IX: not the tutorial — the house as somebody's base
                gameObject.AddComponent<Homecoming.HomeBase>().Configure(ezraBase, nyxBase, vaelorBase, enemyPrefab, vaelorDuel, illusion, ezraDuel, ezraKnives);
                yield break;
            }
            string id = s != null && !string.IsNullOrEmpty(s.ArrivalId) ? s.ArrivalId : GameSession.ArriveChapter0;
            bool first = s != null && !s.Flags.Has(FArrived) && !Cinematics.CutsceneGallery.Testing;
            if (s != null && id == GameSession.ArriveLoad) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else GameSession.PlaceHero(HomesteadMap.Bed + new Vector3(0f, 0f, -1.3f), 180f);
            if (s != null) { s.ApplyChapterRules(); s.Arrived("The Homestead", first ? "Deep in the forest" : "Home"); }
            if (Dummy != null) Dummy.Damaged += OnDummyHit;
            if (s != null && Hero.Current != null)
            {
                var hero = Hero.Current;
                if (first)
                {
                    s.Flags.Set(FArrived, true);
                    if (s.Clock != null) s.Clock.SetTotalMinutes(System.Math.Floor(s.Clock.TotalMinutes / Survival.GameClock.MinutesPerDay) * Survival.GameClock.MinutesPerDay + 6.5 * 60.0);
                    Give(hero, TorchId, 1);   // the old torch by the door: the cellar wants it
                    StartCoroutine(WakeHungry(hero));   // he wakes hungry: breakfast means something
                }
                if (!s.Flags.Has(FOpening) && !Cinematics.CutsceneGallery.Testing) { s.Flags.Set(FOpening, true); Cinematics.HomesteadOpening.Play(); }
                else if (s.Quests.StateOf(QWake) == QuestState.Unavailable && !s.Flags.Has(FHitched)) s.StartQuest(QWake);
                CatchUpNewSteps();
                if (s.Flags.Has(FFence)) ShowFenceMended();
            }
            ready = true;
        }

        void Update()
        {
            if (!ready || S == null || Hero.Current == null || Cinematics.Cutscene.Active) return;
            var s = S; var hero = Hero.Current;
            // ---- the steps that are watched, not clicked
            if (Active(QBreakfast) && !s.Flags.Has(FAte) && breadGiven > 0 && Count(hero, BreadId) < breadGiven) Mark(FAte);
            if (Active(QCellar) && !s.Flags.Has(FTorch) && inCellar && hero.GetComponent<HeroInventory>()?.CarriedLight != null) Mark(FTorch);
            if (Active(QSpellbook))
            {
                var caster = hero.GetComponent<Skills.SkillCaster>();
                if (!s.Flags.Has(FSlotted) && caster != null && caster.GetSlot(0) != null && caster.GetSlot(0).id == "skill_fireball_1") Mark(FSlotted);
                if (!s.Flags.Has(FSharp) && AllAttributesAt(hero, GameSession.Chapter0AttributeCap)) Mark(FSharp);
            }
            if (Active(QChores) && !s.Flags.Has(FHorse) && HomesteadMap.InMeadow(hero.transform.position) && Horse != null && Vector3.Distance(hero.transform.position, Horse.position) < 4f) Mark(FHorse);
            if (Active(QSupper) && !s.Flags.Has(FFished) && (Count(hero, TroutRawId) > 0 || Count(hero, TroutCookedId) > 0)) Mark(FFished);
            // ---- a finished step hands itself in and the next one starts
            for (int i = 0; i < Order.Length; i++)
            {
                if (s.Quests.StateOf(Order[i]) != QuestState.Complete) continue;
                s.CompleteQuest(Order[i]);
                StartNext(Order[i]);
                if (Order[i] == QDeparture) StartCoroutine(Depart());
                break;
            }
            // ---- the cellar is dark: only what the torch lights (the lighting fades the sun and the ambient out down there)
            bool below = HomesteadMap.InCellar(hero.transform.position);
            DayNightLighting.Underground = Mathf.MoveTowards(DayNightLighting.Underground, below ? 1f : 0f, Time.deltaTime * 2f);
            if (below != inCellar)
            {
                inCellar = below;
                if (CellarRoof != null) CellarRoof.SetActive(!below);   // the camera looks down into it
            }
        }

        bool Active(string quest) => S != null && S.Quests.StateOf(quest) == QuestState.Active;
        QuestState State(string quest) => S != null ? S.Quests.StateOf(quest) : QuestState.Unavailable;
        void StartIfNew(string quest) { if (State(quest) == QuestState.Unavailable) S.StartQuest(quest); }

        /// <summary>What a handed-in step opens: the practice opens the day (chores + supper side by side), the last of
        /// those two brings the dusk, the wolves the bedtime; the rest simply follow each other.</summary>
        void StartNext(string done)
        {
            if (done == QPractice) { StartIfNew(QChores); StartIfNew(QSupper); return; }
            if (done == QChores || done == QSupper)
            {
                if (State(QChores) == QuestState.TurnedIn && State(QSupper) == QuestState.TurnedIn && State(QWolves) == QuestState.Unavailable && State(QBedtime) == QuestState.Unavailable)
                { S.StartQuest(QWolves); dusk.Begin(); }
                return;
            }
            if (done == QWolves) { StartIfNew(QBedtime); return; }
            int i = System.Array.IndexOf(Order, done);
            if (i >= 0 && i + 1 < Order.Length) StartIfNew(Order[i + 1]);
        }

        /// <summary>A save made before the supper and the wolves existed, or in the middle of them: pick up from there.
        /// Saves already past the chores into the old bedtime keep the old way (no supper, no wolves).</summary>
        void CatchUpNewSteps()
        {
            if (State(QBedtime) != QuestState.Unavailable) return;
            if (State(QChores) == QuestState.Active || State(QChores) == QuestState.Complete) StartIfNew(QSupper);
            if (State(QChores) == QuestState.TurnedIn && State(QSupper) == QuestState.Unavailable) StartIfNew(QSupper);
            if (Active(QWolves)) dusk.Begin();   // saved at dusk: the wolves come again
        }

        /// <summary>A tutorial step done: the flag and the quest objective both.</summary>
        public void Mark(string flag)
        {
            var s = S; if (s == null || s.Flags.Has(flag)) return;
            s.Flags.Set(flag, true);
            s.Quests.OnKeyEvent(ObjectiveKind.Flag, flag);
        }

        static bool AllAttributesAt(Hero hero, int value)
        {
            for (int i = 0; i < Stats.StatInfo.AttributeCount; i++) if (hero.Stats.BaseAttribute((Stats.Stat)i) < value - 0.01f) return false;
            return true;
        }

        void OnDummyHit(DamageResult r, DamageInfo info)
        {
            if (!Active(QPractice)) return;
            if (info.type == DamageType.Physical) Mark(FHit);
            else if (S != null && S.Flags.Has(FHit)) Mark(FCast);
        }

        // ---------------------------------------------------------------- the things

        public void Use(string id, Hero hero, HomesteadThing thing)
        {
            var s = S; if (s == null) return;
            switch (id)
            {
                case "bed":
                    if (Active(QWake)) { Mark(FWoke); UIMessageEvent.Show("Up. The same ceiling as every morning. Breakfast first — the pantry's by the stove."); }
                    else if (Active(QBedtime))
                    {
                        float hrs = ((7f - (s.Clock != null ? s.Clock.Hour : 22f)) + 24f) % 24f; if (hrs < 4f) hrs += 24f;   // until seven in the morning
                        if (hero.GetComponent<Survival.HeroRest>() is Survival.HeroRest r && r.SleepAtHome(hrs)) StartCoroutine(AfterSleep());
                    }
                    else UIMessageEvent.Show("Not now. There's a day to get through first.");
                    break;
                case "pantry":
                    if (breadGiven == 0 || Count(hero, BreadId) == 0) { Give(hero, BreadId, 2); breadGiven = Count(hero, BreadId); UIMessageEvent.Show("Yesterday's bread. Eat it from your bag (I), then the day can start."); }
                    else UIMessageEvent.Show("You've taken what there was. Eat it from your bag (I).");
                    break;
                case "hatch":
                    if (!Active(QCellar) && s.Quests.StateOf(QCellar) == QuestState.Unavailable) { UIMessageEvent.Show("The cellar. Breakfast first."); break; }
                    GameSession.PlaceHero(HomesteadMap.CellarLadder + Vector3.forward * 0.8f, 0f);
                    if (hero.GetComponent<HeroInventory>()?.CarriedLight == null) UIMessageEvent.Show("Pitch black down here. The torch is in your bag (I): equip it.");
                    break;
                case "ladder":
                    GameSession.PlaceHero(HomesteadMap.Hatch + new Vector3(1.2f, 0f, 0f), 90f);
                    break;
                case "chest":
                    if (!s.Flags.Has(FChest))
                    {
                        if (hero.GetComponent<HeroInventory>()?.CarriedLight == null) { UIMessageEvent.Show("Too dark to see the lock. Equip the torch first (I)."); break; }
                        Give(hero, FireballBookId, 1); Give(hero, LightningBookId, 1); Mark(FChest);
                        UIMessageEvent.Show("Two old spellbooks under the dust. Read them from your bag (I), then open the spellbook (K) and put Fireball on Q.");
                    }
                    else UIMessageEvent.Show("Empty now, but for the dust.");
                    break;
                case "harness":
                    if (!s.Flags.Has(FHarness)) { Give(hero, HarnessId, 1); Mark(FHarness); UIMessageEvent.Show("The horse's harness, oiled last winter. The cart will want it."); }
                    else UIMessageEvent.Show("The peg's empty; the harness is in your bag.");
                    break;
                case "apples":
                    if (!s.Flags.Has(FApples)) { Give(hero, AppleId, 4); Mark(FApples); UIMessageEvent.Show("Four good apples. Food for the road."); }
                    else UIMessageEvent.Show("Nothing ripe left within reach.");
                    break;
                case "fence":
                    if (!s.Flags.Has(FFence))
                    {
                        s.Flags.Set(FFence, true); ShowFenceMended();
                        UIMessageEvent.Show("You knock the post straight and nail the rail back on. It'll hold another winter — not that you'll see it.");
                    }
                    else UIMessageEvent.Show("The fence stands. Good enough.");
                    break;
                case "woodpile":
                    if (!s.Flags.Has(FWood))
                    {
                        if (hero.Stamina.Current < 25f) { UIMessageEvent.Show("Too winded to swing an axe. Catch your breath first."); break; }
                        hero.Stamina.Spend(25f); s.Flags.Set(FWood, true);
                        UIMessageEvent.Show("You split the last of the logs and stack them under the eaves. Whoever comes after you won't freeze.");
                    }
                    else UIMessageEvent.Show("Split and stacked. Nothing left to do there.");
                    break;
                case "berries":
                    if (!s.Flags.Has(FBerries)) { Give(hero, BerriesId, 6); s.Flags.Set(FBerries, true); UIMessageEvent.Show("A handful of blackberries the birds missed. Eat them from your bag (I) when you're peckish."); }
                    else UIMessageEvent.Show("Picked clean. The birds will have the rest.");
                    break;
                case "horse":
                    if (Active(QDeparture) && s.Flags.Has(FCalled) && !s.Flags.Has(FHitched))
                    {
                        if (Count(hero, HarnessId) == 0) { UIMessageEvent.Show("You need the harness from the stable."); break; }
                        Take(hero, HarnessId, 1); Mark(FHitched);
                        UIMessageEvent.Show("Harnessed. Lead her to the cart and climb in.");
                    }
                    else { Mark(FHorse); UIMessageEvent.Show("She noses your pocket for an apple. Same as every morning."); }
                    break;
                case "pier":
                    if (Active(QSupper) || s.Flags.Has(FFished)) PierSpot().Interact(hero);
                    else UIMessageEvent.Show("The pier. The fish are out there somewhere — later, there's the morning to get through.");
                    break;
                case "cart":
                    UIMessageEvent.Show("The old cart. It hasn't been further than the pond in years.");
                    break;
                case "dummy":
                    UIMessageEvent.Show("Click it to swing at it; Q casts at it once you've a spell there.");
                    break;
                default:
                    if (thing != null && !string.IsNullOrEmpty(thing.label)) UIMessageEvent.Show(thing.label);
                    break;
            }
        }

        /// <summary>The whistle item used from the bag (HeroInventory calls this for item_horse_whistle).</summary>
        public static bool Whistle(Hero hero)
        {
            var m = Current; var s = GameSession.Current;
            if (m == null || s == null) return false;
            if (!m.Active(QDeparture)) { UIMessageEvent.Show("She looks up from the grass and goes back to it."); return true; }
            if (!HomesteadMap.InMeadow(hero.transform.position) && Vector3.Distance(hero.transform.position, HomesteadMap.MeadowGate) > 12f) { UIMessageEvent.Show("Closer to the meadow — she won't hear that from here."); return true; }
            m.Mark(FCalled);
            if (m.Horse != null) m.StartCoroutine(m.HorseComes(hero.transform.position));
            UIMessageEvent.Show("Her ears go up — and here she comes.");
            return true;
        }

        /// <summary>The mended fence section: the straight piece shows, the broken one goes.</summary>
        void ShowFenceMended()
        {
            var chore = GameObject.Find("Chore Fence");
            if (chore == null) return;
            var mended = chore.transform.Find("Fence Mended"); var broken = chore.transform.Find("Fence Broken");
            if (mended != null) mended.gameObject.SetActive(true);
            if (broken != null) broken.gameObject.SetActive(false);
        }

        IEnumerator HorseComes(Vector3 to)
        {
            var h = Horse; Vector3 from = h.position; Vector3 stop = to + (from - to).normalized * 2.2f; stop.y = from.y;
            float secs = Mathf.Max(1.5f, Vector3.Distance(from, stop) / 3.2f);
            h.rotation = Quaternion.LookRotation(stop - from);
            for (float t = 0f; t < 1f && h != null; t += Time.deltaTime / secs) { h.position = Vector3.Lerp(from, stop, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Abs(Mathf.Sin(t * secs * 6f)) * 0.08f; yield return null; }
            if (h != null) h.position = stop;
        }

        /// <summary>(after the hero's own Start has filled the needs)</summary>
        IEnumerator WakeHungry(Hero hero)
        {
            yield return new WaitForSeconds(1f);
            var sv = hero != null ? hero.GetComponent<Survival.HeroSurvival>() : null; if (sv != null) sv.Needs.SetSatiety(0.45f);
        }

        IEnumerator AfterSleep()
        {
            while (Hero.Current != null && Hero.Current.GetComponent<Survival.HeroRest>().IsBusy) yield return null;
            Mark(FSlept);
            UIMessageEvent.Show("Morning. The whistle's on the nail by the door — call her from the meadow, and fetch the cart.", new Color(0.95f, 0.85f, 0.55f));
            Give(Hero.Current, WhistleId, 1);
        }

        IEnumerator Depart()
        {
            ready = false;
            yield return null;
            Cinematics.HomesteadDeparture.Play();
        }

        // ---------------------------------------------------------------- items

        static ItemDefinition Item(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;
        static int Count(Hero hero, string id) { var d = Item(id); var inv = hero.GetComponent<HeroInventory>(); return d != null && inv != null ? inv.CountOf(d) : 0; }
        static void Give(Hero hero, string id, int n) { var d = Item(id); var inv = hero.GetComponent<HeroInventory>(); if (d != null && inv != null) inv.Add(new ItemInstance(d, n)); }
        static void Take(Hero hero, string id, int n) { var d = Item(id); var inv = hero.GetComponent<HeroInventory>(); if (d != null && inv != null) inv.RemoveItems(d, n); }
    }
}
