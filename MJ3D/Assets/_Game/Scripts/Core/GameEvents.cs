using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>Short on-screen message ("Inventory full", "Level 3!"). Shown by the HUD toast.</summary>
    public struct UIMessageEvent
    {
        public string text;
        public Color color;

        public static void Show(string text) => EventBus.Publish(new UIMessageEvent { text = text, color = Color.white });
        public static void Show(string text, Color color) => EventBus.Publish(new UIMessageEvent { text = text, color = color });
        public static void Warn(string text) => Show(text, new Color(1f, 0.55f, 0.45f));
    }

    public struct LevelUpEvent { public int level; public int unspentPoints; }

    public struct XpGainedEvent { public int amount; public Vector3 position; }

    /// <summary>Raised when items enter the hero's bag (quests count "collect" objectives from this).</summary>
    public struct ItemPickedUpEvent { public string itemId; public int count; }

    /// <summary>A new in-game day started (shop refresh, day counter, statistics).</summary>
    public struct DayPassedEvent { public int day; }
    /// <summary>The chapter's final quest was turned in.</summary>
    public struct ChapterEndedEvent { public int chapter; }

    /// <summary>Raw food went over a fire (any fire, any chapter); each chapter's story decides what that ticks.</summary>
    public struct FoodCookedEvent { public int count; }

    /// <summary>Ask the screen fade to go dark or clear (collapsing, sleeping).</summary>
    public struct FadeRequestEvent { public bool dark; }
}
