using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// What lies in one of the platform's sectors: each dish with what you can do with it — eat or drink it there (it
    /// takes a moment, and the others may be quicker), drink a potion, try to read a scroll — or take it into a hand.
    /// Nothing goes into an inventory. Rebuilt as the others empty the sector; closes when the platform leaves you.
    /// </summary>
    public class PitSectorPanel : MonoBehaviour
    {
        public static PitSectorPanel Current { get; private set; }
        static bool escRegistered;

        PitManager manager;
        int sector, shownVersion = -1;
        RectTransform root, list;
        Text title;
        readonly List<GameObject> rows = new List<GameObject>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; escRegistered = false; }

        public static void Open(PitManager m, int sector)
        {
            if (Current == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                Current = new GameObject("Pit Sector Panel").AddComponent<PitSectorPanel>();
                Current.transform.SetParent(hud.Canvas.transform, false);
                Current.Build(hud.Canvas.transform);
                if (!escRegistered) { escRegistered = true; GameWindow.RegisterPanel(() => Current != null && Current.IsOpen, () => { if (Current != null) Current.Close(); }); }
            }
            Current.manager = m; Current.sector = sector; Current.shownVersion = -1;
            Current.root.gameObject.SetActive(true);
            Current.title.text = MenuStyle.Spaced(("Sector " + (sector + 1)).ToUpperInvariant());
            Audio.AudioDirector.Play(Audio.SfxKind.UiOpen);
        }

        public void Close()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Build(Transform canvas)
        {
            var content = UIFactory.Window("Sector Window", transform, "Sector", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           new Vector2(260f, 40f), new Vector2(420f, 360f), Close, out root, out title);
            list = content;
            root.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen || manager == null || manager.World == null) return;
            if (!manager.CanUseSectors) { Close(); return; }
            if (shownVersion != manager.Version) Refresh();
        }

        void Refresh()
        {
            shownVersion = manager.Version;
            foreach (var r in rows) Destroy(r);
            rows.Clear();
            float y = 0f;
            foreach (var d in manager.World.Data.platform)
            {
                if (d.sector != sector || d.portions <= 0.001f) continue;
                var dish = d;
                var row = UIFactory.Rect("Row", list, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(392f, 34f));
                rows.Add(row.gameObject);
                var use = PitItems.UseOf(dish.id);
                string amount = use == PitUse.Drink ? "  (" + Mathf.CeilToInt(dish.portions) + " drinks)" : use == PitUse.Eat ? "  ×" + (dish.portions >= 0.95f ? Mathf.RoundToInt(dish.portions).ToString() : "½") : "";
                var label = UIFactory.Text("Name", row, PitItems.Name(dish.id) + amount, 16, new Color(0.9f, 0.86f, 0.76f), TextAnchor.MiddleLeft);
                UIFactory.TopLeft(label.rectTransform, 4f, 0f, 220f, 34f);
                string verb = use == PitUse.Eat ? "Eat" : use == PitUse.Drink ? "Drink" : use == PitUse.Antidote || use == PitUse.Heal ? "Drink" : use == PitUse.Read ? "Read" : null;
                if (verb != null)
                {
                    var b = UIFactory.Button("Use", row, verb, 14, () => UseHere(dish));
                    UIFactory.TopLeft((RectTransform)b.transform, 228f, 3f, 76f, 28f);
                }
                var t = UIFactory.Button("Take", row, "Take", 14, () => Take(dish));
                UIFactory.TopLeft((RectTransform)t.transform, 310f, 3f, 76f, 28f);
                y += 38f;
            }
            if (rows.Count == 0)
            {
                var empty = UIFactory.Text("Empty", list, "Nothing left here. Crumbs and a smear of grease.", 15, new Color(0.7f, 0.68f, 0.62f), TextAnchor.UpperLeft);
                UIFactory.TopLeft(empty.rectTransform, 4f, 4f, 392f, 60f);
                rows.Add(empty.gameObject);
            }
        }

        void UseHere(DishData dish)
        {
            var hero = Hero.Current;
            if (hero == null || PitHero.Busy) return;
            string why = PitHero.CantUse(hero, dish.id);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            var use = PitItems.UseOf(dish.id);
            var tuning = manager.World.Tuning;
            bool OneFromDish()
            {
                if (dish.portions <= 0.001f) return false;
                dish.portions -= Mathf.Min(1f, dish.portions);
                PitHero.Apply(hero, use, dish.id, dish.poison, tuning);
                manager.ContentsChanged();
                return true;
            }
            if (use == PitUse.Eat || use == PitUse.Drink) manager.StartCoroutine(PitHero.Consume(hero, OneFromDish));
            else OneFromDish();
        }

        void Take(DishData dish)
        {
            string hand = PitItems.Take(manager.World.Data, dish);
            if (hand == null) { UIMessageEvent.Warn(PitItems.IsWeapon(dish.id) ? "Your main hand is full." : "Your hands are full."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            UIMessageEvent.Show("You take the " + PitItems.Name(dish.id).ToLowerInvariant() + " in your " + (hand == "main" ? "main" : "off") + " hand.", new Color(0.85f, 0.8f, 0.7f));
            manager.HandsChanged();
            manager.ContentsChanged();
        }
    }
}
