using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A tap in a wall of the Pit (2026-11-06, the user; <see cref="PitWorld.HasTap"/>): it always runs. Right-click it
    /// and he drinks a mouthful — as much water as a jug's (<see cref="PitItems.DrinkWater"/>), but rusty and foul:
    /// <see cref="PitTuning.tapPoison"/> poison with every one. You hear it running as you come near.
    /// </summary>
    public class PitTap : MonoBehaviour, IInteractable
    {
        PitManager manager;

        /// <summary>The tap on this room's wall: the kit's model (a box stand-in without the kit), its click box, its sound.</summary>
        public static PitTap Make(Transform room, PitManager m, bool east, float z, Material stand, int layer)
        {
            float x = east ? PitRoom.RoomHalf : -PitRoom.RoomHalf, yaw = east ? -90f : 90f;
            var at = new Vector3(x, 0f, z);
            GameObject g = PitKit.Ready ? PitKit.Put(room, "PK_Tap", at, yaw, new Vector3(0.9f, 1.4f, 0.7f), layer) : null;
            if (g != null) g.GetComponent<BoxCollider>().center = new Vector3(0f, 0.7f, 0.35f);   // out from the wall, round the trough
            else
            {
                g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.transform.SetParent(room, false);
                g.transform.localPosition = at + new Vector3(east ? -0.35f : 0.35f, 0.4f, 0f);
                g.transform.localScale = new Vector3(0.6f, 0.8f, 0.8f);
                g.GetComponent<Renderer>().sharedMaterial = stand;
                g.layer = layer;
            }
            g.name = "Tap";
            var tap = g.AddComponent<PitTap>();
            tap.manager = m;
            var water = new GameObject("Tap Water").AddComponent<Audio.WaterSound>();
            water.transform.SetParent(g.transform, false);
            water.transform.position = room.TransformPoint(at + new Vector3(east ? -0.45f : 0.45f, 0.5f, 0f));
            water.half = new Vector2(0.15f, 0.15f); water.inner = 1.2f; water.outer = 9f; water.loud = 0.22f;   // a thin stream into a trough
            return tap;
        }

        public float InteractRange => 1.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard;

        public void Interact(Hero hero)
        {
            if (hero == null || manager == null || PitHero.Busy) return;
            string why = PitHero.CantUse(hero, PitWorld.Water);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            manager.StartCoroutine(PitHero.Consume(hero, Drink));
        }

        bool Drink()
        {
            var hero = Hero.Current;
            if (hero == null || manager == null) return false;
            PitHero.Apply(hero, PitUse.Drink, "pit_tap", manager.World.Tuning.tapPoison, manager.World.Tuning);
            UIMessageEvent.Show("Cold, and it tastes of rust. It goes down anyway.", new Color(0.7f, 0.75f, 0.72f));
            return true;
        }
    }
}
