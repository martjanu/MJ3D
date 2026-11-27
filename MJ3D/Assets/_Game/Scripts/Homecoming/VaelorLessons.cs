using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Vaelor's three lessons at the homestead (Chapter IX; the user's spec, 2026-10-29). No one dies here: while a
    /// lesson runs the hero can't drop below 1 health, and a failed lesson simply starts again.
    /// <list type="bullet">
    /// <item><b>The fold course:</b> five marks round the homestead, in order, against a clock set so that running
    /// won't do — only folding the air (his book) gets there in time.</item>
    /// <item><b>The duel:</b> Vaelor himself, his geysers, his shield and his blinks, down to half his health.</item>
    /// <item><b>Focus:</b> hold your ground in the ring while illusions come at you; their blows drain mana instead of
    /// health. Keep a drop of mana to the end, and don't step out.</item>
    /// </list>
    /// </summary>
    public class VaelorLessons : MonoBehaviour
    {
        public const float MarkReach = 1.7f, FocusSeconds = 45f, FocusRadius = 6f, FocusManaShare = 0.6f;
        public const int FocusIllusions = 5;
        public static VaelorLessons Current { get; private set; }
        public static bool Running => Current != null && Current.running;
        /// <summary>No lesson while another of the base's is on (Ezra's, Nyx's).</summary>
        static bool OtherRunning => EzraLessons.Running || NyxLessons.Running;
        static readonly Color Violet = new Color(0.72f, 0.45f, 1f);

        bool running;
        readonly List<EnemyAI> spawned = new List<EnemyAI>();
        Transform staging;

        void Awake()
        {
            Current = this;
            var st = new GameObject("Lesson Staging"); st.SetActive(false); st.transform.SetParent(transform, false);
            staging = st.transform;
        }

        void OnDestroy() { if (Current == this) Current = null; Release(); }

        /// <summary>Open ground for the duel (out past the gate on the road) and for the focus ring (between the fire pit
        /// and the pond), clear of the yard's fence.</summary>
        public static readonly Vector3 DuelGround = new Vector3(18f, 0f, -26f), FocusGround = new Vector3(-8f, 0f, -24f);

        /// <summary>The marks of the course (round the homestead: the gate road, the fire pit, the berry bush, the apple
        /// tree, the meadow gate).</summary>
        public static readonly Vector3[] CourseMarks =
        {
            new Vector3(6f, 0f, -16f), new Vector3(-14f, 0f, -12f), new Vector3(-19f, 0f, 6f), new Vector3(-4f, 0f, 16f), new Vector3(29f, 0f, 6f),
        };

        /// <summary>The time allowed over a perfect folded run (the user, 2026-11-26: the 6 s cooldown held him to four
        /// marks; his choice: more time, about 30 s for the home's 101 m), and the share of each fold's reach that counts
        /// (the marks aren't in a straight line).</summary>
        public const float CourseSpare = 2f, FoldUse = 0.8f;

        /// <summary>The time allowed for a course of this length, at this pace, with this fold (reach, cooldown, the delay
        /// before it lands): twice what a run takes that folds each time the spell is ready.</summary>
        public static float CourseTime(float length, float speed, float reach, float cooldown, float delay, int marks = 5)
        {
            speed = Mathf.Max(0.1f, speed); cooldown = Mathf.Max(0.1f, cooldown);
            float folded = (speed * (cooldown - delay) + reach * FoldUse) / cooldown;   // metres a second, folding whenever he can
            // every mark is a fold of its own: never less than five folds' cooldowns and waits, with time to aim
            float folds = (marks - 1) * cooldown + marks * delay + FoldAimSpare;
            return Mathf.Max(length / folded * CourseSpare, folds);
        }

        /// <summary>Spare seconds over the bare five folds, to aim and to run between them.</summary>
        public const float FoldAimSpare = 8f;
        /// <summary>A fold counts for a mark when it sets him down within this of it (a little more than walking onto it,
        /// for the aim).</summary>
        public const float FoldReach = 2.4f;

        /// <summary>A mark is taken only by folding onto it (the user, 2026-11-26: "the bubbles count only if you land on
        /// them with the spell"): a landing this recent, this near.</summary>
        public static bool FoldedOnto(Vector3 mark, Vector3 landing, float landedAgo) => landedAgo >= 0f && landedAgo < 0.6f && Flat(mark - landing) <= FoldReach;
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        public void Course()
        {
            if (running || OtherRunning) return;
            var hero = Hero.Current;
            var caster = hero != null ? hero.GetComponent<Skills.SkillCaster>() : null;
            bool knows = false;
            if (caster != null) foreach (var s in caster.Learned) if (s != null && s.id == HomecomingStory.TeleportSkill) knows = true;
            if (!knows) { UIMessageEvent.Show("Vaelor: “Read my book first — it's in your bag — and put Fold the Air on a key. Then we'll talk.”", new Color(0.85f, 0.75f, 1f)); return; }
            StartCoroutine(RunCourse(hero));
        }

        IEnumerator RunCourse(Hero hero)
        {
            running = true; Hold(hero, true);
            var marks = new Vector3[CourseMarks.Length];
            for (int i = 0; i < marks.Length; i++) marks[i] = NavMesh.SamplePosition(CourseMarks[i], out var h, 4f, NavMesh.AllAreas) ? h.position : CourseMarks[i];
            Vector3 start = HomeBase.YardSpot + new Vector3(0f, 0f, -2f);
            GameSession.PlaceHero(start, 180f);
            float length = 0f; Vector3 from = start;
            var path = new NavMeshPath();
            foreach (var m in marks)
            {
                if (NavMesh.CalculatePath(from, m, NavMesh.AllAreas, path) && path.corners.Length > 1)
                    for (int c = 1; c < path.corners.Length; c++) length += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                else length += Vector3.Distance(from, m);
                from = m;
            }
            Skills.SkillDefinition fold = null;
            var caster = hero.GetComponent<Skills.SkillCaster>();
            if (caster != null) foreach (var sk in caster.Learned) if (sk != null && sk.id == HomecomingStory.TeleportSkill) fold = sk;
            float limit = CourseTime(length, hero.Movement.Agent != null ? hero.Movement.Agent.speed : 5f,
                                     fold != null ? fold.range : 22f, fold != null ? fold.cooldown : 6f, fold != null && fold.delay > 0f ? fold.delay : 1f, marks.Length);
            UIMessageEvent.Show("Five marks, in order — and each one only counts if you fold onto it. Walking there won't do. Go!", new Color(0.85f, 0.75f, 1f));
            float walkedOnSaid = -99f;
            float end = Time.time + limit;
            int next = 0;
            float nextRing = 0f;
            while (next < marks.Length)
            {
                if (Time.time >= nextRing) { nextRing = Time.time + 1f; BossTelegraphs.Circle(marks[next], MarkReach, 1.05f, Violet); }
                float left = end - Time.time;
                UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedNoBar = true; UI.BossBar.ScriptedValue = Mathf.Clamp01(left / limit);   // a clock, not a health bar
                UI.BossBar.ScriptedLabel = "The fold course  ·  mark " + (next + 1) + " of " + marks.Length + "  ·  " + Mathf.Max(0f, left).ToString("0.0") + " s";
                if (left <= 0f)
                {
                    UIMessageEvent.Warn("Vaelor: “Too slow. Again — and fold it, don't run it.”");
                    Finish(hero, false);
                    yield break;
                }
                Vector3 d = hero.transform.position - marks[next]; d.y = 0f;
                if (FoldedOnto(marks[next], Skills.FoldSpell.LastLanding, Time.time - Skills.FoldSpell.LastLandingTime))
                { VFX.SpellVfx.HolyLight(marks[next], 1.2f); Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.6f, 1.2f, marks[next]); next++; }
                else if (d.magnitude <= MarkReach && Time.time - walkedOnSaid > 4f)
                { walkedOnSaid = Time.time; UIMessageEvent.Show("Vaelor: “Walked onto it? That doesn't count. Step back and fold onto it.”", new Color(0.85f, 0.75f, 1f)); }
                yield return null;
            }
            Finish(hero, true);
            if (HomeBase.Current != null) HomeBase.Current.Passed(HomecomingStory.TrainedCourse);
        }

        public void Duel()
        {
            if (running || OtherRunning || HomeBase.Current == null || HomeBase.Current.DuelDef == null) return;
            StartCoroutine(RunDuel(Hero.Current));
        }

        IEnumerator RunDuel(Hero hero)
        {
            running = true;
            var hb = HomeBase.Current;
            Vector3 c = DuelGround;
            if (NavMesh.SamplePosition(c, out var cg, 3f, NavMesh.AllAreas)) c = cg.position;
            Vector3 his = c + new Vector3(0f, 0f, 5f);
            if (NavMesh.SamplePosition(his, out var hg, 3f, NavMesh.AllAreas)) his = hg.position;
            // the two of them walk out to open ground past the gate (the user, 2026-11-27: he used to vanish and appear there)
            var npc = hb.Vaelor;
            if (npc != null)
            {
                npc.Direct(true);
                if (npc.Agent != null) { if (pace <= 0f) pace = npc.Agent.speed; npc.Agent.speed = Mathf.Max(npc.Agent.speed, EzraLessons.BriskPace); }
                if (npc.Agent != null && npc.Agent.isOnNavMesh) npc.Agent.SetDestination(his);
                UIMessageEvent.Show("Vaelor: “Not in the yard — we'd flatten the garden. Out past the gate. Follow me.”", new Color(0.85f, 0.75f, 1f));
                float giveUp = Time.time + 90f;
                while (true)
                {
                    bool heThere = npc.Agent == null || !npc.Agent.isOnNavMesh || (!npc.Agent.pathPending && npc.Agent.remainingDistance < 0.6f);
                    Vector3 hd = hero.transform.position - c; hd.y = 0f;
                    if (heThere && hd.magnitude < DuelJoin) break;
                    if (Time.time > giveUp) { UIMessageEvent.Show("Vaelor: “Another time, then.”", new Color(0.85f, 0.75f, 1f)); WalkBack(npc); running = false; yield break; }
                    yield return null;
                }
                his = npc.transform.position;
                npc.gameObject.SetActive(false);
            }
            Hold(hero, true);
            var v = Spawn(hb.DuelDef, his, Quaternion.LookRotation(hero.transform.position - his).eulerAngles.y);
            if (v == null) { Finish(hero, false); yield break; }
            var sk = v.gameObject.AddComponent<TravellerSkills>();
            sk.arenaCenter = c; sk.arenaRadius = 14f;
            v.Damageable.HealthFloor = v.Damageable.Health.Max * 0.5f;
            UIMessageEvent.Show("Vaelor: “Down to half of me, and you've passed. Don't hold back — I won't.”", new Color(0.85f, 0.75f, 1f));
            while (true)
            {
                float hp = v.Damageable.Health.Current, max = v.Damageable.Health.Max, half = max * 0.5f;
                UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedValue = Mathf.Clamp01((hp - half) / half);
                UI.BossBar.ScriptedLabel = "A duel with Vaelor" + (sk.Shield > 0f ? "  ·  shield " + Mathf.CeilToInt(sk.Shield).ToString("N0") : "");
                if (hp <= half + 0.5f) break;
                if (hero.Damageable.Health.Current <= 1.5f)
                {
                    UIMessageEvent.Warn("Vaelor: “And you're dead. Up you get — again.”");
                    Finish(hero, false);
                    yield break;
                }
                yield return null;
            }
            duelEndedAt = v.transform.position;
            Finish(hero, true);
            UIMessageEvent.Show("Vaelor: “...All right. All right! Enough. You'll do.”", new Color(0.85f, 0.75f, 1f));
            if (HomeBase.Current != null) HomeBase.Current.Passed(HomecomingStory.TrainedDuel);
        }

        public void Focus()
        {
            if (running || OtherRunning || HomeBase.Current == null || HomeBase.Current.IllusionDef == null) return;
            StartCoroutine(RunFocus(Hero.Current));
        }

        IEnumerator RunFocus(Hero hero)
        {
            running = true; Hold(hero, true);
            var hb = HomeBase.Current;
            Vector3 c = FocusGround;
            if (NavMesh.SamplePosition(c, out var hit, 3f, NavMesh.AllAreas)) c = hit.position;
            GameSession.PlaceHero(c, 0f);
            hero.Mana.Fill();
            // the illusions' blows cost mana, not health
            hero.Damageable.Intercept = info => { hero.Mana.Drain(Mathf.Max(0f, info.amount) * FocusManaShare); VFX.SpellVfx.Impact(hero.transform.position + Vector3.up, DamageType.Spirit, 0.5f, Violet); return true; };
            UIMessageEvent.Show("Vaelor: “Stay in the ring. Their blows will tear at your mana, not your skin. Keep a drop of it to the end.”", new Color(0.85f, 0.75f, 1f));
            float end = Time.time + FocusSeconds, nextRing = 0f, nextSpawn = Time.time + 1f;
            while (Time.time < end)
            {
                if (Time.time >= nextRing) { nextRing = Time.time + 1f; BossTelegraphs.Circle(c, FocusRadius, 1.05f, Violet); }
                spawned.RemoveAll(e => e == null || e.IsDead);
                if (spawned.Count < FocusIllusions && Time.time >= nextSpawn)
                {
                    nextSpawn = Time.time + 2f;
                    float a = Random.Range(0f, 360f);
                    var e = Spawn(hb.IllusionDef, c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (FocusRadius + 5f), a + 180f);
                    if (e != null) VFX.SpellVfx.Burst(e.transform.position + Vector3.up, 0.9f, Violet);
                }
                float left = end - Time.time;
                UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedValue = Mathf.Clamp01(hero.Mana.Current / Mathf.Max(1f, hero.Mana.Max));
                UI.BossBar.ScriptedLabel = "Hold your focus  ·  mana " + Mathf.CeilToInt(hero.Mana.Current) + "  ·  " + Mathf.CeilToInt(left) + " s";
                Vector3 d = hero.transform.position - c; d.y = 0f;
                if (d.magnitude > FocusRadius + 0.3f) { UIMessageEvent.Warn("Vaelor: “Out of the ring — your focus is gone. Again.”"); Finish(hero, false); yield break; }
                if (hero.Mana.Current < hero.Mana.Max * 0.03f) { UIMessageEvent.Warn("Vaelor: “Empty. They had you. Again.”"); Finish(hero, false); yield break; }
                yield return null;
            }
            Finish(hero, true);
            if (HomeBase.Current != null) HomeBase.Current.Passed(HomecomingStory.TrainedFocus);
        }

        EnemyAI Spawn(EnemyDefinition def, Vector3 at, float yaw)
        {
            var hb = HomeBase.Current;
            if (hb == null || hb.EnemyPrefab == null || def == null) return null;
            var e = Dungeon.EnemyFactory.Spawn(hb.EnemyPrefab, def, at, yaw, transform, staging);
            if (e == null) return null;
            e.Notice(false);
            spawned.Add(e);
            return e;
        }

        /// <summary>No dying in the lessons: the hero can't drop below 1 health while one runs.</summary>
        static void Hold(Hero hero, bool on)
        {
            if (hero == null) return;
            hero.Damageable.HealthFloor = on ? 1f : 0f;
        }

        /// <summary>How near the duel ground the hero must come for it to begin (m).</summary>
        public const float DuelJoin = 9f;
        Vector3? duelEndedAt;
        float pace;

        /// <summary>He walks home from wherever the lesson left him, then goes back to his day.</summary>
        void WalkBack(NpcBrain npc)
        {
            if (npc == null) return;
            npc.gameObject.SetActive(true);
            StartCoroutine(Home(npc));
        }

        IEnumerator Home(NpcBrain npc)
        {
            npc.Direct(true);
            Vector3 to = HomeBase.YardSpot;
            if (NavMesh.SamplePosition(to, out var hit, 2f, NavMesh.AllAreas)) to = hit.position;
            if (npc.Agent != null && npc.Agent.isOnNavMesh) npc.Agent.SetDestination(to);
            float until = Time.time + 60f;
            while (npc != null && Time.time < until && npc.Agent != null && npc.Agent.isOnNavMesh && (npc.Agent.pathPending || npc.Agent.remainingDistance > 0.8f)) yield return null;
            if (npc != null) { if (pace > 0f && npc.Agent != null) npc.Agent.speed = pace; npc.Direct(false); }
            pace = 0f;
        }

        void Finish(Hero hero, bool passed)
        {
            running = false;
            Release();
            if (hero != null) { hero.Damageable.Intercept = null; hero.RestoreAll(); }
            var hb = HomeBase.Current;
            if (hb != null && hb.Vaelor != null && !hb.Vaelor.gameObject.activeSelf)
            {
                // the duel's Vaelor goes back to being himself where he stood, and walks home
                Vector3 at = duelEndedAt ?? hb.Vaelor.transform.position;
                duelEndedAt = null;
                if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
                hb.Vaelor.transform.position = at;
                WalkBack(hb.Vaelor);
            }
            if (passed) Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.7f, 1f, Vector3.zero);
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
