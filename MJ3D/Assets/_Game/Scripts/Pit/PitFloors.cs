using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The special floors (2026-11-07, the user: about one in eight, <see cref="PitWorld.KindOf"/>) and the first
    /// prisoner's wall diary, built onto a room after its ordinary dressing:
    /// <list type="bullet">
    /// <item><b>Flooded</b> — knee-deep water over the whole floor: he wades at 0.7 of his speed, splashing; the floor
    /// always has a tap (<see cref="PitWorld.HasTap"/>).</item>
    /// <item><b>Collapsed</b> — heaps of fallen stone and a great block that block the way, a split in a wall: something
    /// glints in its rubble, once (<see cref="PitStash"/>).</item>
    /// <item><b>Shrine</b> — the prisoners' altar against a wall: pray once a day (<see cref="PitShrine"/>); the cruel
    /// tend not to stay on such a floor (<see cref="PitWorld.FloorFor"/>).</item>
    /// <item><b>Cages</b> — iron cages hanging from the ceiling, bones in them; in one, often, someone still alive
    /// (<see cref="PitCage"/>).</item>
    /// </list>
    /// </summary>
    public static class PitFloors
    {
        const float RH = PitRoom.RoomHalf;

        public static void Dress(Transform room, PitWorld world, int floor, PitRoom.Look look)
        {
            if (!PitKit.Ready) return;
            switch (world.KindOf(floor))
            {
                case FloorKind.Flooded:
                    PitKit.Put(room, "PK_FloodWater", Vector3.zero, 0f);
                    break;
                case FloorKind.Collapsed:
                {
                    var rng = new SeededRandom(world.Data.seed, "pit/collapsed:" + floor);
                    float sx = rng.Chance(0.5f) ? 1f : -1f, sz = rng.Chance(0.5f) ? 1f : -1f;
                    PitKit.Put(room, "PK_Rubble", new Vector3(sx * 7.2f, 0f, sz * 6.5f), rng.Range(0f, 360f), new Vector3(2.4f, 1f, 1.8f), look.wallLayer);
                    PitKit.Put(room, "PK_Rubble", new Vector3(-sx * 6.8f, 0f, sz * 7.6f), rng.Range(0f, 360f), new Vector3(2.4f, 1f, 1.8f), look.wallLayer);
                    PitKit.Put(room, "PK_FallenBlock", new Vector3(sx * 6.5f, 0f, -sz * 6.8f), rng.Range(0f, 360f), new Vector3(1.8f, 1.1f, 1.3f), look.wallLayer);
                    float z = rng.Range(-(RH - 3f), RH - 3f);
                    bool east = rng.Chance(0.5f);
                    var crack = PitKit.Put(room, "PK_WallCrack", new Vector3(east ? RH - 0.05f : -RH + 0.05f, 0f, z), east ? -90f : 90f);
                    if (crack != null && !world.Data.stashesFound.Contains(floor) && look.manager != null) PitStash.Make(crack, look.manager, floor, look.interactLayer);
                    break;
                }
                case FloorKind.Shrine:
                {
                    var shrine = PitKit.Put(room, "PK_Shrine", new Vector3(-6f, 0f, RH - 0.75f), 180f, new Vector3(1.6f, 1.6f, 1.6f), look.interactLayer);   // against the far wall, beside its number
                    if (shrine != null && look.manager != null) shrine.AddComponent<PitShrine>().Init(look.manager);
                    break;
                }
                case FloorKind.Cages:
                {
                    var rng = new SeededRandom(world.Data.seed, "pit/cages:" + floor);
                    var spots = new[] { new Vector3(-6.5f, 0f, -6f), new Vector3(6.8f, 0f, 6.2f), new Vector3(-6.2f, 0f, 6.8f), new Vector3(6.4f, 0f, -6.6f) };
                    int living = world.CagedPrisoner(floor) ? rng.Range(0, spots.Length) : -1;
                    for (int i = 0; i < spots.Length; i++)
                    {
                        if (i == 3 && i != living && rng.Chance(0.5f)) continue;   // a fourth cage, sometimes (never the living one's)
                        float yaw = rng.Range(0f, 360f);
                        if (i == living) { var c = PitKit.Put(room, "PK_HangCageEmpty", spots[i], yaw, new Vector3(1.3f, 3.2f, 1.3f), look.interactLayer); if (c != null && look.manager != null) c.AddComponent<PitCage>().Init(look.manager, floor); }
                        else PitKit.Put(room, world.Data.cagesOpened.Contains(floor) && i == 0 ? "PK_HangCageOpen" : "PK_HangCage", spots[i], yaw);
                    }
                    break;
                }
            }
            Diary(room, world, floor, look);
            // bitter moss in a wet seam, on about half the deep floors (2026-11-07, the user: a cure down there, by an item)
            if (world.HasMoss(floor) && look.manager != null)
            {
                var moss = PitKit.Put(room, "PK_BitterMoss", new Vector3(-RH + 0.04f, 1.0f, -2.2f), 90f);   // the west wall, facing in
                if (moss != null)
                {
                    var col = moss.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0f, 0.1f); col.size = new Vector3(0.9f, 0.6f, 0.4f);
                    moss.layer = look.interactLayer;
                    moss.AddComponent<PitMoss>().Init(look.manager, floor);
                }
            }
            if (floor == 1 && !PitStory.CorvinAlive(world)) PitKit.Put(room, "PK_Belongings", new Vector3(-RH + 1.2f, 0f, RH - 1.4f), 30f);   // all that's left of Old Corvin
        }

        /// <summary>The first prisoner's entry on this floor, if there is one (<see cref="PitWorld.DiaryFloors"/>).</summary>
        public static void Diary(Transform room, PitWorld world, int floor, PitRoom.Look look)
        {
            int i = world.DiaryIndex(floor);
            if (i < 0 || !PitKit.Ready || look.manager == null) return;
            var g = PitKit.Put(room, "PK_DiaryScratches", new Vector3(RH - 0.04f, 1.15f, -3.5f), -90f);   // on the east wall, facing in
            if (g == null) return;
            var col = g.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.3f, 0.15f); col.size = new Vector3(1.4f, 1.0f, 0.4f);
            g.layer = look.interactLayer;
            g.AddComponent<PitDiary>().Init(look.manager, i);
        }
    }
}
