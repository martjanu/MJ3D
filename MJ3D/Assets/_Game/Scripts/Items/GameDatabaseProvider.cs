using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>Registers the <see cref="GameDatabase"/> with <see cref="Services"/> as early as possible.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameDatabaseProvider : MonoBehaviour
    {
        [SerializeField] GameDatabase database;

        void Awake() { if (database != null) Services.Register(database); }
        void OnDestroy() { if (database != null) Services.Unregister(database); }
    }
}
