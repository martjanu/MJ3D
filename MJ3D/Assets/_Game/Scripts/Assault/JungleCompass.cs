using Ashvale.CameraSystem;
using Ashvale.Player;
using Ashvale.UI;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// The march's compass and sun bar (design §15): at the top of the screen, an arrow to the day's goal (the next camp;
    /// the ridge first on day 2) with how far it is, and under it the day from dawn to dusk — the sun moving along it,
    /// the camp's mark where the walk should get you (about 75 %). No minimap in the jungle. Shown only while marching.
    /// </summary>
    public class JungleCompass : MonoBehaviour
    {
        static JungleCompass instance;

        RectTransform arrow, sun;
        Text label;
        Image fill;
        CanvasGroup group;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static void Ensure()
        {
            if (instance != null) return;
            var canvas = UIFactory.CreateCanvas("Jungle Compass", 9);
            instance = canvas.gameObject.AddComponent<JungleCompass>();
            instance.Build(canvas.transform);
        }

        void Build(Transform root)
        {
            group = gameObject.AddComponent<CanvasGroup>();
            var box = UIFactory.Rect("Box", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(460f, 86f));
            var bg = UIFactory.Image("Back", box, new Color(0f, 0f, 0f, 0.4f));
            UIFactory.Fill(bg.rectTransform);
            var a = MenuStyle.Label("Arrow", box, "▲", MenuStyle.Body, 30, MenuStyle.Gold, TextAnchor.MiddleCenter);
            arrow = a.rectTransform;
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 1f); arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchoredPosition = new Vector2(-150f, -24f); arrow.sizeDelta = new Vector2(36f, 36f);
            label = MenuStyle.Label("Goal", box, "", MenuStyle.Body, 20, MenuStyle.TextBody, TextAnchor.MiddleLeft);
            var lr = label.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 1f); lr.pivot = new Vector2(0f, 0.5f);
            lr.anchoredPosition = new Vector2(-120f, -24f); lr.sizeDelta = new Vector2(320f, 30f);
            // the day: dawn ... dusk
            var bar = UIFactory.Rect("Day", box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(400f, 12f));
            var barBg = UIFactory.Image("Bar", bar, new Color(0.15f, 0.13f, 0.1f, 0.9f));
            UIFactory.Fill(barBg.rectTransform);
            fill = UIFactory.Image("Fill", bar, new Color(0.95f, 0.75f, 0.35f, 0.85f));
            var fr = fill.rectTransform; fr.anchorMin = new Vector2(0f, 0f); fr.anchorMax = new Vector2(0f, 1f); fr.pivot = new Vector2(0f, 0.5f); fr.sizeDelta = new Vector2(0f, 0f);
            var mark = UIFactory.Image("Camp Mark", bar, new Color(0.85f, 0.95f, 0.75f, 0.95f));
            var mr = mark.rectTransform; mr.anchorMin = mr.anchorMax = new Vector2(0.75f, 0.5f); mr.sizeDelta = new Vector2(3f, 18f);
            var s = MenuStyle.Label("Sun", bar, "☀", MenuStyle.Body, 18, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            sun = s.rectTransform; sun.anchorMin = sun.anchorMax = new Vector2(0f, 0.5f); sun.sizeDelta = new Vector2(24f, 24f);
            var dawn = MenuStyle.Label("Dawn", bar, "dawn", MenuStyle.BodyItalic, 13, MenuStyle.TextMuted, TextAnchor.MiddleRight);
            var dr = dawn.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0f, 0.5f); dr.pivot = new Vector2(1f, 0.5f); dr.anchoredPosition = new Vector2(-6f, 0f); dr.sizeDelta = new Vector2(50f, 18f);
            var dusk = MenuStyle.Label("Dusk", bar, "dusk", MenuStyle.BodyItalic, 13, MenuStyle.TextMuted, TextAnchor.MiddleLeft);
            var ur = dusk.rectTransform; ur.anchorMin = ur.anchorMax = new Vector2(1f, 0.5f); ur.pivot = new Vector2(0f, 0.5f); ur.anchoredPosition = new Vector2(6f, 0f); ur.sizeDelta = new Vector2(50f, 18f);
        }

        void LateUpdate()
        {
            var m = JungleManager.Current;
            var hero = Hero.Current;
            bool show = m != null && hero != null && AssaultStory.Has(AssaultStory.Marching) && !Cinematics.Cutscene.Active && m.ActiveRegion != null;
            group.alpha = show ? 1f : 0f;
            if (!show) return;
            var r = m.ActiveRegion;
            Transform goal = r.ridge != null && !AssaultStory.Has(AssaultStory.RidgeSeen) ? r.ridge : r.exit;
            if (goal != null)
            {
                Vector3 d = goal.position - hero.transform.position; d.y = 0f;
                float camYaw = IsoCameraRig.Main != null ? IsoCameraRig.Main.Yaw : 0f;
                float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - camYaw;
                arrow.localRotation = Quaternion.Euler(0f, 0f, -ang);
                label.text = (goal == r.ridge ? "The ridge" : r.index == AssaultStory.HighForest ? "The shore" : "The next camp") + "  ·  " + Mathf.RoundToInt(d.magnitude) + " m";
            }
            float p = JungleDay.Progress;
            fill.rectTransform.sizeDelta = new Vector2(400f * p, 0f);
            fill.color = p >= MarchDay.LastWarning ? new Color(0.95f, 0.4f, 0.3f, 0.9f) : p >= MarchDay.FirstWarning ? new Color(0.95f, 0.6f, 0.3f, 0.9f) : new Color(0.95f, 0.75f, 0.35f, 0.85f);
            sun.anchoredPosition = new Vector2(400f * p, 2f);
        }
    }
}
