using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>A lantern the hero set down. Lights the area until it is picked up again (right-click).</summary>
    public class PlacedLight : MonoBehaviour, IInteractable
    {
        public ItemInstance Item { get; private set; }
        public int Floor { get; private set; }
        Light light;

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Configure(ItemInstance item, int floor)
        {
            Item = item; Floor = floor;
            var d = item.Definition;
            PropFactory.Primitive(PrimitiveType.Cube, "Base", transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.3f, 0.16f, 0.3f), new Color(0.2f, 0.18f, 0.16f));
            PropFactory.Primitive(PrimitiveType.Cube, "Glass", transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.22f, 0.4f, 0.22f), d.lightColor);
            PropFactory.Primitive(PrimitiveType.Cube, "Cap", transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 0.08f, 0.3f), new Color(0.2f, 0.18f, 0.16f));
            var lg = new GameObject("Light");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            light = lg.AddComponent<Light>();
            light.type = LightType.Point; light.shadows = LightShadows.None;
            light.range = d.lightRange; light.intensity = d.lightIntensity; light.color = d.lightColor;
            gameObject.layer = Layers.Interactable;
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.35f, 0f); col.size = new Vector3(0.5f, 0.7f, 0.5f);
        }

        public void Interact(Hero hero)
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            if (Item.Definition.IsOilLamp) { if (!inv.HoldLantern(Item)) return; }
            else if (inv.Add(Item) <= 0) { UIMessageEvent.Warn("Inventory full"); return; }
            // forget it in this dungeon's own diff (the hold has its own state: it used to stay there and come back every trip)
            var dm = DungeonManager.Current;
            var state = dm != null ? dm.State : null;
            if (state != null)
            {
                var list = state.Floor(Floor).lanterns;
                for (int i = 0; i < list.Count; i++)
                    if ((list[i].Value - transform.position).sqrMagnitude < 0.01f) { list.RemoveAt(i); break; }
            }
            UIMessageEvent.Show("You pick up the " + Item.Definition.displayName + ".");
            Destroy(gameObject);
        }
    }
}
