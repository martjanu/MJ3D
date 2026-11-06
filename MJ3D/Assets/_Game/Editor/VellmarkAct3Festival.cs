using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Ruler's Day's festival in Vellmark (Chapter V, Act 3, part 3): the dressing that comes in by stage
    /// (<see cref="FestivalDressing"/>: banners and Vaelor's posters once it's announced; bunting across the streets and
    /// more stalls on the eve; the archery range, the arm-wrestling table, the food stalls and the bookmaker's booth for
    /// the festival), the people who come with it (the festival cook, the fletcher, Hob the Anvil, the bookmaker,
    /// visitors and extra guards) and the festival food. City pieces come from the Vellmark kit (<see cref="CityKit"/>,
    /// meshes in their own bank); the new props are Blender's (Art/Props/Vellmark/Festival, Blender/tools/festival_props.py).
    /// Every piece is placed on a clear, walkable spot found near where it's wanted, and carves the NavMesh while shown.
    /// Called by <see cref="VellmarkAct3"/>; safe to run again (the group is rebuilt).
    /// </summary>
    public static class VellmarkAct3Festival
    {
        const string FestDir = "Assets/_Game/Art/Props/Vellmark/Festival", ItemDir = "Assets/_Game/Data/Items", ShopDir = "Assets/_Game/Data/Shops";
        const string MeshBank = "Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark-Festival-Meshes.asset";
        public const string FoodShop = "shop_vm_festival";
        static int placed, skipped;

        public static void Apply(Transform root, List<NpcDefinition> people)
        {
            SetUpMaterials();
            MoveSquareSpots(root);
            var food = BuildFood();
            var spots = root.Find("Spots");
            var b = BuildDressing(root);
            Vector3 sq = Statue;

            // the booth keepers: there from Day 1
            people.Add(Keeper("festival_cook", "Mother Pell", "Festival cook", "merchant", Cook(), FoodShop, spots, "vm_fest_cook", b.cook, b.cookFace, "minding the griddle"));
            people.Add(Keeper("fletcher", "Wynn Fletcher", "Keeper of the butts", "rogue_f", Fletcher(), null, spots, "vm_fest_archery", b.archery, b.archeryFace, "fletching arrows"));
            people.Add(Keeper("hob", "Hob the Anvil", "Undefeated at the table", "warrior_b", Hob(), null, spots, "vm_fest_strength", b.table, b.tableFace, "cracking his knuckles"));
            people.Add(Keeper("bookmaker", "Silas Penn", "Bookmaker", "dealer", Bookmaker(), null, spots, "vm_fest_bookmaker", b.bookie, b.bookieFace, "chalking up odds"));
            people.Add(Keeper("cups", "Nimble Nell", "Keeper of the cups", "rogue_f", Cups(), null, spots, "vm_fest_cups", b.cups, b.cupsFace, "shuffling her cups"));
            // the travelling merchants: every other empty stall in the ring (the user, 2026-11-06: none empty on Ruler's Day)
            if (b.ring != null) VellmarkFestivalMerchants.Add(spots, sq, people, b.ring);

            // the crowd at the games: one place they all share, each standing somewhere of their own in it (not on the keepers' spots)
            VellmarkAct2.Spot(spots, "vm_fest_crowd", Vector3.Lerp(b.archery, b.table, 0.5f), b.archery);
            // visitors come on the eve; more guards with them
            string[] looks = { "commoner_m", "commoner_f", "merchant", "sailor", "noble_m", "noble_f" };
            string[] names = { "A pilgrim from the south", "A farmer's wife", "A spice trader from Port Lir", "A sailor on shore leave", "A lordling from up the coast", "A lady from the coast road" };
            for (int i = 0; i < names.Length; i++)
            {
                var v = VellmarkAct2.Person("visitor_" + i, names[i], "Visitor", looks[i], Visitor(i), null,
                                            8f, "vm_square_" + (i % 6 + 1), "taking in the festival", 13f, "vm_fest_crowd", "watching the games",
                                            17f, "vm_square_" + ((i + 3) % 6 + 1), "taking in the festival", 22f, "vm_market_inn_door", "at the inn");
                v.appearsWithFlag = RulersDay.EveFlag; EditorUtility.SetDirty(v); people.Add(v);
            }
            for (int i = 0; i < b.guards.Count; i++)
            {
                string spot = VellmarkAct2.Spot(spots, "vm_fest_guard_" + i, b.guards[i], b.guards[i] + Vector3.forward);
                var g = VellmarkAct2.Person("fest_guard_" + i, "Festival Guard", "City Watch", "guard", Guard(), null, 0f, spot, "keeping order");
                g.appearsWithFlag = RulersDay.EveFlag; EditorUtility.SetDirty(g); people.Add(g);
            }

            // the bard sings the Ruler's glory while the festival is on
            var bard = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/npc_c5_bard.asset");
            if (bard != null) { bard.dialogue = Bard(); EditorUtility.SetDirty(bard); }
            VellmarkCrowds.Spread(root, people);
            Debug.Log("[Vellmark] Act 3 festival: " + placed + " pieces placed, " + skipped + " skipped (no clear spot), " + food.Count + " festival foods.");
        }

        /// <summary>The square's standing spots ringed a point 12 m south of the statue, and the fountain's basin is 14 m
        /// round it: people stood in the water. Moved south of the rim (VellmarkBuilder places them there now too).</summary>
        static void MoveSquareSpots(Transform root)
        {
            var spots = root.Find("Spots"); if (spots == null) return;
            Vector3 c = Statue + new Vector3(0f, 0f, -19.5f);
            for (int i = 0; i < 6; i++)
            {
                var t = spots.Find("Spot vm_square_" + (i + 1)); if (t == null) continue;
                float ang = i * 60f * Mathf.Deg2Rad;
                t.position = Nav(c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 5f, 3f);
            }
        }

        static NpcDefinition Keeper(string id, string name, string title, string look, DialogueGraph dlg, string service, Transform spots, string spotId, Vector3 at, Vector3 face, string activity)
        {
            string spot = VellmarkAct2.Spot(spots, spotId, at, face);
            var d = VellmarkAct2.Person(id, name, title, look, dlg, service, 7f, spot, activity, 22f, "vm_market_inn_door", "at the inn");
            d.appearsWithFlag = RulersDay.OnFlag; EditorUtility.SetDirty(d);
            return d;
        }

        // ---------------------------------------------------------------- the dressing

        struct Booths { public Vector3 cook, cookFace, archery, archeryFace, table, tableFace, bookie, bookieFace, cups, cupsFace; public List<Vector3> guards; public List<Transform> ring; }

        static Vector3 Statue => Nav(new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y));

        static Booths BuildDressing(Transform root)
        {
            placed = skipped = 0;
            var old = root.Find("Ruler's Day"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("Ruler's Day").transform; group.SetParent(root, false);
            var s1 = new GameObject("Stage 1 - Announced").transform; s1.SetParent(group, false);
            var s2 = new GameObject("Stage 2 - The Eve").transform; s2.SetParent(group, false);
            var s3 = new GameObject("Stage 3 - The Festival").transform; s3.SetParent(group, false);
            var dressing = group.gameObject.AddComponent<FestivalDressing>();
            dressing.stages = new[] { s1.gameObject, s2.gameObject, s3.gameObject };

            AssetDatabase.DeleteAsset(MeshBank);
            var bank = new Mesh { name = "Festival Meshes" }; AssetDatabase.CreateAsset(bank, MeshBank); int n = 0;
            var kit = VellmarkBuilder.MakeKit();
            kit.keepMesh = m => { m.name = "f" + (n++); AssetDatabase.AddObjectToAsset(m, bank); };
            var bo = new Booths { guards = new List<Vector3>() };
            Vector3 sq = Statue, arena = Landmark("arena", out var arenaSize), guild = Landmark("guild", out _);

            // stage 1 — banners down Lantern Way and the north road, Vaelor's posters where people pass
            var lantern = VellmarkMap.MainStreets[0]; var north = VellmarkMap.MainStreets[1];
            StreetBanners(kit, s1, lantern, 12f, 5f);
            StreetBanners(kit, s1, north, 14f, 5f);
            foreach (var near in new[] { sq + new Vector3(-20f, 0f, 2f), guild + new Vector3(10f, 0f, -16f), Landmark("harbour_inn", out _) + new Vector3(8f, 0f, -8f), Landmark("graveyard", out _) + new Vector3(0f, 0f, 16f) })
                Prop(s1, "FP_WantedPoster", near, 1.0f, 0.4f, 14f, sq);

            // stage 2 — bunting over the streets. No extra stalls on the square any more (the user, 2026-11-06: they stood
            // anyhow behind the ring's own): the festival's sellers take the ring's six empty stalls (VellmarkFestivalMerchants)
            Bunting(s2, lantern, 22f);
            Bunting(s2, north, 24f);

            // stage 3 — the games on the open ground nearest the square, the food on the square, the bookmaker at the arena gate
            Vector3 gamesNear = OpenGround(sq, 6f, 70f);
            if (gamesNear == Vector3.zero) gamesNear = arena + new Vector3(-arenaSize.x / 2f - 10f, 0f, 14f);
            bo.archery = Clear(gamesNear + Vector3.left * 2.5f, 2.2f, 6.5f, 8f, out float laneYaw);
            if (bo.archery != Vector3.zero)
            {
                Vector3 fwd = Quaternion.Euler(0f, laneYaw, 0f) * Vector3.forward;
                for (int t = -1; t <= 1; t++) Place(s3, "FP_ArcheryTarget", bo.archery + fwd * 6f + Vector3.Cross(Vector3.up, fwd) * (t * 1.6f), laneYaw + 180f);
                Kit(s3, (p, y) => kit.Stall(s3, p, y, kit.bannerRed), bo.archery - fwd * 5.5f, 1.5f, 0.8f, 3f, bo.archery);
                bo.archery -= fwd * 3.5f; bo.archeryFace = bo.archery + fwd;
            }
            bo.table = Clear(gamesNear + new Vector3(4.5f, 0f, -3f), 2f, 1.6f, 10f, out float tableYaw);
            if (bo.table != Vector3.zero)
            {
                Place(s3, "FP_WrestlingTable", bo.table, tableYaw);
                Vector3 side = Quaternion.Euler(0f, tableYaw, 0f) * Vector3.right;
                bo.table = Nav(bo.table + side * 1.6f, 2f); bo.tableFace = bo.table - side;
            }
            // Nimble Nell's cups beside the games (2026-11-06: a third game)
            var cupStall = Kit(s3, (p, y) => kit.Stall(s3, p, y, kit.canvas), gamesNear + new Vector3(3f, 0f, 9f), 1.5f, 0.8f, 5f, gamesNear);   // north of the games, clear of the market ring
            if (cupStall != null) { bo.cups = Nav(cupStall.transform.position - cupStall.transform.forward * 1.3f, 2f); bo.cupsFace = cupStall.transform.position; }
            else { bo.cups = Nav(gamesNear + new Vector3(3f, 0f, 7f), 6f); bo.cupsFace = gamesNear; }
            // Mother Pell's griddle: the ring's northernmost empty stall
            bo.ring = VellmarkFestivalMerchants.EmptyRingStalls();
            if (bo.ring.Count > 0) bo.cook = VellmarkFestivalMerchants.KeeperAt(bo.ring[0], sq, out bo.cookFace);
            else { bo.cook = Nav(sq + new Vector3(-3f, 0f, 23f), 4f); bo.cookFace = sq; }
            var gate = GameObject.Find("Spot vm_arena_gate");
            Vector3 gateAt = gate != null ? gate.transform.position : arena + new Vector3(-15f, 0f, -2f);
            Vector3 bookWant = gateAt + (gateAt - arena).normalized * 5f + new Vector3(0f, 0f, -4f);
            var bookie = Kit(s3, (p, y) => kit.Stall(s3, p, y, kit.banner), bookWant, 1.5f, 0.8f, 8f, gateAt);
            if (bookie != null)
            {
                Place(s3, "FP_OddsBoard", bookie.transform.position + bookie.transform.right * 2.2f, bookie.transform.eulerAngles.y);
                bo.bookie = Nav(bookie.transform.position - bookie.transform.forward * 1.3f, 2f); bo.bookieFace = bookie.transform.position;
            }
            else { bo.bookie = Nav(bookWant, 4f); bo.bookieFace = gateAt; }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Kit(s3, (p, y) => kit.Banner(s3, p, y, i % 2 == 0 ? kit.bannerRed : kit.banner), arena + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (arenaSize.x / 2f + 3f), 0.3f, 0.3f, 4f, arena);
            }
            if (bo.cook == Vector3.zero) bo.cook = sq;
            if (bo.archery == Vector3.zero) { bo.archery = Nav(gamesNear, 6f); bo.archeryFace = arena; }
            if (bo.table == Vector3.zero) { bo.table = Nav(gamesNear + new Vector3(0f, 0f, -10f), 6f); bo.tableFace = arena; }

            // extra guards on the eve: the square, the arena, the north road
            bo.guards.Add(Nav(sq + new Vector3(-8f, 0f, -18f), 4f)); bo.guards.Add(Nav(sq + new Vector3(10f, 0f, -18f), 4f));
            bo.guards.Add(Nav(gateAt + new Vector3(-3f, 0f, 3f), 4f)); bo.guards.Add(Nav(new Vector3(north[1].x, 0f, north[1].y), 5f));

            foreach (var t in new[] { s1, s2, s3 }) t.gameObject.SetActive(false);   // dressed by FestivalDressing as the days pass
            AssetDatabase.SaveAssets();
            return bo;
        }

        static void StreetBanners(CityKit kit, Transform parent, Vector2[] street, float every, float off)
        {
            int k = 0;
            for (int i = 0; i + 1 < street.Length; i++)
            {
                Vector2 a = street[i], b = street[i + 1]; float len = Vector2.Distance(a, b); Vector2 d = (b - a).normalized, nrm = new Vector2(-d.y, d.x);
                for (float t = every * 0.5f; t < len; t += every, k++)
                {
                    Vector2 p = a + d * t + nrm * (k % 2 == 0 ? off : -off);
                    float yaw = Mathf.Atan2(nrm.x, nrm.y) * Mathf.Rad2Deg + (k % 2 == 0 ? 180f : 0f);
                    Kit(parent, (pos, y) => kit.Banner(parent, pos, y, k % 2 == 0 ? kit.bannerRed : kit.banner), new Vector3(p.x, 0f, p.y), 0.3f, 0.3f, 2f, new Vector3(p.x, 0f, p.y) + new Vector3(nrm.x, 0f, nrm.y) * (k % 2 == 0 ? -1f : 1f), yaw);
                }
            }
        }

        /// <summary>Bunting strung across a street: both poles must stand on clear ground.</summary>
        static void Bunting(Transform parent, Vector2[] street, float every)
        {
            for (int i = 0; i + 1 < street.Length; i++)
            {
                Vector2 a = street[i], b = street[i + 1]; float len = Vector2.Distance(a, b); Vector2 d = (b - a).normalized;
                for (float t = every * 0.5f; t < len; t += every)
                {
                    Vector2 c = a + d * t; Vector3 at = Nav(new Vector3(c.x, 0f, c.y), 3f);
                    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;   // facing down the street, so its poles (local x) stand on either side
                    Vector3 across = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    if (Blocked(at + across * 3f, 0.35f) || Blocked(at - across * 3f, 0.35f)) { skipped++; continue; }
                    Place(parent, "FP_Bunting", at, yaw, carve: false);
                }
            }
        }

        // ---------------------------------------------------------------- placing

        /// <summary>A kit piece on the clear spot nearest <paramref name="want"/>, turned to face <paramref name="faceTo"/>.</summary>
        static GameObject Kit(Transform parent, System.Func<Vector3, float, GameObject> make, Vector3 want, float halfX, float halfZ, float search, Vector3 faceTo, float? yawOverride = null)
        {
            Vector3 at = ClearNear(want, halfX, halfZ, search);
            if (at == Vector3.zero) { skipped++; return null; }
            Vector3 to = faceTo - at; to.y = 0f;
            float yaw = yawOverride ?? (to.sqrMagnitude > 0.01f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 180f : 0f);   // kit pieces' fronts face -z
            var go = make(at, yaw);
            go.isStatic = false;
            Carve(go, halfX, halfZ);
            placed++;
            Physics.SyncTransforms();
            return go;
        }

        /// <summary>A Blender festival prop on the clear spot nearest <paramref name="want"/>, facing <paramref name="faceTo"/>.</summary>
        internal static GameObject Prop(Transform parent, string name, Vector3 want, float halfX, float halfZ, float search, Vector3 faceTo)
        {
            Vector3 at = ClearNear(want, halfX, halfZ, search);
            if (at == Vector3.zero) { skipped++; return null; }
            Vector3 to = faceTo - at; to.y = 0f;
            return Place(parent, name, at, to.sqrMagnitude > 0.01f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : 0f);
        }

        /// <summary>The prop at a spot; its front (-Y in Blender = +Z here) turned to <paramref name="yaw"/>.</summary>
        static GameObject Place(Transform parent, string name, Vector3 at, float yaw, bool carve = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(FestDir + "/" + name + ".fbx");
            if (src == null) { Debug.LogWarning("[Vellmark] missing " + name); skipped++; return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            g.name = name.Substring(3); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var r = g.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var col = g.AddComponent<BoxCollider>();
                var b = r.bounds; col.center = g.transform.InverseTransformPoint(b.center); col.size = Quaternion.Inverse(g.transform.rotation) * b.size;
                col.size = new Vector3(Mathf.Abs(col.size.x), Mathf.Abs(col.size.y), Mathf.Abs(col.size.z));
                g.layer = LayerMask.NameToLayer("Wall");
                if (carve) Carve(g, col.size.x / 2f, col.size.z / 2f);
            }
            placed++;
            Physics.SyncTransforms();
            return g;
        }

        static void Carve(GameObject g, float halfX, float halfZ)
        {
            var ob = g.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(halfX * 2f, 2f, halfZ * 2f); ob.center = new Vector3(0f, 1f, 0f); ob.carving = true;
        }

        /// <summary>The nearest point (rings out to <paramref name="search"/> m) with walkable NavMesh under the whole footprint
        /// and nothing solid in it; Vector3.zero when there's none.</summary>
        static Vector3 ClearNear(Vector3 want, float halfX, float halfZ, float search)
        {
            for (float r = 0f; r <= search; r += 1.5f)
            {
                int steps = r < 0.1f ? 1 : Mathf.Max(8, Mathf.RoundToInt(r * 2.5f));
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    Vector3 p = want + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!NavMesh.SamplePosition(p + Vector3.up * 3f, out var hit, 4f, NavMesh.AllAreas)) continue;
                    p = hit.position;
                    if (Fits(p, halfX, halfZ)) return p;
                }
            }
            return Vector3.zero;
        }

        /// <summary>The middle of the nearest open, level patch (2·<paramref name="half"/> m square, nothing standing in it)
        /// within <paramref name="search"/> m of <paramref name="near"/>; Vector3.zero when there's none.</summary>
        static Vector3 OpenGround(Vector3 near, float half, float search)
        {
            Vector3 best = Vector3.zero; float bestD = float.MaxValue;
            for (float x = -search; x <= search; x += 3f)
                for (float z = -search; z <= search; z += 3f)
                {
                    float d = x * x + z * z; if (d > search * search || d >= bestD) continue;
                    if (!NavMesh.SamplePosition(near + new Vector3(x, 5f, z), out var h, 6f, NavMesh.AllAreas)) continue;
                    if (Vector3.Distance(h.position, near) < 22f) continue;   // not on the square itself (the fountain, the stalls, the speech)
                    if (!Fits(h.position, half, half)) continue;
                    best = h.position; bestD = d;
                }
            return best;
        }

        /// <summary>A long clear patch (the archery lane) near <paramref name="want"/>, in any of eight directions.</summary>
        static Vector3 Clear(Vector3 want, float halfX, float halfZ, float search, out float yaw)
        {
            yaw = 0f;
            for (float r = 0f; r <= search; r += 2f)
                for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(r * 2f)); i++)
                {
                    float a = r < 0.1f ? 0f : i * Mathf.PI * 2f / Mathf.Max(1, Mathf.RoundToInt(r * 2f));
                    Vector3 p = want + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!NavMesh.SamplePosition(p + Vector3.up * 3f, out var hit, 4f, NavMesh.AllAreas)) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        float y = k * 45f;
                        if (Fits(hit.position, halfX, halfZ, y)) { yaw = y; return hit.position; }
                    }
                }
            return Vector3.zero;
        }

        static bool Fits(Vector3 p, float halfX, float halfZ, float yaw = 0f)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            if (Physics.CheckBox(p + Vector3.up * 1.2f, new Vector3(halfX + 0.3f, 1f, halfZ + 0.3f), rot, ~0, QueryTriggerInteraction.Ignore)) return false;
            foreach (var c in new[] { new Vector3(-halfX, 0, -halfZ), new Vector3(halfX, 0, -halfZ), new Vector3(-halfX, 0, halfZ), new Vector3(halfX, 0, halfZ) })
            {
                Vector3 q = p + rot * c;
                if (!NavMesh.SamplePosition(q + Vector3.up, out var h, 1.4f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - p.y) > 0.6f || (new Vector2(h.position.x - q.x, h.position.z - q.z)).magnitude > 0.4f) return false;
            }
            return true;
        }

        static bool Blocked(Vector3 p, float r) => !NavMesh.SamplePosition(p + Vector3.up, out var h, 1f, NavMesh.AllAreas) || Physics.CheckSphere(h.position + Vector3.up * 1.2f, r, ~0, QueryTriggerInteraction.Ignore);

        static Vector3 Nav(Vector3 p, float radius = 6f)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return NavMesh.SamplePosition(p + Vector3.up * 2f, out var hit, radius, NavMesh.AllAreas) ? hit.position : p;
        }

        static Vector3 Landmark(string id, out Vector2 size)
        {
            size = Vector2.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == id) { size = l.size; return Nav(new Vector3(l.at.x, 0f, l.at.y), 20f); }
            return Vector3.zero;
        }

        // ---------------------------------------------------------------- the food and its stall

        static List<ItemDefinition> BuildFood()
        {
            var made = new List<ItemDefinition>
            {
                Food("item_bread", "item_fest_honey_cake", "Honey Cake", "HC", "A round of sweet bread glazed with honey and stamped with the Ruler's crest. Festival fare.", 0.3f, 0f, 30f, 0f, 12),
                Food("item_cooked_meat", "item_fest_spiced_sausage", "Spiced Sausage", "SS", "Pork and pepper on a stick, hot off Mother Pell's griddle. Warms you through.", 0.45f, 40f, 0f, 10f, 16),
                Food("item_red_apple", "item_fest_candied_apple", "Candied Apple", "CA", "An apple in a shell of red sugar. The children of Vellmark wait all year for these.", 0.15f, 0f, 40f, 0f, 8),
                Food("item_fish_cod_cooked", "item_fest_fish_pie", "Harbour Fish Pie", "FP", "Cod and leeks under a thick crust. Heavy, filling, and very good.", 0.6f, 60f, 0f, 15f, 22),
            };
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            string sp = ShopDir + "/" + FoodShop + ".asset";
            var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(sp);
            if (shop == null) { shop = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(shop, sp); }
            shop.id = FoodShop; shop.shopName = "Mother Pell's Griddle"; shop.keeper = "Mother Pell";
            shop.greeting = "Ruler's Day comes once a year, love, and so do my sausages. Eat!";
            shop.buys = new[] { ItemCategory.Consumable }; shop.refreshDays = 1; shop.repairs = false;
            var stock = new List<StockEntry>();
            foreach (var it in made) stock.Add(new StockEntry { item = it, min = 6, max = 12, chance = 1f, always = true });
            shop.stock = stock.ToArray(); EditorUtility.SetDirty(shop);
            if (db != null)
            {
                var items = new List<ItemDefinition>(db.items ?? new ItemDefinition[0]);
                foreach (var it in made) if (it != null && !items.Contains(it)) items.Add(it);
                db.items = items.ToArray();
                var shops = new List<ShopDefinition>(db.shops ?? new ShopDefinition[0]);
                if (!shops.Contains(shop)) shops.Add(shop);
                db.shops = shops.ToArray(); EditorUtility.SetDirty(db);
            }
            return made;
        }

        static ItemDefinition Food(string proto, string id, string name, string label, string text, float hunger, float health, float stamina, float over, int value)
        {
            var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + proto + ".asset");
            if (src == null) { Debug.LogError("[Vellmark] no item " + proto); return null; }
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = Object.Instantiate(src); AssetDatabase.CreateAsset(d, p); } else EditorUtility.CopySerialized(src, d);
            d.name = id; d.id = id; d.displayName = name; d.shortLabel = label; d.description = text;
            d.restoreHunger = hunger; d.restoreHealth = health; d.restoreStamina = stamina; d.overSeconds = over; d.value = value;
            d.iconColor = new Color(1f, 0.82f, 0.55f);
            EditorUtility.SetDirty(d);
            return d;
        }

        static void SetUpMaterials()
        {
            string folder = FestDir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(FestDir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            void M(string n, Color c, float smooth = 0.08f, float metal = 0f) => BlenderPropMaterials.Make(folder, n, lit, c, smooth, metal, null);
            M("FP_Wood", new Color(0.42f, 0.3f, 0.18f)); M("FP_WoodDark", new Color(0.25f, 0.17f, 0.1f)); M("FP_Straw", new Color(0.78f, 0.66f, 0.36f));
            M("FP_Red", new Color(0.6f, 0.12f, 0.12f)); M("FP_Blue", new Color(0.15f, 0.25f, 0.55f)); M("FP_Gold", new Color(0.85f, 0.65f, 0.2f), 0.4f, 0.6f);
            M("FP_Paint", new Color(0.9f, 0.87f, 0.78f)); M("FP_Paper", new Color(0.86f, 0.8f, 0.64f)); M("FP_Ink", new Color(0.12f, 0.1f, 0.09f));
            M("FP_Iron", new Color(0.16f, 0.16f, 0.17f), 0.5f, 0.6f); M("FP_Rope", new Color(0.55f, 0.45f, 0.3f)); M("FP_Slate", new Color(0.12f, 0.14f, 0.13f)); M("FP_Chalk", new Color(0.85f, 0.85f, 0.82f));
            BlenderPropMaterials.Remap(FestDir);
        }

        // ---------------------------------------------------------------- talk

        static DialogueNode Node(string id, bool entry, DialogueCondition[] c, string line, params DialogueChoice[] ch) => VellmarkAct2.Node(id, entry, c, line, ch);
        static DialogueChoice Choice(string text, string next, params DialogueEffect[] fx) => VellmarkAct2.Choice(text, next, null, fx);
        static DialogueCondition[] On => new[] { new DialogueCondition { kind = ConditionKind.FlagSet, key = RulersDay.OnFlag } };

        static DialogueGraph Cook() => VellmarkAct2.Graph("c5_festival_cook",
            Node("hello", true, null, "Honey cakes! Sausages! Apples in red sugar! Pie for the brave! Come on, love, it's Ruler's Day — nobody counts what you eat today.",
                Choice("Show me what you've got.", "", new DialogueEffect { kind = EffectKind.OpenService, key = FoodShop }),
                Choice("Farewell.", "")));

        static DialogueGraph Cups() => VellmarkAct2.Graph("c5_cups",
            Node("hello", true, null, "Find the pea, win the purse! " + FestivalGames.Fee + " gold a go, and " + FestivalGames.FeeTax + " for the city. Three rounds, each one quicker. Take your winnings whenever you like — or go for all three.",
                Choice("I'll play.", "", VellmarkAct2.Custom(FestivalGames.ShellAction)),
                Choice("Not now.", "")));

        static DialogueGraph Fletcher() => VellmarkAct2.Graph("c5_fletcher",
            Node("hello", true, null, "The butts are open! " + FestivalGames.Fee + " coppers a go, and " + FestivalGames.FeeTax + " for the city, because of course. Twenty seconds, three targets on the move. Six hits wins something, fourteen wins the purse.",
                Choice("I'll have a go.", "", VellmarkAct2.Custom(FestivalGames.ArcheryAction)),
                Choice("Not now.", "")));

        static DialogueGraph Hob() => VellmarkAct2.Graph("c5_hob",
            Node("hello", true, null, "Hob the Anvil. Nineteen Ruler's Days, never once put down. " + FestivalGames.Fee + " gold, and " + FestivalGames.FeeTax + " for the city's pocket. Beat me and the purse is yours. Thirty gold.",
                Choice("Grip hands.", "", VellmarkAct2.Custom(FestivalGames.StrengthAction)),
                Choice("Maybe later.", "")));

        static DialogueGraph Bookmaker() => VellmarkAct2.Graph("c5_bookmaker",
            Node("hello", true, null, "Silas Penn, honest odds — well, honest enough. I take slips on the other bouts while the tournament's on, between your own. Every winning slip pays, less the city's tenth. It's always the tenth.",
                Choice("Let me see the board.", "", VellmarkAct2.Custom(FestivalGames.BettingAction)),
                Choice("Farewell.", "")));

        static DialogueGraph Guard() => VellmarkAct2.Graph("c5_festival_guard",
            Node("hello", true, null, "Move along, citizen. Festival orders: no weapons drawn in the streets, no gatherings after the bells, and any word of Vaelor Morne goes straight to the Watch.",
                Choice("Understood.", "")));

        static DialogueGraph Visitor(int i)
        {
            string[] lines =
            {
                "Three weeks on the road for this. Three weeks! And I'd do it again — you never forget your first Ruler's Day.",
                "My husband said we couldn't afford the trip. I said we couldn't afford to miss it. Then I saw the price of a room...",
                "Saffron, pepper, dried figs — I'll sell out by noon. Ruler's Day is the only week the city doesn't argue about my prices. The tax, mind, they never forget.",
                "Six months at sea and I land on Ruler's Day? Somebody up there likes me. Or hates me. Have you seen what they charge for an ale?",
                "Father insisted I see the tournament. 'Watch the champion,' he said, 'and learn what a Hale looks like.' I mostly watch the food.",
                "The Governor speaks at noon, they say. My cousin says she never looks at the crowd once. Says she looks just over our heads.",
            };
            return VellmarkAct2.Graph("c5_visitor_" + i, Node("hello", true, null, lines[i % lines.Length], Choice("Enjoy the festival.", "")));
        }

        static DialogueGraph Bard() => VellmarkAct2.Graph("c5_bard",
            Node("festival", true, On,
                "♪ Hail to the Ruler, who brought us the light, / who sealed up the Sword in the dark of the night! / The Dagger in irons, the Traveller fled — / so raise up your cups to the order instead! ♪ ...The Watch pays double for that one this week. I sing what pays, friend.",
                Choice("Do you know any other songs?", "other"),
                Choice("Farewell.", "")),
            Node("other", false, null,
                "Plenty. None I'd sing in the square today, with all these guards about. Come find me at the Crown & Anchor some quiet night.",
                Choice("Farewell.", "")),
            Node("hello", true, null,
                "Finnegan Lark, at your service — ballads, laments, the odd saucy verse. Ruler's Day's coming, and then I'll sing what the Watch likes to hear. Until then, what the people like.",
                Choice("Farewell.", "")));
    }
}
