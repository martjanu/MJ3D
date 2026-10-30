using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Chapter X: the government's plans laid out on the rebels' table, read like a book (the user's approved sheets in
    /// Docs/Ashvale/Maps, copied to Resources/Plans): the Capital's island, then the Keep floor by floor, its plans and
    /// then its views. Previous / Next or ←/→ turn the page. The war council's cutscene turns it to the page being
    /// talked about (<see cref="ShowPage"/>).
    /// </summary>
    public class PlansBookWindow : GameWindow
    {
        const float W = 980f, H = 800f, PageW = 940f, PageH = 705f;

        /// <summary>The pages in order: Resources/Plans/&lt;name&gt; and its caption.</summary>
        public static readonly string[] Pages =
        {
            "capital_island_map",
            "plan_0_cisterns", "plan_1_great_hall", "plan_2_war", "plan_3_law", "plan_4_magic", "plan_5_throne",
            "view_0_cisterns", "view_1_great_hall", "view_2_war", "view_3_law", "view_4_magic", "view_5_throne",
        };
        public const int Island = 0, FirstPlan = 1, FirstView = 7;

        static readonly string[] Captions =
        {
            "The Capital: the island in the Crown Mere",
            "The Keep · the cisterns (plan)", "The Keep · the Great Hall (plan)", "The Keep · level 1, War (plan)", "The Keep · level 2, Law (plan)",
            "The Keep · level 3, Magic (plan)", "The Keep · the Throne Hall (plan)",
            "The Keep · the cisterns", "The Keep · the Great Hall", "The Keep · level 1, the War Council", "The Keep · level 2, the Courtroom",
            "The Keep · level 3, the Observatory", "The Keep · the Throne Hall",
        };

        static PlansBookWindow instance;
        static int openAt = -1;

        RawImage sheet;
        Text caption, pageNo;
        int shown = -1;

        protected override string WindowTitle => "The Plans";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 0f);
        protected override Vector2 Size => new Vector2(W, H);

        public static bool IsBookOpen => instance != null && instance.IsOpen;

        /// <summary>Open the book at <paramref name="page"/> (made on first use).</summary>
        public static void ShowPage(int page)
        {
            page = Mathf.Clamp(page, 0, Pages.Length - 1);
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                openAt = page;
                instance = hud.gameObject.AddComponent<PlansBookWindow>();
                return;
            }
            if (!instance.IsOpen) instance.Open();
            instance.Show(page);
        }

        public static void CloseBook() { if (instance != null && instance.IsOpen) instance.Close(); }

        protected override void Start()
        {
            instance = this;
            base.Start();
            if (openAt >= 0) { int p = openAt; openAt = -1; Open(); Show(p); }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (instance == this) instance = null;
        }

        protected override void Build(RectTransform content)
        {
            var board = UIFactory.Image("Board", content, new Color(0.24f, 0.14f, 0.08f), false);
            UIFactory.TopLeft(board.rectTransform, 4f, 4f, PageW + 12f, PageH + 12f);
            var go = new GameObject("Sheet", typeof(RectTransform));
            go.transform.SetParent(content, false);
            sheet = go.AddComponent<RawImage>();
            sheet.raycastTarget = false;
            UIFactory.TopLeft(sheet.rectTransform, 10f, 10f, PageW, PageH);
            caption = UIFactory.Text("Caption", content, "", 17, MenuStyle.TextBody, TextAnchor.MiddleCenter);
            caption.font = MenuStyle.BodyItalic;
            UIFactory.TopLeft(caption.rectTransform, 240f, PageH + 26f, W - 520f, 34f);
            pageNo = UIFactory.Text("PageNo", content, "", 14, MenuStyle.TextMuted, TextAnchor.MiddleCenter);
            UIFactory.TopLeft(pageNo.rectTransform, 240f, PageH + 54f, W - 520f, 20f);
            var prev = UIFactory.Button("Prev", content, "< Previous", 15, () => Turn(-1));
            UIFactory.TopLeft((RectTransform)prev.transform, 10f, PageH + 28f, 200f, 34f);
            var next = UIFactory.Button("Next", content, "Next >", 15, () => Turn(1));
            UIFactory.TopLeft((RectTransform)next.transform, W - 30f - 200f, PageH + 28f, 200f, 34f);
        }

        protected override void Refresh() { if (shown < 0) Show(0); }

        void Turn(int dir)
        {
            int p = Mathf.Clamp(shown + dir, 0, Pages.Length - 1);
            if (p == shown) return;
            Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.7f, 0.75f);   // the leaf turning
            Show(p);
        }

        void Show(int p)
        {
            shown = p;
            var tex = Resources.Load<Texture2D>("Plans/" + Pages[p]);
            sheet.texture = tex;
            sheet.color = tex != null ? Color.white : new Color(0.8f, 0.72f, 0.55f);
            caption.text = Captions[p];
            pageNo.text = (p + 1) + " / " + Pages.Length;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            if (UnityEngine.InputSystem.Keyboard.current == null) return;
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k.leftArrowKey.wasPressedThisFrame) Turn(-1);
            else if (k.rightArrowKey.wasPressedThisFrame) Turn(1);
        }
    }
}
