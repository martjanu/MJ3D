using System.Collections;
using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// One arm of the kraken: a chain of tapering, wet segments with pale suckers along the inside of the curl. Its
    /// pose is a single even curl from the water (<see cref="curl"/> radians in all, <see cref="length"/> metres),
    /// turned toward <see cref="facing"/>; it sways when idle. A strike rears back, then whips the tip down onto a
    /// point. Spells and blows hurt it (for show — it can't be killed) and make it flinch.
    /// </summary>
    public class Tentacle : MonoBehaviour
    {
        public const int Segments = 16;
        public float length = 12f, curl = 0.6f, facing, sway = 1f;
        public float rise;   // 0 under the water .. 1 fully out
        readonly Transform[] joints = new Transform[Segments];
        Damageable body;
        float phase;
        public bool Striking { get; set; }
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
            t.length = len; t.facing = yaw; t.phase = Random.Range(0f, 10f);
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
                float r = Mathf.Lerp(1.05f, 0.12f, Mathf.Pow(k, 0.85f));
                var seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(seg.GetComponent<Collider>());
                seg.name = "Flesh";
                seg.transform.SetParent(j, false);
                float segLen = length / Segments;
                seg.transform.localPosition = Vector3.up * segLen * 0.5f;
                seg.transform.localScale = new Vector3(r * 2f, segLen * 0.75f + r, r * 2f);
                seg.GetComponent<Renderer>().sharedMaterial = skin;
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
                        su.GetComponent<Renderer>().sharedMaterial = sucker;
                    }
                }
                prev = j;
            }
            // something to hit: the upper half takes blows and spells
            var hitGo = new GameObject("Hitbox");
            hitGo.layer = Layers.Enemy;
            hitGo.transform.SetParent(joints[Segments / 2], false);
            var cap = hitGo.AddComponent<CapsuleCollider>(); cap.radius = 0.8f; cap.height = length * 0.45f; cap.center = Vector3.up * length * 0.2f;
            body = hitGo.AddComponent<Damageable>();
            body.Configure(100000f, 0f, 10f, null, CreatureTag.None);
            body.HealthFloor = 99000f;
            body.Damaged += (r, i) => { FlinchUntil = Time.time + 0.5f; };
        }

        public void Retarget(float len) { length = len; for (int i = 1; i < Segments; i++) joints[i].localPosition = Vector3.up * (length / Segments); }

        void LateUpdate()
        {
            float t = Time.time + phase;
            float flinch = Time.time < FlinchUntil ? -0.5f : 0f;
            transform.rotation = Quaternion.Euler(0f, facing, 0f);
            float per = (curl + flinch) / Segments;
            for (int i = 0; i < Segments; i++)
            {
                float k = i / (float)Segments;
                float wob = Striking ? 0f : sway * (Mathf.Sin(t * 1.3f - k * 4f) * 4f * k);
                float side = Striking ? 0f : sway * Mathf.Sin(t * 0.9f - k * 3f) * 6f * k;
                joints[i].localRotation = Quaternion.Euler(per * Mathf.Rad2Deg + wob, 0f, side);
            }
            // rising out of the water: the whole arm slides up from below the surface
            var p = transform.position;
            float baseY = VoyageMap.SeaLevel - (1f - rise) * (length + 2f);
            transform.position = new Vector3(p.x, baseY, p.z);
        }

        /// <summary>The tip's world position.</summary>
        public Vector3 Tip => joints[Segments - 1].TransformPoint(Vector3.up * (length / Segments));
    }

    /// <summary>
    /// The kraken: eight arms come up out of the sea all round the Kittiwake and take her apart for a minute — one strike
    /// every couple of seconds onto someone on deck or onto the deck itself (a ring warns where), holes stove in,
    /// barrels and crates smashed, and half way through the mainmast comes down. After that it goes on (more slowly)
    /// while you get off her.
    /// </summary>
    public class Kraken : MonoBehaviour
    {
        readonly List<Tentacle> arms = new List<Tentacle>();
        VoyageManager v;
        ShipWreckage wreck;
        float started, nextStrike;
        bool mastFell;
        public const float StrikeDamage = 46f;

        static readonly Vector3[] Bases =
        {
            new Vector3(11.5f, 0f, -18f), new Vector3(12f, 0f, 2f), new Vector3(11.5f, 0f, 20f), new Vector3(0f, 0f, 47f),
            new Vector3(-11.5f, 0f, 22f), new Vector3(-12f, 0f, 0f), new Vector3(-11.5f, 0f, -20f), new Vector3(0f, 0f, -46f),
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
                    var a = Tentacle.Make(transform, p, Quaternion.LookRotation(toShip).eulerAngles.y, Random.Range(11f, 14f));
                    a.curl = Random.Range(0.3f, 0.9f);
                    arms.Add(a);
                }
            foreach (var a in arms) StartCoroutine(Emerge(a, Random.Range(0f, 1.6f)));
            BeginAssault();
        }

        /// <summary>From now: strikes (the minute of "hold on" starts).</summary>
        public void BeginAssault()
        {
            started = Time.time;
            nextStrike = Time.time + 2.5f;
            mastFell = false;
            Calm(false);
        }

        public IReadOnlyList<Tentacle> Arms => arms;

        IEnumerator Emerge(Tentacle a, float delay)
        {
            yield return new WaitForSeconds(delay);
            VFX.SpellVfx.Burst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 2.4f, new Color(0.75f, 0.85f, 0.9f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f) { a.rise = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            a.rise = 1f;
        }

        void Update()
        {
            if (v == null || arms.Count == 0) return;
            var phase = VoyageAttack.State;
            if (phase != VoyageAttack.Phase.Hold && phase != VoyageAttack.Phase.Escape) return;
            float t = Time.time - started;
            if (!mastFell && t > 26f) { mastFell = true; wreck.FallMast(); }
            if (Time.time < nextStrike) return;
            float gap = phase == VoyageAttack.Phase.Hold ? Mathf.Lerp(3.2f, 1.6f, Mathf.Clamp01(t / VoyageAttack.HoldSeconds)) : 3.4f;
            nextStrike = Time.time + gap * Random.Range(0.8f, 1.2f);
            Vector3 target = PickTarget();
            var arm = PickArm(target);
            if (arm != null) StartCoroutine(Strike(arm, target));
        }

        Vector3 PickTarget()
        {
            var hero = Hero.Current;
            float r = Random.value;
            if (hero != null && hero.IsAlive && r < 0.45f) return hero.transform.position;
            if (r < 0.75f)
            {
                var crew = new List<CrewMember>();
                foreach (var n in v.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.Alive && cm.Fighting) crew.Add(cm); }
                if (crew.Count > 0) return crew[Random.Range(0, crew.Count)].transform.position;
            }
            var b = new Vector3(Random.Range(-6f, 6f), Random.Range(-20f, 20f), 0f);
            return v.OnDeck(b);
        }

        Tentacle PickArm(Vector3 target)
        {
            Tentacle best = null; float bd = float.MaxValue;
            foreach (var a in arms)
            {
                if (a.Striking || a.rise < 0.95f) continue;
                Vector3 d = target - a.transform.position; d.y = 0f;
                float score = Mathf.Abs(d.magnitude - 11f) + Random.Range(0f, 3f);
                if (score < bd) { bd = score; best = a; }
            }
            return best;
        }

        IEnumerator Strike(Tentacle a, Vector3 target)
        {
            a.Striking = true;
            Vector3 b = a.transform.position;
            Vector3 flat = target - b; flat.y = 0f;
            float h = Mathf.Max(3f, flat.magnitude), vtx = Mathf.Max(0.5f, target.y + 0.6f - VoyageMap.SeaLevel);
            float theta = 2f * Mathf.Atan2(h, vtx);
            float len = Mathf.Clamp(h * theta / Mathf.Max(0.05f, 1f - Mathf.Cos(theta)), 8f, 22f);
            float face = Quaternion.LookRotation(flat.normalized).eulerAngles.y;
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            AI.BossTelegraphs.Circle(target + Vector3.up * 0.05f, 2.6f, 1.1f, new Color(0.85f, 0.3f, 0.45f));
            // rear back
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.0f)
            {
                a.facing = Mathf.LerpAngle(fromFace, face, Mathf.SmoothStep(0f, 1f, x));
                a.curl = Mathf.Lerp(fromCurl, -0.7f, Mathf.SmoothStep(0f, 1f, x));
                a.Retarget(Mathf.Lerp(fromLen, len, x));
                if (Time.time < a.FlinchUntil) { a.Striking = false; yield break; }   // a good hit puts it off
                yield return null;
            }
            // and down
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.2f) { a.curl = Mathf.Lerp(-0.7f, theta, x * x); yield return null; }
            a.curl = theta;
            Impact(target);
            yield return new WaitForSeconds(0.7f);
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.1f)
            {
                a.curl = Mathf.Lerp(theta, Random.Range(0.3f, 0.9f), Mathf.SmoothStep(0f, 1f, x));
                a.Retarget(Mathf.Lerp(len, fromLen, x));
                yield return null;
            }
            a.Striking = false;
        }

        void Impact(Vector3 c)
        {
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.45f);
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 1f, 0.45f, c);
            foreach (var d in VoyageAttack.People(c, 2.8f))
            {
                var info = DamageInfo.Simple(StrikeDamage, DamageType.Physical, gameObject);
                info.knockback = 5f;
                d.ApplyDamage(info);
            }
            if (wreck != null) { wreck.BreakNear(c, 2.6f); if (Random.value < 0.55f) wreck.Hole(c); }
        }

        /// <summary>Cutscenes: drag the arms around themselves (no strikes).</summary>
        public void Calm(bool on) { foreach (var a in arms) a.sway = on ? 0.4f : 1f; }
    }
}
