using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Dungeon overlay: "Mossfang Hollow · Floor 2 / Cleared 40%" in the top-right corner, a black fade
    /// while a floor is generated, and a big floor title on arrival.
    /// </summary>
    public class DungeonHud : MonoBehaviour
    {
        Text corner, title, subtitle;
        Image fade;
        float titleStart = -10f;
        int shownFloor = -1, shownPct = -1;
        bool loading;

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            var root = hud.Canvas.transform;
            corner = UIFactory.Text("Floor Info", root, "", 20, new Color(1f, 0.92f, 0.75f), TextAnchor.UpperRight);
            var cr = corner.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(1f, 1f);
            cr.anchoredPosition = new Vector2(-24f, -18f); cr.sizeDelta = new Vector2(420f, 60f);

            fade = UIFactory.Image("Floor Fade", root, Color.black);
            UIFactory.Fill(fade.rectTransform);
            fade.enabled = false;

            title = UIFactory.Text("Floor Title", root, "", 54, new Color(1f, 0.92f, 0.75f, 0f));
            var tr = title.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.7f); tr.sizeDelta = new Vector2(900f, 70f);
            subtitle = UIFactory.Text("Floor Subtitle", root, "Mossfang Hollow", 24, new Color(1f, 1f, 1f, 0f));
            var sr = subtitle.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.7f); sr.anchoredPosition = new Vector2(0f, -50f); sr.sizeDelta = new Vector2(900f, 40f);
        }

        void OnEnable()
        {
            EventBus.Subscribe<FloorLoadingEvent>(OnLoading);
            EventBus.Subscribe<FloorEnteredEvent>(OnEntered);
            EventBus.Subscribe<SceneEnteredEvent>(OnSceneEntered);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<FloorLoadingEvent>(OnLoading);
            EventBus.Unsubscribe<FloorEnteredEvent>(OnEntered);
            EventBus.Unsubscribe<SceneEnteredEvent>(OnSceneEntered);
        }

        void OnLoading(FloorLoadingEvent e)
        {
            loading = true;
            if (fade != null) { fade.enabled = true; fade.color = Color.black; }
        }

        void OnEntered(FloorEnteredEvent e)
        {
            loading = false;
            titleStart = Time.time;
            if (title != null) title.text = DungeonManager.Current != null ? DungeonManager.Current.FloorLabel : "Floor " + e.floor;
            if (subtitle != null) subtitle.text = (Region() + (e.firstVisit ? "" : " · revisited"));
        }

        /// <summary>Location banner when arriving somewhere with a title ("Ashvale").</summary>
        void OnSceneEntered(SceneEnteredEvent e)
        {
            if (string.IsNullOrEmpty(e.title)) return;
            titleStart = Time.time;
            if (title != null) title.text = e.title;
            if (subtitle != null) subtitle.text = e.subtitle;
        }

        void Update()
        {
            if (corner == null) return;
            var dm = DungeonManager.Current;
            if (dm != null && dm.CurrentFloor > 0)
            {
                int pct = Mathf.FloorToInt(dm.ClearedPercent);
                if (dm.CurrentFloor != shownFloor || pct != shownPct)
                {
                    shownFloor = dm.CurrentFloor; shownPct = pct;
                    corner.text = $"{Region()} · {dm.FloorLabel}\nFloor cleared: {shownPct}%";
                }
            }
            else
            {
                shownFloor = 0; shownPct = -1;
                var climate = Desert.DesertClimate.Current;
                string place = TownManager.Current != null ? "Ashvale"
                    : climate != null ? (climate.InVillage ? "Sunwell · The Sunscar" : "The Sunscar" + (climate.Storm ? " · Sandstorm" : ""))
                    : "";
                if (corner.text != place) corner.text = place;
            }

            float t = Time.time - titleStart;
            if (!loading && fade.enabled)
            {
                float a = 1f - Mathf.Clamp01(t / 0.6f);
                fade.color = new Color(0f, 0f, 0f, a);
                if (a <= 0f) fade.enabled = false;
            }
            float ta = t < 0.4f ? t / 0.4f : t < 2.2f ? 1f : Mathf.Clamp01(1f - (t - 2.2f) / 0.8f);
            title.color = new Color(1f, 0.92f, 0.75f, ta);
            subtitle.color = new Color(1f, 1f, 1f, ta * 0.8f);
        }

        static string Region() => DungeonManager.Current != null ? DungeonManager.Current.regionName : "Mossfang Hollow";
    }
}
