using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Where a region's own hunters are (placed by the builder; the <see cref="SearchDirector"/> brings them out when the
    /// region begins): a group of kinds that walks its child points in a loop, or stands guard at the first.
    /// </summary>
    public class PatrolMarker : MonoBehaviour
    {
        public HunterKind[] group = { HunterKind.Adventurer, HunterKind.Adventurer };
        /// <summary>Stands at its post (a bridge, a crossroads) instead of walking the route.</summary>
        public bool post;
        /// <summary>Out only by day (the busy hours); at night the route is empty.</summary>
        public bool dayOnly;
        /// <summary>Out only by night (the wolves).</summary>
        public bool nightOnly;
        /// <summary>A hut's folk: asleep in bed at night (HunterSenses.sleeper).</summary>
        public bool sleeper;

        /// <summary>The route: the child transforms in order (or just this one).</summary>
        public Vector3[] Route()
        {
            if (transform.childCount == 0) return new[] { transform.position };
            var r = new Vector3[transform.childCount];
            for (int i = 0; i < r.Length; i++) r[i] = transform.GetChild(i).position;
            return r;
        }
    }
}
