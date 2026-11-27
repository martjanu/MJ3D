using System.Collections;
using System.Collections.Generic;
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
    /// Ezra's three lessons at the homestead (Chapter IX; the user, 2026-11-27: "Nyx and Ezra must give trainings too",
    /// three each). Out on the open ground past the gate, where he walks with the hero first. No one dies: the hero
    /// can't drop below 1 health, and a failed lesson simply starts again.
    /// <list type="bullet">
    /// <item><b>The sabre:</b> a duel with Ezra himself, down to half his health.</item>
    /// <item><b>The knife drill:</b> he throws knives for <see cref="DrillSeconds"/>; more than <see cref="DrillHits"/>
    /// of them landing and it's over. (They count, they don't wound.)</item>
    /// <item><b>Boarding:</b> hold the ring against a crew (Vaelor's shades) until <see cref="BoardingDown"/> of them are
    /// down, inside <see cref="BoardingSeconds"/>.</item>
    /// </list>
    /// </summary>
    public class EzraLessons : MonoBehaviour
    {
        public const float DrillSeconds = 40f, BoardingSeconds = 90f, BoardingRadius = 7f, WalkJoin = 9f;
        public const int DrillHits = 5, BoardingDown = 12, BoardingAtOnce = 3;
        /// <summary>His ground: open grass past the gate, south of the road.</summary>
        public static readonly Vector3 Ground = new Vector3(18f, 0f, -26f);
        public static EzraLessons Current { get; private set; }
        public static bool Running => Current != null && Current.running;
        static readonly Color Steel = new Color(0.8f, 0.85f, 0.9f), Say = new Color(0.95f, 0.8f, 0.6f);

        bool running;
        readonly List<EnemyAI> spawned = new List<EnemyAI>();
        Transform staging;
        Vector3? endedAt;

        void Awake()
        {
            Current = this;
            var st = new GameObject("Ezra's Staging"); st.SetActive(false); st.transform.SetParent(transform, false);
            staging = st.transform;
        }

        void OnDestroy() { if (Current == this) Current = null; Release(); }

        public void Sabre() { var hb = HomeBase.Current; if (hb != null && Free(hb.EzraDuelDef)) StartCoroutine(RunSabre(Hero.Current)); }
        public void Knives() { var hb = HomeBase.Current; if (hb != null && Free(hb.EzraKnivesDef)) StartCoroutine(RunKnives(Hero.Current)); }
        public void Boarding() { var hb = HomeBase.Current; if (hb != null && Free(hb.IllusionDef)) StartCoroutine(RunBoarding(Hero.Current)); }

        bool Free(EnemyDefinition def) => !running && !VaelorLessons.Running && !NyxLessons.Running && def != null && Hero.Current != null;

        static void Passed(string flag) { var hb = HomeBase.Current; if (hb != null) hb.Passed(flag); }

        /// <summary>Ezra walks out to his ground and the lesson waits for the hero there. Out: where Ezra stands.</summary>
        IEnumerator WalkOut(Hero hero, string line, System.Action<Vector3> at)
        {
            var hb = HomeBase.Current;
            Vector3 c = Ground;
            if (NavMesh.SamplePosition(c, out var cg, 3f, NavMesh.AllAreas)) c = cg.position;
            Vector3 his = c + new Vector3(0f, 0f, 5f);
            if (NavMesh.SamplePosition(his, out var hg, 3f, NavMesh.AllAreas)) his = hg.position;
            var npc = hb.Ezra;
            if (npc == null) { at(his); yield break; }
            npc.Direct(true);
            Brisk(npc);
            if (npc.Agent != null && npc.Agent.isOnNavMesh) npc.Agent.SetDestination(his);
            UIMessageEvent.Show("Ezra: “" + line + "”", Say);
            float giveUp = Time.time + 90f;
            while (true)
            {
                bool there = npc.Agent == null || !npc.Agent.isOnNavMesh || (!npc.Agent.pathPending && npc.Agent.remainingDistance < 0.6f);
                Vector3 hd = hero.transform.position - c; hd.y = 0f;
                if (there && hd.magnitude < WalkJoin) break;
                if (Time.time > giveUp) { UIMessageEvent.Show("Ezra: “Lost your nerve? Another time.”", Say); WalkBack(npc); at(Vector3.positiveInfinity); yield break; }
                yield return null;
            }
            at(npc.transform.position);
        }

        IEnumerator RunSabre(Hero hero)
        {
            running = true;
            Vector3 his = Vector3.zero;
            yield return WalkOut(hero, "Sabres. Out past the gate, I'm not bleeding on your floor.", p => his = p);
            if (float.IsInfinity(his.x)) { running = false; yield break; }
            var hb = HomeBase.Current;
            hb.Ezra.gameObject.SetActive(false);
            Hold(hero, true);
            var e = Spawn(hb.EzraDuelDef, his, Yaw(his, hero.transform.position));
            if (e == null) { Finish(hero, false); yield break; }
            e.Damageable.HealthFloor = e.Damageable.Health.Max * 0.5f;
            UIMessageEvent.Show("Ezra: “Half of me and you've won. I parry, I riposte — wait for the opening.”", Say);
            while (true)
            {
                float hp = e.Damageable.Health.Current, half = e.Damageable.Health.Max * 0.5f;
                Bar(true, Mathf.Clamp01((hp - half) / half), "The sabre  ·  Ezra");
                if (hp <= half + 0.5f) break;
                if (hero.Damageable.Health.Current <= 1.5f) { UIMessageEvent.Warn("Ezra: “And you're cut to ribbons. Up. Again.”"); endedAt = e.transform.position; Finish(hero, false); yield break; }
                yield return null;
            }
            endedAt = e.transform.position;
            Finish(hero, true);
            UIMessageEvent.Show("Ezra: “...Ha! All right, I yield. Where did a farm hand learn that?”", Say);
            Passed(HomecomingStory.TrainedEzraDuel);
        }

        IEnumerator RunKnives(Hero hero)
        {
            running = true;
            Vector3 his = Vector3.zero;
            yield return WalkOut(hero, "Knives. I throw, you don't get hit. Simple. Out past the gate.", p => his = p);
            if (float.IsInfinity(his.x)) { running = false; yield break; }
            var hb = HomeBase.Current;
            hb.Ezra.gameObject.SetActive(false);
            Hold(hero, true);
            var e = Spawn(hb.EzraKnivesDef, his, Yaw(his, hero.transform.position));
            if (e == null) { Finish(hero, false); yield break; }
            e.Damageable.HealthFloor = e.Damageable.Health.Max;   // not to be hit back: just to dodge
            int hits = 0;
            hero.Damageable.Intercept = info => { hits++; VFX.SpellVfx.Impact(hero.transform.position + Vector3.up, DamageType.Physical, 0.5f, Steel); return true; };
            UIMessageEvent.Show("Ezra: “" + DrillSeconds.ToString("0") + " seconds. Keep moving — and don't let more than " + DrillHits + " find you.”", Say);
            float end = Time.time + DrillSeconds;
            while (Time.time < end)
            {
                Bar(false, 0f, "The knife drill  ·  hit " + hits + " of " + DrillHits + "  ·  " + Mathf.CeilToInt(end - Time.time) + " s");
                if (hits > DrillHits) { UIMessageEvent.Warn("Ezra: “That's a pincushion, not a sailor. Again.”"); endedAt = e.transform.position; Finish(hero, false); yield break; }
                yield return null;
            }
            endedAt = e.transform.position;
            Finish(hero, true);
            UIMessageEvent.Show("Ezra: “Not bad. Not bad at all. Most people just stand there.”", Say);
            Passed(HomecomingStory.TrainedEzraKnives);
        }

        IEnumerator RunBoarding(Hero hero)
        {
            running = true;
            Vector3 his = Vector3.zero;
            yield return WalkOut(hero, "Boarding. Vaelor's lent me a crew of his shades. Hold the deck — out past the gate.", p => his = p);
            if (float.IsInfinity(his.x)) { running = false; yield break; }
            var hb = HomeBase.Current;
            Vector3 c = Ground;
            if (NavMesh.SamplePosition(c, out var cg, 3f, NavMesh.AllAreas)) c = cg.position;
            Hold(hero, true);
            UIMessageEvent.Show("Ezra: “Stay in the ring and put " + BoardingDown + " of them down. Go!”", Say);
            float end = Time.time + BoardingSeconds, nextRing = 0f, nextSpawn = Time.time + 1f;
            int down = 0;
            while (down < BoardingDown)
            {
                if (Time.time >= nextRing) { nextRing = Time.time + 1f; BossTelegraphs.Circle(c, BoardingRadius, 1.05f, Steel); }
                for (int i = spawned.Count - 1; i >= 0; i--)
                    if (spawned[i] == null || spawned[i].IsDead) { if (spawned[i] != null) { down++; Destroy(spawned[i].gameObject, 1.5f); } spawned.RemoveAt(i); }
                if (spawned.Count < BoardingAtOnce && down + spawned.Count < BoardingDown && Time.time >= nextSpawn)
                {
                    nextSpawn = Time.time + 1.5f;
                    float a = Random.Range(0f, 360f);
                    var e = Spawn(hb.IllusionDef, c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (BoardingRadius + 4f), a + 180f);
                    if (e != null) VFX.SpellVfx.Burst(e.transform.position + Vector3.up, 0.9f, Steel);
                }
                Bar(false, 0f, "Boarding  ·  " + down + " of " + BoardingDown + " down  ·  " + Mathf.CeilToInt(Mathf.Max(0f, end - Time.time)) + " s");
                Vector3 d = hero.transform.position - c; d.y = 0f;
                if (d.magnitude > BoardingRadius + 0.3f) { UIMessageEvent.Warn("Ezra: “Overboard! Back on deck — again.”"); Finish(hero, false); yield break; }
                if (Time.time > end) { UIMessageEvent.Warn("Ezra: “Too slow — they've taken the ship. Again.”"); Finish(hero, false); yield break; }
                if (hero.Damageable.Health.Current <= 1.5f) { UIMessageEvent.Warn("Ezra: “Down you go. Up — again.”"); Finish(hero, false); yield break; }
                yield return null;
            }
            Finish(hero, true);
            UIMessageEvent.Show("Ezra: “Ship's ours. You'd have made a fair first mate.”", Say);
            Passed(HomecomingStory.TrainedEzraBoarding);
        }

        static float Yaw(Vector3 from, Vector3 to) { var d = to - from; d.y = 0f; return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d).eulerAngles.y : 0f; }

        static void Bar(bool bar, float value, string label)
        {
            UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedNoBar = !bar; UI.BossBar.ScriptedValue = value; UI.BossBar.ScriptedLabel = label;
        }

        EnemyAI Spawn(EnemyDefinition def, Vector3 at, float yaw)
        {
            var hb = HomeBase.Current;
            if (hb == null || hb.EnemyPrefab == null || def == null) return null;
            var e = Dungeon.EnemyFactory.Spawn(hb.EnemyPrefab, def, at, yaw, transform, staging);
            if (e == null) return null;
            e.Notice(false);
            e.NoLoot = true; e.NoReward = true;
            spawned.Add(e);
            return e;
        }

        static void Hold(Hero hero, bool on) { if (hero != null) hero.Damageable.HealthFloor = on ? 1f : 0f; }

        void Finish(Hero hero, bool passed)
        {
            running = false;
            Release();
            if (hero != null) { hero.Damageable.Intercept = null; hero.RestoreAll(); }
            var hb = HomeBase.Current;
            if (hb != null && hb.Ezra != null)
            {
                if (!hb.Ezra.gameObject.activeSelf)
                {
                    Vector3 at = endedAt ?? hb.Ezra.transform.position;
                    if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
                    hb.Ezra.transform.position = at;
                }
                WalkBack(hb.Ezra);
            }
            endedAt = null;
            if (passed) Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.7f, 1f, Vector3.zero);
        }

        /// <summary>He walks back to his day (at his own pace again).</summary>
        void WalkBack(NpcBrain npc)
        {
            if (npc == null) return;
            npc.gameObject.SetActive(true);
            if (pace > 0f && npc.Agent != null) npc.Agent.speed = pace;
            pace = 0f;
            npc.Direct(false);
        }

        /// <summary>Out to the lesson's ground at a brisk walk, not his amble (the hero would wait for him).</summary>
        public const float BriskPace = 3.6f;
        float pace;
        void Brisk(NpcBrain npc)
        {
            if (npc.Agent == null) return;
            if (pace <= 0f) pace = npc.Agent.speed;
            npc.Agent.speed = Mathf.Max(npc.Agent.speed, BriskPace);
        }

        void Release()
        {
            foreach (var e in spawned) if (e != null) Destroy(e.gameObject);
            spawned.Clear();
            UI.BossBar.ScriptedOn = false; UI.BossBar.ScriptedNoBar = false;
            var hero = Hero.Current;
            if (hero != null) hero.Damageable.HealthFloor = 0f;
        }
    }
}
