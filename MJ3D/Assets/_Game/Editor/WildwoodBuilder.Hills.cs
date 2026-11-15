using System.Collections.Generic;
using Ashvale.Wildwood;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VII's four forest regions on real hills (the rebuild of 2026-11-10, backlog 71–72;
    /// Docs/Ashvale/ashvale-chapter7-rebuild-plan.md). Each is a 1120 m terrain shaped by <see cref="WildwoodMap"/>: the
    /// 700 m square the hero walks, and a belt of forest and rising hills round it that only the camera sees (no void at
    /// the edge). Rivers and clefts are cut into the ground; a rim of rock, thicket in the gaps and unseen walls close the
    /// square. The trees, bushes and rocks are a <see cref="ForestStand"/> (data, not GameObjects), the ground's growth a
    /// <see cref="WildGrowth"/>. What stands in each region (<see cref="HillContent"/>) is in WildwoodBuilder.Places.cs.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        const float HH = WildwoodMap.Half, TH = WildwoodMap.TerrainHalf;
        const int HeightRes = 1025, AlphaRes = 1024;

        /// <summary>The alphamaps, painted after the scene is saved (painted any earlier, they're lost).</summary>
        static readonly List<(Terrain terrain, float[,,] paint)> hillPaint = new List<(Terrain, float[,,])>();
        /// <summary>Trunks and rocks as colliders, only while the NavMesh is baked.</summary>
        static readonly List<GameObject> navOnly = new List<GameObject>();

        static Vector3 G(WildwoodMap.Shape s, float x, float z, float up = 0f) => new Vector3(x, s.HeightAt(x, z) + up, z);
        static Vector3 G(WildwoodMap.Shape s, Vector2 p, float up = 0f) => G(s, p.x, p.y, up);

        /// <summary>One of the four forest regions: its ground, waters, edges, what stands in it, its trees and growth.
        /// Returns its NavMesh surface (baked by <see cref="Build"/> with <see cref="navOnly"/> still in place).</summary>
        static NavMeshSurface HillRegion(Transform parent, int index)
        {
            var s = WildwoodMap.Fresh(index);
            var go = new GameObject("Region " + index + " - " + WildwoodStory.RegionName(index));
            go.transform.SetParent(parent, false);
            go.transform.position = WildwoodMap.Origin(index);
            var region = go.AddComponent<WildwoodRegion>();
            region.index = index;
            region.fog = index == WildwoodStory.Marsh;
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(0f, 60f, 0f);
            surface.size = new Vector3(HH * 2f + 6f, 200f, HH * 2f + 6f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            var t = go.transform;

            var clear = new List<Vector4>();   // x, z, radius: nothing of the stand grows here
            HillPlan(index, s, clear);          // the places' level ground, before the terrain is shaped
            region.terrain = HillTerrain(t, s);
            HillWaters(t, s);
            // the edge: unseen walls on the square (the rim's rock and the thicket in its gaps are what he sees)
            for (int side = 0; side < 4; side++)
            {
                Vector3 c = side == 0 ? new Vector3(0f, 45f, HH) : side == 1 ? new Vector3(0f, 45f, -HH) : side == 2 ? new Vector3(HH, 45f, 0f) : new Vector3(-HH, 45f, 0f);
                Vector3 size = side < 2 ? new Vector3(HH * 2f + 4f, 90f, 2f) : new Vector3(2f, 90f, HH * 2f + 4f);
                Box("Edge", t, c, size, null, wallLayer);
            }
            HillContent(index, t, s, region, clear);

            clear.Add(new Vector4(s.start.x, s.start.y, 7f, 0f));
            var startT = new GameObject("Start").transform; startT.SetParent(t, false); startT.localPosition = G(s, s.start, 0.1f);
            region.start = startT; region.startYaw = 0f;
            if (index == WildwoodStory.Road) Spawn(t, GameSession.ArriveChapter7, G(s, s.start), 0f);
            Spawn(t, "gallery_wildwood_" + index, G(s, s.start), 0f);
            if (index < WildwoodStory.OldForest)
            {
                var ex = new GameObject("Exit North").transform; ex.SetParent(t, false); ex.localPosition = G(s, s.exit, 1.5f);
                // from the way out on to the region's very edge, and tall: it was 4 m deep and 6 m high, and a hero turned
                // back at it (a star up) who walked on past it up the rim stood behind it for good, with nothing to tell
                // him the way out was ten metres back (the user, 2026-11-13: "where do I go now?", at the fen's door)
                var bc = ex.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(18f, 40f, 30f); bc.center = new Vector3(0f, 8f, 11f);
                ex.gameObject.layer = triggerLayer;
                ex.gameObject.AddComponent<RegionExit>();
            }
            HillStand(t, s, index, clear);
            HillGrowth(t, index, region.terrain);
            return surface;
        }

        // ================================================================= the ground

        static Terrain HillTerrain(Transform parent, WildwoodMap.Shape s)
        {
            if (!ForestFloorBaker.Ready) ForestFloorBaker.Bake();
            var data = new TerrainData();
            data.heightmapResolution = HeightRes;
            data.size = new Vector3(TH * 2f, WildwoodMap.MaxHeight, TH * 2f);
            var h = new float[HeightRes, HeightRes];
            float cell = TH * 2f / (HeightRes - 1);
            for (int iz = 0; iz < HeightRes; iz++)
            {
                if ((iz & 63) == 0) EditorUtility.DisplayProgressBar("Wildwood", "Shaping region " + s.index, iz / (float)HeightRes);
                for (int ix = 0; ix < HeightRes; ix++)
                    h[iz, ix] = Mathf.Clamp01(s.HeightAt(-TH + ix * cell, -TH + iz * cell) / WildwoodMap.MaxHeight);
            }
            data.SetHeights(0, 0, h);
            var layers = new TerrainLayer[ForestFloorBaker.Layers.Length];
            float[] tile = { 6f, 6f, 7f, 5f, 10f };
            for (int i = 0; i < layers.Length; i++) layers[i] = ForestFloorBaker.Layer(ForestFloorBaker.Layers[i], tile[i]);
            data.terrainLayers = layers;
            data.alphamapResolution = AlphaRes;
            var al = new float[AlphaRes, AlphaRes, layers.Length];
            bool pines = s.index == WildwoodStory.Pines, fen = s.index == WildwoodStory.Marsh, old = s.index == WildwoodStory.OldForest;
            for (int iz = 0; iz < AlphaRes; iz++)
            {
                if ((iz & 63) == 0) EditorUtility.DisplayProgressBar("Wildwood", "Painting region " + s.index, iz / (float)AlphaRes);
                for (int ix = 0; ix < AlphaRes; ix++)
                {
                    float x = -TH + ix / (float)(AlphaRes - 1) * TH * 2f, z = -TH + iz / (float)(AlphaRes - 1) * TH * 2f;
                    // how steep, from the heights just laid (cheaper than asking the shape four times)
                    int hx = Mathf.Clamp(Mathf.RoundToInt((x + TH) / cell), 1, HeightRes - 2), hz = Mathf.Clamp(Mathf.RoundToInt((z + TH) / cell), 1, HeightRes - 2);
                    float dx = (h[hz, hx + 1] - h[hz, hx - 1]) * WildwoodMap.MaxHeight, dz = (h[hz + 1, hx] - h[hz - 1, hx]) * WildwoodMap.MaxHeight;
                    float steep = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) / (2f * cell)) * Mathf.Rad2Deg;
                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(33f, 43f, steep));
                    float dirt = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.3f, 1.1f, s.PathDistance(x, z)));
                    float patch = Mathf.PerlinNoise(x * 0.02f + s.index * 5f, z * 0.02f + 3f);
                    float mud = 0f;
                    foreach (var c in s.channels) if (c.Wet) mud = Mathf.Max(mud, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(c.width * 0.5f, c.width * 0.5f + c.bank + 2.5f, c.Distance(x, z, out _))));
                    foreach (var p in s.ponds) mud = Mathf.Max(mud, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.radius, p.radius + 4f, (new Vector2(x, z) - p.at).magnitude)));
                    float grass, moss;
                    if (fen)
                    {
                        bool bog = z > WildwoodMap.BogSouth - 6f && z < WildwoodMap.BogNorth + 6f;
                        mud = Mathf.Max(mud, bog ? 0.85f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.7f, patch)) * 0.8f);
                        grass = 1f; moss = 0f;
                    }
                    else if (pines) { moss = 1f; grass = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.8f, patch)); moss -= grass; }
                    else if (old) { moss = 1f; grass = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.72f, patch)) * 0.8f; moss -= grass; }
                    else { grass = 1f; moss = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.82f, patch)) * 0.7f; grass -= moss; }
                    float soft = (1f - rock) * (1f - dirt);
                    float m = mud * soft;
                    al[iz, ix, ForestFloorBaker.Rock] = rock;
                    al[iz, ix, ForestFloorBaker.Dirt] = dirt * (1f - rock);
                    al[iz, ix, ForestFloorBaker.Mud] = m;
                    al[iz, ix, ForestFloorBaker.Grass] = grass * (soft - m);
                    al[iz, ix, ForestFloorBaker.Moss] = moss * (soft - m);
                }
            }
            EditorUtility.ClearProgressBar();
            string asset = SceneDir + "/Terrain-Wildwood-" + s.index + ".asset";
            AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(data, asset);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Ground";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-TH, 0f, -TH);
            go.layer = groundLayer;
            go.isStatic = true;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 300f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hillPaint.Add((terrain, al));
            return terrain;
        }

        /// <summary>The rivers' and pools' water (flat strips and discs at each one's level), where it can be waded (the
        /// trail breaks there) and heard, and the deep or sheer channels shut out of the NavMesh but for their crossings.</summary>
        static void HillWaters(Transform t, WildwoodMap.Shape s)
        {
            var root = new GameObject("Waters").transform; root.SetParent(t, false);
            foreach (var c in s.channels)
            {
                for (int i = 0; i + 1 < c.line.Length; i++)
                {
                    Vector2 a = c.line[i], b = c.line[i + 1];
                    float len = (b - a).magnitude, yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                    if (c.Wet)
                    {
                        Strip(root, "Water " + c.name, new Vector3(a.x, c.water, a.y), new Vector3(b.x, c.water, b.y), c.width + c.bank * 1.2f, mWater, false);
                        if (Mathf.Min(Mathf.Abs(a.x), Mathf.Abs(b.x)) > HH + 20f) continue;   // nobody wades out there
                        var w = new GameObject("Water Area " + c.name).AddComponent<WildwoodWater>();
                        w.transform.SetParent(root, false);
                        w.transform.localPosition = new Vector3((a.x + b.x) * 0.5f, c.water, (a.y + b.y) * 0.5f);
                        w.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                        w.halfSize = new Vector2(c.width * 0.5f, len * 0.5f + 1f); w.box = true;
                        w.label = c.width > 10f ? "the river" : "the stream";
                        if (c.width > 10f) { var ws = w.gameObject.AddComponent<Ashvale.Audio.WaterSound>(); ws.half = w.halfSize; }
                    }
                    if (!c.barrier) continue;
                    // no walking in it: pieces of "not walkable" along the channel, left open at its crossings
                    float pieces = Mathf.Ceil(len / 6f);
                    for (int k = 0; k < pieces; k++)
                    {
                        Vector2 m = Vector2.Lerp(a, b, (k + 0.5f) / pieces);
                        if (Mathf.Abs(m.x) > HH + 8f || Mathf.Abs(m.y) > HH + 8f) continue;
                        bool crossing = false;
                        foreach (var f in c.fords) if ((new Vector2(f.x, f.y) - m).magnitude < f.z + 3.5f) { crossing = true; break; }
                        if (crossing) continue;
                        var vol = new GameObject("No Walking " + c.name).AddComponent<NavMeshModifierVolume>();
                        // (on the ground's layer: a NavMeshSurface skips every modifier volume whose layer is not in its
                        // own layer mask. Left on Default, none of these counted, and the Alder could be walked across
                        // along its bed anywhere: the user, 2026-11-10)
                        vol.gameObject.layer = groundLayer;
                        vol.transform.SetParent(root, false);
                        vol.transform.localPosition = new Vector3(m.x, s.HeightAt(m.x, m.y), m.y);
                        vol.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                        vol.size = new Vector3(c.width + (c.Wet ? 1f : c.bank * 2f + 1f), 40f, len / pieces + 0.6f);
                        vol.center = Vector3.zero;
                        vol.area = 1;   // Not Walkable
                    }
                }
            }
            foreach (var p in s.ponds)
            {
                var disc = BuilderUtil.Shape(PrimitiveType.Cylinder, "Pool", root, new Vector3(p.at.x, p.water - 0.005f, p.at.y), new Vector3(p.radius * 2f + 2f, 0.005f, p.radius * 2f + 2f), mWater, false, null, true);
                disc.isStatic = true;
                var w = new GameObject("Water Area pool").AddComponent<WildwoodWater>();
                w.transform.SetParent(root, false); w.transform.localPosition = new Vector3(p.at.x, p.water, p.at.y);
                w.halfSize = new Vector2(p.radius, p.radius); w.hole = p.island;
                w.label = p.spring ? "the spring" : p.island > 0f ? "the mere" : "the pool";
                w.foul = s.index == WildwoodStory.Marsh && !p.spring;   // the fen's standing water is not for drinking; its springs are
            }
        }

        // ================================================================= the stand: trees, bushes, rocks

        static (float y, float r) Crown(string kind)
        {
            switch (kind)
            {
                case "FK_Oak": return (6.2f, 3.0f);
                case "FK_OakB": return (5.2f, 2.5f);
                case "FK_Birch": return (7.0f, 1.9f);
                case "FK_Pine": return (8.0f, 3.0f);
                case "FK_PineYoung": return (3.9f, 1.6f);
                case "FK_AncientTree": return (12.8f, 6.0f);
                default: return (0f, 0f);
            }
        }

        static int StandKind(List<ForestStand.Kind> kinds, string name, float trunk = 0f, Vector3 solid = default, float cover = 0f, bool thick = false, bool shadows = true)
        {
            // the same piece may stand as two kinds: a thick bush he can hide in, and the same bush as mere hedge along the
            // square's edge. They were told apart by name alone, so the hedge's hundreds of bushes were all hiding places
            // (the user, 2026-11-15, forty marks in one spot: "I don't understand how you came to put 40 in one place")
            for (int i = 0; i < kinds.Count; i++) if (kinds[i].name == name && Mathf.Approximately(kinds[i].cover, cover) && kinds[i].thick == thick) return i;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + name + ".fbx");
            var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
            var mr = src != null ? src.GetComponentInChildren<MeshRenderer>() : null;
            if (mf == null || mr == null) { Debug.LogWarning("[Wildwood] missing kit piece " + name); return -1; }
            var crown = Crown(name);
            kinds.Add(new ForestStand.Kind { name = name, mesh = mf.sharedMesh, materials = mr.sharedMaterials, shadows = shadows, trunk = trunk, solid = solid, crownY = crown.y, crownRadius = crown.r, cover = cover, thick = thick });
            return kinds.Count - 1;
        }

        /// <summary>Nothing of the stand may stand here: a cleared spot, a path, water, a channel, rock too steep, a wall.</summary>
        static bool StandBlocked(WildwoodMap.Shape s, List<Vector4> clear, float x, float z, float pathMargin, bool allowSteep = false)
        {
            foreach (var k in clear) { float dx = x - k.x, dz = z - k.y; if (dx * dx + dz * dz < k.z * k.z) return true; }
            foreach (var p in s.pads) { float dx = x - p.x, dz = z - p.y; if (dx * dx + dz * dz < (p.z - 1f) * (p.z - 1f)) return true; }
            if (s.PathDistance(x, z) < pathMargin) return true;
            if (s.InChannel(x, z, 0.5f) || s.PondAt(x, z, 1f) != null) return true;
            if (s.index == WildwoodStory.Marsh && x > WildwoodMap.FireBandMin.x - 1f && x < WildwoodMap.FireBandMax.x + 1f && z > WildwoodMap.FireBandMin.y - 1f && z < WildwoodMap.FireBandMax.y + 1f) return true;   // the fire's band has real trees
            if (!allowSteep && s.Steepness(x, z) > 36f) return true;
            return false;
        }

        static void HillStand(Transform t, WildwoodMap.Shape s, int index, List<Vector4> clear)
        {
            var kinds = new List<ForestStand.Kind>();
            var items = new List<float>(120000);
            var rng = new System.Random(7100 + index);
            void Add(int kind, float x, float z, float scale, float sink = 0.04f)
            {
                if (kind < 0) return;
                items.Add(x); items.Add(s.HeightAt(x, z) - sink); items.Add(z); items.Add((float)rng.NextDouble() * 360f); items.Add(scale); items.Add(kind);
            }
            float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            bool fen = index == WildwoodStory.Marsh;
            float area = TH * 2f * TH * 2f, play = HH * 2f * HH * 2f;

            // trees, over the whole terrain (the belt outside the square is only seen): thinner in the fen's bog
            float density = index == WildwoodStory.Road ? 0.0105f : index == WildwoodStory.Pines ? 0.014f : fen ? 0.0062f : 0.0092f;
            int want = Mathf.RoundToInt(area * density);
            EditorUtility.DisplayProgressBar("Wildwood", "Planting region " + index, 0.2f);
            for (int i = 0, n = 0; i < want * 3 && n < want; i++)
            {
                float x = Rnd(-TH + 3f, TH - 3f), z = Rnd(-TH + 3f, TH - 3f);
                var kind = PickTree(rng, index);
                bool giant = kind.name == "FK_AncientTree";
                if (fen && z > WildwoodMap.BogSouth && z < WildwoodMap.BogNorth && Mathf.Abs(x) < HH && rng.NextDouble() < 0.55) continue;
                if (StandBlocked(s, clear, x, z, (index == WildwoodStory.Road ? 2.5f : 1.6f) + (giant ? 3f : 0f))) continue;
                Add(StandKind(kinds, kind.name, kind.trunk), x, z, Rnd(0.8f, 1.25f));
                n++;
            }
            // cover: bushes, thick bushes and tall grass inside the square (reeds and cattails in the fen)
            string[] cover = fen ? new[] { "FK_Reeds", "FK_Bush", "FK_TallGrass", "FK_BushThick", "FK_Cattails", "FK_Reeds" }
                                 : new[] { "FK_Bush", "FK_BushThick", "FK_TallGrass", "FK_TallGrass", "FK_Bush" };
            want = Mathf.RoundToInt(play * (fen ? 0.0056f : 0.0046f));
            for (int i = 0, n = 0; i < want * 3 && n < want; i++)
            {
                float x = Rnd(-HH + 4f, HH - 4f), z = Rnd(-HH + 4f, HH - 4f);
                if (StandBlocked(s, clear, x, z, 1.2f)) continue;
                string k = cover[rng.Next(cover.Length)];
                bool thick = k == "FK_BushThick";
                Add(StandKind(kinds, k, 0f, default, thick ? 2.0f : k == "FK_Bush" ? 1.1f : k == "FK_Cattails" ? 0.7f : 1.0f, thick, thick || k == "FK_Bush"), x, z, Rnd(0.9f, 1.25f));
                n++;
            }
            // the same bushes out in the belt, where they hide nobody
            want = Mathf.RoundToInt((area - play) * 0.0022f);
            for (int i = 0, n = 0; i < want * 3 && n < want; i++)
            {
                float x = Rnd(-TH + 3f, TH - 3f), z = Rnd(-TH + 3f, TH - 3f);
                if (Mathf.Abs(x) < HH && Mathf.Abs(z) < HH) continue;
                if (StandBlocked(s, clear, x, z, 1.2f)) continue;
                Add(StandKind(kinds, rng.NextDouble() < 0.5 ? "FK_Bush" : "FK_TallGrass", 0f, default, 0f, false, false), x, z, Rnd(0.9f, 1.3f));
                n++;
            }
            // the thicket in the rim's gaps and along the square's edge wherever the ground lets him reach it
            for (float a = -HH; a <= HH; a += 2.2f)
                foreach (var e in new[] { new Vector2(a, HH + 1.5f), new Vector2(a, -HH - 1.5f), new Vector2(HH + 1.5f, a), new Vector2(-HH - 1.5f, a) })
                {
                    if (s.Steepness(e.x, e.y) > 30f || s.WaterAt(e.x, e.y) != null) continue;
                    for (int row = 0; row < 3; row++)
                    {
                        Vector2 o = e + e.normalized * row * 1.9f + new Vector2(Rnd(-0.6f, 0.6f), Rnd(-0.6f, 0.6f));
                        if (s.InChannel(o.x, o.y, -1f)) continue;
                        Add(StandKind(kinds, "FK_BushThick", 0f, default, 0f, false, true), o.x, o.y, Rnd(1.5f, 2.1f));
                    }
                }
            // a screen of thick bushes across the dell's mouth in the old wood (the user, 2026-11-15, of the dell, his
            // refuge: "set bushes or something round it, ones you can't crawl into, that shut off the horizon, so that it
            // makes sense they don't see I have gone in"): three rows from ridge to ridge, a gap where the path goes
            // through. Mere hedge: no cover, no hiding place
            if (index == WildwoodStory.OldForest)
                for (float a = -(WildwoodMap.DellScreenHalf); a <= WildwoodMap.DellScreenHalf; a += 2.2f)
                {
                    if (Mathf.Abs(a) < WildwoodMap.DellScreenGap) continue;
                    for (int row = 0; row < 3; row++)
                    {
                        Vector2 o = new Vector2(a + Rnd(-0.6f, 0.6f), WildwoodMap.DellScreenZ + row * 1.9f + Rnd(-0.6f, 0.6f));
                        if (s.Steepness(o.x, o.y) > 30f || s.InChannel(o.x, o.y, -1f)) continue;
                        Add(StandKind(kinds, "FK_BushThick", 0f, default, 0f, false, true), o.x, o.y, Rnd(1.6f, 2.2f));
                    }
                }
            // fallen logs, stumps, rocks (the big ones stand in the way), ferns, flowers, mushrooms
            want = Mathf.RoundToInt(play * 0.00042f);
            for (int i = 0, n = 0; i < want * 4 && n < want; i++)
            {
                float x = Rnd(-HH + 6f, HH - 6f), z = Rnd(-HH + 6f, HH - 6f);
                if (StandBlocked(s, clear, x, z, 2.5f)) continue;
                bool log = rng.NextDouble() < 0.45;
                Add(log ? StandKind(kinds, "FK_FallenLog", 0f, new Vector3(4.6f, 0.7f, 0.8f)) : StandKind(kinds, "FK_Stump"), x, z, Rnd(0.9f, 1.2f));
                n++;
            }
            string[] rocks = { "FK_Rock", "FK_RockB", "FK_Boulder", "FK_Stones" };
            want = Mathf.RoundToInt(area * (fen ? 0.0003f : 0.0008f));
            for (int i = 0, n = 0; i < want * 4 && n < want; i++)
            {
                float x = Rnd(-TH + 4f, TH - 4f), z = Rnd(-TH + 4f, TH - 4f);
                if (StandBlocked(s, clear, x, z, 2.5f, true)) continue;
                string k = rocks[rng.Next(rocks.Length)];
                Add(StandKind(kinds, k, 0f, k == "FK_Boulder" ? new Vector3(3.6f, 2.4f, 3.0f) : k == "FK_Stones" ? Vector3.zero : new Vector3(1.4f, 1f, 1.2f)), x, z, Rnd(0.8f, 1.4f), 0.1f);
                n++;
            }
            string[] small = { "FK_Fern", "FK_Fern", "FK_Flowers", "FK_Mushrooms" };
            want = Mathf.RoundToInt(play * 0.0038f);
            for (int i = 0, n = 0; i < want * 3 && n < want; i++)
            {
                float x = Rnd(-HH, HH), z = Rnd(-HH, HH);
                if (StandBlocked(s, clear, x, z, 1f)) continue;
                string k = fen && rng.NextDouble() < 0.6 ? "FK_Reeds" : small[rng.Next(small.Length)];
                Add(StandKind(kinds, k == "FK_Reeds" ? "FK_Reeds" : k, 0f, default, k == "FK_Reeds" ? 1.0f : 0f, false, false), x, z, Rnd(0.8f, 1.3f));
                n++;
            }
            EditorUtility.ClearProgressBar();

            string path = SceneDir + "/Wildwood-Stand-" + index + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<StandData>(path);
            if (data == null) { data = ScriptableObject.CreateInstance<StandData>(); AssetDatabase.CreateAsset(data, path); }
            data.items = items.ToArray();
            EditorUtility.SetDirty(data);
            var stand = new GameObject("Forest Stand").AddComponent<ForestStand>();
            stand.transform.SetParent(t, false);
            stand.kinds = kinds.ToArray();
            stand.data = data;

            // for the NavMesh's bake only: every trunk, log and rock in the square as a collider
            var temp = new GameObject("Stand (NavMesh bake only)");
            temp.transform.SetParent(t, false);
            const int S = StandData.Stride;
            for (int i = 0; i < items.Count; i += S)
            {
                var kind = kinds[(int)items[i + 5]];
                if (kind.trunk <= 0f && kind.solid == Vector3.zero) continue;
                if (Mathf.Abs(items[i]) > HH + 2f || Mathf.Abs(items[i + 2]) > HH + 2f) continue;
                var g = new GameObject("t") { layer = wallLayer };
                g.transform.SetParent(temp.transform, false);
                g.transform.localPosition = new Vector3(items[i], items[i + 1], items[i + 2]);
                g.transform.localRotation = Quaternion.Euler(0f, items[i + 3], 0f);
                float sc = items[i + 4];
                if (kind.trunk > 0f) { var cc = g.AddComponent<CapsuleCollider>(); cc.radius = (kind.trunk + 0.15f) * sc; cc.height = 3f * sc; cc.center = Vector3.up * 1.5f * sc; }
                else { var bc = g.AddComponent<BoxCollider>(); bc.size = kind.solid * sc; bc.center = new Vector3(0f, kind.solid.y * sc * 0.5f, 0f); }
            }
            navOnly.Add(temp);
            Debug.Log("[Wildwood] region " + index + ": " + items.Count / S + " in the stand, " + temp.transform.childCount + " trunks and rocks for the NavMesh");
        }

        static void HillGrowth(Transform t, int index, Terrain terrain)
        {
            var kinds = new List<WildGrowth.Kind>();
            var mix = GrowthMix(index);
            for (int k = 0; k < GrowthKinds.Length; k++)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + GrowthKinds[k].name + ".fbx");
                var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
                var mr = src != null ? src.GetComponentInChildren<MeshRenderer>() : null;
                if (mf == null || mr == null) { Debug.LogWarning("[Wildwood] missing ground growth " + GrowthKinds[k].name); continue; }
                kinds.Add(new WildGrowth.Kind { name = GrowthKinds[k].name, mesh = mf.sharedMesh, materials = mr.sharedMaterials, shadows = GrowthKinds[k].shadows, weight = mix[k] });
            }
            var g = new GameObject("Ground Growth").AddComponent<WildGrowth>();
            g.transform.SetParent(t, false);
            g.kinds = kinds.ToArray();
            g.region = index; g.terrain = terrain; g.seed = 9100 + index;
        }

        /// <summary>After the scene is saved: the terrains' paint, and the scene saved again.</summary>
        static void PaintHills()
        {
            foreach (var (terrain, paint) in hillPaint)
            {
                if (terrain == null) continue;
                terrain.terrainData.SetAlphamaps(0, 0, paint);
                EditorUtility.SetDirty(terrain.terrainData);
            }
            hillPaint.Clear();
        }

        /// <summary>A look at one region's ground alone (no people, no tasks): Scenes/Chapter7 Wildwood/HillsTest.unity.</summary>
        public static void BuildHillsTest(int index)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Wildwood] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            var scene = BuilderUtil.NewEmptyScene();
            Materials();
            Lighting();
            hillPaint.Clear(); navOnly.Clear();
            var root = new GameObject("Wildwood").transform;
            var surface = HillRegion(root, index);
            surface.transform.position = Vector3.zero;
            foreach (var g in navOnly) if (g != null) Object.DestroyImmediate(g);
            navOnly.Clear();
            string path = SceneDir + "/HillsTest.unity";
            EditorSceneManager.SaveScene(scene, path);
            PaintHills();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
