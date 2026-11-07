using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The Pit's Blender kit (Art/Resources/PitKit/PK_*.fbx, Blender/tools/pit_kit.py, approved 2026-10-28): loading and
    /// placing its pieces. A piece's front faces +Z and its origin is where it stands (on the floor, or on a wall's face for
    /// the wall pieces). The kit is dressing only: the rooms keep their own invisible box colliders for walking and the
    /// NavMesh; <see cref="Put"/> adds a blocking box only where asked.
    /// </summary>
    public static class PitKit
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        public static GameObject Prefab(string name)
        {
            if (cache.TryGetValue(name, out var p) && p != null) return p;
            p = Resources.Load<GameObject>("PitKit/" + name);
            cache[name] = p;
            return p;
        }

        /// <summary>Is the kit in the build (else the rooms show their stand-in boxes)?</summary>
        public static bool Ready => Prefab("PK_Floor") != null;

        /// <summary>A piece under <paramref name="parent"/>, turned <paramref name="yaw"/> degrees; with
        /// <paramref name="block"/> a box collider of that size standing on its origin, on <paramref name="layer"/>.</summary>
        public static GameObject Put(Transform parent, string name, Vector3 local, float yaw, Vector3? block = null, int layer = 0)
        {
            var src = Prefab(name);
            if (src == null) return null;
            var g = Object.Instantiate(src, parent, false);
            g.name = name;
            g.transform.localPosition = local;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (block.HasValue)
            {
                var col = g.AddComponent<BoxCollider>();
                col.size = block.Value; col.center = new Vector3(0f, block.Value.y / 2f, 0f);
                g.layer = layer;
            }
            return g;
        }

        /// <summary>The model for something a hand can hold (a dish, a drink, a vial, a scroll, a weapon).</summary>
        public static string ItemPiece(string id)
        {
            switch (id)
            {
                case "pit_bread": return "PK_Dish_Bread";
                case "pit_cheese": return "PK_Dish_Cheese";
                case "pit_fish": return "PK_Dish_Fish";
                case "pit_porridge": return "PK_Dish_Porridge";
                case "pit_meat": case PitItems.BlindFish: case PitItems.Corpse: return "PK_Dish_Meat";
                case "pit_fruit": return "PK_Dish_Fruit";
                case "pit_water": return "PK_Jug";
                case "pit_antidote": return "PK_Vial_Green";
                case PitWorld.PureAntidote: return "PK_Vial_Gold";
                case PitWorld.BitterMoss: return "PK_MossBunch";
                case "pit_heal_potion": return "PK_Vial_Red";
                case "pit_shiv": return "PK_Shiv";
                case "pit_bone_club": return "PK_BoneClub";
                case "pit_chain": return "PK_ChainWeapon";
                case PitItems.Rope: return "PK_RopeCoil";
                case "pit_glass_knife": return "PK_GlassKnife";
                case "pit_bone_spear": return "PK_BoneSpear";
                case "pit_chain_flail": return "PK_ChainFlail";
                case PitWorld.PotLid: return "PK_PotLid";
            }
            if (id != null && id.StartsWith("pit_scroll_")) return "PK_Scroll";
            return "PK_Dish_Stew";   // stew, anything new
        }

        /// <summary>How big a held thing is in his hand (its longest side, metres), and whether he holds it along its length
        /// like a weapon (else upright in the palm).</summary>
        public static Player.HeldGear.Held Held(string id)
        {
            var model = Prefab(ItemPiece(id));
            if (model == null || string.IsNullOrEmpty(id)) return default(Player.HeldGear.Held);
            switch (id)
            {
                case "pit_shiv": return new Player.HeldGear.Held(model, 0.4f, true);
                case "pit_bone_club": return new Player.HeldGear.Held(model, 0.7f, true);
                case "pit_chain": return new Player.HeldGear.Held(model, 0.7f, true);
                case "pit_glass_knife": return new Player.HeldGear.Held(model, 0.36f, true);
                case "pit_bone_spear": return new Player.HeldGear.Held(model, 1.3f, true);
                case "pit_chain_flail": return new Player.HeldGear.Held(model, 0.85f, true);
                case PitWorld.PotLid: return new Player.HeldGear.Held(model, 0.4f, false);
                case PitItems.Rope: return new Player.HeldGear.Held(model, 0.42f, false);
                case "pit_water": return new Player.HeldGear.Held(model, 0.34f, false);
                case "pit_antidote": case "pit_heal_potion": case PitWorld.PureAntidote: return new Player.HeldGear.Held(model, 0.2f, false);
                case PitWorld.BitterMoss: return new Player.HeldGear.Held(model, 0.16f, false);
            }
            if (id.StartsWith("pit_scroll_")) return new Player.HeldGear.Held(model, 0.26f, true);
            return new Player.HeldGear.Held(model, 0.32f, false);   // a dish
        }
    }
}
