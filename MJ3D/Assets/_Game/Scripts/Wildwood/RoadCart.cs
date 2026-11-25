using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A cart on the great road (design: "carts and merchants: whoever sees the hero shouts for the guard; hide in a cart:
    /// climb into the back and ride a stretch unseen"):
    /// <list type="bullet">
    /// <item>It drives the road's points to the end, waits, and comes back (hooves and wheels heard).</item>
    /// <item>Its carter watches the road ahead (a cone, like a hunter's eyes; he needs a moment to be sure): spotting the
    /// hero he shouts, the stars jump and the hunters near come.</item>
    /// <item>Right-click it from behind, unseen: the hero climbs under the canvas and rides hidden (no trail, no
    /// stars rising) until the cart stops at the end of the road, where he slips off the back.</item>
    /// </list>
    /// </summary>
    public class RoadCart : MonoBehaviour, IInteractable
    {
        /// <summary>The road, in world space (the builder sets it).</summary>
        public Vector3[] path;
        public float speed = 2.6f, waitAtEnds = 10f;
        /// <summary>Where along the path it starts (0..1) and which way.</summary>
        public float startAt;
        public bool startBackwards;

        public static RoadCart Riding { get; private set; }
        /// <summary>A cart's hooves and wheels are heard from this near (m), louder the nearer.</summary>
        public const float HeardWithin = 30f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Riding = null;

        int leg; float along; bool back; float waitUntil, aware, shoutCooldown, nextSound;
        Renderer[] heroRenderers;

        public float InteractRange => 3.2f;
        public Vector3 InteractPoint => transform.position - transform.forward * 1.8f;
        public bool CanInteract => Riding == null;

        void Start()
        {
            if (path == null || path.Length < 2) { enabled = false; return; }
            back = startBackwards;
            // start part way along
            float total = 0f; for (int i = 0; i + 1 < path.Length; i++) total += Vector3.Distance(path[i], path[i + 1]);
            float want = total * Mathf.Clamp01(startAt);
            for (leg = 0; leg + 1 < path.Length; leg++)
            {
                float l = Vector3.Distance(path[leg], path[leg + 1]);
                if (want <= l) { along = want; break; }
                want -= l;
            }
            if (leg >= path.Length - 1) { leg = path.Length - 2; along = 0f; }
            Place();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Time.time >= waitUntil) Drive(dt);
            if (Riding == this) KeepHeroAboard(); else Watch(dt);
            if (Time.time >= nextSound && Time.time >= waitUntil)
            {
                nextSound = Time.time + 0.55f;
                // heard only as it goes by (the user, 2026-11-10: hooves and a creak came from nowhere all over the region)
                var listener = Hero.Current;
                float near = listener != null ? 1f - Mathf.Clamp01(Vector3.Distance(listener.transform.position, transform.position) / HeardWithin) : 0f;
                if (near > 0.01f)
                {
                    Audio.AudioDirector.Play(Audio.SfxKind.StepDirt, 0.35f * near, 0.7f, transform.position);   // hooves on the road
                    if (Random.value < 0.25f) Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.25f * near, 0.9f, transform.position);   // the wheels
                }
            }
        }

        void Drive(float dt)
        {
            int a = back ? leg + 1 : leg, b = back ? leg : leg + 1;
            float l = Vector3.Distance(path[leg], path[leg + 1]);
            along += speed * dt;
            if (along >= l)
            {
                along -= l;
                if (!back) leg++; else leg--;
                if (leg < 0 || leg >= path.Length - 1)
                {
                    // the end of the road: wait, turn round (a rider gets off here)
                    back = !back; leg = Mathf.Clamp(leg, 0, path.Length - 2); along = 0f;
                    waitUntil = Time.time + waitAtEnds;
                    if (Riding == this) GetOff();
                }
            }
            Place();
        }

        void Place()
        {
            Vector3 a = back ? path[leg + 1] : path[leg], b = back ? path[leg] : path[leg + 1];
            float l = Mathf.Max(0.01f, Vector3.Distance(a, b));
            Vector3 p = Vector3.Lerp(a, b, Mathf.Clamp01(along / l));
            transform.position = p;
            Vector3 d = b - a; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.15f);
        }

        // ------------------------------------------------------------------ the carter's eyes

        void Watch(float dt)
        {
            var hero = Hero.Current; var wm = WildwoodManager.Current;
            if (hero == null || !hero.IsAlive || wm == null || Riding != null) return;
            if (shoutCooldown > 0f) { shoutCooldown -= dt; return; }
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            var light = hero.GetComponent<HeroLight>();
            float range = Stealth.SightRange(14f, hour, wm.Rain, wm.ActiveRegion != null && wm.ActiveRegion.fog, light != null && light.LitRange > 0.1f, true);
            Vector3 eye = transform.position + Vector3.up * 2.2f, hp = hero.transform.position;
            float dist = Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(hp.x, 0f, hp.z));
            bool sees = !(WildTasks.DisguisedNow && !hero.IsRunning && !WildTasks.SeenThrough(dist, HunterSenses.StarsNow))   // a warden on the road: nothing to shout about
                        && Stealth.InCone(eye, transform.forward, hp, range) && !Stealth.HiddenByCover(WildwoodCover.HeroHidden, dist)
                        && CombatQuery.HasLineOfSight(eye, hp + Vector3.up * 1.2f, Layers.WallMask);
            aware = sees ? aware + Stealth.AwarenessRate(dist, range, hero.IsRunning) * dt : Mathf.Max(0f, aware - Stealth.Forget * dt);
            if (aware < 1f) return;
            aware = 0f; shoutCooldown = 25f;
            UIMessageEvent.Show(HeroPronouns.Fill("Carter: “That's {him} — the {man} on the posters! Wardens! WARDENS!”"), new Color(1f, 0.7f, 0.5f));
            wm.ReportSeen(true);
            HunterSenses.AlertAround(transform.position, 35f, hp);
        }

        // ------------------------------------------------------------------ riding hidden

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive || Riding != null) return;
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) { UIMessageEvent.Warn("Not with them watching you!"); return; }
            if (aware > 0.3f) { UIMessageEvent.Warn("The carter's looking your way."); return; }
            Vector3 toHero = hero.transform.position - transform.position; toHero.y = 0f;
            if (Vector3.Dot(toHero.normalized, transform.forward) > 0.2f) { UIMessageEvent.Show("Not from the front — he'd see you. Come at it from behind.", new Color(0.85f, 0.85f, 0.8f)); return; }
            Riding = this;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            if (hero.Movement.Agent != null) hero.Movement.Agent.enabled = false;
            heroRenderers = hero.GetComponentsInChildren<Renderer>();
            foreach (var r in heroRenderers) if (r != null) r.enabled = false;
            UIMessageEvent.Show("You haul yourself over the tailboard and in under the canvas, between the sacks. Nobody looks round.", new Color(0.8f, 0.85f, 0.95f));
        }

        void KeepHeroAboard()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) { Riding = null; return; }
            hero.transform.position = transform.position - transform.forward * 1.2f + Vector3.up * 0.8f;
            var wm = WildwoodManager.Current;
            if (wm != null) { wm.InCover = true; wm.Trail.Break(); }   // under the canvas: hidden, no scent on the road
        }

        void GetOff()
        {
            var hero = Hero.Current;
            Riding = null;
            if (hero == null) return;
            Vector3 off = transform.position - transform.forward * 2.6f + transform.right * 1.2f;
            if (UnityEngine.AI.NavMesh.SamplePosition(off, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) off = hit.position;
            hero.transform.position = off;
            if (hero.Movement.Agent != null) { hero.Movement.Agent.enabled = true; hero.Movement.Warp(off); }
            if (heroRenderers != null) foreach (var r in heroRenderers) if (r != null) r.enabled = true;
            hero.Movement.AcceptInput = true;
            UIMessageEvent.Show("The cart stops. You slip off the back while the carter sees to the horse.", new Color(0.8f, 0.85f, 0.95f));
        }

        void OnDestroy() { if (Riding == this) GetOff(); }
    }
}
