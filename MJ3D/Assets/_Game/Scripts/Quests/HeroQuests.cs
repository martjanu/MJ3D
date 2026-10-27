using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Quests
{
    /// <summary>Quest state changed (toasts, log refresh).</summary>
    public struct QuestUpdatedEvent { public QuestProgress quest; public int objective; }

    /// <summary>
    /// Feeds game events into the session's <see cref="QuestLog"/> (kills, floors, inventory) and hands out
    /// rewards on turn-in. Lives on the hero.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroQuests : MonoBehaviour
    {
        Hero hero;
        HeroInventory inventory;

        QuestLog Log => World.GameSession.Current != null ? World.GameSession.Current.Quests : null;

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
        }

        void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnKill);
            EventBus.Subscribe<FloorEnteredEvent>(OnFloor);
            EventBus.Subscribe<QuestUpdatedEvent>(OnQuest);
            if (inventory != null) inventory.Changed += OnInventory;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnKill);
            EventBus.Unsubscribe<FloorEnteredEvent>(OnFloor);
            EventBus.Unsubscribe<QuestUpdatedEvent>(OnQuest);
            if (inventory != null) inventory.Changed -= OnInventory;
        }

        /// <summary>A quest with no one to report to is handed in the moment it completes (<see cref="QuestFlow.SelfHandIn"/>).</summary>
        void OnQuest(QuestUpdatedEvent e)
        {
            var q = e.quest;
            if (q == null || q.Def == null || q.State != QuestState.Complete || !QuestFlow.SelfHandIn.Contains(q.Def.id)) return;
            TurnIn(q.Def.id);
        }

        void OnKill(EnemyKilledEvent e) { var l = Log; if (l != null) l.OnKill(e.enemyId); }
        void OnFloor(FloorEnteredEvent e) { var l = Log; if (l != null) l.OnFloorReached(e.floor); }
        void OnInventory() { var l = Log; if (l != null) l.OnInventoryChanged(); }

        /// <summary>Accept a quest from dialogue.</summary>
        public bool Accept(string questId)
        {
            var l = Log;
            var def = Find(questId);
            if (l == null || def == null || !QuestFlow.CanStart(def) || !l.Start(def)) return false;
            UIMessageEvent.Show("New quest: " + def.title + "  (J)", new Color(0.95f, 0.85f, 0.55f));
            if (QuestFlow.SelfHandIn.Contains(def.id) && l.StateOf(def.id) == QuestState.Complete) TurnIn(def.id);   // already done before it was taken
            return true;
        }

        /// <summary>Hand in a complete quest: items are taken, gold/XP/items/rank given.</summary>
        public bool TurnIn(string questId)
        {
            var l = Log;
            var def = Find(questId);
            if (l == null || def == null) return false;
            if (!l.TurnIn(questId, (id, n) => { if (id.Contains("*")) inventory.RemoveMatching(id, n); else { var d = Item(id); if (d != null) inventory.RemoveItems(d, n); } })) return false;
            var r = def.reward;
            if (r.gold > 0) inventory.Bag.AddGold(r.gold);
            if (r.item != null) inventory.Add(new ItemInstance(r.item, Mathf.Max(1, r.itemCount)));
            if (r.xp > 0)
            {
                hero.Stats.AddXp(r.xp);
                EventBus.Publish(new XpGainedEvent { amount = r.xp, position = transform.position + Vector3.up * 2f });
            }
            UIMessageEvent.Show("Quest complete: " + def.title + (r.gold > 0 ? "  +" + r.gold + " gold" : ""), new Color(0.95f, 0.85f, 0.55f));
            if (QuestFlow.AutoNext.TryGetValue(questId, out var next) && l.StateOf(next) == QuestState.Unavailable) Accept(next);   // the story moves on by itself
            if (def.endsChapter)
            {
                var s = World.GameSession.Current;
                if (s != null) s.Flags.Set(Dialogue.StoryFlags.ChapterDone, true);
                EventBus.Publish(new ChapterEndedEvent { chapter = 1 });
            }
            return true;
        }

        public static QuestDefinition Find(string id) => Services.TryGet(out GameDatabase db) ? db.FindQuest(id) : null;
        static ItemDefinition Item(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;
    }
}
