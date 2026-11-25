using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The great ghost of the Still Hall (hold floor 8): the Chaplain, three times the size of a man, drifting his
    /// rounds through the cargo with a lantern of cold fire and a crozier of bone. Nothing hurts him but a holy bomb
    /// under his feet — five, and he comes apart. Each one makes him faster and sharper-eyed (phases). If he sees you
    /// he comes straight at you and that's the end. The Chaplain's Rosary lies on the dais where he rests.
    /// </summary>
    public class GreatGhost : MonoBehaviour
    {
        public static GreatGhost Current { get; private set; }
        public const int HitsToKill = 5;
        public const string KilledFlag = "c4_great_ghost_dead", HitsKey = "c4_great_ghost_hits";

        public bool Dead { get; private set; }
        public int Hits { get; private set; }
        public float Awareness { get; private set; }

        NavMeshAgent agent;
        Vector3[] rounds;
        int leg;
        float wait, lastSeen = -99f, bob, restUntil;
        bool charging;
        Transform visual;
        Light lamp;
        UI.BossBar bar;

        public static GreatGhost Spawn(FloorLayout L, Transform parent)
        {
            var s = World.GameSession.Current;
            if (s != null && s.Flags.Has(KilledFlag)) return null;
            var go = new GameObject("The Chaplain");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GreatGhost>();
            g.rounds = new Vector3[StillHall.Rounds.Length];
            for (int i = 0; i < g.rounds.Length; i++) { var p = L.CellToWorld(StillHall.Rounds[i]); g.rounds[i] = NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : p; }
            go.transform.position = g.rounds[0];
            g.agent = go.AddComponent<NavMeshAgent>();
            g.agent.radius = 0.9f; g.agent.height = 4f; g.agent.speed = 1.3f; g.agent.angularSpeed = 120f; g.agent.acceleration = 4f;
            g.agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            g.Hits = s != null ? s.Flags.Number(HitsKey, 0) : 0;
            g.Build();
            Current = g;
            return g;
        }

        void OnDestroy() { if (Current == this) Current = null; UI.BossBar.ScriptedOn = false; }

        void Build()
        {
            var vis = CreatureVisual.Build(CreatureKind.Ghost, transform, new Color(0.75f, 0.9f, 0.95f), Resources.Load<GameObject>("Creatures/GreatGhost") != null ? 1f : 3.2f, "GreatGhost");
            visual = vis.transform;
            foreach (var r in vis.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bool modelled = Resources.Load<GameObject>("Creatures/GreatGhost") != null;
            if (!modelled)
            {
                // the crozier and the cold lantern (primitives when the Blender model is missing)
                PropFactory.Primitive(PrimitiveType.Cylinder, "Crozier", transform, new Vector3(1.4f, 2.6f, 0.6f), new Vector3(0.12f, 2.6f, 0.12f), new Color(0.85f, 0.82f, 0.7f));
                PropFactory.Primitive(PrimitiveType.Sphere, "Crook", transform, new Vector3(1.4f, 5.3f, 0.6f), Vector3.one * 0.5f, new Color(0.85f, 0.82f, 0.7f));
                var lanternGlass = PropFactory.Primitive(PrimitiveType.Cube, "Cold Lantern", transform, new Vector3(-1.5f, 3.2f, 0.9f), new Vector3(0.5f, 0.7f, 0.5f), Color.white);
                var m = new Material(Core.ShaderLibrary.Unlit); m.SetColor("_BaseColor", new Color(0.55f, 0.85f, 1f));
                var lr = lanternGlass.GetComponent<Renderer>(); lr.SetPropertyBlock(null); lr.sharedMaterial = m;
            }
            lamp = new GameObject("Cold Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false); lamp.transform.localPosition = modelled ? new Vector3(0f, 2.0f, -0.4f) : new Vector3(-1.5f, 3.2f, 0.9f);
            lamp.type = LightType.Point; lamp.color = new Color(0.5f, 0.8f, 1f); lamp.intensity = 2.4f; lamp.range = 12f; lamp.shadows = LightShadows.None;
            // the game-wide bar over every monster (2026-11-25): his life is the holy bombs he can still take
            float top = 4f;
            foreach (var r in vis.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
            UI.EnemyHealthBars.TrackScripted(this, "The Chaplain", () => transform.position + Vector3.up * (top + 0.4f),
                () => HitsToKill - Hits, () => HitsToKill, () => !Dead);
            Phase();
        }

        float Sight => 9f + Hits * 2.2f;
        float Speed => 1.3f + Hits * 0.35f;

        void Phase()
        {
            agent.speed = Speed;
            if (lamp != null) lamp.range = 10f + Hits * 2f;
            UI.BossBar.ScriptedOn = true;
            UI.BossBar.ScriptedValue = 1f - Hits / (float)HitsToKill;
            UI.BossBar.ScriptedLabel = "The Chaplain  ·  holy bombs " + Hits + "/" + HitsToKill + (Hits >= 3 ? "  ·  he is quick now" : "");
        }

        void Update()
        {
            if (Dead) return;
            bob += Time.deltaTime;
            if (visual != null) visual.localPosition = Vector3.up * (0.6f + Mathf.Sin(bob * 1.1f) * 0.3f);
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) { Rounds(); return; }
            if (charging)
            {
                agent.SetDestination(hero.transform.position);
                Vector3 d = hero.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < 2.6f)
                {
                    // caught: there's no fighting this
                    charging = false;
                    AudioDirector.Play(SfxKind.Wail, 1f, 0.5f, transform.position);
                    var mind = hero.GetComponent<HeroSanity>();
                    if (mind != null) mind.Set(0f);
                    hero.Damageable.Invulnerable = false;
                    hero.Damageable.Kill();
                    UIMessageEvent.Warn("The Chaplain's lantern swings up into your face. The cold goes into you and doesn't stop.");
                }
                return;
            }
            Vector3 to = hero.transform.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool sees = Stealth.Hidden == null && dist < Sight * (0.6f + 0.6f * Stealth.Visibility(hero)) && (dist < 3f || Vector3.Angle(transform.forward, to) < 70f)
                        && CombatQuery.HasLineOfSight(transform.position + Vector3.up * 2f, hero.transform.position + Vector3.up * 1f, Layers.WallMask);
            if (sees) { Awareness = Mathf.Min(1f, Awareness + Time.deltaTime * (0.7f + Hits * 0.25f)); lastSeen = Time.time; }
            else Awareness = Mathf.Max(0f, Awareness - Time.deltaTime * 0.4f);
            if (Awareness > Stealth.Awareness) Stealth.Awareness = Awareness;
            if (Awareness >= 1f)
            {
                charging = true;
                agent.speed = 7f;
                Stealth.Chasers++;
                AudioDirector.Play(SfxKind.BossRoar, 0.8f, 1.4f, transform.position);
                UIMessageEvent.Warn("He has seen you. RUN.");
                return;
            }
            // his light is a warning: standing in it wears at your mind, and once that's gone it starts on your body
            // (2026-10-31: about ten seconds from full HP to dead, time to get out of it)
            if (dist < lamp.range * 0.6f)
            {
                var mind = hero.GetComponent<HeroSanity>();
                if (mind != null) mind.Drain(0.8f);
                if (mind != null && mind.Broken)
                {
                    hero.Damageable.Suffer(hero.Damageable.Health.Max * LightKillPerSecond * Time.deltaTime, false);   // (it dies of it now; it used to stand at 0 HP)
                    if (Time.time >= nextColdWarn) { nextColdWarn = Time.time + 4f; UIMessageEvent.Warn("The cold of his light goes into you. Get out of it!"); AudioDirector.Play(SfxKind.HurtHero, 0.6f, 0.7f); }
                }
            }
            Rounds();
        }

        /// <summary>Share of max HP his light takes each second once your sanity is gone.</summary>
        public const float LightKillPerSecond = 0.1f;
        float nextColdWarn;

        /// <summary>Something woke him (the rosary lifted off his dais): he knows where you are and comes for you.</summary>
        public void Charge()
        {
            if (Dead || charging) return;
            Awareness = 1f;
            Stealth.Awareness = 1f;
            charging = true;
            agent.speed = 7f;
            Stealth.Chasers++;
            restUntil = 0f;
            AudioDirector.Play(SfxKind.BossRoar, 0.8f, 1.4f, transform.position);
            UIMessageEvent.Warn("The Chaplain turns. He knows. RUN.");
        }

        void Rounds()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            if (Time.time < restUntil) return;
            if (!agent.hasPath || (!agent.pathPending && agent.remainingDistance < 1.2f))
            {
                if (wait > 0f) { wait -= Time.deltaTime; return; }
                leg = (leg + 1) % rounds.Length;
                agent.SetDestination(rounds[leg]);
                wait = leg == 0 ? 5f : Random.Range(1.5f, 3.5f);   // a long rest on the dais each round
            }
        }

        /// <summary>A holy bomb went off under him.</summary>
        public void Hit()
        {
            if (Dead) return;
            Hits++;
            var s = World.GameSession.Current;
            if (s != null) s.Flags.SetNumber(HitsKey, Hits);
            charging = false;
            Awareness = 0f;
            AudioDirector.Play(SfxKind.Wail, 1f, 0.6f, transform.position);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.5f);
            if (Hits >= HitsToKill) { StartCoroutine(Die()); return; }
            Phase();
            // reels for a moment, then goes on — quicker, and looking harder
            restUntil = Time.time + 2.5f;
            UIMessageEvent.Show("The salt-light tears through him. He reels... and gathers himself, " + (Hits == 1 ? "and his rounds quicken." : Hits == 2 ? "his lantern burning brighter." : Hits == 3 ? "fast now, searching." : "furious — one more."), new Color(0.85f, 1f, 0.95f));
        }

        IEnumerator Die()
        {
            Dead = true;
            UI.BossBar.ScriptedOn = false;
            if (agent != null) agent.enabled = false;
            Stealth.Chasers = 0;
            World.GameSession.Mark(KilledFlag);
            UIMessageEvent.Show("The Chaplain comes apart in a storm of white salt and lantern-light. The hall is still — truly still.", new Color(0.9f, 1f, 0.95f));
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = Vector3.one * 3.2f * (1f + t * 0.6f) * (1f - t / 2.5f);
                transform.position += Vector3.up * Time.deltaTime * 1.2f;
                if (lamp != null) lamp.intensity = 6f * (1f - t / 2.5f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>The dais at the far end of the Still Hall, and the rosary on it: takeable any time, but while the Chaplain
    /// walks, lifting it sends him straight at you.</summary>
    public class RelicPedestal : MonoBehaviour, IInteractable
    {
        public string relicId, takenFlag, guardedBy;
        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var s = World.GameSession.Current;
            if (hero == null || s == null) return;
            if (s.Flags.Has(takenFlag)) { UIMessageEvent.Show("Nothing here now but dust.", new Color(0.8f, 0.8f, 0.75f)); return; }
            // still guarded: you can take it (2026-10-31), but he knows the moment it leaves his dais
            bool wakes = !string.IsNullOrEmpty(guardedBy) && !s.Flags.Has(guardedBy) && GreatGhost.Current != null && !GreatGhost.Current.Dead;
            if (!Services.TryGet(out GameDatabase db)) return;
            var d = db.FindItem(relicId);
            var inv = hero.GetComponent<HeroInventory>();
            if (d == null || inv == null) return;
            if (inv.Bag.Add(new ItemInstance(d, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full."); return; }
            s.Flags.Set(takenFlag, true);
            foreach (Transform c in transform) if (c.name == "Relic") c.gameObject.SetActive(false);
            AudioDirector.Play(SfxKind.QuestDone, 0.8f, 1f, transform.position);
            UIMessageEvent.Show("You take the " + d.displayName + ". It is cold, and heavier than it looks.", new Color(0.95f, 0.9f, 0.75f));
            if (wakes) GreatGhost.Current.Charge();
        }

        public static RelicPedestal Make(Transform parent, Vector3 at, string relicId, string takenFlag, string guardedBy, Color glow)
        {
            var root = PropFactory.InteractableRoot("Pedestal", parent, at, new Vector3(1.4f, 1.4f, 1.4f));
            if (World.PropModels.Local("Galleon/GL_RelicPedestal", root.transform) == null)   // dais, column and top (Blender)
            {
                PropFactory.Primitive(PrimitiveType.Cylinder, "Dais", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(3.6f, 0.15f, 3.6f), new Color(0.2f, 0.16f, 0.12f));
                PropFactory.Primitive(PrimitiveType.Cylinder, "Column", root.transform, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 0.45f, 0.5f), new Color(0.3f, 0.26f, 0.22f));
                PropFactory.Primitive(PrimitiveType.Cube, "Top", root.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.7f, 0.06f, 0.7f), new Color(0.3f, 0.26f, 0.22f));
            }
            var s = World.GameSession.Current;
            if (s == null || !s.Flags.Has(takenFlag))
            {
                // the relic drawn as its own icon over the pedestal's top
                var relic = new GameObject("Relic").transform; relic.SetParent(root.transform, false); relic.localPosition = new Vector3(0f, 0.45f, 0f);
                if (Services.TryGet(out GameDatabase rdb) && rdb.FindItem(relicId) is ItemDefinition rdef && rdef.Icon != null)
                    relic.gameObject.AddComponent<ChartFindMarker>().Show(rdef.Icon, Color.Lerp(glow, Color.white, 0.3f), new Color(glow.r, glow.g, glow.b, 0.5f));
                var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(relic, false); l.transform.localPosition = Vector3.up * 1.1f;
                l.type = LightType.Point; l.color = glow; l.intensity = 1.3f; l.range = 4f; l.shadows = LightShadows.None;
            }
            var p = root.AddComponent<RelicPedestal>();
            p.relicId = relicId; p.takenFlag = takenFlag; p.guardedBy = guardedBy;
            return p;
        }
    }
}
