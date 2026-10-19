using System.Collections;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>
    /// Special moves layered on an <see cref="EnemyAI"/> while it fights: the brain pauses (SkillBusy) while a
    /// move plays out, then picks up again. Every move is telegraphed on the ground first. Attached by
    /// <see cref="Dungeon.EnemyFactory"/> to the enemies that have moves (by id): the Mummy Priest, the Giant
    /// Scorpion, the Cursed Skeleton archers and their Tomb Warden.
    /// </summary>
    public abstract class EnemySkillSet : MonoBehaviour
    {
        protected EnemyAI ai;
        protected Hero hero;
        protected float nextSkill;
        /// <summary>Moves keep going through stuns (bosses).</summary>
        protected virtual bool Unstoppable => false;
        protected virtual float FirstDelay => 2.5f;

        public static void Attach(EnemyAI e)
        {
            var d = e != null ? e.Definition : null;
            if (d == null) return;
            switch (d.id)
            {
                case "enemy_mummy_priest": e.gameObject.AddComponent<MummyPriestSkills>(); break;
                case "enemy_giant_scorpion": e.gameObject.AddComponent<ScorpionSkills>(); break;
                case "enemy_cursed_skeleton": e.gameObject.AddComponent<ArcherSkills>(); break;
                case TombWardenId: e.gameObject.AddComponent<ArcherSkills>().warden = true; break;
            }
        }

        public const string TombWardenId = "enemy_tomb_warden";

        protected virtual void Start()
        {
            ai = GetComponent<EnemyAI>();
            nextSkill = Time.time + FirstDelay;
        }

        void Update()
        {
            if (ai == null || ai.IsDead) return;
            if (hero == null) hero = Hero.Current;
            if (hero == null || !hero.IsAlive || ai.SkillBusy || ai.Status.IsStunned || !ai.IsAggro || ai.IsWindingUp) return;
            if (Time.time < nextSkill) return;
            Vector3 to = hero.transform.position - transform.position; to.y = 0f;
            var move = Pick(to.magnitude);
            if (move == null) return;
            StartCoroutine(Run(move));
        }

        /// <summary>The move to start now at this distance from the hero, or null (also sets the next cooldown).</summary>
        protected abstract IEnumerator Pick(float distance);

        IEnumerator Run(IEnumerator move)
        {
            ai.SkillBusy = true;
            if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.ResetPath();
            while (true)
            {
                if (ai == null || ai.IsDead) break;
                if (!Unstoppable && ai.Status.IsStunned) break;
                if (!move.MoveNext()) break;
                yield return move.Current;
            }
            Cleanup();
            if (ai != null) ai.SkillBusy = false;
        }

        protected virtual void Cleanup() { }
        void OnDisable() { Cleanup(); if (ai != null) ai.SkillBusy = false; }

        // ---------- helpers ----------

        protected Vector3 ToHero { get { var v = hero.transform.position - transform.position; v.y = 0f; return v; } }

        protected void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        protected DamageInfo Hit(float amount, DamageType type)
        {
            var info = DamageInfo.Simple(amount * EnemyAI.GlobalDamageMultiplier, type, gameObject);
            return info;
        }

        /// <summary>Slide along the NavMesh (stops at walls).</summary>
        protected void Slide(Vector3 delta)
        {
            var agent = ai.Agent;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(delta);
            else transform.position += delta;
        }

        /// <summary>True when the hero stands on the strip from <paramref name="from"/> along <paramref name="dir"/>.</summary>
        protected bool HeroOnStrip(Vector3 from, Vector3 dir, float length, float halfWidth)
        {
            Vector3 p = hero.transform.position - from; p.y = 0f;
            float along = Vector3.Dot(p, dir);
            if (along < -0.5f || along > length) return false;
            return (p - dir * along).magnitude <= halfWidth + 0.4f;
        }

        protected bool HeroWithin(Vector3 center, float radius)
        {
            Vector3 p = hero.transform.position - center; p.y = 0f;
            return p.magnitude <= radius + 0.3f;
        }

        protected void Arrow(Vector3 dir, float damage, float speed, float range, Color color, float scale, DamageType type = DamageType.Physical)
        {
            var info = Hit(damage, type);
            CombatFx.LaunchProjectile(new ProjectileSpec
            {
                origin = transform.position + Vector3.up * (1.2f * Mathf.Max(1f, transform.localScale.y * 0.8f)) + dir * 0.7f,
                direction = dir, speed = speed, maxDistance = range, radius = 0.25f * Mathf.Max(1f, scale * 2f),
                targetMask = 1 << Layers.Player, damage = info, color = color, visualScale = scale
            });
        }

        protected static Vector3 Rotate(Vector3 dir, float degrees) => Quaternion.Euler(0f, degrees, 0f) * dir;
    }

    /// <summary>
    /// The Mummy Priest (Temple of the Sun): a huge, slow mummy.
    /// BANDAGE TOSS — a bandage flies along a red line; if it catches you, it drags the priest to you and you
    /// are stunned while he arrives and starts hitting. SAND SLAM — he rises and crashes down: everyone in the
    /// golden ring is stunned for a few seconds and beaten while helpless. CURSE OF SAND — when you keep away,
    /// he hurls three sand orbs.
    /// </summary>
    public class MummyPriestSkills : EnemySkillSet
    {
        protected override bool Unstoppable => true;
        protected override float FirstDelay => 3f;
        float nextBandage, nextSlam, nextOrbs;
        LineRenderer bandage;
        Transform model;
        static readonly Color Linen = new Color(0.92f, 0.86f, 0.68f), Sand = new Color(1f, 0.72f, 0.3f);
        public const float BandageRange = 17f, SlamRadius = 6.5f;

        protected override void Start()
        {
            base.Start();
            nextBandage = Time.time + 3f; nextSlam = Time.time + 7f; nextOrbs = Time.time + 9f;
            model = transform.Find("Visual");
            if (model != null) Wrap(model);
        }

        /// <summary>Bandage bands round the body and limbs, a sun crown and a glowing sun disc behind the head.</summary>
        static void Wrap(Transform visual)
        {
            var band = new Material(Shader.Find("Universal Render Pipeline/Lit")); band.SetColor("_BaseColor", new Color(0.62f, 0.55f, 0.4f));
            var gold = new Material(Shader.Find("Universal Render Pipeline/Lit")); gold.SetColor("_BaseColor", new Color(1f, 0.78f, 0.3f)); gold.SetFloat("_Metallic", 0.4f); gold.SetFloat("_Smoothness", 0.6f);
            var glow = new Material(gold); glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.25f) * 2.2f);
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "torso":
                        for (int i = 0; i < 4; i++) Band(t, visual, new Vector3(0f, 0.04f + i * 0.11f, -0.015f), new Vector3(0.78f, 0.035f, 0.71f), band, (i % 2 == 0 ? 6f : -5f));
                        break;
                    case "leg-left": case "leg-right":
                        for (int i = 0; i < 3; i++) Band(t, visual, new Vector3(0f, -0.06f - i * 0.12f, 0.03f), new Vector3(0.27f, 0.035f, 0.53f), band, i % 2 == 0 ? 7f : -6f);
                        break;
                    case "arm-left": case "arm-right":
                        float s = t.name == "arm-right" ? 1f : -1f;
                        for (int i = 0; i < 3; i++) { var b = Band(t, visual, new Vector3((0.22f + i * 0.17f) * s, 0f, 0.05f), new Vector3(0.035f, 0.33f, 0.37f), band, 0f); b.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 8f : -8f); }
                        break;
                    case "head":
                        Band(t, visual, new Vector3(0f, 0.32f, -0.05f), new Vector3(1.07f, 0.045f, 0.94f), band, 5f);
                        Band(t, visual, new Vector3(0f, 0.62f, -0.05f), new Vector3(1.07f, 0.045f, 0.94f), band, -4f);
                        Band(t, visual, new Vector3(0f, 0.97f, -0.05f), new Vector3(0.9f, 0.08f, 0.8f), gold, 0f);                     // crown ring
                        for (int i = 0; i < 5; i++) Band(t, visual, new Vector3(-0.3f + i * 0.15f, 1.06f, 0.36f), new Vector3(0.06f, 0.16f, 0.04f), gold, 0f);
                        var disc = Band(t, visual, new Vector3(0f, 0.75f, -0.62f), new Vector3(1.6f, 0.03f, 1.6f), glow, 0f, PrimitiveType.Cylinder);
                        disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        break;
                }
            }
        }

        static Transform Band(Transform bone, Transform visual, Vector3 pos, Vector3 size, Material m, float tilt, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.name = "Wrapping";
            g.transform.SetParent(bone, false);
            // sizes are in the character's own metres (the rig is scaled 2.3 inside the visual)
            float k = visual.lossyScale.x / Mathf.Max(0.0001f, bone.lossyScale.x);
            g.transform.localPosition = pos * k;
            g.transform.localScale = size * k;
            g.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        protected override IEnumerator Pick(float d)
        {
            if (d <= SlamRadius - 1f && Time.time >= nextSlam) { nextSlam = Time.time + 13f; nextSkill = Time.time + 2.5f; return Slam(); }
            if (d >= 4.5f && d <= BandageRange - 1f && Time.time >= nextBandage) { nextBandage = Time.time + 10f; nextSkill = Time.time + 2f; return Bandage(); }
            if (d > 7f && Time.time >= nextOrbs) { nextOrbs = Time.time + 8f; nextSkill = Time.time + 1.5f; return Orbs(); }
            return null;
        }

        IEnumerator Bandage()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            Vector3 from = transform.position;
            BossTelegraphs.Strip(from, dir, BandageRange, 1.6f, 0.75f, new Color(1f, 0.25f, 0.15f));
            UIMessageEvent.Show("The Mummy Priest uncoils a bandage...", Linen);
            float t = 0f;
            while (t < 0.75f) { t += Time.deltaTime; yield return null; }

            // the bandage flies
            bandage = Line(Linen);
            Vector3 hand = from + Vector3.up * 2.4f;
            float reach = 0f, speed = 30f;
            bool caught = false;
            while (reach < BandageRange)
            {
                reach += speed * Time.deltaTime;
                Vector3 tip = from + dir * Mathf.Min(reach, BandageRange);
                bandage.SetPosition(0, transform.position + Vector3.up * 2.4f);
                bandage.SetPosition(1, tip + Vector3.up * 1.1f);
                Vector3 p = hero.transform.position - tip; p.y = 0f;
                if (p.magnitude <= 1.1f) { caught = true; break; }
                yield return null;
            }
            if (!caught)
            {
                // reel the bandage back in
                float back = Mathf.Min(reach, BandageRange);
                while (back > 0f)
                {
                    back -= speed * 1.4f * Time.deltaTime;
                    bandage.SetPosition(0, transform.position + Vector3.up * 2.4f);
                    bandage.SetPosition(1, from + dir * Mathf.Max(0f, back) + Vector3.up * 1.1f);
                    yield return null;
                }
                Cleanup();
                yield break;
            }

            // caught: wrapped and stunned, the priest drags himself to the hero
            var info = Hit(30f, DamageType.Necrotic);
            info.stunSeconds = 1.8f;
            hero.Damageable.ApplyDamage(info);
            UIMessageEvent.Warn("The bandage wraps around you — you can't move!");
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.7f, 1.3f);
            float pull = 0f;
            while (pull < 0.9f)
            {
                pull += Time.deltaTime;
                Vector3 to = ToHero;
                float stop = 2.2f + transform.localScale.x * 0.25f;
                if (to.magnitude > stop) Slide(to.normalized * Mathf.Min(to.magnitude - stop, 22f * Time.deltaTime));
                Face(to);
                bandage.SetPosition(0, transform.position + Vector3.up * 2.4f);
                bandage.SetPosition(1, hero.transform.position + Vector3.up * 1.1f);
                if (to.magnitude <= stop) break;
                yield return null;
            }
            Cleanup();
            ai.ReadyAttack();   // straight into a blow while you're still wrapped
        }

        IEnumerator Slam()
        {
            Face(ToHero);
            BossTelegraphs.Circle(transform.position, SlamRadius, 1.2f, Sand);
            UIMessageEvent.Show("The Mummy Priest rises — get out of the ring!", Sand);
            // up...
            float t = 0f;
            Vector3 baseLocal = model != null ? model.localPosition : Vector3.zero;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                float k = t / 1.2f;
                float h = k < 0.75f ? Mathf.SmoothStep(0f, 0.55f, k / 0.75f) : Mathf.Lerp(0.55f, 0f, (k - 0.75f) / 0.25f);
                if (model != null) model.localPosition = baseLocal + Vector3.up * h;
                yield return null;
            }
            if (model != null) model.localPosition = baseLocal;
            // ...and down: a pancake of sand
            Vector3 c = transform.position;
            CombatFx.Burst(c + Vector3.up * 0.2f, SlamRadius, Sand, 0.5f);
            VFX.SpellVfx.Burst(c, SlamRadius, Sand);
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 1f, 0.5f);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SendMessage("Shake", 0.5f, SendMessageOptions.DontRequireReceiver);
            if (HeroWithin(c, SlamRadius))
            {
                var info = Hit(38f, DamageType.Physical);
                info.stunSeconds = 2.8f;
                hero.Damageable.ApplyDamage(info);
                UIMessageEvent.Warn("Buried in sand! You're stunned!");
                ai.ReadyAttack();
            }
            t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Orbs()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            VFX.SpellVfx.CastCharge(transform, DamageType.Fire, 0.6f);
            float t = 0f;
            while (t < 0.6f) { t += Time.deltaTime; Face(ToHero); yield return null; }
            dir = ToHero.normalized;
            for (int i = -1; i <= 1; i++) Arrow(Rotate(dir, i * 14f), 26f, 13f, 22f, Sand, 0.6f, DamageType.Fire);
        }

        LineRenderer Line(Color c)
        {
            var go = new GameObject("Bandage");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.32f; lr.endWidth = 0.22f;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            lr.material = new Material(sh) { color = c };
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        protected override void Cleanup()
        {
            if (bandage != null) { Destroy(bandage.material); Destroy(bandage.gameObject); bandage = null; }
            if (model != null) model.localPosition = new Vector3(model.localPosition.x, 0f, model.localPosition.z);
        }
    }

    /// <summary>
    /// Giant Scorpion: TAIL LUNGE — it digs in, then charges along a red line, striking with the tail (poison);
    /// VENOM SPRAY — spits a pool of venom where you stand that burns while you stay in it.
    /// </summary>
    public class ScorpionSkills : EnemySkillSet
    {
        float nextLunge, nextSpray;
        static readonly Color Venom = new Color(0.55f, 0.95f, 0.25f);

        protected override void Start()
        {
            base.Start();
            nextLunge = Time.time + 2.5f; nextSpray = Time.time + 5f;
        }

        protected override IEnumerator Pick(float d)
        {
            if (d >= 3.5f && d <= 10f && Time.time >= nextLunge) { nextLunge = Time.time + 8f; nextSkill = Time.time + 2f; return Lunge(); }
            if (d <= 9f && Time.time >= nextSpray) { nextSpray = Time.time + 11f; nextSkill = Time.time + 2f; return Spray(); }
            return null;
        }

        IEnumerator Lunge()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            float length = Mathf.Min(11f, ToHero.magnitude + 2.5f);
            Vector3 from = transform.position;
            BossTelegraphs.Strip(from, dir, length, 2f, 0.6f, new Color(1f, 0.3f, 0.1f));
            float t = 0f;
            while (t < 0.6f) { t += Time.deltaTime; yield return null; }
            bool hit = false;
            float moved = 0f, speed = length / 0.35f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step);
                moved += step;
                if (!hit && HeroWithin(transform.position, 1.6f + transform.localScale.x * 0.3f))
                {
                    hit = true;
                    var info = Hit(ai.Definition.attackDamage * 1.6f, DamageType.Physical);
                    info.knockback = 3f; info.poisonPerSecond = 6f; info.poisonSeconds = 5f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
            t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; yield return null; }   // tail stuck in the sand for a moment
        }

        IEnumerator Spray()
        {
            Vector3 at = hero.transform.position;
            Face(at - transform.position);
            BossTelegraphs.Circle(at, 2.6f, 0.9f, Venom);
            float t = 0f;
            while (t < 0.9f) { t += Time.deltaTime; yield return null; }
            BossTelegraphs.Patch(at, 2.6f, Venom, 5f);
            StartCoroutine(Pool(at, 2.6f, 5f));
        }

        IEnumerator Pool(Vector3 at, float r, float seconds)
        {
            float end = Time.time + seconds, tick = 0f;
            while (Time.time < end && hero != null)
            {
                tick -= Time.deltaTime;
                if (tick <= 0f && HeroWithin(at, r))
                {
                    tick = 0.5f;
                    var info = Hit(ai.Definition.attackDamage * 0.35f, DamageType.Physical);
                    info.poisonPerSecond = 5f; info.poisonSeconds = 3f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
        }
    }

    /// <summary>
    /// Cursed Skeleton archers: a VOLLEY of arrows in a fan, and a quick BACKSTEP when you get close. Their
    /// Tomb Warden (temple mini-boss) also looses a piercing SUN ARROW along a red line, and more arrows per volley.
    /// </summary>
    public class ArcherSkills : EnemySkillSet
    {
        public bool warden;
        float nextVolley, nextStep, nextSun;
        static readonly Color Arrowhead = new Color(1f, 0.8f, 0.45f);

        protected override void Start()
        {
            base.Start();
            nextVolley = Time.time + Random.Range(2f, 5f); nextStep = Time.time + 1f; nextSun = Time.time + 4f;
        }

        protected override IEnumerator Pick(float d)
        {
            if (d <= 3.2f && Time.time >= nextStep) { nextStep = Time.time + (warden ? 4f : 6f); nextSkill = Time.time + 0.5f; return Backstep(); }
            if (warden && d >= 5f && d <= 20f && Time.time >= nextSun) { nextSun = Time.time + 9f; nextSkill = Time.time + 1.5f; return SunArrow(); }
            if (d >= 3f && d <= 15f && Time.time >= nextVolley) { nextVolley = Time.time + (warden ? 6f : 8f); nextSkill = Time.time + 1.2f; return Volley(); }
            return null;
        }

        IEnumerator Volley()
        {
            Face(ToHero);
            float t = 0f, wind = warden ? 0.5f : 0.7f;
            while (t < wind) { t += Time.deltaTime; Face(ToHero); yield return null; }
            Vector3 dir = ToHero.normalized;
            int n = warden ? 5 : 3;
            float spread = warden ? 11f : 13f, dmg = ai.Definition.attackDamage * (warden ? 0.8f : 0.7f);
            for (int i = 0; i < n; i++) Arrow(Rotate(dir, (i - (n - 1) * 0.5f) * spread), dmg, ai.Definition.projectileSpeed, ai.Definition.attackRange + 6f, ai.Definition.projectileColor, 0.25f);
        }

        IEnumerator Backstep()
        {
            Vector3 away = -ToHero.normalized;
            float moved = 0f, dist = warden ? 5f : 4f;
            while (moved < dist)
            {
                float step = Mathf.Min(16f * Time.deltaTime, dist - moved);
                Slide(away * step);
                moved += step;
                Face(-away);
                yield return null;
            }
            ai.ReadyAttack();
        }

        IEnumerator SunArrow()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            BossTelegraphs.Strip(transform.position, dir, 24f, 1.4f, 1.0f, new Color(1f, 0.5f, 0.15f));
            VFX.SpellVfx.CastCharge(transform, DamageType.Fire, 1f);
            float t = 0f;
            while (t < 1f) { t += Time.deltaTime; yield return null; }
            // pierces: a straight beam along the line
            Vector3 from = transform.position;
            CombatFx.StraightLine(from + Vector3.up * 1.4f, from + dir * 24f + Vector3.up * 1.4f, Arrowhead, 0.35f);
            if (HeroOnStrip(from, dir, 24f, 0.7f))
            {
                var info = Hit(ai.Definition.attackDamage * 2.6f, DamageType.Fire);
                info.knockback = 2f;
                hero.Damageable.ApplyDamage(info);
            }
        }
    }
}
