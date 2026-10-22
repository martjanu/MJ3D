using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// One arm of the kraken: a chain of tapering, wet segments with pale suckers along the inside of the curl — a
    /// tower of flesh three times the height of the mainmast's lower half, thick as a hogshead at the water. Its pose
    /// is an even curl from the water (<see cref="curl"/> radians in all, <see cref="length"/> metres) turned toward
    /// <see cref="facing"/>, and it is never still: it swings from side to side, the curl breathes in and out, and
    /// waves roll up it from the water to the tip. A strike rears back, then whips the tip down onto a point.
    /// Spells and blows hurt it (for show — it can't be killed) and make it flinch.
    /// </summary>
    public class Tentacle : MonoBehaviour
    {
        public const int Segments = 18;
        public const float Thickness = 3.1f;   // radius at the water
        public float length = 36f, curl = 0.6f, facing, sway = 1f;
        public float rise;   // 0 under the water .. 1 fully out
        readonly Transform[] joints = new Transform[Segments];
        Damageable body;
        float phase, speed;
        public bool Striking { get; set; }
        /// <summary>How much of the idle writhing still plays during a strike or a grab (0 = held to the pose).</summary>
        public float Hold { get; set; }
        public float FlinchUntil { get; private set; }

        static Material skin, sucker;

        public static Tentacle Make(Transform parent, Vector3 basePos, float yaw, float len)
        {
            if (skin == null)
            {
                skin = new Material(Shader.Find("Universal Render Pipeline/Lit")); skin.SetColor("_BaseColor", new Color(0.36f, 0.1f, 0.18f)); skin.SetFloat("_Smoothness", 0.78f);
                skin.EnableKeyword("_EMISSION"); skin.SetColor("_EmissionColor", new Color(0.16f, 0.03f, 0.08f));
                sucker = new Material(Shader.Find("Universal Render Pipeline/Lit")); sucker.SetColor("_BaseColor", new Color(0.85f, 0.6f, 0.6f)); sucker.SetFloat("_Smoothness", 0.5f);
                sucker.EnableKeyword("_EMISSION"); sucker.SetColor("_EmissionColor", new Color(0.25f, 0.14f, 0.15f));
            }
            var go = new GameObject("Tentacle");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            var t = go.AddComponent<Tentacle>();
            t.length = len; t.facing = yaw; t.phase = Random.Range(0f, 20f); t.speed = Random.Range(0.8f, 1.25f);
            t.Build();
            return t;
        }

        void Build()
        {
            Transform prev = transform;
            for (int i = 0; i < Segments; i++)
            {
                var j = new GameObject("J" + i).transform;
                j.SetParent(prev, false);
                j.localPosition = i == 0 ? Vector3.zero : Vector3.up * (length / Segments);
                joints[i] = j;
                float k = i / (float)(Segments - 1);
                float r = Mathf.Lerp(Thickness, 0.3f, Mathf.Pow(k, 0.8f));
                var seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(seg.GetComponent<Collider>());
                seg.name = "Flesh";
                seg.transform.SetParent(j, false);
                float segLen = length / Segments;
                seg.transform.localPosition = Vector3.up * segLen * 0.5f;
                seg.transform.localScale = new Vector3(r * 2f, segLen * 0.75f + r, r * 2f);
                var sr = seg.GetComponent<Renderer>(); sr.sharedMaterial = skin;
                if (i > 1 && i < Segments - 1)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var su = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Destroy(su.GetComponent<Collider>());
                        su.name = "Sucker";
                        su.transform.SetParent(j, false);
                        su.transform.localPosition = new Vector3(s * r * 0.45f, segLen * 0.5f, r * 0.82f);
                        su.transform.localScale = new Vector3(r * 0.55f, r * 0.55f, r * 0.2f);
                        var r2 = su.GetComponent<Renderer>(); r2.sharedMaterial = sucker; r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                prev = j;
            }
            // something to hit: the upper half takes blows and spells
            var hitGo = new GameObject("Hitbox");
            hitGo.layer = Layers.Enemy;
            hitGo.transform.SetParent(joints[Segments / 2], false);
            var cap = hitGo.AddComponent<CapsuleCollider>(); cap.radius = Thickness * 0.6f; cap.height = length * 0.45f; cap.center = Vector3.up * length * 0.2f;
            body = hitGo.AddComponent<Damageable>();
            body.Configure(100000f, 0f, 10f, null, CreatureTag.None);
            body.HealthFloor = 99000f;
            body.Damaged += (r, i) => { FlinchUntil = Time.time + 0.5f; };
        }

        public void Retarget(float len) { length = len; for (int i = 1; i < Segments; i++) joints[i].localPosition = Vector3.up * (length / Segments); }

        public Transform Joint(int i) => joints[Mathf.Clamp(i, 0, Segments - 1)];

        void LateUpdate()
        {
            float t = (Time.time + phase) * speed;
            float flinch = Time.time < FlinchUntil ? -0.5f : 0f;
            float free = Striking ? Hold : 1f;
            // the whole arm swings round its base and the curl breathes in and out
            float swing = free * sway * (Mathf.Sin(t * 0.45f) * 22f + Mathf.Sin(t * 1.1f + 1.3f) * 9f);
            float breathe = free * sway * (Mathf.Sin(t * 0.6f + 0.7f) * 0.55f + Mathf.Sin(t * 1.7f) * 0.12f);
            transform.rotation = Quaternion.Euler(0f, facing + swing, 0f);
            float per = (curl + breathe + flinch) / Segments;
            for (int i = 0; i < Segments; i++)
            {
                float k = i / (float)Segments;
                // waves running up the arm, both ways round, bigger toward the tip
                float wob = free * sway * (Mathf.Sin(t * 2.1f - k * 7f) * 7f + Mathf.Sin(t * 3.3f - k * 11f) * 2.5f) * (0.25f + k);
                float side = free * sway * (Mathf.Sin(t * 1.6f - k * 5.5f + 2f) * 9f) * (0.2f + k);
                joints[i].localRotation = Quaternion.Euler(per * Mathf.Rad2Deg + wob, 0f, side);
            }
            // rising out of the water: the whole arm slides up from below the surface
            var p = transform.position;
            float baseY = VoyageMap.SeaLevel - 1.2f - (1f - rise) * (length + 4f);
            transform.position = new Vector3(p.x, baseY, p.z);
        }

        /// <summary>The tip's world position.</summary>
        public Vector3 Tip => joints[Segments - 1].TransformPoint(Vector3.up * (length / Segments));
    }

    /// <summary>
    /// The kraken: eight huge arms come up out of the sea all round the Kittiwake (two in the black water between her
    /// and the galleon, one rearing up beyond the galleon) and take her apart for a minute: they never stop writhing,
    /// and every second or so one of them rears and smashes down onto someone on deck, onto the deck itself or onto her
    /// rail (a ring warns where) — holes stove in, barrels and crates smashed, and half way through the mainmast comes
    /// down. Now and then one snatches a sailor off the deck and drags him under (never the last one standing, never
    /// you). After that it goes on (more slowly) while you get off her.
    /// </summary>
    public class Kraken : MonoBehaviour
    {
        readonly List<Tentacle> arms = new List<Tentacle>();
        VoyageManager v;
        ShipWreckage wreck;
        float started, nextStrike, nextGrab, nextSeize;
        bool seizing;
        bool mastFell;
        int grabbed;
        public const float StrikeDamage = 46f;
        const int MaxGrabs = 3;

        /// <summary>Where the arms come up (ship-local, Unity: +x is her starboard side, toward the galleon).</summary>
        static readonly Vector3[] Bases =
        {
            new Vector3(11.2f, 0f, -24f), new Vector3(11.2f, 0f, 27f), new Vector3(38f, 0f, -6f), new Vector3(0f, 0f, 64f),
            new Vector3(-21f, 0f, 30f), new Vector3(-23f, 0f, 2f), new Vector3(-21f, 0f, -28f), new Vector3(0f, 0f, -62f),
        };

        bool risen;
        public void Rise(VoyageManager vm, ShipWreckage w)
        {
            v = vm; wreck = w;
            if (risen) return;
            risen = true;
            if (arms.Count == 0)
                foreach (var b in Bases)
                {
                    Vector3 p = vm.Ship.transform.TransformPoint(b); p.y = VoyageMap.SeaLevel;
                    Vector3 toShip = vm.Ship.transform.position - p; toShip.y = 0f;
                    var a = Tentacle.Make(transform, p, Quaternion.LookRotation(toShip).eulerAngles.y, Random.Range(33f, 42f));
                    a.curl = Random.Range(0.4f, 1.0f);
                    arms.Add(a);
                }
            foreach (var a in arms) StartCoroutine(Emerge(a, Random.Range(0f, 1.6f)));
            BeginAssault();
        }

        /// <summary>From now: strikes (the minute of "hold on" starts).</summary>
        public void BeginAssault()
        {
            started = Time.time;
            nextStrike = Time.time + 2.0f;
            nextGrab = Time.time + Random.Range(9f, 13f);
            nextSeize = Time.time + Random.Range(12f, 18f);
            seizing = false;
            mastFell = false;
            grabbed = 0;
            Calm(false);
        }

        public IReadOnlyList<Tentacle> Arms => arms;

        IEnumerator Emerge(Tentacle a, float delay)
        {
            yield return new WaitForSeconds(delay);
            VFX.SpellVfx.Burst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 5f, new Color(0.75f, 0.85f, 0.9f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.4f) { a.rise = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            a.rise = 1f;
        }

        void Update()
        {
            if (v == null || arms.Count == 0) return;
            var phase = VoyageAttack.State;
            if (phase != VoyageAttack.Phase.Hold && phase != VoyageAttack.Phase.Escape) return;
            float t = Time.time - started;
            if (!mastFell && t > 26f) { mastFell = true; wreck.FallMast(); }
            var hero = Hero.Current;
            if (!seizing && phase == VoyageAttack.Phase.Hold && hero != null && hero.IsAlive && Time.time >= nextSeize)
            {
                nextSeize = Time.time + Random.Range(16f, 24f);
                var arm = PickArm(hero.transform.position);
                if (arm != null) { StartCoroutine(Seize(arm, hero)); return; }
            }
            if (phase == VoyageAttack.Phase.Hold && Time.time >= nextGrab && grabbed < MaxGrabs)
            {
                nextGrab = Time.time + Random.Range(12f, 17f);
                var victim = PickVictim();
                var arm = victim != null ? PickArm(victim.transform.position) : null;
                if (arm != null) { grabbed++; StartCoroutine(Grab(arm, victim)); return; }
            }
            if (Time.time < nextStrike) return;
            float gap = phase == VoyageAttack.Phase.Hold ? Mathf.Lerp(2.0f, 0.9f, Mathf.Clamp01(t / VoyageAttack.HoldSeconds)) : 2.6f;
            nextStrike = Time.time + gap * Random.Range(0.8f, 1.2f);
            Vector3 target = PickTarget();
            var a = PickArm(target);
            if (a != null) StartCoroutine(Strike(a, target));
        }

        Vector3 PickTarget()
        {
            var hero = Hero.Current;
            float r = Random.value;
            if (hero != null && hero.IsAlive && r < 0.35f) return hero.transform.position;
            if (r < 0.6f)
            {
                var crew = new List<CrewMember>();
                foreach (var n in v.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.Alive && cm.Fighting) crew.Add(cm); }
                if (crew.Count > 0) return crew[Random.Range(0, crew.Count)].transform.position;
            }
            if (r < 0.8f)   // her rail and bulwarks: smashing the ship itself
                return v.OnDeck(new Vector3((Random.value < 0.5f ? -1f : 1f) * Random.Range(5.5f, 6.8f), Random.Range(-30f, 30f), 0f));
            return v.OnDeck(new Vector3(Random.Range(-6f, 6f), Random.Range(-28f, 28f), 0f));
        }

        /// <summary>A sailor still fighting who can be taken: not the one who is to live through this.</summary>
        CrewMember PickVictim()
        {
            var crew = new List<CrewMember>();
            int alive = 0;
            foreach (var n in v.Crew)
            {
                var cm = n != null ? n.GetComponent<CrewMember>() : null;
                if (cm == null || !cm.Alive) continue;
                alive++;
                if (cm.Fighting && !cm.Spared && cm.Body != null) crew.Add(cm);
            }
            if (alive < 3 || crew.Count == 0) return null;
            return crew[Random.Range(0, crew.Count)];
        }

        Tentacle PickArm(Vector3 target)
        {
            Tentacle best = null; float bd = float.MaxValue;
            foreach (var a in arms)
            {
                if (a.Striking || a.rise < 0.95f) continue;
                Vector3 d = target - a.transform.position; d.y = 0f;
                float score = Mathf.Abs(d.magnitude - 22f) + Random.Range(0f, 8f);
                if (score < bd) { bd = score; best = a; }
            }
            return best;
        }

        /// <summary>The single even curl (from the arm's base) that brings its tip down onto <paramref name="target"/>.</summary>
        static void Aim(Tentacle a, Vector3 target, out float face, out float theta, out float len)
        {
            Vector3 b = a.transform.position;
            Vector3 flat = target - b; flat.y = 0f;
            float h = Mathf.Max(3f, flat.magnitude), vtx = Mathf.Max(0.5f, target.y + 0.6f - (VoyageMap.SeaLevel - 1.2f));
            theta = 2f * Mathf.Atan2(h, vtx);
            len = Mathf.Clamp(h * theta / Mathf.Max(0.05f, 1f - Mathf.Cos(theta)), 14f, 70f);
            face = Quaternion.LookRotation(flat.normalized).eulerAngles.y;
        }

        IEnumerator Strike(Tentacle a, Vector3 target)
        {
            a.Striking = true; a.Hold = 0.25f;
            Aim(a, target, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            AI.BossTelegraphs.Circle(target + Vector3.up * 0.05f, 3.2f, 1.1f, new Color(0.85f, 0.3f, 0.45f));
            // rear back, high over the ship
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.0f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, -0.6f, e);
                a.Hold = Mathf.Lerp(0.25f, 0f, e);
                a.Retarget(Mathf.Lerp(fromLen, len, x));
                if (Time.time < a.FlinchUntil) { StartCoroutine(Settle(a, fromLen)); yield break; }   // a good hit puts it off
                yield return null;
            }
            // and down
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.28f) { a.curl = Mathf.Lerp(-0.6f, theta, x * x); yield return null; }
            a.curl = theta;
            Impact(target);
            yield return new WaitForSeconds(0.6f);
            // drag across the deck a little as it lifts away
            yield return Settle(a, fromLen);
        }

        IEnumerator Settle(Tentacle a, float toLen)
        {
            float c0 = a.curl, l0 = a.length, to = Random.Range(0.4f, 1.0f);
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.3f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.curl = Mathf.Lerp(c0, to, e);
                a.Hold = e;
                a.Retarget(Mathf.Lerp(l0, toLen, e));
                yield return null;
            }
            a.Striking = false; a.Hold = 0f;
        }

        /// <summary>An arm comes down beside a sailor, wraps him up and drags him over the side and under.</summary>
        IEnumerator Grab(Tentacle a, CrewMember who)
        {
            a.Striking = true; a.Hold = 0f;
            Vector3 at = who.transform.position;
            Aim(a, at, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.9f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, theta * 0.8f, e);
                a.Retarget(Mathf.Lerp(fromLen, len, e));
                if (who != null && who.Alive) at = who.transform.position;
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.25f) { a.curl = Mathf.Lerp(theta * 0.8f, theta, x); yield return null; }
            if (who == null || !who.Alive || who.Spared) { yield return Settle(a, fromLen); yield break; }
            // taken: he's gone, whatever happens now
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 0.9f, 0.5f, at);
            UIMessageEvent.Warn("The kraken snatches " + who.DisplayName + " off the deck!");
            who.Body.Kill();
            var victim = who.transform;
            var tip = a.Joint(Tentacle.Segments - 2);
            var agent = victim.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null) agent.enabled = false;
            foreach (var c in victim.GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 held = victim.position;
            // lift him high, then whip back out over the water and down
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.4f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.curl = Mathf.Lerp(theta, 0.5f, e);
                a.Retarget(Mathf.Lerp(len, fromLen, e));
                if (victim != null) victim.position = Vector3.Lerp(held, tip.position, Mathf.Min(1f, x * 3f));
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.6f)
            {
                a.rise = Mathf.Lerp(1f, 0f, x * x);
                if (victim != null) victim.position = tip.position;
                yield return null;
            }
            VFX.SpellVfx.Burst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 4f, new Color(0.75f, 0.85f, 0.9f));
            if (victim != null) victim.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.5f);
            a.Striking = false; a.Hold = 0f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 2.2f) { a.rise = Mathf.SmoothStep(0f, 1f, x); yield return null; }
            a.rise = 1f;
        }

        void Impact(Vector3 c)
        {
            Jolt(c, 1f);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.55f);
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 1f, 0.4f, c);
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, 2.4f, new Color(0.8f, 0.75f, 0.65f));
            foreach (var d in VoyageAttack.People(c, 3.4f))
            {
                var info = DamageInfo.Simple(StrikeDamage, DamageType.Physical, gameObject);
                info.knockback = 6f;
                d.ApplyDamage(info);
            }
            if (wreck != null) { wreck.BreakNear(c, 3.2f); wreck.Splinters(c + Vector3.up * 0.3f, 8); if (Random.value < 0.6f) wreck.Hole(c); }
        }

        // ---------------- the ship shudders ----------------

        float joltAt = -10f, joltAmp, joltSide, joltEnd;
        bool jolting;

        /// <summary>A blow lands on her: she shudders and rolls away from it, and settles again (a damped rock).</summary>
        public void Jolt(Vector3 at, float strength)
        {
            if (v == null || v.Ship == null) return;
            Vector3 l = v.Ship.transform.InverseTransformPoint(at);
            joltAt = Time.time; joltAmp = 1.8f * strength; joltSide = Mathf.Clamp(l.x / 6f, -1f, 1f); joltEnd = l.z > 0f ? 1f : -1f;
            jolting = true;
        }

        void LateUpdate()
        {
            if (!jolting || v == null || v.Ship == null) return;
            var phase = VoyageAttack.State;
            var ship = v.Ship.transform;
            float t = Time.time - joltAt;
            if (t > 1.6f || (phase != VoyageAttack.Phase.Hold && phase != VoyageAttack.Phase.Escape))
            {
                jolting = false;
                if (phase == VoyageAttack.Phase.Hold || phase == VoyageAttack.Phase.Escape)
                {
                    ship.rotation = Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f);
                    ship.position = new Vector3(ship.position.x, VoyageMap.ShipPos.y, ship.position.z);
                }
                return;
            }
            float k = Mathf.Exp(-t * 3.2f) * Mathf.Cos(t * 13f);
            ship.rotation = Quaternion.Euler(joltEnd * joltAmp * 0.35f * k, VoyageMap.ShipYaw, -joltSide * joltAmp * k);
            ship.position = new Vector3(ship.position.x, VoyageMap.ShipPos.y - 0.12f * joltAmp * Mathf.Exp(-t * 3.2f) * Mathf.Abs(Mathf.Sin(t * 13f)), ship.position.z);
        }

        // ---------------- the special: it takes YOU ----------------

        /// <summary>
        /// Now and then an arm singles out the hero: it rears up higher than the rest, a dark ring marks where you stand
        /// (you have a moment to get out of it), and it comes down. If it catches you it lifts you off the deck, carries you
        /// out over the side and drags you under — and you drown.
        /// </summary>
        IEnumerator Seize(Tentacle a, Hero hero)
        {
            seizing = true;
            a.Striking = true; a.Hold = 0.2f;
            Vector3 target = hero.transform.position;
            Aim(a, target, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            const float R = 3.2f;
            UIMessageEvent.Warn("A huge arm rears up over you — get out from under it!");
            AI.BossTelegraphs.Circle(target + Vector3.up * 0.05f, R, 1.9f, new Color(0.55f, 0.15f, 0.75f));
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.7f, 0.35f, target);
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.9f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, -1.1f, e);
                a.Hold = Mathf.Lerp(0.2f, 0f, e);
                a.Retarget(Mathf.Lerp(fromLen, len * 1.05f, x));
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.3f) { a.curl = Mathf.Lerp(-1.1f, theta, x * x); a.Retarget(Mathf.Lerp(len * 1.05f, len, x)); yield return null; }
            a.curl = theta;
            Vector3 d = hero.transform.position - target; float dy = Mathf.Abs(d.y); d.y = 0f;
            bool caught = hero != null && hero.IsAlive && d.magnitude <= R && dy <= 2.5f;
            if (caught) hero.Damageable.Invulnerable = true;   // (no knockback out of its grip)
            Impact(target);
            Jolt(target, 1.6f);
            if (!caught)
            {
                yield return new WaitForSeconds(0.5f);
                yield return Settle(a, fromLen);
                seizing = false;
                yield break;
            }
            // caught
            UIMessageEvent.Warn("The arm coils round you and tears you off the deck!");
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            hero.Movement.Agent.enabled = false;
            hero.Damageable.Invulnerable = true;
            var tip = a.Joint(Tentacle.Segments - 2);
            Vector3 held = hero.transform.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.5f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.curl = Mathf.Lerp(theta, 0.6f, e);
                a.Retarget(Mathf.Lerp(len, fromLen, e));
                hero.transform.position = Vector3.Lerp(held, tip.position, Mathf.Min(1f, x * 3f));
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.6f)
            {
                a.rise = Mathf.Lerp(1f, 0f, x * x);
                hero.transform.position = tip.position;
                yield return null;
            }
            VFX.SpellVfx.Burst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 4f, new Color(0.75f, 0.85f, 0.9f));
            yield return new WaitForSeconds(0.8f);
            hero.Damageable.Invulnerable = false;
            UIMessageEvent.Warn("Dragged down into the black water, you drown.");
            hero.Damageable.Kill();
            a.Striking = false; a.Hold = 0f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 2.2f) { a.rise = Mathf.SmoothStep(0f, 1f, x); yield return null; }
            a.rise = 1f;
            seizing = false;
        }

        // ---------------- the end ----------------

        /// <summary>She's going: every arm comes down across her deck at once, wraps her and pulls her under with it —
        /// each arm sinks exactly as far as she does, then on down until the sea closes over it.</summary>
        public void Engulf(Transform ship, float window, float sinkSeconds)
        {
            StopAllCoroutines();
            jolting = false;
            float y0 = ship.position.y;
            foreach (var a in arms)
                if (a != null && a.gameObject.activeSelf) StartCoroutine(Wrap(a, ship, y0, Random.Range(0f, window), sinkSeconds));
        }

        IEnumerator Wrap(Tentacle a, Transform ship, float y0, float delay, float sinkSeconds)
        {
            yield return new WaitForSeconds(delay);
            a.Striking = true; a.Hold = 0.1f;
            if (a.rise < 0.99f) a.rise = 1f;
            Vector3 target = ship.TransformPoint(ShipRig.B(Random.Range(-5f, 5f), Mathf.Clamp(-ship.InverseTransformPoint(a.transform.position).z, -32f, 32f) * 0.8f + Random.Range(-6f, 6f), 0f));
            Aim(a, target, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.7f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, -0.5f, e);
                a.Retarget(Mathf.Lerp(fromLen, len, x));
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.25f) { a.curl = Mathf.Lerp(-0.5f, theta * 1.04f, x * x); yield return null; }
            a.curl = theta * 1.04f;   // a little past the deck: it wraps round her
            if (wreck != null) wreck.Splinters(target + Vector3.up * 0.3f, 10);
            VFX.SpellVfx.Burst(target + Vector3.up * 0.3f, 2.4f, new Color(0.8f, 0.75f, 0.65f));
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 0.9f, 0.3f, target);
            // down with her
            float t0 = Time.time;
            while (a.rise > 0.01f)
            {
                float follow = 1f - (y0 - ship.position.y) / (a.length + 4f);
                float after = Time.time - t0 > sinkSeconds ? (Time.time - t0 - sinkSeconds) * 0.35f : 0f;
                a.rise = Mathf.Max(0f, Mathf.Min(a.rise, follow - after));
                yield return null;
            }
            a.rise = 0f;
            a.gameObject.SetActive(false);
        }

        /// <summary>The end: the arms go down with her, one after another, and the sea closes over them.</summary>
        public void Submerge(float seconds)
        {
            StopAllCoroutines();
            foreach (var a in arms) StartCoroutine(GoUnder(a, Random.Range(0f, seconds * 0.4f), seconds * 0.6f));
        }

        IEnumerator GoUnder(Tentacle a, float delay, float seconds)
        {
            yield return new WaitForSeconds(delay);
            float from = a.rise;
            for (float x = 0f; x < 1f; x += Time.deltaTime / seconds) { a.rise = Mathf.Lerp(from, 0f, x * x); yield return null; }
            a.rise = 0f;
            a.gameObject.SetActive(false);
        }

        /// <summary>Cutscenes: the arms writhe more slowly (no strikes).</summary>
        public void Calm(bool on) { foreach (var a in arms) a.sway = on ? 0.5f : 1f; }
    }
}
