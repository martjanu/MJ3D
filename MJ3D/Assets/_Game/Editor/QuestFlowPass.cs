using System.Collections.Generic;
using System.Linq;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Batch 18 (safe to run again): the quest order. Main quests of both chapters follow one after another, side
    /// quests open up as the story reaches them (QuestFlow enforces requires / requiresFlag everywhere).
    /// Chapter I: Trust → First Descent → Bones → Traveller's Request → Breathing Wall → Queen.
    /// Chapter II: Find Shelter → Lay of the Land → Tracks → Temple → Mummy Priest (drops the rope) → Well Road →
    /// Weeping Canyon (the rope opens the way down) → Serpent Below → the Elder's camp kit → Return Home.
    /// Also: the sun-priest's rope, alternative hand-in lines when a boss died before its quest, HUD icons as sprites.
    /// </summary>
    public static class QuestFlowPass
    {
        const string ItemDir = "Assets/_Game/Data/Items", LootDir = "Assets/_Game/Data/Loot", QuestDir = "Assets/_Game/Data/Quests";
        const string DesertScene = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";
        public const string RopeId = "item_sunpriest_rope";

        [MenuItem("Ashvale/Apply Quest Flow (story order, canyon rope)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var log = new List<string>();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

            // ---- the order
            Q(db, "q_main_stranger", true, "q_main_bones", "stranger_arrived");
            Q(db, "q_main_deeper", true, "q_main_stranger", null);
            Q(db, "q_main_queen", true, "q_main_deeper", null);
            Q(db, "q_love_favour1", false, "q_main_bones", "guild_registered");
            Q(db, "q_love_favour2", false, "q_love_favour1", null);
            Q(db, "q_love_date", false, "q_love_favour2", null);

            Q(db, "q_ch2_land", true, "q_ch2_find_village", "ch2_arrived");
            Q(db, "q_ch2_tracks", true, "q_ch2_land", null);
            Q(db, "q_ch2_temple", true, "q_ch2_tracks", null);
            Q(db, "q_ch2_mummy_priest", true, "q_ch2_temple", null);
            Q(db, "q_ch2_well", true, "q_ch2_mummy_priest", null);
            var canyon = Q(db, "q_ch2_canyon", true, "q_ch2_well", null);
            if (canyon != null) canyon.description = "There's a canyon to the north-west where water weeps out of the rock. Talo's grandfather swore it was cold as winter down there. The only way down is a sheer drop: you'll need a strong rope, like the one the Mummy Priest wore.";
            Q(db, "q_ch2_giant_snake", true, "q_ch2_canyon", null);
            Q(db, "q_ch2_return_home", true, "q_ch2_giant_snake", null);
            Q(db, "q_ch2_pelts", false, "q_ch2_land", null);
            Q(db, "q_ch2_venom", false, "q_ch2_land", null);
            log.Add("quest order");

            // ---- the rope
            var rope = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + RopeId + ".asset");
            if (rope == null) { rope = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(rope, ItemDir + "/" + RopeId + ".asset"); }
            rope.id = RopeId; rope.displayName = "Sun-priest's Rope"; rope.category = ItemCategory.Quest; rope.slot = EquipSlot.None;
            rope.description = "Golden cord the Mummy Priest wore wound about him, stronger than any rope in Sunwell. Tie it at the top of the Weeping Canyon to climb down; once tied, the way stays open for good.";
            rope.value = 0; rope.weight = 1f; rope.maxStack = 1; rope.iconColor = new Color(0.95f, 0.78f, 0.4f); rope.shortLabel = "RP";
            rope.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + RopeId + ".png");
            EditorUtility.SetDirty(rope);
            var so = new SerializedObject(db);
            var items = so.FindProperty("items");
            bool have = false;
            for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == rope) have = true;
            if (!have) { items.arraySize++; items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = rope; }
            so.ApplyModifiedPropertiesWithoutUndo();
            var loot = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_MummyPriest.asset");
            if (loot != null)
            {
                var e = (loot.entries ?? new LootEntry[0]).Where(x => x.item == null || x.item.id != RopeId).ToList();
                e.Insert(0, new LootEntry { item = rope, chance = 1f, min = 1, max = 1 });
                loot.entries = e.ToArray();
                EditorUtility.SetDirty(loot);
                log.Add("rope in priest loot");
            }

            // ---- dialogue: the Elder's kit after the serpent, hand-in lines for bosses killed early
            foreach (var npc in db.residents)
            {
                if (npc == null || npc.dialogue == null) continue;
                var g = npc.dialogue;
                if (npc.id == "npc_oshane")
                {
                    ElderKit(g);
                    Early(g, "q_ch2_temple", "temple_cleared", "The temple found, and its priest already put to rest by your own hand, before I could even warn you. Sunwell has not had such news in forty years. Rest, child. You have earned it.");
                }
                if (npc.id == "npc_yara")
                    Early(g, "q_ch2_temple", "temple_cleared", "You found the temple... and the priest inside is already dust? Sun and stars! I sent you to look, not to fight a god's servant. They'll sing about this round the fire tonight.");
                if (npc.id == "npc_talo")
                    Early(g, "q_ch2_canyon", "canyon_cleared", "You found the Weeping Canyon — and the serpent at the bottom is dead already? Then the goats are safe and the water is ours again. Ha! I owe you more than water, friend.");
                EditorUtility.SetDirty(g);
            }
            log.Add("dialogue");

            // ---- HUD icons import as sprites
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Art/Resources/HudIcons" }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (ti == null || ti.textureType == TextureImporterType.Sprite) continue;
                ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();

            // ---- the way down needs the rope
            string before = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(DesertScene, OpenSceneMode.Single);
            var way = GameObject.Find("Way Down");
            var door = way != null ? way.GetComponent<Doorway>() : null;
            if (door != null)
            {
                door.keyItem = RopeId; door.keyFlag = GameSession.CanyonRopeFlag;
                door.lockedMessage = "A sheer drop into cold shadow. Without a long, strong rope there is no way down.";
                door.unlockMessage = "You tie the sun-priest's golden rope to a stake at the edge. The way down stays open for good.";
                EditorUtility.SetDirty(door);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                log.Add("canyon door");
            }
            if (!string.IsNullOrEmpty(before) && before != DesertScene) EditorSceneManager.OpenScene(before, OpenSceneMode.Single);
            Debug.Log("[QuestFlow] " + string.Join(", ", log.ToArray()));
        }

        static QuestDefinition Q(GameDatabase db, string id, bool main, string requires, string flag)
        {
            var q = db.FindQuest(id);
            if (q == null) { Debug.LogWarning("[QuestFlow] missing " + id); return null; }
            q.main = main; q.requires = requires; q.requiresFlag = flag;
            EditorUtility.SetDirty(q);
            return q;
        }

        static DialogueCondition QS(string q, QuestState s) => new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)s };

        static void ElderKit(DialogueGraph g)
        {
            foreach (var n in g.nodes)
            {
                if (n == null || n.id != "camp_kit") continue;
                n.entryConditions = new[] { QS("q_ch2_giant_snake", QuestState.TurnedIn), new DialogueCondition { kind = ConditionKind.FlagNotSet, key = SunwellGearPass.KitGivenFlag } };
                n.line = "Sit, child. The priest of the temple is dust, the serpent of the canyon is dead, and our wells run clean. Sunwell owes you more than water. Take this: my own tent, flint and bedroll. It crossed the Sunscar with me when I was young and foolish. Now it carries you home.";
                if (n.choices != null && n.choices.Length > 0)
                {
                    var fx = (n.choices[0].effects ?? new DialogueEffect[0]).Where(e => e.kind != EffectKind.StartQuest).ToList();
                    fx.Add(new DialogueEffect { kind = EffectKind.StartQuest, key = "q_ch2_return_home" });
                    n.choices[0].effects = fx.ToArray();
                }
            }
        }

        /// <summary>A hand-in line for when the boss was killed before the quest was even taken (first in the graph).</summary>
        static void Early(DialogueGraph g, string quest, string flag, string line)
        {
            string id = "turnin_early_" + quest;
            var nodes = g.nodes.Where(n => n != null && n.id != id).ToList();
            int at = nodes.FindIndex(n => n.id == "turnin_" + quest);
            if (at < 0) at = 0;
            nodes.Insert(at, new DialogueNode
            {
                id = id, entry = true,
                entryConditions = new[] { QS(quest, QuestState.Complete), new DialogueCondition { kind = ConditionKind.FlagSet, key = flag } },
                line = line,
                onEnter = new[] { new DialogueEffect { kind = EffectKind.CompleteQuest, key = quest } },
                choices = new[] { new DialogueChoice { text = "It had to be done.", next = "" } },
            });
            g.nodes = nodes.ToArray();
        }
    }
}
