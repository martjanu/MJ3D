using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// A compass in the bottom-right corner (the user, 2026-11-01): N, E, S and W round a gold ring, turned with the
    /// camera (Z / X) so the letter at the top is the way the screen looks. It moves up above the minimap while that's
    /// shown. Hidden on the title screen and in cutscenes. Spawns itself once, like the minimap.
    /// </summary>
    public class CompassRose : MonoBehaviour
    {
        const float Size = 112f, Margin = 26f;

        static CompassRose instance;
        RectTransform root, dial;
        readonly RectTransform[] letters = new RectTransform[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (instance != null) return;
            var go = new GameObject("Compass");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CompassRose>();
        }

        void Start()
        {
            var canvas = MenuStyle.CreateCanvas("Compass Canvas", 12, transform);
            root = UIFactory.Rect("Compass", canvas.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin - Size / 2f, Margin + Size / 2f), new Vector2(Size, Size));
            var ring = Disc(root, "Ring", Size, MenuStyle.GoldLine);
            Disc(root, "Face", Size - 8f, new Color(0.06f, 0.05f, 0.05f, 0.82f));
            ring.raycastTarget = false;
            dial = UIFactory.Rect("Dial", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size));
            // the needle: one red arrow pointing north (a pale south half read as an arrow to the south, the user
            // 2026-11-01), with a short dark tail
            Needle(dial, new Color(0.25f, 0.2f, 0.18f), 180f, 0.45f);
            Needle(dial, new Color(0.9f, 0.18f, 0.12f), 0f, 1f);
            var head = UIFactory.Rect("Arrowhead", dial, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, Size * 0.5f - 36f), new Vector2(22f, 22f));
            var hi = head.gameObject.AddComponent<Image>(); hi.sprite = ArrowSprite(); hi.color = new Color(0.9f, 0.18f, 0.12f); hi.raycastTarget = false;
            string[] names = { "N", "E", "S", "W" };
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;   // N up, E right (clockwise from north)
                var r = UIFactory.Rect(names[i], dial, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * (Size * 0.5f - 18f), new Vector2(28f, 28f));
                var t = UIFactory.Text("Letter", r, names[i], i == 0 ? 22 : 18, i == 0 ? new Color(1f, 0.4f, 0.3f) : MenuStyle.Gold);
                t.font = MenuStyle.Display != null ? MenuStyle.Display : t.font; t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
                UIFactory.Fill(t.rectTransform);
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.03f, 0.02f, 0.9f);
                letters[i] = r;
            }
            root.gameObject.SetActive(false);
        }

        static Image Disc(RectTransform parent, string name, float size, Color color)
        {
            var img = UIFactory.Image(name, parent, color); img.raycastTarget = false;
            img.sprite = CircleSprite();
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(size, size); r.anchoredPosition = Vector2.zero;
            return img;
        }

        static Sprite arrow;
        /// <summary>A filled arrowhead pointing up.</summary>
        static Sprite ArrowSprite()
        {
            if (arrow != null) return arrow;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N;
                    float d = 1f - v - Mathf.Abs(u);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d * N * 0.5f) * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            arrow = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return arrow;
        }

        static void Needle(RectTransform dial, Color color, float rot, float length)
        {
            var arm = UIFactory.Rect("Needle", dial, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, (Size * 0.5f - 40f) * length));
            arm.pivot = new Vector2(0.5f, 0f); arm.anchoredPosition = Vector2.zero; arm.localRotation = Quaternion.Euler(0f, 0f, rot);
            var img = arm.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
        }

        static Sprite circle;
        static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(N / 2f - d) * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }

        void LateUpdate()
        {
            if (root == null) return;
            var rig = CameraSystem.IsoCameraRig.Main;
            bool show = rig != null && Player.Hero.Current != null && !World.TitleScene.Active && !Cinematics.Cutscene.Active;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            // up on the dial = up on screen, as the maps turn
            dial.localRotation = Quaternion.Euler(0f, 0f, rig.Yaw);
            var upright = Quaternion.Euler(0f, 0f, -rig.Yaw);
            foreach (var l in letters) l.localRotation = upright;
            float y = Minimap.Showing ? Minimap.TopEdge + 18f + Size / 2f : Margin + Size / 2f;
            root.anchoredPosition = new Vector2(-Margin - Size / 2f, y);
        }
    }
}
