using System.Collections;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Test scenes (Scenes/Tests/Chapter N/Test - ...): open one and press Play and you're dropped straight into a
    /// boss fight (or the siege of Sunwell) with a hero of the chosen level, every spell on the bar and a stack of
    /// potions. A small panel (top left) restarts the fight, toggles god mode, heals, levels up/down and quits.
    /// Dying just puts you back on your feet. Nothing is ever saved, and story consequences are suppressed like in
    /// the cutscene gallery.
    /// </summary>
    public class BossTest : MonoBehaviour
    {
        public enum Fight { SpiderQueen, MummyPriest, GiantSnake, SunwellSiege }

        public Fight fight = Fight.MummyPriest;
        [Range(1, 40)] public int heroLevel = 20;
        public bool godMode;

        public static bool Active { get; private set; }
        static BossTest instance;
        bool staging;
        string status = "";
        float diedAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; instance = null; }

        static readonly string[] Spells = { "skill_fireball_2", "skill_frost_lance", "skill_life_drain", "skill_meteor" };

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Active = true;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (instance == this) { instance = null; Active = false; } }

        IEnumerator Start()
        {
            for (int i = 0; i < 30 && GameSession.Current == null; i++) yield return null;
            if (GameSession.Current == null) GameSession.CreateRig();
            yield return null;
            yield return Stage();
        }

        // ---------------- staging ----------------

        IEnumerator Stage()
        {
            staging = true;
            status = "Loading " + Name(fight) + "...";
            var s = GameSession.Current;
            if (s == null) { status = "No game session."; staging = false; yield break; }
            while (s.IsTraveling) yield return null;
            if (Desert.VillageSiege.Current != null) Destroy(Desert.VillageSiege.Current.gameObject);
            GameInput.GameplayBlocked = false;
            switch (fight)
            {
                case Fight.SpiderQueen:
                    s.Flags.Set(Dialogue.StoryFlags.Registered, true);
                    yield return Go(GameSession.DungeonScene, GameSession.ArriveDungeonTop);
                    yield return Floor(DungeonManager.BossFloorNumber);
                    PrepareHero(true);
                    var q = SpiderQueen.Current;
                    if (q != null) Face(q.transform.position, 13f);
                    break;
                case Fight.MummyPriest:
                    s.Flags.Set("temple_cleared", false); s.Flags.Set(GameSession.TempleBossV2, true);
                    s.Flags.Set("ch2_arrived", true); s.Flags.Set(Desert.SandwormFight.DoneFlag, true);
                    yield return Go("Temple", "expedition");
                    yield return Floor(-1);
                    PrepareHero(false);
                    FaceBoss();
                    break;
                case Fight.GiantSnake:
                    s.Flags.Set("canyon_cleared", false); s.Flags.Set(GameSession.CanyonRopeFlag, true);
                    s.Flags.Set("ch2_arrived", true); s.Flags.Set(Desert.SandwormFight.DoneFlag, true);
                    yield return Go("Canyon", "expedition");
                    yield return Floor(-1);
                    PrepareHero(false);
                    FaceBoss();
                    break;
                case Fight.SunwellSiege:
                    s.Flags.Set("ch2_arrived", true); s.Flags.Set("poi_village", true); s.Flags.Set(Desert.SandwormFight.DoneFlag, true);
                    s.Flags.Set(Desert.Chapter2Story.SiegeDone, false);
                    yield return Go(GameSession.DesertScene, "gallery_desert");
                    PrepareHero(false);
                    DesertOutfit();   // the stand is always fought in the crossing outfit (it can't be changed during it)
                    Desert.VillageSiege.Begin();
                    break;
            }
            status = "";
            staging = false;
        }

        IEnumerator Go(string scene, string arrival)
        {
            var s = GameSession.Current;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene && !s.IsTraveling && fight != Fight.SunwellSiege && DungeonManager.Current != null)
                yield break;   // already here (restart): the floor reload below resets the fight
            s.Travel(scene, arrival);
            yield return null;
            while (s.IsTraveling || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != scene) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
        }

        /// <summary>Straight to a floor (-1 = the last one, the boss's).</summary>
        IEnumerator Floor(int floor)
        {
            var dm = DungeonManager.Current;
            for (float t = 0f; t < 10f && (dm == null || dm.IsLoading || dm.CurrentFloor < 1); t += Time.unscaledDeltaTime) { dm = DungeonManager.Current; yield return null; }
            if (dm == null) { status = "The dungeon didn't load."; yield break; }
            if (floor < 0) floor = dm.LastFloor;
            if (dm.State != null) { var diff = dm.State.Floor(floor); diff.cleared = false; diff.killed.Clear(); }   // the boss is back for every try
            var enter = typeof(DungeonManager).GetMethod("EnterFloor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            yield return dm.StartCoroutine((IEnumerator)enter.Invoke(dm, new object[] { floor, true, true }));
            yield return new WaitForSecondsRealtime(0.5f);
        }

        void FaceBoss()
        {
            var boss = UI.BossBar.Expedition;
            if (boss != null) Face(boss.transform.position, 14f);
            else status = "No boss on this floor (already killed?).";
        }

        /// <summary>Stand the hero <paramref name="dist"/> m from the boss, facing it.</summary>
        void Face(Vector3 boss, float dist)
        {
            var hero = Hero.Current;
            if (hero == null) return;
            Vector3 from = hero.transform.position - boss; from.y = 0f;
            if (from.sqrMagnitude < 1f) from = Vector3.back;
            Vector3 at = boss + from.normalized * dist;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            Vector3 look = boss - at;
            GameSession.PlaceHero(at, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
        }

        float nextCull;

        /// <summary>The Giant Snake and the Mummy Priest are fought alone: every other monster on their floor is
        /// cleared away (and kept away).</summary>
        void Update()
        {
            if ((fight != Fight.GiantSnake && fight != Fight.MummyPriest) || staging || Time.unscaledTime < nextCull) return;
            nextCull = Time.unscaledTime + 0.5f;
            var boss = UI.BossBar.Expedition;
            if (boss == null) return;
            for (int i = AI.EnemyAI.All.Count - 1; i >= 0; i--)
            {
                var e = AI.EnemyAI.All[i];
                if (e != null && e != boss) Destroy(e.gameObject);
            }
        }

        // ---------------- the hero ----------------

        void PrepareHero(bool rune)
        {
            var hero = Hero.Current;
            if (hero == null) return;
            if (!hero.IsAlive) hero.Revive(hero.transform.position);
            SetLevel(hero, heroLevel);
            var inv = hero.GetComponent<HeroInventory>();
            if (Services.TryGet(out GameDatabase db) && inv != null)
            {
                Give(inv, db, "item_minor_health_potion", 10);
                Give(inv, db, "item_minor_mana_potion", 10);
                if (rune) Give(inv, db, SpiderQueen.RuneItemId, 1);
                var caster = hero.GetComponent<Skills.SkillCaster>();
                if (caster != null)
                    for (int i = 0; i < Spells.Length && i < Skills.SkillCaster.SlotCount; i++)
                    {
                        var sk = db.FindSkill(Spells[i]);
                        if (sk == null) continue;
                        caster.Learn(sk);
                        caster.SetSlot(i, sk);
                    }
            }
            hero.Damageable.Invulnerable = godMode;
            hero.RestoreAll();
        }

        /// <summary>Put the whole desert outfit on (sun hat, goggles, robe, wool wrap, fur-lined boots).</summary>
        static void DesertOutfit()
        {
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            foreach (var id in new[] { "item_sun_hat", "item_sand_goggles", "item_desert_robe", "item_wool_wrap", "item_furlined_boots" })
            {
                var d = db.FindItem(id);
                if (d == null) continue;
                bool on = false;
                for (int i = 0; i < Equipment.SlotCount; i++) { var g = inv.Gear[(WornSlot)i]; if (g != null && g.Definition == d) on = true; }
                if (!on) inv.WearNow(d);
            }
        }

        static void Give(HeroInventory inv, GameDatabase db, string id, int count)
        {
            var d = db.FindItem(id);
            if (d == null) return;
            int have = 0;
            foreach (var it in inv.AllItems()) if (it.Definition == d) have += it.Count;
            if (have < count) inv.Add(new ItemInstance(d, count - have));
        }

        /// <summary>A hero of that level with sensible attributes (a spellsword: some of everything, a lot of Int and Vit).</summary>
        static void SetLevel(Hero hero, int level)
        {
            float l = level - 1;
            var attrs = new float[StatInfo.AttributeCount];
            attrs[(int)Stat.Strength] = 5f + l * 0.6f;
            attrs[(int)Stat.Dexterity] = 5f + l * 0.5f;
            attrs[(int)Stat.Intelligence] = 5f + l * 0.9f;
            attrs[(int)Stat.Vitality] = 5f + l * 0.7f;
            attrs[(int)Stat.Endurance] = 5f + l * 0.3f;
            attrs[(int)Stat.Charisma] = 5f;
            hero.Stats.SetState(level, 0, 0, attrs);
            hero.RestoreAll();
        }

        /// <summary>Called by the session when the hero dies: back on your feet where you fell.</summary>
        public static bool HandleDeath()
        {
            if (!Active || instance == null) return false;
            var hero = Hero.Current;
            if (hero == null) return false;
            instance.StartCoroutine(instance.ReviveSoon(hero));
            return true;
        }

        IEnumerator ReviveSoon(Hero hero)
        {
            diedAt = Time.unscaledTime;
            status = "You died. Back on your feet in 2 s...";
            yield return new WaitForSecondsRealtime(2f);
            if (hero != null) { hero.Revive(hero.transform.position); hero.RestoreAll(); }
            status = "";
        }

        // ---------------- the panel ----------------

        static string Name(Fight f)
        {
            switch (f)
            {
                case Fight.SpiderQueen: return "Spider Queen";
                case Fight.MummyPriest: return "Mummy Priest";
                case Fight.GiantSnake: return "Giant Snake";
                default: return "Sunwell siege";
            }
        }

        GUIStyle box, label, button;

        void OnGUI()
        {
            if (Cutscene.Active || UI.StoryScreen.IsOpen) return;
            if (box == null)
            {
                box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13 };
                label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
                label.normal.textColor = new Color(1f, 0.9f, 0.7f);
                button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            }
            float x = 12f, y = 150f, w = 210f;
            GUI.Box(new Rect(x, y, w, 236f), "", box);
            GUI.Label(new Rect(x + 8f, y + 6f, w - 16f, 20f), "TEST · " + Name(fight).ToUpperInvariant(), label);
            var hero = Hero.Current;
            GUI.Label(new Rect(x + 8f, y + 26f, w - 16f, 20f), "Hero level " + (hero != null ? hero.Stats.Level : 0) + (godMode ? "   (god mode)" : ""), label);
            GUI.enabled = !staging;
            if (GUI.Button(new Rect(x + 8f, y + 50f, w - 16f, 26f), "Restart fight", button)) StartCoroutine(Stage());
            if (GUI.Button(new Rect(x + 8f, y + 80f, w - 16f, 26f), godMode ? "God mode: ON" : "God mode: off", button))
            {
                godMode = !godMode;
                if (hero != null) hero.Damageable.Invulnerable = godMode;
            }
            if (GUI.Button(new Rect(x + 8f, y + 110f, w - 16f, 26f), "Full heal + mana", button) && hero != null) hero.RestoreAll();
            if (GUI.Button(new Rect(x + 8f, y + 140f, (w - 20f) / 2f, 26f), "Level -5", button) && hero != null) { heroLevel = Mathf.Max(1, heroLevel - 5); SetLevel(hero, heroLevel); }
            if (GUI.Button(new Rect(x + 12f + (w - 20f) / 2f, y + 140f, (w - 20f) / 2f, 26f), "Level +5", button) && hero != null) { heroLevel = Mathf.Min(40, heroLevel + 5); SetLevel(hero, heroLevel); }
            if (GUI.Button(new Rect(x + 8f, y + 170f, w - 16f, 26f), "Quit to title", button))
            {
                Active = false;
                var s = GameSession.Current;
                Destroy(gameObject);
                if (s != null) s.QuitToTitle();
            }
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(status)) GUI.Label(new Rect(x + 8f, y + 202f, w - 16f, 34f), status, label);
        }
    }
}
