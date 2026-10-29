using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>Something left lying in the mountains (a dead traveller's pack, a cache): taken once, for good (a story
    /// flag remembers it). Its model hides once taken.</summary>
    public class FoundItem : MonoBehaviour, IInteractable
    {
        /// <summary>Unique within the chapter (saved as a flag: <c>ch8_found_</c> + id).</summary>
        public string id = "";
        public string[] items = new string[0];
        public int[] counts = new int[0];
        [TextArea] public string message = "";

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Taken;
        bool Taken => GreyspineStory.Has("ch8_found_" + id);

        void Start() { if (Taken) gameObject.SetActive(false); }

        public void Interact(Hero hero)
        {
            if (Taken || !Services.TryGet(out Items.GameDatabase db)) return;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                var def = db.FindItem(items[i]);
                if (def != null) inv.Add(new Items.ItemInstance(def, i < counts.Length ? Mathf.Max(1, counts[i]) : 1));
            }
            GameSession.Mark("ch8_found_" + id);
            if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message, new Color(0.85f, 0.85f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.7f, 1f);
            gameObject.SetActive(false);
        }
    }
}
