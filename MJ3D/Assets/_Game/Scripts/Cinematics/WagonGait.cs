using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The covered wagon's horse walks and its wheels turn while the wagon moves (the model is one rigid piece: the legs,
    /// hooves, hubs, spokes and tyres are separate meshes). On start each leg gets a pivot at its top with its hoof under
    /// it, each wheel a pivot at its hub; then the legs swing in a walk — the diagonal pairs together — and the wheels
    /// roll, both as fast as the wagon is really going (it is moved by a cutscene, in unscaled time). Still when parked.
    /// </summary>
    public class WagonGait : MonoBehaviour
    {
        class Leg { public Transform pivot; public float offset; }
        class Wheel { public Transform pivot; public float radius; }

        readonly List<Leg> legs = new List<Leg>();
        readonly List<Wheel> wheels = new List<Wheel>();
        Vector3 last;
        float phase, speed, creak = 2f;
        const float Stride = 1.5f, Swing = 26f;

        public static WagonGait On(GameObject wagon)
        {
            var g = wagon.GetComponent<WagonGait>();
            return g != null ? g : wagon.AddComponent<WagonGait>();
        }

        void Start()
        {
            last = transform.position;
            var parts = new Dictionary<string, List<Renderer>>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                string key = r.name.Split('.')[0];
                if (!parts.TryGetValue(key, out var list)) parts[key] = list = new List<Renderer>();
                list.Add(r);
            }
            if (parts.TryGetValue("leg", out var legRs))
            {
                parts.TryGetValue("hoof", out var hooves);
                foreach (var leg in legRs)
                {
                    var b = LocalBounds(leg);
                    var pivot = new GameObject("Leg Pivot").transform;
                    pivot.SetParent(leg.transform.parent, false);
                    pivot.position = transform.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z));
                    pivot.rotation = transform.rotation;
                    leg.transform.SetParent(pivot, true);
                    var hoof = Nearest(hooves, b.center);
                    if (hoof != null) hoof.transform.SetParent(pivot, true);
                    // a walk: the diagonal pairs move together, front left with hind right
                    bool front = b.center.z > 0f, left = b.center.x < 0f;
                    legs.Add(new Leg { pivot = pivot, offset = front == left ? 0f : Mathf.PI });
                }
            }
            if (parts.TryGetValue("hub", out var hubs))
            {
                var hubPivots = new List<Wheel>();
                foreach (var hub in hubs)
                {
                    var b = LocalBounds(hub);
                    var pivot = new GameObject("Wheel Pivot").transform;
                    pivot.SetParent(hub.transform.parent, false);
                    pivot.position = transform.TransformPoint(b.center);
                    pivot.rotation = transform.rotation;
                    hub.transform.SetParent(pivot, true);
                    hubPivots.Add(new Wheel { pivot = pivot, radius = 0.5f });
                }
                foreach (var key in new[] { "wheel", "tyre", "spoke" })
                    if (parts.TryGetValue(key, out var rs))
                        foreach (var r in rs)
                        {
                            var c = LocalBounds(r).center;
                            Wheel best = null; float bd = float.MaxValue;
                            foreach (var w in hubPivots) { float d = (transform.InverseTransformPoint(w.pivot.position) - c).sqrMagnitude; if (d < bd) { bd = d; best = w; } }
                            if (best == null) continue;
                            r.transform.SetParent(best.pivot, true);
                            if (key == "tyre") best.radius = Mathf.Max(0.1f, LocalBounds(r).extents.y);
                        }
                wheels.AddRange(hubPivots);
            }
        }

        Bounds LocalBounds(Renderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return new Bounds(transform.InverseTransformPoint(r.transform.position), Vector3.zero);
            var mb = mf.sharedMesh.bounds;
            var b = new Bounds(transform.InverseTransformPoint(r.transform.TransformPoint(mb.center)), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                b.Encapsulate(transform.InverseTransformPoint(r.transform.TransformPoint(corner)));
            }
            return b;
        }

        Renderer Nearest(List<Renderer> rs, Vector3 local)
        {
            if (rs == null) return null;
            Renderer best = null; float bd = float.MaxValue;
            foreach (var r in rs)
            {
                if (r.transform.parent != null && r.transform.parent.name == "Leg Pivot") continue;   // already on a leg
                var c = LocalBounds(r).center; c.y = local.y;
                float d = (c - local).sqrMagnitude;
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            Vector3 moved = transform.position - last; moved.y = 0f;
            last = transform.position;
            float along = Vector3.Dot(moved, transform.forward);
            speed = Mathf.Lerp(speed, along / dt, 1f - Mathf.Exp(-dt * 8f));   // smoothed: a cutscene moves it in steps
            float dist = speed * dt;
            float before = phase;
            phase += dist / Stride * Mathf.PI * 2f;
            float amount = Mathf.Clamp01(Mathf.Abs(speed) / 1.2f);           // a slow walk swings less, standing still none
            // the sound of it: a pair of hooves landing every half stride, and the wheels groaning now and then
            if (legs.Count > 0 && amount > 0.2f && Mathf.Floor(phase / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
            {
                Vector3 head = transform.position + transform.forward * 2.2f;
                Audio.AudioDirector.Play(Audio.SfxKind.StepStone, 0.45f * amount, Random.Range(0.55f, 0.65f), head);
                Audio.AudioDirector.Play(Audio.SfxKind.StepDirt, 0.4f * amount, Random.Range(0.6f, 0.7f), head);
            }
            creak -= dist;
            if (wheels.Count > 0 && creak <= 0f) { creak = Random.Range(4f, 7f); if (amount > 0.2f) Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.3f * amount, Random.Range(1.3f, 1.6f), transform.position); }
            foreach (var l in legs)
                if (l.pivot != null) l.pivot.rotation = transform.rotation * Quaternion.Euler(Mathf.Sin(phase + l.offset) * Swing * amount, 0f, 0f);
            foreach (var w in wheels)
                if (w.pivot != null) w.pivot.Rotate(Vector3.right, dist / w.radius * Mathf.Rad2Deg, Space.Self);
        }
    }
}
