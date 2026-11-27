using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Nyx's three lessons at the homestead (Chapter IX; the user, 2026-11-27, three each). Her watchers are Vaelor's
    /// shades standing still and turning slowly, their sight drawn on the ground (<see cref="WatchFan"/>); seen, the
    /// lesson starts over.
    /// <list type="bullet">
    /// <item><b>Unseen:</b> from the road gate to the apple tree, past three watchers.</item>
    /// <item><b>The key:</b> one watcher dozes in front of the stable; get to him unseen, slip the key off his belt,
    /// and open her chest in the stable.</item>
    /// <item><b>Tail her:</b> she walks round the homestead; keep within <see cref="TailFar"/> m, never nearer than
    /// <see cref="TailNear"/> m, and out of her sight when she glances back.</item>
    /// </list>
    /// </summary>
    public class NyxLessons : MonoBehaviour
    {
        public const float UnseenSeconds = 120f, KeySeconds = 150f, Reach = 1.8f, WatchReach = 8f, WatchAngle = 70f, Sweep = 50f;
        public const float TailFar = 22f, TailNear = 3.5f, GlanceEvery = 7f, GlanceFor = 2.5f, GlanceReach = 12f, GlanceAngle = 80f, TailSpeed = 3.2f;
        public static NyxLessons Current { get; private set; }
        public static bool Running => Current != null && Current.running;
        static readonly Color Say = new Color(0.75f, 0.85f, 1f);

        /// <summary>The unseen walk: the start (the road gate), the mark (the apple tree), and her watchers (where, facing).</summary>
        public static readonly Vector3 UnseenStart = new Vector3(2.5f, 0f, -13.5f), UnseenMark = new Vector3(-14f, 0f, 9.5f);
        static readonly (Vector3 at, float yaw)[] UnseenWatch = { (new Vector3(-4f, 0f, -9f), 300f), (new Vector3(-10f, 0f, -1f), 60f), (new Vector3(-9f, 0f, 10f), 160f) };
        /// <summary>Her walk round the homestead.</summary>
        static readonly Vector3[] TailRoute =
        {
            new Vector3(2.5f, 0f, -12f), new Vector3(-6f, 0f, -14f), new Vector3(-15f, 0f, -13f), new Vector3(-19f, 0f, -4f),
            new Vector3(-17f, 0f, 6f), new Vector3(-8f, 0f, 11f), new Vector3(6f, 0f, 9f), new Vector3(14f, 0f, 4f), new Vector3(8f, 0f, -8f),
        };

        bool running;
        float tailPace;
        readonly List<GameObject> props = new List<GameObject>();
        readonly List<WatchFan> fans = new List<WatchFan>();
        readonly List<float> baseYaw = new List<float>();
        Transform staging;

        void Awake()
        {
            Current = this;
            var st = new GameObject("Nyx's Staging"); st.SetActive(false); st.transform.SetParent(transform, false);
            staging = st.transform;
        }

        void OnDestroy() { if (Current == this) Current = null; Release(); }

        bool Free() => !running && !VaelorLessons.Running && !EzraLessons.Running && HomeBase.Current != null && Hero.Current != null;
        public void Unseen() { if (Free()) StartCoroutine(RunUnseen(Hero.Current)); }
        public void Key() { if (Free()) StartCoroutine(RunKey(Hero.Current)); }
        public void Tail() { if (Free()) StartCoroutine(RunTail(Hero.Current)); }

        static Vector3 Ground(Vector3 p) => NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas) ? h.position : p;

        /// <summary>A watcher: one of Vaelor's shades, standing, turning slowly round its yaw; its sight on the ground.</summary>
        WatchFan Watcher(Vector3 at, float yaw, bool asleep = false)
        {
            var hb = HomeBase.Current;
            if (hb == null || hb.EnemyPrefab == null || hb.IllusionDef == null) return null;
            var e = Dungeon.EnemyFactory.Spawn(hb.EnemyPrefab, hb.IllusionDef, Ground(at), yaw, transform, staging);
            if (e == null) return null;
            e.enabled = false;   // a shape that watches: it doesn't move or strike
            var ag = e.GetComponent<NavMeshAgent>(); if (ag != null) ag.enabled = false;
            props.Add(e.gameObject);
            if (asleep) { e.transform.rotation = Quaternion.Euler(-80f, yaw, 0f); return null; }
            var f = WatchFan.Attach(e.transform, WatchReach, WatchAngle);
            fans.Add(f); baseYaw.Add(yaw);
            return f;
        }

        /// <summary>The watchers turn; true if any sees him (that one goes red).</summary>
        bool Watched(Hero hero)
        {
            bool seen = false;
            for (int i = 0; i < fans.Count; i++)
            {
                var f = fans[i]; if (f == null) continue;
                var t = f.transform.parent;
                t.rotation = Quaternion.Euler(0f, baseYaw[i] + Mathf.Sin(Time.time * 0.6f + i * 1.7f) * Sweep, 0f);
                bool s = f.Sees(hero);
                f.Show(s);
                seen |= s;
            }
            return seen;
        }

        void NyxStands(Vector3 at, Vector3 lookAt)
        {
            var hb = HomeBase.Current; var n = hb != null ? hb.Nyx : null;
            if (n == null) return;
            n.Direct(true);
            at = Ground(at);
            if (n.Agent != null && n.Agent.isOnNavMesh) n.Agent.Warp(at); else n.transform.position = at;
            Vector3 d = lookAt - at; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) n.transform.rotation = Quaternion.LookRotation(d);
        }

        IEnumerator RunUnseen(Hero hero)
        {
            running = true;
            Vector3 start = Ground(UnseenStart), mark = Ground(UnseenMark);
            GameSession.PlaceHero(start, 0f);
            NyxStands(mark + new Vector3(1.5f, 0f, 0f), start);
            foreach (var w in UnseenWatch) Watcher(w.at, w.yaw);
            UIMessageEvent.Show("Nyx: “The apple tree. Get to me and don't let one of them see you. Their sight's on the ground — mind it, and mind what's in the way.”", Say);
            float end = Time.time + UnseenSeconds, nextRing = 0f;
            while (true)
            {
                if (Time.time >= nextRing) { nextRing = Time.time + 1f; BossTelegraphs.Circle(mark, Reach, 1.05f, Say); }
                Label("Unseen  ·  to the apple tree  ·  " + Mathf.CeilToInt(end - Time.time) + " s");
                if (Watched(hero)) { yield return Seen(hero, "Seen. Back to the gate — again."); yield break; }
                if (Flat(hero.transform.position - mark) <= Reach) break;
                if (Time.time > end) { Finish(false); UIMessageEvent.Warn("Nyx: “Too slow. They'd have found you by daylight.”"); yield break; }
                yield return null;
            }
            Finish(true);
            UIMessageEvent.Show("Nyx: “...Not bad. You breathe too loud, but not bad.”", Say);
            Passed(HomecomingStory.TrainedNyxUnseen);
        }

        IEnumerator RunKey(Hero hero)
        {
            running = true;
            var stable = GameObject.Find("Stable (model)");
            if (stable == null) { running = false; yield break; }
            var st = stable.transform;
            Vector3 sleeper = Ground(st.TransformPoint(new Vector3(-1.5f, 0f, -7f)));
            Vector3 chestAt = st.TransformPoint(new Vector3(-3.2f, 0f, 3.8f));
            Vector3 start = Ground(UnseenStart);
            GameSession.PlaceHero(start, 0f);
            Watcher(sleeper, st.eulerAngles.y + 180f, true);
            Watcher(st.TransformPoint(new Vector3(3.5f, 0f, -9f)), st.eulerAngles.y + 200f);
            Watcher(st.TransformPoint(new Vector3(-6f, 0f, -6f)), st.eulerAngles.y + 120f);
            var chest = Resources.Load<GameObject>("HomeBase/HB_Crates");
            if (chest != null) props.Add(Instantiate(chest, chestAt, st.rotation, transform));
            NyxStands(start + new Vector3(-2f, 0f, 1f), sleeper);
            UIMessageEvent.Show("Nyx: “The one dozing by the stable has the key to my crates, inside. Take it off his belt and open them. Two more are awake.”", Say);
            float end = Time.time + KeySeconds, nextRing = 0f;
            bool haveKey = false;
            while (true)
            {
                Vector3 goal = haveKey ? chestAt : sleeper;
                if (Time.time >= nextRing) { nextRing = Time.time + 1f; BossTelegraphs.Circle(goal, Reach, 1.05f, Say); }
                Label("The key  ·  " + (haveKey ? "open her crates" : "the sleeper's key") + "  ·  " + Mathf.CeilToInt(end - Time.time) + " s");
                if (Watched(hero)) { yield return Seen(hero, "Seen. Out — and back to the gate."); yield break; }
                if (!haveKey && Flat(hero.transform.position - sleeper) <= Reach)
                {
                    haveKey = true;
                    Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.5f, 1.4f, sleeper);
                    UIMessageEvent.Show("You ease the key off his belt. He snores on.", Say);
                }
                if (haveKey && Flat(hero.transform.position - chestAt) <= Reach + 0.4f) break;
                if (Time.time > end) { Finish(false); UIMessageEvent.Warn("Nyx: “Dawn's up and you're still at it. Again.”"); yield break; }
                yield return null;
            }
            Finish(true);
            UIMessageEvent.Show("Nyx: “And now you know where I keep the good knives. Don't touch them.”", Say);
            Passed(HomecomingStory.TrainedNyxKey);
        }

        IEnumerator RunTail(Hero hero)
        {
            running = true;
            var hb = HomeBase.Current; var nyx = hb != null ? hb.Nyx : null;
            if (nyx == null) { running = false; yield break; }
            NyxStands(TailRoute[0], TailRoute[1]);
            GameSession.PlaceHero(Ground(TailRoute[0] + new Vector3(4f, 0f, -8f)), 0f);
            var fan = WatchFan.Attach(nyx.transform, GlanceReach, GlanceAngle);
            fans.Add(fan); baseYaw.Add(0f);
            fan.gameObject.SetActive(false);
            float pace = nyx.Agent != null ? nyx.Agent.speed : 0f;
            if (nyx.Agent != null) nyx.Agent.speed = TailSpeed;
            tailPace = pace;
            UIMessageEvent.Show("Nyx: “I'll walk. You follow. Don't lose me, don't crowd me — and when I look back, don't be there.”", Say);
            yield return new WaitForSeconds(2f);
            int leg = 1;
            float nextGlance = Time.time + GlanceEvery, glanceUntil = 0f;
            if (nyx.Agent != null && nyx.Agent.isOnNavMesh) nyx.Agent.SetDestination(Ground(TailRoute[leg]));
            while (true)
            {
                var ag = nyx.Agent;
                bool there = ag == null || !ag.isOnNavMesh || (!ag.pathPending && ag.remainingDistance < 0.6f);
                if (there)
                {
                    leg++;
                    if (leg >= TailRoute.Length) break;
                    if (ag != null && ag.isOnNavMesh) ag.SetDestination(Ground(TailRoute[leg]));
                }
                // now and then she stops and looks back the way she came
                if (Time.time >= nextGlance && glanceUntil <= 0f)
                {
                    glanceUntil = Time.time + GlanceFor;
                    if (ag != null && ag.isOnNavMesh) ag.isStopped = true;
                    var look = -nyx.transform.forward; look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) nyx.transform.rotation = Quaternion.LookRotation(look);
                    fan.gameObject.SetActive(true);
                }
                if (glanceUntil > 0f && Time.time >= glanceUntil)
                {
                    glanceUntil = 0f; nextGlance = Time.time + GlanceEvery;
                    fan.gameObject.SetActive(false);
                    if (ag != null && ag.isOnNavMesh) ag.isStopped = false;
                }
                float d = Flat(hero.transform.position - nyx.transform.position);
                Label("Tail her  ·  " + Mathf.RoundToInt(d) + " m" + (glanceUntil > 0f ? "  ·  she's looking back!" : ""));
                if (glanceUntil > 0f) { bool s = fan.Sees(hero); fan.Show(s); if (s) { yield return Seen(hero, "There you are. Again — from the gate."); yield break; } }
                if (d < TailNear) { yield return Seen(hero, "You're breathing down my neck. Again."); yield break; }
                if (d > TailFar) { Finish(false); UIMessageEvent.Warn("Nyx: “...And you've lost me. Again.”"); yield break; }
                yield return null;
            }
            Finish(true);
            UIMessageEvent.Show("Nyx: “Hm. I didn't see you once. Good.”", Say);
            Passed(HomecomingStory.TrainedNyxTail);
        }

        IEnumerator Seen(Hero hero, string line)
        {
            Audio.AudioDirector.Play(Audio.SfxKind.StarUp, 0.7f, 1f, hero.transform.position);
            UIMessageEvent.Warn("Nyx: “" + line + "”");
            yield return new WaitForSeconds(0.8f);
            Finish(false);
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        static void Label(string text) { UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedNoBar = true; UI.BossBar.ScriptedLabel = text; }

        static void Passed(string flag) { var hb = HomeBase.Current; if (hb != null) hb.Passed(flag); }

        void Finish(bool passed)
        {
            running = false;
            Release();
            var hb = HomeBase.Current;
            if (hb != null && hb.Nyx != null)
            {
                hb.Nyx.Direct(false);
                if (hb.Nyx.Agent != null) { hb.Nyx.Agent.isStopped = false; if (tailPace > 0f) hb.Nyx.Agent.speed = tailPace; }
            }
            tailPace = 0f;
            if (passed) Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.7f, 1f, Vector3.zero);
        }

        void Release()
        {
            foreach (var g in props) if (g != null) Destroy(g);
            props.Clear();
            foreach (var f in fans) if (f != null) Destroy(f.gameObject);
            fans.Clear(); baseYaw.Clear();
            UI.BossBar.ScriptedOn = false; UI.BossBar.ScriptedNoBar = false;
        }
    }
}
