using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>
    /// Dresses the galleon's dead (Chapter IV) on top of the shared character visuals: a tricorn and a cutlass for
    /// the Bone Corsair, a tricorn and a long flintlock for the Bone Musketeer, weed hanging off the Drowned
    /// Deckhand and the Bosun, a chain over the Bosun's shoulder, a captain's hat on the Captain's Shade.
    /// Primitives only (no assets), parented to the head / arm bones so they move with the animation.
    /// </summary>
    public static class SeaDress
    {
        static readonly Color Felt = new Color(0.08f, 0.07f, 0.07f), Braid = new Color(0.62f, 0.5f, 0.24f), Weed = new Color(0.16f, 0.26f, 0.14f),
            Iron = new Color(0.22f, 0.21f, 0.2f), Stock = new Color(0.28f, 0.17f, 0.09f), Bandana = new Color(0.42f, 0.08f, 0.07f),
            BoneWhite = new Color(0.82f, 0.8f, 0.72f), DrownedSkin = new Color(0.42f, 0.5f, 0.48f), BosunSkin = new Color(0.36f, 0.43f, 0.47f);

        static readonly System.Collections.Generic.Dictionary<Color, Material> flats = new System.Collections.Generic.Dictionary<Color, Material>();

        /// <summary>One flat colour over the whole body (bone, or drowned grey): the villager's painted face and clothes go.</summary>
        static void Flat(Transform vis, Color c)
        {
            if (!flats.TryGetValue(c, out var m) || m == null)
            {
                m = new Material(Core.ShaderLibrary.Lit);
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.12f);
                flats[c] = m;
            }
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Sword" || r.transform.parent != null && r.transform.parent.name.StartsWith("Grip")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
            }
        }

        /// <summary>A skull's dark eye sockets and a grin line on the head bone.</summary>
        static void Sockets(Transform vis)
        {
            var head = Bone(vis, "head");
            if (head == null) return;
            var at = Mount(head, "Skull Face", new Vector3(0f, 0.2f, 0.25f));
            P(PrimitiveType.Cube, "Socket L", at, new Vector3(-0.1f, 0.03f, 0f), new Vector3(0.11f, 0.12f, 0.04f), new Color(0.04f, 0.03f, 0.03f));
            P(PrimitiveType.Cube, "Socket R", at, new Vector3(0.1f, 0.03f, 0f), new Vector3(0.11f, 0.12f, 0.04f), new Color(0.04f, 0.03f, 0.03f));
            P(PrimitiveType.Cube, "Teeth", at, new Vector3(0f, -0.13f, 0f), new Vector3(0.22f, 0.03f, 0.04f), new Color(0.06f, 0.05f, 0.04f));
        }

        public static void Apply(EnemyAI e)
        {
            var d = e != null ? e.Definition : null;
            if (d == null) return;
            var vis = e.transform.Find("Visual");
            if (vis == null) return;
            // the Chapter IV Blender models come dressed already (hat, musket, weed baked into the model)
            if (d.visualPrefab != null && d.visualPrefab.name.StartsWith("C4_")) return;
            switch (d.id)
            {
                case "enemy_bone_corsair":
                    Flat(vis, BoneWhite); Sockets(vis);
                    Tricorn(vis, 1f, false);
                    HeldGear.Dress(vis.gameObject, "item_sailors_cutlass", "");
                    break;
                case "enemy_bone_musketeer":
                    Flat(vis, BoneWhite); Sockets(vis);
                    Headscarf(vis);
                    Musket(vis);
                    break;
                case "enemy_drowned_deckhand":
                    Flat(vis, DrownedSkin);
                    Weedy(vis, 5);
                    break;
                case "enemy_drowned_bosun":
                    Flat(vis, BosunSkin);
                    Weedy(vis, 8);
                    Chain(vis);
                    break;
                case "enemy_captains_shade":
                    Tricorn(vis, 1.5f, true);
                    break;
            }
        }

        static Transform Bone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>A world-metre child of a bone (cancels the bone's scale).</summary>
        static Transform Mount(Transform bone, string name, Vector3 local)
        {
            var g = new GameObject(name).transform;
            g.SetParent(bone, false);
            g.localPosition = local;
            float s = bone.lossyScale.x > 0.0001f ? 1f / bone.lossyScale.x : 1f;
            g.localScale = Vector3.one * s;
            return g;
        }

        static GameObject P(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 s, Color c, Vector3 euler = default)
        {
            var g = PropFactory.Primitive(t, n, p, pos, s, c);
            g.transform.localRotation = Quaternion.Euler(euler);
            var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            return g;
        }

        static void Tricorn(Transform vis, float size, bool ghost)
        {
            var head = Bone(vis, "head");
            Transform at = head != null ? Mount(head, "Tricorn", new Vector3(0f, 0.38f, 0f)) : MountFree(vis, "Tricorn", new Vector3(0f, ghost ? 2.2f : 2.25f, 0f));
            at.localScale *= size;
            P(PrimitiveType.Cylinder, "Crown", at, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.1f, 0.36f), Felt);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                P(PrimitiveType.Cube, "Brim", at, dir * 0.16f + Vector3.up * 0.07f, new Vector3(0.36f, 0.12f, 0.05f), Felt, new Vector3(-18f, a, 0f));
                P(PrimitiveType.Cube, "Braid", at, dir * 0.185f + Vector3.up * 0.13f, new Vector3(0.36f, 0.02f, 0.02f), Braid, new Vector3(-18f, a, 0f));
            }
            if (ghost) foreach (var r in at.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Transform MountFree(Transform vis, string name, Vector3 local)
        {
            var g = new GameObject(name).transform;
            g.SetParent(vis, false);
            g.localPosition = local;
            return g;
        }

        static void Headscarf(Transform vis)
        {
            var head = Bone(vis, "head");
            if (head == null) return;
            var at = Mount(head, "Headscarf", new Vector3(0f, 0.3f, 0f));
            P(PrimitiveType.Sphere, "Scarf", at, Vector3.zero, new Vector3(0.48f, 0.22f, 0.48f), Bandana);
            P(PrimitiveType.Cube, "Knot", at, new Vector3(0f, -0.04f, -0.26f), new Vector3(0.06f, 0.2f, 0.08f), Bandana, new Vector3(20f, 0f, 0f));
        }

        static void Musket(Transform vis)
        {
            var arm = Bone(vis, "arm-right");
            if (arm == null) return;
            foreach (Transform c in arm) if (c.name == "Sword") c.gameObject.SetActive(false);
            var g = Mount(arm, "Musket", new Vector3(0f, -0.35f, 0.05f));
            g.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Cube, "Stock", g, new Vector3(0f, -0.15f, 0f), new Vector3(0.08f, 0.45f, 0.12f), Stock);
            P(PrimitiveType.Cylinder, "Barrel", g, new Vector3(0f, 0.45f, 0.02f), new Vector3(0.05f, 0.5f, 0.05f), Iron);
            P(PrimitiveType.Cube, "Lock", g, new Vector3(0.05f, 0.05f, 0.02f), new Vector3(0.05f, 0.08f, 0.06f), Iron);
        }

        static void Weedy(Transform vis, int strands)
        {
            var body = Bone(vis, "torso") ?? Bone(vis, "chest") ?? Bone(vis, "body") ?? vis;
            var rng = new System.Random(vis.GetInstanceID());
            for (int i = 0; i < strands; i++)
            {
                float a = (float)rng.NextDouble() * 360f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var at = body == vis ? MountFree(vis, "Weed", dir * 0.32f + Vector3.up * (1.1f + (float)rng.NextDouble() * 0.5f)) : Mount(body, "Weed", dir * 0.3f + Vector3.up * (0.1f + (float)rng.NextDouble() * 0.4f));
                P(PrimitiveType.Cube, "Strand", at, Vector3.down * 0.2f, new Vector3(0.05f, 0.45f + (float)rng.NextDouble() * 0.3f, 0.02f), Weed, new Vector3((float)rng.NextDouble() * 20f - 10f, a, 0f));
            }
        }

        static void Chain(Transform vis)
        {
            var body = Bone(vis, "torso") ?? Bone(vis, "chest") ?? Bone(vis, "body");
            var at = body != null ? Mount(body, "Chain", new Vector3(0f, 0.25f, 0f)) : MountFree(vis, "Chain", new Vector3(0f, 1.4f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                var p = new Vector3(Mathf.Lerp(-0.32f, 0.32f, t), Mathf.Lerp(0.35f, -0.35f, t), 0.3f);
                P(PrimitiveType.Cylinder, "Link", at, p, new Vector3(0.09f, 0.03f, 0.09f), Iron, new Vector3(90f, 0f, i % 2 == 0 ? 45f : -45f));
            }
        }
    }
}
