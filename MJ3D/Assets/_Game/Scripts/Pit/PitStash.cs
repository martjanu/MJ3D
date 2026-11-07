using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A collapsed floor's split wall (2026-11-07, <see cref="PitFloors"/>): something glints in the rubble at its foot.
    /// Right-click it and he digs a while; the thing (<see cref="PitWorld.StashOf"/>) comes out at his feet, once.
    /// </summary>
    public class PitStash : MonoBehaviour, IInteractable
    {
        PitManager manager;
        int floor;
        bool digging;

        public static PitStash Make(GameObject crack, PitManager m, int floor, int layer)
        {
            var col = crack.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.3f, 0.45f); col.size = new Vector3(1.4f, 0.8f, 0.9f);   // round the spilled stones
            crack.layer = layer;
            var s = crack.AddComponent<PitStash>();
            s.manager = m; s.floor = floor;
            var glint = new GameObject("Glint").AddComponent<Light>();
            glint.transform.SetParent(crack.transform, false); glint.transform.localPosition = new Vector3(0.2f, 0.25f, 0.5f);
            glint.type = LightType.Point; glint.color = new Color(0.9f, 0.85f, 0.7f); glint.range = 1.2f; glint.intensity = 0.6f; glint.shadows = LightShadows.None;
            return s;
        }

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position + transform.forward * 0.5f;
        public bool CanInteract => manager != null && !manager.Aboard && !digging && !manager.World.Data.stashesFound.Contains(floor);

        public void Interact(Hero hero)
        {
            if (hero == null || !CanInteract || PitHero.Busy) return;
            StartCoroutine(Dig(hero));
        }

        IEnumerator Dig(Hero hero)
        {
            digging = true;
            UIMessageEvent.Show("Something glints between the fallen stones. You start pulling them away...", new Color(0.8f, 0.78f, 0.7f));
            AnimCue.Fire(hero.GetComponentInChildren<Animator>(), "PickUp", "Interact");
            for (int i = 0; i < 3; i++) { Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.4f, Random.Range(1.1f, 1.4f), transform.position); yield return new WaitForSeconds(0.6f); }
            var d = manager.World.Data;
            if (!d.stashesFound.Contains(floor)) d.stashesFound.Add(floor);
            string id = manager.World.StashOf(floor);
            manager.DropOnFloor(floor, hero.transform.position + hero.transform.forward * 0.6f, new DishData { id = id, portions = 1f, sector = -1 });
            UIMessageEvent.Show("Under the stones: " + PitItems.Name(id) + ". Someone hid it here, and never came back for it.", new Color(0.85f, 0.8f, 0.7f));
            var glint = transform.Find("Glint"); if (glint != null) Destroy(glint.gameObject);
            digging = false;
        }
    }
}
