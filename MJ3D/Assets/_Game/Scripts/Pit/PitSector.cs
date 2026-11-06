using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// One of the platform's 6 sectors. From the floor: right-click it while the platform waits at your floor, the hero
    /// walks to the hole's edge beside it and the sector's loot window opens (<see cref="PitLootPanel"/>). Riding: a
    /// right-click on it opens the window straight away (<see cref="PitManager"/>).
    /// </summary>
    public class PitSector : MonoBehaviour, IInteractable
    {
        public int Index { get; private set; }
        PitPlatform platform;

        public void Init(PitPlatform p, int index) { platform = p; Index = index; }

        public float InteractRange => 1.3f;

        /// <summary>The hole's edge beside this sector, on the hero's floor.</summary>
        public Vector3 InteractPoint
        {
            get
            {
                var m = platform.Manager;
                var c = platform.transform.localPosition + PitPlatform.SectorCenter(Index);   // in the Pit's space
                float rimX = PitRoom.HoleHalfX + 0.45f, rimZ = PitRoom.HoleHalfZ + 0.45f;
                // the side columns face the long rims; the end rows can also be reached from the short ones
                Vector3 local = Index / 2 == 1 ? new Vector3(Mathf.Sign(c.x) * rimX, 0f, c.z)
                              : Mathf.Abs(c.x) > 0.01f && Hero.Current != null && Mathf.Abs((Hero.Current.transform.position - m.transform.position).z) > rimZ - 0.2f
                                ? new Vector3(c.x, 0f, Mathf.Sign(c.z) * rimZ) : new Vector3(Mathf.Sign(c.x) * rimX, 0f, c.z);
                local.y = PitManager.FloorY(m.HeroFloor);
                return m.transform.position + local;
            }
        }

        public bool CanInteract => platform != null && platform.Manager.SectorsReachable && !platform.Manager.Aboard;

        public void Interact(Hero hero)
        {
            if (platform != null) PitLootPanel.OpenSector(platform.Manager, Index);
        }
    }
}
