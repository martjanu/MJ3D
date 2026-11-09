using System.Collections.Generic;
using Ashvale.Cinematics;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The world prologue's scene (2026-11-02; Docs/Ashvale/ashvale-prologue-plan.md), "Ashvale/Prologue/Build the Prologue
    /// scene": the land of Aldane from above (Art/Resources/Prologue/PRW_*, Blender/tools/prologue_world.py) at the origin,
    /// three ships on the Pale Sea, the councillors' four spots on the map itself; and, out past the fog, the sets: the
    /// Throne Hall long ago (Chapter XII's hall, dusty, with the four high chairs), the hungry village and the crystal mine
    /// (as in "Her past"), and the experiment workshop (the PRP_* props). A <see cref="PrologueStage"/> holds the marks.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string PrologueDir = "Assets/_Game/Scenes/Prologue", ProloguePath = PrologueDir + "/Prologue.unity";
        const string PR = "Assets/_Game/Art/Resources/Prologue/";
        static readonly Vector3 HallAt = new Vector3(3000f, 0f, 0f), VillageAt = new Vector3(3150f, 0f, 0f), MineAt = new Vector3(3300f, 0f, 0f), ShopAt = new Vector3(3450f, 0f, 0f);

        [MenuItem("Ashvale/Prologue/Build the Prologue scene")]
        public static void BuildPrologue()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Prologue] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            if (!AssetDatabase.IsValidFolder(PrologueDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Prologue");

            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(PrologueDir + "/Prologue-Meshes");
            // dawn over the land; the sets have their own lamps
            var sunGo = new GameObject("Sun"); var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f, 0.86f, 0.7f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(28f, 60f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.46f, 0.46f, 0.5f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 160f; RenderSettings.fogEndDistance = 900f;
            RenderSettings.fogColor = new Color(0.78f, 0.74f, 0.72f);
            CanopyKitSetup.Run();   // the Keep kit's materials (its hall is Chapter XII's)
            piers.Clear();
            kKit = CapitalShape.Kit(out kGold);

            var rootGo = new GameObject("The Prologue");
            var stage = rootGo.AddComponent<PrologueStage>();
            rootGo.transform.position = HallAt + new Vector3(0f, 0f, -40f);
            var marks = new GameObject("Marks").transform; marks.SetParent(rootGo.transform, false);

            PrologueWorld(stage, marks);
            PrologueHall(stage, marks);
            PrologueVillage(stage, marks);
            PrologueMine(stage, marks);
            PrologueWorkshop(stage, marks);

            Spawn(rootGo.transform, GameSession.ArrivePrologue, Vector3.zero, 0f);
            Spawn(rootGo.transform, "gallery", Vector3.zero, 0f);

            EditorSceneManager.SaveScene(scene, ProloguePath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == ProloguePath)) scenes.Add(new EditorBuildSettingsScene(ProloguePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Prologue] scene built: " + ProloguePath);
        }

        // ================================================================= the land of Aldane

        static void PrologueWorld(PrologueStage stage, Transform marks)
        {
            var world = new GameObject("Aldane").transform;
            foreach (var n in new[] { "PRW_Land", "PRW_Water", "PRW_Forests", "PRW_Jungle", "PRW_Towns", "PRW_Capital", "PRW_Marks" })
            {
                var g = Model(PR + n + ".fbx", world, Vector3.zero, 0f);
                if (g == null) continue;
                g.transform.rotation = AssetDatabase.LoadAssetAtPath<GameObject>(PR + n + ".fbx").transform.rotation;
                if (n == "PRW_Land") foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mf.gameObject.layer = groundLayer; }
            }
            stage.world = world;
            Physics.SyncTransforms();
            Vector3 P(string place) { foreach (var t in world.GetComponentsInChildren<Transform>(true)) if (t.name == "PRW_Mark_" + place) return t.position; return Vector3.zero; }
            Vector3 Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 400f, Vector3.down, out var hit, 800f, 1 << groundLayer) ? hit.point : p;

            // three ships on the Pale Sea, under sail
            var ships = new List<Transform>();
            Vector3 sea = P("PaleSea");
            foreach (var (dx, dz, yaw) in new[] { (-30f, 10f, 40f), (25f, -20f, 200f), (5f, 45f, 300f) })
            {
                var s = Model(PR + "PRW_Ship.fbx", world, sea + new Vector3(dx, 0f, dz), yaw);
                if (s != null) { s.isStatic = false; s.name = "Ship"; ships.Add(s.transform); }
            }
            stage.ships = ships.ToArray();

            // the councillors' spots on the map: each in his own land, the camera on the near side and his land behind him
            Vector3 ash = P("Ashvale"), lake = P("Lake"), grey = P("Greyspine"), sunwell = P("Sunwell"), salt = P("Saltreach");
            Transform Land(string name, Vector3 at, Vector3 towardCamera)
            {
                towardCamera.y = 0f; at = Ground(at);
                return Mark(marks, "Land: " + name, at, Quaternion.LookRotation(towardCamera.normalized).eulerAngles.y);
            }
            stage.lands = new[]
            {
                Land("the plains", Vector3.Lerp(lake, ash, 0.45f), ash - lake),
                Land("the mountains", grey + (ash - grey).normalized * 70f, ash - grey),
                Land("the sands", sunwell + (sunwell - sea).normalized * 34f, (sunwell - sea)),
                Land("the sea", salt + (salt - sea).normalized * 8f + Vector3.Cross(Vector3.up, (salt - sea).normalized) * 10f, salt - sea),
            };
        }

        // ================================================================= the Throne Hall, long ago

        static void PrologueHall(PrologueStage stage, Transform marks)
        {
            var g = new GameObject("The Throne Hall (long ago)").transform;
            const float S = 1.6f;
            float hallW = 13f * S, hallD = 32f * S;
            Vector3 hall = HallAt;
            Room(g, "The Throne Hall", hall, hallW, hallD, FHall, "S");
            KStrip(g, "Runner (faded)", hall + new Vector3(0f, 0.01f, -hallD / 2f), hall + new Vector3(0f, 0.01f, hallD / 2f - 8f), 3.4f, "KW_Runner", 4f, 2f);
            Vector3 throne = hall + new Vector3(0f, 0f, hallD / 2f - 4f);
            Piece("KW_Dais", g, throne, 180f, new Vector3(0f, 0.3f, 0f), new Vector3(8.3f, 0.6f, 8f)).name = "The Dais";
            Model(KP("KP_Throne", KW + "KW_Table.fbx"), g, throne + Vector3.up * 0.6f, 180f, 1f);
            bool rose = AssetDatabase.LoadAssetAtPath<GameObject>(KW + "KP_RoseWindow.fbx") != null;
            if (rose) Model(KW + "KP_RoseWindow.fbx", g, throne + new Vector3(0f, 3.2f, 5.6f), 180f, 1.2f);
            for (int i = 0; i < 7; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = hall + new Vector3(s * hallW * 0.32f, 0f, -hallD / 2f + 6f + i * (hallD - 14f) / 6f);
                    Column(g, c, 1.5f);
                    if (i % 2 == 1) Model(PR + "PRP_Cobweb.fbx", g, c + new Vector3(-s * 0.5f, 5.2f, 0f), s < 0 ? 90f : 270f, 1.4f);
                }
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) Banner(g, hall + new Vector3(s * (hallW / 2f - 0.6f), 2.4f, -hallD / 2f + 8f + i * 10f), s < 0 ? 90f : 270f);
            // the four high chairs round the empty throne, two a side below the dais, facing the aisle
            string[] chairs = { "PRP_HighChair_Plains", "PRP_HighChair_Mountains", "PRP_HighChair_Sands", "PRP_HighChair_Sea" };
            stage.chairs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? -1f : 1f; float back = i % 2 == 0 ? 3.5f : 7f;
                Vector3 at = throne + new Vector3(s * 3.8f, 0f, -back);
                float yaw = s < 0 ? 90f : 270f;
                Model(PR + chairs[i] + ".fbx", g, at, yaw, 1f, true, new Vector3(1.2f, 2.8f, 1.2f));
                stage.chairs[i] = Mark(marks, "Chair: " + chairs[i], at, yaw);
            }
            // long ago and left to the dust: sheets over the side benches, cobwebs, a grey light
            foreach (var (x, z) in new[] { (-8f, -12f), (8.4f, -4f), (-8.2f, 6f) }) Model(PR + "PRP_DustSheet.fbx", g, hall + new Vector3(x, 0f, z), x * 7f, 1.1f);
            Lamp(g, throne + new Vector3(0f, 8f, 2f), 24f, 2.2f, new Color(0.86f, 0.84f, 0.8f));
            Lamp(g, hall + new Vector3(0f, 7f, -6f), 30f, 1.6f, new Color(0.8f, 0.8f, 0.82f));
            Lamp(g, hall + new Vector3(0f, 6f, -20f), 26f, 1.2f, new Color(0.7f, 0.68f, 0.75f));
            stage.throne = Mark(marks, "Throne", throne, 180f);
            stage.throneSeat = Mark(marks, "Throne Seat", throne + Vector3.up * 0.6f, 180f);
            stage.hallDoor = Mark(marks, "Hall Door", hall + new Vector3(0f, 0f, -hallD / 2f + 1f), 0f);
        }

        // ================================================================= the village and the mine (as in "Her past")

        static void PrologueVillage(PrologueStage stage, Transform marks)
        {
            var h = new GameObject("The Village").transform;
            Vector3 village = VillageAt;
            Floor(h, "Village Ground", village, 44f, 34f, FMeadow);
            KStrip(h, "Village Lane", village + new Vector3(-18f, 0.01f, 0f), village + new Vector3(18f, 0.01f, 0f), 4f, "KW_LaneTile", 4f, 4f);
            foreach (var (x, z, yaw) in new[] { (-10f, 7f, 180f), (0f, 8f, 190f), (10f, 7f, 170f), (-8f, -8f, 0f), (8f, -8f, 10f) }) kKit.Shack(h, village + new Vector3(x, 0f, z), yaw, 6f, 5f);
            kKit.Crate(h, village + new Vector3(1f, 0f, 1.6f), 0f, true); kKit.Crate(h, village + new Vector3(2f, 0f, 1.2f), 30f, false);
            Model("Assets/_Game/Art/Kenney/FantasyTown/cart.fbx", h, village + new Vector3(4f, 0f, 2.2f), 90f, 1.6f);
            for (int i = 0; i < 6; i++) kKit.Tree(h, village + new Vector3(-20f + i * 8f, 0f, 15f), 1f);
            Lamp(h, village + Vector3.up * 10f, 40f, 2.0f, new Color(1f, 0.85f, 0.75f));
            stage.village = Mark(marks, "Village", village, 0f);
            stage.villageDoor = Mark(marks, "Village Door", village + new Vector3(0f, 0f, 4.6f), 180f);
        }

        static void PrologueMine(PrologueStage stage, Transform marks)
        {
            var h = new GameObject("The Mine").transform;
            Vector3 mine = MineAt;
            Floor(h, "Mine Floor", mine, 26f, 26f, FCave);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineSupport.fbx", h, mine + new Vector3(-4f, 0f, -2f), 0f, 1.4f);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineSupport.fbx", h, mine + new Vector3(4f, 0f, -2f), 0f, 1.4f);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineCart.fbx", h, mine + new Vector3(6f, 0f, -5f), 30f, 1.2f);
            foreach (var (x, z) in new[] { (-8f, 6f), (8f, 7f), (-10f, -4f), (11f, -2f) }) Model("Assets/_Game/Art/ForestKit/FK_RockHill.fbx", h, mine + new Vector3(x, 0f, z), x * 9f, 1.1f);
            for (int i = 0; i < 9; i++) Model("Assets/_Game/Art/Props/Mine/MK_CrystalCluster.fbx", h, mine + new Vector3(-6f + (i % 4) * 4f, 0f, 3f + (i / 4) * 2.6f), i * 47f, 1.2f + (i % 3) * 0.2f);
            Lamp(h, mine + new Vector3(0f, 2f, 4f), 16f, 3.2f, new Color(0.6f, 0.35f, 1f));
            Lamp(h, mine + new Vector3(-2f, 2.4f, -1f), 10f, 1.6f, new Color(1f, 0.7f, 0.4f));
            stage.mine = Mark(marks, "Mine", mine, 0f);
        }

        // ================================================================= the experiment workshop

        static void PrologueWorkshop(PrologueStage stage, Transform marks)
        {
            var h = new GameObject("The Workshop").transform;
            Vector3 w = ShopAt;
            Room(h, "The Workshop", w, 16f, 12f, FDark, "S");
            Vector3 bench = w + new Vector3(-3f, 0f, 2.5f), burnt = w + new Vector3(4f, 0f, 2f), table = w + new Vector3(0f, 0f, -2.5f);
            Model(PR + "PRP_WorkBench.fbx", h, bench, 0f, 1f, true, new Vector3(2.4f, 1f, 0.9f));
            Model(PR + "PRP_ScorchMark.fbx", h, burnt, 30f, 1.4f);
            Model(PR + "PRP_BenchBurnt.fbx", h, burnt, 10f, 1f);
            Model(PR + "PRP_ToolRack.fbx", h, w + new Vector3(-3f, 0f, 5.6f), 180f);
            Model(PR + "PRP_ShelfJars.fbx", h, w + new Vector3(-7.6f, 0f, 0f), 90f);
            Model(PR + "PRP_Crucible.fbx", h, w + new Vector3(1.2f, 0f, 3.6f), 0f);
            Model(PR + "PRP_CrystalBroken.fbx", h, w + new Vector3(6.4f, 0f, 4.6f), 20f);
            Model(PR + "PRP_ScorchMark.fbx", h, w + new Vector3(-5.6f, 0f, -3.6f), 75f, 0.9f);
            Model(PR + "PRP_ClothTable.fbx", h, table, 0f, 1f, true, new Vector3(1.8f, 0.7f, 0.9f));
            Model(PR + "PRP_Cobweb.fbx", h, w + new Vector3(-7.6f, 4.4f, 5.6f), 135f, 1.2f);
            Lamp(h, w + new Vector3(1.2f, 1.4f, 3.6f), 8f, 2.4f, new Color(0.62f, 0.35f, 1f));     // the crucible's violet
            Lamp(h, w + new Vector3(-3f, 2.6f, 1.6f), 9f, 1.8f, new Color(1f, 0.72f, 0.42f));       // a candle over the bench
            Lamp(h, table + Vector3.up * 2.4f, 7f, 1.8f, new Color(1f, 0.78f, 0.5f));
            stage.workshop = Mark(marks, "Workshop", w, 0f);
            stage.bench = Mark(marks, "Bench", bench, 0f);
            stage.burntBench = Mark(marks, "Burnt Bench", burnt, 0f);
            stage.clothTable = Mark(marks, "Cloth Table", table, 0f);
        }
    }
}
