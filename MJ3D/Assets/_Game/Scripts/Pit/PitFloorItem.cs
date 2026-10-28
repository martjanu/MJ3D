using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Something lying on a floor of the Pit (<see cref="FloorItemData"/>): right-click it and the hero picks it up into
    /// a free hand. Built with its floor's room (stand-in shape until step G).
    /// </summary>
    public class PitFloorItem : MonoBehaviour, IInteractable
    {
        FloorItemData data;
        public FloorItemData Data => data;
        PitManager manager;

        public static PitFloorItem Make(Transform room, PitManager m, FloorItemData d, Material mat, int layer)
        {
            if (PitKit.Ready)
            {
                // the kit's model of it, lying where it was left, a box round it to click
                var kg = PitKit.Put(room, PitKit.ItemPiece(d.item.id), new Vector3(d.x, 0.01f, d.z), (d.x * 97f + d.z * 31f) % 360f, new Vector3(0.6f, 0.3f, 0.6f), layer);
                if (kg != null)
                {
                    kg.name = "Lying: " + d.item.id;
                    var ki = kg.AddComponent<PitFloorItem>();
                    ki.data = d; ki.manager = m;
                    return ki;
                }
            }
            var g = GameObject.CreatePrimitive(PitItems.UseOf(d.item.id) == PitUse.Weapon ? PrimitiveType.Capsule : PrimitiveType.Cylinder);
            g.name = "Lying: " + d.item.id;
            g.layer = layer;
            g.transform.SetParent(room, false);
            g.transform.localPosition = new Vector3(d.x, 0.08f, d.z);
            g.transform.localScale = PitItems.IsWeapon(d.item.id) ? new Vector3(0.12f, 0.35f, 0.12f) : new Vector3(0.3f, 0.06f, 0.3f);
            if (PitItems.IsWeapon(d.item.id)) g.transform.localRotation = Quaternion.Euler(90f, 30f, 0f);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            var it = g.AddComponent<PitFloorItem>();
            it.data = d; it.manager = m;
            return it;
        }

        public float InteractRange => 1.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => data != null && manager != null && !manager.Aboard;

        public void Interact(Hero hero)
        {
            string hand = PitItems.Take(manager.World.Data, data.item);
            if (hand == null) { UIMessageEvent.Warn("Your hands are full."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            UIMessageEvent.Show("You pick up the " + PitItems.Name(data.item.id).ToLowerInvariant() + ".", new Color(0.85f, 0.8f, 0.7f));
            if (PitItems.IsEmpty(data.item)) manager.World.Data.floorItems.Remove(data);
            manager.HandsChanged();
            manager.FloorItemsChanged();
        }
    }
}
