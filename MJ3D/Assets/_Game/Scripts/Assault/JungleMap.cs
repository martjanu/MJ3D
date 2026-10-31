using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The jungle's layout numbers, shared by its builder and the tests (design §13): each region a square about 660 m
    /// across, 2 km apart; the Three's route from camp to exit zig-zags across it, about 2.5 km (a 15–20 minute walk
    /// with them, under 75 % of the day).
    /// </summary>
    public static class JungleMap
    {
        public const float Half = 330f, Spacing = 2000f;

        public static Vector3 Origin(int region) => new Vector3((region - 1) * Spacing, 0f, 0f);

        /// <summary>The route (region-local): camp → exit. Day 2's sixth point is the ridge over the lake.</summary>
        public static Vector3[] Route(int region) => region == AssaultStory.Lowlands
            ? new[] { new Vector3(-230f, 0f, -290f), new Vector3(150f, 0f, -250f), new Vector3(-200f, 0f, -150f), new Vector3(210f, 0f, -40f), new Vector3(-190f, 0f, 60f), new Vector3(200f, 0f, 170f), new Vector3(-120f, 0f, 250f), new Vector3(30f, 0f, 305f) }
            : new[] { new Vector3(0f, 0f, -300f), new Vector3(-230f, 0f, -210f), new Vector3(210f, 0f, -110f), new Vector3(-210f, 0f, 10f), new Vector3(120f, 0f, 110f), new Vector3(-170f, 0f, 300f), new Vector3(150f, 0f, 220f), new Vector3(290f, 0f, 305f) };

        public const int RidgeStop = 5;
    }
}
