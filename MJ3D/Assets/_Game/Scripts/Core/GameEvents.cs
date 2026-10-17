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
}
