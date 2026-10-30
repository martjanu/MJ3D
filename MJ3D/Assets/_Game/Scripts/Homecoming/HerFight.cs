using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Her fight at Ashvale's south gate (Chapter IX, build plan step 8): after the army breaks she stands in the way
    /// (<see cref="Cinematics.InTheWayScene"/>) — the government's battle mage, plain spells first and then her chain
    /// magic (<see cref="HerSkills"/>). Vaelor fights beside the hero. Her death: <see cref="Cinematics.HerDeathScene"/>,
    /// then the invitation. Dying: her fight starts over from her scene, not the whole assault.
    /// </summary>
    public class HerFight : MonoBehaviour
    {
        public static HerFight Current { get; private set; }
        public static bool InProgress => Current != null && Current.fighting;

        EnemyAI prefab, her;
        EnemyDefinition elin, lira;
        Vector3 spot, heroAt;
        Transform staging;
        bool fighting;

        public EnemyAI Her => her;
        public Vector3 Spot => spot;
        public Vector3 HeroAt => heroAt;

        public void Configure(EnemyAI enemyPrefab, EnemyDefinition elinDef, EnemyDefinition liraDef, Vector3 herAt, Vector3 heroStart)
        {
            Current = this;
            prefab = enemyPrefab; elin = elinDef; lira = liraDef; spot = herAt; heroAt = heroStart;
            var st = new GameObject("Spawn Staging"); st.SetActive(false); st.transform.SetParent(transform, false);
            staging = st.transform;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
        }

        /// <summary>Her scene, then the fight.</summary>
        public void Open() => Cinematics.InTheWayScene.Play();

        /// <summary>The scene is over: she comes at him.</summary>
        public void Begin()
        {
            if (her != null) Destroy(her.gameObject);
            var def = Cinematics.Romance.IsLira ? lira : elin;
            if (def == null || prefab == null) return;
            her = Dungeon.EnemyFactory.Spawn(prefab, def, spot, 180f, transform, staging);
            if (her == null) return;
            her.Notice(false);
            her.Damageable.Died += Died;
            fighting = true;
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Assault;
        }

        void Update()
        {
            if (!fighting || her == null || Cinematics.Cutscene.Active) return;
            var sk = her.GetComponent<HerSkills>();
            float sh = sk != null ? sk.Shield : 0f;
            UI.BossBar.ScriptedOn = true;
            UI.BossBar.ScriptedValue = her.Damageable.Health.Current / her.Damageable.Health.Max;
            UI.BossBar.ScriptedLabel = her.Definition.displayName + (sk != null && sk.Chains ? "  ·  chain magic" : "") + (sh > 0f ? "  ·  shield " + Mathf.CeilToInt(sh).ToString("N0") : "");
        }

        void Died()
        {
            fighting = false;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
            Cinematics.HerDeathScene.Play(her != null ? her.transform.position : spot);
        }

        /// <summary>The hero fell to her: her scene and her fight again (GameSession asks first).</summary>
        public static bool HandleDeath()
        {
            if (!InProgress) return false;
            Current.Restart();
            return true;
        }

        void Restart()
        {
            fighting = false;
            if (her != null) Destroy(her.gameObject);
            her = null;
            var hero = Hero.Current;
            if (hero != null)
            {
                if (!hero.IsAlive) hero.Revive(heroAt); else GameSession.PlaceHero(heroAt, 180f);
                hero.RestoreAll();
            }
            if (VaelorCompanion.Current != null) VaelorCompanion.Current.Warp(heroAt + Vector3.right * 1.5f);
            UIMessageEvent.Warn("You come to... and she's still standing in the way.");
            Invoke(nameof(Open), 2.5f);
        }
    }
}
