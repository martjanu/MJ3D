using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The Keep's War floor as a cutscene set (`Maps/Keep/view_2_war.png`): a long stone hall, two rows of columns, red
    /// banners on the side walls, the campaign map on the far wall, a round table with stools and one ring lamp hanging
    /// over it. Uses the Blender pieces in Resources/Keep (KW_*) when they exist; plain shapes until then.
    /// </summary>
    public static class KeepWarSet
    {
        static Material Mat(Color c, float glow = 0f) => Core.RuntimeMaterials.SharedLit(c, 0.2f, 0f, glow);

        /// <summary>A piece of the hall: the Blender model standing at <paramref name="kitAt"/> (its foot; the shape's
        /// centre if not given), or a plain shape of <paramref name="size"/> centred on <paramref name="pos"/>.</summary>
        static GameObject Piece(string model, PrimitiveType fallback, Transform parent, Vector3 pos, Vector3 size, Color c, float yaw = 0f, Vector3? kitAt = null)
        {
            var src = Resources.Load<GameObject>("Keep/" + model);
            GameObject g;
            if (src != null) { g = Object.Instantiate(src, parent, false); g.transform.localScale = Vector3.one; if (kitAt.HasValue) pos = kitAt.Value; }
            else
            {
                g = GameObject.CreatePrimitive(fallback);
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = Mat(c);
            }
            g.name = model;
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return g;
        }

        /// <summary>The hall around <paramref name="c"/> (the table's foot), the far wall toward +Z.</summary>
        public static Transform Build(Transform parent, Vector3 c)
        {
            var root = new GameObject("Keep War Floor").transform;
            root.SetParent(parent, false);
            root.position = c;
            Color stone = new Color(0.55f, 0.5f, 0.44f), dark = new Color(0.32f, 0.29f, 0.26f), wood = new Color(0.36f, 0.24f, 0.15f), red = new Color(0.55f, 0.1f, 0.08f);
            if (Resources.Load<GameObject>("Keep/KW_Floor") != null)
            {
                for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 6; z++) Piece("KW_Floor", PrimitiveType.Cube, root, c + new Vector3(-6f + x * 4f, 0f, -10f + 2f + z * 4f), Vector3.one, dark);
            }
            else Piece("KW_Floor", PrimitiveType.Cube, root, c + new Vector3(0f, -0.1f, 1f), new Vector3(16f, 0.2f, 22f), dark);
            Piece("KW_Ceiling", PrimitiveType.Cube, root, c + new Vector3(0f, 8.1f, 1f), new Vector3(16f, 0.2f, 22f), dark);
            Piece("KW_WallFront", PrimitiveType.Cube, root, c + new Vector3(0f, 4f, -10f), new Vector3(16f, 8f, 0.4f), stone);
            Piece("KW_WallBack", PrimitiveType.Cube, root, c + new Vector3(0f, 4f, 9f), new Vector3(16f, 8f, 0.4f), stone);
            Piece("KW_WallSide", PrimitiveType.Cube, root, c + new Vector3(-7.8f, 4f, 1f), new Vector3(0.4f, 8f, 22f), stone);
            Piece("KW_WallSide", PrimitiveType.Cube, root, c + new Vector3(7.8f, 4f, 1f), new Vector3(0.4f, 8f, 22f), stone, 180f);
            for (int i = 0; i < 2; i++)
                for (int s = -1; s <= 1; s += 2)
                    Piece("KW_Column", PrimitiveType.Cylinder, root, c + new Vector3(s * 4.6f, 3.5f, -2.5f + i * 7f), new Vector3(0.9f, 3.5f, 0.9f), stone, 0f, c + new Vector3(s * 4.6f, 0f, -2.5f + i * 7f));
            for (int i = 0; i < 3; i++)
                for (int s = -1; s <= 1; s += 2)
                    Piece("KW_Banner", PrimitiveType.Cube, root, c + new Vector3(s * 7.5f, 4.6f, -5f + i * 5.5f), new Vector3(0.08f, 2.6f, 1.1f), red, s < 0 ? 90f : -90f, c + new Vector3(s * 7.5f, 3.2f, -5f + i * 5.5f));
            Piece("KW_WallMap", PrimitiveType.Cube, root, c + new Vector3(0f, 3.6f, 8.75f), new Vector3(5f, 2.6f, 0.06f), new Color(0.82f, 0.74f, 0.58f), 180f, c + new Vector3(0f, 2.3f, 8.7f));
            Piece("KW_Table", PrimitiveType.Cylinder, root, c + new Vector3(0f, 0.42f, 0f), new Vector3(4.6f, 0.42f, 4.6f), wood, 0f, c);
            if (Resources.Load<GameObject>("Keep/KW_Table") == null)
                Piece("KW_TableMap", PrimitiveType.Cylinder, root, c + new Vector3(0f, 0.86f, 0f), new Vector3(3.6f, 0.01f, 3.6f), new Color(0.85f, 0.77f, 0.6f));
            for (int i = 0; i < 9; i++)
            {
                float a = (i / 9f) * Mathf.PI * 2f + 0.35f;
                Vector3 p = c + new Vector3(Mathf.Sin(a) * 3.1f, 0.25f, Mathf.Cos(a) * 3.1f);
                Piece("KW_Stool", PrimitiveType.Cube, root, p, new Vector3(0.5f, 0.5f, 0.5f), wood, a * Mathf.Rad2Deg, new Vector3(p.x, c.y, p.z));
            }
            for (int s = -1; s <= 1; s += 2)
                Piece("KW_WeaponRack", PrimitiveType.Cube, root, c + new Vector3(s * 7.3f, 1f, 6.5f), new Vector3(0.4f, 2f, 2.2f), wood, s < 0 ? 90f : -90f, c + new Vector3(s * 7.3f, 0f, 6.5f));
            // the ring lamp: a warm pool on the table, the rest of the hall falling off into the dark
            var ring = Piece("KW_RingLamp", PrimitiveType.Cylinder, root, c + new Vector3(0f, 4.2f, 0f), new Vector3(3.2f, 0.04f, 3.2f), new Color(0.3f, 0.22f, 0.1f));
            if (ring.TryGetComponent(out Renderer rr) && Resources.Load<GameObject>("Keep/KW_RingLamp") == null) rr.sharedMaterial = Mat(new Color(1f, 0.7f, 0.35f), 1.2f);
            var lamp = new GameObject("Ring Lamp Light").AddComponent<Light>();
            lamp.transform.SetParent(root, false); lamp.transform.position = c + new Vector3(0f, 3.8f, 0f);
            lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 4.5f; lamp.color = new Color(1f, 0.72f, 0.42f); lamp.shadows = LightShadows.Soft;
            var fill = new GameObject("Wall Fill").AddComponent<Light>();
            fill.transform.SetParent(root, false); fill.transform.position = c + new Vector3(0f, 3f, -6f);
            fill.type = LightType.Point; fill.range = 18f; fill.intensity = 1.4f; fill.color = new Color(0.7f, 0.68f, 0.78f); fill.shadows = LightShadows.None;
            // torches in sconces on the columns: the hall readable round the table, the far corners still in shadow
            for (int i = 0; i < 2; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var t = new GameObject("Sconce").AddComponent<Light>();
                    t.transform.SetParent(root, false); t.transform.position = c + new Vector3(s * 4.1f, 2.6f, -2.5f + i * 7f);
                    t.type = LightType.Point; t.range = 7f; t.intensity = 1.8f; t.color = new Color(1f, 0.62f, 0.32f); t.shadows = LightShadows.None;
                    Canopy.CanopyFire.Add(t.transform, t.transform.position, 0.05f, 0.25f, false, false);
                }
            return root;
        }
    }
}
