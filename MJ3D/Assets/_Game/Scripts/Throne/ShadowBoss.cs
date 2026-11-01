using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Throne
{
    /// <summary>The ten bosses the Sceptre of Shades raises (design: "The shadow bosses, one pillar each"), in pillar order.</summary>
    public enum ShadowKind { SpiderQueen, Sandworm, GiantSnake, Moonbound, Chaplain, Lich, CrystalGolem, Commander, Apprentice, GoldenKnight }

    /// <summary>
    /// A shadow boss in Morwen Aldane's hall (build plan §7c). Added to a spawned <see cref="EnemyAI"/> by the
    /// <see cref="ShadowHost"/>: it wears the shadow form and fights with two or three of its own signature moves, each
    /// telegraphed on the ground first. Whom it goes for follows the host's token rule: the hero when it holds a token,
    /// else Ezra or Nyx (its plain attacks follow through <see cref="EnemyAI.AltTarget"/>). Its moves hurt whoever stands
    /// in the marked ground — the hero, and Ezra and Nyx, who read the marks and step out.
    /// </summary>
    public class ShadowBoss : MonoBehaviour
    {
        public ShadowKind kind;
        public int index;
        public ShadowHost host;

        EnemyAI ai;
        float nextMove, nextPick;
        Transform victim;
        bool busy;
        GameObject wormLook;

        public EnemyAI AI => ai;
        public Transform Victim => victim;
        float Damage => ai != null && ai.Definition != null ? ai.Definition.attackDamage : 150f;
        float Size => Mathf.Max(1f, transform.localScale.x);

        void Start()
        {
            ai = GetComponent<EnemyAI>();
            nextMove = Time.time + 2.5f + index * 0.6f;
            if (kind == ShadowKind.Sandworm) BuildWorm();
            var vis = transform.Find("Visual");
            ShadowForm.Apply(vis != null ? vis.gameObject : gameObject, 1.6f * Size);
            if (ai != null) ai.Notice(false);
        }

        /// <summary>The sandworm has no enemy body of its own (Chapter II's worm is a whole scripted chain): its head and
        /// three segments arched up out of a pool of shadow.</summary>
        void BuildWorm()
        {
            var head = Resources.Load<GameObject>("Creatures/SandwormHead");
            var seg = Resources.Load<GameObject>("Creatures/SandwormSegment");
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            wormLook = new GameObject("Visual"); wormLook.transform.SetParent(transform, false);
            for (int i = 0; i < 3; i++)
                if (seg != null)
                {
                    var s = Instantiate(seg, wormLook.transform);
                    float a = (i + 1) / 4f * Mathf.PI;
                    s.transform.localPosition = new Vector3(0f, Mathf.Sin(a) * 2.2f - 0.6f, 1.6f - i * 1.4f);
                    s.transform.localScale = Vector3.one * (1.1f - i * 0.12f);
                }
            if (head != null) { var h = Instantiate(head, wormLook.transform); h.transform.localPosition = new Vector3(0f, 2.6f, 2.6f); h.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f); }
            foreach (var c in wormLook.GetComponentsInChildren<Collider>()) Destroy(c);
            var pool = BossTelegraphs.Patch(transform.position + Vector3.up * 0.03f, 2.4f, ShadowForm.Rim * 0.5f, 99999f);
            pool.transform.SetParent(transform, true);
        }

        void Update()
        {
            if (ai == null || ai.IsDead || host == null || Cinematics.Cutscene.Active) return;
            if (Time.time >= nextPick) { nextPick = Time.time + 0.5f; PickVictim(); }
            if (busy || ai.Status.IsStunned || ai.IsWindingUp || Time.time < nextMove || victim == null) return;
            StartCoroutine(Run(Pick()));
        }

        /// <summary>The hero when the token rule lets it; else Ezra or Nyx (whichever is up and nearer).</summary>
        void PickVictim()
        {
            var hero = Hero.Current;
            bool onHero = hero != null && hero.IsAlive && host.Logic.MayAttackHero(index, Time.time);
            if (onHero) { victim = hero.transform; ai.AltTarget = null; return; }
            KeepAlly best = null; float bd = float.MaxValue;
            foreach (var a in KeepAlly.All)
            {
                if (a == null || a.Down) continue;
                float d = (a.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = a; }
            }
            if (best != null) { victim = best.transform; ai.AltTarget = best.Body; }
            else { victim = hero != null ? hero.transform : null; ai.AltTarget = null; }
        }

        IEnumerator Run(IEnumerator move)
        {
            busy = true;
            ai.SkillBusy = true;
            if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.ResetPath();
            while (ai != null && !ai.IsDead && move.MoveNext()) yield return move.Current;
            if (ai != null) ai.SkillBusy = false;
            busy = false;
        }

        IEnumerator Pick()
        {
            float r = Random.value;
            nextMove = Time.time + Random.Range(5.5f, 8.5f);
            switch (kind)
            {
                case ShadowKind.SpiderQueen: return r < 0.5f ? Lunge(12f, 2.2f, 1.1f, 1.2f) : Pools(3, 2.2f, DamageType.Necrotic);
                case ShadowKind.Sandworm: return Burrow();
                case ShadowKind.GiantSnake: return r < 0.6f ? Lunge(10f, 2.6f, 0.9f, 1.3f) : Slam(4.5f, 1.3f, 1.2f, true);
                case ShadowKind.Moonbound: return r < 0.5f ? Lunge(13f, 3f, 1.0f, 1.25f) : Lure();
                case ShadowKind.Chaplain: return r < 0.5f ? Beam(16f, 2.4f, 1.3f) : Volley(4, 2.6f, 1.4f, DamageType.Holy);
                case ShadowKind.Lich: return r < 0.6f ? Volley(3, 2.2f, 1.1f, DamageType.Necrotic) : Slam(6f, 1.6f, 1.1f, false, DamageType.Necrotic);
                case ShadowKind.CrystalGolem: return r < 0.5f ? Slam(5.5f, 1.5f, 1.6f, true) : Shards();
                case ShadowKind.Commander: return r < 0.55f ? Lunge(11f, 2.4f, 0.9f, 1.2f) : Slam(4f, 1.1f, 1.2f, true);
                case ShadowKind.Apprentice: return r < 0.55f ? Chains() : Volley(3, 2f, 1.2f, DamageType.Lightning);
                default: return r < 0.5f ? Lunge(9f, 3f, 1.0f, 1.3f) : Slam(5f, 1.2f, 1.3f, true);
            }
        }

        // ================================================================= moves

        Vector3 At(Transform t) => t != null ? t.position : transform.position;
        Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Face(Vector3 p) { var d = Flat(p - transform.position); if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); }

        /// <summary>A circle of <paramref name="radius"/> under the victim, filling in for <paramref name="delay"/>, then the hit.</summary>
        IEnumerator Slam(float radius, float delay, float dmgScale, bool knock, DamageType type = DamageType.Physical)
        {
            Vector3 c = At(victim); Face(c);
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, radius, delay, ShadowForm.Rim);
            Anim("Attack");
            yield return new WaitForSeconds(delay);
            Hit(c, radius, Damage * dmgScale, type, knock ? 3f : 0f);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.6f, 1.1f, c);
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, radius * 0.7f, ShadowForm.Rim);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.12f);
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>A strip toward the victim, then a rush along it, hurting whatever stands on it.</summary>
        IEnumerator Lunge(float length, float width, float delay, float dmgScale)
        {
            Vector3 from = transform.position, dir = Flat(At(victim) - from).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            Face(from + dir);
            BossTelegraphs.Strip(from + Vector3.up * 0.03f, dir, length, width, delay, ShadowForm.Rim);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.45f, 0.75f, from);
            yield return new WaitForSeconds(delay);
            bool hitHero = false; var hitAllies = new System.Collections.Generic.List<KeepAlly>();
            float went = 0f, speed = length / 0.35f;
            while (went < length)
            {
                float step = speed * Time.deltaTime; went += step;
                Slide(dir * step);
                var hero = Hero.Current;
                if (!hitHero && hero != null && hero.IsAlive && Flat(hero.transform.position - transform.position).magnitude < width * 0.5f + Size * 0.6f)
                { hitHero = true; hero.Damageable.ApplyDamage(Info(Damage * dmgScale, DamageType.Physical, 2.5f)); }
                foreach (var a in KeepAlly.All)
                    if (a != null && !a.Down && !hitAllies.Contains(a) && Flat(a.transform.position - transform.position).magnitude < width * 0.5f + Size * 0.6f)
                    { hitAllies.Add(a); a.Body.ApplyDamage(Info(Damage * dmgScale, DamageType.Physical, 2.5f)); }
                yield return null;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.6f, 0.8f, transform.position);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>A few circles round the victim one after another (bolts from above).</summary>
        IEnumerator Volley(int n, float radius, float delay, DamageType type)
        {
            Anim("Attack");
            for (int i = 0; i < n; i++)
            {
                Vector3 c = At(victim) + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 3f); c.y = At(victim).y;
                BossTelegraphs.Circle(c + Vector3.up * 0.03f, radius, delay, ShadowForm.Rim);
                StartCoroutine(Later(delay, () => { Hit(c, radius, Damage * 0.8f, type, 0f); VFX.SpellVfx.Impact(c + Vector3.up * 0.4f, type, 1.2f, ShadowForm.Rim); Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.5f, 0.8f, c); }));
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(delay);
        }

        /// <summary>Lingering pools of shadow that drink whoever stands in them.</summary>
        IEnumerator Pools(int n, float radius, DamageType type)
        {
            Anim("Attack");
            for (int i = 0; i < n; i++)
            {
                Vector3 c = At(victim) + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 4f); c.y = At(victim).y;
                BossTelegraphs.Circle(c + Vector3.up * 0.03f, radius, 1f, ShadowForm.Rim);
                StartCoroutine(Pool(c, radius, type));
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator Pool(Vector3 c, float radius, DamageType type)
        {
            yield return new WaitForSeconds(1f);
            BossTelegraphs.Patch(c + Vector3.up * 0.03f, radius, ShadowForm.Rim * 0.6f, 6f);
            for (float t = 0f; t < 6f && ai != null && !ai.IsDead; t += 0.5f)
            {
                Hit(c, radius, Damage * 0.12f, type, 0f);
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>The worm sinks into its pool, slides under the victim, and erupts there.</summary>
        IEnumerator Burrow()
        {
            ai.Damageable.Invulnerable = true;
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.8f, 0.7f, transform.position);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { if (wormLook != null) wormLook.transform.localPosition = Vector3.down * (t / 0.6f) * 5f; yield return null; }
            yield return new WaitForSeconds(0.8f);
            Vector3 c = At(victim);
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 3.6f, 1.4f, ShadowForm.Rim);
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 1f, 0.9f, c);
            yield return new WaitForSeconds(1.4f);
            if (ai.Agent != null && ai.Agent.isOnNavMesh && NavMesh.SamplePosition(c, out var hit, 3f, NavMesh.AllAreas)) ai.Agent.Warp(hit.position); else transform.position = c;
            Hit(c, 3.6f, Damage * 1.4f, DamageType.Physical, 4f);
            VFX.SpellVfx.Burst(c + Vector3.up * 0.5f, 3f, new Color(0.3f, 0.25f, 0.22f));
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 1f, 0.8f, c);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.3f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { if (wormLook != null) wormLook.transform.localPosition = Vector3.down * (1f - t / 0.4f) * 5f; yield return null; }
            if (wormLook != null) wormLook.transform.localPosition = Vector3.zero;
            ai.Damageable.Invulnerable = false;
            yield return new WaitForSeconds(3f);   // up and open to blows
        }

        /// <summary>The Moonbound's lure: a cold light swells; whoever is caught in it is dragged toward the jaws.</summary>
        IEnumerator Lure()
        {
            Vector3 c = transform.position + transform.forward * 3f;
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 6f, 1.6f, ShadowForm.Rim);
            VFX.SpellVfx.CastCharge(transform, DamageType.Spirit, 1.6f);
            yield return new WaitForSeconds(1.6f);
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && Flat(hero.transform.position - c).magnitude < 6.3f)
            {
                var info = Info(Damage * 0.9f, DamageType.Spirit, 0f); info.slowFactor = 0.5f; info.slowSeconds = 2.5f;
                hero.Damageable.ApplyDamage(info);
            }
            foreach (var a in KeepAlly.All) if (a != null && !a.Down && Flat(a.transform.position - c).magnitude < 6.3f) a.Body.ApplyDamage(Info(Damage * 0.9f, DamageType.Spirit, 0f));
            Audio.AudioDirector.Play(Audio.SfxKind.Wail, 0.6f, 0.6f, c);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>The Chaplain's cold lantern: a long beam laid down along the floor, then lit.</summary>
        IEnumerator Beam(float length, float width, float delay)
        {
            Vector3 from = transform.position, dir = Flat(At(victim) - from).normalized;
            Face(from + dir);
            BossTelegraphs.Strip(from + Vector3.up * 0.03f, dir, length, width, delay, ShadowForm.Rim);
            Anim("Attack");
            yield return new WaitForSeconds(delay);
            for (float d = 0f; d < length; d += width) Hit(from + dir * d, width * 0.6f, Damage * 0.35f, DamageType.Holy, 0f);
            VFX.SpellVfx.Bolt(from + Vector3.up * 1.6f, from + dir * length + Vector3.up * 0.4f, ShadowForm.Rim);
            Audio.AudioDirector.Play(Audio.SfxKind.Wail, 0.7f, 0.9f, from);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>The golem's crystal shards: a ring of circles round itself.</summary>
        IEnumerator Shards()
        {
            Anim("Attack");
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3 c = transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 5f;
                BossTelegraphs.Circle(c + Vector3.up * 0.03f, 2f, 1.3f, ShadowForm.Rim);
                StartCoroutine(Later(1.3f, () => { Hit(c, 2f, Damage * 0.9f, DamageType.Physical, 1.5f); VFX.SpellVfx.Burst(c + Vector3.up * 0.4f, 1.4f, ShadowForm.Rim); Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.4f, 1.6f, c); }));
            }
            yield return new WaitForSeconds(2f);
        }

        /// <summary>The apprentice's chains (her magic in Chapter IX): a ring closes; caught, you're held a moment.</summary>
        IEnumerator Chains()
        {
            Vector3 c = At(victim);
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 2.6f, 1.2f, ShadowForm.Rim);
            Anim("Attack");
            yield return new WaitForSeconds(1.2f);
            var info = Info(Damage * 0.7f, DamageType.Lightning, 0f); info.rootSeconds = 1.6f;
            HitInfo(c, 2.6f, info);
            VFX.SpellVfx.Bolt(transform.position + Vector3.up * 1.4f, c + Vector3.up * 1f, ShadowForm.Rim);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.7f, 1.1f, c);
            yield return new WaitForSeconds(0.7f);
        }

        // ================================================================= helpers

        IEnumerator Later(float delay, System.Action act) { yield return new WaitForSeconds(delay); if (ai != null && !ai.IsDead) act(); }

        DamageInfo Info(float amount, DamageType type, float knock)
        {
            var i = DamageInfo.Simple(amount * EnemyAI.GlobalDamageMultiplier, type, gameObject);
            i.knockback = knock;
            return i;
        }

        void Hit(Vector3 c, float radius, float amount, DamageType type, float knock) => HitInfo(c, radius, Info(amount, type, knock));

        /// <summary>Everyone friendly inside the circle: the hero, Ezra, Nyx.</summary>
        public static void HitInfo(Vector3 c, float radius, DamageInfo info)
        {
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && Mathf.Abs(hero.transform.position.y - c.y) < 3f)
            {
                Vector3 d = hero.transform.position - c; d.y = 0f;
                if (d.magnitude <= radius + 0.3f) hero.Damageable.ApplyDamage(info);
            }
            foreach (var a in KeepAlly.All)
            {
                if (a == null || a.Down) continue;
                Vector3 d = a.transform.position - c; d.y = 0f;
                if (d.magnitude <= radius + 0.3f) a.Body.ApplyDamage(info);
            }
        }

        void Slide(Vector3 delta)
        {
            var agent = ai.Agent;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(delta); else transform.position += delta;
        }

        void Anim(string trigger) { var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger(trigger); }
    }
}
