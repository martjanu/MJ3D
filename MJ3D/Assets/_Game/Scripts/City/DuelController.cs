using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.City
{
    /// <summary>
    /// Runs one Chapter V duel (ashvale-chapter5-story.md): the preparation stage (change skills and gear, read about
    /// the opponent, "Enter the arena"), then the fight. No one dies — at 1 HP a fighter yields: the opponent's yield wins
    /// it, the hero's sends them back to the preparation stage at full health to try again. No inventory during the
    /// fight (no potions, no food). Saving waits until it's over. Created by <see cref="Begin"/>, gone when done.
    /// </summary>
    public class DuelController : MonoBehaviour
    {
        public static DuelController Current { get; private set; }
        public static bool Active => Current != null;
        /// <summary>The fight itself is on (not the preparation stage).</summary>
        public static bool Fighting => Current != null && Current.opponent != null;

        DuelSpec spec;
        System.Action<bool> done;
        AI.EnemyAI opponent;
        Canvas canvas;
        GameObject prep;
        Text prepNote;
        int tries;
        bool over, heroYielded, opponentYielded;
        Combat.Damageable heroBody;
        bool fadeWasOnlyMarked;
        ArenaCrowd crowd;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>Start a duel: the preparation stage first. <paramref name="onDone"/> gets true for a win, false if the
        /// hero walks away from it.</summary>
        public static void Begin(DuelSpec spec, System.Action<bool> onDone = null)
        {
            if (Active || spec == null || Hero.Current == null) return;
            var go = new GameObject("Duel: " + spec.opponentName);
            var d = go.AddComponent<DuelController>();
            d.spec = spec; d.done = onDone;
            Current = d;
            if (!string.IsNullOrEmpty(spec.crowdFavourite)) d.crowd = ArenaCrowd.Create(go.transform, spec);
            d.ShowPreparation(null);
        }

        /// <summary>A short line from the opponent, over the HUD.</summary>
        public static void Say(string line)
        {
            if (Current != null && !string.IsNullOrEmpty(line)) UIMessageEvent.Show(Current.spec.opponentName + ": \"" + line + "\"", new Color(1f, 0.85f, 0.6f));
        }

        // ---------------------------------------------------------------- the preparation stage

        void ShowPreparation(string afterLoss)
        {
            var hero = Hero.Current;
            PlaceFighters(hero, null);
            hero.RestoreAll();
            if (hero.Status != null) hero.Status.ClearAll();   // no poison carried back from the last try
            HeroInventory.ItemsLocked = false;   // gear and skills can change here
            hero.Damageable.HealthFloor = 1f;
            GameInput.GameplayBlocked = true;
            UI.BossBar.ScriptedOn = false;
            if (canvas == null) BuildPanel();
            ShowWho();
            prep.SetActive(true);
            prepNote.text = afterLoss ?? "";
        }

        void BuildPanel()
        {
            canvas = MenuStyle.CreateCanvas("Duel Preparation", 60, transform);
            prep = UIFactory.Image("Panel", canvas.transform, new Color(0.03f, 0.03f, 0.05f, 0.88f), true).gameObject;
            var r = (RectTransform)prep.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(620f, 430f);
            MenuStyle.Frame(r, 0.6f);
            const float W = 620f;
            var title = MenuStyle.Label("Title", prep.transform, MenuStyle.Spaced(spec.title.ToUpperInvariant()), MenuStyle.Display, 24, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(title, 0f, 22f, W, 34f);
            who = MenuStyle.Label("Who", prep.transform, "", MenuStyle.BodyItalic, 17, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(who, 0f, 58f, W, 24f);
            MenuStyle.Ornament(prep.transform, W / 2f - 110f, 88f, 220f, MenuStyle.GoldLine);
            hint = MenuStyle.Label("Hint", prep.transform, "", MenuStyle.Body, 16, MenuStyle.TextBody, TextAnchor.UpperLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap; MenuStyle.At(hint, 40f, 104f, W - 80f, 130f);
            var rules = MenuStyle.Label("Rules", prep.transform, "No potions, no food: skills only. At 1 HP a fighter yields — if it's you, you're back here to try again.\nChange your skills (K) and gear (I) now.", MenuStyle.BodyItalic, 15, MenuStyle.TextMuted, TextAnchor.UpperLeft);
            rules.horizontalOverflow = HorizontalWrapMode.Wrap; MenuStyle.At(rules, 40f, 240f, W - 80f, 60f);
            prepNote = MenuStyle.Label("Note", prep.transform, "", MenuStyle.BodyItalic, 16, MenuStyle.Danger, TextAnchor.MiddleCenter);
            MenuStyle.At(prepNote, 0f, 300f, W, 26f);
            MenuStyle.MenuItem(prep.transform, "Enter the arena", 40f, 340f, 300f, Fight, 20, 44f);
            MenuStyle.MenuItem(prep.transform, "Not now", 380f, 340f, 200f, () => End(false), 18, 44f);
        }

        // ---------------------------------------------------------------- the fight

        bool introShown;
        Text who, hint;

        /// <summary>Who it is and how they fight. A Ruler's Day bout with an intro keeps its secret until the opponent walks
        /// out (the user, 2026-10-28: "I don't know which opponent I will face... I see when he is coming"); after that,
        /// on a retry, the card says who it was.</summary>
        void ShowWho()
        {
            bool secret = spec.intro && !introShown;
            who.text = secret ? "Your opponent  ·  not yet named  ·  " + spec.place : spec.opponentName + "  ·  rank " + spec.rank + "  ·  " + spec.place;
            hint.text = secret ? "The herald names your opponent when you walk out onto the sand.\nWhoever it is has come this far on Ruler's Day: expect a hard fight, and watch for the warning rings on the sand." : spec.hint;
        }

        /// <summary>"Enter the arena": the herald's intro first (Ruler's Day, the first try only), then the fight.</summary>
        void Fight()
        {
            if (spec.intro && !introShown && Definition() != null)
            {
                introShown = true;
                prep.SetActive(false);
                var look = Definition().visualPrefab;
                Spots(out var heroAt, out var oppAt);
                Cinematics.OpponentIntroCutscene.Play(spec, look != null ? look.name : "V5_warrior_m", heroAt, oppAt, spec.center, () => { if (this != null) FightNow(); });
                return;
            }
            FightNow();
        }

        void FightNow()
        {
            var hero = Hero.Current; if (hero == null) { End(false); return; }
            var def = Definition(); var prefab = EnemyPrefab();
            if (def == null || prefab == null) { Debug.LogError("[Duel] Missing enemy definition '" + spec.definitionId + "' or the enemy prefab on VellmarkManager."); End(false); return; }
            prep.SetActive(false);
            tries++;
            // the opponent's numbers follow the hero (a copy of the definition, never the asset)
            var d = Object.Instantiate(def);
            d.maxHealth = hero.Damageable.Health.Max * spec.healthVsHero;
            d.attackDamage = hero.Damageable.Health.Max * spec.damageVsHero;
            d.xp = 0; d.lootTable = null; d.relentless = true; d.aggroRange = 40f; d.leashRange = 80f;
            Vector3 heroAt, oppAt; Spots(out heroAt, out oppAt);
            opponent = Dungeon.EnemyFactory.Spawn(prefab, d, oppAt, Yaw(oppAt, heroAt), transform, transform);
            opponent.Damageable.HealthFloor = 1f;
            // a yield is latched on the blow that reaches the floor: health regeneration would lift it off 1 HP again
            heroYielded = opponentYielded = false;
            heroBody = hero.Damageable;
            heroBody.Damaged += OnHeroDamaged;
            opponent.Damageable.Damaged += OnOpponentDamaged;
            if (spec.skills != null) opponent.gameObject.AddComponent(spec.skills);
            var dodge = opponent.gameObject.AddComponent<DuelDodge>(); dodge.baseChance = spec.dodgeChance;
            opponent.Notice(false);
            PlaceFighters(hero, null);
            hero.RestoreAll();
            HeroInventory.ItemsLocked = true;
            if (crowd != null) crowd.Watch(heroBody, opponent.Damageable);
            GameInput.GameplayBlocked = false;
            UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedLabel = spec.opponentName; UI.BossBar.ScriptedValue = 1f;
            // the city keeps its walls solid; in a duel the arena's walls must ghost or they hide the opponent at the edge
            fadeWasOnlyMarked = OcclusionFader.OnlyMarked; OcclusionFader.OnlyMarked = false;
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Boss;
            Say(tries == 1 ? spec.startLine : "Back for more? Good.");
            // started from the herald's intro, the intro's own ending runs after this and puts back what it found (input
            // held by the preparation stage, no music): the hero stood still till Esc (the user, 2026-11-06)
            if (Cinematics.Cutscene.Active) StartCoroutine(AfterTheIntro());
        }

        IEnumerator AfterTheIntro()
        {
            while (Cinematics.Cutscene.Active) yield return null;
            yield return null;
            if (opponent == null || over) yield break;
            GameInput.GameplayBlocked = false;
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Boss;
        }

        void Update()
        {
            if (opponent == null || over) return;
            var hero = Hero.Current;
            UI.BossBar.ScriptedValue = opponent.Damageable.Health.Ratio;
            if (heroYielded || (hero != null && AtFloor(hero.Damageable))) StartCoroutine(Lost());
            else if (opponentYielded || AtFloor(opponent.Damageable) || (spec.stopAtRatio > 0f && opponent.Damageable.Health.Ratio <= spec.stopAtRatio)) StartCoroutine(Won());
        }

        static bool AtFloor(Combat.Damageable d) => d.Health.Current <= d.HealthFloor + 0.01f;
        void OnHeroDamaged(Combat.DamageResult r, Combat.DamageInfo i) { if (heroBody != null && AtFloor(heroBody)) heroYielded = true; }
        void OnOpponentDamaged(Combat.DamageResult r, Combat.DamageInfo i) { if (opponent != null && AtFloor(opponent.Damageable)) opponentYielded = true; }

        void Unhook()
        {
            if (heroBody != null) heroBody.Damaged -= OnHeroDamaged;
            if (opponent != null) opponent.Damageable.Damaged -= OnOpponentDamaged;
            heroBody = null;
        }

        IEnumerator Lost()
        {
            over = true;
            Say(spec.winLine);
            GameInput.GameplayBlocked = true;
            yield return new WaitForSeconds(1.8f);
            ClearOpponent();
            over = false;
            ShowPreparation("You yield. Catch your breath — change your skills and try again.");
        }

        IEnumerator Won()
        {
            over = true;
            opponent.enabled = false;   // she kneels: the brain stops, and so do her skills (no Second Wind after the yield)
            foreach (var set in opponent.GetComponents<AI.EnemySkillSet>()) { set.StopAllCoroutines(); set.enabled = false; }
            if (opponent.TryGetComponent(out UnityEngine.AI.NavMeshAgent ag) && ag.isOnNavMesh) ag.ResetPath();
            Say(spec.yieldLine);
            GameInput.GameplayBlocked = true;
            yield return new WaitForSeconds(2.5f);
            var s = World.GameSession.Current;
            if (s != null && !string.IsNullOrEmpty(spec.winFlag)) s.Flags.Set(spec.winFlag, true);
            End(true);
        }

        void ClearOpponent()
        {
            Unhook();
            heroYielded = opponentYielded = false;
            if (opponent != null) { Destroy(opponent.gameObject); OcclusionFader.OnlyMarked = fadeWasOnlyMarked; }
            opponent = null;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
        }

        void End(bool won)
        {
            ClearOpponent();
            var hero = Hero.Current;
            if (hero != null) { hero.Damageable.HealthFloor = 0f; if (hero.Status != null) hero.Status.ClearAll(); if (won) hero.RestoreAll(); }
            HeroInventory.ItemsLocked = false;
            GameInput.GameplayBlocked = false;
            var cb = done; done = null;
            Destroy(gameObject);
            cb?.Invoke(won);
        }

        void OnDestroy()
        {
            Unhook();
            if (Current != this) return;
            Current = null;
            HeroInventory.ItemsLocked = false;
            UI.BossBar.ScriptedOn = false;
            if (opponent != null) Audio.AudioDirector.MusicOverride = null;
            var hero = Hero.Current; if (hero != null) hero.Damageable.HealthFloor = 0f;
        }

        // ---------------------------------------------------------------- places and parts

        void Spots(out Vector3 heroAt, out Vector3 oppAt)
        {
            Vector3 c = spec.center;
            heroAt = Ground(c + new Vector3(0f, 0f, -spec.startGap / 2f));
            oppAt = Ground(c + new Vector3(0f, 0f, spec.startGap / 2f));
        }

        void PlaceFighters(Hero hero, Transform _)
        {
            Spots(out var heroAt, out var oppAt);
            World.GameSession.PlaceHero(heroAt, Yaw(heroAt, oppAt));
        }

        static Vector3 Ground(Vector3 p) => UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up * 2f, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
        static float Yaw(Vector3 from, Vector3 to) { var d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        AI.EnemyDefinition Definition()
        {
            var vm = VellmarkManager.Current;
            if (vm == null || vm.duelists == null) return null;
            foreach (var d in vm.duelists) if (d != null && d.id == spec.definitionId) return d;
            return null;
        }

        static AI.EnemyAI EnemyPrefab() => VellmarkManager.Current != null ? VellmarkManager.Current.enemyPrefab : null;
    }
}
