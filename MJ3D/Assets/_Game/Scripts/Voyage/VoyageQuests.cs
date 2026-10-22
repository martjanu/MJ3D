using Ashvale.Coast;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// The side jobs aboard (the crew's dialogues, built by VoyageBuilder, start and finish them) and the things they
    /// send you after. None of them pays in gold or experience — only in what keeps you alive at sea: food, water,
    /// potions. The captain's job pays in a chart of the world.
    /// </summary>
    public static class VoyageQuests
    {
        public const string Galley = "q_ch3_voy_galley", Charm = "q_ch3_voy_charm", Spyglass = "q_ch3_voy_spyglass", Chart = "q_ch3_voy_chart";
        public const string Onions = "item_voy_onions", CharmItem = "item_voy_charm", SpyglassItem = "item_voy_spyglass", ChartCase = "item_voy_chartcase";
        public const string CharmGiven = "ch3_voy_charm_given", ChartFetched = "ch3_voy_chart_fetched";
        /// <summary>The fight: four steps, each a quest of its own as it comes.</summary>
        public const string Boarders = "q_ch3_boarders", Moonbound = "q_ch3_moonbound", HoldShip = "q_ch3_hold_ship", Abandon = "q_ch3_abandon";
        public const string Wave1 = "ch3_wave1", Wave2 = "ch3_wave2", Wave3 = "ch3_wave3", BossDown = "ch3_boss_down", HeldOn = "ch3_ship_held", Escaped = "ch3_escaped";

        /// <summary>The finds on deck: a sack of onions down the main hatch, the bosun's spyglass up by the bell.</summary>
        public static void PlaceFinds(VoyageManager v)
        {
            Find(v, "voy_onions", "a sack in the hatchway", new Vector3(1.3f, -12.2f, 0f), Onions, new Color(0.55f, 0.42f, 0.26f), new Vector3(0.7f, 0.5f, 0.6f),
                 "A sack of onions, wedged where the cook swore it wasn't.");
            Find(v, "voy_spyglass", "a brass spyglass", new Vector3(2.2f, -29.2f, 2.8f), SpyglassItem, new Color(0.8f, 0.62f, 0.25f), new Vector3(0.12f, 0.12f, 0.6f),
                 "A brass spyglass, rolled up against the bell's frame. Someone's been watching the horizon.");
        }

        static void Find(VoyageManager v, string id, string label, Vector3 blender, string item, Color c, Vector3 size, string note)
        {
            var go = new GameObject("Find - " + id);
            go.transform.SetParent(v.Ship.transform, false);
            go.transform.position = v.OnDeck(blender) + Vector3.up * (size.y * 0.5f);
            go.layer = Layers.Interactable;
            var col = go.AddComponent<BoxCollider>(); col.size = size + new Vector3(0.4f, 0.4f, 0.4f);
            var look = GameObject.CreatePrimitive(size.z > size.x * 2f ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            Object.Destroy(look.GetComponent<Collider>());
            look.transform.SetParent(go.transform, false);
            look.transform.localScale = size.z > size.x * 2f ? new Vector3(size.x, size.z * 0.5f, size.y) : size;
            if (size.z > size.x * 2f) look.transform.localRotation = Quaternion.Euler(90f, 30f, 0f);
            var r = look.GetComponent<Renderer>();
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.3f);
            if (item == SpyglassItem) m.SetFloat("_Metallic", 0.8f);
            r.sharedMaterial = m;
            var st = go.AddComponent<SaltStash>();
            st.id = id; st.label = label; st.itemIds = new[] { item }; st.counts = new[] { 1 }; st.vanish = true; st.note = note; st.range = 2.4f;
        }
    }
}
