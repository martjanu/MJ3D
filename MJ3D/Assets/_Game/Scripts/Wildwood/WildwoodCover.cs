using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A bush or a stand of tall grass the hero can hide in: inside its radius (and not running) he's unseen until a hunter
    /// is almost on him (<see cref="Stealth.HiddenByCover"/>). All of them are checked against the hero once a frame by
    /// <see cref="HeroHidden"/>.
    /// </summary>
    public class WildwoodCover : MonoBehaviour, IInteractable
    {
        public float radius = 1.4f;
        /// <summary>A thick bush: he can also lie down in it and sleep the hours away.</summary>
        public bool thick;
        /// <summary>What the sleep window calls it ("Thick Bush", "Hut Bed").</summary>
        public string label = "Thick Bush";

        /// <summary>A bed under a roof (a hut's, the eel-catcher's spare one): slept in, but no hiding place.</summary>
        public bool IsBed => label != null && label.EndsWith("Bed");
        /// <summary>A thick bush is a hiding place too (the user, 2026-11-15: "the places I can sleep in count as hiding
        /// places as well; only over a bed no icon"): he crawls in, lies hidden, and may sleep there; it carries the
        /// hiding places' mark, seen from afar. Added when the bush wakes (never saved in the scene).</summary>
        HidingPlace hide;

        bool started;

        void Start() { started = true; SyncHiding(); }

        /// <summary>Is it a hiding place as it stands now? The forest's covers are pooled (<see cref="ForestStand"/>): the
        /// same object is a thick bush here and a tuft of tall grass there, so the hiding place and its mark are put on
        /// and taken off with what it is (the user, 2026-11-15: "there is a mark but I can't hide": a pooled cover had
        /// kept the mark of the thick bush it had been).</summary>
        void SyncHiding()
        {
            bool want = thick && !IsBed && StarTiers.On;
            if (hide == null) hide = GetComponent<HidingPlace>();
            if (want && hide == null)
            {
                hide = gameObject.AddComponent<HidingPlace>();
                hide.kind = HidingPlace.Kind.ThickBush;
            }
            if (hide == null || hide.kind != HidingPlace.Kind.ThickBush) return;   // (a real hiding place is nobody's to switch off)
            if (want) hide.id = "bush_" + Mathf.RoundToInt(transform.position.x) + "_" + Mathf.RoundToInt(transform.position.z);
            if (hide.enabled != want) hide.enabled = want;
            var mark = transform.Find("Hiding Mark");
            if (mark != null && mark.gameObject.activeSelf != want) mark.gameObject.SetActive(want);
        }

        public float InteractRange => radius + 1.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => thick;
        /// <summary>A thick bush: lie down in it and sleep (the hidden-sleep window).</summary>
        public void Interact(Hero hero)
        {
            if (!thick) return;
            if (hide != null && hide.enabled) { hide.Interact(hero); return; }
            // a hut's bed is only free when nobody who lives there is about (alive and close)
            foreach (var h in HunterSenses.All)
                if (h != null && h.peaceful && !h.IsBody && (h.transform.position - transform.position).sqrMagnitude < 36f)
                { UIMessageEvent.Show("Someone lives here. Not with them in the room.", new Color(0.85f, 0.85f, 0.8f)); return; }
            EventBus.Publish(new ServiceRequestedEvent { serviceId = WildwoodManager.HideSleepService, label = label, at = transform.position });
        }

        static readonly List<WildwoodCover> All = new List<WildwoodCover>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); frame = -1; }

        void OnEnable() { All.Add(this); if (started) SyncHiding(); }
        void OnDisable() => All.Remove(this);

        static int frame = -1;
        static bool hidden;
        static WildwoodCover around;

        /// <summary>The cover the hero is in this frame (null when out in the open, or running).</summary>
        public static WildwoodCover Around { get { Refresh(); return around; } }
        /// <summary>The hero is in cover this frame (walking or still; running breaks it).</summary>
        public static bool HeroHidden { get { Refresh(); return hidden; } }

        static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            hidden = false; around = null;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || hero.IsRunning) return;
            Vector3 p = hero.transform.position;
            for (int i = 0; i < All.Count; i++)
            {
                var c = All[i];
                Vector3 d = c.transform.position - p; d.y = 0f;
                if (d.sqrMagnitude <= c.radius * c.radius) { hidden = true; around = c; return; }
            }
        }
    }
}
