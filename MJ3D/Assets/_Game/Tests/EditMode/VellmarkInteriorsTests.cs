using Ashvale.City;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// Vellmark's rooms (2026-11-04): the doors keep their hours (<see cref="OpeningHours"/>: the inns never close), every
    /// room has its own Blender shell and pieces, and every visitor comes in through a building's door at their hours.
    /// </summary>
    public class VellmarkInteriorsTests
    {
        [Test]
        public void TheInnsAndLodgings_NeverClose()
        {
            foreach (var room in new[] { "harbour_inn", "market_inn", "guild_inn", "grand_hotel", "flophouse" })
                for (float h = 0f; h < 24f; h += 0.5f) Assert.IsTrue(OpeningHours.IsOpen(room, h), room + " at " + h);
        }

        [Test]
        public void CityHall_KeepsItsHours_AndSaysWhenItOpens()
        {
            Assert.IsFalse(OpeningHours.IsOpen("cityhall", 7.9f));
            Assert.IsTrue(OpeningHours.IsOpen("cityhall", 8f));
            Assert.IsTrue(OpeningHours.IsOpen("cityhall", 17.9f));
            Assert.IsFalse(OpeningHours.IsOpen("cityhall", 18f));
            Assert.IsFalse(OpeningHours.IsOpen("guild", 23.5f));
            Assert.IsTrue(OpeningHours.IsOpen("guild", 7f));
            Assert.AreEqual("City Hall is closed. Opens at 8:00.", OpeningHours.ClosedMessage("cityhall", "City Hall"));
        }

        [Test]
        public void EveryRoom_HasItsOwnShell_WithFourWallsAndADoor()
        {
            foreach (var room in BuildingVisits.Rooms)
            {
                var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Chapter5/Interiors/Shells/VI_Shell_" + room + ".fbx");
                Assert.IsNotNull(shell, room);
                foreach (var part in new[] { "_Floor", "_WallN", "_WallW", "_WallE", "_WallS", "_Door" })
                    Assert.IsNotNull(shell.transform.Find(room + part), room + part);
            }
        }

        [Test]
        public void EveryVisitor_ComesToARoom_AtTheirHours()
        {
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("npc_c5_vis_ t:NpcDefinition", new[] { "Assets/_Game/Data/Npcs" }))
            {
                var d = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>(AssetDatabase.GUIDToAssetPath(g));
                bool visits = false;
                foreach (var e in d.schedule) if (VellmarkInteriors.RoomOfVisit(e.spot) != null) visits = true;
                Assert.IsTrue(visits, d.id + " never comes in");
                Assert.IsNotNull(d.visualPrefab, d.id + " has no look");
                n++;
            }
            Assert.GreaterOrEqual(n, 30);
        }
    }
}
