using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Vaelor at the hero's side (Chapter IX: the assault at Ashvale and the flight home). He keeps a few steps behind,
    /// throws fire at whatever is after the hero, and now and then bursts a geyser under a knot of them. His mana is low
    /// (it's why they walk), so it's bolts more than wonders. He can't die: he goes down, and a few seconds later he's
    /// up again. Stand-in: Chapter I's Aldric model.
    /// </summary>
    public class VaelorCompanion : MonoBehaviour
    {
        public const float BoltDamage = 95f, BoltEvery = 1.3f, Sight = 16f, GeyserDamage = 260f, GeyserEvery = 11f, DownSeconds = 5f;
        /// <summary>Further from the hero than this, he leaves the fight and catches up (shooting on the way).</summary>
        public const float Leash = 5f;
        /// <summary>Further than this, he folds to the hero's side.</summary>
        public const float CatchUp = 12f;
        public static VaelorCompanion Current { get; private set; }
        static readonly Color Fire = new Color(1f, 0.5f, 0.15f);

        NavMeshAgent agent;
        Damageable body;
        Damageable target;
        float nextThink, nextBolt, nextGeyser, downUntil, nextBark;
        bool down;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>Bring him out beside the hero (or move him there if he's already about). <paramref name="ownParent"/>:
        /// only one under this parent counts as about (a dungeon floor's props are destroyed at the frame's end, with the
        /// Vaelor of the floor just left among them).</summary>
        public static VaelorCompanion Join(NpcDefinition def, Transform parent, bool ownParent = false)
        {
            var hero = Hero.Current;
            if (def == null || hero == null) return null;
            Vector3 at = hero.transform.position - hero.transform.forward * 1.6f;
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            if (Current != null && (!ownParent || Current.transform.IsChildOf(parent))) { Current.Warp(at); return Current; }
            var npc = NpcSpawner.Spawn(def, parent, at, false);
            return npc != null ? npc.gameObject.AddComponent<VaelorCompanion>() : null;
        }

        void Awake()
        {
            Current = this;
            agent = GetComponent<NavMeshAgent>();
            body = GetComponent<Damageable>() ?? gameObject.AddComponent<Damageable>();
            body.Configure(1400f, 6f, 10f, null, CreatureTag.None);
            body.Friendly = true;
            body.HealthFloor = 1f;
            var brain = GetComponent<NpcBrain>();
            if (brain != null) { brain.Direct(true); brain.BusyMessage = "Not now — keep moving!"; }
            if (agent != null) { agent.enabled = true; agent.stoppingDistance = 1.5f; agent.speed = 4.4f; }
            nextGeyser = Time.time + 6f;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>He's beside the hero again, out of thin air: from afar it's his own fold (the air shut where he stood
        /// and opened here; the user, 2026-11-26: "when Vaelor teleports next to me there must be an effect").</summary>
        public void Warp(Vector3 at)
        {
            Vector3 from = transform.position;
            if ((at - from).sqrMagnitude > 9f)
            {
                VFX.SpellLooks.FoldAir(from, at);
                Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.7f, 0.7f, at);
            }
            transform.position = at;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(at);
        }

        /// <summary>Hurt by fire (a battle mage's fireball, a burning house): the army never aims at him.</summary>
        public void Hurt(float amount)
        {
            if (down) return;
            body.ApplyDamage(DamageInfo.Simple(amount, DamageType.Fire, null));
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (Cinematics.Cutscene.Active) { agent.ResetPath(); return; }
            // down, and up again
            if (!down && body.Health.Current <= body.HealthFloor + 0.5f)
            {
                down = true; downUntil = Time.time + DownSeconds; agent.ResetPath();
                UIMessageEvent.Show("Vaelor goes down on one knee...", new Color(0.85f, 0.75f, 1f));
            }
            if (down)
            {
                if (Time.time < downUntil) return;
                down = false; body.Heal(body.Health.Max * 0.5f);
                UIMessageEvent.Show("Vaelor: “...I'm up. Keep going.”", new Color(0.85f, 0.75f, 1f));
            }
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.3f;
                if (target == null || !target.IsAlive) target = PickTarget(hero);
            }
            float toHero = Vector3.Distance(transform.position, hero.transform.position);
            // as quick as the hero, a little quicker when behind (the user, 2026-11-26: "he's so slow he falls behind at
            // once and I don't see him again in the flight")
            var heroAgent = hero.Movement != null ? hero.Movement.Agent : null;
            float heroSpeed = heroAgent != null ? Mathf.Max(heroAgent.speed, heroAgent.velocity.magnitude) : 4.4f;
            agent.speed = Mathf.Max(4.4f, heroSpeed * (toHero > Leash ? 1.25f : 1.05f));
            agent.acceleration = 20f;
            if (toHero > CatchUp && NavMesh.SamplePosition(hero.transform.position - hero.transform.forward * 1.6f, out var near, 3f, NavMesh.AllAreas)) { Warp(near.position); return; }
            // he runs with the hero (the user, 2026-11-26): never further than a few steps behind, fighting as he goes
            bool keepUp = toHero > Leash;
            if (keepUp) agent.SetDestination(hero.transform.position - hero.transform.forward * 1.5f);
            if (target != null && target.IsAlive)
            {
                Vector3 to = target.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (!keepUp) { if (d > Sight * 0.8f && toHero < Leash * 0.6f) agent.SetDestination(target.transform.position); else agent.ResetPath(); }
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
                if (d <= Sight && Time.time >= nextGeyser) { nextGeyser = Time.time + GeyserEvery; Geyser(target.transform.position, hero); return; }
                if (d <= Sight && Time.time >= nextBolt)
                {
                    nextBolt = Time.time + BoltEvery;
                    VFX.SpellVfx.Bolt(transform.position + Vector3.up * 1.4f, target.transform.position + Vector3.up * 1.1f, Fire, true);
                    VFX.SpellVfx.Impact(target.transform.position + Vector3.up, DamageType.Fire, 0.8f);
                    target.ApplyDamage(DamageInfo.Simple(BoltDamage, DamageType.Fire, hero.gameObject));   // his kills are the hero's to claim
                }
                return;
            }
            // follow, a few steps behind
            if (toHero > 2.8f) agent.SetDestination(hero.transform.position - hero.transform.forward * 1.5f);
            else agent.ResetPath();
        }

        /// <summary>A geyser under the thickest knot of them near the target: everyone of theirs inside burns.</summary>
        void Geyser(Vector3 at, Hero hero)
        {
            BossTelegraphs.Circle(at, 2.6f, 0.8f, Fire);
            BurningHouse.FireballAt(at);   // his geyser of fire lights a house it bursts against
            VFX.SpellVfx.Burst(at + Vector3.up * 0.2f, 2.6f, Fire);
            VFX.SpellVfx.Explosion(at + Vector3.up * 0.3f, 2.6f);
            foreach (var e in EnemyAI.All.ToArray())
                if (e != null && !e.IsDead && (e.transform.position - at).sqrMagnitude <= 2.6f * 2.6f)
                    e.Damageable.ApplyDamage(DamageInfo.Simple(GeyserDamage, DamageType.Fire, hero.gameObject));
            if (Time.time >= nextBark && Random.value < 0.4f) { nextBark = Time.time + 14f; UIMessageEvent.Show("Vaelor: “" + World.HeroPronouns.Fill(Lines[Random.Range(0, Lines.Length)]) + "”", new Color(0.85f, 0.75f, 1f)); }
        }

        /// <summary>Whatever is fighting the hero, nearest to Vaelor first (never the peaceful).</summary>
        Damageable PickTarget(Hero hero)
        {
            Damageable best = null; float bd = float.MaxValue;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || e.Peaceful || !e.IsAggro) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < Sight * Sight * 1.5f && d < bd) { bd = d; best = e.Damageable; }
            }
            return best;
        }

        static readonly string[] Lines = { "Down they go.", "Keep moving, I've got your back.", "Not bad — for a farm {boy}.", "Mind the archers!" };
    }
}
