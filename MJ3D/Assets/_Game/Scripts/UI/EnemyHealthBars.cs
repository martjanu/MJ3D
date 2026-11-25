using System;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Screen-space health bars ("300 / 300", the name above, the wind-up mark) over every living monster near the hero,
    /// in every chapter (the user, 2026-11-25): calm or fighting, after the hero or after one of his allies.
    /// - Every <see cref="EnemyAI"/> gets one, unless it is peaceful or its body is friendly or hidden.
    /// - Monsters that aren't an EnemyAI (the sandworm, the sand mounds, the kraken's arms, the queen's egg sacs) join
    ///   through <see cref="Track"/>; the Chaplain (five holy bombs, no health) through <see cref="TrackScripted"/>.
    /// - A calm one behind a wall gets none (a line from the hero, checked a few times a second), and at night only
    ///   what the hero's light reaches. Cutscenes hide the HUD canvas, and these bars with it. Bosses keep their boss
    ///   bar at the top as well.
    /// Widgets are pooled and only re-texted when the numbers change.
    /// </summary>
    public class EnemyHealthBars : MonoBehaviour
    {
        [SerializeField] HUD hud;
        [SerializeField, Range(5f, 60f)] float showDistance = 28f;
        [SerializeField] Vector2 barSize = new Vector2(120f, 16f);

        /// <summary>How often a calm monster's line of sight to the hero is checked again.</summary>
        const float SightEvery = 0.25f;

        readonly List<Widget> widgets = new List<Widget>();
        readonly Dictionary<int, Sight> sight = new Dictionary<int, Sight>();
        Camera cam;
        RectTransform root;

        class Widget
        {
            public UIBar bar;
            public Text name;
            public Image warn;
            public object shownFor;
        }

        struct Sight { public float until; public bool clear; }

        /// <summary>A monster that isn't an <see cref="EnemyAI"/>, with where its bar goes and when it may show.</summary>
        class Tracked
        {
            public object key;
            public Damageable body;   // null for a scripted one
            public Func<float> current, max;
            public string name;
            public Func<Vector3> barAt;
            public Func<bool> shown;
            public bool Gone => key == null || (key is UnityEngine.Object o && o == null);
        }

        static readonly List<Tracked> tracked = new List<Tracked>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => tracked.Clear();

        /// <summary>
        /// Puts a bar over a monster that isn't an <see cref="EnemyAI"/>. <paramref name="barAt"/> is the bar's world
        /// position (just above its head); <paramref name="shown"/> (optional) says when it is out and may have one. It
        /// drops out by itself once the body dies or is destroyed; <see cref="Untrack"/> takes it off sooner.
        /// </summary>
        public static void Track(Damageable body, string name, Func<Vector3> barAt, Func<bool> shown = null)
        {
            if (body == null || barAt == null) return;
            Untrack(body);
            tracked.Add(new Tracked { key = body, body = body, name = name, barAt = barAt, shown = shown });
        }

        /// <summary>
        /// A monster whose life isn't a <see cref="Damageable"/> (the Chaplain in Chapter IV falls to five holy bombs):
        /// the bar shows <paramref name="current"/> of <paramref name="max"/>. It drops out once <paramref name="owner"/>
        /// is destroyed or <paramref name="current"/> reaches 0.
        /// </summary>
        public static void TrackScripted(UnityEngine.Object owner, string name, Func<Vector3> barAt, Func<float> current, Func<float> max, Func<bool> shown = null)
        {
            if (owner == null || barAt == null || current == null || max == null) return;
            Untrack(owner);
            tracked.Add(new Tracked { key = owner, name = name, barAt = barAt, current = current, max = max, shown = shown });
        }

        public static void Untrack(object key)
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
                if (tracked[i].Gone || (key != null && ReferenceEquals(tracked[i].key, key))) tracked.RemoveAt(i);
        }

        /// <summary>For the tests: how many non-EnemyAI monsters are tracked now.</summary>
        public static int TrackedCount { get { Untrack(null); return tracked.Count; } }

        void Start()
        {
            if (hud == null) hud = FindFirstObjectByType<HUD>();
            cam = Camera.main;
            root = UIFactory.Rect("Enemy Bars", hud.Canvas.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            UIFactory.Fill(root);
            root.SetAsFirstSibling();
        }

        void LateUpdate()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null || root == null) return;
            var hero = Hero.Current;
            if (hero == null) { HideFrom(0); return; }
            Vector3 heroPos = hero.transform.position;
            float maxSq = showDistance * showDistance;
            int used = 0;

            var all = EnemyAI.All;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                // a sleeping, knocked-out or watching one has its AI switched off and still gets a bar; only the
                // peaceful (Corvin, the quest giver) never do
                if (e == null || e.IsDead || e.Peaceful || !e.gameObject.activeInHierarchy) continue;
                var body = e.Damageable;
                if (body == null || !body.IsAlive || body.Friendly || body.Health == null) continue;
                Vector3 pos = e.transform.position;
                if ((pos - heroPos).sqrMagnitude > maxSq) continue;
                if (!e.Visible) continue;
                if (!World.NightNames.Visible(pos)) continue;   // at night: only what your light reaches
                float height = 2.1f * e.Definition.scale + 0.3f;
                // one coming for the hero always shows; a calm one only if no wall stands between them
                if (!(e.IsAggro && e.AltTarget == null) && !InSight(e.GetInstanceID(), heroPos, pos, height)) continue;
                Place(ref used, e, e.Definition.displayName, pos + Vector3.up * height, body, e.IsWindingUp);
            }

            Untrack(null);
            for (int i = 0; i < tracked.Count; i++)
            {
                var t = tracked[i];
                float cur, top;
                if (t.body != null)
                {
                    var body = t.body;
                    if (!body.IsAlive || body.Friendly || body.Health == null || !body.isActiveAndEnabled) continue;
                    cur = body.Health.Current; top = body.Health.Max;
                }
                else { cur = t.current(); top = t.max(); if (cur <= 0f) continue; }
                if (t.shown != null && !t.shown()) continue;
                Vector3 at = t.barAt();
                if ((at - heroPos).sqrMagnitude > maxSq * 1.4f) continue;   // big ones carry their bar high: a little more room
                if (!World.NightNames.Visible(at)) continue;
                Place(ref used, t.key, t.name, at, cur, top, false);
            }
            HideFrom(used);
        }

        bool Place(ref int used, object who, string label, Vector3 worldAt, Damageable body, bool windingUp)
            => Place(ref used, who, label, worldAt, body.Health.Current, body.Health.Max, windingUp);

        /// <summary>Shows the next pooled bar at a world point. False when that point is behind the camera.</summary>
        bool Place(ref int used, object who, string label, Vector3 worldAt, float current, float max, bool windingUp)
        {
            Vector3 screen = cam.WorldToScreenPoint(worldAt);
            if (screen.z <= 0f) return false;
            var w = used < widgets.Count ? widgets[used] : CreateWidget();
            used++;
            if (!ReferenceEquals(w.shownFor, who)) { w.shownFor = who; w.name.text = label; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
            w.bar.Root.anchoredPosition = local;   // root pivot and bar anchor are both bottom-left
            w.bar.Set(current, max);
            w.warn.enabled = windingUp;
            w.bar.SetVisible(true);
            return true;
        }

        void HideFrom(int used)
        {
            for (int i = used; i < widgets.Count; i++) { widgets[i].bar.SetVisible(false); widgets[i].shownFor = null; }
        }

        /// <summary>No wall between the hero's chest and the monster's? Cached per monster for a moment.</summary>
        bool InSight(int id, Vector3 heroPos, Vector3 pos, float height)
        {
            float now = Time.unscaledTime;
            if (sight.TryGetValue(id, out var s) && now < s.until) return s.clear;
            Vector3 from = heroPos + Vector3.up * 1.4f;
            Vector3 to = pos + Vector3.up * Mathf.Min(1.2f, height * 0.5f);
            s.clear = !Physics.Linecast(from, to, Layers.WallMask, QueryTriggerInteraction.Ignore);
            s.until = now + SightEvery + (id & 7) * 0.01f;   // spread the checks over frames
            sight[id] = s;
            if (sight.Count > 512) sight.Clear();
            return s.clear;
        }

        Widget CreateWidget()
        {
            var w = new Widget();
            w.bar = new UIBar("EnemyBar", root, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, barSize, new Color(0.8f, 0.1f, 0.1f), "", 12);
            w.name = UIFactory.Text("Name", w.bar.Root, "", 13, new Color(1f, 0.92f, 0.8f));
            var nrt = w.name.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f); nrt.pivot = new Vector2(0.5f, 0f); nrt.anchoredPosition = new Vector2(0f, 2f);
            w.warn = UIFactory.Image("Windup", w.bar.Root, new Color(1f, 0.85f, 0.2f, 0.95f));
            var wrt = w.warn.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(1f, 0.5f); wrt.pivot = new Vector2(0f, 0.5f);
            wrt.anchoredPosition = new Vector2(4f, 0f); wrt.sizeDelta = new Vector2(10f, 10f);
            widgets.Add(w);
            return w;
        }
    }
}
