using System.Collections;
using Ashvale.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X: crossing the canopy's NavMesh links by the link's name. "Jump" is a leap across a gap between
    /// branches (an arc, a landing on the bark; it can't miss); "Ladder" is a climb hand over hand, straight up or
    /// down; "Zip" a ride down a zip line (one way); "Lift" the rope lift's basket. Added at runtime to the hero and to whatever climbs the branches (the apes, the boars), so a click on a
    /// branch across a gap sends the hero over it by himself. Chapter V's roof chase keeps its own crossing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class LinkJumper : MonoBehaviour
    {
        NavMeshAgent agent;
        bool crossing;

        /// <summary>On the hero: true while he is in the air or on a ladder (the camera and the spars can ask).</summary>
        public bool Crossing => crossing;

        public static LinkJumper Ensure(GameObject who)
        {
            if (who == null || !who.TryGetComponent(out NavMeshAgent _)) return null;
            return who.TryGetComponent(out LinkJumper j) ? j : who.AddComponent<LinkJumper>();
        }

        void Awake() => agent = GetComponent<NavMeshAgent>();
        void OnEnable() { if (agent != null) agent.autoTraverseOffMeshLink = false; }

        void OnDisable()
        {
            if (agent != null) agent.autoTraverseOffMeshLink = true;
            crossing = false;
        }

        void Update()
        {
            if (crossing || agent == null || !agent.enabled || !agent.isOnNavMesh || !agent.isOnOffMeshLink) return;
            StartCoroutine(Cross());
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static IEnumerator Segment(Transform t, Vector3 from, Vector3 to, float speed, bool rungs)
        {
            float len = Vector3.Distance(from, to), went = 0f, nextRung = 0f;
            while (went < len)
            {
                went = Mathf.Min(len, went + speed * Time.deltaTime);
                t.position = Vector3.Lerp(from, to, len > 0f ? went / len : 1f);
                if (rungs && went >= nextRung) { nextRung += 0.45f; AudioDirector.Play(SfxKind.StepWood, 0.35f, Random.Range(1.05f, 1.2f), t.position); }
                yield return null;
            }
        }

        IEnumerator Cross()
        {
            crossing = true;
            var data = agent.currentOffMeshLinkData;
            var owner = data.owner as Component;
            string kind = owner != null ? owner.name : "Jump";
            var t = transform;
            Vector3 s = t.position, e = data.endPos + Vector3.up * agent.baseOffset;
            Vector3 dir = Flat(e - s);
            if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
            if (kind == "Zip")
            {
                // a zip line, one way: hands on the handle, a fast hissing ride down the rope (a little sag in the middle)
                AudioDirector.Play(SfxKind.ChainRattle, 0.7f, 1.3f, s);
                float len = Vector3.Distance(s, e), went = 0f, speed = 4f, nextHiss = 0f;
                while (went < len)
                {
                    speed = Mathf.Min(14f, speed + 9f * Time.deltaTime);
                    went = Mathf.Min(len, went + speed * Time.deltaTime);
                    float k = went / len;
                    t.position = Vector3.Lerp(s, e, k) + Vector3.down * (len * 0.04f * 4f * k * (1f - k));
                    if (went >= nextHiss) { nextHiss += 8f; AudioDirector.Play(SfxKind.Creak, 0.35f, 1.5f, t.position); }
                    yield return null;
                }
                AudioDirector.Play(SfxKind.Thud, 0.5f, 1.1f, e);
                AudioDirector.Play(SfxKind.StepWood, 0.7f, 0.9f, e);
            }
            else             if (kind == "Lift")
            {
                // the rope lift: into the basket, a long creaking ride down (or up), out onto the boards
                AudioDirector.Play(SfxKind.ChainRattle, 0.6f, 0.8f, s);
                Vector3 from = s, to = new Vector3(s.x, e.y, s.z);
                float ride = Mathf.Abs(e.y - s.y), went = 0f, nextCreak = 0f;
                while (went < ride)
                {
                    went = Mathf.Min(ride, went + 6f * Time.deltaTime);
                    t.position = Vector3.Lerp(from, to, ride > 0f ? went / ride : 1f);
                    if (went >= nextCreak) { nextCreak += 6f; AudioDirector.Play(SfxKind.Creak, 0.45f, Random.Range(0.85f, 1.05f), t.position); }
                    yield return null;
                }
                yield return Segment(t, to, e, 2.5f, false);
                AudioDirector.Play(SfxKind.Thud, 0.35f, 1.1f, e);
            }
            else             if (kind == "Ladder")
            {
                // straight up and then a step onto the deck; or a step off and then straight down. A rung's creak as he goes
                bool up = e.y > s.y;
                Vector3 corner = up ? new Vector3(s.x, e.y, s.z) : new Vector3(e.x, s.y, e.z);
                yield return Segment(t, s, corner, up ? 2.2f : 3f, up);
                yield return Segment(t, corner, e, up ? 3f : 2.6f, !up);
            }
            else
            {
                // a leap: up off the branch, across the gap, down onto the next one
                float dist = Flat(e - s).magnitude, dur = 0.42f + dist * 0.06f, apex = Mathf.Max(s.y, e.y) + 0.8f + dist * 0.06f;
                AudioDirector.Play(SfxKind.Swing, 0.45f, 0.8f, s);
                for (float u = 0f; u < dur; u += Time.deltaTime)
                {
                    float k = u / dur;
                    Vector3 p = Vector3.Lerp(s, e, k);
                    float baseY = Mathf.Lerp(s.y, e.y, k);
                    p.y = baseY + (apex - baseY) * 4f * k * (1f - k);
                    t.position = p;
                    yield return null;
                }
                AudioDirector.Play(SfxKind.Thud, 0.4f, 1.25f, e);        // boots on the bark
                AudioDirector.Play(SfxKind.StepWood, 0.6f, 0.9f, e);
            }
            t.position = e;
            if (agent != null && agent.enabled && agent.isOnOffMeshLink) agent.CompleteOffMeshLink();
            crossing = false;
        }
    }
}
