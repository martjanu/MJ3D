using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// What the hero looks like to the silent ghosts this frame: 0 = can't be seen at all (in a locker), up to 1 =
    /// a lit figure moving about. Darkness hides you a little, standing still in the dark hides you more, and the
    /// bigger your light the further off you can be noticed.
    /// </summary>
    public static class Stealth
    {
        /// <summary>Set by a <see cref="HidingSpot"/> while the hero is inside it.</summary>
        public static HidingSpot Hidden { get; set; }
        /// <summary>The ghost that's most aware of you, 0..1 (for the eye on the HUD).</summary>
        public static float Awareness { get; set; }
        public static int Chasers { get; set; }
        public static bool Active => DungeonManager.Current != null && DungeonManager.Current.IsHold && (DungeonManager.Current.HoldKind == HoldFloors.Kind.Silent || DungeonManager.Current.HoldKind == HoldFloors.Kind.GreatGhost);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Hidden = null; Awareness = 0f; Chasers = 0; }

        public static float LitRange(Hero hero)
        {
            var hl = hero != null ? hero.GetComponent<HeroLight>() : null;
            return hl != null ? hl.LitRange / HeroLight.HoldRange : 0f;   // judged as on deck: the hold's longer reach doesn't give you away sooner
        }

        public static float Visibility(Hero hero)
        {
            if (hero == null || !hero.IsAlive || Hidden != null) return 0f;
            float lit = LitRange(hero);
            bool moving = hero.Movement != null && hero.Movement.Agent != null && hero.Movement.Agent.enabled && hero.Movement.Agent.velocity.sqrMagnitude > 0.2f;
            var mind = hero.GetComponent<HeroSanity>();
            bool anyLight = lit > 0.01f || (mind != null && mind.InLight);
            if (!anyLight) return moving ? 0.5f : 0.22f;
            return Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(lit / 10f)) * (moving ? 1f : 0.8f);
        }

        /// <summary>How far a ghost can notice a hero: a few metres in the dark, much more when he carries a lamp.</summary>
        public static float SightRange(Hero hero) => 4.5f + LitRange(hero) * 1.5f;
    }

    /// <summary>
    /// A ghost of the Silent Decks (Chapter IV): a drowned crewman's spirit on its endless rounds. Nothing can hurt it
    /// but a holy bomb. It has a cone of sight: see it see you and the eye on the HUD fills; filled, it comes after
    /// you — slow, but it doesn't stop, and while it has you in sight your sanity runs out (more of them, faster).
    /// Break its line of sight for a while and it drifts back to its rounds. It is drawn to light: a lamp burning
    /// near its path pulls it over to look. Its cold touch costs sanity and shoves you off.
    /// </summary>
    public class SilentGhost : MonoBehaviour
    {
        public static readonly List<SilentGhost> All = new List<SilentGhost>();
        enum State { Patrol, Curious, Chase, Return, Linger }

        public float sightDeg = 80f, patrolSpeed = 1.6f, chaseSpeed = 2.7f, drainPerSecond = 1.1f;
        /// <summary>A touch: this much sanity, and this share of the hero's max health.</summary>
        public const float TouchSanity = 8f, TouchDamage = 0.12f;
        public bool Gone { get; private set; }
        public bool Chasing => state == State.Chase;
        public float Awareness { get; private set; }

        WallWalker agent;
        State state;
        Vector3[] route;
        int leg;
        float wait, lastSeen = -99f, nextTouch, curiousUntil, bob, lingerUntil, lingerAngle;
        Vector3 lingerAt;
        Vector3 curiousAt;
        Transform visual, ring;
        Light lamp;

        /// <summary>The ghost glows: every part of it lit from inside in its own pale colour (it shows in the pitch dark).</summary>
        static void Glow(GameObject vis, Color tint)
        {
            foreach (var r in vis.GetComponentsInChildren<Renderer>())
                foreach (var m in r.materials)
                {
                    if (m == null || !m.HasProperty("_EmissionColor")) continue;
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", tint * 1.4f);
                }
        }

        static Sprite ringSprite;
        static Transform MakeRing(Transform parent, Color tint)
        {
            if (ringSprite == null)
            {
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = r > 1f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) / 0.2f) * 0.85f + Mathf.Clamp01(1f - r) * 0.3f;
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                    }
                tex.SetPixels32(px); tex.Apply(false);
                ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            }
            var go = new GameObject("Spirit Ring");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            sr.color = new Color(tint.r, tint.g, tint.b, 0.6f);
            return go.transform;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static SilentGhost Spawn(Transform parent, Vector3[] route, Color tint)
        {
            var go = new GameObject("Silent Ghost");
            go.transform.SetParent(parent, false);
            go.transform.position = route[0];
            var g = go.AddComponent<SilentGhost>();
            g.route = route;
            // they drift straight through bulkheads and walls: no paths, just the shortest way to where they're going
            g.agent = go.AddComponent<WallWalker>();
            g.agent.speed = g.patrolSpeed;
            var vis = CreatureVisual.Build(CreatureKind.Ghost, go.transform, tint, 1.05f);
            g.visual = vis.transform;
            foreach (var r in vis.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Glow(vis.gameObject, tint);
            g.lamp = new GameObject("Spirit Light").AddComponent<Light>();
            g.lamp.transform.SetParent(go.transform, false); g.lamp.transform.localPosition = Vector3.up * 1.3f;
            g.lamp.type = LightType.Point; g.lamp.color = new Color(0.6f, 0.8f, 1f); g.lamp.intensity = 1.6f; g.lamp.range = 6f; g.lamp.shadows = LightShadows.None;
            // a pale ring under it on the planks: you can see where it is, and which way it's drifting, even in the dark
            g.ring = MakeRing(go.transform, tint);
            All.Add(g);
            return g;
        }

        void OnDestroy() { All.Remove(this); if (state == State.Chase) Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1); }

        void Update()
        {
            if (Gone) return;
            var hero = Hero.Current;
            bob += Time.deltaTime;
            if (visual != null) visual.localPosition = Vector3.up * (0.2f + Mathf.Sin(bob * 1.6f) * 0.12f);
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) { Patrol(); return; }
            Vector3 to = hero.transform.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool sees = Sees(hero, to, dist);
            // the eye: what it makes of you
            float vis = Stealth.Visibility(hero);
            if (sees) { Awareness = Mathf.Min(1f, Awareness + Time.deltaTime * (0.55f + 0.9f * vis) * (state == State.Chase ? 3f : 1f)); lastSeen = Time.time; }
            else Awareness = Mathf.Max(0f, Awareness - Time.deltaTime * (state == State.Chase ? 0.12f : 0.35f));

            switch (state)
            {
                case State.Patrol:
                case State.Return:
                    if (Awareness >= 1f) BeginChase(hero);
                    else if (Lured(hero, dist)) { state = State.Curious; curiousAt = hero.transform.position; curiousUntil = Time.time + 6f; agent.speed = patrolSpeed * 1.4f; agent.SetDestination(curiousAt); }
                    else Patrol();
                    break;
                case State.Curious:
                    if (Stealth.Hidden != null) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); break; }
                    if (Awareness >= 1f) { BeginChase(hero); break; }
                    if (Lured(hero, dist) && (hero.transform.position - curiousAt).sqrMagnitude > 4f) { curiousAt = hero.transform.position; agent.SetDestination(curiousAt); curiousUntil = Time.time + 6f; }
                    if (Time.time >= curiousUntil || (!agent.pathPending && agent.remainingDistance < 1f && Time.time >= curiousUntil - 3f)) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); }
                    break;
                case State.Linger:
                    // hovering about the hiding place, looking; come out too soon and it has you again
                    if (Stealth.Hidden == null && Awareness >= 1f) { BeginChase(hero); break; }
                    if (Time.time >= lingerUntil) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); break; }
                    if (!agent.pathPending && agent.remainingDistance < 0.6f)
                    {
                        lingerAngle += Random.Range(70f, 140f);
                        agent.SetDestination(lingerAt + Quaternion.Euler(0f, lingerAngle, 0f) * Vector3.forward * Random.Range(1.6f, 2.8f));
                    }
                    break;
                case State.Chase:
                    // you've hidden: it loses you at once and drifts back to its rounds
                    // you've hidden: it stops hunting at once, but drifts round where it lost you for a while before it gives up
                    if (Stealth.Hidden != null)
                    {
                        Awareness = Mathf.Min(Awareness, 0.5f); state = State.Linger; agent.speed = patrolSpeed;
                        lingerAt = Stealth.Hidden.transform.position; lingerUntil = Time.time + Random.Range(5f, 8f); lingerAngle = Random.value * 360f;
                        agent.SetDestination(lingerAt + Quaternion.Euler(0f, lingerAngle, 0f) * Vector3.forward * 2.2f);
                        Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1);
                        break;
                    }
                    if (Time.time - lastSeen > 6f && Awareness <= 0.01f) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1); break; }
                    if (Time.time - lastSeen < 1.5f) agent.SetDestination(hero.transform.position);
                    if (sees)
                    {
                        var mind = hero.GetComponent<HeroSanity>();
                        if (mind != null) mind.Drain(drainPerSecond);
                    }
                    if (dist < 1.3f && Time.time >= nextTouch)
                    {
                        nextTouch = Time.time + 2.2f;
                        var mind = hero.GetComponent<HeroSanity>();
                        if (mind != null) mind.Fright(TouchSanity, "Its hand goes through your chest, and the cold of it stops your heart for a beat.", false);
                        // the cold of it hurts as well: a share of your health, so it bites at any level
                        var hd = hero.Damageable;
                        if (hd != null && hd.Health != null && !hd.Invulnerable)
                            hd.ApplyDamage(Combat.DamageInfo.Simple(Mathf.Max(8f, hd.Health.Max * TouchDamage), Combat.DamageType.Spirit, gameObject));
                        AudioDirector.Play(SfxKind.Wail, 0.6f, 1.3f, transform.position);
                        if (hero.Movement != null && hero.Movement.Agent != null && hero.Movement.Agent.enabled) hero.Movement.Agent.velocity = to.normalized * 6f;
                    }
                    break;
            }
            if (lamp != null) lamp.intensity = state == State.Chase ? 2.4f + 0.5f * Mathf.Sin(Time.time * 9f) : 1.6f;
            if (ring != null) ring.localScale = Vector3.one * (state == State.Chase ? 1.5f + 0.15f * Mathf.Sin(Time.time * 9f) : 1.25f + 0.08f * Mathf.Sin(bob * 2f));
            if (Awareness > Stealth.Awareness) Stealth.Awareness = Awareness;
        }

        void BeginChase(Hero hero)
        {
            if (state != State.Chase) { Stealth.Chasers++; AudioDirector.Play(SfxKind.Wail, 0.9f, 0.8f, transform.position); UIMessageEvent.Warn("It has seen you."); }
            state = State.Chase;
            agent.speed = chaseSpeed;
            agent.SetDestination(hero.transform.position);
        }

        bool Sees(Hero hero, Vector3 to, float dist)
        {
            if (Stealth.Hidden != null) return false;
            float range = Stealth.SightRange(hero) * (state == State.Chase ? 1.4f : 1f);
            if (dist > range) return false;
            float half = state == State.Chase ? 110f : sightDeg * 0.5f;
            if (dist > 1.6f && Vector3.Angle(transform.forward, to) > half) return false;
            return CombatQuery.HasLineOfSight(transform.position + Vector3.up * 1.2f, hero.transform.position + Vector3.up * 1f, Layers.WallMask);
        }

        /// <summary>A light burning near its rounds draws it over to look — the bigger the light, the further off.</summary>
        bool Lured(Hero hero, float dist)
        {
            float lit = Stealth.LitRange(hero);
            if (lit <= 0.01f || Stealth.Hidden != null) return false;
            return dist < 3f + lit * 2.2f;
        }

        void Patrol()
        {
            if (route == null || route.Length == 0 || !agent.enabled || !agent.isOnNavMesh) return;
            if (state == State.Return && !agent.pathPending && agent.remainingDistance < 1f) state = State.Patrol;
            if (state != State.Patrol) return;
            if (!agent.hasPath || (!agent.pathPending && agent.remainingDistance < 0.8f))
            {
                if (wait > 0f) { wait -= Time.deltaTime; return; }
                leg = (leg + 1) % route.Length;
                agent.speed = patrolSpeed;
                agent.SetDestination(route[leg]);
                wait = Random.Range(1f, 3f);
            }
        }

        /// <summary>A holy bomb: torn apart.</summary>
        /// <summary>Which of its deck's ghosts this is (remembered when banished, so it stays gone for the trip).</summary>
        public int id = -1, floor;
        public const int KillIdBase = 5000;

        public void Banish()
        {
            if (Gone) return;
            Gone = true;
            var dm = Dungeon.DungeonManager.Current;
            if (id >= 0 && dm != null && dm.State != null) { var fd = dm.State.Floor(floor); if (!fd.killed.Contains(KillIdBase + id)) fd.killed.Add(KillIdBase + id); }
            if (state == State.Chase) Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1);
            AudioDirector.Play(SfxKind.Wail, 1f, 1.6f, transform.position);
            if (agent != null) agent.enabled = false;
            StartCoroutine(Fade());
        }

        System.Collections.IEnumerator Fade()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = Vector3.one * (1.05f + t * 1.5f) * (1f - t / 0.8f);
                transform.position += Vector3.up * Time.deltaTime * 1.5f;
                if (lamp != null) lamp.intensity = 3f * (1f - t / 0.8f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// A locker, a sea-chest or a hanging cabinet you can shut yourself into: inside it the ghosts can't see you at all
    /// (unless one watched you climb in). Click it again — or move — to come out. Being shut in the dark costs a
    /// little sanity.
    /// </summary>
    public class HidingSpot : MonoBehaviour, Interaction.IInteractable
    {
        public Vector3 front;
        Hero inside;
        Vector3 wasAt;
        float since;
        readonly List<Renderer> hid = new List<Renderer>();

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.TransformPoint(front);
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (hero == null) return;
            if (inside == hero) { Out(); return; }
            if (Stealth.Hidden != null) return;
            inside = hero;
            wasAt = hero.transform.position;
            hero.Movement.Stop();
            hero.Movement.Agent.enabled = false;
            hero.transform.position = transform.position;
            foreach (var r in hero.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hid.Add(r); }
            hero.Damageable.Invulnerable = true;
            Stealth.Hidden = this;
            since = Time.time;
            AudioDirector.Play(SfxKind.DoorOpen, 0.5f, 1.4f, transform.position);
            UIMessageEvent.Show("You squeeze in and pull the door to. Dark, and the smell of old rope. (Click it again, or move, to come out.)", new Color(0.75f, 0.78f, 0.85f));
        }

        void Update()
        {
            if (inside == null) return;
            if (GameInput.MovePressed && Time.time - since > 0.4f) { Out(); return; }
            var mind = inside.GetComponent<HeroSanity>();
            if (mind != null) mind.Drain(0.25f);
        }

        void Out()
        {
            var hero = inside; inside = null;
            if (hero == null) return;
            foreach (var r in hid) if (r != null) r.enabled = true;
            hid.Clear();
            hero.transform.position = wasAt;
            hero.Movement.Agent.enabled = true;
            hero.Movement.Warp(wasAt);
            hero.Damageable.Invulnerable = false;
            if (Stealth.Hidden == this) Stealth.Hidden = null;
            AudioDirector.Play(SfxKind.DoorOpen, 0.5f, 1.2f, transform.position);
        }

        void OnDestroy() { if (inside != null) Out(); }

        static Sprite hideIcon;
        /// <summary>A hiding place you can see in the dark: a small closed-eye sign floating over it and a cool glow at its foot.</summary>
        public static void Mark(Transform spot, Vector3 local)
        {
            if (hideIcon == null) hideIcon = Resources.Load<Sprite>("Icons/map_hide");
            if (hideIcon == null) return;
            var mk = new GameObject("Hide Mark").transform; mk.SetParent(spot, false); mk.localPosition = local; mk.localScale = Vector3.one * 0.8f;
            mk.gameObject.AddComponent<ChartFindMarker>().Show(hideIcon, new Color(0.65f, 0.9f, 1f, 0.85f), new Color(0.45f, 0.75f, 1f, 0.35f));
        }
    }
}

namespace Ashvale.Ghost
{
    /// <summary>
    /// How a spirit of the Silent Decks moves: straight to where it's going, through bulkheads and walls, at its own
    /// height above the planks. Shaped like the bits of a NavMeshAgent the ghost uses, so its brain reads the same.
    /// </summary>
    public class WallWalker : MonoBehaviour
    {
        public float speed = 1.6f;
        Vector3 dest;
        bool has;
        public bool pathPending => false;
        public bool hasPath => has;
        public bool isOnNavMesh => true;
        public float remainingDistance { get { Vector3 d = dest - transform.position; d.y = 0f; return has ? d.magnitude : 0f; } }

        public void SetDestination(Vector3 to) { dest = to; has = true; }
        public void ResetPath() => has = false;

        void Update()
        {
            if (!has) return;
            Vector3 p = transform.position;
            Vector3 d = dest - p; d.y = 0f;
            float dist = d.magnitude;
            if (dist < 0.05f) { has = false; return; }
            Vector3 step = d / dist * Mathf.Min(dist, speed * Time.deltaTime);
            p += step;
            p.y = Mathf.MoveTowards(p.y, dest.y, Time.deltaTime * 2f);
            transform.position = p;
            var face = Quaternion.LookRotation(d);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, face, 240f * Time.deltaTime);
        }
    }
}
