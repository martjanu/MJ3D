using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>Dry fallen wood under the trees: a handful of sticks for a fire. It's there again a day later.</summary>
    public class StickPile : MonoBehaviour, IInteractable
    {
        public const string SticksItem = "item_sticks";
        public int count = 3;
        float readyAtHour = -1f;
        Renderer[] looks;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => Now() >= readyAtHour;

        void Awake() => looks = GetComponentsInChildren<Renderer>();

        static float Now() { var s = World.GameSession.Current; return s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : Time.time / 37.5f; }

        void Update()
        {
            bool show = Now() >= readyAtHour;
            if (looks != null && looks.Length > 0 && looks[0].enabled != show) foreach (var r in looks) r.enabled = show;
        }

        public void Interact(Hero hero)
        {
            if (Now() < readyAtHour) return;
            if (!Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem(SticksItem);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new Items.ItemInstance(def, count)) <= 0) return;
            readyAtHour = Now() + 24f;
            UIMessageEvent.Show("You gather an armful of dry sticks (" + count + ").", new Color(0.85f, 0.75f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 1.1f);
        }
    }
}
