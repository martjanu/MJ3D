using Ashvale.Homecoming;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.Skills;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX ("Ashvale Again") content, built from code: the quests, Vaelor's teleport spell and its book, and (in
    /// the other partial files) the scenes. The plan: Docs/Ashvale/ashvale-chapter9-build-plan.md. Ids are permanent.
    /// Menu "Ashvale/Chapter 9/Build data (quests, items, spells)".
    /// </summary>
    public static partial class HomecomingBuilder
    {
        public const string SceneDir = "Assets/_Game/Scenes/Chapter9 Ashvale";
        const string ItemDir = "Assets/_Game/Data/Items/Homecoming";
        const string SkillDir = "Assets/_Game/Data/Skills/Homecoming";
        const string QuestDir = "Assets/_Game/Data/Quests";
        const string DbPath = "Assets/_Game/Data/GameDatabase.asset";

        [MenuItem("Ashvale/Chapter 9/Build data (quests, items, spells)")]
        public static void BuildData()
        {
            MakeQuests();
            MakeFold();
            AssetDatabase.SaveAssets();
            Debug.Log("[Homecoming] data built");
        }

        // ------------------------------------------------------------------ quests

        static void MakeQuests()
        {
            Quest(HomecomingStory.QuestHome, true, "Home to Ashvale", "Down off the Greyspine at last, with Vaelor's map. His line runs west over the meadows by the little roads: two days to Ashvale.",
                  "", Obj(HomecomingStory.ReachedAshvale, "Reach Ashvale"), 600);
            Quest(HomecomingStory.QuestBelow, false, "Someone Below", "Someone has been at the bottom of the Mossfang Hollow for days, digging through the rubble where the ceiling came down. She wants to know who.",
                  "", Obj(HomecomingStory.TalkedToVaelor, "Find out who is digging at the bottom of the Hollow"), 1500);
            Quest(HomecomingStory.QuestEscape, true, "Out of Ashvale", "The government's army at the Hollow's mouth, and her laughing. Cut your way out, and lose the hunters on the long way to the place Vaelor named.",
                  "", Obj(HomecomingStory.ReachedHome, "Get away alive, and reach the meeting place"), 2500);
            Quest(HomecomingStory.QuestTraining, false, "Lessons at the Base", "Nobody's taking you anywhere until you can keep up. Three lessons each from Vaelor, Ezra and Nyx.",
                  "npc_c9_vaelor", new[]
                  {
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedCourse, count = 1, text = "Run the teleport course" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedDuel, count = 1, text = "Duel Vaelor" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedFocus, count = 1, text = "Hold your focus" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedEzraDuel, count = 1, text = "Ezra: the sabre" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedEzraKnives, count = 1, text = "Ezra: the knife drill" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedEzraBoarding, count = 1, text = "Ezra: boarding" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedNyxUnseen, count = 1, text = "Nyx: unseen" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedNyxKey, count = 1, text = "Nyx: the key" },
                      new QuestObjective { kind = ObjectiveKind.Flag, key = HomecomingStory.TrainedNyxTail, count = 1, text = "Nyx: tail her" },
                  }, 2000);
        }

        static QuestObjective[] Obj(string flag, string text) => new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = text } };

        static void Quest(string id, bool main, string title, string desc, string giver, QuestObjective[] objectives, int xp)
        {
            string path = QuestDir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.description = desc; q.main = main; q.giver = giver; q.turnInHint = "";
            q.objectives = objectives; q.reward = new QuestReward { xp = xp };
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            AddTo("quests", q);
        }

        // ------------------------------------------------------------------ Vaelor's teleport

        static void MakeFold()
        {
            if (!AssetDatabase.IsValidFolder(SkillDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Skills", "Homecoming");
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Homecoming");
            string path = SkillDir + "/" + HomecomingStory.TeleportSkill + ".asset";
            var sk = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (sk == null) { sk = ScriptableObject.CreateInstance<SkillDefinition>(); AssetDatabase.CreateAsset(sk, path); }
            sk.id = HomecomingStory.TeleportSkill; sk.displayName = "Fold the Air";
            sk.description = "Vaelor's own trick: fold the air between here and there. A second after you cast it you stand where you pointed — anywhere you could have walked to. It drinks a great deal of mana.";
            sk.shortLabel = "FA"; sk.color = new Color(0.72f, 0.45f, 1f); sk.kind = SkillKind.Fold;
            sk.element = Combat.DamageType.Spirit; sk.manaCost = 300f;   // (balance 2026-10-30: 90 was 4 % of a level-90 hero's mana; the design says it drinks a lot) sk.cooldown = 6f; sk.castTime = 0.2f; sk.delay = 1f; sk.range = 22f;
            sk.baseDamage = 0f; sk.radius = 0f; sk.knockback = 0f; sk.stunSeconds = 0f; sk.rootSeconds = 0f; sk.healAmount = 0f; sk.critChance = 0f;
            EditorUtility.SetDirty(sk);
            string icon = "Assets/_Game/Art/Resources/SkillIcons/" + sk.id + ".png";
            if (!System.IO.File.Exists(icon)) AssetDatabase.CopyAsset("Assets/_Game/Art/Resources/SkillIcons/skill_blink_1.png", icon);
            if (AssetImporter.GetAtPath(icon) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            AddTo("skills", sk);

            string bp = ItemDir + "/" + HomecomingStory.TeleportBook + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(bp);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, bp); }
            d.id = HomecomingStory.TeleportBook; d.displayName = "Spellbook: Fold the Air"; d.category = ItemCategory.SkillBook; d.slot = EquipSlot.None;
            d.description = sk.description + " Read it, then open the spellbook (K) to put it on a key.";
            d.value = 0; d.weight = 0.6f; d.maxStack = 1; d.shortLabel = "SB"; d.iconColor = sk.color; d.teachesSkill = sk;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/item_book_frostnova_1.png");
            EditorUtility.SetDirty(d);
            AddTo("items", d);
        }

        /// <summary>Into the game database's list (once).</summary>
        static void AddTo(string listName, Object o)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
            if (db == null || o == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty(listName);
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == o) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = o;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
