using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The platform (the kit's PK_Platform and PK_Chain; plain shapes if the kit is missing): a stone slab the size of the hole on four chains that run
    /// up out of sight, its top split into 6 sectors (<see cref="PitSector"/>, 2 across × 3 along) with today's dishes
    /// laid out on them. <see cref="PitManager"/> moves it; its top is the floor level when it stops. Getting on and off
    /// is a button above the skill bar (<see cref="PitHandsHud"/>), or a right-click on the floor at a stop.
    /// </summary>
    public class PitPlatform : MonoBehaviour
    {
        public const float SizeX = PitRoom.HoleHalfX * 2f - 0.2f, SizeZ = PitRoom.HoleHalfZ * 2f - 0.2f, Thick = 0.6f;
        public const int Sectors = 6;

        public PitManager Manager { get; private set; }
        readonly PitSector[] sectors = new PitSector[Sectors];
        Transform dishes;
        /// <summary>The dishes as drawn, with what they are (Rat Sense marks them).</summary>
        public readonly List<KeyValuePair<GameObject, DishData>> Shown = new List<KeyValuePair<GameObject, DishData>>();
        Material dishMat;

        /// <summary>A sector's middle on the slab's top, in the platform's own space (2 columns along x, 3 rows along z).</summary>
        public static Vector3 SectorCenter(int i) => new Vector3((i % 2 == 0 ? -1f : 1f) * SizeX / 4f, 0f, ((i / 2) - 1) * SizeZ / 3f);

        public static PitPlatform Build(Transform parent, PitManager manager, Material stone, Material chain, Material dish, int layer)
        {
            var go = new GameObject("Platform");
            go.transform.SetParent(parent, false);
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(slab.GetComponent<Collider>());
            slab.name = "Slab"; slab.transform.SetParent(go.transform, false);
            slab.transform.localPosition = new Vector3(0f, -Thick / 2f, 0f); slab.transform.localScale = new Vector3(SizeX, Thick, SizeZ);
            slab.GetComponent<Renderer>().sharedMaterial = stone;
            bool kit = PitKit.Ready;
            if (kit) { slab.GetComponent<Renderer>().enabled = false; PitKit.Put(go.transform, "PK_Platform", Vector3.zero, 0f); }
            // the chains: from each corner up out of sight (long enough for the whole shaft above)
            const float up = 60f;
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
            {
                if (kit)
                {
                    // the kit's 6 m of chain, one length on another up the shaft
                    var at = new Vector3(c.x * (SizeX / 2f - 0.15f), 0.12f, c.y * (SizeZ / 2f - 0.15f));
                    for (float y = 0f; y < up; y += 6f) PitKit.Put(go.transform, "PK_Chain", at + Vector3.up * y, 0f);
                    continue;
                }
                var ch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ch.GetComponent<Collider>());
                ch.name = "Chain"; ch.transform.SetParent(go.transform, false);
                ch.transform.localPosition = new Vector3(c.x * (SizeX / 2f - 0.15f), up / 2f, c.y * (SizeZ / 2f - 0.15f));
                ch.transform.localScale = new Vector3(0.09f, up / 2f, 0.09f);
                ch.GetComponent<Renderer>().sharedMaterial = chain;
            }
            // its own lamp, hung from bars between the chains, so what's on it can be seen in the dark (2026-11-07, the user)
            if (kit)
            {
                var lamp = PitKit.Put(go.transform, "PK_PlatformLamp", Vector3.zero, 0f);
                if (lamp != null)
                {
                    var l = new GameObject("Platform Light").AddComponent<Light>();
                    l.transform.SetParent(lamp.transform, false); l.transform.localPosition = new Vector3(0f, 1.9f, 0f);
                    l.type = LightType.Point; l.color = new Color(1f, 0.68f, 0.38f); l.intensity = 3f; l.range = 6.5f; l.shadows = LightShadows.None;
                    lamp.AddComponent<Mountain.LampFlicker>().lamp = l;
                }
            }
            var p = go.AddComponent<PitPlatform>();
            p.Manager = manager; p.dishMat = dish;
            // the sectors: clickable patches of the top, a groove between them
            for (int i = 0; i < Sectors; i++)
            {
                var s = new GameObject("Sector " + (i + 1));
                s.layer = layer;
                s.transform.SetParent(go.transform, false);
                s.transform.localPosition = SectorCenter(i) + new Vector3(0f, 0.05f, 0f);
                var col = s.AddComponent<BoxCollider>();
                col.size = new Vector3(SizeX / 2f - 0.08f, 0.1f, SizeZ / 3f - 0.08f);
                p.sectors[i] = s.AddComponent<PitSector>();
                p.sectors[i].Init(p, i);
                var groove = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(groove.GetComponent<Collider>());
                groove.name = "Groove"; groove.transform.SetParent(s.transform, false);
                groove.transform.localPosition = new Vector3(0f, -0.045f, 0f);
                groove.transform.localScale = new Vector3(SizeX / 2f - 0.06f, 0.012f, SizeZ / 3f - 0.06f);
                groove.GetComponent<Renderer>().sharedMaterial = stone;
                if (kit) groove.GetComponent<Renderer>().enabled = false;   // the kit's slab has its six stones
            }
            p.dishes = new GameObject("Dishes").transform;
            p.dishes.SetParent(go.transform, false);
            return p;
        }

        /// <summary>The top's height (where a rider stands).</summary>
        public float Top => transform.position.y;

        /// <summary>Lay today's dishes out on their sectors (a bowl, a jug, a vial, a scroll each; stand-ins until step G).</summary>
        public void ShowDishes(List<DishData> list)
        {
            for (int i = dishes.childCount - 1; i >= 0; i--) Destroy(dishes.GetChild(i).gameObject);
            Shown.Clear();
            var perSector = new int[Sectors];
            foreach (var d in list)
            {
                if (d.portions <= 0.001f || d.sector < 0 || d.sector >= Sectors) continue;
                int k = perSector[d.sector]++;
                var c = SectorCenter(d.sector) + new Vector3(((k % 3) - 1) * 0.42f, 0f, ((k / 3) % 3 - 1) * 0.45f);
                var use = PitItems.UseOf(d.id);
                if (PitKit.Ready)
                {
                    var m = PitKit.Put(dishes, PitKit.ItemPiece(d.id), c + new Vector3(0f, 0.005f, 0f), (k * 67f) % 360f);
                    if (m != null) { m.name = d.id; Shown.Add(new KeyValuePair<GameObject, DishData>(m, d)); continue; }
                }
                var shape = use == PitUse.Read ? PrimitiveType.Cube : PrimitiveType.Cylinder;
                var g = GameObject.CreatePrimitive(shape);
                Destroy(g.GetComponent<Collider>());
                g.name = d.id; g.transform.SetParent(dishes, false);
                Vector3 size; Color col;
                switch (use)
                {
                    case PitUse.Drink: size = new Vector3(0.22f, 0.2f, 0.22f); col = new Color(0.35f, 0.42f, 0.5f); break;
                    case PitUse.Antidote: size = new Vector3(0.09f, 0.09f, 0.09f); col = new Color(0.35f, 0.7f, 0.3f); break;
                    case PitUse.Heal: size = new Vector3(0.09f, 0.09f, 0.09f); col = new Color(0.8f, 0.2f, 0.18f); break;
                    case PitUse.Read: size = new Vector3(0.25f, 0.05f, 0.08f); col = new Color(0.85f, 0.8f, 0.65f); break;
                    default: size = new Vector3(0.32f, 0.05f, 0.32f); col = new Color(0.45f, 0.36f, 0.25f); break;
                }
                g.transform.localPosition = c + new Vector3(0f, size.y + 0.01f, 0f);
                g.transform.localScale = size;
                Shown.Add(new KeyValuePair<GameObject, DishData>(g, d));
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = dishMat;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", col); r.SetPropertyBlock(mpb);
            }
        }
    }
}
