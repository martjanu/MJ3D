using Ashvale.AI;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>A runtime copy of an enemy definition (floor 0's staff, tuned per visit), destroyed with its enemy.</summary>
    public class DestroyDefinition : MonoBehaviour
    {
        public EnemyDefinition def;
        void OnDestroy() { if (def != null) Destroy(def); }
    }
}
