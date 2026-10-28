using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// The Pit's stand-in for the inventory: the hero's two hands, bottom left above the needs. Each shows what it holds,
    /// with Use (eat, drink, read — keys 1 and 2) and Put down. Above them, while the platform is within reach, a button
    /// to jump onto it — and, riding, to step off at the floor it waits at.
    /// </summary>
    public class PitHandsHud : MonoBehaviour
    {
        PitManager manager;
        Text mainText, offText;
        Button board;
        Text boardText;
        int shownVersion = -1;

        public static PitHandsHud Make(PitManager m)
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null) return null;
            var h = new GameObject("Pit Hands").AddComponent<PitHandsHud>();
            h.transform.SetParent(hud.Canvas.transform, false);
            h.manager = m;
            h.Build();
            return h;
        }

        void Build()
        {
            var root = UIFactory.Rect("Hands", transform, Vector2.zero, Vector2.zero, new Vector2(24f, 218f), new Vector2(330f, 92f));
            var bg = UIFactory.Image("Background", root, new Color(0.03f, 0.03f, 0.04f, 0.72f), true);
            UIFactory.Fill(bg.rectTransform);
            mainText = Row(root, 0, "Main", () => Use(true), () => PutDown(true));
            offText = Row(root, 1, "Off", () => Use(false), () => PutDown(false));
            board = UIFactory.Button("Board", transform, "Jump onto the platform", 15, OnBoard);
            var br = (RectTransform)board.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.pivot = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0f, 150f); br.sizeDelta = new Vector2(260f, 36f);
            boardText = board.GetComponentInChildren<Text>();
            board.gameObject.SetActive(false);
        }

        Text Row(RectTransform root, int i, string hand, System.Action use, System.Action drop)
        {
            float y = 8f + i * 42f;
            var key = UIFactory.Text("Key", root, "[" + (i + 1) + "]", 14, MenuStyle.Gold, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(key.rectTransform, 8f, y, 30f, 34f);
            var t = UIFactory.Text(hand, root, "", 15, new Color(0.9f, 0.86f, 0.76f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(t.rectTransform, 38f, y, 150f, 34f);
            var u = UIFactory.Button("Use", root, "Use", 13, use);
            UIFactory.TopLeft((RectTransform)u.transform, 190f, y + 3f, 56f, 28f);
            var d = UIFactory.Button("Drop", root, "Put down", 13, drop);
            UIFactory.TopLeft((RectTransform)d.transform, 250f, y + 3f, 72f, 28f);
            return t;
        }

        static string Label(DishData h, string hand)
        {
            if (PitItems.IsEmpty(h)) return hand + ": —";
            var use = PitItems.UseOf(h.id);
            string n = PitItems.Name(h.id);
            if (use == PitUse.Drink) n += " (" + Mathf.CeilToInt(h.portions) + ")";
            else if (use == PitUse.Eat && h.portions < 0.95f) n += " (½)";
            return hand + ": " + n;
        }

        void Update()
        {
            if (manager == null || manager.World == null) return;
            if (shownVersion != manager.Version)
            {
                shownVersion = manager.Version;
                mainText.text = Label(manager.World.Data.heroMain, "Main");
                offText.text = Label(manager.World.Data.heroOff, "Off");
            }
            bool canBoard = manager.CanBoard, canLeave = manager.CanStepOff;
            board.gameObject.SetActive(canBoard || canLeave);
            if (canBoard || canLeave) boardText.text = canBoard ? "Jump onto the platform" : "Step off here";
            if (GameInput.QuickUsePressed(0)) Use(true);
            if (GameInput.QuickUsePressed(1)) Use(false);
            if (GameInput.InventoryPressed) UIMessageEvent.Show("No pack, no pockets. Only your two hands.", new Color(0.8f, 0.75f, 0.65f));
        }

        void OnBoard()
        {
            if (manager.CanBoard) manager.Board(Hero.Current);
            else if (manager.CanStepOff) manager.StepOffNearest();
        }

        void Use(bool main)
        {
            var hero = Hero.Current;
            var d = manager.World.Data;
            var h = main ? d.heroMain : d.heroOff;
            if (hero == null || PitItems.IsEmpty(h) || PitHero.Busy) return;
            string why = PitHero.CantUse(hero, h.id);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            var use = PitItems.UseOf(h.id);
            bool One()
            {
                var u = PitItems.UseOne(d, main, out string id, out float poison);
                if (u == PitUse.None) return false;
                PitHero.Apply(hero, u, id, poison, manager.World.Tuning);
                manager.HandsChanged();
                return true;
            }
            if (use == PitUse.Eat || use == PitUse.Drink) manager.StartCoroutine(PitHero.Consume(hero, One));
            else One();
        }

        void PutDown(bool main) => manager.PutDown(main);
    }
}
