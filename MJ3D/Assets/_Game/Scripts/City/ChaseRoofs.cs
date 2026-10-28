using Unity.AI.Navigation;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 4 — the roof route of the chase (built by the editor's VellmarkAct4): the walkable decks of the
    /// flat-roofed houses and the links between them (the ladders, the jumps, the plank). The decks only get a NavMesh
    /// while the chase runs (<see cref="Open"/>, baked at runtime: a few roofs, quick), and the links only work then, so
    /// nobody in the city walks the roofs on an ordinary day. Lives outside the Vellmark root so the city's own bake
    /// never sees the decks. Each link's name says how it's crossed (<see cref="CityChase"/>): "Ladder", "Jump", "Plank".
    /// </summary>
    public class ChaseRoofs : MonoBehaviour
    {
        public static ChaseRoofs Current { get; private set; }

        [Tooltip("Collects the roof decks (its children on the Ground layer).")]
        public NavMeshSurface surface;
        [Tooltip("The ladders, jumps and plank between the roofs and the streets (off until the chase).")]
        public GameObject links;

        public bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() { Current = this; if (links != null) links.SetActive(false); }
        void OnDestroy() { if (Current == this) Current = null; }

        public void Open()
        {
            if (IsOpen || surface == null) return;
            surface.BuildNavMesh();
            if (links != null) links.SetActive(true);
            IsOpen = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (links != null) links.SetActive(false);
            if (surface != null) surface.RemoveData();
            IsOpen = false;
        }
    }
}
