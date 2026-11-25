using Ashvale.AI;
using Ashvale.Mountain;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VIII's winter extras (design: "avalanches, thin ice, ice fishing, tracks"): a frozen pond of thin ice on
    /// the high pass, a fishing hole in a thick-iced pond on the Snowfields (Gerd sells the rod), slopes that let go on
    /// the high pass and the crossing, and animal tracks leading off the way to where the animals are.
    /// </summary>
    public static partial class GreyspineBuilder
    {
        /// <summary>The thick pond's fishing hole: off since 2026-11-24 (the user: "take the fishing rods out of Chapter VIII").</summary>
        static readonly bool IceFishing = false;

        /// <summary>The frozen ponds, set where the terrain is shaped (the pass: thin; the Snowfields: thick, a fishing hole).</summary>
        static void AddPonds(Shape[] shapes)
        {
            foreach (var sh in shapes)
            {
                if (sh.index == GreyspineStory.HighPass) sh.ponds = new[] { new Vector3(sh.WayX(20f) + 28f, 20f, 10f) };
                if (sh.index == GreyspineStory.Plateau) sh.ponds = new[] { new Vector3(sh.WayX(-100f) + 30f, -100f, 9f) };
            }
        }

        static Material iceMat;

        static Material IceMaterial()
        {
            if (iceMat != null) return iceMat;
            string path = SceneDir + "/PondIce.mat";
            iceMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (iceMat == null)
            {
                iceMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(iceMat, path);
            }
            iceMat.SetColor("_BaseColor", new Color(0.8f, 0.9f, 0.97f));
            iceMat.SetFloat("_Smoothness", 0.45f); iceMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(iceMat);
            return iceMat;
        }

        static void Winter(Transform region, Shape sh)
        {
            interactLayer = LayerMask.NameToLayer("Interactable");
            foreach (var p in sh.ponds)
            {
                bool thin = sh.index == GreyspineStory.HighPass;
                float y = sh.PondY(p);
                var pond = new GameObject(thin ? "Frozen Pond (thin ice)" : "Frozen Pond");
                pond.transform.SetParent(region, false);
                pond.transform.localPosition = new Vector3(p.x, y, p.y);
                // the dark water under, and the ice sheet over it (the forest kit's pool, iced)
                var water = Kit("FK_MarshPool", pond.transform, new Vector3(0f, 0.02f, 0f), 0f, 1f, false);
                if (water != null) water.transform.localScale = new Vector3(p.z / 4f, 1f, p.z / 2.9f);
                var ice = Kit("FK_MarshPool", pond.transform, new Vector3(0f, 0.12f, 0f), 0f, 1f, false);
                if (ice != null)
                {
                    ice.name = "Ice";
                    ice.transform.localScale = new Vector3(p.z / 4f * 1.02f, 1f, p.z / 2.9f * 1.02f);
                    foreach (var r in ice.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;   // the pool has two (its rim and its water): ice over both
                        for (int m = 0; m < mats.Length; m++) mats[m] = IceMaterial();
                        r.sharedMaterials = mats;
                    }
                }
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    Kit("GK_SnowDrift", pond.transform, new Vector3(Mathf.Sin(a) * (p.z + 1.5f), 0.2f, Mathf.Cos(a) * (p.z + 1.5f)), i * 72f, 0.8f, false);
                }
                var sheetOf = pond.AddComponent<IceSheet>(); sheetOf.radius = p.z; sheetOf.sheet = ice;
                if (thin)
                {
                    var w = new GameObject("Water Under The Ice").AddComponent<Wildwood.WildwoodWater>();
                    w.transform.SetParent(pond.transform, false); w.halfSize = new Vector2(p.z, p.z);
                    var ti = pond.AddComponent<ThinIce>(); ti.radius = p.z; ti.sheet = ice; ti.water = w;
                }
                else if (IceFishing)   // (no fishing in Chapter VIII, the user 2026-11-24: the thick pond stays frozen over)
                {
                    // the hole: open water in a ring of broken ice, and a fishing spot over it
                    var hole = new GameObject("Ice Hole"); hole.transform.SetParent(pond.transform, false);
                    hole.transform.localPosition = new Vector3(p.z * 0.35f, 0f, 0f);
                    var hw = Kit("FK_MarshPool", hole.transform, new Vector3(0f, 0.14f, 0f), 0f, 1f, false);
                    if (hw != null) hw.transform.localScale = new Vector3(0.22f, 1f, 0.3f);
                    Kit("GK_IceRock", hole.transform, new Vector3(1.1f, 0f, 0.4f), 20f, 0.35f, false);
                    var spot = new GameObject("Fishing Through The Ice"); spot.transform.SetParent(hole.transform, false);
                    spot.transform.localPosition = new Vector3(-1.6f, 0f, 0f); spot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    spot.layer = interactLayer;
                    var sc = spot.AddComponent<SphereCollider>(); sc.radius = 1.2f; sc.center = Vector3.up * 0.5f; sc.isTrigger = false;
                    var fs = spot.AddComponent<Coast.FishingSpot>();
                    fs.label = "the ice hole"; fs.water = Coast.FishingSpot.Water.Pond; fs.castDistance = 1.6f; fs.range = 2.6f;
                    fs.waterLevel = region.position.y + y + 0.14f;
                }
            }
            // slopes that let go across the way (the pass and the crossing)
            if (sh.index == GreyspineStory.HighPass || sh.index == GreyspineStory.Crossing)
            {
                foreach (float z in sh.index == GreyspineStory.HighPass ? new[] { -70f, 80f } : new[] { -90f, 20f, 100f })
                {
                    float x = sh.WayX(z);
                    var av = new GameObject("Avalanche Slope"); av.transform.SetParent(region, false);
                    av.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
                    // forward points down the slope (from the higher side of the way)
                    float left = sh.HeightAt(x - 25f, z), right = sh.HeightAt(x + 25f, z);
                    av.transform.localRotation = Quaternion.Euler(0f, left > right ? 90f : -90f, 0f);
                    av.AddComponent<AvalancheZone>();
                }
            }
            // tracks off the way
            // (only where there's snow to hold a print: the high pass's upper half, the Snowfields, the crossing)
            (string animal, string id, int count)[] tracks = sh.index == GreyspineStory.Foothills ? new (string, string, int)[0]
                : sh.index == GreyspineStory.HighPass ? new[] { ("Wolf", "c8_snow_wolf", 3), ("Cat", "c8_mountain_cat", 1), ("Bear", "c8_grey_bear", 1) }
                : sh.index == GreyspineStory.Plateau ? new[] { ("Bear", "c8_grey_bear", 1), ("Cat", "c8_mountain_cat", 2) }
                : new[] { ("Yeti", "c8_yeti", 1) };
            var rng = new System.Random(sh.index * 977);
            for (int i = 0; i < tracks.Length; i++)
            {
                float z0 = sh.index == GreyspineStory.HighPass ? 30f : -RegionHalf + 70f;
                float z = Mathf.Lerp(z0, RegionHalf - 70f, (i + 0.5f) / tracks.Length) + (float)(rng.NextDouble() * 20 - 10);
                float side = i % 2 == 0 ? 1f : -1f, x = sh.WayX(z) + side * 7f;
                if (sh.HeightAt(x, z) < sh.snowLine) continue;
                var go = new GameObject(tracks[i].animal + " Tracks"); go.transform.SetParent(region, false);
                go.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
                go.layer = interactLayer;
                var c = go.AddComponent<SphereCollider>(); c.radius = 1.4f; c.center = Vector3.up * 0.4f; c.isTrigger = false;
                var tt = go.AddComponent<TrackTrail>();
                tt.animal = tracks[i].animal; tt.count = tracks[i].count;
                tt.enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/" + tracks[i].id + ".asset");
                // off the way, winding a little, to the den: only as far as the ground stays walkable (no steeper
                // than about 1 in 2 between steps), at most 34 m
                float reach = 8f, y0 = sh.HeightAt(x, z);
                for (float d = 10f; d <= 34f; d += 2f)
                {
                    float xa = x + side * (d - 2f), xb = x + side * d, zb = z + d * 0.2f;
                    if (Mathf.Abs(sh.HeightAt(xb, zb) - sh.HeightAt(xa, zb - 0.4f)) > 1.0f || Mathf.Abs(sh.HeightAt(xb, zb) - y0) > 8f) break;
                    reach = d;
                }
                var pts = new Vector3[5];
                for (int k = 0; k < pts.Length; k++)
                {
                    float t = (k + 1) / (float)pts.Length;
                    pts[k] = new Vector3(side * (reach * t), 0f, Mathf.Sin(t * 3f + i) * 3f + t * reach * 0.2f);
                }
                tt.points = pts;
            }
        }
    }
}
