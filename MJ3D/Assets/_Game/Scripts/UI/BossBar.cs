using Ashvale.AI;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>Wide boss health bar at the top of the screen while the queen is awake, with her name and phase.</summary>
    public class BossBar : MonoBehaviour
    {
        UIBar bar;
        Text name_;
        SpiderQueen boss;
        int shownPhase;

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            var root = hud.Canvas.transform;
            bar = new UIBar("Boss", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(760f, 26f), new Color(0.55f, 0.12f, 0.35f), "", 16);
            name_ = UIFactory.Text("Boss Name", root, "", 26, new Color(1f, 0.85f, 0.9f));
            var nr = name_.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 1f); nr.pivot = new Vector2(0.5f, 1f);
            nr.anchoredPosition = new Vector2(0f, -36f); nr.sizeDelta = new Vector2(800f, 34f);
            bar.SetVisible(false);
            name_.enabled = false;
        }

        void OnEnable() => EventBus.Subscribe<BossEvent>(OnBoss);
        void OnDisable() => EventBus.Unsubscribe<BossEvent>(OnBoss);

        void OnBoss(BossEvent e)
        {
            if (e.what == "wake") { boss = e.boss; shownPhase = 0; }
            if (e.what == "dead" || e.what == "gone") boss = null;
        }

        /// <summary>Expedition bosses (Mummy Priest, Giant Snake) are plain enemies: the bar shows while you're close.</summary>
        public static AI.EnemyAI Expedition;
        /// <summary>The Chapter II sandworm (a custom boss, not an EnemyAI).</summary>
        public static Desert.Sandworm Custom;
        /// <summary>A scripted bar (the Kittiwake holding together under the kraken): label and 0..1 set by the fight.</summary>
        public static bool ScriptedOn;
        public static float ScriptedValue;
        public static string ScriptedLabel = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Expedition = null; Custom = null; ScriptedOn = false; }

        void Update()
        {
            if (bar == null) return;
            var hero = Player.Hero.Current;
            if (ScriptedOn && !Cinematics.Cutscene.Active)
            {
                bar.SetVisible(true); name_.enabled = true;
                bar.Set(ScriptedValue * 100f, 100f);
                if (name_.text != ScriptedLabel) name_.text = ScriptedLabel;
                return;
            }
            if (boss == null && Custom != null)
            {
                bool alive = Custom.Damageable.IsAlive;
                bar.SetVisible(alive); name_.enabled = alive;
                if (alive)
                {
                    bar.Set(Custom.Damageable.Health.Current, Custom.Damageable.Health.Max);
                    string wormLabel = Desert.Sandworm.DisplayName + "  ·  " + Custom.PhaseLabel + (Custom.Surfaced ? "" : " · under the sand");
                    if (name_.text != wormLabel) name_.text = wormLabel;
                }
                return;
            }
            if (boss == null && Expedition != null && hero != null)
            {
                bool near = !Expedition.IsDead && Vector3.Distance(Expedition.transform.position, hero.transform.position) < 16f;
                bar.SetVisible(near); name_.enabled = near;
                if (near)
                {
                    bar.Set(Expedition.Damageable.Health.Current, Expedition.Damageable.Health.Max);
                    if (name_.text != Expedition.Definition.displayName) name_.text = Expedition.Definition.displayName;
                }
                return;
            }
            bool show = boss != null && boss.IsAwake;
            bar.SetVisible(show);
            name_.enabled = show;
            if (!show) return;
            bar.Set(boss.Damageable.Health.Current, boss.Damageable.Health.Max);
            string label = boss.Definition.displayName + "  ·  " + boss.PhaseLabel;
            if (name_.text != label) name_.text = label;
        }
    }
}
