using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Pit
{
    /// <summary>
    /// A prisoner on the hero's floor, played out (the rest of the Pit stays data, <see cref="PitWorld"/>). An enemy
    /// underneath (<see cref="EnemyAI"/>): it fights when it attacks or is hurt; the rest of the time this runs its days.
    /// <list type="bullet">
    /// <item>Nobody knows a way out, so they get through the days: wander, stand, face a wall and scratch the tally.</item>
    /// <item>When the platform stops here they go to the rim and take from it a portion at a time until fed.</item>
    /// <item>The starving eat the dead; the neutral and the cruel pick up what's lying about.</item>
    /// <item>The cruel for fun (<see cref="PrisonerData.sadist"/>) go after a floor-mate now and then.</item>
    /// <item>Meeting the hero (<see cref="PrisonerData.reaction"/>): a word, nothing, keeping away, or an attack.</item>
    /// </list>
    /// Everything that matters lives in its <see cref="PrisonerData"/> (saved): health, hunger, poison, hands, alive.
    /// </summary>
    public class PitPrisoner : MonoBehaviour
    {
        public PrisonerData Data { get; private set; }
        PitManager m;
        EnemyAI ai;
        NavMeshAgent agent;
        Damageable body;
        EnemyDefinition ownDef;

        enum Doing { Idle, Walk, Wall, Platform, Corpse, Pickup, Torment, Away }
        Doing doing;
        float until, nextThink, nextTake, nextBark, nextTorment;
        PitPrisoner victim;
        PitBody food;
        FloorItemData pickup;

        public static readonly List<PitPrisoner> Present = new List<PitPrisoner>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Present.Clear();

        public static PitPrisoner Spawn(PitManager m, PrisonerData p, EnemyAI prefab, EnemyDefinition template, Vector3 pos, Transform parent, Transform staging)
        {
            var def = Instantiate(template);
            def.name = template.name;
            def.visualPrefab = PitLooks.Visual(p.look, out bool standIn);
            def.visualTint = standIn ? new Color(0.62f, 0.6f, 0.57f) : Color.white;   // the base people, greyed until the prisoners' own models
            def.displayName = p.id == PitWorld.CorvinId ? "Old Corvin Ash" : "Prisoner";
            var e = EnemyFactory.Spawn(prefab, def, pos, Random.Range(0f, 360f), parent, staging);
            e.Passive = p.reaction != (int)Reaction.Attacks || p.id == PitWorld.CorvinId;
            var pp = e.gameObject.AddComponent<PitPrisoner>();
            pp.Data = p; pp.m = m; pp.ai = e; pp.ownDef = def;
            pp.agent = e.GetComponent<NavMeshAgent>();
            pp.body = e.GetComponent<Damageable>();
            pp.body.Health.SetCurrent(pp.body.Health.Max * Mathf.Clamp(p.health, 0.05f, 1f));
            if (p.id == PitWorld.CorvinId) { e.Peaceful = true; pp.body.Invulnerable = true; }   // the quest giver never fights, never dies
            pp.body.Damaged += pp.OnHurt;
            pp.body.Died += pp.OnDied;
            pp.nextTorment = Time.time + Random.Range(15f, 40f);
            pp.nextThink = Time.time + Random.Range(0f, 1f);
            Present.Add(pp);
            return pp;
        }

        void OnDestroy()
        {
            Present.Remove(this);
            if (body != null) { body.Damaged -= OnHurt; body.Died -= OnDied; }
            if (ownDef != null) Destroy(ownDef);
        }

        void OnHurt(DamageResult r, DamageInfo info)
        {
            if (body.Health.Max > 0f) Data.health = body.Health.Current / body.Health.Max;
            if (Random.value < 0.3f) Say(Data.temper == 2 ? "You'll pay for that." : "Leave me be!");
        }

        void OnDied()
        {
            Data.alive = false;
            Data.health = 0f;
            Data.corpseMeat = m.World.Tuning.corpsePortions;
            // what they held falls where they fell
            foreach (var h in new[] { Data.mainHand, Data.offHand })
                if (!string.IsNullOrEmpty(h)) m.DropOnFloor(Data.floor, transform.position + Random.insideUnitSphere * 0.6f, new DishData { id = h, portions = 1f });
            Data.mainHand = ""; Data.offHand = "";
            m.StartCoroutine(BecomeBody());
        }

        /// <summary>The enemy's own loot body is no use here: no packs, no pockets. It becomes a body to eat from.</summary>
        System.Collections.IEnumerator BecomeBody()
        {
            yield return null;
            if (this == null) yield break;
            if (TryGetComponent(out Interaction.Corpse c)) Destroy(c);
            PitBody.Attach(gameObject, m, Data, 0f, m.World.Tuning.corpsePoison);
            m.PrisonerDied(this);
            enabled = false;
        }

        void Update()
        {
            if (ai == null || ai.IsDead || !Data.alive) return;
            if (ai.IsAggro) { doing = Doing.Idle; return; }   // a fight: the enemy underneath has it
            var hero = Hero.Current;
            Vector3 me = transform.position;
            float heroDist = hero != null && hero.IsAlive && !m.Aboard ? Vector3.Distance(hero.transform.position, me) : 99f;

            // meeting the hero
            if (heroDist < 3.2f && Time.time >= nextBark)
            {
                nextBark = Time.time + Random.Range(25f, 45f);
                switch ((Reaction)Data.reaction)
                {
                    case Reaction.Talks: Say(Pick(Data.id == PitWorld.CorvinId ? CorvinLines : TalkLines)); break;
                    case Reaction.Wary: Say(Pick(WaryLines)); break;
                    case Reaction.Attacks: Say(Pick(AttackLines)); break;
                    default: if (Data.look.StartsWith("pr_mad") && Random.value < 0.6f) Say(Pick(MadLines)); break;
                }
            }
            if ((Reaction)Data.reaction == Reaction.Wary && heroDist < 3.5f && doing != Doing.Away)
            {
                var away = me + (me - hero.transform.position).normalized * 4f;
                if (Go(away)) { doing = Doing.Away; until = Time.time + 3f; }
                return;
            }

            if (Time.time < nextThink) { Tick(); return; }
            nextThink = Time.time + 0.4f;

            // the platform is here: to the rim
            float want = Data.temper == 2 ? 0.88f : Data.temper == 1 ? 0.66f : 0.55f;
            if (doing != Doing.Platform && m.PlatformAt(Data.floor) && ((Data.satiety < want && m.World.FoodOnPlatform() > 0.5f) || (m.World.Grabbable(Data) >= 0 && Random.value < m.World.Tuning.grabChance[Mathf.Clamp(Data.temper, 0, 2)] * 0.1f)))
            {
                if (Go(m.RimSpot(Data.floor, me))) { doing = Doing.Platform; nextTake = Time.time + Random.Range(1f, 2.5f); return; }
            }
            // starving: the dead
            if (doing == Doing.Idle && Data.satiety < (Data.temper == 0 ? 0.03f : 0.2f))
            {
                food = m.BodyNear(Data.floor, me);
                if (food != null && Go(food.transform.position)) { doing = Doing.Corpse; until = Time.time + 12f; return; }
            }
            // something lying about
            if (doing == Doing.Idle && Data.temper >= 1 && string.IsNullOrEmpty(Data.offHand) && Random.value < 0.25f)
            {
                pickup = m.ItemNear(Data.floor, me, 7f);
                if (pickup != null && Go(m.FloorPoint(pickup))) { doing = Doing.Pickup; until = Time.time + 10f; return; }
            }
            // cruel for fun
            if (doing == Doing.Idle && Data.sadist && Time.time >= nextTorment)
            {
                nextTorment = Time.time + Random.Range(25f, 45f);
                victim = null;
                foreach (var o in Present) if (o != this && o.Data.alive && o.Data.floor == Data.floor && o.Data.id != PitWorld.CorvinId) { victim = o; break; }
                if (victim != null && Go(victim.transform.position)) { doing = Doing.Torment; until = Time.time + 10f; return; }
            }
            Tick();
        }

        /// <summary>The current errand, every frame.</summary>
        void Tick()
        {
            bool arrived = agent != null && agent.enabled && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.35f;
            switch (doing)
            {
                case Doing.Platform:
                    if (!m.PlatformAt(Data.floor)) { doing = Doing.Idle; break; }
                    if (arrived && Time.time >= nextTake)
                    {
                        nextTake = Time.time + 3.5f;
                        var took = m.World.PrisonerTakesOne(Data);
                        var grabbed = took == null ? m.World.PrisonerGrabs(Data, Random.value) : null;   // fed: then what else lies there
                        if (took == null && grabbed == null) { doing = Doing.Idle; break; }
                        m.ContentsChanged();
                        if (grabbed != null && PitItems.IsWeapon(grabbed.id)) Say("This is mine now.");
                        else if (Data.temper == 2 && Random.value < 0.3f) Say("Mine. All of it.");
                    }
                    break;
                case Doing.Corpse:
                    if (food == null || food.Meat <= 0.001f || Time.time > until) { doing = Doing.Idle; break; }
                    if (arrived) { food.EatenBy(Data, m.World.Tuning); doing = Doing.Idle; until = Time.time + 6f; }
                    break;
                case Doing.Pickup:
                    if (pickup == null || !m.World.Data.floorItems.Contains(pickup) || Time.time > until) { doing = Doing.Idle; break; }
                    if (arrived)
                    {
                        bool weapon = PitItems.IsWeapon(pickup.item.id);
                        if (weapon && string.IsNullOrEmpty(Data.mainHand)) Data.mainHand = pickup.item.id; else Data.offHand = pickup.item.id;
                        m.World.Data.floorItems.Remove(pickup);
                        m.FloorItemsChanged();
                        doing = Doing.Idle;
                    }
                    break;
                case Doing.Torment:
                    if (victim == null || !victim.Data.alive || Time.time > until) { doing = Doing.Idle; break; }
                    if (Vector3.Distance(transform.position, victim.transform.position) < 1.6f)
                    {
                        Face(victim.transform.position);
                        victim.TakeTorment(m.World.Tuning.tormentDamage);
                        if (Random.value < 0.5f) Say(Pick(TormentLines));
                        doing = Doing.Idle; until = Time.time + 5f;
                    }
                    else if (Time.frameCount % 20 == 0) Go(victim.transform.position);
                    break;
                case Doing.Away:
                    if (Time.time > until) doing = Doing.Idle;
                    break;
                case Doing.Wall:
                    if (arrived) Face(transform.position + (transform.position - m.FloorCenter(Data.floor)).normalized);
                    if (arrived && Random.value < Time.deltaTime * 0.4f) Audio.PitSounds.WallScratch(transform.position);   // another day on the tally
                    if (Time.time > until) doing = Doing.Idle;
                    break;
                case Doing.Walk:
                    if (arrived || Time.time > until) { doing = Doing.Idle; until = Time.time + Random.Range(3f, 9f); }
                    break;
                case Doing.Idle:
                    Audio.PitSounds.PrisonerIdle(transform.position);   // a cough now and then (it rations itself)
                    if (Time.time < until) break;
                    // the days: a few steps, the wall and its tally, or just standing
                    float r = Random.value;
                    if (r < 0.45f && Go(m.SpotOnFloor(Data.floor))) { doing = Doing.Walk; until = Time.time + 12f; }
                    else if (r < 0.7f && Go(m.WallSpot(Data.floor, transform.position))) { doing = Doing.Wall; until = Time.time + Random.Range(6f, 12f); }
                    else until = Time.time + Random.Range(4f, 10f);
                    break;
            }
        }

        /// <summary>Hurt by a floor-mate (not the hero: the enemy underneath stays as it was).</summary>
        public void TakeTorment(float share)
        {
            if (!Data.alive) return;
            body.Health.Drain(body.Health.Max * share);
            Data.health = body.Health.Max > 0f ? body.Health.Current / body.Health.Max : 0f;
            if (Random.value < 0.5f) Say("Leave me be!");
            if (body.Health.Current <= 0.01f) body.Kill();
        }

        bool Go(Vector3 to)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(to, out var hit, 2f, NavMesh.AllAreas)) return false;
            agent.isStopped = false;
            agent.speed = Data.temper == 2 ? 3.2f : 2.4f;
            return agent.SetDestination(hit.position);
        }

        void Face(Vector3 at)
        {
            var d = at - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.25f);
        }

        void Say(string line)
        {
            if (string.IsNullOrEmpty(line) || Hero.Current == null || Vector3.Distance(Hero.Current.transform.position, transform.position) > 9f) return;
            UIMessageEvent.Show("“" + line + "”", new Color(0.78f, 0.74f, 0.68f));
        }

        static string Pick(string[] a) => a[Random.Range(0, a.Length)];

        static readonly string[] TalkLines =
        {
            "Eat when it comes. Don't stand there being polite.",
            "Scratch the days on the wall. It keeps you a person.",
            "The slab doesn't wait for you. Nothing down here does.",   // (2026-11-07: the gas is a surprise)
            "Below forty they don't share. Below sixty they don't ask.",
            "Don't eat what smells wrong. Everything smells wrong. Eat anyway, a little.",
        };
        static readonly string[] CorvinLines =
        {
            "So they threw you down too. Sit. Breathe.",
            "Nobody gets out of here. That's what they say.",
            "There's something at the bottom. Someone, maybe.",
        };
        static readonly string[] WaryLines = { "Stay back.", "Don't come any closer.", "I've got nothing. Nothing!" };
        static readonly string[] AttackLines = { "Yours is mine now.", "You look well fed. For now.", "Nobody's watching down here." };
        static readonly string[] MadLines =
        {
            "The chains sing at night. Can you hear them?",
            "Seventy-two, seventy-three... no. Start again.",
            "It goes down. It always goes down. Why does it go down?",
        };
        static readonly string[] TormentLines = { "Squeal for me.", "Nobody's coming for you.", "That's for looking at me." };
    }
}
