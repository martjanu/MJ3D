using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Wildwood;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The mandatory tasks' pieces in Chapter VII's regions (backlog 72–73; <see cref="WildTasks"/>): their quests and
    /// items, and what stands in the scene for each. Where a piece still waits for its own Blender model it is put
    /// from the forest kit's "tasks" group (Blender/tools/forest_kit.py, approved 2026-11-10; before that kit stand-ins): the raft, the gate bars, the rope bridge's boards, the
    /// barricade, the hives, the stakes, the bell lines, the carved marks, and the eel-catcher's and runner's looks.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        /// <summary>The tasks' quests (new ids; one flag each) and things (quest items, and the warden's four pieces).</summary>
        static void MakeTasks()
        {
            Quest(WildTasks.QRiver, "The Alder", "The river is too deep and too fast to wade. Nyx's map says the deer know where to cross; and an old ferry landing is marked upstream. Get across.",
                  "", WildTasks.RiverCrossed, "Cross the Alder", 250);
            Quest(WildTasks.QPost, "The Bridge Post", "One bridge crosses the Cleft, and the road wardens hold it: a bar across its far end, lifted only for their own. Take a warden down where the others can't see (a blow from behind knocks him out; or kill him), search him for his cap, tabard, gloves and boots, put them on, and walk up to the bar like a {man} with nothing to hide.",
                  "", WildTasks.PostPassed, "Take a warden's gear and cross the Cleft's bridge as one of them", 300);
            Quest(WildTasks.QBridge, "Splitrock", "The rope bridge over Splitrock hangs in ribbons. Its ropes hold; it wants new planks, and rope to lash them down. Woodcutters would have both.",
                  "", WildTasks.BridgeMended, "Mend the rope bridge", 250);
            Quest(WildTasks.QBarricade, "The Barricade", "The woodcutters and the hunt have walled the valley and barred the gate from the far side. They won't open it for you. They would leave it for a bear: there's one denned in the eastern hills, and wild hives in the western meadow.",
                  "", WildTasks.BarricadePassed, "Get through the barricade", 300);
            Quest(WildTasks.QEel, "The Eel-Catcher", "A belt of quaking bog lies across the fen, and it swallows whoever walks it blind. Nyx wrote that the eel-catcher knows the way, and owes her. Her hut stands at the fen's southern edge, east of the way in: where the track forks, take the right-hand way. Her map shows it as a little house.",
                  WildTasks.EelCatcherNpc, WildTasks.HerbGiven, "Learn the way across the bog from the eel-catcher", 250);
            Quest(WildTasks.QBog, "The Safe Path", "The eel-catcher has tied her rags to the old stakes. Follow them across the bog, rag to rag. Where there's no rag there's no ground.",
                  "", WildTasks.BogCrossed, "Cross the bog by the eel-catcher's path", 300);
            Quest(WildTasks.QBells, "Varek's Bells", "Varek Thorne has strung cords of bells across the dell that leads to the hill. Each can be cut at its post. Walk into one, and the whole wood hears it.",
                  "", WildTasks.BellsDown, "Cut every bell line in the dell", 250);
            Quest(WildTasks.QMarks, "Nyx's Marks", "Four posts stand before the hill, each with the same four signs: wolf, moon, raven, eye. Nyx's marks are cut somewhere in the old wood, and each one shows its place in the row. Find all four.",
                  "", WildTasks.MarksFound, "Find Nyx's four marks in the old wood", 300);

            ItemDefinition Thing(string id, string name, string desc, string iconFrom, Color c)
            {
                string path = ForageItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = name; d.description = desc; d.category = ItemCategory.Quest; d.slot = EquipSlot.None;
                d.value = 0; d.weight = 0.5f; d.maxStack = 1; d.iconColor = c; d.shortLabel = "Q";
                var own = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
                var from = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + iconFrom + ".asset");
                d.icon = own != null ? own : from != null ? from.icon : null;   // (its own icon once drawn; a like item's until then)
                EditorUtility.SetDirty(d);
                return d;
            }
            ItemDefinition Gear(string id, string name, string desc, string from)
            {
                var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + from + ".asset");
                if (src == null) { Debug.LogWarning("[Wildwood] gear to copy is missing: " + from); return null; }
                string path = ForageItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                EditorUtility.CopySerialized(src, d);
                d.name = id; d.id = id; d.displayName = name; d.description = desc; d.canRollRarity = false; d.value = 4;
                d.requirements = new Ashvale.Stats.StatRequirement[0];   // anyone can pull a dead man's coat on: the disguise must never be out of reach
                d.role = GearRole.Any;
                var own = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
                if (own != null) d.icon = own;
                d.iconColor = new Color(0.45f, 0.5f, 0.25f);
                EditorUtility.SetDirty(d);
                return d;
            }
            var made = new List<ItemDefinition>
            {
                Thing(WildTasks.Rope, "Coil of Rope", "A good length of tarred rope. Enough to lash a raft together, or a bridge's boards.", "item_sunpriest_rope", new Color(0.6f, 0.5f, 0.3f)),
                Thing(WildTasks.Planks, "Bundle of Planks", "Sawn planks tied in a bundle, heavy on the shoulder. Woodcutters' work.", "item_ship_plank", new Color(0.6f, 0.45f, 0.28f)),
                Thing(WildTasks.Honeycomb, "Honeycomb", "A dripping comb from a wild hive. It smells of summer from ten paces. Click it to lay it down where you stand, as bait.", "item_fest_honey_cake", new Color(0.95f, 0.75f, 0.2f)),
                Thing(WildTasks.Fenwort, "Fenwort", "A grey-green herb with a bitter smell, from the island in the fen's mere. The eel-catcher wants it for her hands.", "item_cave_herb", new Color(0.5f, 0.65f, 0.45f)),
                Gear(WildTasks.WardenGear[0], "Road Warden's Cap", "A road warden's boiled-leather cap with the yellow band. One of four pieces: with the tabard, gloves and boots, you pass for one of the watch from a little way off.", "item_leather_cap"),
                Gear(WildTasks.WardenGear[1], "Road Warden's Tabard", "An olive tabard with the road watch's yellow band, over a padded coat. One of four pieces of a warden's gear.", "item_studded_vest"),
                Gear(WildTasks.WardenGear[2], "Road Warden's Gloves", "Stiff gauntlet gloves, olive cuffs. One of four pieces of a warden's gear.", "item_leather_gloves"),
                Gear(WildTasks.WardenGear[3], "Road Warden's Boots", "Heavy road boots, nailed soles. One of four pieces of a warden's gear.", "item_leather_boots"),
            };
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in made)
            {
                if (it == null) continue;
                bool have = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == it) have = true;
                if (have) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform Spot(Transform parent, string name, Vector3 local, float yaw = 0f)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        static QuestPickup Pickup(Transform parent, Vector3 local, string id, string item, string line, GameObject visual)
        {
            var g = new GameObject("Pickup " + id) { layer = interactLayer };
            g.transform.SetParent(parent, false); g.transform.localPosition = local;
            g.AddComponent<SphereCollider>().radius = 0.9f;
            var p = g.AddComponent<QuestPickup>();
            p.id = id; p.itemId = item; p.line = line; p.visual = visual;
            return p;
        }

        static void HillTasks(int index, Transform t, WildwoodMap.Shape s, WildwoodRegion region)
        {
            switch (index)
            {
                case WildwoodStory.Road: RoadTaskPieces(t, s, region); break;
                case WildwoodStory.Pines: PinesTaskPieces(t, s, region); break;
                case WildwoodStory.Marsh: FenTaskPieces(t, s, region); break;
                case WildwoodStory.OldForest: OldWoodTaskPieces(t, s, region); break;
            }
        }

        // ----------------------------------------------------------------- 1: the Alder and the bridge's post

        static void RoadTaskPieces(Transform t, WildwoodMap.Shape s, WildwoodRegion region)
        {
            region.gameObject.AddComponent<RoadTasks>();
            var alder = s.Find(WildwoodMap.Alder);
            // the rope: a coil on a peg in the hut by the river (the hut's door faces its own +Z)
            var hut = HillHuts[0][0];
            Vector3 peg = G(s, hut.x, hut.y) + Quaternion.Euler(0f, hut.z, 0f) * new Vector3(1.45f, 1.45f, 2.34f);   // (outside, on the front wall beside the door)
            Pickup(t, peg, "rope_r1", WildTasks.Rope, "A coil of tarred rope on a peg by the door. You sling it over your shoulder.", Kit("FK_RopeCoil", t, peg, hut.z, 1f, false));
            // the old ferry landing: the log stack on the south bank; the raft (FK_Raft, its origin on the water)
            float x = WildwoodMap.RaftSouth.x, zMid = alder.ZAt(x), half = alder.width * 0.5f;
            var root = new GameObject("Ferry Landing").transform; root.SetParent(t, false);
            var logs = Kit("FK_LogPile", root, G(s, x - 4f, zMid - half - 7f), 80f, 1.3f);
            if (logs != null) Solid(logs, new Vector3(2.6f, 1.3f, 3.1f));
            var raft = new GameObject("Raft").transform; raft.SetParent(root, false);
            Kit("FK_Raft", raft, Vector3.zero, 0f, 1f, false);
            var landing = new GameObject("Raft Landing") { layer = interactLayer };
            landing.transform.SetParent(root, false); landing.transform.localPosition = G(s, x, zMid - half - 3.5f);
            landing.AddComponent<SphereCollider>().radius = 1.6f;
            var rl = landing.AddComponent<RaftLanding>();
            rl.raft = raft; rl.logs = logs;
            rl.south = Spot(root, "South Bank", G(s, x, zMid - half - 3.5f), 0f);
            rl.north = Spot(root, "North Bank", G(s, x + 1f, zMid + half + 3.5f), 0f);
            rl.raftSouth = Spot(root, "Raft South", new Vector3(x + 2.4f, alder.water + 0.05f, zMid - half + 1.6f), 15f);
            rl.raftNorth = Spot(root, "Raft North", new Vector3(x + 3.2f, alder.water + 0.05f, zMid + half - 1.6f), 15f);
            // the bar across the bridge's north end, and its warden on the far side
            Vector2 bridge = WildwoodMap.Bridge;
            Vector3 a = G(s, 39.3f, bridge.y - 6.2f), b = G(s, 40.9f, bridge.y + 6.2f);
            var gate = new GameObject("Post Gate");
            gate.transform.SetParent(t, false); gate.transform.localPosition = b + Vector3.up * 0.05f; gate.transform.localRotation = Quaternion.LookRotation(b - a);
            var ob = gate.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(4.6f, 2.6f, 0.9f); ob.center = new Vector3(0f, 1.3f, 0f); ob.carving = true;
            var pg = gate.AddComponent<PostGate>();
            var pivot = Spot(gate.transform, "Bar", new Vector3(-1.9f, 1.0f, 0f));
            Kit("FK_GatePosts", gate.transform, new Vector3(0f, -0.05f, 0f), 0f, 1f, false);   // (its pin is at the pivot: Blender +X is Unity -X)
            Kit("FK_GateBar", pivot, Vector3.zero, 0f, 1f, false);
            // (where a hand finds the chain: with no warden left at the bar the hero lifts it himself)
            var handle = new GameObject("Bar Handle") { layer = interactLayer };
            handle.transform.SetParent(gate.transform, false); handle.transform.localPosition = new Vector3(-1.2f, 1.0f, 0f);
            handle.AddComponent<SphereCollider>().radius = 1.3f;
            pg.bar = pivot;
            Patrol(t, new[] { HunterKind.Guard }, true, false, G(s, 41.6f, bridge.y + 11.5f), G(s, 40.5f, bridge.y));
        }

        // ----------------------------------------------------------------- 2: Splitrock and the barricade

        static void PinesTaskPieces(Transform t, WildwoodMap.Shape s, WildwoodRegion region)
        {
            // the rope bridge: a deck to walk on (blocked until it's mended); FK_RopeBridge / FK_RopeBridgeBroken (13.2 m
            // between their posts, the deck's top at their origin; the broken one's deck hangs down the north wall)
            Vector2 c = WildwoodMap.RopeBridge;
            Vector3 a = G(s, c.x, c.y - 6.6f), b = G(s, c.x, c.y + 6.6f);
            var deck = BuilderUtil.Shape(PrimitiveType.Cube, "Bridge Deck", t, (a + b) * 0.5f + Vector3.down * 0.15f, new Vector3(1.7f, 0.3f, (b - a).magnitude + 1.5f), null, true, Quaternion.LookRotation(b - a), true);
            deck.GetComponent<Renderer>().enabled = false; deck.layer = groundLayer; deck.isStatic = true;
            var rb = new GameObject("Rope Bridge") { layer = interactLayer };
            rb.transform.SetParent(t, false); rb.transform.localPosition = (a + b) * 0.5f; rb.transform.localRotation = Quaternion.LookRotation(b - a);
            var ob = rb.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(2.6f, 3f, (b - a).magnitude - 2.5f); ob.center = new Vector3(0f, 1.2f, 0f); ob.carving = true;
            var bc = rb.AddComponent<BoxCollider>(); bc.size = new Vector3(2.2f, 1.6f, (b - a).magnitude + 2f); bc.center = new Vector3(0f, 0.6f, 0f);
            var bridge = rb.AddComponent<RopeBridge>();
            var whole = new GameObject("Whole").transform; whole.SetParent(rb.transform, false);
            var broken = new GameObject("Broken").transform; broken.SetParent(rb.transform, false);
            Kit("FK_RopeBridge", whole, Vector3.zero, 0f, 1f, false);
            Kit("FK_RopeBridgeBroken", broken, Vector3.zero, 0f, 1f, false);
            bridge.whole = whole.gameObject; bridge.broken = broken.gameObject;
            bridge.south = Spot(t, "Rope Bridge South", a); bridge.north = Spot(t, "Rope Bridge North", b);
            // at the woodcutters' southern camp: the planks and a rope
            Vector2 camp = WildwoodMap.PlankCamp;
            var stack = Kit("FK_PlankStack", t, G(s, camp.x + 6.5f, camp.y + 3f), 20f, 1f, false);
            Pickup(t, G(s, camp.x + 6.5f, camp.y + 3f, 0.4f), "planks_r2", WildTasks.Planks, "A bundle of sawn planks, tied ready for the cart. You heave it onto your shoulder.", stack);
            Pickup(t, G(s, camp.x - 3.8f, camp.y + 3.4f, 0.9f), "rope_r2", WildTasks.Rope, "A coil of rope hanging on the tent pole. Nobody will miss it before dark.", Kit("FK_RopeCoil", t, G(s, camp.x - 3.8f, camp.y + 3.4f, 1.25f), 0f, 1f, false));
            // the wild hives in the western meadow: hollow trunks split open, their mouths to the meadow's middle
            Vector2 hives = WildwoodMap.Hives;
            for (int i = 0; i < 3; i++)
            {
                var o = Quaternion.Euler(0f, i * 120f + 20f, 0f) * new Vector3(0f, 0f, 3.2f);
                var hive = Kit("FK_Beehive", t, G(s, hives.x + o.x, hives.y + o.z), i * 120f + 200f, 1f, false);
                if (hive == null) continue;
                hive.name = "Wild Hive"; hive.layer = interactLayer;
                var sc = hive.AddComponent<SphereCollider>(); sc.radius = 0.8f; sc.center = Vector3.up * 0.8f;
                hive.AddComponent<Beehive>();
            }
            // the barricade in the gap: runs of palisade to each side (their props on the camp's side, south), the gate's
            // leaf in the middle (hinged at its west end), its men
            Vector2 g = WildwoodMap.Barricade;
            var bar = new GameObject("Barricade");
            bar.transform.SetParent(t, false); bar.transform.localPosition = G(s, g);
            var bo = bar.AddComponent<NavMeshObstacle>(); bo.shape = NavMeshObstacleShape.Box; bo.size = new Vector3(5f, 3.2f, 1.2f); bo.center = new Vector3(0f, 1.6f, 0f); bo.carving = true;
            var barricade = bar.AddComponent<Barricade>();
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    float x = side * (5.2f + k * 5.4f);   // (each run is 5.4 m: the gate's gap is 5 m)
                    var pile = Kit("FK_Barricade", t, G(s, g.x + x, g.y, -0.15f), 0f, 1f);
                    if (pile != null) Solid(pile, new Vector3(5.4f, 3.6f, 0.9f));
                }
            var leaf = Spot(bar.transform, "Gate", new Vector3(-2.4f, 0f, 0f));
            Kit("FK_BarricadeGate", leaf, Vector3.zero, 0f, 1f, false);
            barricade.gate = leaf;
            barricade.den = Spot(t, "Bear Den", G(s, WildwoodMap.BearDen));
            Patrol(t, new[] { HunterKind.Adventurer }, true, false, G(s, g.x - 2.5f, g.y - 4f), G(s, g.x - 2.5f, g.y - 14f));
            Patrol(t, new[] { HunterKind.Adventurer }, true, false, G(s, g.x + 2.5f, g.y - 4f), G(s, g.x + 2.5f, g.y - 14f));
            Patrol(t, new[] { HunterKind.Archer }, true, false, G(s, g.x, g.y - 7f), G(s, g.x, g.y - 20f));
        }

        // ----------------------------------------------------------------- 3: the eel-catcher and the bog

        static void FenTaskPieces(Transform t, WildwoodMap.Shape s, WildwoodRegion region)
        {
            var tasks = region.gameObject.AddComponent<FenTasks>();
            // her hut at the fen's southern edge (lived in: nothing to search), and where she stands before it
            Vector2 h = WildwoodMap.EelHut;
            tasks.eelSpot = EelHouse(t, G(s, h), 200f);
            tasks.eelCatcher = NpcDef(WildTasks.EelCatcherNpc, "Ysbet", "Eel-catcher of the Fenmire",
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_ww_eelcatcher.prefab") != null ? "V5_ww_eelcatcher" : "V5_commoner_f", EelCatcher());
            // the fenwort on the mere's island
            Vector2 isle = WildwoodMap.SnakeIsland;
            var herb = Kit("FK_Fenwort", t, G(s, isle.x + 2f, isle.y + 3f), 0f, 1.3f, false);
            Pickup(t, G(s, isle.x + 2f, isle.y + 3f, 0.2f), "fenwort", WildTasks.Fenwort, "Grey-green leaves, a bitter smell that catches the throat. Fenwort. You pull it up, root and all.", herb);
            // the safe path's stakes with her red rags, shown once she's told him
            var stakes = new GameObject("Safe Path Stakes").transform; stakes.SetParent(t, false);
            var path = WildwoodMap.SafePath;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float len = (path[i + 1] - path[i]).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 13f));
                for (int k = 0; k < n; k++)
                {
                    Vector2 q = Vector2.Lerp(path[i], path[i + 1], k / (float)n);
                    Vector2 side = Vector2.Perpendicular((path[i + 1] - path[i]).normalized) * ((i + k) % 2 == 0 ? 1.7f : -1.7f);
                    Kit("FK_RagStake", stakes, G(s, q + side), (i * 37f + k * 61f) % 360f, 1f, false);
                }
            }
            Kit("FK_RagStake", stakes, G(s, path[path.Length - 1]), 0f, 1f, false);
            stakes.gameObject.SetActive(false);
            tasks.stakes = stakes.gameObject;
        }

        /// <summary>The eel-catcher's house (the user, 2026-11-14: "let me go into her house: a save zone, at no stars;
        /// otherwise locked; some food and water to fill up from, she has a butt; bigger than the huts, or two people and
        /// the furniture won't fit": 10 x 8 m inside, his choice). Its own model (FK_EelHouse), a door that opens to him
        /// only with no star up (<see cref="EelDoor"/>), and inside: her hearth with the water butt beside it, her bed
        /// and a spare one he may sleep in, a table, shelves, and her larder (taken once). She stands by her hearth.
        /// Returns where she stands.</summary>
        static Transform EelHouse(Transform parent, Vector3 local, float yaw)
        {
            const float W = 10f, D = 8f, H = 2.4f, Gap = 1.1f;
            var house = Kit("FK_EelHouse", parent, local, yaw, 1f);
            if (house == null) { Hut(parent, local, yaw, "hut_eel", 0); return Spot(parent, "Eel-Catcher's Spot", local + new Vector3(-1.5f, 0f, -4.2f), yaw); }
            house.name = "Eel House";
            // walls and roof ghost together when they hide him; what stands inside stays solid
            house.AddComponent<OcclusionGroup>().Only(house.GetComponentsInChildren<Renderer>());
            var ht = house.transform;
            void Wall(Vector3 c, Vector3 size) { var w = new GameObject("Wall"); w.transform.SetParent(ht, false); w.transform.localPosition = c; w.layer = wallLayer; w.isStatic = true; w.AddComponent<BoxCollider>().size = size; }
            Wall(new Vector3(0f, H / 2f, -D / 2f - 0.1f), new Vector3(W + 0.6f, H, 0.4f));                     // back (-Z)
            Wall(new Vector3(-W / 2f - 0.1f, H / 2f, 0f), new Vector3(0.4f, H, D + 0.6f));
            Wall(new Vector3(W / 2f + 0.1f, H / 2f, 0f), new Vector3(0.4f, H, D + 0.6f));
            float side = (W + 0.6f - Gap) / 2f;
            Wall(new Vector3(-(Gap / 2f + side / 2f), H / 2f, D / 2f + 0.1f), new Vector3(side, H, 0.4f));     // front (+Z), each side of the door
            Wall(new Vector3(Gap / 2f + side / 2f, H / 2f, D / 2f + 0.1f), new Vector3(side, H, 0.4f));
            // the roof's two slopes, so the camera's line to him meets it and the whole house ghosts while he is inside
            // (the house is too wide for the walls alone to be in the way); nothing walks on it
            const float Rise = 2.3f, HalfRoof = W / 2f + 0.2f;
            float pitch = Mathf.Atan2(Rise, HalfRoof) * Mathf.Rad2Deg;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var r = new GameObject("Roof"); r.transform.SetParent(ht, false);
                r.transform.localPosition = new Vector3(sgn * HalfRoof / 2f, H + Rise / 2f, 0f); r.transform.localRotation = Quaternion.Euler(0f, 0f, -sgn * pitch);
                r.layer = wallLayer;
                r.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt(HalfRoof * HalfRoof + Rise * Rise), 0.2f, D + 1f);
                r.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            }
            GameObject In(string n, Vector3 at, float y) { var g = Kit(n, ht, at, y, 1f); if (g != null) g.transform.localPosition = at; return g; }
            // her hearth under the chimney (back right), the water butt beside it
            var hearth = In("FK_Hearth", new Vector3(3.7f, 0.1f, -3.3f), 0f);
            if (hearth != null) hearth.AddComponent<HearthFire>();   // lit at dusk, out in the morning
            var butt = In("FK_WaterButt", new Vector3(1.9f, 0.1f, -3.2f), 0f);
            if (butt != null)
            {
                butt.name = "Water Butt"; butt.layer = interactLayer;
                var bc = butt.AddComponent<CapsuleCollider>(); bc.radius = 0.5f; bc.height = 1.4f; bc.center = Vector3.up * 0.7f;
                var sp = butt.AddComponent<Ashvale.World.ServicePoint>(); sp.serviceId = Ashvale.World.ServicePoint.Fountain; sp.range = 2.2f;
                var ob = butt.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; ob.radius = 0.5f; ob.height = 1.4f; ob.center = Vector3.up * 0.7f; ob.carving = true;
            }
            // her bed in the back corner, a spare one along the left wall; the table, the shelves
            SolidBed(In("FK_HutBed", new Vector3(-4.3f, 0.1f, -2.7f), 0f), new Vector3(-4.3f, 0.1f, -2.7f));
            SolidBed(In("FK_HutBed", new Vector3(-4.3f, 0.1f, 0.4f), 0f), new Vector3(-4.3f, 0.1f, 0.4f));
            In("FK_HutTable", new Vector3(-0.6f, 0.1f, -0.9f), 0f);
            In("FK_HutShelf", new Vector3(-1.2f, 0.1f, -3.78f), 0f);
            In("FK_HutShelf", new Vector3(4.78f, 0.1f, 0.2f), 90f);
            // the larder: what she can spare, once
            var chest = In("FK_HutChest", new Vector3(4.3f, 0.1f, 2.6f), 90f);
            if (chest != null)
            {
                chest.name = "Larder"; chest.layer = interactLayer;
                var bc = chest.AddComponent<BoxCollider>(); bc.size = new Vector3(1.0f, 0.7f, 0.65f); bc.center = new Vector3(0f, 0.35f, 0f);
                chest.AddComponent<Ashvale.Interaction.Corpse>();
                var stash = chest.AddComponent<HutStash>();
                stash.id = "hut_eel";
                string[] food = { "item_salted_fish", "item_bread", "item_red_apple" };
                stash.items = System.Array.ConvertAll(food, n => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + n + ".asset"));
                stash.counts = new[] { 2, 2, 2 }; stash.gold = 0;
                foreach (var it in stash.items) if (it == null) Debug.LogWarning("[Wildwood] a larder item is missing");
            }
            // the spare bed: he may sleep here
            var bed = new GameObject("Hut Bed").AddComponent<WildwoodCover>();
            bed.transform.SetParent(ht, false); bed.transform.localPosition = new Vector3(-4.3f, 0f, 0.4f);
            bed.thick = true; bed.radius = 1.2f; bed.label = "The Spare Bed"; bed.gameObject.layer = interactLayer;
            var sc = bed.gameObject.AddComponent<SphereCollider>(); sc.radius = 1.0f; sc.center = Vector3.up * 0.5f;
            // the door: hinged at the doorway's right-hand post, barred from inside
            var doorGo = new GameObject("Eel Door") { layer = interactLayer };
            doorGo.transform.SetParent(ht, false); doorGo.transform.localPosition = new Vector3(0f, 0f, D / 2f + 0.1f);
            var click = doorGo.AddComponent<BoxCollider>(); click.size = new Vector3(Gap + 0.2f, 2.1f, 0.5f); click.center = new Vector3(0f, 1.05f, 0f); click.isTrigger = true;
            var hinge = new GameObject("Hinge").transform; hinge.SetParent(doorGo.transform, false); hinge.localPosition = new Vector3(Gap / 2f - 0.02f, 0.1f, 0f);
            var leaf = Kit("FK_HutDoor", hinge, Vector3.zero, 0f, 1f, false);
            var block = new GameObject("Bar") { layer = wallLayer };
            block.transform.SetParent(doorGo.transform, false); block.transform.localPosition = new Vector3(0f, H / 2f, 0f);
            block.AddComponent<BoxCollider>().size = new Vector3(Gap, H, 0.3f);
            // (left out of the NavMesh's baking: baked in, the doorway had no way through even with the door open; the
            // obstacle below shuts it while the bar is across)
            block.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            var bo = block.AddComponent<UnityEngine.AI.NavMeshObstacle>(); bo.shape = UnityEngine.AI.NavMeshObstacleShape.Box; bo.size = new Vector3(Gap + 0.3f, H, 0.5f); bo.carving = true;
            var door = doorGo.AddComponent<EelDoor>();
            // the way through: the doorway is too narrow for the NavMesh to run through it (1.1 m, less a man's width on
            // each side), so a link carries him over the threshold, and only while the door stands open: shut, there is
            // no way in at all, for him or for anyone
            var way = new GameObject("Way In");
            way.transform.SetParent(doorGo.transform, false);
            var link = way.AddComponent<Unity.AI.Navigation.NavMeshLink>();
            link.startPoint = new Vector3(0f, 0f, -0.75f); link.endPoint = new Vector3(0f, 0f, 0.8f); link.width = 0.5f; link.bidirectional = true;
            way.SetActive(false);
            // the whole house answers a click while it is barred to him (the reason is said); see EelDoor.houseClick
            var houseClick = new GameObject("House Click") { layer = interactLayer };
            houseClick.transform.SetParent(doorGo.transform, false); houseClick.transform.localPosition = new Vector3(0f, 0f, -(D / 2f + 0.1f));
            var hc = houseClick.AddComponent<BoxCollider>(); hc.isTrigger = true; hc.size = new Vector3(W + 0.8f, 4.6f, D + 0.8f); hc.center = new Vector3(0f, 2.3f, 0f);
            houseClick.SetActive(false);
            door.houseClick = houseClick;
            door.leaf = hinge; door.block = block; door.way = way; door.house = ht; door.inside = new Vector2(W / 2f, D / 2f);
            if (leaf == null) Debug.LogWarning("[Wildwood] the eel-catcher's door has no model");
            // the lantern by the door, lit by night (on the side away from the eel rack)
            var lantern = Kit("FK_DoorLantern", ht, new Vector3(Gap / 2f + 0.5f, 2.0f, D / 2f + 0.16f), 0f, 1f);
            if (lantern != null) { lantern.transform.localPosition = new Vector3(Gap / 2f + 0.5f, 2.0f, D / 2f + 0.16f); lantern.name = "Door Lantern"; lantern.AddComponent<DoorLantern>(); }
            // out front: her fire ring, and reeds by the wall
            Kit("FK_CampRing", ht, new Vector3(-3.2f, 0f, D / 2f + 4.2f), 0f, 0.8f);
            for (int i = 0; i < 3; i++) Kit("FK_Cattails", ht, new Vector3(3.6f + i * 0.8f, 0f, D / 2f + 1.4f + i * 0.4f), i * 50f, 1f);
            // she stands by her hearth, facing the door
            return Spot(ht, "Eel-Catcher's Spot", new Vector3(2.6f, 0f, -1.4f), 0f);
        }

        /// <summary>Ysbet the eel-catcher (the name and the lines are Claude's, for the user to correct): she owes Nyx,
        /// her hands shake, she wants fenwort from the mere's island; with it she tells the way.</summary>
        static Ashvale.Dialogue.DialogueGraph EelCatcher()
        {
            var F = Ashvale.Dialogue.ConditionKind.FlagSet; var NF = Ashvale.Dialogue.ConditionKind.FlagNotSet;
            var Has = Ashvale.Dialogue.ConditionKind.HasItem;
            return Graph("dlg_ch7_eelcatcher",
                N("after", "Rag to rag, and never between. Where there's no rag there's no ground. Go on with you, before the fog lifts and somebody sees you standing at my door.", true, new[] { C(F, WildTasks.HerbGiven) },
                  Ch("Thank you, Ysbet.", null)),
                // he comes back (the user, 2026-11-15, the herb in his bag: "why is there no talk to hand the item in": it
                // was three choices deep in the first talk again): she asks for it at once
                N("back", "Back, are you. Well? Did the island give it up, or did the adders see you off?", true, new[] { C(F, WildWay.HerbAsked), C(NF, WildTasks.HerbGiven) },
                  Ch("Here. Fenwort, root and all.", "give", new[] { C(Has, WildTasks.Fenwort) }, E(Ashvale.Dialogue.EffectKind.TakeItem, WildTasks.Fenwort)),
                  Ch("Not yet. Where does it grow, again?", "where"),
                  Ch("I'm still looking.", null)),
                N("where", "The island in the mere, west of here, and nowhere else. Grey-green leaves, a bitter smell. Mind where you put your feet: the adders like it too.", false, null,
                  Ch("I'll find it.", null)),
                N("first", "Don't stand in the reeds like a heron. I heard you a furlong off. ...Nobody comes here unless they're lost, or sent. Which?", true, new[] { C(NF, WildTasks.HerbGiven) },
                  Ch("Sent. Nyx told me you know the way over the bog.", "nyx"), Ch("Lost. I'll go.", null)),
                N("nyx", "Nyx. Hah. That one pulled my boy out of the Watch's cells and never asked a penny. So I owe her, and she knows it. ...I know the way. I set the stakes forty years ago. But look at these.", false, null,
                  Ch("Your hands.", "hands")),
                N("hands", "Shake like eels in a basket. Can't tie a rag, can't hold a pole. There's a herb for it: fenwort. Grows on the island in the mere, west of here, and nowhere else. The adders like it too. Bring me a plant and I'll mark your path myself.", false, null,
                  Ch("Here. Fenwort, root and all.", "give", new[] { C(Has, WildTasks.Fenwort) }, E(Ashvale.Dialogue.EffectKind.TakeItem, WildTasks.Fenwort)),
                  Ch("I'll find it.", null, null, E(Ashvale.Dialogue.EffectKind.SetFlag, WildWay.HerbAsked))),   // (from here a tracked quest points at the mere's island, roughly)
                N("give", "(She crushes a leaf under her nose and breathes, and her hands go still.) ...There. Now listen. The old stakes still stand; you'd never pick them from the reeds. I'll tie my rags to them, red, at the height of your eye. Rag to rag, and never between.", false, null,
                  Ch("Rag to rag.", null, null, E(Ashvale.Dialogue.EffectKind.Custom, "c7_eel_path"))));
        }

        // ----------------------------------------------------------------- 4: Varek's bells and Nyx's marks

        static void OldWoodTaskPieces(Transform t, WildwoodMap.Shape s, WildwoodRegion region)
        {
            // the bell lines across the dell, wall to wall: a stake at each end, the cord in 2 m runs with a bell on each
            var lines = WildwoodMap.BellLines;
            for (int i = 0; i < lines.Length; i++)
            {
                // from the dell's middle out to the foot of each wall (where the ground turns too steep to walk)
                float z = lines[i], west = 4f, east = 4f;
                while (west < 70f && s.Steepness(-west - 1f, z) < 30f) west += 1f;
                while (east < 70f && s.Steepness(east + 1f, z) < 30f) east += 1f;
                Vector3 a = G(s, -west, z), b = G(s, east, z);
                var line = new GameObject("Bell Line " + i) { layer = interactLayer };
                line.transform.SetParent(t, false); line.transform.localPosition = (a + b) * 0.5f;
                var bl = line.AddComponent<BellLine>();
                bl.id = i.ToString(); bl.total = lines.Length;
                var pa = Kit("FK_BellPost", t, a, 0f, 1f, false); var pb = Kit("FK_BellPost", t, b, 180f, 1f, false);
                bl.a = pa != null ? pa.transform : Spot(t, "End", a); bl.b = pb != null ? pb.transform : Spot(t, "End", b);
                foreach (var end in new[] { a, b })
                {
                    var c = line.AddComponent<SphereCollider>(); c.radius = 1.0f; c.center = line.transform.InverseTransformPoint(t.TransformPoint(end + Vector3.up * 0.6f));
                }
                var cord = new GameObject("Cord");
                cord.transform.SetParent(line.transform, false); cord.transform.localPosition = Vector3.up * 0.42f;
                cord.transform.localRotation = Quaternion.FromToRotation(Vector3.right, (b - a).normalized);
                float span = (b - a).magnitude; int runs = Mathf.Max(1, Mathf.RoundToInt(span / 2f));
                for (int k = 0; k < runs; k++)
                {
                    var run = Kit("FK_BellCord", cord.transform, new Vector3(-span * 0.5f + (k + 0.5f) * span / runs, 0f, 0f), 0f, 1f, false);
                    if (run != null) run.transform.localScale = new Vector3(span / (runs * 2f), 1f, 1f);
                }
                bl.cord = cord;
            }
            // Varek's snares in the dell (FK_Snare set, FK_SnareSprung once sprung or cut): the noose on the walked ground,
            // the sapling to one side or the other
            for (int i = 0; i < WildwoodMap.Snares.Length; i++)
            {
                Vector2 q = WildwoodMap.Snares[i];
                var sn = new GameObject("Snare " + i) { layer = interactLayer };
                sn.transform.SetParent(t, false); sn.transform.localPosition = G(s, q); sn.transform.localRotation = Quaternion.Euler(0f, i * 97f % 360f, 0f);
                sn.AddComponent<SphereCollider>().radius = 0.9f;
                var snare = sn.AddComponent<Snare>(); snare.id = i.ToString();
                snare.set = Kit("FK_Snare", sn.transform, Vector3.zero, 0f, 1f, false);
                snare.spent = Kit("FK_SnareSprung", sn.transform, Vector3.zero, 0f, 1f, false);
                if (snare.spent != null) snare.spent.SetActive(false);
            }
            // Nyx's four marks, each cut in its own standing stone (FK_MarkStone_<sign>), the cut face to the south
            for (int i = 0; i < WildwoodMap.Marks.Length; i++)
            {
                Vector2 m = WildwoodMap.Marks[i];
                var rock = Kit("FK_MarkStone_" + (HiddenDoor.Sign)i, t, G(s, m, -0.05f), 180f, 1f);
                if (rock == null) continue;
                Solid(rock, new Vector3(1.3f, 2f, 1.0f));
                var mark = new GameObject("Nyx's Mark " + (HiddenDoor.Sign)i) { layer = interactLayer };
                mark.transform.SetParent(t, false); mark.transform.localPosition = G(s, m.x, m.y - 1.1f, 1.0f);
                mark.AddComponent<SphereCollider>().radius = 1.0f;
                mark.AddComponent<CarvedMark>().sign = (HiddenDoor.Sign)i;
            }
        }
    }
}
