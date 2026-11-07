using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Small lights in the dark (2026-11-07, the user: "very dark, but there could be light on the walls or with the
    /// prisoners"): clay oil lamps on iron brackets on the walls, pale fungus glowing in wet cracks (the Rot and the
    /// Hungry), the candle stubs' own little flames, and some prisoners carrying a lamp of their own. Pools of light,
    /// never a lit room: the Pit stays dark between them. None at the Bottom (its dark is Nyx's).
    /// </summary>
    public static class PitLights
    {
        const float RH = PitRoom.RoomHalf;
        static readonly Color LampColor = new Color(1f, 0.66f, 0.36f), FungusColor = new Color(0.35f, 0.9f, 0.75f);

        /// <summary>Spots on the side and far walls (the near wall is behind the camera): x, z and the yaw that faces in.</summary>
        static readonly Vector3[] WallSpots =
        {
            new Vector3(-RH + 0.02f, 0f, -5.5f), new Vector3(-RH + 0.02f, 0f, 1.5f), new Vector3(-RH + 0.02f, 0f, 6.5f),
            new Vector3(RH - 0.02f, 0f, 1.0f), new Vector3(RH - 0.02f, 0f, 6.5f),
            new Vector3(3.5f, 0f, RH - 0.02f), new Vector3(7.5f, 0f, RH - 0.02f), new Vector3(-3.0f, 0f, RH - 0.02f),
        };
        static float YawOf(Vector3 s) => s.x < -RH + 1f ? 90f : s.x > RH - 1f ? -90f : 180f;

        public static void Dress(Transform room, PitWorld world, int floor, PitZone zone)
        {
            if (!PitKit.Ready || zone == PitZone.Bottom || floor <= 0) return;
            var rng = new SeededRandom(world.Data.seed, "pit/lights:" + floor);
            // the deeper, the fewer (the user): about 2–3 lamps near the top down to 0–1 above the Bottom; the fungus needs the
            // wet, so none on the Ledge, then fewer going down too
            float depth = Depth(world, floor);
            int lamps = Mathf.FloorToInt((1f - depth) * 2.5f + rng.Float01());
            int fungus = zone == PitZone.Ledge ? 0 : Mathf.FloorToInt((1f - depth) * 2f + rng.Float01());
            var used = new bool[WallSpots.Length];
            for (int i = 0; i < lamps; i++)
            {
                int k = FreeSpot(room, rng, used); if (k < 0) break;
                var s = WallSpots[k];
                var g = PitKit.Put(room, "PK_WallLamp", new Vector3(s.x, 1.7f, s.z), YawOf(s));
                if (g == null) continue;
                var l = Glow(g.transform, new Vector3(0f, 0.05f, 0.35f), LampColor, zone == PitZone.Hungry ? 1.1f : 1.6f, 7f);
                g.AddComponent<Mountain.LampFlicker>().lamp = l;
            }
            for (int i = 0; i < fungus; i++)
            {
                int k = FreeSpot(room, rng, used); if (k < 0) break;
                var s = WallSpots[k];
                var g = PitKit.Put(room, "PK_WallFungus", new Vector3(s.x, rng.Range(0.6f, 1.5f), s.z + (s.z < RH - 1f ? rng.Range(-0.8f, 0.8f) : 0f)), YawOf(s));
                if (g != null) Glow(g.transform, new Vector3(0f, 0f, 0.4f), FungusColor, 0.8f, 4f);
            }
            // the candle stubs the prisoners keep (PitDressing) burn too, faintly
            foreach (Transform c in room)
                if (c.name.StartsWith("PK_Candles") && c.Find("Glow") == null)
                    c.gameObject.AddComponent<Mountain.LampFlicker>().lamp = Glow(c, new Vector3(0f, 0.3f, 0f), LampColor, 0.45f, 3f);
        }

        /// <summary>A free wall spot: not used yet, and nothing already on the wall there (the sconce, the diary, a tap,
        /// the shrine, a crack).</summary>
        static int FreeSpot(Transform room, SeededRandom rng, bool[] used)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                int k = rng.Range(0, WallSpots.Length);
                if (used[k]) continue;
                used[k] = true;
                bool clear = true;
                foreach (Transform c in room)
                {
                    var p = c.localPosition; var s = WallSpots[k];
                    bool onWall = Mathf.Abs(Mathf.Abs(p.x) - RH) < 1.2f || Mathf.Abs(p.z - RH) < 1.2f;
                    if (onWall && new Vector2(p.x - s.x, p.z - s.z).sqrMagnitude < 1.6f * 1.6f) { clear = false; break; }
                }
                if (clear) return k;
            }
            return -1;
        }

        static Light Glow(Transform parent, Vector3 local, Color c, float intensity, float range)
        {
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        // ------------------------------------------------------------------ prisoners' own lamps

        /// <summary>0 on floor 1, 1 on the floor above the Bottom.</summary>
        public static float Depth(PitWorld w, int floor) => Mathf.Clamp01((floor - 1f) / Mathf.Max(1f, w.Bottom - 2f));

        /// <summary>The chance a prisoner on this floor carries a lamp: the deeper, the fewer (the user, 2026-11-07): about
        /// one in three near the top, almost none deep down (the oil is eaten before it gets there), none at the Bottom.</summary>
        public static float LampChance(PitWorld w, int floor) => floor <= 0 || floor >= w.Bottom ? 0f : Mathf.Lerp(0.3f, 0.03f, Depth(w, floor));

        /// <summary>Whether this prisoner carries a lamp (fixed by the seed: the same one always does).</summary>
        public static bool CarriesLamp(PitWorld world, PrisonerData p)
        {
            if (world == null || p == null || p.id == PitWorld.CorvinId) return false;
            return new SeededRandom(world.Data.seed, "pit/handlamp:" + p.id).Chance(LampChance(world, p.floor));
        }

        /// <summary>The lamp in their left hand, lit.</summary>
        public static void GiveLamp(GameObject who)
        {
            var src = PitKit.Prefab("PK_HandLamp");
            if (src == null || who == null) return;
            HeldGear.HoldOn(who, false, new HeldGear.Held(src, 0.2f, false));
            Transform grip = null;
            foreach (var t in who.GetComponentsInChildren<Transform>(true)) if (t.name == "Grip L") { grip = t; break; }
            var l = Glow(grip != null ? grip : who.transform, grip != null ? new Vector3(0f, -0.15f, 0f) : new Vector3(0f, 0.9f, 0.3f), LampColor, 1.1f, 5f);
            who.AddComponent<Mountain.LampFlicker>().lamp = l;
        }
    }
}
