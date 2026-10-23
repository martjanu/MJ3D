using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The survivor at the starboard rail with his rod, all day and all night: his line goes down into the fog to a
    /// float on the water, and now and then he flicks it out again. Talking turns him round; then he goes back to it.
    /// </summary>
    public class BuddyFisher : MonoBehaviour
    {
        NpcBrain npc;
        Vector3 spot, outboard;
        bool fishing;
        float nextCast;
        Transform bobber;
        LineRenderer line;
        CharacterAnimator anim;

        void Awake()
        {
            npc = GetComponent<NpcBrain>();
            anim = GetComponent<CharacterAnimator>();
        }

        public void Fishing(Vector3 at, Vector3 seaward)
        {
            spot = at; outboard = seaward; outboard.y = 0f; outboard.Normalize();
            fishing = true;
            HeldGear.Dress(gameObject, Coast.SaltStash.RodId, "");
            if (bobber == null)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(b.GetComponent<Collider>());
                b.name = "Float";
                b.transform.localScale = Vector3.one * 0.16f;
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.85f, 0.2f, 0.15f) };
                b.GetComponent<Renderer>().sharedMaterial = m;
                bobber = b.transform;
                bobber.SetParent(transform.parent, true);
                var lg = new GameObject("Line"); lg.transform.SetParent(transform, false);
                line = lg.AddComponent<LineRenderer>();
                line.positionCount = 2; line.widthMultiplier = 0.012f; line.useWorldSpace = true;
                line.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.8f, 0.8f, 0.75f) };
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            nextCast = Time.time + Random.Range(2f, 5f);
        }

        /// <summary>Collapsed (or dead) at the rail: on his back on the deck, no rod in the water.</summary>
        public bool Lying
        {
            get => lying;
            set
            {
                if (lying == value) return;
                lying = value;
                var vis = Visual();
                if (vis != null)
                {
                    vis.localRotation = value ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
                    vis.localPosition = value ? new Vector3(0f, 0.22f, 0f) : Vector3.zero;
                }
                if (bobber != null) bobber.gameObject.SetActive(!value);
                if (line != null) line.enabled = !value;
            }
        }
        bool lying;

        Transform Visual()
        {
            var a = GetComponentInChildren<Animator>(true);
            if (a == null) return null;
            var t = a.transform;
            while (t.parent != null && t.parent != transform) t = t.parent;
            return t;
        }

        bool away;

        /// <summary>Off to the roaster with a few fish: walk over, cook (a couple of goes at the lid), walk back, fish again.</summary>
        public System.Collections.IEnumerator CookTrip(Vector3 roaster)
        {
            if (away || lying || npc == null || npc.Agent == null || !npc.Agent.isOnNavMesh) yield break;
            away = true;
            if (bobber != null) bobber.gameObject.SetActive(false);
            if (line != null) line.enabled = false;
            var a = npc.Agent;
            a.isStopped = false; a.SetDestination(roaster);
            float t = 0f;
            while (t < 20f && (a.pathPending || a.remainingDistance > 1.4f)) { if (npc.Talking) a.isStopped = true; else a.isStopped = false; t += Time.deltaTime; yield return null; }
            a.ResetPath();
            Vector3 face = roaster - transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            if (anim == null) anim = GetComponent<CharacterAnimator>();
            for (int i = 0; i < 3; i++) { if (anim != null) anim.Interact(); yield return new WaitForSeconds(1.6f); }
            a.SetDestination(spot);
            t = 0f;
            while (t < 20f && (a.pathPending || a.remainingDistance > 0.6f)) { t += Time.deltaTime; yield return null; }
            a.ResetPath();
            away = false;
            Fishing(spot, outboard);
        }

        void Update()
        {
            if (!fishing || npc == null || lying || away) return;
            bool talking = npc.Talking;
            if (!talking)
            {
                if (outboard.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(outboard), Time.deltaTime * 3f);
                if (Time.time >= nextCast)
                {
                    nextCast = Time.time + Random.Range(8f, 15f);
                    if (anim == null) anim = GetComponent<CharacterAnimator>();
                    if (anim != null) anim.Interact();
                }
            }
            if (bobber != null)
            {
                Vector3 b = spot + outboard * 6.5f; b.y = Coast.SaltreachMap.SeaLevel + 0.05f + Mathf.Sin(Time.time * 1.7f) * 0.05f;
                bobber.position = b;
                bobber.gameObject.SetActive(!talking);
                if (line != null)
                {
                    line.enabled = !talking;
                    line.SetPosition(0, transform.position + Vector3.up * 1.5f + transform.forward * 1.4f);
                    line.SetPosition(1, b);
                }
            }
        }

        void OnDisable() { if (bobber != null) bobber.gameObject.SetActive(false); }
        void OnDestroy() { if (bobber != null) Destroy(bobber.gameObject); }
    }
}
