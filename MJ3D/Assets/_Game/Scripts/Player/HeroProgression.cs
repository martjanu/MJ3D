using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Turns kills (and later discoveries and quests) into XP. "Anything new gives XP": the first kill of
    /// an enemy type gives a bonus, and each type gives less with every kill until it is mastered and gives
    /// none. Levelling up refills HP, mana and stamina and grants attribute points.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroProgression : MonoBehaviour
    {
        Hero hero;
        readonly Dictionary<string, int> kills = new Dictionary<string, int>();

        /// <summary>Kills per enemy id (saved by the step 5 save system; also used for statistics).</summary>
        public IReadOnlyDictionary<string, int> Kills => kills;

        void Awake() => hero = GetComponent<Hero>();

        /// <summary>Replace kill counts with saved ones.</summary>
        public void RestoreKills(List<string> ids, List<int> counts)
        {
            kills.Clear();
            if (ids == null || counts == null) return;
            for (int i = 0; i < ids.Count && i < counts.Count; i++) kills[ids[i]] = counts[i];
        }

        void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            hero.Stats.LeveledUp += OnLeveledUp;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            hero.Stats.LeveledUp -= OnLeveledUp;
        }

        /// <summary>XP the next kill of this type would give (tooltips, tests).</summary>
        public int XpForKill(int baseXp, int priorKills, int masteryKills)
        {
            if (masteryKills <= 0) masteryKills = 1;
            float decay = Mathf.Clamp01(1f - priorKills / (float)masteryKills);
            float bonus = priorKills == 0 ? hero.Config.firstKillMultiplier : 1f;
            return Mathf.RoundToInt(baseXp * bonus * decay);
        }

        void OnEnemyKilled(EnemyKilledEvent e)
        {
            if (!hero.IsAlive || string.IsNullOrEmpty(e.enemyId)) return;
            kills.TryGetValue(e.enemyId, out int prior);
            kills[e.enemyId] = prior + 1;

            int xp = XpForKill(e.xp, prior, e.masteryKills);
            if (prior == 0) UIMessageEvent.Show($"New enemy: {e.displayName}", new Color(0.7f, 0.9f, 1f));
            if (prior + 1 == e.masteryKills) UIMessageEvent.Show($"{e.displayName} mastered: no more XP from them", new Color(0.8f, 0.8f, 0.8f));
            GiveXp(xp, e.position);
        }

        /// <summary>Award XP from any source (discoveries, quests, new floors).</summary>
        public void GiveXp(int amount, Vector3 at)
        {
            if (amount <= 0) return;
            EventBus.Publish(new XpGainedEvent { amount = amount, position = at });
            hero.Stats.AddXp(amount);
        }

        void OnLeveledUp(int level)
        {
            hero.RestoreAll();
            // a level-up is a full second wind: food bar too (fatigue still needs real rest)
            var survival = GetComponent<Survival.HeroSurvival>();
            if (survival != null) survival.Restore(1f, survival.Needs.Fatigue);
            UIMessageEvent.Show($"Level {level}!  +{hero.Config.pointsPerLevel} attribute points (C)", new Color(1f, 0.85f, 0.3f));
            EventBus.Publish(new LevelUpEvent { level = level, unspentPoints = hero.Stats.UnspentPoints });
            CombatFx.Burst(transform.position + Vector3.up * 0.2f, 2.5f, new Color(1f, 0.85f, 0.3f), 0.6f);
        }
    }
}
