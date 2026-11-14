using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// A beast standing in a scene is alive (the user, 2026-11-12: "in the scene where the hunter is shown his dog is
    /// like a statue"). <see cref="AI.CreatureVisual"/> only moves a creature that walks or fights; this adds what a
    /// standing animal does: it breathes, its tail wags in bursts, its head drops to sniff and comes up to look about,
    /// it shifts its weight, an ear-flick of a shiver now and then. Added at run time to a scene's animal actor
    /// (never saved in a scene); it works on the model's own parts by name (Body, Tail).
    /// </summary>
    public class BeastIdle : MonoBehaviour
    {
        /// <summary>How lively (1 = a dog at heel; less for something heavy and slow).</summary>
        public float lively = 1f;

        Transform body, tail;
        Quaternion bodyRot, tailRot;
        Vector3 bodyScale;
        float seed, wagUntil, nextWag, sniff, sniffTarget, nextSniff, look, lookTarget, nextLook;
        bool found;

        void Find()
        {
            found = true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (body == null && AI.CreatureVisual.IsPart(t.name, "Body")) body = t;
                else if (tail == null && AI.CreatureVisual.IsPart(t.name, "Tail")) tail = t;
            }
            if (body != null) { bodyRot = body.localRotation; bodyScale = body.localScale; }
            if (tail != null) tailRot = tail.localRotation;
            seed = Random.value * 20f;
            nextWag = Time.time + Random.Range(0.4f, 1.6f);
            nextSniff = Time.time + Random.Range(1.5f, 3f);
            nextLook = Time.time + Random.Range(0.8f, 2.2f);
        }

        /// <summary>Its head sideways (degrees) and down (0..1) at a moment, from its targets (plain rule, for the tests):
        /// eased, never snapping.</summary>
        public static float Ease(float now, float target, float perSecond, float dt) => Mathf.MoveTowards(now, target, perSecond * dt);

        void LateUpdate()   // (after the creature's own Update has placed its body)
        {
            if (!found) Find();
            float t = Time.time + seed, dt = Time.deltaTime;
            // the tail: wags in bursts, hangs between them
            if (Time.time >= nextWag) { wagUntil = Time.time + Random.Range(0.8f, 2.2f); nextWag = wagUntil + Random.Range(1.2f, 3.5f); }
            float wag = Time.time < wagUntil ? Mathf.Sin(t * 13f) * 20f * lively : Mathf.Sin(t * 1.3f) * 3f;
            if (tail != null) tail.localRotation = tailRot * Quaternion.Euler(0f, wag, 0f);
            // the head (the body's front): down to the ground to sniff, up again; a look to one side and the other
            if (Time.time >= nextSniff) { sniffTarget = sniffTarget > 0.5f ? 0f : 1f; nextSniff = Time.time + (sniffTarget > 0.5f ? Random.Range(1.2f, 2.4f) : Random.Range(2.5f, 5f)); }
            if (Time.time >= nextLook) { lookTarget = Random.Range(-9f, 9f) * lively; nextLook = Time.time + Random.Range(1.4f, 3.2f); }
            sniff = Ease(sniff, sniffTarget, 1.4f, dt);
            look = Ease(look, lookTarget, 14f, dt);
            if (body != null)
            {
                float breath = Mathf.Sin(t * 2.4f);                      // a dog's quick breathing
                float nose = Mathf.SmoothStep(0f, 1f, sniff) * 9f * lively + Mathf.Sin(t * 9f) * sniff * 1.2f;   // nose down, and the little jerks of sniffing
                body.localRotation = bodyRot * Quaternion.Euler(nose, look, Mathf.Sin(t * 0.7f) * 1.5f);
                body.localScale = new Vector3(bodyScale.x * (1f + breath * 0.012f), bodyScale.y * (1f + breath * 0.018f), bodyScale.z);
            }
        }
    }
}
