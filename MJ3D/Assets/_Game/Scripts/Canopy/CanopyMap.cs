using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's camp, as numbers the builder, the manager and the cutscenes share. The camp's decks stand at
    /// <see cref="DeckY"/> (about 1 km above the jungle floor at y 0); the crown's lookout above them; the low branches
    /// in two bands below (the middle, where the boars, vipers and apes live; the deep, dark and wet, with the spiders,
    /// the moths and the glow-fungus). Nothing below <see cref="DeepY"/> is ever walked until the fall.
    /// </summary>
    public static class CanopyMap
    {
        public const float DeckY = 1000f, CrownY = 1026f, MidY = 958f, DeepY = 914f;

        /// <summary>A giant tree of the camp: its trunk, and the round deck built round it at <see cref="DeckY"/>.</summary>
        public struct Tree
        {
            public string id, name;
            public Vector2 at;
            public float trunk, deck;
            public Vector3 Deck => new Vector3(at.x, DeckY, at.y);
            public Vector3 Point(float angleDeg, float radius, float y = DeckY)
            {
                float a = angleDeg * Mathf.Deg2Rad;
                return new Vector3(at.x + Mathf.Sin(a) * radius, y, at.y + Mathf.Cos(a) * radius);
            }
        }

        public static readonly Tree Command = new Tree { id = "command", name = "The Command Tree", at = new Vector2(0f, 0f), trunk = 3.2f, deck = 10f };
        public static readonly Tree Mess = new Tree { id = "mess", name = "The Mess Tree", at = new Vector2(32f, 8f), trunk = 2.8f, deck = 8.5f };
        public static readonly Tree Training = new Tree { id = "training", name = "The Training Tree", at = new Vector2(-30f, 10f), trunk = 2.8f, deck = 10.5f };
        public static readonly Tree Kitchen = new Tree { id = "kitchen", name = "The Kitchen Tree", at = new Vector2(20f, -26f), trunk = 2.6f, deck = 8f };
        public static readonly Tree Armoury = new Tree { id = "armoury", name = "The Armoury Tree", at = new Vector2(-22f, -24f), trunk = 2.6f, deck = 8f };
        public static readonly Tree Huts = new Tree { id = "huts", name = "The Sleeping Tree", at = new Vector2(4f, 34f), trunk = 3f, deck = 9f };
        public static readonly Tree[] Camp = { Command, Mess, Training, Kitchen, Armoury, Huts };

        /// <summary>The rope bridges between the decks (index pairs into <see cref="Camp"/>).</summary>
        public static readonly int[,] Bridges = { { 0, 1 }, { 0, 2 }, { 0, 3 }, { 0, 4 }, { 0, 5 }, { 1, 3 }, { 2, 4 }, { 1, 5 } };

        /// <summary>The trees below the camp (the low branches spread from these and the camp's own trunks).</summary>
        public static readonly Tree ApeTree = new Tree { id = "apes", name = "The Howler Tree", at = new Vector2(52f, -40f), trunk = 3.4f, deck = 0f };
        public static readonly Tree BoarTree = new Tree { id = "boars", name = "The Old Fig", at = new Vector2(-52f, -46f), trunk = 3.6f, deck = 0f };
        public static readonly Tree Hollow = new Tree { id = "hollow", name = "The Dark Hollow", at = new Vector2(2f, -66f), trunk = 4f, deck = 0f };
        public static readonly Tree BatTree = new Tree { id = "bats", name = "The Bat Tree", at = new Vector2(58f, 34f), trunk = 3.2f, deck = 0f };
        /// <summary>The deep band's two fungus trees off the Dark Hollow.</summary>
        public static readonly Tree GlowRoots = new Tree { id = "fungus_a", name = "The Glow Roots", at = Hollow.at + new Vector2(-30f, -16f), trunk = 2.6f, deck = 0f };
        public static readonly Tree WebbedFork = new Tree { id = "fungus_b", name = "The Webbed Fork", at = Hollow.at + new Vector2(28f, -22f), trunk = 2.6f, deck = 0f };
        /// <summary>Every giant trunk of the canopy (they all stand from the jungle floor up past the camp).</summary>
        public static readonly Tree[] AllTrees = { Command, Mess, Training, Kitchen, Armoury, Huts, ApeTree, BoarTree, Hollow, BatTree, GlowRoots, WebbedFork };

        // ---------------- places on the decks
        public static Vector3 ArrivalSpot => Command.Point(100f, 7f);
        public static Vector3 PlansTable => Command.Point(0f, 5.5f);
        public static Vector3 BramSpot => Command.Point(330f, 6.5f);
        public static Vector3 MessTable => Mess.Point(90f, 5f);
        public static Vector3 KitchenFire => Kitchen.Point(60f, 5.2f);
        public static Vector3 HealerShelf => Kitchen.Point(200f, 5.5f);
        public static Vector3 ArmouryRack => Armoury.Point(240f, 5.5f);
        public static Vector3 BoatDeck => Armoury.Point(160f, 5.6f);
        public static Vector3 SparRing => Training.Point(270f, 5.5f);
        public static Vector3 Hammock => Huts.Point(300f, 6f);
        public static Vector3 VaelorHut => Huts.Point(60f, 6f);
        public static Vector3 Lookout => new Vector3(Huts.at.x, CrownY, Huts.at.y) + new Vector3(0f, 0f, 3.2f);

        /// <summary>The rope lift: from the kitchen deck down to the middle branches.</summary>
        public static Vector3 LiftTop => Kitchen.Point(150f, Kitchen.deck - 1.2f);
        public static Vector3 LiftFoot => Kitchen.Point(150f, 5.2f, MidY);
        /// <summary>The dark storeroom by the lift's foot (the Ember test).</summary>
        public static Vector3 Storeroom => Kitchen.Point(250f, 11f, MidY);

        /// <summary>0 on the decks and above; up to 1 deep in the low branches (how little daylight gets through).</summary>
        public static float Shade(float y)
        {
            if (y >= DeckY - 6f) return 0f;
            if (y >= MidY - 4f) return Mathf.Lerp(0f, 0.45f, Mathf.InverseLerp(DeckY - 6f, MidY - 4f, y));
            return Mathf.Lerp(0.45f, 0.82f, Mathf.InverseLerp(MidY - 4f, DeepY, y));
        }
    }
}
