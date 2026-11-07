using System.Collections;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Pit
{
    /// <summary>
    /// Prisoners with ropes, seen by day (2026-11-07, the user): now and then one on his floor goes to the hole's edge,
    /// hooks the rope over the rim above and climbs out of sight (the hungry, after the food), or one of the cruel goes down
    /// a floor to hunt; and now and then one of the cruel comes down a rope from the floor above onto his, for him. The
    /// night does the same out of sight (<see cref="PitWorld"/>'s ropes).
    /// </summary>
    public partial class PitManager
    {
        float nextRopeMove;
        bool ropeMoving;

        void PrisonerRopesTick()
        {
            if (World == null || Hero.Current == null || !Hero.Current.IsAlive || Aboard || ropeMoving || UI.DialogueWindow.IsOpen) return;
            int f = HeroFloor;
            if (f < 1 || f >= World.Bottom || spawnedFloor != f) return;
            if (nextRopeMove == 0f) { nextRopeMove = Time.time + Random.Range(60f, 120f); return; }
            if (Time.time < nextRopeMove) return;
            nextRopeMove = Time.time + Random.Range(90f, 180f);

            // one of his floor-mates leaves by rope
            foreach (var pp in PitPrisoner.Present)
            {
                if (pp == null || pp.Data == null || !pp.Data.alive || !pp.Data.rope || pp.Data.floor != f || pp.Talking || pp.Hostile) continue;
                if (pp.Data.id == PitWorld.CorvinId) continue;
                bool up = pp.Data.satiety < PitWorld.HungryForRope && f > 1;
                bool down = !up && pp.Data.temper == 2 && f < World.Tuning.floors && Random.value < 0.4f;
                if (!up && !down) continue;
                StartCoroutine(PrisonerClimbs(pp, up));
                return;
            }
            // or a cruel one comes down from above, for him
            if (f > 1 && Random.value < 0.35f)
                foreach (var p in World.Data.prisoners)
                    if (p.alive && p.rope && p.floor == f - 1 && p.temper == 2 && p.id != PitWorld.CorvinId)
                    {
                        StartCoroutine(PrisonerComesDown(p));
                        return;
                    }
        }

        /// <summary>A rope hanging at a rim (room space) from <paramref name="topFloor"/> down to the next floor.</summary>
        GameObject HangRope(int topFloor, Vector3 edge, Vector3 outward)
        {
            if (!rooms.TryGetValue(topFloor, out var room)) return null;
            float yaw = Quaternion.LookRotation(-outward).eulerAngles.y;
            var root = new GameObject("Prisoner Rope").transform;
            root.SetParent(room.transform, false);
            var hook = PitKit.Put(root, "PK_Grapple", edge, yaw);
            var rope = PitKit.Put(root, "PK_RopeHang", edge - outward * 0.12f + Vector3.up * 0.1f, yaw);
            return root.gameObject;
        }

        IEnumerator PrisonerClimbs(PitPrisoner pp, bool up)
        {
            ropeMoving = true;
            var p = pp.Data; int from = p.floor, to = up ? from - 1 : from + 1;
            var c = FloorCenter(from);
            EdgeNear(pp.transform.position - c, out var edge, out var outward);
            var agent = pp.GetComponent<NavMeshAgent>();
            var ai = pp.GetComponent<EnemyAI>();
            Vector3 stand = c + edge + outward * 0.75f;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.SetDestination(stand);
            for (float t = 0f; t < 8f && pp != null && p.alive; t += Time.deltaTime)
            {
                var d = pp.transform.position - stand; d.y = 0f;
                if (d.magnitude < 0.6f || pp.Hostile) break;
                yield return null;
            }
            if (pp == null || !p.alive || pp.Hostile) { ropeMoving = false; yield break; }
            var anim = pp.GetComponentInChildren<Animator>();
            AnimCue.Fire(anim, "Attack", null);   // the throw
            pp.Bark(up ? "Up. There's food up there." : "Let's see who's soft down there.");
            yield return new WaitForSeconds(0.6f);
            var hanging = HangRope(up ? to : from, edge, outward);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, 1.3f, FloorCenter(up ? to : from) + edge);
            UIMessageEvent.Show(up ? "A prisoner hooks a rope over the rim above and climbs out of sight." : "A prisoner hooks a rope over the edge and lowers himself into the dark below.", new Color(0.8f, 0.75f, 0.65f));
            if (agent != null) agent.enabled = false;
            if (ai != null) ai.enabled = false;
            var t0 = pp.transform;
            Vector3 a = t0.position;
            Vector3 b = (up ? FloorCenter(to) : FloorCenter(to) + Vector3.up * 0.6f) + edge - outward * 0.35f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / (ClimbSeconds * (up ? 1.25f : 1f)))
            {
                if (pp == null) break;
                t0.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, x));
                yield return null;
            }
            // gone to the other floor, rope and all
            p.floor = to;
            if (pp != null) Destroy(pp.gameObject);
            yield return new WaitForSeconds(1f);
            if (hanging != null) Destroy(hanging);
            ropeMoving = false;
        }

        IEnumerator PrisonerComesDown(PrisonerData p)
        {
            ropeMoving = true;
            int below = HeroFloor, above = below - 1;
            var c = FloorCenter(below);
            // the rim nearest him, so he sees it
            EdgeNear(Hero.Current.transform.position - c, out var edge, out var outward);
            var hanging = HangRope(above, edge, outward);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.7f, 1.3f, FloorCenter(above) + edge);
            UIMessageEvent.Warn("A rope drops from the floor above — someone's coming down!");
            yield return new WaitForSeconds(1.2f);
            if (enemyPrefab == null || prisonerDef == null || HeroFloor != below) { if (hanging != null) Destroy(hanging); ropeMoving = false; yield break; }
            p.floor = below;
            var def = killerDef != null ? killerDef : prisonerDef;
            Vector3 top = FloorCenter(above) + edge - outward * 0.35f, bottom = c + edge - outward * 0.35f + Vector3.up * 0.6f;
            var pp = PitPrisoner.Spawn(this, p, enemyPrefab, def, c + edge + outward * 0.9f, actors, staging);
            var agent = pp != null ? pp.GetComponent<NavMeshAgent>() : null;
            var ai = pp != null ? pp.GetComponent<EnemyAI>() : null;
            if (pp != null)
            {
                if (agent != null) agent.enabled = false;
                if (ai != null) ai.enabled = false;
                for (float x = 0f; x < 1f; x += Time.deltaTime / ClimbSeconds)
                {
                    if (pp == null) break;
                    pp.transform.position = Vector3.Lerp(top, bottom, Mathf.SmoothStep(0f, 1f, x));
                    yield return null;
                }
                if (pp != null)
                {
                    Vector3 land = c + edge + outward * 0.9f;
                    pp.transform.position = land;
                    if (agent != null) { agent.enabled = true; if (NavMesh.SamplePosition(land, out var hit, 2f, NavMesh.AllAreas)) agent.Warp(hit.position); }
                    if (ai != null) { ai.enabled = true; ai.Passive = false; }   // here for him
                    pp.Bark("There you are.");
                    Audio.PitSounds.Hop(land);
                }
            }
            yield return new WaitForSeconds(1f);
            if (hanging != null) Destroy(hanging);   // he flicks it loose after him
            ropeMoving = false;
        }
    }
}
