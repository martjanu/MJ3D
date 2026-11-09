using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VI's opening sets in the Pit scene (backlog 57, 2026-11-08), far off to the side and switched off until
    /// their scenes play (<see cref="Ashvale.Cinematics.PitCouncilScene"/>, <see cref="Ashvale.Cinematics.PitRideScene"/>):
    /// <list type="bullet">
    /// <item><b>Council Hall</b> — the Crown Council's hall, laid out as Chapter VII's (the same four seats, the same
    /// shadows): stone walls with high windows, columns, banners, the long table and its ring of candles, moonlight.</item>
    /// <item><b>Prison Road</b> — the ride in: a dirt road over bare ground and low hills, dead trees, and at its end the
    /// Pit as it looks from outside — one squat stone house (Chapter VI's own pieces, PitKit "outside").</item>
    /// </list>
    /// </summary>
    public static class PitOpeningSets
    {
        const string Scene = "Assets/_Game/Scenes/Chapter6 Pit/Pit.unity";
        const string AV = "Assets/_Game/Art/Props/Ashvale/", MD = "Assets/_Game/Art/Kenney/MiniDungeon/", PK = "Assets/_Game/Art/Resources/PitKit/";
        public static readonly Vector3 HallAt = new Vector3(-4000f, 0f, 0f), RoadAt = new Vector3(-4200f, 0f, 0f);

        [MenuItem("Ashvale/Chapter 6/Build Opening Sets")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[PitOpening] not in Play mode"); return; }
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var old = GameObject.Find("Opening Sets");
            if (old != null) Object.DestroyImmediate(old);
            var sets = new GameObject("Opening Sets").transform;
            CouncilHall(sets);
            PrisonRoad(sets);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PitOpening] built the opening sets");
        }

        static void CouncilHall(Transform sets)
        {
            const string CK = CouncilHallOwnPass.Dir;   // the Keep's own set (the interiors audit, 2026-11-09)
            var hall = new GameObject("Council Hall").transform;
            hall.SetParent(sets, false); hall.position = HallAt;
            for (int x = -2; x <= 2; x++)
                for (int z = -4; z <= 3; z++) Prop(CK + "CK_FloorStone.fbx", hall, new Vector3(x * 2f, 0f, z * 2f), 0f, Vector3.one);
            for (int i = -2; i <= 2; i++)
                for (int k = 0; k < 2; k++)
                {
                    Prop(CK + "CK_Wall.fbx", hall, new Vector3(i * 2f, k * 3.4f, 7.2f), 180f, Vector3.one);
                    if (i != 0 || k == 1) Prop(CK + "CK_Wall.fbx", hall, new Vector3(i * 2f, k * 3.4f, -9.2f), 0f, Vector3.one);
                }
            for (int i = -4; i <= 3; i++)
                for (int k = 0; k < 2; k++)
                {
                    string piece = CK + (k == 1 && (i & 1) == 0 ? "CK_WallWindow.fbx" : "CK_Wall.fbx");
                    Prop(piece, hall, new Vector3(-5.2f, k * 3.4f, i * 2f), 90f, Vector3.one);
                    Prop(piece, hall, new Vector3(5.2f, k * 3.4f, i * 2f), -90f, Vector3.one);
                }
            for (int i = 0; i < 4; i++)
            {
                float z = -6f + i * 4f;
                Prop(CK + "CK_Column.fbx", hall, new Vector3(-3.6f, 0f, z), 0f, Vector3.one * 4f);
                Prop(CK + "CK_Column.fbx", hall, new Vector3(3.6f, 0f, z), 0f, Vector3.one * 4f);
            }
            Prop(CK + "CK_Banner.fbx", hall, new Vector3(-1.6f, 2.2f, 8.0f), 0f, Vector3.one * 3f);   // hung inward (until 2026-11-09 they hung behind the wall)
            Prop(CK + "CK_Banner.fbx", hall, new Vector3(1.6f, 2.2f, 8.0f), 0f, Vector3.one * 3f);   // hung inward (until 2026-11-09 they hung behind the wall)
            Prop(CK + "CK_Table.fbx", hall, new Vector3(0f, 0f, -0.3f), 90f, Vector3.one * 2.4f);
            Prop(CK + "CK_Table.fbx", hall, new Vector3(0f, 0f, 1.8f), 90f, Vector3.one * 2.4f);
            Prop(CK + "CK_CandleCrown.fbx", hall, new Vector3(0f, 0.74f, 0.75f), 0f, Vector3.one * 0.45f);
            Prop(CK + "CK_Candlestick.fbx", hall, new Vector3(-1f, 0.7f, 4.3f), 0f, Vector3.one * 0.6f);
            Prop(CK + "CK_Candlestick.fbx", hall, new Vector3(1f, 0.7f, 4.3f), 0f, Vector3.one * 0.6f);
            Light(hall, new Vector3(0f, 1.6f, 0.75f), new Color(1f, 0.62f, 0.32f), 4f, 0.6f);
            Light(hall, new Vector3(-1f, 1.6f, 4.3f), new Color(1f, 0.6f, 0.3f), 2.5f, 0.7f);
            Light(hall, new Vector3(1f, 1.6f, 4.3f), new Color(1f, 0.6f, 0.3f), 2.5f, 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                var moon = new GameObject("Moonlight").AddComponent<Light>();
                moon.transform.SetParent(hall, false);
                moon.transform.localPosition = new Vector3(s * 5f, 5.4f, s * 2f);
                moon.transform.localRotation = Quaternion.LookRotation(new Vector3(-s * 4.5f, -5f, -s * 1f));
                moon.type = LightType.Spot; moon.spotAngle = 38f; moon.range = 12f; moon.intensity = 3f;
                moon.color = new Color(0.55f, 0.66f, 0.95f); moon.shadows = LightShadows.Soft;
            }
            hall.gameObject.SetActive(false);
        }

        /// <summary>The road runs along +Z to the house at its end (local z = 60).</summary>
        static void PrisonRoad(Transform sets)
        {
            var road = new GameObject("Prison Road").transform;
            road.SetParent(sets, false); road.position = RoadAt;
            for (int x = -2; x <= 2; x++)
                for (int z = -1; z <= 4; z++) Prop(PK + "PK_GroundPatch.fbx", road, new Vector3(x * 20f, -0.02f, z * 20f), (x * 7 + z * 3) % 4 * 90f, Vector3.one);
            for (int i = 0; i < 6; i++) Prop(PK + "PK_RoadDirt.fbx", road, new Vector3(0f, 0.01f, -6f + i * 12f), 0f, Vector3.one);
            var house = Prop(PK + "PK_PrisonHouse.fbx", road, new Vector3(0f, 0f, 64f), 0f, Vector3.one);
            if (house != null) house.name = "Prison House";
            // bare hills to both sides, dead trees here and there
            Vector3[] hills = { new Vector3(-14f, 0f, 10f), new Vector3(16f, 0f, 22f), new Vector3(-18f, 0f, 40f), new Vector3(12f, 0f, 52f), new Vector3(-10f, 0f, 70f), new Vector3(20f, 0f, 72f) };
            for (int i = 0; i < hills.Length; i++) Prop(PK + "PK_Hillock.fbx", road, hills[i], i * 37f, Vector3.one * (1f + (i % 3) * 0.35f));
            Vector3[] trees = { new Vector3(-5f, 0f, 4f), new Vector3(6f, 0f, 18f), new Vector3(-6.5f, 0f, 33f), new Vector3(5.5f, 0f, 46f), new Vector3(-4.5f, 0f, 57f) };
            for (int i = 0; i < trees.Length; i++) Prop(PK + "PK_DeadTree.fbx", road, trees[i], i * 71f, Vector3.one * (0.9f + (i % 2) * 0.3f));
            // night (the same night "Taken" sends the cart out): a cold moon, a warm lamp at the door
            var sun = new GameObject("Moon").AddComponent<Light>();
            sun.transform.SetParent(road, false);
            sun.transform.localRotation = Quaternion.Euler(32f, -35f, 0f);
            sun.type = LightType.Directional; sun.intensity = 0.35f; sun.color = new Color(0.55f, 0.65f, 0.95f); sun.shadows = LightShadows.Soft;
            Light(road, new Vector3(0.95f, 1.9f, 64f - 2.9f), new Color(1f, 0.62f, 0.32f), 8f, 2.2f);
            road.gameObject.SetActive(false);
        }

        static GameObject Prop(string path, Transform parent, Vector3 local, float yaw, Vector3 scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("[PitOpening] missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = scale;
            return go;
        }

        static Light Light(Transform parent, Vector3 local, Color c, float range, float intensity)
        {
            var l = new GameObject("Lamp Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }
    }
}
