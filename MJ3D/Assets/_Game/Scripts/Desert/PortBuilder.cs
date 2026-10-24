using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The harbour at the end of the Sunscar, built for the last cutscene of Chapter II past the dune wall on the map's
    /// north edge: a sand slope down to a beach, the sea, three piers, ships at anchor, whitewashed houses and a tavern
    /// with lanterns, a lighthouse. Primitives only; destroyed when the scene ends.
    /// </summary>
    public static class PortBuilder
    {
        static Shader lit;

        static Material M(Color c, float smooth = 0.2f, Color? emission = null)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(lit);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
            return m;
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(t);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale; g.transform.rotation = Quaternion.Euler(euler);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <param name="edge">Where the terrain ends (x, z of the dune wall's far side).</param>
        public static GameObject Build(Vector3 edge)
        {
            var root = new GameObject("Harbour (cutscene)").transform;
            var terrain = Terrain.activeTerrain;
            float top = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, edge.z - 1f)) + terrain.transform.position.y : 11f;
            float z0 = edge.z - 0.5f, beachZ = z0 + 52f, seaZ = beachZ + 20f;

            var sand = M(new Color(0.84f, 0.7f, 0.48f), 0.05f);
            var wet = M(new Color(0.66f, 0.55f, 0.38f), 0.3f);
            var waterGo = GameObject.Find("Pool Water");
            var water = waterGo != null && waterGo.GetComponent<Renderer>() != null ? waterGo.GetComponent<Renderer>().sharedMaterial : M(new Color(0.1f, 0.35f, 0.5f), 0.9f);
            var wood = M(new Color(0.42f, 0.28f, 0.16f));
            var darkWood = M(new Color(0.26f, 0.17f, 0.1f));
            var white = M(new Color(0.92f, 0.89f, 0.82f));
            var roof = M(new Color(0.72f, 0.33f, 0.2f));
            var sail = M(new Color(0.93f, 0.88f, 0.76f));
            var red = M(new Color(0.7f, 0.18f, 0.14f));
            var glow = M(new Color(1f, 0.8f, 0.45f), 0.2f, new Color(1f, 0.65f, 0.3f) * 2.5f);

            // the slope down from the dune wall, the beach, the sea
            float run = beachZ - z0, drop = top - 0.3f;
            float len = Mathf.Sqrt(run * run + drop * drop), ang = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            P(PrimitiveType.Cube, root, new Vector3(0f, top - drop * 0.5f - 0.3f, z0 + run * 0.5f), new Vector3(520f, 0.6f, len), sand, new Vector3(ang, 0f, 0f));
            P(PrimitiveType.Cube, root, new Vector3(0f, 0.1f, beachZ + 10f), new Vector3(520f, 0.4f, 21f), sand);
            P(PrimitiveType.Cube, root, new Vector3(0f, 0.05f, seaZ - 1f), new Vector3(520f, 0.3f, 4f), wet);
            P(PrimitiveType.Cube, root, new Vector3(0f, -0.15f, seaZ + 350f), new Vector3(1400f, 0.2f, 700f), water);

            // three piers
            foreach (float x in new[] { -40f, 0f, 42f })
            {
                P(PrimitiveType.Cube, root, new Vector3(x, 0.7f, seaZ + 12f), new Vector3(3.2f, 0.25f, 30f), wood);
                for (int i = 0; i < 6; i++)
                    foreach (float s in new[] { -1.4f, 1.4f })
                        P(PrimitiveType.Cylinder, root, new Vector3(x + s, 0.3f, seaZ + i * 5.5f), new Vector3(0.3f, 1f, 0.3f), darkWood);
            }

            // ships at anchor and at the piers
            Ship(root, new Vector3(-48f, 0f, seaZ + 18f), 0f, wood, darkWood, sail, 1f);
            Ship(root, new Vector3(9f, 0f, seaZ + 20f), 180f, wood, darkWood, sail, 1.15f);
            Ship(root, new Vector3(36f, 0f, seaZ + 48f), 75f, darkWood, wood, sail, 1.4f);
            Ship(root, new Vector3(-20f, 0f, seaZ + 70f), 110f, wood, darkWood, red, 0.9f);
            Ship(root, new Vector3(90f, 0f, seaZ + 95f), 40f, wood, darkWood, sail, 1.2f);

            // the harbour town along the beach
            float hz = beachZ + 6f;
            float[] xs = { -95f, -78f, -60f, -22f, 20f, 60f, 76f, 94f };
            for (int i = 0; i < xs.Length; i++)
                House(root, new Vector3(xs[i], 0.3f, hz + (i % 2) * 4f), 6f + (i % 3), 4f + (i % 2), white, roof, darkWood, glow);
            // the tavern: bigger, a hanging sign and lanterns
            var tav = House(root, new Vector3(-40f, 0.3f, hz + 3f), 11f, 5.5f, white, roof, darkWood, glow);
            P(PrimitiveType.Cube, root, tav + new Vector3(3f, 3.8f, -4.3f), new Vector3(1.6f, 1f, 0.12f), red);
            var props = new[] { "Props/Barrel", "Props/Cart", "Props/Barrel", "Props/Lantern", "Props/Barrel" };
            for (int i = 0; i < props.Length; i++)
            {
                var pf = Resources.Load<GameObject>(props[i]);
                if (pf == null) continue;
                var go = Object.Instantiate(pf, root);
                go.transform.position = new Vector3(-8f + i * 4.5f, 0.3f, seaZ - 3f);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            }

            // the lighthouse on the point
            Vector3 lh = new Vector3(118f, 0f, seaZ + 6f);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 1.5f, 0f), new Vector3(9f, 1.5f, 9f), M(new Color(0.55f, 0.5f, 0.45f)));
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 9f, 0f), new Vector3(4f, 6f, 4f), white);
            P(PrimitiveType.Cylinder, root, lh + new Vector3(0f, 8f, 0f), new Vector3(4.1f, 1.2f, 4.1f), red);
            P(PrimitiveType.Sphere, root, lh + new Vector3(0f, 16f, 0f), Vector3.one * 2.4f, glow);
            Lamp(root, lh + new Vector3(0f, 16f, 0f), 6f, 40f);

            // a few people on the quay
            for (int i = 0; i < 6; i++)
                {
                    // the port's people: Saltreach sailors (Chapter III's crew models, in turn)
                    var vis = CharacterVisuals.ForName(new[] { "c3_hal", "c3_bram", "c3_tamsin", "c3_wick", "c3_jory", "c3_mate" }[i]) ?? CharacterVisuals.Villager;
                    if (vis == null) continue;
                    var v = Object.Instantiate(vis, root);
                    v.transform.position = new Vector3(-30f + i * 11f, 0.3f, seaZ - 5f + (i % 3) * 2f);
                    v.transform.rotation = Quaternion.Euler(0f, i * 67f, 0f);
                    if (!KayKitRig.IsKayKit(v)) CharacterVisual.Tint(v, Color.HSVToRGB((i * 0.17f) % 1f, 0.4f, 0.75f));
                }
            return root.gameObject;
        }

        static void Ship(Transform root, Vector3 at, float yaw, Material hull, Material trim, Material sailMat, float size)
        {
            var s = new GameObject("Ship").transform;
            s.SetParent(root, false); s.position = at; s.rotation = Quaternion.Euler(0f, yaw, 0f); s.localScale = Vector3.one * size;
            Part(s, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(4.6f, 2f, 13f), hull, Vector3.zero);
            Part(s, PrimitiveType.Cube, new Vector3(0f, 0.9f, 7.4f), new Vector3(3.2f, 1.8f, 3.2f), hull, new Vector3(0f, 45f, 0f));
            Part(s, PrimitiveType.Cube, new Vector3(0f, 1.85f, -5.6f), new Vector3(4.6f, 1.6f, 2.6f), trim, Vector3.zero);
            Part(s, PrimitiveType.Cube, new Vector3(0f, 1.82f, 0.5f), new Vector3(4.4f, 0.1f, 12.4f), trim, Vector3.zero);
            Part(s, PrimitiveType.Cylinder, new Vector3(0f, 6.5f, 1.5f), new Vector3(0.3f, 5f, 0.3f), trim, Vector3.zero);
            Part(s, PrimitiveType.Cube, new Vector3(0f, 7.2f, 1.7f), new Vector3(5.5f, 5f, 0.12f), sailMat, Vector3.zero);
            Part(s, PrimitiveType.Cylinder, new Vector3(0f, 5f, -3.6f), new Vector3(0.24f, 3.5f, 0.24f), trim, Vector3.zero);
            Part(s, PrimitiveType.Cube, new Vector3(0f, 5.6f, -3.45f), new Vector3(3.8f, 3.2f, 0.1f), sailMat, Vector3.zero);
        }

        static void Part(Transform parent, PrimitiveType t, Vector3 local, Vector3 scale, Material m, Vector3 euler)
        {
            var g = GameObject.CreatePrimitive(t);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        /// <summary>A whitewashed house with a gabled roof, a door and a lit window. Returns its base centre.</summary>
        static Vector3 House(Transform root, Vector3 at, float w, float h, Material wall, Material roofMat, Material door, Material glow)
        {
            var hs = new GameObject("House").transform;
            hs.SetParent(root, false); hs.position = at; hs.rotation = Quaternion.Euler(0f, 180f, 0f);   // facing the sea... from the beach
            float d = w * 0.8f;
            Part(hs, PrimitiveType.Cube, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wall, Vector3.zero);
            float rl = d * 0.62f;
            Part(hs, PrimitiveType.Cube, new Vector3(0f, h + rl * 0.32f, d * 0.24f), new Vector3(w + 0.6f, 0.2f, rl), roofMat, new Vector3(35f, 0f, 0f));
            Part(hs, PrimitiveType.Cube, new Vector3(0f, h + rl * 0.32f, -d * 0.24f), new Vector3(w + 0.6f, 0.2f, rl), roofMat, new Vector3(-35f, 0f, 0f));
            Part(hs, PrimitiveType.Cube, new Vector3(-w * 0.2f, 1f, d * 0.5f + 0.02f), new Vector3(1.1f, 2f, 0.1f), door, Vector3.zero);
            Part(hs, PrimitiveType.Cube, new Vector3(w * 0.22f, h * 0.6f, d * 0.5f + 0.02f), new Vector3(1f, 0.9f, 0.08f), glow, Vector3.zero);
            Lamp(hs, at + new Vector3(0f, h * 0.6f, -d * 0.5f - 1.2f), 1.6f, 8f);
            return at;
        }

        static void Lamp(Transform parent, Vector3 at, float intensity, float range)
        {
            var lg = new GameObject("Lamp"); lg.transform.SetParent(parent, false); lg.transform.position = at;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.4f); l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }
    }
}
