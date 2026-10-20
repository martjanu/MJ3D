using System.Collections.Generic;
using System.Linq;
using Ashvale.Desert;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Batch 20 (safe to run again): Chapter II's ending. After the Serpent, Elder Oshane tells the hero what the crossing
    /// needs and starts "Return Home" (no tent yet). With everything gathered but a tent, she goes for her own — and the
    /// worms come (<see cref="VillageSiege"/>). "Return Home" now reads: gather the outfit · get the Elder's tent · reach
    /// the coast.
    /// </summary>
    public static class Batch20Pass
    {
        [MenuItem("Ashvale/Apply Batch 20 (Chapter II ending: Elder, siege, Return Home)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var log = new List<string>();

            var home = db.FindQuest(DesertManager.ReturnHomeQuest);
            if (home != null)
            {
                home.description = "The light threw you across the world, into a desert under a burning sky. Ashvale is somewhere far to the north. The coast road is three days and three nights of open sand: gather everything for the crossing, then go to Elder Oshane. She promised you her own tent.";
                home.turnInHint = "Reach the coast.";
                home.objectives = new[]
                {
                    new QuestObjective { kind = ObjectiveKind.Flag, key = Chapter2Story.ReadyFlag, count = 1, text = "Gather everything for the crossing (the list below)" },
                    new QuestObjective { kind = ObjectiveKind.Flag, key = Chapter2Story.SiegeDone, count = 1, text = "Get Elder Oshane's tent" },
                    new QuestObjective { kind = ObjectiveKind.Flag, key = TravelKitGate.DepartureFlag, count = 1, text = "Cross the Sunscar to the coast" },
                };
                EditorUtility.SetDirty(home);
                log.Add("Return Home objectives");
            }

            foreach (var npc in db.residents)
            {
                if (npc == null || npc.dialogue == null || (npc.id != "npc_oshane" && npc.id != "oshane")) continue;
                var g = npc.dialogue;
                var nodes = g.nodes.Where(n => n != null && n.id != "siege_start" && n.id != "camp_kit" && n.id != "camp_kit2").ToList();
                var crossing = new DialogueNode
                {
                    id = "camp_kit", entry = true,
                    entryConditions = new[]
                    {
                        new DialogueCondition { kind = ConditionKind.QuestState, key = Chapter2Story.QSerpent, value = (int)QuestState.TurnedIn },
                        new DialogueCondition { kind = ConditionKind.FlagNotSet, key = Chapter2Story.CrossingTold },
                        new DialogueCondition { kind = ConditionKind.FlagNotSet, key = SunwellGearPass.KitGivenFlag },
                    },
                    line = "Sit, child. The priest is dust, the serpent is dead, our wells run clean — and still the ground shakes and the storm won't lift. You want to go home, and I won't keep you. The coast road is three days and three nights of open sand. A robe, a hat and a veil for the sun; a wool wrap and fur-lined boots for the nights; goggles for the storm; a bag on your back; water and food for three days. Gather all of it and come back to me. My old tent will be yours.",
                    choices = new[]
                    {
                        new DialogueChoice
                        {
                            text = "I'll gather everything, Elder.", next = "",
                            effects = new[]
                            {
                                new DialogueEffect { kind = EffectKind.SetFlag, key = Chapter2Story.CrossingTold },
                                new DialogueEffect { kind = EffectKind.StartQuest, key = DesertManager.ReturnHomeQuest },
                            },
                        },
                    },
                };
                var siege = new DialogueNode
                {
                    id = "siege_start", entry = true,
                    entryConditions = new[]
                    {
                        new DialogueCondition { kind = ConditionKind.FlagSet, key = Chapter2Story.ReadyFlag },
                        new DialogueCondition { kind = ConditionKind.FlagNotSet, key = Chapter2Story.SiegeDone },
                        new DialogueCondition { kind = ConditionKind.QuestState, key = DesertManager.ReturnHomeQuest, value = (int)QuestState.Active },
                    },
                    line = "Look at you: robe, veil, goggles, and water enough to drown a camel. You're ready, child — all but a roof for the nights. Wait here. My old tent is in the chest by my door, under forty years of rugs...",
                    choices = new[]
                    {
                        new DialogueChoice
                        {
                            text = "Thank you, Elder. I'll wait.", next = "",
                            effects = new[] { new DialogueEffect { kind = EffectKind.SetFlag, key = Chapter2Story.SiegeGo } },
                        },
                    },
                };
                nodes.Insert(0, crossing);
                nodes.Insert(0, siege);
                g.nodes = nodes.ToArray();
                EditorUtility.SetDirty(g);
                log.Add("Elder dialogue");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Batch20] " + string.Join(", ", log.ToArray()));
        }
    }
}
