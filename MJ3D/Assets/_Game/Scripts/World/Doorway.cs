using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Right-click target in the world that either takes the hero to another scene (dungeon entrance)
    /// or just shows a message (building doors and the closed south gate until their steps are built).
    /// </summary>
    public class Doorway : MonoBehaviour, IInteractable
    {
        public enum Kind { Message, Travel }

        public Kind kind = Kind.Message;
        [TextArea] public string message;
        public string targetScene;
        public string arrivalId;
        public float range = 2.5f;
        [Tooltip("Only a click right on it counts (no near-miss forgiveness): a room's way out, where a click on the floor nearby must not leave.")]
        public bool exactClickOnly;
        [Tooltip("Only usable once registered at the guild (the dungeon entrance).")]
        public bool requiresRegistration;
        [Tooltip("If set and this story flag is on, the open message is shown instead (the south gate after the chapter).")]
        public string openFlag;
        [TextArea] public string openMessage;
        [Tooltip("A home: the NpcSpot id at this door. While its residents are inside the door is locked.")]
        public string homeSpot;
        [Header("Key (the canyon rope)")]
        [Tooltip("Needs this item the first time; using it sets keyFlag and the way stays open for good.")]
        public string keyItem;
        public string keyFlag;
        [TextArea] public string lockedMessage;
        [TextArea] public string unlockMessage;

        void Start() { if (!string.IsNullOrEmpty(keyFlag) && GameSession.Current != null && GameSession.Current.Flags.Has(keyFlag)) CanyonRope.Build(transform); }

        /// <summary>Locked by a key that the hero doesn't have yet (shows why). True = may pass.</summary>
        bool PassKey(Hero hero)
        {
            var s = GameSession.Current;
            if (string.IsNullOrEmpty(keyFlag) || s == null || s.Flags.Has(keyFlag)) return true;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            Items.ItemDefinition key = null;
            if (inv != null) foreach (var it in inv.AllItems()) if (it.Definition.id == keyItem) { key = it.Definition; break; }
            if (key == null) { UIMessageEvent.Warn(string.IsNullOrEmpty(lockedMessage) ? "You can't get down here." : lockedMessage); return false; }
            s.Flags.Set(keyFlag, true);
            inv.RemoveItems(key, 1);   // used up: the rope stays tied here for good
            CanyonRope.Build(transform);
            if (!string.IsNullOrEmpty(unlockMessage)) UIMessageEvent.Show(unlockMessage, new Color(1f, 0.85f, 0.55f));
            return true;
        }

        /// <summary>Set by a place whose doors keep hours (Vellmark's big buildings, City.OpeningHours): the message for a
        /// door that is shut right now, or null to let you through.</summary>
        public static System.Func<Doorway, string> Locked;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => kind == Kind.Message || (GameSession.Current != null && !GameSession.Current.IsTraveling);

        public void Interact(Hero hero)
        {
            if (requiresRegistration && GameSession.Current != null && !GameSession.Current.IsRegistered)
            {
                UIMessageEvent.Warn("The guild keeps the Hollow sealed to outsiders. Register at the Adventurers' Guild first.");
                return;
            }
            if (!string.IsNullOrEmpty(homeSpot))
            {
                var sleepers = Npc.NpcBrain.InsideAt(homeSpot);
                if (sleepers.Count > 0)
                {
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var n in sleepers) names.Add(n.DisplayName);
                    string who = names.Count == 1 ? names[0] + " is" : string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1] + " are";
                    UIMessageEvent.Warn("Locked and barred for the night. " + who + " asleep inside.");
                    return;
                }
            }
            if (kind == Kind.Travel && Locked != null)
            {
                string shut = Locked(this);
                if (shut != null) { UIMessageEvent.Warn(shut); Audio.AudioDirector.Play(Audio.SfxKind.Lever, 0.45f, 1.3f, transform.position); return; }   // the latch, barred
            }
            if (kind == Kind.Travel && !PassKey(hero)) return;
            if (kind == Kind.Travel && GameSession.Current != null) GameSession.Current.Travel(targetScene, arrivalId);
            else if (!string.IsNullOrEmpty(openFlag) && GameSession.Current != null && GameSession.Current.Flags.Has(openFlag) && !string.IsNullOrEmpty(openMessage)) UIMessageEvent.Show(openMessage, new Color(0.95f, 0.85f, 0.55f));
            else if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message);
        }
    }
}
