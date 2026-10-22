using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// What breaks on the Kittiwake in the fight: barrels, crates and casks on deck burst into flying planks when the
    /// boss or a tentacle hits near them; tentacles punch holes in the deck; the mainmast comes down across the deck
    /// (dodge it); and as the kraken has her, the sea comes up over the deck.
    /// </summary>
    public class ShipWreckage : MonoBehaviour
    {
        class Piece { public GameObject go; public Vector3 at; public Color color; public float size; }

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<GameObject> made = new List<GameObject>();
        VoyageManager v;
        Transform deckWater;
        Material wood, dark;
        float sinkFrom = -1f, sinkSeconds;
        bool mastDown;

        static readonly (Vector3 b, int kind)[] Clutter =
        {
            (new Vector3(5.6f, -10.0f, 0f), 0), (new Vector3(5.8f, -9.0f, 0f), 0), (new Vector3(-5.6f, 6.5f, 0f), 0), (new Vector3(-5.8f, -4.2f, 0f), 1),
            (new Vector3(5.4f, 7.8f, 0f), 1), (new Vector3(-5.2f, -18.6f, 0f), 1), (new Vector3(4.2f, 16.0f, 0f), 2), (new Vector3(-4.0f, 15.6f, 0f), 2),
            (new Vector3(2.6f, -16.0f, 0f), 0), (new Vector3(-2.8f, 0.6f, 0f), 1), (new Vector3(6.0f, 1.6f, 0f), 2), (new Vector3(-6.0f, 11.8f, 0f), 0),
        };

        public void Build(VoyageManager vm)
        {
            v = vm;
            Clear();
            wood = Lit(new Color(0.45f, 0.32f, 0.2f)); dark = Lit(new Color(0.03f, 0.03f, 0.035f));
            var hoops = Lit(new Color(0.15f, 0.14f, 0.13f));
            foreach (var (b, kind) in Clutter)
            {
                Vector3 p = v.OnDeck(b);
                var go = new GameObject(kind == 1 ? "Crate" : kind == 2 ? "Water Cask" : "Barrel");
                go.transform.SetParent(transform, false);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float size;
                if (kind == 1)
                {
                    size = Random.Range(0.8f, 1.1f);
                    Part(go.transform, PrimitiveType.Cube, new Vector3(0f, size * 0.5f, 0f), Vector3.one * size, wood);
                    Part(go.transform, PrimitiveType.Cube, new Vector3(0f, size * 0.5f, 0f), new Vector3(size * 1.02f, size * 0.12f, size * 1.02f), hoops);
                }
                else
                {
                    size = kind == 2 ? 0.75f : 0.6f;
                    Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, size * 0.9f, 0f), new Vector3(size, size * 0.9f, size), wood);
                    Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, size * 0.45f, 0f), new Vector3(size * 1.04f, 0.05f, size * 1.04f), hoops);
                    Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, size * 1.35f, 0f), new Vector3(size * 1.04f, 0.05f, size * 1.04f), hoops);
                }
                pieces.Add(new Piece { go = go, at = p, color = new Color(0.45f, 0.32f, 0.2f), size = size });
                made.Add(go);
            }
        }

        void Clear()
        {
            foreach (var g in made) if (g != null) Destroy(g);
            made.Clear(); pieces.Clear();
            mastDown = false; sinkFrom = -1f;
            if (v != null && v.Ship != null)
            {
                var m = v.Ship.Mast("Main");
                if (m != null) m.localRotation = Quaternion.identity;
            }
        }

        static Material Lit(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.15f);
            return m;
        }

        static GameObject Part(Transform parent, PrimitiveType t, Vector3 local, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>Smash whatever stands within <paramref name="r"/> of a point.</summary>
        public void BreakNear(Vector3 c, float r)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var p = pieces[i];
                Vector3 d = p.at - c; d.y = 0f;
                if (d.sqrMagnitude > r * r) continue;
                Splinters(p.at + Vector3.up * p.size * 0.5f, 7, p.size);
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.7f, 0.6f, p.at);
                Destroy(p.go);
                pieces.RemoveAt(i);
            }
        }

        /// <summary>Planks flying, tumbling and fading.</summary>
        public void Splinters(Vector3 at, int n, float size = 0.8f)
        {
            for (int k = 0; k < n; k++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(s.GetComponent<Collider>());
                s.name = "Splinter";
                s.transform.position = at + Random.insideUnitSphere * 0.3f;
                s.transform.rotation = Random.rotation;
                s.transform.localScale = new Vector3(Random.Range(0.06f, 0.14f), Random.Range(0.05f, 0.1f), Random.Range(0.4f, 1.1f) * size);
                s.GetComponent<Renderer>().sharedMaterial = wood;
                StartCoroutine(Fly(s.transform, Random.insideUnitSphere * 4f + Vector3.up * Random.Range(4f, 8f)));
            }
        }

        IEnumerator Fly(Transform t, Vector3 vel)
        {
            Vector3 spin = Random.insideUnitSphere * 540f;
            float floor = t.position.y - 1.2f;
            for (float x = 0f; x < 3.5f && t != null; x += Time.deltaTime)
            {
                vel.y -= 18f * Time.deltaTime;
                Vector3 p = t.position + vel * Time.deltaTime;
                if (p.y < floor) { p.y = floor; vel *= 0.3f; vel.y = Mathf.Abs(vel.y) * 0.2f; spin *= 0.4f; }
                t.position = p;
                t.Rotate(spin * Time.deltaTime, Space.World);
                if (x > 2.6f) t.localScale *= 0.94f;
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        /// <summary>A tentacle came down here: a hole stove in the deck (dark, ragged, splinters round it).</summary>
        public void Hole(Vector3 c)
        {
            var g = new GameObject("Hole");
            g.transform.SetParent(transform, false);
            g.transform.position = c + Vector3.up * 0.03f;
            var mf = g.AddComponent<MeshFilter>();
            var mr = g.AddComponent<MeshRenderer>();
            int n = 11;
            var verts = new Vector3[n + 1]; var tris = new int[n * 3];
            verts[0] = Vector3.zero;
            float rad = Random.Range(0.9f, 1.5f);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float r = rad * Random.Range(0.55f, 1.05f);
                verts[i + 1] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                tris[i * 3] = 0; tris[i * 3 + 1] = 1 + (i + 1) % n; tris[i * 3 + 2] = 1 + i;
            }
            var mesh = new Mesh { vertices = verts, triangles = tris }; mesh.RecalculateNormals();
            mf.sharedMesh = mesh; mr.sharedMaterial = dark;
            for (int i = 0; i < 8; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var s = Part(g.transform, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * rad, 0.08f, Mathf.Sin(a) * rad), new Vector3(0.12f, 0.08f, Random.Range(0.4f, 0.9f)), wood);
                s.transform.localRotation = Quaternion.Euler(Random.Range(-35f, 10f), a * Mathf.Rad2Deg + 90f, Random.Range(-20f, 20f));
            }
            made.Add(g);
            Splinters(c + Vector3.up * 0.3f, 6);
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, 1.2f, new Color(0.7f, 0.85f, 0.9f));
        }

        /// <summary>The mainmast, snapped at the deck by a tentacle, comes down across the ship: a strip to get out of.</summary>
        public void FallMast(float warn = 1.6f)
        {
            if (mastDown || v == null || v.Ship == null) return;
            var mast = v.Ship.Mast("Main");
            if (mast == null) return;
            mastDown = true;
            StartCoroutine(Fall(mast, warn));
        }

        IEnumerator Fall(Transform mast, float warn)
        {
            // it falls toward the bow along the deck, a little to port
            Vector3 foot = mast.position;
            Vector3 dir = (Vector3.forward + Vector3.left * 0.25f).normalized;
            Vector3 axis = Vector3.Cross(Vector3.up, dir);
            float length = 30f;
            AI.BossTelegraphs.Strip(new Vector3(foot.x, v.Ship.transform.position.y + 0.05f, foot.z), dir, length, 2.4f, warn, new Color(1f, 0.55f, 0.3f));
            UIMessageEvent.Warn("The mainmast is coming down — get clear!");
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 1f, 0.4f, foot);
            // a creaking lean first, then the fall
            Quaternion start = mast.rotation;
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                float a = Mathf.Lerp(0f, 8f, t / warn) + Mathf.Sin(t * 30f) * 0.6f;
                mast.rotation = Quaternion.AngleAxis(a, axis) * start;
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                float a = Mathf.Lerp(8f, 84f, t * t);
                mast.rotation = Quaternion.AngleAxis(a, axis) * start;
                yield return null;
            }
            mast.rotation = Quaternion.AngleAxis(84f, axis) * start;
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.7f);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.8f, 0.4f, foot + dir * 12f);
            for (float d = 2f; d < length; d += 3f)
            {
                Vector3 p = foot + dir * d; p.y = v.Ship.transform.position.y;
                BreakNear(p, 2.2f);
                if (d % 9f < 3f) Splinters(p + Vector3.up * 0.4f, 4);
                foreach (var hit in VoyageAttack.People(p, 1.6f))
                {
                    var info = DamageInfo.Simple(140f, DamageType.Physical, gameObject);
                    info.knockback = 6f; info.stunSeconds = 0.8f;
                    hit.ApplyDamage(info);
                }
            }
        }

        /// <summary>She's going down: the sea comes up over the deck over the next <paramref name="seconds"/>.</summary>
        public void StartSinking(float seconds)
        {
            if (deckWater == null)
            {
                var sea = GameObject.Find("Sea");
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(g.GetComponent<Collider>());
                g.name = "Deck Awash";
                g.transform.SetParent(transform, false);
                g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                g.transform.localScale = new Vector3(15.5f, 62f, 1f);
                g.transform.position = new Vector3(v.Ship.transform.position.x, v.Ship.transform.position.y - 0.8f, v.Ship.transform.position.z - 3f);
                var r = g.GetComponent<Renderer>();
                if (sea != null) r.sharedMaterial = sea.GetComponent<Renderer>().sharedMaterial;
                deckWater = g.transform;
                made.Add(g);
            }
            sinkFrom = Time.time; sinkSeconds = seconds;
        }

        void Update()
        {
            if (deckWater == null || sinkFrom < 0f) return;
            float k = Mathf.Clamp01((Time.time - sinkFrom) / sinkSeconds);
            var p = deckWater.position;
            p.y = v.Ship.transform.position.y - 0.8f + k * 1.25f;   // from under the deck to above the ankles
            deckWater.position = p;
        }
    }
}
