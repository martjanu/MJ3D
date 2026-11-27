using Ashvale.Canopy;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter X's camp life on the decks: where each person stands (the spots their routines use), the spawner, and
    /// the places that do something: the plans table, the mess table, the kitchen fire, the healer's shelf, the armoury,
    /// Fenn's boats, the training ring, the hammocks, Vaelor's hut; and the things to take below: the apes' resin and
    /// the glow-fungus. Plain shapes until the canopy kit is approved.
    /// </summary>
    public static partial class CanopyBuilder
    {
        static void Camp(Transform root, Transform walk)
        {
            var spots = new GameObject("Spots").transform; spots.SetParent(root, false);
            var props = new GameObject("Camp").transform; props.SetParent(walk, false);

            // ---------------- the spots of the routines
            Spot(spots, "c10_bram_platform", CanopyMap.BramSpot, CanopyMap.Command.Deck);
            Spot(spots, "c10_plans_table", CanopyMap.Command.Point(20f, 6.8f), CanopyMap.PlansTable);
            Spot(spots, "c10_huts", CanopyMap.Huts.Point(200f, 6.5f), CanopyMap.Huts.Deck);
            Spot(spots, "c10_training", CanopyMap.Training.Point(300f, 7.5f), CanopyMap.SparRing);
            Spot(spots, "c10_mess", CanopyMap.Mess.Point(60f, 6.2f), CanopyMap.MessTable);
            Spot(spots, "c10_lookout", CanopyMap.Lookout, CanopyMap.Huts.Point(0f, 30f, CanopyMap.CrownY));
            Spot(spots, "c10_branch", CanopyMap.Training.Point(180f, 8.5f), CanopyMap.Training.Point(180f, 30f));
            Spot(spots, "c10_vaelor_hut", CanopyMap.Huts.Point(80f, 4.6f), CanopyMap.VaelorHut);
            Spot(spots, "c10_armoury", CanopyMap.Armoury.Point(220f, 5f), CanopyMap.ArmouryRack);
            Spot(spots, "c10_kitchen", CanopyMap.Kitchen.Point(30f, 5f), CanopyMap.KitchenFire);
            Spot(spots, "c10_boat_deck", CanopyMap.Armoury.Point(140f, 5f), CanopyMap.BoatDeck);
            Spot(spots, "c10_healer", CanopyMap.Kitchen.Point(180f, 5f), CanopyMap.HealerShelf);

            var spawner = root.gameObject.AddComponent<NpcSpawner>();
            var so = new SerializedObject(spawner);
            so.FindProperty("includeDatabaseResidents").boolValue = false;
            var arr = so.FindProperty("residents");
            arr.arraySize = CampPeople.Count;
            for (int i = 0; i < CampPeople.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = CampPeople[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- the places
            int interact = LayerMask.NameToLayer("Interactable");
            var table = Solid(PrimitiveType.Cube, "Plans Table", props, CanopyMap.PlansTable + Vector3.up * 0.45f, new Vector3(3.2f, 0.9f, 1.8f), plank, wall);
            Skin(table, "CK_PlansTable", CanopyMap.PlansTable, Quaternion.identity, Vector3.one);
            if (!HasKit) Look(PrimitiveType.Cube, "The Plans", props, CanopyMap.PlansTable + Vector3.up * 0.91f, new Vector3(2.8f, 0.02f, 1.5f), BuilderUtil.LitMaterial(MatDir + "/CK_Paper.mat", new Color(0.86f, 0.78f, 0.6f), 0.05f));
            var tableClick = new GameObject("Plans Table (click)"); tableClick.transform.SetParent(table.transform, false);
            tableClick.layer = interact; tableClick.AddComponent<BoxCollider>().size = new Vector3(1.1f, 1.6f, 1.3f);
            tableClick.AddComponent<PlansTable>();

            var mess = Solid(PrimitiveType.Cube, "Mess Table", props, CanopyMap.MessTable + Vector3.up * 0.4f, new Vector3(4f, 0.8f, 1.4f), plank, wall);
            Skin(mess, "CK_MessHall", CanopyMap.MessTable, Quaternion.identity, Vector3.one);
            if (!HasKit) Roof(props, CanopyMap.MessTable, 6.5f, 3.4f);
            Fire(props, CanopyMap.KitchenFire);
            Roof(props, CanopyMap.KitchenFire, 4.5f, 3.2f);
            var shelfRot = Quaternion.LookRotation(CanopyMap.Kitchen.Deck - CanopyMap.HealerShelf);
            var shelf = Solid(PrimitiveType.Cube, "Healer's Shelf", props, CanopyMap.HealerShelf + Vector3.up * 0.9f, new Vector3(2.2f, 1.8f, 0.5f), plank, wall, shelfRot);
            Skin(shelf, "CK_HealerShelf", CanopyMap.HealerShelf, shelfRot, Vector3.one);
            var rackRot = Quaternion.LookRotation(CanopyMap.Armoury.Deck - CanopyMap.ArmouryRack);
            var rack = Solid(PrimitiveType.Cube, "Armoury Rack", props, CanopyMap.ArmouryRack + Vector3.up * 0.9f, new Vector3(2.6f, 1.8f, 0.6f), plank, wall, rackRot);
            Skin(rack, "CK_ArmouryRack", CanopyMap.ArmouryRack, rackRot, Vector3.one);
            Roof(props, CanopyMap.ArmouryRack, 4f, 3f);
            for (int b = 0; b < 2; b++)
            {
                var boat = Solid(PrimitiveType.Cube, "Boat (in pieces)", props, CanopyMap.BoatDeck + new Vector3(b * 1.8f - 0.9f, 0.35f, 0f), new Vector3(1.2f, 0.7f, 4.2f), plank, wall);
                Skin(boat, "CK_BoatHull", CanopyMap.BoatDeck + new Vector3(b * 1.8f - 0.9f, 0f, 0f), Quaternion.identity, new Vector3(0.8f, 1f, 0.8f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 post = CanopyMap.SparRing + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 3.6f;
                LookOr("CK_RingPost", Vector3.one, PrimitiveType.Cylinder, "Ring Post", props, HasKit ? post : post + Vector3.up * 0.4f, new Vector3(0.15f, 0.4f, 0.15f), rope, Quaternion.Euler(0f, a, 0f));
            }
            // the hammocks under a thatch on the Sleeping Tree; the one for the hero is a place to sleep and save
            for (int i = 0; i < 5; i++)
            {
                Vector3 h = CanopyMap.Huts.Point(260f + i * 18f, 6.2f);
                LookOr("CK_Hammock", Vector3.one, PrimitiveType.Cube, "Hammock", props, HasKit ? h : h + Vector3.up * 0.7f, new Vector3(0.9f, 0.12f, 2.1f), rope, Quaternion.LookRotation(CanopyMap.Huts.Deck - h));
            }
            if (Kit("CK_Thatch", props, CanopyMap.Huts.Point(290f, 6.2f), Quaternion.LookRotation(CanopyMap.Huts.Deck - CanopyMap.Huts.Point(290f, 6.2f)), new Vector3(2f, 1.1f, 1.4f)) == null)
                Roof(props, CanopyMap.Huts.Point(290f, 6.2f), 9f, 3.4f);
            var hammock = new GameObject("Your Hammock"); hammock.transform.SetParent(props, false);
            hammock.transform.position = CanopyMap.Hammock + Vector3.up * 0.7f;
            hammock.layer = interact; hammock.AddComponent<BoxCollider>().size = new Vector3(1.2f, 1.2f, 2.2f);
            var sp = hammock.AddComponent<ServicePoint>(); sp.serviceId = HammockService; sp.range = 2.4f;
            // rain barrels, the camp's only water (thirst counts up here): by the kitchen, the hammocks and the spar ring,
            // clear of the bridges
            RainBarrel(props, CanopyMap.Kitchen.Point(110f, 6.4f), interact);
            RainBarrel(props, CanopyMap.Huts.Point(225f, 7f), interact);
            RainBarrel(props, CanopyMap.Training.Point(20f, 8.5f), interact);
            // Vaelor's hut: walls on three sides and a roof, open toward the trunk
            Vector3 vh = CanopyMap.VaelorHut;
            var rot = Quaternion.LookRotation(CanopyMap.Huts.Deck - vh);
            Solid(PrimitiveType.Cube, "Vaelor's Hut", props, vh + rot * new Vector3(0f, 1.2f, -1.6f), new Vector3(3.2f, 2.4f, 0.2f), plank, wall, rot);
            Solid(PrimitiveType.Cube, "Vaelor's Hut", props, vh + rot * new Vector3(-1.6f, 1.2f, 0f), new Vector3(0.2f, 2.4f, 3.2f), plank, wall, rot);
            Solid(PrimitiveType.Cube, "Vaelor's Hut", props, vh + rot * new Vector3(1.6f, 1.2f, 0f), new Vector3(0.2f, 2.4f, 3.2f), plank, wall, rot);
            if (Kit("CK_HutSquare", props, vh, rot, Vector3.one * 0.95f) != null)
            {
                foreach (var rd in props.GetComponentsInChildren<Renderer>()) if (rd.name == "Vaelor's Hut") rd.enabled = false;
            }
            else Roof(props, vh, 3.8f, 2.6f);
            // Bram's platform: a lantern on a post
            Lamp(props, CanopyMap.BramSpot + (CanopyMap.Command.Deck - CanopyMap.BramSpot).normalized * -1.2f);
            Lamp(props, CanopyMap.PlansTable + Vector3.right * 2f);
            Lamp(props, CanopyMap.MessTable + Vector3.forward * 2.5f);

            // ---------------- things to take below
            Pickup(walk, "Howler Resin", "CK_ResinLump", CanopyStory.ApeResin, "ch10_took_resin", CanopyStory.QuestBoats, CanopyMap.ApeTree.Point(200f, CanopyMap.ApeTree.trunk + 0.3f, CanopyMap.MidY + 5.2f),
                   CanopyMap.ApeTree, "You prise a fist of amber resin out of the bark. Something above you howls.", "Amber resin oozes from the bark. Someone in camp might want it.", new Color(0.95f, 0.6f, 0.15f));
            var hol = CanopyMap.Hollow.at;
            var fA = new CanopyMap.Tree { at = hol + new Vector2(-30f, -16f), trunk = 2.6f };
            var fB = new CanopyMap.Tree { at = hol + new Vector2(28f, -22f), trunk = 2.6f };
            string take = "You cut a cap of glow-fungus. It lights your fingers green.", wait = "Glow-fungus, cold and green. Nobody's asked for any.";
            Pickup(walk, "Glow-fungus", "CK_GlowFungus", CanopyStory.GlowFungus, "ch10_took_fungus_1", CanopyStory.QuestEmber, fA.Point(40f, 3.4f, CanopyMap.DeepY - 1.6f), fA, take, wait, new Color(0.4f, 1f, 0.75f));
            Pickup(walk, "Glow-fungus", "CK_GlowFungus", CanopyStory.GlowFungus, "ch10_took_fungus_2", CanopyStory.QuestEmber, fA.Point(250f, 3.4f, CanopyMap.DeepY - 1.6f), fA, take, wait, new Color(0.4f, 1f, 0.75f));
            Pickup(walk, "Glow-fungus", "CK_GlowFungus", CanopyStory.GlowFungus, "ch10_took_fungus_3", CanopyStory.QuestEmber, fB.Point(120f, 3.4f, CanopyMap.DeepY + 1.4f), fB, take, wait, new Color(0.4f, 1f, 0.75f));
        }

        static void Spot(Transform parent, string id, Vector3 at, Vector3 face)
        {
            var s = new GameObject("Spot " + id).AddComponent<NpcSpot>();
            s.transform.SetParent(parent, false);
            s.id = id;
            s.transform.position = at + Vector3.up * 0.05f;
            Vector3 d = face - at; d.y = 0f;
            s.transform.rotation = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        /// <summary>A leaf-thatch roof on four posts over <paramref name="at"/> (it doesn't stop anyone walking).</summary>
        static void Roof(Transform parent, Vector3 at, float size, float height)
        {
            if (Kit("CK_Thatch", parent, at, Quaternion.identity, new Vector3(size / 5f, height / 3.2f, size * 0.8f / 4f)) != null) return;
            Look(PrimitiveType.Cube, "Thatch", parent, at + Vector3.up * height, new Vector3(size, 0.3f, size * 0.8f), thatch);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Look(PrimitiveType.Cylinder, "Roof Post", parent, at + new Vector3(x * size * 0.45f, height / 2f, z * size * 0.36f), new Vector3(0.14f, height / 2f, 0.14f), plank);
        }

        static void Fire(Transform parent, Vector3 at)
        {
            // anyone may cook over it (the hearth's window: "Cook raw food")
            var cook = new GameObject("Kitchen Fire (click)"); cook.transform.SetParent(parent, false);
            cook.transform.position = at + Vector3.up * 0.4f;
            cook.layer = LayerMask.NameToLayer("Interactable"); cook.AddComponent<BoxCollider>().size = new Vector3(1.4f, 0.8f, 1.4f);
            var sp = cook.AddComponent<ServicePoint>(); sp.serviceId = ServicePoint.Hearth; sp.label = CanopyStory.KitchenFireLabel; sp.range = 2.4f;
            LookOr("CK_KitchenFire", Vector3.one, PrimitiveType.Cylinder, "Kitchen Fire Pit", parent, HasKit ? at : at + Vector3.up * 0.15f, new Vector3(1.2f, 0.15f, 1.2f), bark);
            var l = new GameObject("Kitchen Fire Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.position = at + Vector3.up * 1f;
            l.type = LightType.Point; l.range = 8f; l.intensity = 1.6f; l.color = new Color(1f, 0.6f, 0.3f); l.shadows = LightShadows.None;
            l.gameObject.AddComponent<Audio.FireSound>();
        }

        /// <summary>A rain barrel to drink from or fill a waterskin at (the water window).</summary>
        static void RainBarrel(Transform parent, Vector3 at, int interact)
        {
            var g = new GameObject("Rain Barrel"); g.transform.SetParent(parent, false); g.transform.position = at;
            if (Kit("CK_RainBarrel", g.transform, at, Quaternion.identity, Vector3.one) == null)
                Look(PrimitiveType.Cylinder, "Rain Barrel", g.transform, at + Vector3.up * 0.5f, new Vector3(0.9f, 0.5f, 0.9f), plank);
            var click = new GameObject("Rain Barrel (click)"); click.transform.SetParent(g.transform, false);
            click.transform.position = at + Vector3.up * 0.6f;
            click.layer = interact; click.AddComponent<BoxCollider>().size = new Vector3(1f, 1.2f, 1f);
            var sp = click.AddComponent<ServicePoint>(); sp.serviceId = ServicePoint.Fountain; sp.label = CanopyStory.RainBarrelLabel; sp.range = 2.4f;
        }

        static void Lamp(Transform parent, Vector3 at)
        {
            if (Kit("CK_Lantern", parent, at, Quaternion.identity, Vector3.one) == null)
                Look(PrimitiveType.Cylinder, "Lamp Post", parent, at + Vector3.up * 1f, new Vector3(0.12f, 1f, 0.12f), plank);
            var l = new GameObject("Lantern").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.position = at + Vector3.up * 2.1f;
            l.type = LightType.Point; l.range = 7f; l.intensity = 1.1f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None;
            if (HasKit) { l.transform.position = at + Vector3.up * 1.75f; return; }   // the kit's lantern has its own glass
            Look(PrimitiveType.Sphere, "Lantern Glass", parent, at + Vector3.up * 2.1f, Vector3.one * 0.3f, glow);
        }

        /// <summary>Something to take: the kit model <paramref name="kit"/> on the bark of <paramref name="tree"/>, facing out (a
        /// glowing lump when the kit isn't there), under one clickable object that hides when it's taken.</summary>
        static void Pickup(Transform parent, string name, string kit, string item, string flag, string quest, Vector3 at, CanopyMap.Tree tree, string takeLine, string waitLine, Color c)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = at;
            g.layer = LayerMask.NameToLayer("Interactable");
            g.AddComponent<SphereCollider>().radius = 0.75f;
            Vector3 outward = at - new Vector3(tree.at.x, at.y, tree.at.y);
            var face = Quaternion.LookRotation(outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.forward);
            if (Kit(kit, g.transform, at - Vector3.up * 0.2f, face, Vector3.one) == null)
                Look(PrimitiveType.Sphere, name, g.transform, at, new Vector3(0.6f, 0.4f, 0.6f), BuilderUtil.SetEmission(BuilderUtil.LitMaterial(MatDir + "/CK_" + name.Replace(" ", "") + ".mat", c, 0.4f), c * 1.2f));
            var p = g.AddComponent<CanopyPickup>();
            p.itemId = item; p.takenFlag = flag; p.needsQuest = quest; p.takeLine = takeLine; p.notYetLine = waitLine;
        }
    }
}
