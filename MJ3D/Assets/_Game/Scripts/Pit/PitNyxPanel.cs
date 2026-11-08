using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// Nyx in her nest (2026-11-07, the user: not through talk choices — a window): a line on how she is (her gauges are
    /// at the top, <see cref="PitNyxNeeds"/>) and the four things he holds as icons — both hands and both pockets
    /// (2026-11-08, the user: icons to click, no text list); a click gives it to her (<see cref="PitStory.Feed"/>).
    /// Fed and clean, she mends in the dark on her own; whole, she stands (<see cref="PitStory.CheckUp"/>). Closes with
    /// Esc, the cross, or when he walks off.
    /// </summary>
    public class PitNyxPanel : MonoBehaviour
    {
        public static PitNyxPanel Current { get; private set; }
        static bool escRegistered;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; escRegistered = false; }

        static readonly HandPlace[] Places = { HandPlace.Main, HandPlace.Off, HandPlace.Pocket1, HandPlace.Pocket2 };
        static readonly string[] PlaceLabels = { "Main", "Off", "Pocket 1", "Pocket 2" };
        const float Slot = 64f, Gap = 18f;
        Text state;
        readonly ItemSlotView[] slots = new ItemSlotView[4];

        public static void Open()
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null || PitManager.Current == null) return;
            if (Current != null) { Current.Refresh(); return; }
            if (!escRegistered) { escRegistered = true; GameWindow.RegisterPanel(() => Current != null, Close); }   // Esc closes it
            var root = new GameObject("Nyx Panel", typeof(RectTransform), typeof(Image)).AddComponent<PitNyxPanel>();
            root.transform.SetParent(hud.Canvas.transform, false);
            root.Build();
            Current = root;
        }

        public static void Close() { if (Current != null) Destroy(Current.gameObject); }
        void OnDestroy() { if (Current == this) Current = null; }

        void Build()
        {
            var r = (RectTransform)transform;
            float w = Slot * 4f + Gap * 3f + 48f;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(0f, -40f); r.sizeDelta = new Vector2(w, 196f);
            GetComponent<Image>().color = new Color(0.06f, 0.05f, 0.07f, 0.92f);
            var title = UIFactory.Text("Title", transform, "Give to Nyx", 20, new Color(0.85f, 0.75f, 1f), TextAnchor.UpperCenter);
            Place(title.rectTransform, new Vector2(0f, -12f), new Vector2(w - 40f, 28f));
            state = UIFactory.Text("State", transform, "", 14, new Color(0.8f, 0.76f, 0.7f), TextAnchor.UpperCenter);
            Place(state.rectTransform, new Vector2(0f, -42f), new Vector2(w - 24f, 36f));
            for (int i = 0; i < 4; i++)
            {
                var place = Places[i];
                var v = ItemSlotView.Create("Give " + place, transform, Slot, "—");
                var vr = (RectTransform)v.transform;
                vr.anchorMin = vr.anchorMax = vr.pivot = new Vector2(0f, 1f);
                vr.anchoredPosition = new Vector2(24f + i * (Slot + Gap), -84f);
                v.Clicked += _ => { PitStory.Feed(place); Refresh(); };
                slots[i] = v;
                var lab = UIFactory.Text("Where", transform, PlaceLabels[i], 12, new Color(0.7f, 0.66f, 0.6f), TextAnchor.UpperCenter);
                var lr = lab.rectTransform; lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0f, 1f);
                lr.anchoredPosition = new Vector2(24f + i * (Slot + Gap) - 8f, -84f - Slot - 4f); lr.sizeDelta = new Vector2(Slot + 16f, 18f);
            }
            var hint = UIFactory.Text("Hint", transform, "Click a thing to give it to her.", 12, new Color(0.6f, 0.58f, 0.55f), TextAnchor.LowerCenter);
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 0f); hr.anchoredPosition = new Vector2(0f, 8f); hr.sizeDelta = new Vector2(w - 24f, 18f);
            var x = UIFactory.Button("Close", transform, "✕", 18, Close);
            var xr = (RectTransform)x.transform;
            xr.anchorMin = xr.anchorMax = xr.pivot = new Vector2(1f, 1f); xr.anchoredPosition = new Vector2(-8f, -8f); xr.sizeDelta = new Vector2(30f, 30f);
            Refresh();
        }

        static void Place(RectTransform r, Vector2 at, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = at; r.sizeDelta = size;
        }

        float nextRefresh;
        void Update()
        {
            var pm = PitManager.Current; var hero = Hero.Current;
            if (pm == null || hero == null || !hero.IsAlive || PitStory.Has(PitStory.NyxUp) || Cinematics.Cutscene.Active) { Close(); return; }
            if (pm.Nyx != null && Vector3.Distance(hero.transform.position, pm.Nyx.transform.position) > 4.5f) { Close(); return; }
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 0.25f; Refresh(); }
        }

        void Refresh()
        {
            var pm = PitManager.Current;
            if (pm == null) return;
            int f = PitStory.NyxFood, w = PitStory.NyxWater, p = PitStory.NyxPoison, h = PitStory.NyxHealth;
            state.text = p > 0 ? "The poison keeps her down. Something for it."
                       : f < PitStory.NyxFedEnough ? "Clean, but starving. She needs food to mend."
                       : w < PitStory.NyxFedEnough ? "Fed, but parched. She needs water."
                       : h < 100 ? "Fed and clean. In the dark she mends, slowly — let her rest."
                       : "She's whole.";
            var d = pm.World.Data;
            for (int i = 0; i < 4; i++) slots[i].Set(PitThings.Shown(PitItems.At(d, Places[i])));
        }
    }
}
