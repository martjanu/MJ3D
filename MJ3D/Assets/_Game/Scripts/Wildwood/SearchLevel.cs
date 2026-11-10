using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>What the hero is doing this tick, for the search level to fall (or not).</summary>
    public enum LyingLow { Moving, Still, InCover }

    /// <summary>
    /// Chapter VII's search level: 0–5 stars, a plain class (tests, and <see cref="WildwoodManager"/> runs it).
    /// <list type="bullet">
    /// <item>Spotted: up to the next whole star at once, then a little more every second he stays in sight.</item>
    /// <item>A body found: +1; a peaceful person killed: +2 (at once).</item>
    /// <item>Unseen for <see cref="WildwoodTuning.calmDelay"/>: it falls, faster standing still, faster again in cover;
    /// asleep it falls by the hour; a hiding place takes a lot off at once.</item>
    /// <item>A region change keeps half.</item>
    /// </list>
    /// It also remembers, for the achievements, the highest it went this region and whether five stars were reached.
    /// </summary>
    public class SearchLevel
    {
        readonly WildwoodTuning t;
        float unseen;

        public float Value { get; private set; }
        /// <summary>It can't fall below this (Chapter IX's flight: five stars, always, until the river). 0 = none.</summary>
        public float Floor { get; private set; }

        /// <summary>Hold the level at <paramref name="floor"/> or above (raised to it now); 0 lets it fall freely again.</summary>
        public void Pin(float floor)
        {
            Floor = Mathf.Clamp(floor, 0f, WildwoodTuning.MaxStars);
            if (Value < Floor) Raise(Floor - Value);
        }
        /// <summary>Whole stars shown (a part-star rounds down, but anything above zero shows at least one).</summary>
        public int Stars => Value <= 0.001f ? 0 : Mathf.Clamp(Mathf.FloorToInt(Value + 0.0001f), 1, (int)WildwoodTuning.MaxStars);
        /// <summary>The highest this region went (for "Nobody saw": a region cleared at zero).</summary>
        public float RegionPeak { get; private set; }
        /// <summary>Five stars were reached since the level was last at zero (for "Five stars": then back to zero).</summary>
        public bool WasAtFive { get; private set; }
        /// <summary>Raised when it fell back to zero after five stars.</summary>
        public event System.Action ShookThemOff;

        public SearchLevel(WildwoodTuning tuning, float start = 0f, float regionPeak = 0f, bool wasAtFive = false)
        {
            t = tuning ?? new WildwoodTuning();
            Value = Mathf.Clamp(start, 0f, WildwoodTuning.MaxStars);
            RegionPeak = Mathf.Max(regionPeak, Value);
            WasAtFive = wasAtFive;
            unseen = t.calmDelay;   // a loaded game starts calm: it falls as soon as nobody is looking
        }

        /// <summary>Someone sees him this tick (<paramref name="firstSight"/>: the moment he's spotted).</summary>
        public void Seen(float dt, bool firstSight)
        {
            unseen = 0f;
            if (firstSight) Raise(Mathf.Max(Value, Mathf.Floor(Value + 0.0001f) + 1f) - Value);
            else Raise(t.seenRisePerSecond * dt);
        }

        public void BodyFound() { unseen = 0f; Raise(t.bodyFound); }
        public void PeacefulKilled() { unseen = 0f; Raise(t.peacefulKilled); }
        /// <summary>Anything else that adds whole stars at once (a woken hunter's shout).</summary>
        public void Add(float stars) { unseen = 0f; Raise(stars); }

        /// <summary>Nobody sees him this tick: after the calm delay the level falls by what he's doing.</summary>
        public void Unseen(float dt, LyingLow how)
        {
            unseen += dt;
            if (unseen < t.calmDelay) return;
            float rate = how == LyingLow.InCover ? t.fallInCover : how == LyingLow.Still ? t.fallStill : t.fallMoving;
            if (StarTiers.On)
            {
                // the more stars, the longer they keep looking: at five nothing falls while he's on the move
                if (how == LyingLow.Moving && !StarTiers.FallsOnTheMove(Stars)) return;
                rate *= StarTiers.FallShare(Stars);
            }
            Lower(rate * dt);
        }

        public void Slept(float hours) => Lower(t.fallPerSleptHour * Mathf.Max(0f, hours));
        public void HidingPlace() => Lower(t.hidingPlaceDrop);

        /// <summary>A new region: a share of it comes along (<paramref name="keep"/>; the tuning's half when not given),
        /// and the region's peak starts again from there. Chapter VII keeps all of it (<see cref="StarTiers.RegionKeep"/>).</summary>
        public void NewRegion(float keep = -1f)
        {
            Value = Mathf.Max(Floor, Value * (keep >= 0f ? Mathf.Clamp01(keep) : t.regionKeep));
            if (Value < 0.05f) Value = 0f;
            RegionPeak = Value;
        }

        /// <summary>How many searchers are out after him at this level (capped; fewer once he has died here enough).</summary>
        public int Searchers(bool eased)
        {
            int n = t.searchers[Mathf.Clamp(Stars, 0, t.searchers.Length - 1)];
            if (eased) n = Mathf.FloorToInt(n * t.easedCount);
            return Mathf.Min(n, t.maxSearchers);
        }

        public bool CampfireSaves => Value <= t.campfireMaxStars + 0.0001f;

        void Raise(float by)
        {
            if (by <= 0f) return;
            Value = Mathf.Min(WildwoodTuning.MaxStars, Value + by);
            RegionPeak = Mathf.Max(RegionPeak, Value);
            if (Value >= WildwoodTuning.MaxStars - 0.0001f) WasAtFive = true;
        }

        void Lower(float by)
        {
            if (by <= 0f || Value <= Floor) return;
            Value = Mathf.Max(Floor, Value - by);
            if (Value < 0.01f)
            {
                Value = 0f;
                if (WasAtFive) { WasAtFive = false; ShookThemOff?.Invoke(); }
            }
        }
    }
}
