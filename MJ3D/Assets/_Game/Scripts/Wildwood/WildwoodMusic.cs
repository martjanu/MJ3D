namespace Ashvale.Wildwood
{
    /// <summary>
    /// Which layer of the forest's music plays (design: "it rises with the search level, drums at 4–5 stars"): the calm
    /// base at 0–1 stars, the cello pulse at 2–3, the drums at 4–5 and in Varek's fight. A layer comes in at once and
    /// goes out only after the stars have stayed below it for <see cref="FallDelay"/> seconds, so the music doesn't
    /// flicker at a border. Plain C# (tests).
    /// </summary>
    public class WildwoodMusic
    {
        public const int Calm = 0, Tense = 1, Hunt = 2;
        public const float FallDelay = 8f;

        public int Layer { get; private set; }
        float below;

        public static int LayerFor(int stars) => stars >= 4 ? Hunt : stars >= 2 ? Tense : Calm;

        public int Update(int stars, bool bossFight, float dt)
        {
            int want = bossFight ? Hunt : LayerFor(stars);
            if (want >= Layer) { Layer = want; below = 0f; }
            else if ((below += dt) >= FallDelay) { Layer = want; below = 0f; }
            return Layer;
        }
    }
}
