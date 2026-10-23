using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dialogue
{
    /// <summary>
    /// Connects dialogue effects and conditions to the real hero: story flags (owned by the session),
    /// gold, items, XP, stats, and opening shop/service windows. Quests are wired in the quests step.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroDialogue : MonoBehaviour, IDialogueWorld
    {
        Hero hero;
        HeroInventory inventory;

        public DialogueRunner Runner { get; private set; }

        StoryFlags Flags => GameSession.Current != null ? GameSession.Current.Flags : fallback;
        readonly StoryFlags fallback = new StoryFlags();

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
            Runner = new DialogueRunner(this);
            DialogueRunner.QuestGate = Quests.QuestFlow.CanStart;   // quests come in story order
        }

        public bool HasFlag(string flag) => Flags.Has(flag);
        public void SetFlag(string flag, bool on)
        {
            Flags.Set(flag, on);
            if (on && GameSession.Current != null) GameSession.Current.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, flag);
        }
        public int Gold => inventory != null ? inventory.Bag.Gold : 0;
        public bool SpendGold(int amount) => inventory != null && inventory.Bag.SpendGold(Economy.HeroTrading.FeeFor(amount));   // Luck talks the price down a little
        public void GiveGold(int amount) { if (inventory != null) inventory.Bag.AddGold(amount); }
        public float Luck => hero.Stats.Get(Stat.Luck);

        ItemDefinition Item(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;

        public int ItemCount(string itemId)
        {
            var def = Item(itemId);
            return def != null && inventory != null ? inventory.Bag.CountOf(def) : 0;
        }

        public bool GiveItem(string itemId, int count)
        {
            var def = Item(itemId);
            if (def == null || inventory == null) return false;
            return inventory.Add(new ItemInstance(def, count)) > 0;
        }

        public bool TakeItem(string itemId, int count)
        {
            var def = Item(itemId);
            return def != null && inventory != null && inventory.RemoveItems(def, count);
        }

        public int QuestState(string questId) => GameSession.Current != null ? GameSession.Current.QuestStateOf(questId) : 0;
        public void StartQuest(string questId) { if (GameSession.Current != null) GameSession.Current.StartQuest(questId); }
        public void CompleteQuest(string questId) { if (GameSession.Current != null) GameSession.Current.CompleteQuest(questId); }

        public void OpenService(string serviceId) => EventBus.Publish(new ServiceRequestedEvent { serviceId = serviceId, point = null });

        public void GiveXp(int amount)
        {
            if (amount <= 0) return;
            hero.Stats.AddXp(amount);
            EventBus.Publish(new XpGainedEvent { amount = amount, position = transform.position + Vector3.up * 2f });
        }
    }
}
