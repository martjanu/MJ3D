using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// Morwen Aldane in phase 2 (design: "When the shields are gone and the four close in, she activates an amulet made from
    /// the crystals. She becomes somewhat monstrous and fights everyone hard"). Added by the <see cref="ShadowHost"/> to her
    /// spawned body: black fire pours from the Ember of Night at her throat; her moves go for all three (she is not really
    /// a fighter, so each is a spell, telegraphed): rings of black flame rolling out from her, violet crystal spears from the
    /// floor under each of them, a grab that holds the hero, and a mind-pull. No injury scenes along the way (the user):
    /// the host stops her at a fixed mark for "The Opening".
    /// </summary>
    public class MorwenBoss : MonoBehaviour
    {
        public ShadowHost host;
        EnemyAI ai;
        float nextMove;
        bool busy, stopped;
        int turn;

        public EnemyAI AI => ai != null ? ai : (ai = GetComponent<EnemyAI>());
        float Damage => AI != null && AI.Definition != null ? AI.Definition.attackDamage : 200f;

        void Start()
        {
            ai = GetComponent<EnemyAI>();
            nextMove = Time.time + 2f;
            var vis = transform.Find("Visual");
            var root = vis != null ? vis.gameObject : gameObject;
            ShadowForm.BlackFlames(root.transform, Vector3.up * 0.2f, 0.6f, 1.4f, 40f);
            ThroneProps.Wear(root.transform, ThroneProps.Ember);
            var l = new GameObject("Ember Light").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = Vector3.up * 2.2f;
            l.type = LightType.Point; l.range = 12f; l.intensity = 3f; l.color = ShadowForm.Rim; l.shadows = LightShadows.None;
        }

        /// <summary>The host's mark is reached: she stops where she stands (the opening is a cutscene).</summary>
        public void Stop()
        {
            stopped = true;
            StopAllCoroutines();
            if (AI != null) { AI.SkillBusy = true; AI.Damageable.Invulnerable = true; if (AI.Agent != null && AI.Agent.isOnNavMesh) AI.Agent.ResetPath(); }
        }

        void Update()
        {
            if (stopped || AI == null || AI.IsDead || Cinematics.Cutscene.Active || busy || Time.time < nextMove) return;
            StartCoroutine(Run(Next()));
        }

        IEnumerator Run(IEnumerator move)
        {
            busy = true; AI.SkillBusy = true;
            if (AI.Agent != null && AI.Agent.isOnNavMesh) AI.Agent.ResetPath();
            while (!stopped && AI != null && !AI.IsDead && move.MoveNext()) yield return move.Current;
            if (AI != null && !stopped) AI.SkillBusy = false;
            busy = false;
        }

        IEnumerator Next()
        {
            nextMove = Time.time + Random.Range(3.2f, 4.6f);
            switch (turn++ % 4)
            {
                case 0: return FlameRings();
                case 1: return Spears();
                case 2: return Grab();
                default: return MindPull();
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        DamageInfo Info(float amount, DamageType type)
        {
            var i = DamageInfo.Simple(amount * EnemyAI.GlobalDamageMultiplier, type, gameObject);
            return i;
        }

        /// <summary>Three rings of black flame roll out from her, one after another; step through the gap between them.</summary>
        IEnumerator FlameRings()
        {
            Audio.AudioDirector.Play(Audio.SfxKind.FireRoar, 0.9f, 0.7f, transform.position);
            for (int ring = 0; ring < 3; ring++)
            {
                float r = 3.5f + ring * 4f;
                for (int k = 0; k < 10; k++)
                {
                    float a = (k + ring * 0.5f) / 10f * Mathf.PI * 2f;
                    Vector3 c = transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                    BossTelegraphs.Circle(c + Vector3.up * 0.03f, 1.7f, 1.1f, ShadowForm.Rim);
                    StartCoroutine(Later(1.1f, () => { ShadowBoss.HitInfo(c, 1.7f, Info(Damage * 0.8f, DamageType.Fire)); ShadowForm.Burst(c, 0.9f); }));
                }
                yield return new WaitForSeconds(0.55f);
            }
            yield return new WaitForSeconds(1.2f);
        }

        /// <summary>Violet crystal spears out of the floor under each of the three at once.</summary>
        IEnumerator Spears()
        {
            var targets = new System.Collections.Generic.List<Vector3>();
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive) targets.Add(hero.transform.position);
            foreach (var a in KeepAlly.All) if (a != null && !a.Down) targets.Add(a.transform.position);
            foreach (var p in targets)
            {
                BossTelegraphs.Circle(p + Vector3.up * 0.03f, 2.2f, 1.2f, ShadowForm.Rim);
                var c = p;
                StartCoroutine(Later(1.2f, () =>
                {
                    ShadowBoss.HitInfo(c, 2.2f, Info(Damage * 1.1f, DamageType.Physical));
                    ThroneProps.CrystalSpike(c, 2.4f);
                    Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.5f, 1.7f, c);
                }));
            }
            yield return new WaitForSeconds(1.8f);
        }

        /// <summary>A hand of black fire along the floor at the hero: caught, he is held a moment and burned.</summary>
        IEnumerator Grab()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) yield break;
            Vector3 from = transform.position, dir = Flat(hero.transform.position - from).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            float len = Mathf.Min(18f, Flat(hero.transform.position - from).magnitude + 3f);
            BossTelegraphs.Strip(from + Vector3.up * 0.03f, dir, len, 2.6f, 1.0f, ShadowForm.Rim);
            yield return new WaitForSeconds(1.0f);
            for (float d = 1f; d < len; d += 1.3f) ShadowForm.Burst(from + dir * d, 0.6f);
            Vector3 p = hero.transform.position - from; p.y = 0f;
            float along = Vector3.Dot(p, dir);
            if (along > 0f && along < len && (p - dir * along).magnitude < 1.6f)
            {
                var info = Info(Damage * 1.2f, DamageType.Fire); info.rootSeconds = 1.4f;
                hero.Damageable.ApplyDamage(info);
                Core.UIMessageEvent.Show("Black fire closes round you and holds.", new Color(0.85f, 0.7f, 1f));
            }
            Audio.AudioDirector.Play(Audio.SfxKind.FireRoar, 0.8f, 0.9f, from + dir * len * 0.5f);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>Her own magic, mind control: a ring closes round the hero; caught, his legs drag (slowed), and the
        /// thought she puts in his head hurts.</summary>
        IEnumerator MindPull()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) yield break;
            Vector3 c = hero.transform.position;
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 3.4f, 1.4f, ShadowForm.Rim);
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.8f, 0.7f, c);
            yield return new WaitForSeconds(1.4f);
            var info = Info(Damage * 0.7f, DamageType.Spirit); info.slowFactor = 0.45f; info.slowSeconds = 3f;
            ShadowBoss.HitInfo(c, 3.4f, info);
            VFX.SpellVfx.Bolt(transform.position + Vector3.up * 2.4f, c + Vector3.up * 1.4f, ShadowForm.Rim);
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator Later(float delay, System.Action act) { yield return new WaitForSeconds(delay); if (!stopped && AI != null && !AI.IsDead) act(); }
    }
}
