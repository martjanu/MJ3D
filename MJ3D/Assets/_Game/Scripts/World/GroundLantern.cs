using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// A lantern the hero set down outside the dungeon (click the lantern in the off-hand slot). It keeps burning
    /// its own oil where it stands and goes dark when the oil is gone. Clicking it picks it up straight back into
    /// the off-hand. Remembered with the scene's dropped sacks (<see cref="WorldStash"/>), so it stays where it was
    /// left, and never "goes missing" like a sack does.
    /// </summary>
    public class GroundLantern : MonoBehaviour, IInteractable
    {
        /// <summary>The title a set-down lantern is saved under among the scene's piles.</summary>
        public const string PileTitle = "@lantern";

        static readonly List<GroundLantern> all = new List<GroundLantern>();
        public static IReadOnlyList<GroundLantern> All => all;

        public ItemInstance Item { get; private set; }
        Light lamp;
        Renderer glass;
        float flicker;

        public float InteractRange => 1.9f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => Item != null;

        public static GroundLantern Place(ItemInstance item, Vector3 position)
        {
            var go = new GameObject("Lantern (set down)");
            go.transform.position = position;
            var g = go.AddComponent<GroundLantern>();
            g.Build(item);
            return g;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Build(ItemInstance item)
        {
            Item = item;
            var d = item.Definition;
            var brass = new Color(0.55f, 0.42f, 0.22f);
            PropFactory.Primitive(PrimitiveType.Cylinder, "Base", transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.3f, 0.04f, 0.3f), brass);
            glass = PropFactory.Primitive(PrimitiveType.Cylinder, "Glass", transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.2f, 0.18f, 0.2f), d.lightColor).GetComponent<Renderer>();
            PropFactory.Primitive(PrimitiveType.Cylinder, "Cap", transform, new Vector3(0f, 0.47f, 0f), new Vector3(0.26f, 0.03f, 0.26f), brass);
            PropFactory.Primitive(PrimitiveType.Cube, "Handle", transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.2f, 0.12f, 0.03f), brass);
            var lg = new GameObject("Light");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            lamp = lg.AddComponent<Light>();
            lamp.type = LightType.Point; lamp.shadows = LightShadows.None;
            lamp.range = d.lightRange; lamp.intensity = d.lightIntensity; lamp.color = d.lightColor;
            gameObject.layer = Layers.Interactable;
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.35f, 0f); col.size = new Vector3(0.6f, 0.7f, 0.6f);
            Refresh();
        }

        void Update()
        {
            if (Item == null) return;
            var d = Item.Definition;
            if (Item.Durability > 0f && d.burnSeconds > 0f)
            {
                if (Item.Wear(Time.deltaTime * d.maxDurability / d.burnSeconds)) UIMessageEvent.Warn("The " + d.displayName + " you left behind has gone out.");
                flicker += Time.deltaTime * 7f;
                lamp.intensity = d.lightIntensity * (1f + Mathf.Sin(flicker) * 0.04f);
            }
            Refresh();
        }

        void Refresh()
        {
            bool lit = Item != null && Item.Durability > 0f;
            if (lamp != null) lamp.enabled = lit;
            if (glass != null) glass.enabled = true;
        }

        public void Interact(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || Item == null) return;
            if (!inv.HoldLantern(Item)) return;
            UIMessageEvent.Show("You pick up the " + Item.Definition.displayName + ".");
            Item = null;
            Destroy(gameObject);
        }
    }
}
