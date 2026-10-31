using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Something to take in Chapter XI's jungle (design §13: food and water for the march, herbs, a few old chests in the
    /// ruins, the old kingdom's carvings): taken once, remembered by its flag (<c>ch11_found_</c> + id).
    /// </summary>
    public class JungleFind : MonoBehaviour, IInteractable
    {
        public string id = "";
        public string[] items = new string[0];
        public int[] counts = new int[0];
        [TextArea] public string message = "";
        /// <summary>A chest (the creak of a lid) rather than something picked (a rustle).</summary>
        public bool chest;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Taken;
        public bool Taken => AssaultStory.Has("ch11_found_" + id);

        void Start() { if (Taken) gameObject.SetActive(false); }

        public void Interact(Hero hero)
        {
            if (Taken || !Services.TryGet(out Items.GameDatabase db) || !hero.TryGetComponent(out HeroInventory inv)) return;
            for (int i = 0; i < items.Length; i++)
            {
                var def = db.FindItem(items[i]);
                if (def != null) inv.Add(new Items.ItemInstance(def, i < counts.Length ? Mathf.Max(1, counts[i]) : 1));
            }
            GameSession.Mark("ch11_found_" + id);
            if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message, new Color(0.85f, 0.9f, 0.75f));
            Audio.AudioDirector.Play(chest ? Audio.SfxKind.Creak : Audio.SfxKind.Gather, 0.7f, 1f, transform.position);
            gameObject.SetActive(false);
        }
    }
}
