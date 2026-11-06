using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Something lying on a floor of the Pit (<see cref="FloorItemData"/>): right-click it and the hero picks it up into
    /// a free pocket or hand; with more lying there (other things, a body) the loot window opens instead
    /// (<see cref="PitLootPanel"/>). Built with its floor's room (stand-in shape until step G).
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
            // more than this lying here (other things, a body): the loot window, to choose (the user, 2026-11-06)
            var at = manager.FloorPoint(data);
            PitBody near = null;
            foreach (var b in FindObjectsByType<PitBody>(FindObjectsSortMode.None))
            {
                var d = b.transform.position - at; d.y = 0f;
                if (b.Meat > 0.001f && d.sqrMagnitude <= PitLootPanel.GatherRadius * PitLootPanel.GatherRadius) { near = b; break; }
            }
            int lying = 0;
            foreach (var fi in manager.World.Data.floorItems)
            {
                if (fi.floor != data.floor || PitItems.IsEmpty(fi.item)) continue;
                var d = manager.FloorPoint(fi) - at; d.y = 0f;
                if (d.sqrMagnitude <= PitLootPanel.GatherRadius * PitLootPanel.GatherRadius) lying++;
            }
            if (near != null || lying > 1) { PitLootPanel.OpenAt(manager, data.floor, near != null ? near.transform.position : at, near); return; }

            var place = PitItems.Take(manager.World.Data, data.item);
            if (place == null) { UIMessageEvent.Warn(PitItems.IsWeapon(data.item.id) ? "Your main hand is full." : "Your hands and pockets are full."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            UIMessageEvent.Show("You pick up the " + PitItems.Name(data.item.id).ToLowerInvariant() + " (" + PitItems.PlaceName(place.Value) + ").", new Color(0.85f, 0.8f, 0.7f));
            if (PitItems.IsEmpty(data.item)) manager.World.Data.floorItems.Remove(data);
            manager.HandsChanged();
            manager.FloorItemsChanged();
        }
    }
}
