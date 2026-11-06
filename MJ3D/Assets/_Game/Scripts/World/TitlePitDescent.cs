using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VI's title camera (the user, 2026-11-06): down the middle of the hole, slowly, five seconds a floor, all
    /// the way to the Bottom, where the platform rests; then up, fast (twelve seconds), back over the top; and again.
    /// It looks down the shaft as it goes, turning slowly. The floors are built round the camera as it passes and taken
    /// down behind it (all 81 at once would be too much for the title), and the light falls with depth like the game's.
    /// </summary>
    public class TitlePitDescent : MonoBehaviour
    {
        public const float SecondsPerFloor = 5f, RiseSeconds = 12f, HoldTop = 2f, HoldBottom = 3f;
        /// <summary>The camera's height over the floor it's passing (it rides the middle of each storey).</summary>
        const float Over = 2.6f;

        Camera cam;
        Pit.PitWorld world;
        Pit.PitRoom.Look look;
        Transform root;
        readonly Dictionary<int, GameObject> rooms = new Dictionary<int, GameObject>();
        float t;   // time into the loop
        float yaw;

        public static TitlePitDescent Run(Camera cam, Transform root, Pit.PitWorld world, Pit.PitRoom.Look look)
        {
            var d = root.gameObject.AddComponent<TitlePitDescent>();
            d.cam = cam; d.root = root; d.world = world; d.look = look;
            d.Stream(1, 99);
            return d;
        }

        float TopY => Pit.PitManager.FloorY(1) + Pit.PitManager.FloorHeight + 3f;   // over the top floor's walls
        float BottomY => Pit.PitManager.FloorY(world.Bottom) + Over;
        float DescendSeconds => (world.Bottom - 1) * SecondsPerFloor + (TopY - (Pit.PitManager.FloorY(1) + Over)) / Pit.PitManager.FloorHeight * SecondsPerFloor;
        float LoopSeconds => HoldTop + DescendSeconds + HoldBottom + RiseSeconds;

        /// <summary>The camera's height at a time into the loop.</summary>
        float HeightAt(float time)
        {
            if (time < HoldTop) return TopY;
            time -= HoldTop;
            if (time < DescendSeconds) return Mathf.Lerp(TopY, BottomY, time / DescendSeconds);   // steady: five seconds a floor
            time -= DescendSeconds;
            if (time < HoldBottom) return BottomY;
            time -= HoldBottom;
            return Mathf.Lerp(BottomY, TopY, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / RiseSeconds)));   // up fast, easing in and out
        }

        int FloorAt(float y) => Mathf.Clamp(Mathf.FloorToInt(1f - (y - Over) / Pit.PitManager.FloorHeight + 0.5f), 1, world.Bottom);

        void LateUpdate()
        {
            if (cam == null) return;
            t = (t + Time.unscaledDeltaTime) % LoopSeconds;
            float y = HeightAt(t);
            yaw += 4f * Time.unscaledDeltaTime;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.position = new Vector3(0f, y, 0f) + rot * new Vector3(0.6f, 0f, -0.9f);
            // looking down the shaft, tipped toward a wall so the floors are seen going by
            cam.transform.rotation = rot * Quaternion.Euler(58f, 0f, 0f);
            int f = FloorAt(y);
            Stream(f, 2);
            // the light falls with depth (the game's own curve): the Bottom is black but for the lamps
            float k = Pit.PitScenes.LightAt(world, f);
            RenderSettings.ambientLight = new Color(0.08f, 0.08f, 0.1f) * k;
            if (reflectBase < 0f) reflectBase = RenderSettings.reflectionIntensity;
            RenderSettings.reflectionIntensity = reflectBase * k;   // the sky's reflections light the stone too (as PitScenes.Darkness)
            if (sun == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && l.isActiveAndEnabled) { sun = l; break; }
            if (sun != null) { if (sunBase < 0f || sun.intensity > sunSet + 0.001f) sunBase = sun.intensity; sun.intensity = sunSet = sunBase * k * k; }   // (the title's sky light sets its own each frame)
        }

        Light sun;
        float sunBase = -1f, sunSet, reflectBase = -1f;

        /// <summary>The floors from two over the camera to four under it stand; the rest come down. At most
        /// <paramref name="budget"/> new ones a frame, the nearest first.</summary>
        void Stream(int f, int budget)
        {
            int lo = Mathf.Max(1, f - 2), hi = Mathf.Min(world.Bottom, f + 4);
            var gone = new List<int>();
            foreach (var kv in rooms) if (kv.Key < lo - 1 || kv.Key > hi + 1) gone.Add(kv.Key);
            foreach (var g in gone) { if (rooms[g] != null) Destroy(rooms[g]); rooms.Remove(g); }
            for (int d = 0; d <= hi - lo && budget > 0; d++)
                foreach (int k in new[] { f + d, f - d })
                {
                    if (k < lo || k > hi || rooms.ContainsKey(k) || budget <= 0) continue;
                    var r = Pit.PitRoom.Build(root, world, k, look);
                    rooms[k] = r != null ? r.gameObject : null;
                    budget--;
                }
        }
    }
}
