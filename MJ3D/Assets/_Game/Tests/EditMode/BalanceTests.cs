using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// Paper balance: a simple time-to-kill model over the real data assets. Guards against tuning
    /// that makes early floors unwinnable or the boss trivial. Hero model: one point each into
    /// Vit/Str/Dex per level, weapon by tier, potions ignored.
    /// </summary>
    public class BalanceTests
    {
        static HeroConfig Config() => AssetDatabase.LoadAssetAtPath<HeroConfig>("Assets/_Game/Data/HeroConfig.asset");
        static EnemyDefinition Enemy(string asset) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/" + asset + ".asset");

        static float HeroHp(HeroConfig c, int level) => c.formulas.healthBase + c.formulas.healthPerVitality * (5 + level - 1) + c.formulas.healthPerLevel * (level - 1);
        static float HeroDps(HeroConfig c, int level, float weaponDamage, float interval)
        {
            float str = 5 + level - 1, dex = 5 + level - 1;
            float dmg = weaponDamage * c.formulas.PhysicalMultiplier(str);
            float speed = 1f + c.formulas.attackSpeedPerDexterity * (dex - 5f);
            float crit = c.formulas.critBase + c.formulas.critPerDexterity * (dex - 5f);
            return dmg * (1f + crit * (c.critMultiplier - 1f)) / (interval / speed);
        }
        static float EnemyEffectiveHp(EnemyDefinition e) => e.maxHealth / (1f - DamageCalculator.ArmorMitigation(e.armor));
        static float EnemyDps(EnemyDefinition e, float heroArmor) => e.attackDamage * (1f - DamageCalculator.ArmorMitigation(heroArmor)) / (e.attackCooldown + e.windup * 0.5f);

        [Test]
        public void Level1_SurvivesARatPack_AndASkeletonPatrol()
        {
            var c = Config();
            float hp = HeroHp(c, 1), dps = HeroDps(c, 1, 7f, 0.9f);   // worn shortsword
            var rat = Enemy("GiantRat");
            // 4 rats, each dies in turn while the rest keep biting
            float damageTaken = 0f;
            for (int alive = 4; alive >= 1; alive--) damageTaken += alive * EnemyDps(rat, 2f) * (EnemyEffectiveHp(rat) / dps);
            Assert.Less(damageTaken, hp * 0.8f, "a rat pack should cost less than 80% HP: " + damageTaken + " of " + hp);

            var warrior = Enemy("SkeletonWarrior"); var archer = Enemy("SkeletonArcher");
            float taken = (EnemyDps(warrior, 2f) + EnemyDps(archer, 2f)) * (EnemyEffectiveHp(warrior) / dps) + EnemyDps(archer, 2f) * (EnemyEffectiveHp(archer) / dps);
            Assert.Less(taken, hp * 0.9f, "a skeleton patrol should be survivable at level 1: " + taken + " of " + hp);
        }

        [Test]
        public void Level5_HandlesAWarband_WithPotions()
        {
            var c = Config();
            float hp = HeroHp(c, 5) + 2 * 40f;   // two potions
            float dps = HeroDps(c, 5, 10f, 1.15f) * 1.15f;   // iron mace + some spells
            var cap = Enemy("SkeletonCaptain"); var war = Enemy("SkeletonWarrior");
            float armor = 6f;
            // kill the two warriors first (rallied), then the captain
            float t1 = EnemyEffectiveHp(war) / dps, t2 = EnemyEffectiveHp(cap) / dps;
            float rally = 1f + cap.auraDamageBonus;
            float taken = (EnemyDps(cap, armor) + 2f * EnemyDps(war, armor) * rally) * t1 + (EnemyDps(cap, armor) + EnemyDps(war, armor) * rally) * t1 + EnemyDps(cap, armor) * t2;
            Assert.Less(taken, hp, "warband should be beatable at level 5 with two potions: " + taken + " of " + hp);
        }

        [Test]
        public void Level8_QueenFight_LastsBetween40And120Seconds_AndIsWinnable()
        {
            var c = Config();
            float hp = HeroHp(c, 8) + 5 * 40f + 0.5f * 90f;   // five potions + regen over the fight
            float dps = HeroDps(c, 8, 13f, 1.3f) * 1.25f;      // hunting spear + spells
            var q = Enemy("SpiderQueen"); var ling = Enemy("Spiderling");
            float fight = EnemyEffectiveHp(q) / dps + 4f * EnemyEffectiveHp(ling) / dps;   // four spiderling summons
            Assert.That(fight, Is.InRange(40f, 120f), "queen fight length " + fight);
            float taken = EnemyDps(q, 9f) * fight * 0.8f + 2f * EnemyDps(ling, 9f) * 20f;   // she spends some time spitting/webbing; spiderlings bite ~20 s
            Assert.Less(taken, hp, "queen should be winnable at level 8: " + taken + " of " + hp);
            Assert.Greater(taken, hp * 0.45f, "queen should still be dangerous: " + taken + " of " + hp);
        }

        [Test]
        public void Chapter2_OpensHard_AndEasesAsTheHeroLevels()
        {
            var c = Config();
            var scorpion = Enemy("Scorpion"); var jackal = Enemy("Jackal");
            // arriving in the Sunscar around level 14 (weapon ~13, ~12 armor): one scorpion hurts, a jackal pair is a real fight
            float hp14 = HeroHp(c, 14), dps14 = HeroDps(c, 14, 13f, 1.2f) * 1.2f;
            float oneScorpion = EnemyDps(scorpion, 12f) * EnemyEffectiveHp(scorpion) / dps14;
            Assert.That(oneScorpion / hp14, Is.InRange(0.15f, 0.45f), "a lone scorpion at level 14 should cost 15-45% HP: " + oneScorpion + " of " + hp14);
            float t = EnemyEffectiveHp(jackal) / dps14;
            float twoJackals = 3f * EnemyDps(jackal, 12f) * t;   // both bite while the first dies, then one
            Assert.That(twoJackals / hp14, Is.InRange(0.35f, 0.9f), "two jackals at level 14 should be dangerous but survivable: " + twoJackals + " of " + hp14);
            // later in the chapter (level 22, better gear) the same fights are easy
            float hp22 = HeroHp(c, 22), dps22 = HeroDps(c, 22, 21f, 1.2f) * 1.2f;
            float later = EnemyDps(scorpion, 24f) * EnemyEffectiveHp(scorpion) / dps22;
            Assert.Less(later / hp22, 0.12f, "a scorpion should be easy by level 22: " + later + " of " + hp22);
        }

        [Test]
        public void XpCurve_ReachesLevel7To9_ByTheQueen()
        {
            var c = Config();
            // expected XP by the end of floor 4: raw floor XP x 0.75 (mastery decay, first-kill bonus) + quests before the queen
            float xp = (79 + 114 + 223 + 343) * 0.75f + (40 + 90 + 150 + 25 + 60 + 50);
            int level = 1; float left = xp;
            while (left >= c.xpCurve.ToNext(level) && level < 30) { left -= c.xpCurve.ToNext(level); level++; }
            Assert.That(level, Is.InRange(7, 9), "level before the queen: " + level + " with " + xp + " xp");
        }
    }
}
