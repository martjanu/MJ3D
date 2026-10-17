using Ashvale.World;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class InteriorTests
    {
        // Default iso camera looks north-east and down.
        static readonly Vector3 CamForward = new Vector3(1f, -1.2f, 1f);

        [Test]
        public void WallsFacingTheCamera_Hide()
        {
            Assert.IsTrue(BuildingInterior.FacesCamera(Vector3.back, CamForward));   // south wall
            Assert.IsTrue(BuildingInterior.FacesCamera(Vector3.left, CamForward));   // west wall
        }

        [Test]
        public void FarWalls_StayVisible()
        {
            Assert.IsFalse(BuildingInterior.FacesCamera(Vector3.forward, CamForward));
            Assert.IsFalse(BuildingInterior.FacesCamera(Vector3.right, CamForward));
        }

        [Test]
        public void RotatedCamera_SwapsWhichWallsHide()
        {
            var rotated = Quaternion.Euler(0f, 180f, 0f) * CamForward;   // looking south-west
            Assert.IsTrue(BuildingInterior.FacesCamera(Vector3.forward, rotated));
            Assert.IsFalse(BuildingInterior.FacesCamera(Vector3.back, rotated));
        }
    }
}
