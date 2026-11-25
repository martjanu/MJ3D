using System.Collections.Generic;
using Ashvale.AI;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// An editor tool (Ashvale › Model Viewer, the Dev/ModelViewer scene; not reachable in the game): every model with
    /// its own animations. Left/Right step through the models, Up/Down jump between the groups, and the buttons along the
    /// bottom play the shown model's animations.
    /// <list type="bullet">
    /// <item>People: every prefab under Resources/Visuals with an Animator. The buttons are the clips of its own
    /// controller, played straight on the Animator (a looping preview, no triggers needed).</item>
    /// <item>Creatures and bosses: the <see cref="creatures"/> list (filled from the enemy definitions by the menu),
    /// built the way the game builds them (<see cref="CreatureVisual.Build"/>). Their motion is made in code, so the
    /// buttons are Idle, Walk, Run, Attack, Hit, Die and Bark.</item>
    /// </list>
    /// Drag with the mouse to turn the model, scroll to zoom.
    /// </summary>
    public class ModelViewer : MonoBehaviour
    {
        /// <summary>The creature and boss enemies, one per look (set by the Model Viewer menu).</summary>
        public EnemyDefinition[] creatures = new EnemyDefinition[0];

        class Entry
        {
            public string group, name;
            public GameObject prefab;        // a person
            public EnemyDefinition creature; // or a creature
        }

        static readonly string[] CreatureMoves = { "Idle", "Walk", "Run", "Attack", "Hit", "Die", "Bark" };

        readonly List<Entry> entries = new List<Entry>();
        int index;
        Transform stage, shown;
        Animator animator;
        CreatureVisual creature;
        PlayableGraph graph;
        AnimationClipPlayable clipPlayable;
        AnimationClip playing;
        Camera cam;
        float yaw = 180f, distance = 4f, height = 1f, zoom = 1f;
        Text title, info, nowPlaying;
        RectTransform buttons;
        Vector2 lastMouse;
        bool dragging;

        void Start()
        {
            foreach (var p in Resources.LoadAll<GameObject>("Visuals"))
                if (p.GetComponentInChildren<Animator>(true) != null)
                    entries.Add(new Entry { group = p.name.StartsWith("C4_") ? "Chapter IV" : "People", name = p.name, prefab = p });
            entries.Sort((a, b) => a.group != b.group ? (a.group == "People" ? -1 : 1) : string.CompareOrdinal(a.name, b.name));
            foreach (var d in creatures)
                if (d != null) entries.Add(new Entry { group = "Creatures & bosses", name = d.displayName, creature = d });

            cam = Camera.main;
            stage = new GameObject("Stage").transform;
            BuildUi();
            Show(0);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        // ------------------------------------------------------------------ input

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && entries.Count > 0)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) Show((index + 1) % entries.Count);
                if (kb.leftArrowKey.wasPressedThisFrame) Show((index - 1 + entries.Count) % entries.Count);
                if (kb.downArrowKey.wasPressedThisFrame) Show(GroupStart(+1));
                if (kb.upArrowKey.wasPressedThisFrame) Show(GroupStart(-1));
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                bool overUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                if (mouse.leftButton.wasPressedThisFrame && !overUi) { dragging = true; lastMouse = pos; }
                if (!mouse.leftButton.isPressed) dragging = false;
                if (dragging) { yaw += (pos.x - lastMouse.x) * 0.4f; lastMouse = pos; }
                float scroll = mouse.scroll.ReadValue().y;
                if (!overUi && Mathf.Abs(scroll) > 0.01f) zoom = Mathf.Clamp(zoom * (scroll > 0f ? 0.9f : 1.1f), 0.3f, 3f);
            }
            if (shown != null) shown.rotation = Quaternion.Euler(0f, yaw, 0f);
            // a looping preview: back to the start at the end of the clip
            if (playing != null && clipPlayable.IsValid() && clipPlayable.GetTime() >= playing.length) clipPlayable.SetTime(0);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float d = distance * zoom;
            cam.transform.position = new Vector3(0f, height + d * 0.18f, -d);
            cam.transform.LookAt(new Vector3(0f, height, 0f));
        }

        int GroupStart(int dir)
        {
            if (entries.Count == 0) return 0;
            string g = entries[index].group;
            int i = index;
            for (int n = 0; n < entries.Count; n++)
            {
                i = (i + dir + entries.Count) % entries.Count;
                if (entries[i].group != g) { g = entries[i].group; break; }
            }
            while (true) { int p = (i - 1 + entries.Count) % entries.Count; if (entries[p].group != g || p == i) break; i = p; }
            return i;
        }

        // ------------------------------------------------------------------ the model

        void Show(int i)
        {
            if (entries.Count == 0) { title.text = "No models found"; return; }
            index = i;
            if (graph.IsValid()) graph.Destroy();
            playing = null; animator = null; creature = null;
            if (shown != null) Destroy(shown.gameObject);
            var e = entries[i];
            shown = new GameObject(e.name).transform;
            shown.SetParent(stage, false);
            var moves = new List<string>();
            if (e.prefab != null)
            {
                var v = Instantiate(e.prefab, shown);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                Player.KayKitRig.Ensure(v);
                animator = v.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    animator.applyRootMotion = false;
                    if (animator.runtimeAnimatorController != null)
                        foreach (var c in animator.runtimeAnimatorController.animationClips)
                            if (c != null && !moves.Contains(c.name)) moves.Add(c.name);
                }
                moves.Sort(string.CompareOrdinal);
            }
            else
            {
                shown.localScale = Vector3.one * e.creature.scale;
                creature = CreatureVisual.Build(e.creature.creature, shown, e.creature.color, 1f, e.creature.creatureModel);
                moves.AddRange(CreatureMoves);
            }
            Frame();
            title.text = e.name;
            info.text = e.group + "   ·   " + (index + 1) + " / " + entries.Count + "   ·   " + moves.Count + " animations"
                      + (e.creature != null ? "   ·   " + e.creature.creature + (string.IsNullOrEmpty(e.creature.creatureModel) ? "" : " (" + e.creature.creatureModel + ")") : "");
            FillButtons(moves);
            if (e.prefab != null) { string idle = moves.Find(m => m == "Idle" || m.EndsWith("_Idle")); if (idle != null) Play(idle); else nowPlaying.text = ""; }
            else Play("Idle");
        }

        /// <summary>Height and distance from the model's bounds, so a rat and a golem both fill the view.</summary>
        void Frame()
        {
            var b = new Bounds(shown.position + Vector3.up, Vector3.one * 0.5f);
            bool any = false;
            foreach (var r in shown.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            float size = Mathf.Max(b.size.y, b.size.x * 0.8f, b.size.z * 0.6f, 0.3f);
            // looking a little below the middle, from far enough back, keeps the model above the animation buttons
            height = b.center.y - size * 0.22f;
            distance = size * 3.1f + 0.8f;
            zoom = 1f;
        }

        void Play(string move)
        {
            nowPlaying.text = "Playing: " + move;
            if (animator != null)
            {
                AnimationClip clip = null;
                foreach (var c in animator.runtimeAnimatorController.animationClips) if (c != null && c.name == move) { clip = c; break; }
                if (clip == null) return;
                if (graph.IsValid()) graph.Destroy();
                clipPlayable = AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
                playing = clip;
                return;
            }
            if (creature == null) return;
            switch (move)
            {
                case "Idle": creature.PreviewSpeed = 0f; break;
                case "Walk": creature.PreviewSpeed = 1.5f; break;
                case "Run": creature.PreviewSpeed = 4f; break;
                case "Attack": creature.PreviewSpeed = 0f; creature.PreviewAttack(); break;
                case "Hit": creature.PreviewHit(); break;
                case "Bark": creature.Bark(); break;
                case "Die": creature.PreviewDie(); nowPlaying.text = "Playing: Die (pick the model again to stand it back up)"; break;
            }
        }

        // ------------------------------------------------------------------ the screen

        void BuildUi()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            var canvas = MenuStyle.CreateCanvas("Model Viewer UI", 10, transform);
            var root = (RectTransform)canvas.transform;

            title = MenuStyle.Label("Title", root, "", MenuStyle.Display, 30, MenuStyle.Gold, TextAnchor.UpperCenter, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1000f, 40f));
            info = MenuStyle.Label("Info", root, "", MenuStyle.Body, 18, MenuStyle.TextBody, TextAnchor.UpperCenter, true);
            Place(info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1200f, 26f));
            var help = MenuStyle.Label("Help", root, "← →  model      ↑ ↓  group      drag  turn      scroll  zoom", MenuStyle.Body, 16, MenuStyle.TextMuted, TextAnchor.UpperCenter, true);
            Place(help.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(1200f, 22f));
            nowPlaying = MenuStyle.Label("Playing", root, "", MenuStyle.Body, 18, MenuStyle.TextBright, TextAnchor.LowerCenter, true);
            Place(nowPlaying.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 196f), new Vector2(1200f, 26f));

            // the animations: a scrolling grid along the bottom
            var panel = UIFactory.Image("Animations", root, MenuStyle.Ink, true).rectTransform;
            panel.anchorMin = new Vector2(0f, 0f); panel.anchorMax = new Vector2(1f, 0f); panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = Vector2.zero; panel.sizeDelta = new Vector2(0f, 186f);
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;
            var viewport = UIFactory.Rect("Viewport", panel, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UIFactory.Fill(viewport, 8f);
            viewport.gameObject.AddComponent<RectMask2D>();
            buttons = UIFactory.Rect("Buttons", viewport, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            buttons.anchorMin = new Vector2(0f, 1f); buttons.anchorMax = new Vector2(1f, 1f); buttons.pivot = new Vector2(0.5f, 1f);
            buttons.anchoredPosition = Vector2.zero; buttons.sizeDelta = Vector2.zero;
            var grid = buttons.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150f, 30f); grid.spacing = new Vector2(6f, 6f);
            grid.childAlignment = TextAnchor.UpperCenter;
            buttons.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = buttons;

            var prev = UIFactory.Button("Previous", root, "‹", 34, () => Show((index - 1 + entries.Count) % Mathf.Max(1, entries.Count)));
            Place((RectTransform)prev.transform, new Vector2(0f, 0.55f), new Vector2(60f, 0f), new Vector2(56f, 80f));
            var next = UIFactory.Button("Next", root, "›", 34, () => Show((index + 1) % Mathf.Max(1, entries.Count)));
            Place((RectTransform)next.transform, new Vector2(1f, 0.55f), new Vector2(-60f, 0f), new Vector2(56f, 80f));
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, anchor.y >= 0.99f ? 1f : anchor.y <= 0.01f ? 0f : 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        void FillButtons(List<string> moves)
        {
            for (int i = buttons.childCount - 1; i >= 0; i--) Destroy(buttons.GetChild(i).gameObject);
            foreach (var m in moves)
            {
                string move = m;
                var b = UIFactory.Button(m, buttons, Short(m), 15, () => Play(move));
                var label = b.GetComponentInChildren<Text>();
                if (label != null) { label.resizeTextForBestFit = true; label.resizeTextMinSize = 9; label.resizeTextMaxSize = 15; label.horizontalOverflow = HorizontalWrapMode.Wrap; }
            }
        }

        /// <summary>"Rig|Rig|Rope_Throw" → "Rope_Throw"; the name stays otherwise as the clip has it.</summary>
        static string Short(string clip) => clip.Contains("|") ? clip.Substring(clip.LastIndexOf('|') + 1) : clip;
    }
}
