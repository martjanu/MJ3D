using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>All tunable numbers for time, hunger and fatigue (design doc: Survival &amp; time).</summary>
    [CreateAssetMenu(fileName = "SurvivalConfig", menuName = "Ashvale/Survival Config")]
    public class SurvivalConfig : ScriptableObject
    {
        [Header("Clock")]
        [Tooltip("Real seconds per in-game day (900 = 15 minutes).")]
        [Min(10)] public float dayLengthSeconds = 900f;
        [Tooltip("Hour a new game starts at.")]
        [Range(0f, 24f)] public float startHour = 8f;
        [Range(0f, 12f)] public float dayStartHour = 6f;
        [Range(12f, 24f)] public float nightStartHour = 20f;

        [Header("Hunger")]
        [Tooltip("Real seconds from full to starved (death) without eating.")]
        [Min(10)] public float secondsFullToStarved = 720f;
        [Tooltip("Below this satiety: no HP regen and slower stamina regen.")]
        [Range(0f, 1f)] public float hungerPenaltyBelow = 0.25f;
        [Range(0f, 1f)] public float hungryStaminaRegenPenalty = 0.5f;
        [Tooltip("Warning messages when satiety drops below these values.")]
        public float[] hungerWarnings = { 0.5f, 0.25f, 0.1f };

        [Header("Fatigue")]
        [Tooltip("Real seconds from fully rested to collapsing.")]
        [Min(10)] public float secondsRestedToCollapse = 720f;
        [Tooltip("Above this fatigue: move and attack slower.")]
        [Range(0f, 1f)] public float fatiguePenaltyAbove = 0.75f;
        [Range(0f, 1f)] public float tiredSlowdown = 0.15f;
        [Tooltip("Fatigue builds this much faster while over the weight limit.")]
        [Range(1f, 3f)] public float overweightFatigueMultiplier = 1.5f;
        public float[] fatigueWarnings = { 0.5f, 0.75f, 0.9f };
        [Tooltip("In town fatigue goes DOWN at this multiple of the normal build-up speed (0 = only beds help).")]
        [Range(0f, 10f)] public float townFatigueRecovery = 1.5f;
        [Tooltip("Sitting at a safe-zone campfire fatigue goes down at this multiple of the build-up speed.")]
        [Range(0f, 10f)] public float campfireFatigueRecovery = 3f;

        [Header("Vitality")]
        [Tooltip("Each Vitality point above the start slows both meters by this fraction.")]
        [Range(0f, 0.2f)] public float vitalityResistPerPoint = 0.03f;
        [Range(0.1f, 1f)] public float minRateFromVitality = 0.5f;

        [Header("Collapse (fatigue full)")]
        [Tooltip("Game hours you lie unconscious.")]
        [Range(1f, 12f)] public float collapseHours = 6f;
        [Tooltip("Fatigue after waking from a collapse (you did not really rest).")]
        [Range(0f, 1f)] public float fatigueAfterCollapse = 0.4f;
        [Tooltip("In the dungeon, a living enemy this close means death.")]
        [Min(0)] public float collapseEnemyRadius = 15f;
        [Tooltip("Chance to be robbed when collapsing in town.")]
        [Range(0f, 1f)] public float townRobberyChance = 0.35f;
        [Range(0f, 1f)] public float robberyMinShare = 0.3f;
        [Range(0f, 1f)] public float robberyMaxShare = 0.6f;

        [Header("Inn")]
        [Min(0)] public int innRoomPrice = 10;
        [Min(0)] public int mealPrice = 6;
        [Tooltip("Share of the food bar a hot meal at the inn fills.")]
        [Range(0f, 1f)] public float mealHunger = 0.6f;
        [Min(0)] public int breadPrice = 3;
        [Tooltip("Game hours a night's sleep lasts.")]
        [Range(1f, 12f)] public float sleepHours = 8f;
        [Tooltip("Hunger drops this much slower while asleep.")]
        [Range(0f, 1f)] public float sleepHungerRate = 0.5f;
        [Tooltip("Working in the kitchen for a free night: game hours of work, extra fatigue, the bowl of stew you get.")]
        [Range(1f, 12f)] public float workHours = 6f;
        [Range(0f, 1f)] public float workFatigue = 0.25f;
        [Range(0f, 1f)] public float workMealHunger = 0.3f;

        [Header("Campfire (safe zones)")]
        [Range(1f, 12f)] public float campfireSleepHours = 6f;
        [Range(0f, 1f)] public float campfireAmbushChance = 0.2f;
        [Tooltip("Share of max HP lost when something attacks you in your sleep.")]
        [Range(0f, 1f)] public float ambushDamage = 0.3f;
        [Range(0f, 1f)] public float fatigueAfterAmbush = 0.3f;

        [Header("Food items")]
        public Items.ItemDefinition bread;
        public Items.ItemDefinition rawMeat;
        public Items.ItemDefinition cookedMeat;
    }
}
