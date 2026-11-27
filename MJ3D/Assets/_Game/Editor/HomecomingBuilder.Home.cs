using Ashvale.AI;
using Ashvale.Dialogue;
using Ashvale.Homestead;
using Ashvale.Npc;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's end at the homestead (build plan step 10): Ezra and Nyx as people of the base to talk to, Vaelor in
    /// the duel and the focus lesson's illusions, wired into the Homestead scene's manager (which hands the scene to
    /// <see cref="Homecoming.HomeBase"/> in a Chapter IX save). Menu "Ashvale/Chapter 9/Build the home base (data)".
    /// Needs "Build the Hollow (data)" first (Vaelor's talk, the Hollow's ghost).
    /// </summary>
    public static partial class HomecomingBuilder
    {
        const string HomesteadScenePath = "Assets/_Game/Scenes/Chapter0 Homestead/Homestead.unity";

        [MenuItem("Ashvale/Chapter 9/Build the home base (data)")]
        public static void BuildHome()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Homecoming] stop play mode first"); return; }
            var ezra = Person("npc_c9_ezra", "Ezra", "Captain, more or less", "C4_Ezra", EzraTalk());
            var nyx = Person("npc_c9_nyx", "Nyx", "In the corner", "V5_nyx", NyxTalk());
            var duel = HomeEnemy("c9_vaelor_duel", "Vaelor", d =>
            {
                d.maxHealth = 4000f; d.attackDamage = 40f; d.armor = 12f; d.moveSpeed = 4.2f; d.isRanged = true; d.attackRange = 13f; d.projectileSpeed = 20f;
                d.attackType = Combat.DamageType.Fire; d.projectileColor = new Color(0.8f, 0.5f, 1f); d.windup = 0.6f; d.attackCooldown = 1.6f;
                d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_c1_aldric.prefab");
            });
            var illusion = HomeEnemy("c9_illusion", "Illusion", d =>
            {
                var ghost = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Hollow9/c9_ghost.asset");
                if (ghost != null) { d.creature = ghost.creature; d.creatureModel = ghost.creatureModel; d.visualPrefab = ghost.visualPrefab; d.color = new Color(0.7f, 0.5f, 1f); d.scale = ghost.scale; }
                d.maxHealth = 220f; d.attackDamage = 45f; d.armor = 0f; d.moveSpeed = 4.6f; d.isRanged = false; d.attackRange = 1.4f; d.attackType = Combat.DamageType.Spirit;
            });
            // Ezra's lessons (2026-11-27): his sabre, and his knives thrown from a distance
            var ezraVisual = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/C4_Ezra.prefab");
            var ezraDuel = HomeEnemy("c9_ezra_duel", "Ezra", d =>
            {
                d.maxHealth = 5000f; d.attackDamage = 45f; d.armor = 10f; d.moveSpeed = 4.4f; d.isRanged = false; d.attackRange = 1.7f;
                d.attackType = Combat.DamageType.Physical; d.windup = 0.45f; d.attackCooldown = 1.0f; d.visualPrefab = ezraVisual;
            });
            var ezraKnives = HomeEnemy("c9_ezra_knives", "Ezra", d =>
            {
                d.maxHealth = 5000f; d.attackDamage = 30f; d.armor = 10f; d.moveSpeed = 3.6f; d.isRanged = true; d.attackRange = 14f; d.projectileSpeed = 22f;
                d.attackType = Combat.DamageType.Physical; d.projectileColor = new Color(0.8f, 0.85f, 0.9f); d.windup = 0.35f; d.attackCooldown = 0.9f; d.visualPrefab = ezraVisual;
            });
            AssetDatabase.SaveAssets();
            string P(Object o) => AssetDatabase.GetAssetPath(o);
            string pe = P(ezra), pn = P(nyx), pd = P(duel), pi = P(illusion), ped = P(ezraDuel), pek = P(ezraKnives);

            var open = EditorSceneManager.GetActiveScene().path;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sc = EditorSceneManager.OpenScene(HomesteadScenePath, OpenSceneMode.Single);
            var hm = Object.FindFirstObjectByType<HomesteadManager>();
            if (hm != null)
            {
                // (opening a scene unloads what nothing refers to: load again by path)
                hm.ezraBase = AssetDatabase.LoadAssetAtPath<NpcDefinition>(pe);
                hm.nyxBase = AssetDatabase.LoadAssetAtPath<NpcDefinition>(pn);
                hm.vaelorBase = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/" + Homecoming.TravellerFight.VaelorNpc + ".asset");
                hm.vaelorDuel = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(pd);
                hm.illusion = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(pi);
                hm.ezraDuel = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(ped);
                hm.ezraKnives = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(pek);
                if (hm.enemyPrefab == null) hm.enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
                EditorUtility.SetDirty(hm);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            else Debug.LogWarning("[Homecoming] no HomesteadManager in " + HomesteadScenePath);
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log("[Homecoming] the home base built");
        }

        static EnemyDefinition HomeEnemy(string id, string name, System.Action<EnemyDefinition> set)
        {
            string path = EnemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.xp = 0; d.lootTable = null; d.masteryKills = 1; d.scale = 1f;
            d.aggroRange = 40f; d.leashRange = 80f; d.relentless = true; d.packAlertRadius = 0f; d.recovery = 0.45f; d.knockback = 0.5f;
            d.creature = CreatureKind.None; d.creatureModel = null; d.visualPrefab = null;
            set(d);
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>Ezra at the base (the lines are Claude's; the user corrects them).</summary>
        static DialogueGraph EzraTalk() => Graph("dlg_c9_ezra",
            // his three lessons, once the talk at the table is done (the user, 2026-11-27)
            N("lessons", "Want a lesson? I've three, and none of them are gentle.", true, new[] { C(ConditionKind.FlagSet, Homecoming.HomecomingStory.Talked) },
              Ch("The sabre.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedEzraDuel) }, E(EffectKind.Custom, "c9_ezra_duel")),
              Ch("The knife drill.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedEzraKnives) }, E(EffectKind.Custom, "c9_ezra_knives")),
              Ch("Boarding.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedEzraBoarding) }, E(EffectKind.Custom, "c9_ezra_boarding")),
              Ch("Tell me about the hold.", "hold"), Ch("Later, Ezra.", null)),
            N("hi", "Pull up a chair. Not that one, it wobbles. Not that one either. ...Whose house is this, anyway?", true, null,
              Ch("Mine.", "mine"), Ch("Tell me about the hold.", "hold"), Ch("Later, Ezra.", null)),
            N("mine", "Is it? Lovely place. Bit quiet. We've fixed that.", false, null, Ch("I noticed.", null)),
            N("hold", "Two years in the dark with things that used to be sailors. When you came down those stairs I thought you were one more ghost. A very badly dressed one.", false, null,
              Ch("Thanks.", null)));

        /// <summary>Nyx at the base.</summary>
        static DialogueGraph NyxTalk() => Graph("dlg_c9_nyx",
            N("lessons", "You walk like a cart full of pans. Want to learn otherwise?", true, new[] { C(ConditionKind.FlagSet, Homecoming.HomecomingStory.Talked) },
              Ch("Teach me to go unseen.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedNyxUnseen) }, E(EffectKind.Custom, "c9_nyx_unseen")),
              Ch("The key.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedNyxKey) }, E(EffectKind.Custom, "c9_nyx_key")),
              Ch("I'll tail you.", null, new[] { C(ConditionKind.FlagNotSet, Homecoming.HomecomingStory.TrainedNyxTail) }, E(EffectKind.Custom, "c9_nyx_tail")),
              Ch("How did you get here before us?", "how"), Ch("All right.", null)),
            N("hi", "Don't stand between me and the door.", true, null,
              Ch("How did you get here before us?", "how"), Ch("Maren sends her regards.", "maren"), Ch("All right.", null)),
            N("how", "Roads are for people who want to be seen.", false, null, Ch("Fair.", null)),
            N("maren", "...Does she. Then she got my letter.", false, null, Ch("She burned it.", "burned")),
            N("burned", "Of course she did. That's how you know she read it.", false, null, Ch("Right.", null)));
    }
}
