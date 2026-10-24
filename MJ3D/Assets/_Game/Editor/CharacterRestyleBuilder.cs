using System.Collections.Generic;
using Ashvale.Npc;
using Ashvale.Player;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapters I–III restyled in the Chapter V way (Blender/Temp/Mock/vellmark_mock.blend → Art/Chapter5/V_c1_*.fbx …):
    /// imports the models, builds their prefabs, points every NPC definition at its model (the Kittiwake's crew keep
    /// theirs through the voyage and the wreck), writes the name → model table the cutscenes read, and puts the chunky
    /// hero into the game root. Menu: Ashvale/Build Chapter I–III visuals.
    /// </summary>
    public static class CharacterRestyleBuilder
    {
        const string ArtDir = "Assets/_Game/Art/Chapter5", VisualsDir = "Assets/_Game/Prefabs/Resources/Visuals", NpcDir = "Assets/_Game/Data/Npcs";

        public static readonly string[] Models =
        {
            "c1_brannoc", "c1_lira", "c1_garrick", "c1_pip", "c1_marta", "c1_tobin", "c1_odo", "c1_selwyn", "c1_fennick", "c1_elin", "c1_elowen", "c1_hobb", "c1_ahrin", "c1_aldric",
            "c2_oshane", "c2_mesa", "c2_talo", "c2_pell", "c2_yara", "c2_pip",
            "c3_keeper", "c3_captain", "c3_mate", "c3_bosun", "c3_bram", "c3_hal", "c3_jory", "c3_nell", "c3_pim", "c3_tamsin", "c3_wick",
        };

        /// <summary>npc asset id → model.</summary>
        static readonly Dictionary<string, string> NpcModel = new Dictionary<string, string>
        {
            ["npc_brannoc"] = "c1_brannoc", ["npc_lira"] = "c1_lira", ["npc_garrick"] = "c1_garrick", ["npc_pip"] = "c1_pip", ["npc_marta"] = "c1_marta", ["npc_tobin"] = "c1_tobin",
            ["npc_odo"] = "c1_odo", ["npc_selwyn"] = "c1_selwyn", ["npc_fennick"] = "c1_fennick", ["npc_elin"] = "c1_elin", ["npc_elowen"] = "c1_elowen", ["npc_hobb"] = "c1_hobb",
            ["npc_ahrin"] = "c1_ahrin", ["npc_aldric"] = "c1_aldric",
            ["npc_oshane"] = "c2_oshane", ["npc_mesa"] = "c2_mesa", ["npc_talo"] = "c2_talo", ["npc_pell"] = "c2_pell", ["npc_yara"] = "c2_yara", ["npc_pip_desert"] = "c2_pip",
            ["npc_keeper"] = "c3_keeper",
        };

        [MenuItem("Ashvale/Build Chapter I–III visuals (restyled people → prefabs, NPCs, hero)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[C1-3 visuals] stop play mode first"); return; }
            int built = 0;
            foreach (var n in Models)
            {
                string fbx = ArtDir + "/V_" + n + ".fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) { Debug.LogWarning("[C1-3 visuals] missing " + fbx); continue; }
                VellmarkVisualsBuilder.Import(fbx, n, rigged: true);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            foreach (var n in Models)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "/V_" + n + ".fbx") == null) continue;
                VellmarkVisualsBuilder.Rigged(n); built++;
            }
            AssetDatabase.SaveAssets();
            int npcs = AssignNpcs();
            WriteTable();
            WireHero();
            AssetDatabase.SaveAssets();
            Debug.Log("[C1-3 visuals] built " + built + " visuals, pointed " + npcs + " NPC definitions at them, table + hero wired.");
        }

        /// <summary>Prefabs, NPC links, table and hero again without re-importing the models (quick).</summary>
        [MenuItem("Ashvale/Rebuild Chapter I–V people prefabs (no reimport)")]
        public static void RebuildPrefabs()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[C1-3 visuals] stop play mode first"); return; }
            int built = 0;
            foreach (var n in Models) if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "/V_" + n + ".fbx") != null) { VellmarkVisualsBuilder.Rigged(n); built++; }
            foreach (var n in VellmarkVisualsBuilder.Names) if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "/V_" + n + ".fbx") != null) { VellmarkVisualsBuilder.Rigged(n); built++; }
            AssetDatabase.SaveAssets();
            int npcs = AssignNpcs(); WriteTable(); WireHero();
            RelinkChapter5();
            AssetDatabase.SaveAssets();
            Debug.Log("[C1-3 visuals] rebuilt " + built + " prefabs, " + npcs + " NPC links");
        }

        /// <summary>The Vellmark people point at V5_* prefabs by reference; a rebuilt prefab is a new asset, so relink by name.</summary>
        static void RelinkChapter5()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("npc_c5_ t:NpcDefinition", new[] { NpcDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                var so = new SerializedObject(def); var vp = so.FindProperty("visualPrefab");
                string want = vp.objectReferenceValue != null ? vp.objectReferenceValue.name : null;
                if (want == null) { var s = so.FindProperty("visualName"); want = s != null ? s.stringValue : null; }
                if (string.IsNullOrEmpty(want)) continue;
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(VisualsDir + "/" + want + ".prefab");
                if (p != null && vp.objectReferenceValue != p) { vp.objectReferenceValue = p; so.ApplyModifiedPropertiesWithoutUndo(); n++; }
            }
            Debug.Log("[C1-3 visuals] relinked " + n + " Chapter V people");
        }

        static GameObject Prefab(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(VisualsDir + "/V5_" + model + ".prefab");

        /// <summary>Every NPC definition that has a restyled model gets it (crew: npc_crew_*, npc_voy_*, npc_c4_* all share c3_*).</summary>
        static int AssignNpcs()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:NpcDefinition", new[] { NpcDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                if (def == null) continue;
                string id = System.IO.Path.GetFileNameWithoutExtension(path);
                string model = null;
                if (!NpcModel.TryGetValue(id, out model))
                {
                    foreach (var pre in new[] { "npc_crew_", "npc_voy_", "npc_c4_" })
                        if (id.StartsWith(pre)) { model = "c3_" + id.Substring(pre.Length); break; }
                }
                if (model == null) continue;
                var prefab = Prefab(model);
                if (prefab == null) { Debug.LogWarning("[C1-3 visuals] no prefab for " + model + " (" + id + ")"); continue; }
                var so = new SerializedObject(def);
                so.FindProperty("visualPrefab").objectReferenceValue = prefab;
                var h = so.FindProperty("height"); if (h != null && !Mathf.Approximately(h.floatValue, 1f)) h.floatValue = 1f;   // the model is built at its own size
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            return n;
        }

        /// <summary>Resources/Visuals/NpcVisualTable: npc ids, display names and model names → prefab (plus Chapter V's own people by id).</summary>
        static void WriteTable()
        {
            string path = VisualsDir + "/NpcVisualTable.asset";
            var table = AssetDatabase.LoadAssetAtPath<NpcVisualTable>(path);
            if (table == null) { table = ScriptableObject.CreateInstance<NpcVisualTable>(); AssetDatabase.CreateAsset(table, path); }
            table.entries.Clear();
            var seen = new HashSet<string>();
            void Add(string key, GameObject p) { if (p == null || string.IsNullOrEmpty(key) || !seen.Add(key.ToLowerInvariant())) return; table.entries.Add(new NpcVisualTable.Entry { key = key, prefab = p }); }
            foreach (var m in Models) Add(m, Prefab(m));
            foreach (var guid in AssetDatabase.FindAssets("t:NpcDefinition", new[] { NpcDir }))
            {
                var path2 = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path2);
                if (def == null || def.visualPrefab == null) continue;
                Add(System.IO.Path.GetFileNameWithoutExtension(path2), def.visualPrefab);
                Add(def.displayName, def.visualPrefab);
            }
            Add("Aldric", Prefab("c1_aldric")); Add("Stranger", Prefab("c1_aldric")); Add("Elder", Prefab("c2_oshane")); Add("Keeper", Prefab("c3_keeper"));
            EditorUtility.SetDirty(table);
        }

        /// <summary>The hero's body in GameRoot: V5_hero (same wiring CharacterVisualsBuilder did for the mini-character).</summary>
        static void WireHero()
        {
            var heroVisual = Prefab("hero");
            if (heroVisual == null) { Debug.LogWarning("[C1-3 visuals] no V5_hero prefab"); return; }
            const string rootPath = "Assets/_Game/Prefabs/Resources/GameRoot.prefab";
            var root = PrefabUtility.LoadPrefabContents(rootPath);
            var hero = root.transform.Find("Hero");
            if (hero == null) { PrefabUtility.UnloadPrefabContents(root); return; }
            var old = hero.Find("Visual");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(heroVisual, hero);
            vis.name = "Visual";
            vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity;
            if (hero.GetComponent<CharacterAnimator>() == null) hero.gameObject.AddComponent<CharacterAnimator>();
            PrefabUtility.SaveAsPrefabAsset(root, rootPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
