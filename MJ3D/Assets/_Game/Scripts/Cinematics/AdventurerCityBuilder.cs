using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The City of Adventurers seen from the sea, for the last scene of Chapter IV: a harbour basin held in by two stone
    /// moles (a lighthouse on one), wooden piers and ships at anchor, a long quay with warehouses, and behind it the city
    /// climbing its hills in terraces — whitewashed houses with red and slate roofs, walls and round towers, trees in the
    /// gardens, and over everything the great Guildhall with its three spires and banners. Primitives only, built far out
    /// at sea for the scene and destroyed after.
    /// </summary>
    public static class AdventurerCityBuilder
    {
        static Shader lit;
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

        static Material M(Color c, float smooth = 0.15f)
        {
            if (mats.TryGetValue(c, out var m) && m != null) return m;
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(lit);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            mats[c] = m;
            return m;
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, float yaw = 0f, float smooth = 0.15f, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale;
            g.transform.rotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.Euler(0f, yaw, 0f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = M(c, smooth);
            r.shadowCastingMode = scale.magnitude > 6f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static readonly Color Stone = new Color(0.72f, 0.69f, 0.62f), StoneDark = new Color(0.55f, 0.52f, 0.47f), Wood = new Color(0.42f, 0.31f, 0.2f),
                              Wall = new Color(0.93f, 0.91f, 0.86f), WallWarm = new Color(0.94f, 0.86f, 0.72f), RoofRed = new Color(0.66f, 0.27f, 0.18f),
                              RoofSlate = new Color(0.3f, 0.36f, 0.45f), Grass = new Color(0.36f, 0.52f, 0.27f), Leaf = new Color(0.25f, 0.45f, 0.22f),
                              Sea = new Color(0.12f, 0.33f, 0.42f), Gold = new Color(0.9f, 0.72f, 0.3f), Banner = new Color(0.62f, 0.12f, 0.12f);

        /// <summary>Where the boat comes to rest: alongside the middle pier.</summary>
        public static Vector3 QuayBerth(Vector3 origin) => origin + new Vector3(10.5f, 0f, 34f);

        public static GameObject Build(Vector3 origin)
        {
            var root = new GameObject("City of Adventurers (scene)").transform;
            var rng = new System.Random(4711);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float sea = origin.y;

            // the sea round it and the basin
            var water = P(PrimitiveType.Plane, root, origin + new Vector3(0f, 0.02f, 100f), new Vector3(140f, 1f, 140f), Sea, 0f, 0.85f);
            water.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // the quay: a long stone front with steps, bollards and warehouses
            float quayZ = 62f, quayTop = sea + 2.4f;
            P(PrimitiveType.Cube, root, origin + new Vector3(0f, 1.2f - 1.5f, quayZ + 8f), new Vector3(220f, 5.4f, 16f), Stone);
            for (int i = -10; i <= 10; i++)
            {
                P(PrimitiveType.Cylinder, root, origin + new Vector3(i * 10f, 2.75f, quayZ + 0.8f), new Vector3(0.45f, 0.35f, 0.45f), StoneDark);
                if (i % 3 == 0)
                {
                    var wh = P(PrimitiveType.Cube, root, origin + new Vector3(i * 10f + R(-2f, 2f), quayTop + 3.2f, quayZ + 12f), new Vector3(R(12f, 16f), 6.4f, 8f), i % 2 == 0 ? WallWarm : Wall);
                    P(PrimitiveType.Cube, root, wh.transform.position + new Vector3(0f, 3.9f, 0f), new Vector3(wh.transform.localScale.x + 0.6f, 2.2f, 6.2f), RoofRed, 0f, 0.1f, new Vector3(45f, 0f, 0f));
                    P(PrimitiveType.Cube, root, wh.transform.position + new Vector3(0f, -1.6f, -4.05f), new Vector3(3f, 3.2f, 0.1f), Wood);
                }
            }
            // piers out into the basin
            for (int k = -2; k <= 2; k++)
            {
                float x = k * 22f + 6f;
                P(PrimitiveType.Cube, root, origin + new Vector3(x, 1.1f, quayZ - 22f), new Vector3(4.5f, 0.35f, 44f), Wood);
                for (int j = 0; j < 9; j++)
                    for (int s = -1; s <= 1; s += 2)
                        P(PrimitiveType.Cylinder, root, origin + new Vector3(x + s * 2.1f, 0.2f, quayZ - 2f - j * 5f), new Vector3(0.35f, 1.4f, 0.35f), StoneDark * 0.8f);
                // crates and barrels on the piers
                for (int j = 0; j < 3; j++) P(PrimitiveType.Cube, root, origin + new Vector3(x + R(-1.2f, 1.2f), 1.75f, quayZ - R(6f, 36f)), Vector3.one * R(0.8f, 1.2f), Wood * 1.2f, R(0f, 90f));
            }
            // the moles: two long arms of stone, a lighthouse on the eastern head
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side * 112f;
                P(PrimitiveType.Cube, root, origin + new Vector3(x0, 0.6f, quayZ - 40f), new Vector3(10f, 4.2f, 96f), StoneDark);
                P(PrimitiveType.Cube, root, origin + new Vector3(x0 - side * 34f, 0.6f, quayZ - 88f), new Vector3(78f, 4.2f, 10f), StoneDark);
            }
            Vector3 lh = origin + new Vector3(70f, 0f, quayZ - 88f);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 9f, 0f), new Vector3(5f, 9f, 5f), Wall);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 9f, 0f), new Vector3(5.1f, 1f, 5.1f), Banner);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 19.4f, 0f), new Vector3(3.6f, 1.4f, 3.6f), StoneDark);
            var lamp = P(PrimitiveType.Sphere, root, lh + new Vector3(0f, 21.2f, 0f), Vector3.one * 2.4f, new Color(1f, 0.9f, 0.6f), 0f, 0.9f);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 23.2f, 0f), new Vector3(4f, 0.6f, 4f), RoofRed);
            // ships at anchor in the basin
            for (int i = 0; i < 5; i++)
            {
                Vector3 sp = origin + new Vector3(R(-85f, 85f), 0f, R(-30f, 15f));
                if (Mathf.Abs(sp.x - 10f) < 18f) sp.x += 40f;   // keep the boat's way in clear
                float yaw = R(-25f, 25f), len = R(16f, 26f);
                var hull = P(PrimitiveType.Cube, root, sp + new Vector3(0f, 1.2f, 0f), new Vector3(len * 0.28f, 2.8f, len), Wood, yaw);
                P(PrimitiveType.Cube, root, sp + new Vector3(0f, 2.75f, 0f), new Vector3(len * 0.3f, 0.3f, len * 1.02f), Wood * 0.75f, yaw);
                int masts = len > 21f ? 2 : 1;
                for (int mi = 0; mi < masts; mi++)
                {
                    Vector3 mp = sp + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, masts == 1 ? 0f : (mi == 0 ? len * 0.2f : -len * 0.18f));
                    P(PrimitiveType.Cylinder, root, mp + new Vector3(0f, 2.6f + len * 0.42f, 0f), new Vector3(0.35f, len * 0.42f, 0.35f), Wood * 0.8f);
                    P(PrimitiveType.Cylinder, root, mp + new Vector3(0f, 2.6f + len * 0.62f, 0f), new Vector3(0.25f, len * 0.22f, 0.25f), Wood * 0.8f, 0f, 0.15f, new Vector3(0f, yaw, 90f));
                    P(PrimitiveType.Cube, root, mp + new Vector3(0f, 2.6f + len * 0.48f, 0.1f), new Vector3(len * 0.38f, len * 0.3f, 0.12f), new Color(0.92f, 0.88f, 0.78f), yaw + 90f);
                }
            }

            // the hills: terraces climbing away from the quay
            float[] tz = { 82f, 112f, 145f, 180f, 220f };
            float[] th = { 6f, 15f, 26f, 39f, 54f };   // the city climbs steeply: every terrace shows over the one below
            for (int t = 0; t < tz.Length; t++)
            {
                float halfW = 150f - t * 16f;
                P(PrimitiveType.Cube, root, origin + new Vector3(0f, th[t] * 0.5f - 1f, tz[t] + 16f), new Vector3(halfW * 2f, th[t] + 2f, 40f), t % 2 == 0 ? Grass : Grass * 0.92f);
                // a wall along each terrace edge, round towers at the ends and every so often
                P(PrimitiveType.Cube, root, origin + new Vector3(0f, th[t] + 0.8f, tz[t] - 3.5f), new Vector3(halfW * 2f - 8f, 2.6f, 1.6f), Stone);
                for (float x = -halfW + 6f; x <= halfW - 6f; x += t == 0 ? 60f : 48f)
                {
                    P(PrimitiveType.Cylinder, root, origin + new Vector3(x, th[t] + 3f, tz[t] - 3.5f), new Vector3(4.2f, 4f, 4.2f), Stone);
                    P(PrimitiveType.Cylinder, root, origin + new Vector3(x, th[t] + 7.6f, tz[t] - 3.5f), new Vector3(4.8f, 0.6f, 4.8f), StoneDark);
                    P(PrimitiveType.Cylinder, root, origin + new Vector3(x, th[t] + 8.9f, tz[t] - 3.5f), new Vector3(3.2f, 0.8f, 3.2f), RoofSlate);
                    P(PrimitiveType.Cylinder, root, origin + new Vector3(x, th[t] + 10.1f, tz[t] - 3.5f), new Vector3(1.6f, 0.6f, 1.6f), RoofSlate);
                }
                // houses packed onto the terrace, with streets between the rows
                int rows = 3;
                for (int row = 0; row < rows; row++)
                {
                    float z = tz[t] + 4f + row * 11f;
                    for (float x = -halfW + 8f; x < halfW - 8f; x += R(7.5f, 11f))
                    {
                        if (t == tz.Length - 1 && Mathf.Abs(x) < 40f) continue;   // the Guildhall's square
                        float w = R(5.5f, 8f), d = R(5.5f, 7.5f), h = R(4.5f, 9f);
                        float y = origin.y + th[t];
                        float yaw = R(-6f, 6f);
                        var body = P(PrimitiveType.Cube, root, new Vector3(origin.x + x, y + h * 0.5f, origin.z + z), new Vector3(w, h, d), rng.NextDouble() < 0.6 ? Wall : WallWarm, yaw);
                        var roofCol = rng.NextDouble() < 0.7 ? RoofRed : RoofSlate;
                        P(PrimitiveType.Cube, root, new Vector3(origin.x + x, y + h + d * 0.22f, origin.z + z), new Vector3(w + 0.5f, d * 0.72f, d * 0.72f), roofCol, 0f, 0.1f, new Vector3(45f, yaw, 0f));
                        // a few windows and a door on the sea side
                        P(PrimitiveType.Cube, root, new Vector3(origin.x + x, y + 1.1f, origin.z + z - d * 0.5f - 0.03f), new Vector3(1.1f, 2.2f, 0.06f), Wood, yaw);
                        if (h > 6f) for (int wi = -1; wi <= 1; wi += 2) P(PrimitiveType.Cube, root, new Vector3(origin.x + x + wi * w * 0.25f, y + h - 2f, origin.z + z - d * 0.5f - 0.03f), new Vector3(0.9f, 1.2f, 0.06f), new Color(0.2f, 0.25f, 0.32f), yaw, 0.7f);
                        if (rng.NextDouble() < 0.2) P(PrimitiveType.Cube, root, new Vector3(origin.x + x + w * 0.3f, y + h + d * 0.4f, origin.z + z), new Vector3(0.7f, 2.2f, 0.7f), StoneDark, yaw);   // a chimney
                    }
                    // trees in the gardens
                    for (int k = 0; k < 6; k++)
                    {
                        float x = R(-halfW + 10f, halfW - 10f);
                        float y = origin.y + th[t];
                        P(PrimitiveType.Cylinder, root, new Vector3(origin.x + x, y + 1.6f, origin.z + z + 5.5f), new Vector3(0.4f, 1.6f, 0.4f), Wood);
                        P(PrimitiveType.Sphere, root, new Vector3(origin.x + x, y + 4f, origin.z + z + 5.5f), Vector3.one * R(3f, 4.6f), Leaf);
                    }
                }
            }

            // the Guildhall on the crown of the hill: a great hall, a dome, three spires and banners
            Vector3 g = origin + new Vector3(0f, th[th.Length - 1], tz[tz.Length - 1] + 18f);
            P(PrimitiveType.Cube, root, g + new Vector3(0f, 12f, 0f), new Vector3(56f, 24f, 30f), Wall);
            P(PrimitiveType.Cube, root, g + new Vector3(0f, 26f, 0f), new Vector3(57f, 11f, 11f), RoofSlate, 0f, 0.25f, new Vector3(45f, 0f, 0f));
            P(PrimitiveType.Sphere, root, g + new Vector3(0f, 34f, 0f), new Vector3(20f, 18f, 20f), Gold, 0f, 0.6f);
            P(PrimitiveType.Cylinder, root, g + new Vector3(0f, 44f, 0f), new Vector3(1.2f, 4f, 1.2f), Gold, 0f, 0.6f);
            for (int s = -1; s <= 1; s++)
            {
                Vector3 sp = g + new Vector3(s * 22f, 0f, s == 0 ? -16f : 0f);
                float hgt = s == 0 ? 62f : 48f;
                P(PrimitiveType.Cylinder, root, sp + new Vector3(0f, hgt * 0.5f, 0f), new Vector3(7f, hgt * 0.5f, 7f), Wall);
                P(PrimitiveType.Cylinder, root, sp + new Vector3(0f, hgt + 0.6f, 0f), new Vector3(8f, 0.8f, 8f), StoneDark);
                // a tapering spire of stacked drums
                for (int k = 0; k < 6; k++)
                {
                    float w = 6.5f - k * 1.05f;
                    P(PrimitiveType.Cylinder, root, sp + new Vector3(0f, hgt + 2f + k * 2.6f, 0f), new Vector3(w, 1.3f, w), RoofSlate, 0f, 0.3f);
                }
                P(PrimitiveType.Cylinder, root, sp + new Vector3(0f, hgt + 19f, 0f), new Vector3(0.25f, 3.5f, 0.25f), Gold, 0f, 0.6f);
                P(PrimitiveType.Cube, root, sp + new Vector3(1.6f, hgt + 20.5f, 0f), new Vector3(3f, 1.8f, 0.08f), Banner);
                for (int b = -1; b <= 1; b += 2) P(PrimitiveType.Cube, root, sp + new Vector3(b * 3.6f, hgt * 0.62f, -3.6f), new Vector3(1.6f, 7f, 0.1f), Banner, s * 0f);
            }
            // the grand stair down to the sea, through every terrace
            for (int t = 0; t < tz.Length; t++)
                P(PrimitiveType.Cube, root, origin + new Vector3(0f, th[t] - 0.2f, tz[t] - 8f), new Vector3(12f, 1f, 14f), Stone, 0f, 0.15f, new Vector3(-24f, 0f, 0f));

            // a lighthouse light that you can see by day too
            var l = new GameObject("Lighthouse Light").AddComponent<Light>(); l.transform.SetParent(root, false);
            l.transform.position = lamp.transform.position; l.type = LightType.Point; l.range = 30f; l.intensity = 2f; l.color = new Color(1f, 0.9f, 0.6f); l.shadows = LightShadows.None;
            // gulls: little white crosses hanging over the basin
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = origin + new Vector3(R(-80f, 80f), R(12f, 30f), R(-20f, 60f));
                P(PrimitiveType.Cube, root, p, new Vector3(1.4f, 0.08f, 0.25f), Color.white, R(0f, 360f), 0.1f, new Vector3(0f, R(0f, 360f), R(-12f, 12f)));
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            return root.gameObject;
        }
    }
}
