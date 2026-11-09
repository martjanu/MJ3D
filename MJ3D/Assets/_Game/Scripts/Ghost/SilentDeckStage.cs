using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// A deck of the Silent Stair (hold floors 5–7): no sound, no fights. Spirits on their rounds between the deck's
    /// rooms, lockers to hide in along the cabin walls, and a few stores of what you need (sailcloth, oil) in the
    /// chests. Seeded from the floor, so the rounds are the same each visit. The eye on the HUD shows how close the
    /// nearest spirit is to noticing you.
    /// </summary>
    public class SilentDeckStage : MonoBehaviour
    {
        public static SilentDeckStage Build(FloorLayout L, ShipHoldLook look, int masterSeed, Transform parent)
        {
            var go = new GameObject("Silent Deck");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<SilentDeckStage>();
            st.Setup(L, look, masterSeed);
            return st;
        }

        void Setup(FloorLayout L, ShipHoldLook look, int masterSeed)
        {
            var rng = new SeededRandom(masterSeed, "floor:" + L.floor + "/silent");
            // rounds: each ghost walks a loop through three or four of the deck's rooms, in its own part of the ship
            var rooms = new List<Chamber>();
            foreach (var ch in L.chambers) if (ch.radius >= 1.5f && Vector2.Distance(ch.center, L.stairsUp) > 7f) rooms.Add(ch);
            rooms.Sort((a, b) => a.center.x.CompareTo(b.center.x));
            int ghosts = Mathf.Clamp(rooms.Count / 2, 6, 10) + 2 * (L.floor - HoldFloors.SilentFirst);   // plenty of them: the bombs are how you thin them out
            var tints = new[] { new Color(0.62f, 0.8f, 0.95f), new Color(0.7f, 0.9f, 0.85f), new Color(0.78f, 0.75f, 0.95f) };
            var dmS = DungeonManager.Current;
            var diff = dmS != null && dmS.State != null ? dmS.State.Floor(L.floor) : null;
            for (int g = 0; g < ghosts && rooms.Count > 0; g++)
            {
                int from = Mathf.FloorToInt(rooms.Count * g / (float)ghosts);
                int to = Mathf.Min(rooms.Count - 1, Mathf.FloorToInt(rooms.Count * (g + 1) / (float)ghosts) + 1);
                var pick = new List<Vector3>();
                for (int i = from; i <= to; i++) { var p = L.CellToWorld(rooms[i].center); if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) pick.Add(hit.position); }
                if (pick.Count < 2) continue;
                if (rng.Chance(0.5f)) pick.Reverse();
                if (diff != null && diff.killed.Contains(SilentGhost.KillIdBase + g)) continue;   // banished earlier this trip: gone
                var sg = SilentGhost.Spawn(transform, pick.ToArray(), tints[g % tints.Length]);
                sg.id = g; sg.floor = L.floor;
            }
            // lockers against the cabin walls (never in the gangway)
            int yc = Mathf.FloorToInt(L.height * 0.5f);
            var used = new HashSet<Vector2Int>();
            foreach (var e in L.enemies) used.Add(e.cell);
            foreach (var c in L.chests) used.Add(c.cell);
            int lockers = 0;
            int wantLockers = 18 + (L.floor - HoldFloors.SilentFirst) * 3;   // plenty: never far to the next place to hide
            var placed = new List<Vector2Int>();
            for (int tries = 0; tries < 2000 && lockers < wantLockers; tries++)
            {
                var c = new Vector2Int(rng.Range(3, L.width - 3), rng.Range(1, L.height - 1));
                if (!L.IsOpen(c) || used.Contains(c) || Mathf.Abs(c.y - yc) <= 2) continue;
                Vector3 wall = Vector3.zero;
                if (!L.IsOpen(c.x, c.y - 1)) wall = Vector3.back; else if (!L.IsOpen(c.x, c.y + 1)) wall = Vector3.forward; else continue;
                if (Vector2.Distance(c, L.stairsUp) < 3f) continue;
                bool crowded = false;
                foreach (var q in placed) if (Vector2.Distance(q, c) < 4.5f) { crowded = true; break; }
                if (crowded) continue;   // spread out along the whole deck
                placed.Add(c);
                used.Add(c); used.Add(c + Vector2Int.left); used.Add(c + Vector2Int.right);
                Locker(L.CellToWorld(c) + wall * (L.cellSize * 0.5f - 0.35f), -wall, look);
                lockers++;
            }
            if (Eye.Instance == null) new GameObject("Stealth Eye").AddComponent<Eye>();
        }

        void Locker(Vector3 at, Vector3 facing, ShipHoldLook look) => MakeLocker(transform, at, facing, look);

        /// <summary>A tall sailor's locker against a wall, its doors facing out: you can hide in it. Marked with a faint
        /// glow and a little closed-eye sign so you can find it in the dark.</summary>
        public static GameObject MakeLocker(Transform parent, Vector3 at, Vector3 facing, ShipHoldLook look)
        {
            var root = new GameObject("Locker");
            root.layer = Layers.Interactable;
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
            var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0f, 1f, 0f); box.size = new Vector3(1.1f, 2f, 0.7f);
            var wood = look != null ? look.darkWood : null;
            if (World.PropModels.Local("Galleon/GL_HidingCabinet", root.transform) == null)   // the slop-chest cabinet (Blender)
            {
                var body = PropFactory.Primitive(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 1f, 0f), new Vector3(1.1f, 2f, 0.7f), new Color(0.2f, 0.15f, 0.11f));
                if (wood != null) { var r = body.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = wood; }
                PropFactory.Primitive(PrimitiveType.Cube, "Door L", root.transform, new Vector3(-0.27f, 1f, 0.36f), new Vector3(0.5f, 1.9f, 0.03f), new Color(0.28f, 0.21f, 0.15f));
                PropFactory.Primitive(PrimitiveType.Cube, "Door R", root.transform, new Vector3(0.27f, 1f, 0.36f), new Vector3(0.5f, 1.9f, 0.03f), new Color(0.28f, 0.21f, 0.15f));
                PropFactory.Primitive(PrimitiveType.Sphere, "Knob", root.transform, new Vector3(-0.05f, 1f, 0.39f), Vector3.one * 0.06f, new Color(0.5f, 0.4f, 0.2f));
                for (int i = 0; i < 3; i++) PropFactory.Primitive(PrimitiveType.Cube, "Slat", root.transform, new Vector3(0f, 1.5f + i * 0.12f, 0.38f), new Vector3(0.9f, 0.03f, 0.01f), new Color(0.12f, 0.1f, 0.08f));
            }
            var h = root.AddComponent<HidingSpot>(); h.front = new Vector3(0f, 0f, 0.9f);
            HidingSpot.Mark(root.transform, new Vector3(0f, 1.25f, 0.55f));
            return root;
        }

        /// <summary>The eye on the HUD (top centre): opens as a spirit notices you, red while one hunts you.</summary>
        public class Eye : MonoBehaviour
        {
            public static Eye Instance { get; private set; }
            RectTransform root; Image lid, iris; Text label;

            void Awake()
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }

            void Build()
            {
                var hud = FindFirstObjectByType<UI.HUD>();
                if (hud == null) return;
                root = UI.UIFactory.Rect("Stealth Eye", hud.Canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(120f, 70f));
                var spr = Resources.Load<Sprite>("HudIcons/hud_sanity");
                lid = new GameObject("Lid", typeof(RectTransform)).AddComponent<Image>();
                lid.transform.SetParent(root, false); lid.sprite = spr; lid.preserveAspect = true; lid.raycastTarget = false;
                lid.rectTransform.anchorMin = new Vector2(0.5f, 1f); lid.rectTransform.anchorMax = new Vector2(0.5f, 1f); lid.rectTransform.pivot = new Vector2(0.5f, 1f);
                lid.rectTransform.anchoredPosition = Vector2.zero; lid.rectTransform.sizeDelta = new Vector2(48f, 48f);
                lid.color = new Color(1f, 1f, 1f, 0.25f);
                iris = new GameObject("Iris", typeof(RectTransform)).AddComponent<Image>();
                iris.transform.SetParent(root, false); iris.sprite = spr; iris.preserveAspect = true; iris.raycastTarget = false;
                iris.rectTransform.anchorMin = lid.rectTransform.anchorMin; iris.rectTransform.anchorMax = lid.rectTransform.anchorMax; iris.rectTransform.pivot = lid.rectTransform.pivot;
                iris.rectTransform.anchoredPosition = Vector2.zero; iris.rectTransform.sizeDelta = new Vector2(48f, 48f);
                iris.type = Image.Type.Filled; iris.fillMethod = Image.FillMethod.Vertical; iris.fillOrigin = 0; iris.fillAmount = 0f;
                label = UI.UIFactory.Text("Note", root, "", 13, new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperCenter);
                var lr = label.rectTransform; lr.anchorMin = new Vector2(0f, 1f); lr.anchorMax = new Vector2(1f, 1f); lr.pivot = new Vector2(0.5f, 1f);
                lr.anchoredPosition = new Vector2(0f, -50f); lr.sizeDelta = new Vector2(0f, 20f);
            }

            void Update()
            {
                bool show = Stealth.Active && Hero.Current != null && Hero.Current.IsAlive && !Cinematics.Cutscene.Active;
                if (show && root == null) Build();
                if (root == null) return;
                if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
                if (!show) { Stealth.Awareness = 0f; return; }
                float a = Stealth.Awareness;
                Stealth.Awareness = Mathf.Max(0f, a - Time.deltaTime * 0.5f);   // the ghosts push it back up each frame
                bool hunted = Stealth.Chasers > 0;
                bool hidden = Stealth.Hidden != null;
                iris.fillAmount = hunted ? 1f : a;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                iris.color = hunted ? Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(1f, 0.5f, 0.4f), pulse) : Color.Lerp(new Color(0.7f, 0.85f, 0.9f), new Color(1f, 0.85f, 0.4f), a);
                lid.color = new Color(1f, 1f, 1f, hidden ? 0.1f : 0.25f);
                float lit = Stealth.LitRange(Hero.Current);
                label.text = hidden ? "hidden" : hunted ? (Stealth.Chasers == 1 ? "it hunts you" : Stealth.Chasers + " hunt you") : a > 0.5f ? "noticed..." : lit > 6f ? "your light draws them" : lit > 0.01f ? "a small light" : "dark";
            }
        }
    }
}
