using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// The stage clock on screen (Chapter XI, design §14): top centre, the stage's goal in a line under it; red under
    /// 30 seconds, with a tick each second. It counts the <see cref="StageClock"/> it is given and stands still while
    /// the game is paused or a window (the inventory, the map, the quests) is open.
    /// </summary>
    public class MissionClock : MonoBehaviour
    {
        static MissionClock instance;

        StageClock clock;
        Text time, goal, who;
        int lastTickSecond = -1;
        /// <summary>Raised once when the shown clock runs out.</summary>
        public event System.Action Expired;

        public static MissionClock Show(StageClock c, string member, string goalText)
        {
            if (instance == null) instance = Build();
            instance.clock = c;
            instance.who.text = member != null ? MenuStyle.Spaced(member.ToUpperInvariant()) : "";
            instance.goal.text = goalText ?? "";
            instance.lastTickSecond = -1;
            instance.gameObject.SetActive(true);
            return instance;
        }

        public static void Hide() { if (instance != null) { instance.clock = null; instance.gameObject.SetActive(false); } }

        /// <summary>The clock holds still: paused, a window open, a cutscene or dialogue playing, or the body down (the
        /// death screen, before the stage starts again).</summary>
        public static bool Held => PauseMenu.IsOpen || GameWindow.AnyOpen || MapWindow.IsOpen || QuestWindow.IsOpen || DialogueWindow.IsOpen
                                   || StoryScreen.IsOpen || Cinematics.Cutscene.Active
                                   || (Player.Hero.Current != null && !Player.Hero.Current.IsAlive);

        static MissionClock Build()
        {
            var canvas = UIFactory.CreateCanvas("Mission Clock", 40);
            DontDestroyOnLoad(canvas.gameObject);
            var mc = canvas.gameObject.AddComponent<MissionClock>();
            var box = UIFactory.Rect("Box", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(560f, 118f));
            var bg = UIFactory.Image("Back", box, new Color(0f, 0f, 0f, 0.45f));
            UIFactory.Fill(bg.rectTransform);
            mc.who = MenuStyle.Label("Who", box, "", MenuStyle.Display, 16, MenuStyle.TextMuted, TextAnchor.UpperCenter);
            Place(mc.who.rectTransform, 0f, -6f, 26f);
            mc.time = MenuStyle.Label("Time", box, "", MenuStyle.Display, 40, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            Place(mc.time.rectTransform, 0f, -28f, 50f);
            mc.goal = MenuStyle.Label("Goal", box, "", MenuStyle.Body, 22, MenuStyle.TextBody, TextAnchor.UpperCenter);
            Place(mc.goal.rectTransform, 0f, -80f, 32f);
            return mc;
        }

        static void Place(RectTransform rt, float x, float y, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(-20f, h);
        }

        void Update()
        {
            if (clock == null) return;
            if (clock.Tick(Time.deltaTime, Held)) Expired?.Invoke();
            time.text = StageClock.Format(clock.Left);
            time.color = clock.Warning ? MenuStyle.Danger : MenuStyle.TextBright;
            if (clock.Warning)
            {
                int sec = Mathf.CeilToInt(clock.Left);
                if (sec != lastTickSecond && !Held) { lastTickSecond = sec; Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.55f, 1.1f); }
            }
        }
    }
}
