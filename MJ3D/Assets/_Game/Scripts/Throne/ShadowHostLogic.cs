using System.Collections.Generic;

namespace Ashvale.Throne
{
    /// <summary>
    /// The rules of Morwen Aldane's first phase, kept apart from Unity so they can be tested (design: "The final fight";
    /// build plan §7c): ten shadow bosses, each tied to one pillar of black flame; while any pillar stands she is shielded,
    /// one notch of the shield per pillar. And the attack-token rule that keeps ten bosses readable: at most
    /// <see cref="MaxOnHero"/> shadows go for the hero at once, each for a while; the rest go for Ezra and Nyx.
    /// </summary>
    public class ShadowHostLogic
    {
        public const int Count = 10;
        /// <summary>At most this many shadows attack the hero at the same moment.</summary>
        public const int MaxOnHero = 3;
        /// <summary>A token is held this long, then goes back for another shadow to take.</summary>
        public const float TokenSeconds = 7f;

        readonly bool[] standing = new bool[Count];
        readonly Dictionary<int, float> tokens = new Dictionary<int, float>();   // shadow → when its token runs out

        public ShadowHostLogic() { for (int i = 0; i < Count; i++) standing[i] = true; }

        public int Standing { get { int n = 0; for (int i = 0; i < Count; i++) if (standing[i]) n++; return n; } }
        /// <summary>The shield's notches left (one per standing pillar).</summary>
        public int Notches => Standing;
        public float Shield01 => Standing / (float)Count;
        public bool Shielded => Standing > 0;
        public bool IsStanding(int i) => i >= 0 && i < Count && standing[i];

        /// <summary>Shadow <paramref name="i"/> fell: its pillar cracks and comes down. True the first time only.</summary>
        public bool Fell(int i)
        {
            if (!IsStanding(i)) return false;
            standing[i] = false;
            tokens.Remove(i);
            return true;
        }

        /// <summary>May shadow <paramref name="i"/> go for the hero now? It keeps a token it holds until the token runs out;
        /// otherwise it takes a free one, if there is one.</summary>
        public bool MayAttackHero(int i, float now)
        {
            if (!IsStanding(i)) return false;
            Expire(now);
            if (tokens.ContainsKey(i)) return true;
            if (tokens.Count >= MaxOnHero) return false;
            tokens[i] = now + TokenSeconds;
            return true;
        }

        /// <summary>How many shadows hold a token right now.</summary>
        public int OnHero(float now) { Expire(now); return tokens.Count; }

        readonly List<int> gone = new List<int>();
        void Expire(float now)
        {
            gone.Clear();
            foreach (var kv in tokens) if (kv.Value <= now || !standing[kv.Key]) gone.Add(kv.Key);
            foreach (var k in gone) tokens.Remove(k);
        }
    }

    /// <summary>
    /// The last move (build plan §7e): Gravesong accepts the hero, and the player clicks again and again while she resists.
    /// Each click drives the blade in a little; if the clicking stops, she pushes it slowly back out. It can't be lost.
    /// </summary>
    public class MashLogic
    {
        /// <summary>About this many clicks drive it home if nothing slides back.</summary>
        public const int Clicks = 26;
        /// <summary>How fast it slides back out once the clicking stops (of the whole, per second), and after how long.</summary>
        public const float Resist = 0.09f, Grace = 0.45f;

        public float Progress { get; private set; }
        public bool Done => Progress >= 1f;
        float sinceClick;

        public void Click()
        {
            if (Done) return;
            Progress = System.Math.Min(1f, Progress + 1f / Clicks);
            sinceClick = 0f;
        }

        public void Tick(float dt)
        {
            if (Done) return;
            sinceClick += dt;
            if (sinceClick > Grace) Progress = System.Math.Max(0f, Progress - Resist * dt);
        }
    }
}
