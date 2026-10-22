using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Voyage
{
    /// <summary>
    /// The Moonbound: the galleon's champion, an anglerfish brute three times a man's height, a lure glowing over his jaws. Three phases:
    /// <list type="number">
    /// <item>Over two thirds: claws and a leaping lunge at whoever is nearest.</item>
    /// <item>Under two thirds: adds a deck-splitting slam (a ring to get out of) and roars across two more frenzied fishmen.</item>
    /// <item>Under a third: enraged — faster, harder, and charges the length of the deck through rails and barrels.</item>
    /// </list>
    /// He can't be brought below a tenth: there, something takes him (<see cref="VoyageAttack.BossBeaten"/>).
    /// </summary>
    public class FishmanBoss : MonoBehaviour
    {
        public const float Health = 5200f;
        /// <summary>His size: twice the champion he used to be (a deep fishman is 1.15).</summary>
        public const float Scale = 3.1f;
        static GameObject visual;
        /// <summary>The anglerfish brute (Resources/Visuals/AnglerVisual: the fishman's rig wearing the Anglerfish model).</summary>
        public static GameObject Visual => visual != null ? visual : (visual = Resources.Load<GameObject>("Visuals/AnglerVisual"));

        /// <summary>His lure throws a cold blue light round him.</summary>
        public static void Light(Transform root)
        {
            Transform bulb = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "AF_LureBulb") { bulb = t; break; }
            var go = new GameObject("Lure Light");
            go.transform.SetParent(bulb != null ? bulb : root, false);
            if (bulb == null) go.transform.localPosition = Vector3.up * 2.4f;
            var l = go.AddComponent<UnityEngine.Light>();
            l.type = LightType.Point; l.range = 9f; l.intensity = 3.2f; l.color = new Color(0.45f, 0.9f, 1f); l.shadows = LightShadows.None;
        }
        const float Floor = 0.10f;
        static readonly Color Moon = new Color(0.45f, 0.85f, 1f);

        public EnemyAI Enemy { get; private set; }
        public int PhaseIndex { get; private set; } = 1;
        float nextLunge, nextSlam, nextCharge, nextRoar, baseSpeed, baseDamage;
        bool busy, beaten;

        void Awake() => Enemy = GetComponent<EnemyAI>();

        void Start()
        {
            Enemy.Damageable.HealthFloor = Enemy.Damageable.Health.Max * Floor;
            baseSpeed = Enemy.Definition.moveSpeed; baseDamage = Enemy.Definition.attackDamage;
            nextLunge = Time.time + 4f; nextSlam = Time.time + 6f; nextCharge = Time.time + 5f; nextRoar = Time.time + 2f;
            Label();
        }

        void Label() => Enemy.Definition.displayName = "The Moonbound  ·  " + (PhaseIndex == 1 ? "I" : PhaseIndex == 2 ? "II — he calls the others" : "III — enraged");

        void Update()
        {
            if (Enemy == null || Enemy.IsDead || beaten) return;
            var hp = Enemy.Damageable.Health;
            if (hp.Current <= Enemy.Damageable.HealthFloor + 1f)
            {
                beaten = true;
                Enemy.Damageable.Invulnerable = true;
                StopAllCoroutines();
                Enemy.SkillBusy = true;
                if (Enemy.Agent != null && Enemy.Agent.isOnNavMesh) Enemy.Agent.ResetPath();
                if (VoyageAttack.Current != null) VoyageAttack.Current.BossBeaten();
                return;
            }
            int ph = hp.Ratio > 0.66f ? 1 : hp.Ratio > 0.33f ? 2 : 3;
            if (ph != PhaseIndex)
            {
                PhaseIndex = ph;
                Label();
                if (ph == 2) { UIMessageEvent.Warn("The Moonbound throws back his head and howls — more of them come over the side!"); Roar(); }
                if (ph == 3)
                {
                    UIMessageEvent.Warn("The Moonbound's eyes blaze white. He's enraged!");
                    Enemy.Definition.moveSpeed = baseSpeed * 1.35f;
                    Enemy.Definition.attackDamage = baseDamage * 1.25f;
                    Enemy.Damageable.SetTint(new Color(1.15f, 1.15f, 1.3f));
                }
                if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.3f);
            }
            if (busy || Enemy.SkillBusy || Enemy.Status.IsStunned || !Enemy.IsAggro || Enemy.IsWindingUp) return;
            var t = Target(out float dist);
            if (t == null) return;
            if (PhaseIndex >= 2 && Time.time >= nextRoar) { Roar(); return; }
            if (PhaseIndex >= 3 && Time.time >= nextCharge && dist > 4f && dist < 16f) { StartCoroutine(Run(Charge(t))); nextCharge = Time.time + Random.Range(7f, 10f); return; }
            if (PhaseIndex >= 2 && Time.time >= nextSlam && dist < 7.5f) { StartCoroutine(Run(Slam())); nextSlam = Time.time + Random.Range(8f, 11f); return; }
            if (Time.time >= nextLunge && dist > 3.5f && dist < 10f) { StartCoroutine(Run(Lunge(t))); nextLunge = Time.time + Random.Range(5f, 8f); }
        }

        /// <summary>Whoever is nearest: the hero or one of the crew still fighting.</summary>
        Transform Target(out float dist)
        {
            Transform best = null; dist = float.MaxValue;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive) { best = hero.transform; dist = Flat(hero.transform.position - transform.position); }
            if (VoyageManager.Current != null)
                foreach (var n in VoyageManager.Current.Crew)
                {
                    var cm = n != null ? n.GetComponent<CrewMember>() : null;
                    if (cm == null || !cm.Fighting || !cm.Alive || cm.Wounded) continue;
                    float d = Flat(cm.transform.position - transform.position);
                    if (d < dist) { dist = d; best = cm.transform; }
                }
            return best;
        }

        IEnumerator Run(IEnumerator move)
        {
            busy = true; Enemy.SkillBusy = true;
            if (Enemy.Agent != null && Enemy.Agent.isOnNavMesh) Enemy.Agent.ResetPath();
            while (!beaten && move.MoveNext()) yield return move.Current;
            Enemy.SkillBusy = beaten;
            busy = false;
        }

        void Roar()
        {
            nextRoar = Time.time + 26f;
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.9f, 0.7f, transform.position);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 2f, 2.5f, Moon);
            if (VoyageAttack.Current != null) VoyageAttack.Current.Reinforce(2);
        }

        IEnumerator Lunge(Transform t)
        {
            Vector3 dir = t.position - transform.position; dir.y = 0f;
            float length = Mathf.Min(9f, dir.magnitude);
            dir.Normalize();
            Face(dir);
            BossTelegraphs.Strip(transform.position, dir, length, 2.6f, 0.55f, Moon);
            yield return new WaitForSeconds(0.55f);
            Vector3 from = transform.position, to = from + dir * length;
            if (NavMesh.SamplePosition(to, out var hit, 2f, NavMesh.AllAreas)) to = hit.position;
            var agent = Enemy.Agent;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.35f)
            {
                Vector3 p = Vector3.Lerp(from, to, x) + Vector3.up * Mathf.Sin(x * Mathf.PI) * 1.4f;
                transform.position = p;
                yield return null;
            }
            if (agent != null && agent.enabled) agent.Warp(to);
            Impact(to, 3.4f, 1.3f, 3.5f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Slam()
        {
            const float R = 6.2f;
            Vector3 c = transform.position;
            BossTelegraphs.Circle(c, R, 1.0f, Moon);
            Enemy.Agent.isStopped = true;
            yield return new WaitForSeconds(1.0f);
            Enemy.Agent.isStopped = false;
            Impact(c, R, 1.2f, 4.5f);
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator Charge(Transform t)
        {
            Vector3 dir = t.position - transform.position; dir.y = 0f; dir.Normalize();
            float length = 14f;
            Face(dir);
            BossTelegraphs.Strip(transform.position, dir, length, 3.2f, 0.8f, new Color(1f, 0.5f, 0.4f));
            UIMessageEvent.Warn("He lowers his head — he's going to charge!");
            yield return new WaitForSeconds(0.8f);
            var agent = Enemy.Agent;
            float moved = 0f, speed = 16f;
            var hitOnce = new System.Collections.Generic.HashSet<Damageable>();
            while (moved < length)
            {
                float step = speed * Time.deltaTime;
                Vector3 next = transform.position + dir * step;
                if (!NavMesh.SamplePosition(next, out var h, 0.8f, NavMesh.AllAreas)) break;   // the rail stops him
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(dir * step); else transform.position = next;
                moved += step;
                if (VoyageAttack.Current != null && VoyageAttack.Current.Wreck != null) VoyageAttack.Current.Wreck.BreakNear(transform.position, 2.6f);
                foreach (var d in VoyageAttack.People(transform.position, 2.4f))
                    if (hitOnce.Add(d)) { var info = DamageInfo.Simple(Enemy.Definition.attackDamage * 1.5f, DamageType.Physical, gameObject); info.knockback = 5f; d.ApplyDamage(info); }
                yield return null;
            }
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.25f);
            yield return new WaitForSeconds(0.7f);
        }

        void Impact(Vector3 c, float r, float mult, float knock)
        {
            VFX.SpellVfx.Burst(c + Vector3.up * 0.2f, r * 0.6f, Moon);
            CombatFx.Burst(c + Vector3.up * 0.2f, r, Moon, 0.5f);
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 0.8f, 0.6f, c);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.35f);
            foreach (var d in VoyageAttack.People(c, r))
            {
                var info = DamageInfo.Simple(Enemy.Definition.attackDamage * mult, DamageType.Physical, gameObject);
                info.knockback = knock;
                d.ApplyDamage(info);
            }
            if (VoyageAttack.Current != null && VoyageAttack.Current.Wreck != null) VoyageAttack.Current.Wreck.BreakNear(c, r);
        }

        void Face(Vector3 dir) { dir.y = 0f; if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir); }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
