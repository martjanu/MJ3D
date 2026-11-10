using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The height of the Wildwood's ground under a spot: the hero's region's terrain since the rebuild of 2026-11-10, or
    /// the region's own flat floor where there is none (the hamlet, and Chapter IX's Westlands, which run on the same
    /// systems).
    /// </summary>
    public static class WildwoodGround
    {
        static WildwoodRegion Region => WildwoodManager.Current != null ? WildwoodManager.Current.ActiveRegion : null;

        /// <summary>The hero's region's hills (null on flat ground).</summary>
        public static WildwoodMap.Shape Shape
        {
            get { var r = Region; return r != null && r.terrain != null ? WildwoodMap.Of(r.index) : null; }
        }

        public static float Y(Vector3 world) => Y(Region, world);

        public static float Y(WildwoodRegion r, Vector3 world)
        {
            if (r == null) return world.y;
            if (r.terrain == null) return r.transform.position.y;
            return r.terrain.SampleHeight(world) + r.terrain.transform.position.y;
        }

        /// <summary>The same spot, on the ground.</summary>
        public static Vector3 Snap(Vector3 world) { world.y = Y(world); return world; }

        /// <summary>A region's local spot (x, z) in the world, on its ground.</summary>
        public static Vector3 At(WildwoodRegion r, float x, float z)
        {
            if (r == null) return new Vector3(x, 0f, z);
            Vector3 w = r.transform.TransformPoint(new Vector3(x, 0f, z));
            w.y = Y(r, w);
            return w;
        }

        public static Vector3 At(WildwoodRegion r, Vector2 local) => At(r, local.x, local.y);

        /// <summary>The world spot in its region's own x and z.</summary>
        public static Vector2 Local(WildwoodRegion r, Vector3 world)
        {
            if (r == null) return new Vector2(world.x, world.z);
            Vector3 l = r.transform.InverseTransformPoint(world);
            return new Vector2(l.x, l.z);
        }
    }
}
