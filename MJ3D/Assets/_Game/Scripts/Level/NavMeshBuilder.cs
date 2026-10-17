using Unity.AI.Navigation;
using UnityEngine;

namespace Ashvale.Level
{
    /// <summary>
    /// Builds the NavMesh for this surface at load time. Generated dungeon floors call
    /// <see cref="Build"/> after their geometry exists; static test scenes just build on Awake.
    /// Building is expensive: call once per level, never per frame.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    [DefaultExecutionOrder(-50)]
    public class NavMeshBuilder : MonoBehaviour
    {
        [Tooltip("Build automatically on Awake (static scenes). Turn off for generated floors.")]
        [SerializeField] bool buildOnAwake = true;

        NavMeshSurface surface;

        void Awake()
        {
            surface = GetComponent<NavMeshSurface>();
            if (buildOnAwake && surface.navMeshData == null) Build();
        }

        public void Build()
        {
            if (surface == null) surface = GetComponent<NavMeshSurface>();
            surface.BuildNavMesh();
        }
    }
}
