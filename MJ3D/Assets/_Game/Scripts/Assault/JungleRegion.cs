using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// One day's stretch of Chapter XI's jungle (design §13): the river lowlands (day 1) or the high forest (day 2).
    /// Its camp stands at its start (where the night before is spent and a death on the march wakes); the Three walk
    /// <see cref="route"/> to <see cref="exit"/>, the next camp. The high forest has the ridge over the lake.
    /// Only the hero's region is switched on (<see cref="JungleManager"/>).
    /// </summary>
    public class JungleRegion : MonoBehaviour
    {
        public int index = AssaultStory.Lowlands;
        public Transform camp, exit, ridge;
        public float campYaw;
        /// <summary>Where the Three stand at the camp (Vaelor, Ezra, Nyx).</summary>
        public Transform[] campSpots = new Transform[3];
        /// <summary>The way the Three walk, camp to exit; each point past the first is a stop where they may talk.</summary>
        public Transform[] route = new Transform[0];
        /// <summary>The sandbank where the river leaves them (day 1 only: the chapter's start).</summary>
        public Transform sandbank;

        public const float ExitRadius = 9f, RidgeRadius = 12f;
    }
}
