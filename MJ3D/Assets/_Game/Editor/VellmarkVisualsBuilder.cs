using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V people (Blender/Temp/Mock/vellmark_mock.blend → Art/Chapter5/V_*.fbx): KayKit CC0 adventurer bodies re-dressed
    /// with our own palette textures and extra pieces, exported with a shared set of clips. Each becomes a prefab under
    /// Resources/Visuals/V5_<name> with an Animator that speaks CharacterAnimator's language (Speed, Attack, Die, Revive, Interact)
    /// plus Cheer / Sit triggers for the city's idle life. The four chapel statues come in as static meshes.
    /// </summary>
    public static class VellmarkVisualsBuilder
    {
        const string ArtDir = "Assets/_Game/Art/Chapter5", MatDir = ArtDir + "/Materials", TexDir = ArtDir + "/Textures";
        public const float BodyScale = 0.87f;
        const string VisualsDir = "Assets/_Game/Prefabs/Resources/Visuals";
        public static readonly string[] Names = { "hero", "warrior_m", "warrior_f", "warrior_b", "mage_m", "mage_f", "rogue_m", "rogue_f", "beggar", "commoner_m", "commoner_f", "merchant", "noble_f", "noble_m", "official", "guard", "sailor", "fisherman", "smith", "priest", "lamplighter", "bard", "dealer", "kael", "ysolde", "mira", "mummy_priest", "skeleton_warrior", "skeleton_archer", "goblin", "mummy", "tomb_warden",
            "governor", "herald", "otto", "mordecai", "rennick",   // Chapter V, Act 3 (Ruler's Day), 2026-10-28
            "hask",   // Chapter V, Act 4 (the captain of the Watch), 2026-10-28
            "nyx",   // Chapter VI: Nyx Calloway, and the 20 prisoner types (Blender/tools/ch6_people.py, ch6_prisoners.py), 2026-10-28
            "pr_worn_1", "pr_worn_2", "pr_worn_3", "pr_worn_4", "pr_worn_5", "pr_beaten_1", "pr_beaten_2", "pr_beaten_3", "pr_beaten_4", "pr_beaten_5",
            "pr_mad_1", "pr_mad_2", "pr_mad_3", "pr_mad_4", "pr_mad_5", "pr_killer_1", "pr_killer_2", "pr_killer_3", "pr_killer_4", "pr_killer_5",
            "pit_guard", "pit_cook", "corvin" };   // floor 0's staff and Old Corvin Ash (Blender/tools/ch6_staff.py)
        /// <summary>Chapter VII's people (Blender/tools/ch7_people.py, approved 2026-10-29): the hunters, Varek Thorne, the
        /// hidden hamlet's rogues and its chief Maren Grau, the council's rulers and their messenger.</summary>
        public static readonly string[] Chapter7 = { "ww_adventurer", "ww_archer", "ww_volunteer", "ww_guard", "ww_tracker", "ww_traveller",
            "varek", "maren", "rogue_runner", "rogue_archer", "rogue_thief", "council", "messenger",
            "ww_runner", "ww_eelcatcher" };   // the rebuild (2026-11-10): the bounty runner, Ysbet the eel-catcher
        /// <summary>Chapter VIII's people (Blender/tools/ch8_people.py, 2026-10-29): Wren Morne, Vaelor's sister.</summary>
        public static readonly string[] Chapter8 = { "wren",
            // Emberfall dressed for the cold (2026-11-17, the user: "the NPC models must look warmly dressed"): each of the
            // village's people in a few winter things of their own
            "c8_bram", "c8_hilde", "c8_odran", "c8_sefa", "c8_ilvane", "c8_gerd", "c8_tomas", "c8_agna" };
        /// <summary>Chapter IX's people (Blender/tools/ch9_people.py, 2026-10-30): the government's army in white and gold
        /// (soldier, archer, battle mage, commander) and the two girls as the government's battle mage.</summary>
        public static readonly string[] Chapter9 = { "c9_soldier", "c9_army_archer", "c9_battle_mage", "c9_commander", "c9_elin_mage", "c9_lira_mage" };
        public static readonly string[] Chapter10 = { "c10_dora", "c10_aldren", "c10_fenn", "c10_merrow", "c10_kip", "c10_stroud", "c10_graive", "c10_mire", "c10_silhouette" };
        public static readonly string[] Chapter11 = { "c11_ruler", "c11_guard_spear", "c11_guard_crossbow", "c11_guard_sergeant", "c11_guard_bell", "c11_knight",
                                                       "c11_battle_mage", "c11_iron_captain", "c11_warden_knight", "c11_warden_mage", "c11_warden_archer", "c11_runner" };
        public static readonly string[] Chapter12 = { "c12_royal_guard", "c12_guard_captain", "c12_caddoc", "c12_severine", "c12_kestrel", "c12_vane", "c12_juror",
                                                       "c12_morwen_ember", "c12_morwen_young", "c12_morwen_forty", "c12_morwen_girl", "c12_nyx_scarred" };
        /// <summary>The heroes to choose from (backlog 1, 2026-11-25; Blender/tools/heroes.py, approved by the user): looks 2–10;
        /// look 1 is V5_hero. The game re-skins the hero's own body with them (Player/HeroLooks).</summary>
        public static readonly string[] Heroes = { "hero_02", "hero_03", "hero_04", "hero_05", "hero_06", "hero_07", "hero_08", "hero_09", "hero_10" };

        [MenuItem("Ashvale/Build the ten heroes (choose your hero)")]
        public static void BuildHeroes()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Heroes);
        }

        /// <summary>Chapter VI's people (built by <see cref="BuildSome"/> from the Pit's menu as well).</summary>
        public static readonly string[] Chapter6 = { "nyx", "pr_worn_1", "pr_worn_2", "pr_worn_3", "pr_worn_4", "pr_worn_5", "pr_beaten_1", "pr_beaten_2", "pr_beaten_3", "pr_beaten_4", "pr_beaten_5",
            "pr_mad_1", "pr_mad_2", "pr_mad_3", "pr_mad_4", "pr_mad_5", "pr_killer_1", "pr_killer_2", "pr_killer_3", "pr_killer_4", "pr_killer_5",
            "pit_guard", "pit_cook", "corvin" };   // floor 0's staff and Old Corvin Ash (Blender/tools/ch6_staff.py)
        static readonly Dictionary<string, string> Attack = new Dictionary<string, string>
        {
            ["hero"] = "1H_Melee_Attack_Slice_Diagonal", ["warrior_m"] = "1H_Melee_Attack_Slice_Diagonal", ["warrior_f"] = "1H_Melee_Attack_Chop", ["warrior_b"] = "2H_Melee_Attack_Chop",
            ["mage_m"] = "Spellcast_Shoot", ["mage_f"] = "Spellcast_Shoot", ["rogue_m"] = "Dualwield_Melee_Attack_Slice", ["rogue_f"] = "Dualwield_Melee_Attack_Stab",
            ["guard"] = "2H_Melee_Attack_Stab", ["smith"] = "2H_Melee_Attack_Chop", ["dealer"] = "Throw", ["kael"] = "Dualwield_Melee_Attack_Slice", ["mira"] = "1H_Melee_Attack_Chop",
            ["mummy_priest"] = "Spellcast_Shoot", ["skeleton_warrior"] = "1H_Melee_Attack_Slice_Diagonal", ["skeleton_archer"] = "1H_Ranged_Shoot", ["goblin"] = "1H_Melee_Attack_Stab", ["mummy"] = "1H_Melee_Attack_Slice_Diagonal", ["tomb_warden"] = "1H_Ranged_Shoot",
            ["otto"] = "1H_Melee_Attack_Slice_Diagonal", ["mordecai"] = "Spellcast_Shoot", ["rennick"] = "1H_Melee_Attack_Chop",
            ["nyx"] = "Dualwield_Melee_Attack_Stab", ["pr_killer_1"] = "1H_Melee_Attack_Stab", ["pr_killer_2"] = "1H_Melee_Attack_Stab", ["pr_killer_3"] = "1H_Melee_Attack_Chop",
            ["pr_killer_4"] = "1H_Melee_Attack_Chop", ["pr_killer_5"] = "1H_Melee_Attack_Stab", ["pit_guard"] = "1H_Melee_Attack_Chop", ["pit_cook"] = "1H_Melee_Attack_Chop",
            ["ww_adventurer"] = "1H_Melee_Attack_Slice_Diagonal", ["ww_archer"] = "1H_Ranged_Shoot", ["ww_volunteer"] = "2H_Melee_Attack_Stab",
            ["ww_guard"] = "2H_Melee_Attack_Stab", ["ww_tracker"] = "1H_Melee_Attack_Chop", ["ww_runner"] = "1H_Melee_Attack_Stab", ["varek"] = "1H_Ranged_Shoot", ["maren"] = "1H_Melee_Attack_Stab",
            ["rogue_runner"] = "Dualwield_Melee_Attack_Slice", ["rogue_archer"] = "1H_Ranged_Shoot", ["rogue_thief"] = "1H_Melee_Attack_Stab",
            ["wren"] = "Spellcast_Shoot",
            ["c9_soldier"] = "1H_Melee_Attack_Slice_Diagonal", ["c9_army_archer"] = "1H_Ranged_Shoot", ["c9_battle_mage"] = "Spellcast_Shoot",
            ["c9_commander"] = "1H_Melee_Attack_Chop", ["c9_elin_mage"] = "Spellcast_Shoot", ["c9_lira_mage"] = "Spellcast_Shoot",
        };

        [MenuItem("Ashvale/Build Chapter VII people (hunters, Varek, the hamlet, the council)")]
        public static void BuildChapter7()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter7);
        }

        [MenuItem("Ashvale/Chapter 8/Build Chapter VIII people (Wren, Emberfall in winter)")]
        public static void BuildChapter8()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter8);
        }

        [MenuItem("Ashvale/Chapter 9/Build Chapter IX people (the army, her battle-mage look)")]
        public static void BuildChapter9()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter9);
        }

        [MenuItem("Ashvale/Chapter 10/Build Chapter X people (the camp, the governors)")]
        public static void BuildChapter10()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter10);
        }

        [MenuItem("Ashvale/Chapter 11/Build Chapter XI people (the ruler, the Capital's guard, the wardens)")]
        public static void BuildChapter11()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter11);
        }

        [MenuItem("Ashvale/Chapter 12/Build Chapter XII people (the Royal Guard, the lieutenants, Vane, Morwen, Nyx scarred)")]
        public static void BuildChapter12()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Chapter12);
        }

        /// <summary>The world prologue's people (Blender/tools/prologue_people.py, approved 2026-11-02): the four councillors
        /// and the hooded figure.</summary>
        public static readonly string[] Prologue = { "c0p_councillor_plains", "c0p_councillor_mountains", "c0p_councillor_sands", "c0p_councillor_sea", "c0p_hooded" };

        [MenuItem("Ashvale/Prologue/Build the prologue's people (the councillors, the hooded figure)")]
        public static void BuildPrologue()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            BuildSome(Prologue);
        }

        /// <summary>Import and build only these people (a new look, without reimporting the whole city).</summary>
        public static void BuildSome(params string[] names)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(ArtDir, "Materials");
            foreach (var n in names) Import(ArtDir + "/V_" + n + ".fbx", n, rigged: true);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            foreach (var n in names) Rigged(n);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ashvale/Build Chapter V visuals (Vellmark people → prefabs)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[C5 visuals] stop play mode first"); return; }
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(ArtDir, "Materials");
            int built = 0;
            foreach (var n in Names)
            {
                string fbx = ArtDir + "/V_" + n + ".fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) { Debug.LogWarning("[C5 visuals] missing " + fbx); continue; }
                Import(fbx, n, rigged: true);
            }
            foreach (var st in new[] { "lookout", "gunner", "helmsman", "chaplain" })
            {
                string fbx = ArtDir + "/Statue_" + st + ".fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) != null) Import(fbx, "statue", rigged: false);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            foreach (var n in Names)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "/V_" + n + ".fbx") == null) continue;
                Rigged(n); built++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[C5 visuals] built " + built + " rigged visuals.");
        }

        static Material Lit(string name, Color c, float smooth, float metal = 0f, Texture2D tex = null, Color? emission = null)
        {
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D Tex(string file)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + file);
            if (t == null) return null;
            var ti = AssetImporter.GetAtPath(TexDir + "/" + file) as TextureImporter;
            if (ti != null && (ti.filterMode != FilterMode.Point || ti.mipmapEnabled)) { ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            return t;
        }

        /// <summary>Materials by Blender name: the body texture (V_<name>_mat), and the small accessory colours by their Blender material names.</summary>
        static Dictionary<string, Material> Materials(string npc)
        {
            var d = new Dictionary<string, Material>();
            if (npc == "statue")
            {
                d["statue_stone"] = Lit("V5_StatueStone", new Color(0.5f, 0.5f, 0.47f), 0.05f); d["statue_dark"] = Lit("V5_StatueDark", new Color(0.3f, 0.3f, 0.28f), 0.05f); d["statue_moss"] = Lit("V5_StatueMoss", new Color(0.35f, 0.42f, 0.3f), 0.05f);
                foreach (var (st, b) in new[] { ("lookout", "r"), ("gunner", "b"), ("helmsman", "k"), ("chaplain", "m") }) d["V_st_" + st + "_mat"] = Lit("V5_StatueTex_" + b, Color.white, 0.05f, 0f, Tex("vm_stone_" + b + ".png"));
            }
            else d["V_" + npc + "_mat"] = Lit("V5_" + npc + "_Tex", Color.white, 0.2f, 0f, Tex("vm_" + npc + ".png"));
            var acc = new Dictionary<string, (Color, float, float, Color?)>
            {
                ["gold"] = (new Color(0.85f, 0.65f, 0.25f), 0.7f, 0.9f, null), ["silver"] = (new Color(0.8f, 0.82f, 0.85f), 0.7f, 0.9f, null), ["bronze"] = (new Color(0.6f, 0.4f, 0.2f), 0.6f, 0.8f, null), ["steel"] = (new Color(0.55f, 0.57f, 0.6f), 0.6f, 0.8f, null),
                ["wood"] = (new Color(0.4f, 0.28f, 0.16f), 0.2f, 0f, null), ["leather"] = (new Color(0.32f, 0.22f, 0.14f), 0.25f, 0f, null), ["leather_black"] = (new Color(0.12f, 0.1f, 0.1f), 0.3f, 0f, null),
                ["feather"] = (new Color(0.9f, 0.85f, 0.7f), 0.1f, 0f, null), ["feather_r"] = (new Color(0.9f, 0.2f, 0.2f), 0.1f, 0f, null), ["feather_w"] = (new Color(0.95f, 0.95f, 0.9f), 0.1f, 0f, null), ["feather_gold"] = (new Color(0.85f, 0.65f, 0.25f), 0.3f, 0.5f, null),
                ["hat_purple"] = (new Color(0.3f, 0.12f, 0.4f), 0.2f, 0f, null), ["hat_green"] = (new Color(0.2f, 0.35f, 0.2f), 0.2f, 0f, null), ["hat_navy"] = (new Color(0.08f, 0.15f, 0.3f), 0.2f, 0f, null),
                ["cape_darkred"] = (new Color(0.35f, 0.06f, 0.08f), 0.15f, 0f, null), ["cape_char"] = (new Color(0.16f, 0.16f, 0.18f), 0.15f, 0f, null), ["mask_red"] = (new Color(0.3f, 0.06f, 0.08f), 0.2f, 0f, null),
                ["patch"] = (new Color(0.3f, 0.33f, 0.25f), 0.1f, 0f, null), ["cap_brown"] = (new Color(0.3f, 0.22f, 0.15f), 0.15f, 0f, null), ["cap_grey"] = (new Color(0.25f, 0.25f, 0.27f), 0.15f, 0f, null),
                ["cape_teal"] = (new Color(0.08f, 0.35f, 0.38f), 0.15f, 0f, null), ["hair_black"] = (new Color(0.05f, 0.055f, 0.08f), 0.35f, 0f, null),
                // the Mummy Priest (Chapter II): linen wraps, the striped headcloth, glowing eyes
                ["linen"] = (new Color(0.76f, 0.69f, 0.57f), 0.05f, 0f, null), ["linen_dark"] = (new Color(0.62f, 0.55f, 0.43f), 0.05f, 0f, null),
                ["lapis"] = (new Color(0.16f, 0.29f, 0.58f), 0.3f, 0f, null), ["eye_glow"] = (new Color(1f, 0.92f, 0.55f), 0.5f, 0f, new Color(1f, 0.85f, 0.4f) * 3f),
                // the Goblin Scavenger (Chapter I): ears in his skin colour, a burlap sack
                ["goblin_skin"] = (new Color(0.37f, 0.49f, 0.24f), 0.15f, 0f, null), ["sack_burlap"] = (new Color(0.64f, 0.54f, 0.38f), 0.05f, 0f, null),
                ["scarf_rust"] = (new Color(0.6f, 0.3f, 0.2f), 0.1f, 0f, null), ["apron_cream"] = (new Color(0.85f, 0.8f, 0.7f), 0.1f, 0f, null), ["bandana_red"] = (new Color(0.6f, 0.12f, 0.1f), 0.1f, 0f, null), ["oilskin"] = (new Color(0.75f, 0.6f, 0.2f), 0.45f, 0f, null),
                // Old Mordecai Venn's staff (Ruler's Day): a crystal of ice with a cold glow
                ["ice_crystal"] = (new Color(0.65f, 0.88f, 1f), 0.8f, 0f, new Color(0.4f, 0.75f, 1f) * 1.5f),
                ["flame"] = (new Color(1f, 0.6f, 0.2f), 0.5f, 0f, new Color(1f, 0.6f, 0.2f) * 4f), ["lantern_glass"] = (new Color(1f, 0.75f, 0.4f), 0.6f, 0f, new Color(1f, 0.75f, 0.4f) * 2f),
                // Chapter VI: Nyx (ink cloak, dusk scarf, slate mask) and the prisoners' rags, wounds, chains and hair
                ["cloak_ink"] = (new Color(0.045f, 0.04f, 0.062f), 0.08f, 0f, null), ["scarf_dusk"] = (new Color(0.3f, 0.17f, 0.38f), 0.15f, 0f, null), ["mask_slate"] = (new Color(0.1f, 0.1f, 0.12f), 0.25f, 0f, null),
                ["rag_sack"] = (new Color(0.4f, 0.35f, 0.27f), 0.05f, 0f, null), ["rag_grey"] = (new Color(0.33f, 0.33f, 0.31f), 0.05f, 0f, null), ["blanket_brown"] = (new Color(0.3f, 0.22f, 0.15f), 0.05f, 0f, null),
                ["bandage"] = (new Color(0.8f, 0.76f, 0.66f), 0.1f, 0f, null), ["blood_dry"] = (new Color(0.33f, 0.07f, 0.06f), 0.2f, 0f, null), ["bruise"] = (new Color(0.25f, 0.16f, 0.3f), 0.2f, 0f, null),
                ["iron_rust"] = (new Color(0.3f, 0.21f, 0.15f), 0.45f, 0.5f, null), ["hair_dark"] = (new Color(0.1f, 0.08f, 0.07f), 0.1f, 0f, null), ["hair_grey"] = (new Color(0.58f, 0.57f, 0.55f), 0.1f, 0f, null),
                ["bone_old"] = (new Color(0.8f, 0.75f, 0.62f), 0.2f, 0f, null), ["paint_black"] = (new Color(0.04f, 0.04f, 0.05f), 0.3f, 0f, null),
                // the ten heroes (backlog 1, Blender/tools/heroes.py): each one's hair pieces in its texture's hair colour, lashes, freckles
                ["hair_hero_02"] = (new Color(0.07f, 0.06f, 0.06f), 0.05f, 0f, null), ["hair_hero_03"] = (new Color(0.86f, 0.68f, 0.36f), 0.05f, 0f, null),
                ["hair_hero_04"] = (new Color(0.07f, 0.06f, 0.06f), 0.05f, 0f, null), ["hair_hero_05"] = (new Color(0.62f, 0.22f, 0.08f), 0.05f, 0f, null),
                ["hair_hero_06"] = (new Color(0.07f, 0.06f, 0.06f), 0.05f, 0f, null), ["hair_hero_07"] = (new Color(0.86f, 0.68f, 0.36f), 0.05f, 0f, null),
                ["hair_hero_08"] = (new Color(0.45f, 0.16f, 0.08f), 0.05f, 0f, null), ["hair_hero_09"] = (new Color(0.07f, 0.06f, 0.06f), 0.05f, 0f, null),
                ["hair_hero_10"] = (new Color(0.86f, 0.86f, 0.88f), 0.05f, 0f, null),
                ["lash"] = (new Color(0.03f, 0.03f, 0.03f), 0.1f, 0f, null), ["freckle"] = (new Color(0.55f, 0.3f, 0.18f), 0.1f, 0f, null),
            };
            foreach (var kv in acc) d[kv.Key] = Lit("V5_" + kv.Key, kv.Value.Item1, kv.Value.Item2, kv.Value.Item3, null, kv.Value.Item4);
            // the Chapter I–III people brought their own accessory materials: Blender wrote their colours to mats_c123.json
            foreach (var kv in ExtraMats()) if (!d.ContainsKey(kv.Key)) d[kv.Key] = Lit("V5_" + kv.Key, kv.Value.Item1, kv.Value.Item2, kv.Value.Item3, null, kv.Value.Item4);
            return d;
        }

        static Dictionary<string, (Color, float, float, Color?)> extraMats;
        [System.Serializable] class MatJson { public string name; public float[] color; public float rough; public float metal; public float[] emit; }
        [System.Serializable] class MatList { public MatJson[] mats; }
        static Dictionary<string, (Color, float, float, Color?)> ExtraMats()
        {
            if (extraMats != null) return extraMats;
            extraMats = new Dictionary<string, (Color, float, float, Color?)>();
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(ArtDir + "/mats_c123.json");
            if (ta == null) return extraMats;
            var list = JsonUtility.FromJson<MatList>(ta.text);
            if (list?.mats == null) return extraMats;
            foreach (var m in list.mats)
            {
                if (m.color == null || m.color.Length < 3 || m.name.StartsWith("V_")) continue;   // V_… are the textured bodies, not accessories
                var c = new Color(m.color[0], m.color[1], m.color[2]);
                Color? e = m.emit != null && m.emit.Length >= 3 ? new Color(m.emit[0], m.emit[1], m.emit[2]) : (Color?)null;
                extraMats[m.name] = (c, 1f - Mathf.Clamp01(m.rough), Mathf.Clamp01(m.metal), e);
            }
            return extraMats;
        }

        internal static void Import(string path, string npc, bool rigged)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[C5 visuals] missing " + path); return; }
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
            imp.useFileScale = true; imp.globalScale = 1f;
            imp.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            imp.importAnimation = rigged;
            if (rigged)
            {
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    bool loop = c.name.Contains("Idle") || c.name.Contains("Walking") || c.name.Contains("Running") || c.name.Contains("Pose") || c.name.Contains("Blocking") || c.name.Contains("Spellcasting");
                    c.loopTime = loop; c.loopPose = false;
                    c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true; c.keepOriginalOrientation = true; c.keepOriginalPositionY = true;
                    c.name = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                }
                imp.clipAnimations = clips;
            }
            var mats = Materials(npc);
            foreach (var kv in mats)
            {
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                for (int i = 1; i <= 3; i++) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key + "." + i.ToString("000")), kv.Value);
            }
            imp.SaveAndReimport();
            // whatever Blender actually called the materials (it adds .003, .003.001… when names collide across rebuilds):
            // anything named after the body (V_<npc>_mat…) is the body texture, anything else maps by its base name
            bool more = false;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(o is Material m)) continue;
                string baseName = System.Text.RegularExpressions.Regex.Replace(m.name, @"(\.\d{3})+$", "");
                Material target = null;
                if (m.name.StartsWith("V_" + npc + "_mat")) mats.TryGetValue("V_" + npc + "_mat", out target);
                else if (npc == "statue" && m.name.StartsWith("V_st_")) mats.TryGetValue(baseName, out target);
                else mats.TryGetValue(baseName, out target);
                if (target == null || target == m) continue;
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name);
                imp.AddRemap(id, target); more = true;
            }
            // and stale remaps from earlier runs that point a body material somewhere else
            if (mats.TryGetValue("V_" + npc + "_mat", out var body))
                foreach (var kv in imp.GetExternalObjectMap())
                    if (kv.Key.type == typeof(Material) && kv.Key.name.StartsWith("V_" + npc + "_mat") && kv.Value != body) { imp.AddRemap(kv.Key, body); more = true; }
            if (more) imp.SaveAndReimport();
        }

        static AnimationClip Clip(string model, string name)
        {
            AnimationClip best = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(model))
                if (o is AnimationClip c && !c.name.StartsWith("__preview") && (c.name == name || c.name.EndsWith("|" + name))) best = c;
            return best;
        }

        internal static GameObject Rigged(string name)
        {
            string model = ArtDir + "/V_" + name + ".fbx", cp = ArtDir + "/V_" + name + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(cp) != null) AssetDatabase.DeleteAsset(cp);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
            foreach (var p in new[] { "Attack", "Die", "Revive", "Interact", "Cheer", "Sit", "Stand", "Hit" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            AnimatorState S(string n, string clip) { var st = sm.AddState(n); st.motion = Clip(model, clip) ?? Clip(model, "Idle"); return st; }
            var sIdle = S("Idle", "Idle"); var sWalk = S("Walk", "Walking_A"); var sRun = S("Run", "Running_A");
            var sAttack = S("Attack", Attack.TryGetValue(name, out var atk) ? atk : "Unarmed_Melee_Attack_Punch_A"); var sDie = S("Die", "Death_A"); var sInteract = S("Interact", "Interact");
            var sCheer = S("Cheer", "Cheer"); var sSit = S("Sit", "Sit_Chair_Idle"); var sHit = S("Hit", "Hit_A");
            sm.defaultState = sIdle;
            AnimatorStateTransition T(AnimatorState a, AnimatorState b, float dur, bool exit = false, float exitTime = 0.9f) { var t = a.AddTransition(b); t.hasExitTime = exit; t.exitTime = exitTime; t.duration = dur; return t; }
            T(sIdle, sWalk, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            T(sWalk, sIdle, 0.12f).AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            T(sWalk, sRun, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.75f, "Speed");
            T(sRun, sWalk, 0.15f).AddCondition(AnimatorConditionMode.Less, 0.75f, "Speed");
            T(sRun, sIdle, 0.12f).AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            foreach (var (st, trig, self) in new[] { (sAttack, "Attack", true), (sInteract, "Interact", false), (sCheer, "Cheer", false), (sHit, "Hit", true), (sDie, "Die", false), (sSit, "Sit", false) })
            { var t = sm.AddAnyStateTransition(st); t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = self; t.AddCondition(AnimatorConditionMode.If, 0f, trig); }
            T(sAttack, sIdle, 0.1f, true, 0.9f); T(sInteract, sIdle, 0.1f, true, 0.95f); T(sCheer, sIdle, 0.1f, true, 0.95f); T(sHit, sIdle, 0.1f, true, 0.9f);
            T(sSit, sIdle, 0.2f).AddCondition(AnimatorConditionMode.If, 0f, "Stand");
            T(sDie, sIdle, 0.2f).AddCondition(AnimatorConditionMode.If, 0f, "Revive");

            string path = VisualsDir + "/V5_" + name + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var root = new GameObject("V5_" + name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false); inst.name = "Model";
            inst.transform.localScale = Vector3.one * BodyScale;   // the KayKit body is 2.0 m tall; the world (doors, cameras, colliders) was built for 1.75 m people
            var animator = inst.GetComponent<Animator>(); if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = ac; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);   // over the old one: same asset, the NPC definitions' references survive
            EditorApplication.delayCall += () => KayKitAnimations.Upgrade(name);   // the shared clips and the full controller (after this build's prefab is written)
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
