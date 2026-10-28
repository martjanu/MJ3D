using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the Pit's three creatures (Chapter VI; Blender/tools/pit_creatures.py → Art/Resources/Creatures/
    /// Centipede, BlindFish, Bat.fbx; approved by the user 2026-10-28): the Blender palettes as Unity (sRGB) colours,
    /// matched to the approved renders, and each FBX's materials remapped onto them. CreatureVisual tints the
    /// Chitin_ / Hide_ / Fur_ ones with the enemy's colour; the bat's eyes glow. Menu "Ashvale/Chapter 6/Set Up Pit
    /// Creature Materials" (safe to run again).
    /// </summary>
    public static class PitCreatureSetup
    {
        const string Models = "Assets/_Game/Art/Resources/Creatures/";

        static readonly (string model, (string name, Color c, float emit)[] mats)[] Palettes =
        {
            ("Centipede", new[]
            {
                ("Chitin_Centipede", new Color(0.55f, 0.30f, 0.18f), 0f), ("Centipede_Band", new Color(0.25f, 0.12f, 0.08f), 0f),
                ("Centipede_Leg", new Color(0.85f, 0.70f, 0.45f), 0f), ("Centipede_Fang", new Color(0.20f, 0.16f, 0.14f), 0f),
                ("Eye_Dull", new Color(0.05f, 0.05f, 0.05f), 0f),
            }),
            ("BlindFish", new[]
            {
                ("Hide_BlindFish", new Color(0.90f, 0.86f, 0.84f), 0f), ("BlindFish_Flush", new Color(0.90f, 0.62f, 0.65f), 0f),
                ("BlindFish_Fin", new Color(0.88f, 0.85f, 0.84f), 0f), ("BlindFish_EyeSpot", new Color(0.80f, 0.73f, 0.72f), 0f),
            }),
            ("Bat", new[]
            {
                ("Fur_Bat", new Color(0.42f, 0.37f, 0.35f), 0f), ("Bat_Skin", new Color(0.32f, 0.25f, 0.24f), 0f),
                ("Bat_Membrane", new Color(0.48f, 0.36f, 0.34f), 0f), ("Pink_Bat", new Color(0.80f, 0.55f, 0.55f), 0f),
                ("Bat_Fang", new Color(0.95f, 0.95f, 0.93f), 0f), ("Eye_Glow_Red", new Color(1f, 0.30f, 0.15f), 2.5f),
            }),
        };

        [MenuItem("Ashvale/Chapter 6/Set Up Pit Creature Materials")]
        public static void Run()
        {
            foreach (var (model, list) in Palettes)
            {
                string path = Models + model + ".fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[Pit creatures] missing " + path); continue; }
                string folder = "Assets/_Game/Art/Creatures/" + model + " Materials";
                VellmarkAct2.EnsureFolder(folder);
                var mats = new Dictionary<string, Material>();
                foreach (var (n, c, e) in list) mats[n] = VellmarkAct2.MakeMat(folder, n, c, e);
                VellmarkAct2.Remap(path, mats);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Pit creatures] materials set up");
        }
    }
}
