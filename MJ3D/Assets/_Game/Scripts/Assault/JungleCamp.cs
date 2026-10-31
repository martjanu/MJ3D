using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// A camp's fire in Chapter XI (design §2, §9, §15): the talk round it, sleep until dawn (it saves), cook what was
    /// hunted, sharpen the weapon for the day ahead, brew the fever herb into a draught. The reed camp has no fire (it
    /// would be seen from the walls): the same place, cold. Opens the service window (<see cref="AssaultStory.CampService"/>).
    /// </summary>
    public class JungleCamp : MonoBehaviour, IInteractable
    {
        /// <summary>Which talk the camp has: 0 the river bank's first night, 1 none (night 1), 2 the reeds' last night.</summary>
        public int talk;
        public bool cold;

        public static JungleCamp Current { get; private set; }

        public float InteractRange => 3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        public UI.TableTalkWindow.Topic[] Topics => talk == 0 ? CampTalk.RiverBank : talk == 2 ? CampTalk.Reeds : null;

        /// <summary>This camp's talk is over (its closing topic said).</summary>
        public bool TalkDone
        {
            get
            {
                var t = Topics;
                if (t == null) return true;
                foreach (var x in t) if (x.closes) return AssaultStory.Has(CampTalk.Flag(x.label));
                return true;
            }
        }

        public void Interact(Hero hero) => EventBus.Publish(new World.ServiceRequestedEvent { serviceId = AssaultStory.CampService, at = transform.position });

        /// <summary>Sit down with the Three and talk (the table-talk window).</summary>
        public void OpenTalk()
        {
            var topics = Topics;
            if (topics == null || UI.TableTalkWindow.IsOpen) return;
            var talked = new System.Collections.Generic.List<string>();
            foreach (var t in topics) if (AssaultStory.Has(CampTalk.Flag(t.label))) talked.Add(t.label);
            UI.TableTalkWindow.Show(topics, talked, CampTalk.Colours, label => AssaultStory.Mark(CampTalk.Flag(label)), null);
        }

        // ---------------- sharpening: a small edge for the day ahead

        public const float SharpenBonus = 0.1f;
        static readonly object SharpenSource = new object();
        public static bool Sharpened { get; private set; }

        /// <summary>A whetstone over the edge: +10 % attack damage until the next camp.</summary>
        public static void Sharpen(Hero hero)
        {
            if (hero == null) return;
            hero.Stats.RemoveModifiersFrom(SharpenSource);
            hero.Stats.AddModifier(new Stats.StatModifier(Stats.Stat.AttackDamage, 0f, SharpenBonus, SharpenSource));
            Sharpened = true;
            Audio.AudioDirector.Play(Audio.SfxKind.Repair, 0.7f, 1.3f, hero.transform.position);
            UIMessageEvent.Show("You work the whetstone along the edge until it bites. (+10 % damage until the next camp.)", new Color(0.85f, 0.9f, 0.95f));
        }

        public static void Unsharpen(Hero hero)
        {
            if (hero != null) hero.Stats.RemoveModifiersFrom(SharpenSource);
            Sharpened = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Sharpened = false; }
    }
}
