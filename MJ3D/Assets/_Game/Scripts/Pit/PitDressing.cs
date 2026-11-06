using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Dressing a floor of the Pit from the kit (build plan step G, "many small details"): every floor gets beds, a
    /// bucket, bowls, chains, moss or bones by its zone, picked and placed from the Pit's seed so a floor looks the same
    /// each time it is built and no two floors alike. The Ledge has game boards and little altars, the Drip lime drips and
    /// rags hung to dry, the Rot hoards, rat holes and barricades, the Hungry blood, stakes and the dead under sheets.
    /// The Bottom and floor 0 are dressed by hand (<see cref="Bottom"/>, <see cref="Kitchen"/>).
    /// </summary>
    public static class PitDressing
    {
        const float RH = PitRoom.RoomHalf;

        class Placer
        {
            readonly SeededRandom rng;
            readonly List<Vector3> taken = new List<Vector3>();
            public Placer(SeededRandom r) { rng = r; }

            /// <summary>A free spot on the floor between the hole and the walls (null when the floor is full).</summary>
            public Vector3? Spot(float clear = 1.3f, float margin = 0.7f)
            {
                float lim = RH - margin;
                for (int t = 0; t < 24; t++)
                {
                    var p = new Vector3(rng.Range(-lim, lim), 0f, rng.Range(-lim, lim));
                    if (Mathf.Abs(p.x) < PitRoom.HoleHalfX + 0.9f && Mathf.Abs(p.z) < PitRoom.HoleHalfZ + 0.9f) continue;
                    bool ok = true;
                    foreach (var q in taken) if ((q - p).sqrMagnitude < clear * clear) { ok = false; break; }
                    if (!ok) continue;
                    taken.Add(p);
                    return p;
                }
                return null;
            }

            /// <summary>A spot on a side or front wall's face (the back wall carries the floor's number), and the turn that
            /// faces a piece's front into the room.</summary>
            public (Vector3 at, float yaw) Wall(float y)
            {
                switch (rng.Range(0, 3))
                {
                    case 0: return (new Vector3(RH - 0.1f, y, rng.Range(-(RH - 2f), RH - 2f)), -90f);
                    case 1: return (new Vector3(-RH + 0.1f, y, rng.Range(-(RH - 2f), RH - 2f)), 90f);
                    default: return (new Vector3(rng.Range(-(RH - 2f), RH - 2f), y, -RH + 0.1f), 0f);
                }
            }
        }

        static void Put(Transform room, Placer at, string piece, SeededRandom rng, float clear = 1.3f, Vector3? block = null, int layer = 0)
        {
            var p = at.Spot(clear);
            if (p.HasValue) PitKit.Put(room, piece, p.Value, rng.Range(0f, 360f), block, layer);
        }

        static void Corner(Transform room, int corner)
        {
            // the moss piece grows toward +x, +z from its corner: turned to fit each corner
            switch (corner & 3)
            {
                case 0: PitKit.Put(room, "PK_Moss", new Vector3(-RH, 0f, -RH), 0f); break;
                case 1: PitKit.Put(room, "PK_Moss", new Vector3(RH, 0f, RH), 180f); break;
                case 2: PitKit.Put(room, "PK_Moss", new Vector3(RH, 0f, -RH), -90f); break;
                default: PitKit.Put(room, "PK_Moss", new Vector3(-RH, 0f, RH), 90f); break;
            }
        }

        static Light Glow(Transform room, Vector3 at, Color c, float intensity, float range)
        {
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(room, false); l.transform.localPosition = at;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        public static void Dress(PitRoom room, PitWorld world, PitZone zone, bool lit, PitRoom.Look look)
        {
            var t = room.transform;
            var rng = new SeededRandom(world.Data.seed, "pit/dress:" + room.Floor);
            var at = new Placer(rng);
            int wall = look.wallLayer;
            bool ledge = zone == PitZone.Ledge, drip = zone == PitZone.Drip, rot = zone == PitZone.Rot, hungry = zone == PitZone.Hungry;

            // where they sleep
            int beds = rng.Range(2, 4);
            for (int i = 0; i < beds; i++)
                Put(t, at, ledge || drip ? (rng.Chance(0.75f) ? "PK_StrawBed" : "PK_RagBed") : (rng.Chance(0.6f) ? "PK_RagBed" : "PK_BlanketHeap"), rng, 2f);
            // what they live with
            if (rng.Chance(0.8f)) Put(t, at, "PK_Bucket", rng);
            for (int i = rng.Range(1, 3); i > 0; i--) Put(t, at, "PK_BowlSpoon", rng, 0.8f);
            if (rng.Chance(0.4f)) Put(t, at, "PK_JugBroken", rng);
            if (rng.Chance(0.4f)) Put(t, at, "PK_Shackles", rng);
            if (rng.Chance(0.6f)) { var w = at.Wall(1.5f); PitKit.Put(t, "PK_WallRing", w.at, w.yaw); }
            if (rng.Chance(hungry ? 0.9f : rot ? 0.6f : 0.2f)) Put(t, at, "PK_Bones", rng);
            if (rng.Chance(hungry ? 0.5f : rot ? 0.2f : 0.05f)) Put(t, at, "PK_Skull", rng, 0.8f);
            if (rng.Chance(ledge ? 0.7f : drip ? 0.4f : 0.15f)) Put(t, at, "PK_Crate", rng, 1.3f, new Vector3(0.5f, 0.5f, 0.5f), wall);
            if (rng.Chance(ledge ? 0.2f : rot ? 0.4f : 0.1f)) Put(t, at, "PK_Chest", rng, 1.5f, new Vector3(0.8f, 0.5f, 0.8f), wall);
            if (rng.Chance(rot ? 0.5f : 0.1f)) Put(t, at, "PK_Boxes", rng, 1.5f, new Vector3(0.9f, 0.7f, 0.9f), wall);
            for (int i = drip ? rng.Range(2, 4) : rng.Chance(rot || hungry ? 0.5f : 0.3f) ? 1 : 0; i > 0; i--) Put(t, at, "PK_Puddle", rng, 1.6f);
            if (drip || rot || rng.Chance(0.3f)) Corner(t, rng.Range(0, 4));
            if (drip && rng.Chance(0.6f)) Corner(t, rng.Range(0, 4));
            if (rng.Chance(drip ? 0.5f : rot ? 0.6f : 0.1f)) Put(t, at, "PK_Mushrooms", rng, 0.8f);
            if (rng.Chance(ledge ? 0.5f : drip ? 0.3f : 0.1f)) Put(t, at, "PK_Candles", rng, 0.8f);

            if (ledge)
            {
                if (rng.Chance(0.5f)) Put(t, at, "PK_GameBoard", rng);
                if (rng.Chance(0.35f)) Put(t, at, "PK_PebbleAltar", rng);
                if (rng.Chance(0.3f)) Put(t, at, "PK_RagDoll", rng, 0.8f);
            }
            else if (drip)
            {
                // lime grown up from the floor where the water drips, in its puddle (the camera looks down through the
                // ceilings, so nothing can hang from them), and rags drying along a wall
                for (int i = rng.Range(2, 5); i > 0; i--)
                {
                    var p = at.Spot(1.2f, 0.6f);
                    if (!p.HasValue) continue;
                    PitKit.Put(t, "PK_Puddle", p.Value, rng.Range(0f, 360f));
                    var lime = PitKit.Put(t, "PK_DripStone", p.Value + new Vector3(0f, -0.02f, 0f), 0f);
                    if (lime != null) lime.transform.localRotation = Quaternion.Euler(180f, rng.Range(0f, 360f), 0f);   // standing up
                }
                if (rng.Chance(0.5f))
                {
                    bool east = rng.Chance(0.5f);   // the string runs 2.4 m along the wall from its first peg
                    PitKit.Put(t, "PK_RagLine", new Vector3(east ? RH - 0.1f : -RH + 0.1f, 2.2f, east ? rng.Range(1.6f, RH - 2.5f) : rng.Range(-(RH - 2.5f), -1.6f)), east ? -90f : 90f);
                }
            }
            else if (rot)
            {
                if (rng.Chance(0.7f)) Put(t, at, "PK_FoodHeap", rng);
                if (rng.Chance(0.6f)) { var w = at.Wall(0f); PitKit.Put(t, "PK_RatHole", w.at, w.yaw); }
                if (rng.Chance(0.5f)) Put(t, at, "PK_RatNest", rng);
                if (rng.Chance(0.4f))
                {
                    var w = at.Wall(0f);
                    PitKit.Put(t, "PK_Barricade", w.at + Quaternion.Euler(0f, w.yaw, 0f) * new Vector3(0f, 0f, 0.6f), w.yaw, new Vector3(1.6f, 0.9f, 0.5f), wall);
                }
            }
            else if (hungry)
            {
                if (rng.Chance(0.5f)) PitKit.Put(t, "PK_Stakes", new Vector3(rng.Range(-(RH - 2f), RH - 2f), 0f, -RH + 0.5f), 0f);
                if (rng.Chance(0.7f)) Put(t, at, "PK_BloodStain", rng, 1.2f);
                if (rng.Chance(0.5f)) Put(t, at, "PK_DragMarks", rng, 2f);
                if (rng.Chance(0.3f)) Put(t, at, "PK_SheetBody", rng, 2f);
                if (rng.Chance(0.6f)) Put(t, at, "PK_BonePile", rng);
                if (!lit && rng.Chance(0.4f))
                {
                    // the Hungry's only light, on some floors: a dying lamp on the ground in a corner, a small dim pool
                    float sx = rng.Chance(0.5f) ? -1f : 1f, sz = rng.Chance(0.5f) ? -1f : 1f;
                    var p = new Vector3(sx * (RH - 0.7f), 0f, sz * (RH - 0.7f));
                    PitKit.Put(t, "PK_LampDying", p, rng.Range(0f, 360f));
                    Glow(t, p + new Vector3(0f, 0.3f, 0f), new Color(1f, 0.5f, 0.22f), 0.55f, 3.5f);
                }
            }
        }

        /// <summary>The Bottom: black pools, the great chain's end, the stones the platform rests on, fungus glowing
        /// faintly, what the dead left behind, and Nyx's nest.</summary>
        /// <returns>The black pools' middles (room space), where the blind fish live.</returns>
        public static List<Vector3> Bottom(PitRoom room, PitWorld world)
        {
            var t = room.transform;
            var rng = new SeededRandom(world.Data.seed, "pit/bottom");
            var at = new Placer(rng);
            PitKit.Put(t, "PK_RestStones", Vector3.zero, 0f);
            PitKit.Put(t, "PK_Nest", PitRoom.NyxNest, 225f);
            at.Spot(0f);   // keep the nest's spot free
            var pools = new List<Vector3>();
            for (int i = 0; i < 3; i++)
            {
                var p = at.Spot(2.6f);
                if (!p.HasValue) continue;
                PitKit.Put(t, "PK_BlackPool", p.Value, rng.Range(0f, 360f));
                pools.Add(p.Value);
            }
            Put(t, at, "PK_ChainEnd", rng, 1.6f);
            // no glowing fungus: the Bottom is black (the user, 2026-10-28). By the nest, a clay lamp with its last oil:
            // it catches when he first comes near her (NyxFoundScene), and burns from then on
            PitKit.Put(t, "PK_LampDying", NestLamp, 30f);
            if (PitStory.Has(PitScenes.LampLit)) LightNestLamp(t);
            for (int i = 0; i < 2; i++) Put(t, at, "PK_Belongings", rng, 1f);
            for (int i = 0; i < 2; i++) Put(t, at, "PK_Mushrooms", rng, 0.8f);
            Put(t, at, "PK_Puddle", rng, 1.4f);
            Put(t, at, "PK_Bones", rng);
            Put(t, at, "PK_Skull", rng, 0.8f);
            Corner(t, 0); Corner(t, 2);
            return pools;
        }

        /// <summary>The lamp beside Nyx's nest (room space).</summary>
        public static readonly Vector3 NestLamp = PitRoom.NyxNest + new Vector3(-1.2f, 0f, -0.4f);

        /// <summary>The nest's lamp burning: a small warm light by her.</summary>
        public static Light LightNestLamp(Transform bottomRoom)
        {
            var old = bottomRoom.Find("Nest Lamp Light");
            if (old != null) return old.GetComponent<Light>();
            var l = Glow(bottomRoom, NestLamp + new Vector3(0f, 0.35f, 0f), new Color(1f, 0.6f, 0.3f), 1.4f, 5.5f);
            l.name = "Nest Lamp Light";
            return l;
        }

        /// <summary>Floor 0: the staff's kitchen and guard post round the chain machine (the room's invisible boxes stand
        /// where the ovens and tables are).</summary>
        public static void Kitchen(PitRoom room)
        {
            var t = room.transform;
            for (int i = 0; i < 3; i++) PitKit.Put(t, "PK_Oven", new Vector3(-RH + 1.4f, 0f, -4f + i * 2.4f), 90f);
            PitKit.Put(t, "PK_KitchenTable", PitRoom.Spread(new Vector3(-3f, 0f, 4.5f)), 0f);
            PitKit.Put(t, "PK_GuardTable", PitRoom.Spread(new Vector3(4.6f, 0f, -4.6f)), 0f);
            PitKit.Put(t, "PK_ChainMachine", new Vector3(0f, 3.6f, 0f), 0f);
            PitKit.Put(t, "PK_Sacks", new Vector3(-RH + 1f, 0f, RH - 1f), 20f);
            PitKit.Put(t, "PK_Barrels", new Vector3(-0.6f, 0f, RH - 0.7f), 0f);
            PitKit.Put(t, "PK_HangingMeat", new Vector3(1.3f, 0f, RH - 0.7f), 0f);   // clear of the staff door's porch
            PitKit.Put(t, "PK_PotsShelf", new Vector3(-3.2f, 0f, RH - 0.1f), 180f);
            PitKit.Put(t, "PK_KeysBoard", new Vector3(RH - 0.1f, 1.6f, -3f), -90f);
            PitKit.Put(t, "PK_Sconce", new Vector3(RH - 0.12f, 2.45f, 2f), -90f);
            PitKit.Put(t, "PK_Candles", new Vector3(RH - 0.8f, 0f, -RH + 0.8f), 0f);
        }
    }
}
