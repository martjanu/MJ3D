using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Bitter moss in a wet seam of a deep wall (2026-11-07, the user: a way to ease the poison down there, by an item):
    /// right-click it and he tears off a fistful (<see cref="PitWorld.BitterMoss"/>, a little of the poison away when
    /// chewed). Once a day a floor; it grows back overnight (<see cref="PitData.mossPicked"/>).
    /// </summary>
    public class PitMoss : MonoBehaviour, IInteractable
    {
        public const float PickSeconds = 1.5f;
        PitManager manager;
        int floor;

        public void Init(PitManager m, int f) { manager = m; floor = f; Show(); }

        bool Picked => manager != null && manager.World != null && manager.World.Data.mossPicked.Contains(floor);

        void Show() { foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !Picked; }

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint
        {
            get { var p = transform.position + transform.forward * 0.9f; if (manager != null) p.y = manager.FloorCenter(floor).y; return p; }
        }
        public bool CanInteract => manager != null && !manager.Aboard && !Picked;

        public void Interact(Hero hero)
        {
            if (hero == null || PitHero.Busy || !CanInteract) return;
            UIMessageEvent.Show("You work your fingers into the wet seam and tear the moss loose...", new Color(0.65f, 0.75f, 0.5f));
            manager.StartCoroutine(PitHero.Channel(hero, Pick, PickSeconds, "It slips out of your fingers. Try again."));
        }

        bool Pick()
        {
            if (Picked) return false;
            var d = manager.World.Data;
            var place = PitItems.Take(d, new DishData { id = PitWorld.BitterMoss, portions = 1f, sector = -1 });
            if (place == null) { UIMessageEvent.Warn("Your hands and pockets are full."); return true; }
            d.mossPicked.Add(floor);
            manager.HandsChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            UIMessageEvent.Show("A fistful of bitter moss. It stinks of the deep. Chew it when the poison bites.", new Color(0.65f, 0.75f, 0.5f));
            Show();
            return true;
        }
    }
}
