using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Assault;
using Ashvale.Combat;
using Ashvale.Items;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI's Capital on the night of the assault (build plan steps 6–8): Scenes/Chapter11 Jungle/Capital.unity —
    /// the island and the full Capital (<see cref="CapitalShape"/>), the harbour shore under the Harbour Wall (the split at
    /// the outfall), the sewer 30 m under Ring I and II, and each mission's places: Nyx's stretch of wall and the bell
    /// tower; Ezra's Water Gate, its square and the gate street to the Iron Gate; Vaelor's roofs, the drain and the Mage
    /// Tower's roof with its ward stones; the hero's sewer, flooding tunnel, Ring II's back streets and the winch house;
    /// the square before the Golden Gate for the wardens. Stand-in looks (Chapter IX's army; the city kit) until the
    /// Capital's own models. Menu "Ashvale/Chapter 11/Build Capital (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string CapitalPath = JungleDir + "/Capital.unity";
        const string CapEnemyDir = "Assets/_Game/Data/Enemies/Capital", CapSkillDir = "Assets/_Game/Data/Skills/Capital";

        // the sewer runs 30 m down, from the outfall's shaft to the drain in Ring II where Vaelor pulls the hero out
        const float SewerY = -30f;
        static readonly Vector3[] SewerPath = { new Vector3(-68f, 0f, -236f), new Vector3(-30f, 0f, -200f), new Vector3(20f, 0f, -170f), new Vector3(60f, 0f, -118f), new Vector3(100f, 0f, -62f) };

        static Vector3 P(float r, float deg, float y = 0f) => CapitalLayout.Polar(r, deg) + Vector3.up * y;
        static Transform Mark(Transform parent, string name, Vector3 at, float yaw = 0f)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = at; t.rotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        [MenuItem("Ashvale/Chapter 11/Build Capital (scene)")]
        public static void BuildCapital()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Capital] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            foreach (var (root, name) in new[] { ("Assets/_Game/Data/Enemies", "Capital"), ("Assets/_Game/Data/Skills", "Capital") })
                if (!AssetDatabase.IsValidFolder(root + "/" + name)) AssetDatabase.CreateFolder(root, name);
            JungleItems();
            JungleQuests();
            KitSkills();
            var foes = CapitalFoes();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(JungleDir + "/Capital-Meshes");   // the city's meshes beside the scene, not in it
            Materials();
            JungleMaterials();
            Lighting();
            RenderSettings.fog = true; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 380f; RenderSettings.fogColor = new Color(0.3f, 0.32f, 0.38f);
            var dn = Object.FindFirstObjectByType<DayNightLighting>();
            if (dn != null) { var so = new SerializedObject(dn); so.FindProperty("fogStart").floatValue = 60f; so.FindProperty("fogEnd").floatValue = 380f; so.FindProperty("ambientNight").colorValue = new Color(0.1f, 0.11f, 0.16f); so.ApplyModifiedPropertiesWithoutUndo(); }

            var rootGo = new GameObject("Capital Night");
            var mgr = rootGo.AddComponent<CapitalManager>();
            var weather = rootGo.AddComponent<AssaultWeather>();
            var walk = new GameObject("Walkable").transform; walk.SetParent(rootGo.transform, false);

            // the island's ground and the shore round it; the lake beyond
            var ground = BuilderUtil.Shape(PrimitiveType.Plane, "Island Ground", walk, Vector3.zero, new Vector3(56f, 1f, 56f), mJGround, true, null, true);
            ground.layer = groundLayer; ground.isStatic = true;
            var lake = BuilderUtil.Shape(PrimitiveType.Plane, "Crown Mere", rootGo.transform, new Vector3(0f, -0.4f, 0f), new Vector3(200f, 1f, 200f), mJWater, false, null, true);
            lake.isStatic = true;
            for (int i = 0; i < 36; i++)   // the shoreline: no further than the water's edge
            {
                float a0 = i * 10f, a1 = a0 + 10f;
                Vector3 p0 = P(270f, a0), p1 = P(270f, a1), mid = (p0 + p1) / 2f;
                var b = Box("Shore " + i, walk, mid + Vector3.up * 2f, new Vector3(2f, 4f, Vector3.Distance(p0, p1) + 1f), null, wallLayer);
                b.transform.rotation = Quaternion.LookRotation(p1 - p0);
            }
            var harbourMud = new GameObject("Harbour Mud").transform; harbourMud.SetParent(walk, false);   // 30 m wide: three lanes of mud
            Vector3 mudSide = Vector3.Cross(Vector3.up, (P(250f, 200f) - P(250f, 160f)).normalized);
            for (int lane = -1; lane <= 1; lane++) MudWay(harbourMud, P(250f, 160f) + mudSide * lane * 9.5f, P(250f, 200f) + mudSide * lane * 9.5f, 11f, 4400 + lane);

            // the Capital itself: the gate street, the Water Gate's square, the winch house and the wardens' square kept
            // clear of houses; no towers on Nyx's stretch of the Harbour Wall (she walks it)
            System.Func<Vector3, bool> clear = p => (Mathf.Abs(p.x) < 16f && p.z < -140f) || (p - new Vector3(0f, 0f, -212f)).sqrMagnitude < 24f * 24f
                                                   || (p - new Vector3(20f, 0f, -132f)).sqrMagnitude < 14f * 14f || (p - new Vector3(100f, 0f, -62f)).sqrMagnitude < 12f * 12f;
            System.Func<float, float, bool> noTower = (r, a) => Mathf.Abs(r - CapitalLayout.HarbourR) < 1f && a > 125f && a < 175f;
            var city = CapitalShape.Build(rootGo.transform, Vector3.zero, true, clear, noTower);
            city.SetParent(walk, true);   // its walls and roofs are walked on (the NavMesh is baked over them)

            var night = rootGo.AddComponent<AssaultNightRunner>();
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            var marks = new GameObject("Marks").transform; marks.SetParent(rootGo.transform, false);
            var outfall = Mark(marks, "Outfall", P(CapitalLayout.HarbourR + 22f, 196f), 20f);
            AKit("AK_Outfall", walk, walk.InverseTransformPoint(outfall.position + outfall.forward * 3f), 200f, 1.6f);
            AKit("AK_OldPier", walk, walk.InverseTransformPoint(P(254f, 186f)), 0f, 1.6f);
            for (int i = 0; i < 260; i++) { var rng = new System.Random(900 + i); float a = 150f + (float)rng.NextDouble() * 60f, r = 238f + (float)rng.NextDouble() * 26f; if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 5f) continue; AKit(rng.NextDouble() < 0.6 ? "AK_Papyrus" : "AK_Rushes", walk, P(r, a), (float)rng.NextDouble() * 360f, 1.3f); }

            // ---------------- Nyx: the shore, the wall top, the bell tower
            var nyxGo = new GameObject("Mission Nyx"); nyxGo.transform.SetParent(rootGo.transform, false);
            var nyxRun = nyxGo.AddComponent<MissionRun>(); nyxRun.member = PartyMember.Nyx; nyxRun.doneFlag = AssaultStory.MissionNyx;
            float wallTop = 10.2f;
            var nyxStages = new[]
            {
                Mark(nyxGo.transform, "Nyx 1 start (shore)", P(252f, 190f), 90f),
                Mark(nyxGo.transform, "Nyx 2 start (wall top)", P(CapitalLayout.HarbourR, 132f, wallTop), 270f),
                Mark(nyxGo.transform, "Nyx 3 start (by the tower)", P(CapitalLayout.HarbourR, 156f, wallTop), 270f),
            };
            nyxRun.stages = new List<MissionStage>
            {
                new MissionStage { goal = "Along the shore, under the wall, to where Vaelor folds you up", seconds = 200f, start = nyxStages[0] },
                new MissionStage { goal = "Along the wall top, unseen, to the bell tower", seconds = 230f, start = nyxStages[1] },
                new MissionStage { goal = "The bell guard. Quietly.", seconds = 180f, start = nyxStages[2] },
            };
            Goal(nyxRun, 0, P(250f, 134f));
            Goal(nyxRun, 1, P(CapitalLayout.HarbourR, 155f, wallTop));
            var nyxM = nyxGo.AddComponent<NyxMission>(); nyxM.run = nyxRun; nyxM.foldUp = nyxStages[1];
            var guards = new List<WatchGuard>();
            guards.Add(Watcher(nyxGo.transform, foes["spear"], new[] { P(CapitalLayout.HarbourR, 138f, wallTop), P(CapitalLayout.HarbourR, 150f, wallTop) }, true));
            guards.Add(Watcher(nyxGo.transform, foes["crossbow"], new[] { P(CapitalLayout.HarbourR, 146f, wallTop), P(CapitalLayout.HarbourR, 141f, wallTop) }, true));
            guards.Add(Watcher(nyxGo.transform, foes["spear"], new[] { P(244f, 150f), P(244f, 140f) }, false));   // a shore patrol under the wall
            nyxM.guards = guards.ToArray();
            nyxM.bellGuard = Watcher(nyxGo.transform, foes["bell"], new[] { P(CapitalLayout.HarbourR, 160f, wallTop) }, true);
            nyxM.bellGuard.cone = 60f; nyxM.bellGuard.sight = 9f;
            nyxM.bellGuard.transform.rotation = Quaternion.LookRotation(P(CapitalLayout.HarbourR, 170f) - P(CapitalLayout.HarbourR, 160f));

            // ---------------- Ezra: the Water Gate, the holdout, the gate street, the Iron Gate's captain
            var ezGo = new GameObject("Mission Ezra"); ezGo.transform.SetParent(rootGo.transform, false);
            var ezRun = ezGo.AddComponent<MissionRun>(); ezRun.member = PartyMember.Ezra; ezRun.doneFlag = AssaultStory.MissionEzra;
            var ezS1 = Mark(ezGo.transform, "Ezra 1 start (the reeds)", P(246f, 174f), 0f);
            var ezS2 = Mark(ezGo.transform, "Ezra 2 start (the square)", new Vector3(0f, 0f, -206f), 0f);
            ezRun.stages = new List<MissionStage>
            {
                new MissionStage { goal = "Break the Water Gate. Hold the square until Vaelor's signal", seconds = 240f, start = ezS1 },
                new MissionStage { goal = "Up the gate street. Kill the Iron Gate's captain", seconds = 220f, start = ezS2 },
            };
            var ezM = ezGo.AddComponent<EzraMission>(); ezM.run = ezRun; ezM.enemyPrefab = enemyPrefab; ezM.captainKind = foes["captain"];
            ezM.captainAt = Mark(ezGo.transform, "Captain", new Vector3(0f, 0f, -152f), 180f);
            var bars = new GameObject("Water Gate Bars"); bars.transform.SetParent(ezGo.transform, false); bars.transform.position = CapitalLayout.WaterGate;
            AKit("AK_WaterGate", bars.transform, Vector3.zero, 0f, 1f, false);   // the portcullis, 6.2 x 8 m
            bars.layer = enemyLayer;
            var bc = bars.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 4f, 0f); bc.size = new Vector3(6.2f, 8f, 1f);
            bars.AddComponent<NavMeshObstacle>().carving = true;
            var gateBody = bars.AddComponent<Damageable>();
            ezM.gate = gateBody; ezM.gateBars = bars;
            var gateCfg = bars.AddComponent<GateHealth>(); gateCfg.health = 9000f;
            ezM.holdout = Waves(ezGo.transform, "Holdout", enemyPrefab, new[]
            {
                W(new[] { foes["spear"], foes["spear"], foes["spear"], foes["spear"] }, "Spears from the barracks lane!", new Vector3(-14f, 0f, -196f), new Vector3(14f, 0f, -196f)),
                W(new[] { foes["crossbow"], foes["crossbow"], foes["crossbow"] }, "Crossbows on the wall!", P(CapitalLayout.HarbourR - 6f, 172f), P(CapitalLayout.HarbourR - 6f, 188f)),
                W(new[] { foes["spear"], foes["spear"], foes["crossbow"], foes["spear"], foes["crossbow"] }, "They rush the square!", new Vector3(0f, 0f, -186f), new Vector3(-16f, 0f, -200f), new Vector3(16f, 0f, -200f)),
                W(new[] { foes["sergeant"], foes["spear"], foes["spear"], foes["spear"] }, "A sergeant, and a wall of shields!", new Vector3(0f, 0f, -184f), new Vector3(-5f, 0f, -186f), new Vector3(5f, 0f, -186f)),
            });
            ezM.street = Waves(ezGo.transform, "Gate Street", enemyPrefab, new[]
            {
                W(new[] { foes["knight"], foes["knight"] }, "Knights in the gate street!", new Vector3(-6f, 0f, -180f), new Vector3(6f, 0f, -175f)),
                W(new[] { foes["knight"], foes["knight"], foes["spear"] }, "", new Vector3(0f, 0f, -168f), new Vector3(-6f, 0f, -164f)),
                W(new[] { foes["knight"], foes["knight"], foes["knight"] }, "More of them, from the Iron Gate!", new Vector3(0f, 0f, -158f), new Vector3(6f, 0f, -160f)),
                W(new[] { foes["knight"], foes["knight"], foes["knight"] }, "", new Vector3(-6f, 0f, -158f), new Vector3(6f, 0f, -158f)),
            });
            ezM.rebels = Rebels(ezGo.transform, new Vector3(0f, 0f, -218f));

            // ---------------- Vaelor: the roofs, the drain, the Mage Tower
            var vaGo = new GameObject("Mission Vaelor"); vaGo.transform.SetParent(rootGo.transform, false);
            var vaRun = vaGo.AddComponent<MissionRun>(); vaRun.member = PartyMember.Vaelor; vaRun.doneFlag = AssaultStory.MissionVaelor;
            var kit = CapitalShape.Kit(out _);
            Vector3[] roofs = { P(200f, 196f), P(196f, 178f), P(200f, 163f), P(196f, 150f), P(205f, 140f) };
            var roofTops = new List<Vector3>();
            for (int i = 0; i < roofs.Length; i++)
            {
                int floors = 3;
                var h = kit.FlatHouse(walk, roofs[i], Mathf.Atan2(roofs[i].x, roofs[i].z) * Mathf.Rad2Deg + 180f, 8f, 8f, floors, "Roof " + (i + 1));
                roofTops.Add(roofs[i] + Vector3.up * City.CityKit.FlatRoofTop(floors));
            }
            var vaS1 = Mark(vaGo.transform, "Vaelor 1 start (first roof)", roofTops[0], 90f);
            var drain = new Vector3(100f, 0f, -62f);
            var vaS2 = Mark(vaGo.transform, "Vaelor 2 start (the Iron Wall)", P(CapitalLayout.IronR, 150f, 12.2f), 60f);
            var mageBase = CapitalLayout.MageTower + new Vector3(-10f, 0f, -10f);
            var vaS3 = Mark(vaGo.transform, "Vaelor 3 start (the tower's foot)", mageBase, 45f);
            vaRun.stages = new List<MissionStage>
            {
                new MissionStage { goal = "Roof to roof, unseen. Fold Nyx up onto the wall", seconds = 210f, start = vaS1 },
                new MissionStage { goal = "Follow the dust. Pull him out — then the signal", seconds = 200f, start = vaS2 },
                new MissionStage { goal = "Up the Mage Tower. Break the three ward stones", seconds = 240f, start = vaS3 },
            };
            var vaM = vaGo.AddComponent<VaelorMission>(); vaM.run = vaRun;
            for (int i = 1; i < roofTops.Count; i++) Fold(vaGo.transform, roofTops[i]);
            var crystals = new List<ManaCrystal> { Crystal(vaGo.transform, roofTops[2] + Vector3.right * 2f), Crystal(vaGo.transform, roofTops[4] + Vector3.left * 2f) };
            vaM.foldNyx = Use(vaGo.transform, vaRun, 0, roofTops[4] + Vector3.forward * 2f, 1.2f, "Opening a portal on the shore below", null);
            // stage 2: over the Iron Wall to the drain in Ring II
            Fold(vaGo.transform, P(CapitalLayout.IronR - 10f, 140f));
            Fold(vaGo.transform, P(CapitalLayout.IronR - 22f, 128f));
            Fold(vaGo.transform, drain + new Vector3(-6f, 0f, -14f));
            var dust = Dust(vaGo.transform, drain);
            vaM.drainDust = dust;
            vaM.pull = Use(vaGo.transform, vaRun, 1, drain, 1.2f, "A portal, down through the drain", null);
            vaM.flash = Use(vaGo.transform, vaRun, 1, drain + new Vector3(3f, 0f, 3f), 1f, "The signal", null);
            crystals.Add(Crystal(vaGo.transform, P(CapitalLayout.IronR - 22f, 132f)));
            // stage 3: the Mage Tower's roof
            float towerTop = 40.2f;
            Fold(vaGo.transform, CapitalLayout.MageTower + Vector3.up * towerTop);
            var stones = new List<MissionUse>();
            for (int i = 0; i < 3; i++)
            {
                var at = CapitalLayout.MageTower + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 4f + Vector3.up * towerTop;
                var u = Use(vaGo.transform, vaRun, 2, at, 4f, "Breaking the ward stone", null);
                AKit("AK_WardStone", u.transform, Vector3.zero, i * 40f, 1f, false);
                stones.Add(u);
            }
            vaM.wardStones = stones.ToArray();
            vaM.crystals = crystals.ToArray();
            vaM.mages = Waves(vaGo.transform, "Battle-mages", enemyPrefab, new[]
            {
                W(new[] { foes["mage"], foes["mage"] }, "Battle-mages on the stairs!", CapitalLayout.MageTower + new Vector3(5f, towerTop, 5f)),
                W(new[] { foes["mage"], foes["mage"] }, "Two more!", CapitalLayout.MageTower + new Vector3(-5f, towerTop, 5f)),
                W(new[] { foes["mage"], foes["mage"] }, "", CapitalLayout.MageTower + new Vector3(5f, towerTop, -5f)),
            });
            var ward = new GameObject("Iron Gate Ward"); ward.transform.SetParent(vaGo.transform, false); ward.transform.position = CapitalLayout.IronGate;
            AKit("AK_WardVeil", ward.transform, Vector3.zero, 0f, 1f, false);   // 7 x 10 m, a veil in a lattice of runes
            ward.AddComponent<WardPulse>();
            vaM.ward = ward;

            // ---------------- the hero: the sewer, the flood, Ring II, the winch house
            var heGo = new GameObject("Mission Hero"); heGo.transform.SetParent(rootGo.transform, false);
            var heRun = heGo.AddComponent<MissionRun>(); heRun.member = PartyMember.Hero; heRun.doneFlag = AssaultStory.MissionHero;
            var sewer = Sewer(walk);
            var heS1 = Mark(heGo.transform, "Hero 1 start (the shaft)", SewerPath[0] + Vector3.up * SewerY, 45f);
            var heS2 = Mark(heGo.transform, "Hero 2 start (past the grate)", SewerPath[2] + Vector3.up * SewerY + new Vector3(6f, 0f, 6f), 45f);
            var pullOut = Mark(heGo.transform, "Hero 3 start (a Ring II street)", drain + new Vector3(2f, 0f, 2f), 225f);
            var winchAt = new Vector3(20f, 0f, -132f);
            var heS4 = Mark(heGo.transform, "Hero 4 start (the winch house door)", winchAt + new Vector3(0f, 0f, 7f), 180f);
            heRun.stages = new List<MissionStage>
            {
                new MissionStage { goal = "Through the sewer to the rusted grate under the first wall", seconds = 240f, start = heS1 },
                new MissionStage { goal = "The water's rising. Turn the valves", seconds = 180f, start = heS2 },
                new MissionStage { goal = "Through Ring II's back streets to the winch house", seconds = 210f, start = pullOut },
                new MissionStage { goal = "Hold the winch house until the ward breaks. Open the Iron Gate", seconds = 240f, start = heS4 },
            };
            var heM = heGo.AddComponent<HeroMission>(); heM.run = heRun; heM.pullOut = pullOut;
            Goal(heRun, 2, winchAt + new Vector3(0f, 0f, 7f));
            heM.keg = Use(heGo.transform, heRun, 0, Vector3.Lerp(SewerPath[1], SewerPath[2], 0.3f) + new Vector3(-7f, SewerY, 4f), 1.5f, "Taking the powder keg", null);
            AKit("AK_PowderKeg", heM.keg.transform, Vector3.zero, 30f, 1f, false);
            heM.grate = Use(heGo.transform, heRun, 0, SewerPath[2] + Vector3.up * SewerY - new Vector3(3f, 0f, 2f), 1.5f, "Setting the keg against the grate", null);
            heM.grateBars = Bars(heGo.transform, SewerPath[2] + Vector3.up * SewerY, Quaternion.LookRotation(SewerPath[2] - SewerPath[1]));
            heM.valveA = Use(heGo.transform, heRun, 1, Vector3.Lerp(SewerPath[2], SewerPath[3], 0.45f) + new Vector3(-2.5f, SewerY, 0f), 2.5f, "Turning the valve", "The wheel squeals round. Some of the water stops.");
            heM.valveB = Use(heGo.transform, heRun, 1, Vector3.Lerp(SewerPath[3], SewerPath[4], 0.5f) + new Vector3(2.5f, SewerY, 0f), 2.5f, "Turning the valve", "The second valve. The roar drops — a little.");
            Valve(heM.valveA.transform, SewerPath[2], SewerPath[3]);
            Valve(heM.valveB.transform, SewerPath[3], SewerPath[4]);
            heM.exitGrate = Bars(heGo.transform, SewerPath[4] + Vector3.up * SewerY, Quaternion.LookRotation(SewerPath[4] - SewerPath[3]));
            var flood = new GameObject("Flood Water"); flood.transform.SetParent(heGo.transform, false);
            flood.transform.position = Vector3.Lerp(SewerPath[2], SewerPath[4], 0.5f) + Vector3.up * (SewerY - 0.3f);
            for (int i = 1; i + 1 < SewerPath.Length; i++)   // the water fills the tunnel from the grate's leg on, wall to wall (the camera sees in)
            {
                Vector3 a = SewerPath[i], b = SewerPath[i + 1];
                var w = AssaultKitSetup.Piece("AK_FloodWater", flood.transform, Vector3.zero, Quaternion.identity, new Vector3(0.69f, 1f, (Vector3.Distance(a, b) + 3f) / 10f), false);
                if (w != null) w.transform.SetPositionAndRotation(new Vector3((a.x + b.x) / 2f, flood.transform.position.y, (a.z + b.z) / 2f), Quaternion.LookRotation(b - a));
            }
            var rw = flood.AddComponent<RisingWater>(); rw.low = SewerY - 0.3f; rw.high = SewerY + 1.6f;
            heM.flood = rw;
            heM.sewerThings = Waves(heGo.transform, "Sewer Things", enemyPrefab, new[]
            {
                W(new[] { foes["crawler"], foes["crawler"] }, "", Vector3.Lerp(SewerPath[0], SewerPath[1], 0.6f) + Vector3.up * SewerY, Vector3.Lerp(SewerPath[1], SewerPath[2], 0.3f) + Vector3.up * SewerY),
                W(new[] { foes["crawler"], foes["crawler"], foes["crawler"] }, "", Vector3.Lerp(SewerPath[1], SewerPath[2], 0.8f) + Vector3.up * SewerY),
            }, JungleCreature.Kind.Crawler);
            heM.streets = Waves(heGo.transform, "Ring II Streets", enemyPrefab, new[]
            {
                W(new[] { foes["spear"], foes["spear"] }, "", new Vector3(80f, 0f, -86f)),
                W(new[] { foes["spear"], foes["crossbow"] }, "", new Vector3(55f, 0f, -112f)),
                W(new[] { foes["sergeant"], foes["spear"] }, "", new Vector3(36f, 0f, -126f)),
            });
            WinchHouse(walk, winchAt);
            heM.barDoor = Use(heGo.transform, heRun, 3, winchAt + new Vector3(0f, 0f, 4.2f), 2f, "Dropping the bar", null);
            heM.winch = Use(heGo.transform, heRun, 3, winchAt + new Vector3(0f, 0f, -1.5f), 4f, "Winding the winch", null);
            heM.winchHouse = Waves(heGo.transform, "Winch Crew", enemyPrefab, new[] { W(new[] { foes["spear"], foes["spear"], foes["sergeant"] }, "The winch crew!", winchAt + new Vector3(-2f, 0f, -2f), winchAt + new Vector3(2f, 0f, -2f)) });
            heM.doorBreakers = Waves(heGo.transform, "At the Door", enemyPrefab, new[]
            {
                W(new[] { foes["spear"], foes["spear"] }, "They're breaking through the shutters!", winchAt + new Vector3(-3f, 0f, -3f)),
                W(new[] { foes["knight"], foes["spear"] }, "", winchAt + new Vector3(3f, 0f, -3f)),
            });
            heM.wardShimmer = ward;

            night.nyx = nyxRun; night.ezra = ezRun; night.vaelor = vaRun; night.hero = heRun;
            NightLamps(walk);

            // ---------------- the wardens' square, before the Golden Gate
            var wf = new GameObject("Wardens").AddComponent<WardensFight>();
            wf.transform.SetParent(rootGo.transform, false);
            wf.enemyPrefab = enemyPrefab; wf.knight = foes["warden_knight"]; wf.mage = foes["warden_mage"]; wf.archer = foes["warden_archer"];
            wf.knightAt = Mark(wf.transform, "Knight", new Vector3(0f, 0f, -96f), 180f);
            wf.mageAt = Mark(wf.transform, "Mage", new Vector3(-14f, 0f, -98f), 180f);
            wf.archerAt = Mark(wf.transform, "Archer", new Vector3(16f, 0f, -94f), 180f);
            wf.magePosts = new[] { new Vector3(-14f, 0f, -98f), new Vector3(14f, 0f, -100f), new Vector3(0f, 0f, -104f) };
            wf.archerPosts = new[] { new Vector3(16f, 0f, -94f), new Vector3(-18f, 0f, -94f) };
            wf.bodySpots = new[] { Mark(wf.transform, "Hero", new Vector3(0f, 0f, -126f)), Mark(wf.transform, "Ezra", new Vector3(-3f, 0f, -128f)), Mark(wf.transform, "Nyx", new Vector3(3f, 0f, -128f)), Mark(wf.transform, "Vaelor", new Vector3(0f, 0f, -131f)) };
            var bodyGo = new GameObject("Party Body (template)");
            bodyGo.transform.SetParent(wf.transform, false);
            bodyGo.layer = LayerMask.NameToLayer("Default");
            bodyGo.AddComponent<NavMeshAgent>();
            bodyGo.AddComponent<Damageable>();
            bodyGo.AddComponent<StatusEffects>();
            bodyGo.AddComponent<Player.CharacterAnimator>();
            wf.bodyPrefab = bodyGo.AddComponent<PartyBody>();
            bodyGo.SetActive(false);
            wf.rewards = new[] { C11Cuirass, C11Staff, C11Needle };   // the knight's, the mage's, the archer's

            // NavMesh: the island, the streets, the wall tops, the roofs, the tower top, the sewer
            var surface = walk.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = JungleDir + "/NavMesh-Capital.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);

            var mso = new SerializedObject(mgr);
            mso.FindProperty("night").objectReferenceValue = night;
            mso.FindProperty("wardens").objectReferenceValue = wf;
            mso.FindProperty("weather").objectReferenceValue = weather;
            mso.FindProperty("outfall").objectReferenceValue = outfall;
            mso.FindProperty("wardensStart").objectReferenceValue = wf.bodySpots[0];
            mso.ApplyModifiedPropertiesWithoutUndo();

            ScenePacker.Pack(scene, JungleDir + "/Capital-Scatter.asset");   // the plain kit pieces out of the scene file too
            EditorSceneManager.SaveScene(scene, CapitalPath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == CapitalPath)) scenes.Add(new EditorBuildSettingsScene(CapitalPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Capital] scene built: " + CapitalPath);
        }

        // ================================================================= pieces

        /// <summary>The night's lights (the city at night in the rain): lamps up the gate street and along Ring II's way to
        /// the winch house and the Golden Gate's square, braziers on the Harbour Wall's walk.</summary>
        static void NightLamps(Transform walk)
        {
            var kit = CapitalShape.Kit(out _);
            for (int i = 0; i < 6; i++)
                for (int side = -1; side <= 1; side += 2)
                    kit.Lamp(walk, new Vector3(side * 9f, 0f, -220f + i * 14f), side > 0 ? 270f : 90f, out _);
            Vector3[] ring2 = { new Vector3(92f, 0f, -70f), new Vector3(70f, 0f, -98f), new Vector3(48f, 0f, -118f), new Vector3(30f, 0f, -126f), new Vector3(-10f, 0f, -120f), new Vector3(10f, 0f, -108f), new Vector3(-12f, 0f, -96f), new Vector3(12f, 0f, -92f) };
            foreach (var p in ring2) kit.Lamp(walk, p, 0f, out _);
            for (float a = 128f; a <= 200f; a += 8f)
                Ashvale.Canopy.CanopyFire.Add(walk, P(CapitalLayout.HarbourR + 1f, a, 10.4f), 0.15f, 0.3f, false, a % 16f < 8f);
        }

        static void Goal(MissionRun run, int stage, Vector3 at)
        {
            var g = new GameObject("Goal " + run.member + " " + (stage + 1)); g.transform.SetParent(run.transform, false); g.transform.position = at;
            var rp = g.AddComponent<ReachPoint>(); rp.run = run; rp.stage = stage;
        }

        static WatchGuard Watcher(Transform parent, EnemyDefinition def, Vector3[] round, bool wall)
        {
            var e = (EnemyAI)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab"), parent);
            e.transform.position = round[0];
            var so = new SerializedObject(e); so.FindProperty("definition").objectReferenceValue = def; so.ApplyModifiedPropertiesWithoutUndo();
            e.name = "Watch " + def.displayName;
            var tele = e.transform.Find("Telegraph");
            if (tele != null)   // the strike's ring: shown only while the guard winds up (EnemyAI)
            {
                float d = def.isRanged ? 1.6f : (def.attackRange + 0.5f) * 2f / def.scale; tele.localScale = new Vector3(d, 0.01f, d);
                if (tele.TryGetComponent(out Renderer tr)) tr.enabled = false;
            }
            if (def.visualPrefab != null)   // dressed as EnemyFactory dresses a spawned enemy: the guard's model, not the prefab's capsule
            {
                foreach (var n in new[] { "Body", "Facing" }) { var c = e.transform.Find(n); if (c != null && c.TryGetComponent(out Renderer r)) r.enabled = false; }
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(def.visualPrefab, e.transform);
                vis.name = "Visual"; vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;
                if (e.GetComponent<Player.CharacterAnimator>() == null) e.gameObject.AddComponent<Player.CharacterAnimator>();
            }
            var w = e.gameObject.AddComponent<WatchGuard>(); w.round = round; w.onWall = wall;
            return w;
        }

        static MissionUse Use(Transform parent, MissionRun run, int stage, Vector3 at, float hold, string verb, string doneLine)
        {
            var g = new GameObject("Use: " + verb); g.transform.SetParent(parent, false); g.transform.position = at;
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 0.9f; c.center = Vector3.up * 0.8f;
            var u = g.AddComponent<MissionUse>(); u.run = run; u.stage = stage; u.holdSeconds = hold; u.verb = verb; u.doneLine = doneLine;
            return u;
        }

        static FoldPoint Fold(Transform parent, Vector3 at)
        {
            var g = new GameObject("Fold Point"); g.transform.SetParent(parent, false); g.transform.position = at;
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 1.2f; c.center = Vector3.up * 0.8f;
            return g.AddComponent<FoldPoint>();
        }

        static ManaCrystal Crystal(Transform parent, Vector3 at)
        {
            var g = AKit("AK_ManaCrystal", parent, Vector3.zero, 0f, 1f, false) ?? new GameObject("Crystal");
            if (g.transform.parent != parent) g.transform.SetParent(parent, false);
            g.name = "Mana Crystal"; g.transform.position = at;
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 0.8f;
            l.type = LightType.Point; l.range = 4f; l.intensity = 2f; l.color = PortalCast.Fold; l.shadows = LightShadows.None;
            return g.AddComponent<ManaCrystal>();
        }

        static ParticleSystem Dust(Transform parent, Vector3 at)
        {
            var g = new GameObject("Drain Dust"); g.transform.SetParent(parent, false); g.transform.position = at;
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.startLifetime = 4f; main.startSpeed = 2.5f; main.startSize = 1.6f; main.startColor = new Color(0.65f, 0.6f, 0.52f, 0.5f); main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.6f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Smoke, VFX.VfxBlend.Alpha, 1f);
            AKit("AK_StreetDrain", parent, parent.InverseTransformPoint(at), 0f, 1f);
            return ps;
        }

        static MissionWaves Waves(Transform parent, string name, EnemyAI prefab, MissionWaves.Wave[] waves, JungleCreature.Kind behaviour = JungleCreature.Kind.Plain)
        {
            var g = new GameObject("Waves: " + name); g.transform.SetParent(parent, false);
            var m = g.AddComponent<MissionWaves>(); m.enemyPrefab = prefab; m.waves = waves;
            for (int i = 0; i < m.waves.Length; i++) m.waves[i].behaviour = behaviour;
            return m;
        }

        static MissionWaves.Wave W(EnemyDefinition[] kinds, string line, params Vector3[] at) => new MissionWaves.Wave { kinds = kinds, line = line, at = at };

        /// <summary>The Water Gate leader picked in Chapter X and a few surviving rebels (stand-in looks: X's people).</summary>
        static RebelAlly[] Rebels(Transform parent, Vector3 post)
        {
            var list = new List<RebelAlly>();
            string[] looks = { "V5_c10_aldren", "V5_c10_fenn", "V5_c10_kip", "V5_c10_rebel_a" };
            for (int i = 0; i < looks.Length; i++)
            {
                var go = new GameObject("Rebel " + i); go.transform.SetParent(parent, false);
                go.transform.position = post + new Vector3(-4.5f + i * 3f, 0f, -3f);
                var agent = go.AddComponent<NavMeshAgent>(); agent.radius = 0.4f;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + looks[i] + ".prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_ww_volunteer.prefab");
                if (src != null) { var v = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform); v.transform.localPosition = Vector3.zero; }
                go.AddComponent<Player.CharacterAnimator>();
                var r = go.AddComponent<RebelAlly>(); r.post = go.transform.position;
                go.SetActive(false);
                list.Add(r);
            }
            return list.ToArray();
        }

        static GameObject Bars(Transform parent, Vector3 at, Quaternion facing)
        {
            var g = new GameObject("Grate"); g.transform.SetParent(parent, false); g.transform.position = at; g.transform.rotation = facing;
            AKit("AK_SewerGrate", g.transform, Vector3.zero, 0f, 1f, false);   // six rusted bars in a riveted frame, 3.6 x 3.2 m
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 1.6f, 0f); bc.size = new Vector3(3.6f, 3.2f, 0.5f);
            g.AddComponent<NavMeshObstacle>().carving = true;
            return g;
        }

        /// <summary>The sewer: Chapter XI's brick tunnel (AK_SewerTunnel, 4 m a piece) along <see cref="SewerPath"/>, each leg
        /// running 1.5 m past its bends so the legs overlap; walkways either side of the channel, the shaft down from the
        /// street at the outfall end, a brick end wall at either end, light falling through a few street drains. The tunnel
        /// is walked and walled by invisible boxes.</summary>
        static Transform Sewer(Transform walk)
        {
            var s = new GameObject("Sewer").transform; s.SetParent(walk, false);
            for (int i = 0; i + 1 < SewerPath.Length; i++)
            {
                Vector3 a = SewerPath[i] + Vector3.up * SewerY, b = SewerPath[i + 1] + Vector3.up * SewerY, mid = (a + b) / 2f, dir = (b - a).normalized;
                var rot = Quaternion.LookRotation(b - a);
                float len = Vector3.Distance(a, b) + 3f;
                Hidden("Walkways " + i, s, mid + Vector3.down * 0.5f, new Vector3(7f, 1f, len), rot, groundLayer);
                for (int side = -1; side <= 1; side += 2) Hidden("Wall " + i, s, mid + rot * new Vector3(side * 4f, 2f, 0f), new Vector3(1f, 4f, len), rot, wallLayer);
                // the kit's walls and vault are single-sided (the camera above looks in): shadow-only lids keep the sky out
                ShadowLid("Lid " + i, s, mid + Vector3.up * 4.9f, new Vector3(9.4f, 0.4f, len), rot);
                for (int side = -1; side <= 1; side += 2) ShadowLid("Lid " + i, s, mid + rot * new Vector3(side * 4.1f, 2.2f, 0f), new Vector3(0.6f, 5.4f, len), rot);
                int n = Mathf.CeilToInt(len / 4f); float step = len / n;
                for (int k = 0; k < n; k++)
                    AssaultKitSetup.Piece("AK_SewerTunnel", s, a - dir * 1.5f + dir * (step * (k + 0.5f)), rot, new Vector3(1f, 1f, step / 4f));
                var l = new GameObject("Drain Light " + i).AddComponent<Light>(); l.transform.SetParent(s, false); l.transform.position = mid + Vector3.up * 3.6f;
                l.type = LightType.Point; l.range = 7f; l.intensity = 0.8f; l.color = new Color(0.55f, 0.6f, 0.75f); l.shadows = LightShadows.None;
            }
            // the shaft at the outfall (the hero's way down, its rungs against the end wall) and the two end walls
            Vector3 first = (SewerPath[1] - SewerPath[0]).normalized, last = (SewerPath[4] - SewerPath[3]).normalized;
            Hidden("Shaft Floor", s, SewerPath[0] + Vector3.up * (SewerY - 0.5f), new Vector3(6f, 1f, 6f), Quaternion.identity, groundLayer);
            AssaultKitSetup.Piece("AK_SewerShaft", s, SewerPath[0] + Vector3.up * SewerY, Quaternion.LookRotation(-first), Vector3.one);
            AssaultKitSetup.Piece("AK_SewerEnd", s, SewerPath[0] + Vector3.up * SewerY - first * 1.6f, Quaternion.LookRotation(first), Vector3.one);
            AssaultKitSetup.Piece("AK_SewerEnd", s, SewerPath[4] + Vector3.up * SewerY + last * 1.6f, Quaternion.LookRotation(-last), Vector3.one);
            Hidden("End Wall 0", s, SewerPath[0] + Vector3.up * (SewerY + 2f) - first * 1.9f, new Vector3(8f, 4f, 0.6f), Quaternion.LookRotation(first), wallLayer);
            Hidden("End Wall 1", s, SewerPath[4] + Vector3.up * (SewerY + 2f) + last * 1.9f, new Vector3(8f, 4f, 0.6f), Quaternion.LookRotation(last), wallLayer);
            return s;
        }

        /// <summary>An invisible box collider (world position and rotation, its size in metres): the sewer's floors and walls.</summary>
        static void Hidden(string name, Transform parent, Vector3 at, Vector3 size, Quaternion rot, int layer)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(at, rot);
            g.AddComponent<BoxCollider>().size = size;
            g.layer = layer; g.isStatic = true;
        }

        /// <summary>A box that only casts shadows (never seen, no collider): the sewer's lid against the moon and the sun.</summary>
        static void ShadowLid(string name, Transform parent, Vector3 at, Vector3 size, Quaternion rot)
        {
            var g = BuilderUtil.Shape(PrimitiveType.Cube, name, parent, at, size, mJGround, false, rot);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            g.isStatic = true;
        }

        /// <summary>A sluice valve (AK_Valve) at a valve's use point, its pipe toward the nearer wall of the leg a → b.</summary>
        static void Valve(Transform use, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; d.y = 0f; d.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, d);
            Vector3 toWall = Vector3.Dot(use.position - a, side) >= 0f ? side : -side;
            var v = AssaultKitSetup.Piece("AK_Valve", use, Vector3.zero, Quaternion.identity, Vector3.one, false);
            if (v != null) v.transform.rotation = Quaternion.LookRotation(-toWall);   // its front (the wheel) away from the wall
        }

        /// <summary>The winch house by the Iron Gate (inside Ring II): four walls, a door to the street, the winch's wheel.</summary>
        static void WinchHouse(Transform walk, Vector3 c)
        {
            var kit = CapitalShape.Kit(out _);
            Vector3 a = c + new Vector3(-5f, 0f, -4f), b = c + new Vector3(5f, 0f, -4f), d = c + new Vector3(5f, 0f, 4f), e = c + new Vector3(-5f, 0f, 4f);
            kit.WallSegment(walk, a, b, 5f, 0.6f);
            kit.WallSegment(walk, b, d, 5f, 0.6f);
            kit.WallSegment(walk, e, a, 5f, 0.6f);
            kit.WallSegment(walk, d, c + new Vector3(1.4f, 0f, 4f), 5f, 0.6f);
            kit.WallSegment(walk, c + new Vector3(-1.4f, 0f, 4f), e, 5f, 0.6f);
            var winch = AKit("AK_Winch", walk, c + new Vector3(0f, 0f, -2.5f), 0f, 1f);   // the drum and its great wheel
            if (winch != null) winch.name = "Winch";
        }

        // ================================================================= data

        /// <summary>The Three's own skills (approximations of the agreed moves on the existing spell kinds).</summary>
        static void KitSkills()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Skills.SkillDefinition Make(string id, string name, string desc, string label, Color c, Skills.SkillKind kind, System.Action<Skills.SkillDefinition> set)
            {
                string path = CapSkillDir + "/" + id + ".asset";
                var sk = AssetDatabase.LoadAssetAtPath<Skills.SkillDefinition>(path);
                if (sk == null) { sk = ScriptableObject.CreateInstance<Skills.SkillDefinition>(); AssetDatabase.CreateAsset(sk, path); }
                sk.id = id; sk.displayName = name; sk.description = desc; sk.shortLabel = label; sk.color = c; sk.kind = kind;
                sk.radius = 0f; sk.knockback = 0f; sk.stunSeconds = 0f; sk.rootSeconds = 0f; sk.healAmount = 0f; sk.critChance = 0.05f;
                set(sk);
                EditorUtility.SetDirty(sk);
                string icon = "Assets/_Game/Art/Resources/SkillIcons/" + id + ".png";
                if (AssetImporter.GetAtPath(icon) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
                { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
                if (db != null)
                {
                    var so = new SerializedObject(db); var list = so.FindProperty("skills");
                    bool have = false; for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == sk) have = true;
                    if (!have) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sk; so.ApplyModifiedPropertiesWithoutUndo(); }
                }
                return sk;
            }
            Make(PartyKit.Charge, "Charge", "Ezra drives forward through the line, shoulder first.", "CH", new Color(0.95f, 0.7f, 0.4f), Skills.SkillKind.Blink, s => { s.range = 9f; s.manaCost = 25f; s.cooldown = 6f; s.castTime = 0.1f; });
            Make(PartyKit.WarCry, "War Cry", "A roar that knocks the nearest back and leaves them reeling.", "WC", new Color(0.95f, 0.6f, 0.35f), Skills.SkillKind.Nova, s => { s.radius = 5f; s.baseDamage = 260f; s.stunSeconds = 1.2f; s.knockback = 3f; s.manaCost = 30f; s.cooldown = 10f; s.castTime = 0.2f; });
            Make(PartyKit.GroundSlam, "Ground Slam", "The greatsword into the stones: everything close is thrown down.", "GS", new Color(0.8f, 0.6f, 0.4f), Skills.SkillKind.Nova, s => { s.radius = 4f; s.baseDamage = 520f; s.stunSeconds = 0.8f; s.knockback = 2f; s.manaCost = 40f; s.cooldown = 8f; s.castTime = 0.5f; });
            Make(PartyKit.PoisonCut, "Poison Cut", "A quick cut with a stained blade; the wound drinks.", "PC", new Color(0.45f, 0.8f, 0.4f), Skills.SkillKind.Drain, s => { s.range = 3f; s.baseDamage = 380f; s.drainShare = 0.3f; s.manaCost = 20f; s.cooldown = 4f; s.castTime = 0.1f; s.style = Skills.SpellStyle.Shadow; });
            Make(PartyKit.Smoke, "Smoke", "A cracked vial: smoke all round, and everyone in it chokes and stumbles.", "SM", new Color(0.55f, 0.55f, 0.6f), Skills.SkillKind.Nova, s => { s.radius = 5f; s.baseDamage = 0f; s.stunSeconds = 2.2f; s.manaCost = 30f; s.cooldown = 14f; s.castTime = 0.2f; });
            Make(PartyKit.PortalShield, "Portal Shield", "A disc of the fold before him: blows go in, and come out somewhere else.", "PS", new Color(0.7f, 0.45f, 1f), Skills.SkillKind.WardOfThorns, s => { s.duration = 8f; s.healAmount = 2400f; s.baseDamage = 0f; s.manaCost = 45f; s.cooldown = 16f; s.castTime = 0.3f; });
        }

        /// <summary>The Capital's people to fight (level 95–100; stand-in looks from Chapter IX's army) and the wardens.</summary>
        static Dictionary<string, EnemyDefinition> CapitalFoes()
        {
            string was = enemyDir;
            enemyDir = CapEnemyDir;
            var d = new Dictionary<string, EnemyDefinition>();
            try
            {
                EnemyDefinition F(string key, string id, string name, string look, float hp, float dmg, float speed, float armor, int xp)
                {
                    var e = Person(id, name, CapitalLooks.Of(look), hp, dmg, speed, armor, xp);
                    d[key] = e;
                    return e;
                }
                F("spear", "c11_guard_spear", "Capital Spearman", CapitalLooks.Spear, 1100f, 72f, 3.8f, 30f, 120).attackRange = 1.8f;
                var cb = F("crossbow", "c11_guard_crossbow", "Capital Crossbowman", CapitalLooks.Crossbow, 850f, 64f, 3.4f, 15f, 110);
                cb.isRanged = true; cb.attackRange = 14f; cb.projectileSpeed = 24f;
                var sg = F("sergeant", "c11_guard_sergeant", "Capital Sergeant", CapitalLooks.Sergeant, 2400f, 96f, 3.6f, 55f, 260);
                sg.role = EnemyRole.Captain; sg.auraRadius = 9f;
                F("bell", "c11_guard_bell", "Bell Guard", CapitalLooks.BellGuard, 700f, 40f, 3f, 10f, 80);
                F("knight", "c11_knight", "Capital Knight", CapitalLooks.Knight, 1900f, 92f, 3.6f, 70f, 220).attackRange = 1.9f;
                var mg = F("mage", "c11_battle_mage", "Battle-mage", CapitalLooks.BattleMage, 1200f, 88f, 3.4f, 20f, 200);
                mg.isRanged = true; mg.attackRange = 13f; mg.attackType = DamageType.Fire; mg.projectileColor = new Color(1f, 0.5f, 0.2f);
                var cap = F("captain", "c11_iron_captain", "Captain of the Iron Gate", CapitalLooks.Captain, 26000f, 150f, 3.6f, 90f, 2500);
                cap.scale = 1.4f; cap.attackRange = 2.6f; cap.knockback = 3f; cap.relentless = true; cap.windup = 0.9f;
                var cr = Animal("c11_crawler", "Sewer Crawler", CreatureKind.Centipede, "SewerCrawler", new Color(0.78f, 0.74f, 0.7f), 900f, 70f, 4.5f, 10f, 140);
                cr.scale = 1.6f; d["crawler"] = cr;
                foreach (var (key, id, name, look, kind) in new[] { ("warden_knight", "c11_warden_knight", "The Golden Knight", CapitalLooks.WardenKnight, 0), ("warden_mage", "c11_warden_mage", "The Lightbinder", CapitalLooks.WardenMage, 1), ("warden_archer", "c11_warden_archer", "The Gatewatch", CapitalLooks.WardenArcher, 2) })
                {
                    var w = F(key, id, name, look, WardensFight.WardenHealth, 170f, kind == 0 ? 3.4f : 3.8f, kind == 0 ? 140f : 50f, 0);
                    w.relentless = true; w.leashRange = 80f; w.aggroRange = 40f; w.tags = CreatureTag.Boss;
                    w.scale = kind == 0 ? 1.35f : 1.15f;
                    if (kind > 0) { w.isRanged = true; w.attackRange = kind == 1 ? 12f : 18f; w.attackType = kind == 1 ? DamageType.Holy : DamageType.Physical; w.projectileSpeed = 26f; w.projectileColor = kind == 1 ? new Color(1f, 0.95f, 0.7f) : new Color(0.8f, 0.85f, 0.95f); }
                    else { w.attackRange = 2.8f; w.knockback = 2.5f; }
                }
                // the tier on the guards: a little on the rank and file, more on sergeants and knights, the captain's half the time
                var tier = CapitalTier();
                var common = CapitalLoot("Loot_c11_guard", 40, 90, tier, 0.04f, 0f);
                var officer = CapitalLoot("Loot_c11_officer", 120, 220, tier, 0.12f, 0.1f);
                var captainLoot = CapitalLoot("Loot_c11_captain", 900, 1400, tier, 0.5f, 0.25f);
                foreach (var key in new[] { "spear", "crossbow", "bell", "mage" }) d[key].lootTable = common;
                d["sergeant"].lootTable = officer; d["knight"].lootTable = officer; d["captain"].lootTable = captainLoot;
                foreach (var e in d.Values) EditorUtility.SetDirty(e);
            }
            finally { enemyDir = was; }
            return d;
        }
    }
}
