using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The way to the quests you track (J → click a quest; the user, 2026-11-01): one gold arrow per quest, pinned to
    /// the screen's edge and pointing where <see cref="QuestWaypoint"/> says to go, with the quest's name and how far.
    /// When the place is on screen the arrow sits over it, pointing down: over the person's head, or over the door of
    /// the building they're in while you're outside it. Click an arrow and the hero walks there himself (any click to
    /// move or a target of your own takes the walk back). Shown only with the place's map in the bag, and never in
    /// cutscenes or with a window open. Added to the Vellmark manager at runtime.
    /// </summary>
    public class QuestCompass : MonoBehaviour
    {
        const float Edge = 70f, Arrive = 4f, WalkArrive = 2.4f;
        static readonly Color Gold = new Color(1f, 0.8f, 0.25f);

        class Pointer { public RectTransform root, arrow; public Text label; public Image img; public string quest, shown; public int shownKey = -1; }
        struct Way { public string quest, title; public Vector3 show, target; public bool entrance; }

        RectTransform canvasRect;
        readonly List<Pointer> pointers = new List<Pointer>();
        readonly List<Way> ways = new List<Way>();
        static Sprite arrowSprite;
        float nextLook;

        /// <summary>
        /// A run the game leads instead of the quests (the city chase; the user, 2026-11-05: "follow an arrow, not a
        /// point"): while set, the tracked quests' arrows step aside and one arrow points at <see cref="LeadAt"/>, shown
        /// with or without the map. Not clickable to walk: you run it yourself.
        /// </summary>
        public static bool Leading;
        public static Vector3 LeadAt;
        public static string LeadTitle = "Run";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Leading = false; LeadTitle = "Run"; }
        // the walk an arrow click started
        string walking; float nextWalk; PlayerMovement listened;

        void Start()
        {
            var canvas = MenuStyle.CreateCanvas("Quest Compass", 20, transform);
            canvasRect = (RectTransform)canvas.transform;
        }

        void OnDestroy() => Listen(null);

        static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            // a soft-edged arrowhead pointing up, drawn once
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N;   // u: -1..1 across, v: 0 bottom .. 1 tip
                    float outer = 1f - v - Mathf.Abs(u);                       // inside the big triangle
                    float notch = 0.22f - v - Mathf.Abs(u) * 0.35f;            // a small bite out of its base
                    float d = Mathf.Min(outer, -notch);
                    byte a = (byte)(Mathf.Clamp01(d * N * 0.5f) * 255f);
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px); tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return arrowSprite;
        }

        Pointer Make()
        {
            var p = new Pointer();
            p.root = UIFactory.Rect("Pointer", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            p.arrow = UIFactory.Rect("Arrow", p.root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            var img = p.arrow.gameObject.AddComponent<Image>();
            img.sprite = ArrowSprite(); img.color = Gold; p.img = img;
            p.arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0.12f, 0.07f, 0.02f, 0.9f);
            p.label = MenuStyle.Label("Name", p.root, "", MenuStyle.Display, 22, Gold, TextAnchor.MiddleCenter);
            p.label.supportRichText = true;
            p.label.gameObject.AddComponent<Outline>().effectColor = new Color(0.08f, 0.05f, 0.02f, 0.95f);
            var lr = p.label.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f); lr.pivot = new Vector2(0.5f, 0.5f); lr.sizeDelta = new Vector2(380f, 56f);
            // the arrow and its name are one button: walk there
            foreach (Graphic g in new Graphic[] { img, p.label })
            {
                g.raycastTarget = true;
                var b = g.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Walk(p.quest));
            }
            pointers.Add(p);
            return p;
        }

        bool Hidden()
        {
            return World.TitleScene.Active || Cinematics.Cutscene.Active || GameWindow.AnythingOpen || (!Leading && !QuestWaypoint.ArrowsHere);
        }

        // ---------------------------------------------------------------- walking there

        void Walk(string quest)
        {
            if (string.IsNullOrEmpty(quest)) return;
            walking = quest; nextWalk = 0f;
            Core.UIMessageEvent.Show("On your way. (Click anywhere to walk on your own.)", new Color(0.9f, 0.85f, 0.6f));
        }

        void StopWalking() => walking = null;

        void Listen(PlayerMovement m)
        {
            if (listened == m) return;
            if (listened != null) { listened.OnGroundClicked -= OnOwnClick; listened.OnTargetClicked -= OnOwnTarget; }
            listened = m;
            if (listened != null) { listened.OnGroundClicked += OnOwnClick; listened.OnTargetClicked += OnOwnTarget; }
        }

        void OnOwnClick(Vector3 _) => StopWalking();
        void OnOwnTarget(Collider _) => StopWalking();

        void TickWalk(Hero hero)
        {
            if (walking == null || Time.unscaledTime < nextWalk) return;
            nextWalk = Time.unscaledTime + 0.5f;
            int i = ways.FindIndex(w => w.quest == walking);
            if (i < 0 || Cinematics.Cutscene.Active || !hero.Movement.AcceptInput) { StopWalking(); return; }
            var way = ways[i];
            Vector3 p = hero.transform.position;
            if (Flat(p, way.target) <= WalkArrive) { StopWalking(); hero.Movement.Stop(); return; }   // there
            Vector3 goal = way.entrance ? way.show : way.target;
            if (way.entrance && Flat(p, goal) <= 1.5f) goal = way.target;   // at the door: on inside
            var agent = hero.Movement.Agent;
            if (agent != null && agent.hasPath && Flat(agent.destination, goal) < 1f) return;   // already on the way
            if (!hero.Movement.MoveTo(goal)) { StopWalking(); Core.UIMessageEvent.Show("You can't find a way there from here.", new Color(1f, 0.75f, 0.55f)); }
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // ---------------------------------------------------------------- the arrows

        void LateUpdate()
        {
            if (canvasRect == null) return;
            var hero = Hero.Current; var cam = Camera.main;
            Listen(hero != null ? hero.Movement : null);
            bool show = hero != null && cam != null && !Hidden();
            if (hero != null && Time.unscaledTime >= nextLook)
            {
                // the places move (people walk their days): look again a few times a second
                nextLook = Time.unscaledTime + 0.25f;
                ways.Clear();
                if (Leading) { StopWalking(); ways.Add(new Way { quest = "", title = LeadTitle, target = LeadAt, show = LeadAt }); }
                else if (QuestWaypoint.ArrowsHere)
                    foreach (var q in QuestWaypoint.TrackedHere())
                        if (QuestWaypoint.Where(q, out var at, out _))
                        {
                            var showAt = QuestWaypoint.Approach(at, hero.transform.position, out bool door);
                            ways.Add(new Way { quest = q.Def.id, title = q.Def.title, target = at, show = showAt, entrance = door });
                        }
            }
            if (Leading && ways.Count == 1 && ways[0].quest == "") ways[0] = new Way { quest = "", title = LeadTitle, target = LeadAt, show = LeadAt };   // the next spot, at once
            if (hero != null) TickWalk(hero);
            int used = 0;
            if (show)
            {
                Vector2 size = canvasRect.rect.size, half = size * 0.5f;
                for (int i = 0; i < ways.Count; i++)
                {
                    var way = ways[i];
                    float dist = Flat(way.target, hero.transform.position);
                    if (dist < Arrive && !Leading) continue;   // you're there (a lead keeps pointing till it moves on)
                    var p = used < pointers.Count ? pointers[used] : Make();
                    used++;
                    p.quest = way.quest;
                    // a lead's arrow isn't a button, and it mustn't take the click meant for the thing under it (the
                    // user, 2026-11-16: the traveller's pack couldn't be taken with its arrow standing over it)
                    bool clickable = !string.IsNullOrEmpty(way.quest);
                    if (p.img.raycastTarget != clickable) { p.img.raycastTarget = clickable; p.label.raycastTarget = clickable; }
                    p.root.gameObject.SetActive(true);
                    // the name and distance: rebuilt only when they change (a new string and a text rebuild every frame made garbage)
                    int metres = Mathf.RoundToInt(dist);
                    int key = metres * 4 + (walking == way.quest ? 2 : 0) + (way.entrance ? 1 : 0);
                    if (p.shown != way.quest || p.shownKey != key) { p.shown = way.quest; p.shownKey = key; p.label.text = (walking == way.quest ? "» " : "") + way.title + "\n<size=18>" + metres + " m" + (way.entrance ? " · the door" : "") + "</size>"; }

                    // over the person's head (or the door), as high as a head
                    Vector3 sp = cam.WorldToScreenPoint(way.show + Vector3.up * (way.entrance ? 3f : 2.3f));
                    bool behind = sp.z < 0f;
                    Vector2 c = new Vector2(sp.x / Screen.width * size.x - half.x, sp.y / Screen.height * size.y - half.y);
                    if (behind) c = -c;
                    bool onScreen = !behind && Mathf.Abs(c.x) < half.x - Edge && Mathf.Abs(c.y) < half.y - Edge;
                    float bob = Mathf.Sin(Time.unscaledTime * 4f + i) * 6f;
                    if (onScreen)
                    {
                        // over the place itself, pointing down at it
                        p.root.anchoredPosition = c + new Vector2(0f, 34f + bob);
                        p.arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
                        p.label.rectTransform.anchoredPosition = new Vector2(0f, 58f);
                    }
                    else
                    {
                        // pinned to the edge, along the line from the screen's centre
                        Vector2 dir = c.sqrMagnitude > 0.01f ? c.normalized : Vector2.up;
                        float sx = (half.x - Edge) / Mathf.Max(0.0001f, Mathf.Abs(dir.x)), sy = (half.y - Edge) / Mathf.Max(0.0001f, Mathf.Abs(dir.y));
                        p.root.anchoredPosition = dir * Mathf.Min(sx, sy) - dir * bob;
                        p.arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                        p.label.rectTransform.anchoredPosition = -dir * 66f;   // the name on the inside of the arrow
                    }
                }
            }
            for (int i = used; i < pointers.Count; i++) pointers[i].root.gameObject.SetActive(false);
        }
    }
}
