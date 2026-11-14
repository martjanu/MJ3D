using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's seeing and hearing, as plain rules (tests; <see cref="HunterSenses"/> runs them).
    /// <list type="bullet">
    /// <item>A hunter sees in a cone (<see cref="FieldOfView"/>) as far as the light lets him: full by day, under half at
    /// night (a torch shows him a little around himself), less in rain and fog; a hero carrying a light is seen from
    /// far at any hour.</item>
    /// <item>In cover (a bush, tall grass) the hero is unseen until a hunter is almost on top of him.</item>
    /// <item>Seeing isn't spotting: awareness fills, fast up close, slowly at the edge of sight; full = spotted.</item>
    /// <item>Running cracks branches: heard around the hero (less in rain); walking is heard only close by.</item>
    /// <item>A knockout needs the hunter unaware and the hero behind him.</item>
    /// </list>
    /// </summary>
    public static class Stealth
    {
        public const float FieldOfView = 120f;
        /// <summary>Within this the hero in cover is found anyway (someone walks into the bush).</summary>
        public const float CoverFoundAt = 2.5f;
        /// <summary>Seconds to fill awareness at point blank and at the edge of sight.</summary>
        public const float SpotNear = 0.35f, SpotFar = 1.6f;
        /// <summary>Awareness lost per second while he's out of sight.</summary>
        public const float Forget = 0.25f;
        /// <summary>How far running and walking are heard (m, dry weather).</summary>
        public const float RunHeard = 12f, WalkHeard = 3f;
        /// <summary>At night, how far a hunter's torch lets him see, and a hero's own light shows him.</summary>
        public const float TorchSight = 7f, LitHeroSight = 22f;
        /// <summary>The angle off a hunter's facing beyond which the hero counts as behind him.</summary>
        public const float BehindAngle = 110f;

        /// <summary>1 in daylight, <see cref="NightShare"/> in the dark, eased through dawn (5–7) and dusk (18–20).</summary>
        public const float NightShare = 0.4f;
        /// <summary>Chapter VII: the share of his daylight sight a hunter keeps, in the dead of night, for a hero who
        /// carries no light.</summary>
        public const float UnlitNightShare = 0.18f;
        public static float Daylight(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            float t = hour < 12f ? Mathf.InverseLerp(5f, 7f, hour) : 1f - Mathf.InverseLerp(18f, 20f, hour);
            return Mathf.Lerp(NightShare, 1f, Mathf.SmoothStep(0f, 1f, t));
        }

        /// <summary>How far a hunter sees the hero right now.</summary>
        /// <summary>0..1 a full moon tonight (Chapter VII sets it): everyone sees further by it.</summary>
        public static float Moonlight;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMoon() => Moonlight = 0f;

        public static float SightRange(float baseRange, float hour, float rain01, bool fog, bool heroLit, bool hunterTorch)
        {
            float day = Daylight(hour);
            if (Moonlight > 0f && day < StarTiers.FullMoonSight) day = Mathf.Lerp(day, StarTiers.FullMoonSight, Mathf.Clamp01(Moonlight));
            // Chapter VII's black nights: a hero with no light in his hand is far harder to make out, from dusk on (the
            // user, 2026-11-14: "at night or at dusk their field of sight shrinks, it's harder for them to make me out:
            // a great deal less if I carry no light"). Without a light he is seen at under a fifth of the daylight
            // range, which leaves a torch-bearer his own torch's circle and no more
            float share = StarTiers.On && !heroLit ? Mathf.Lerp(UnlitNightShare, 1f, Mathf.InverseLerp(NightShare, 1f, day)) : day;
            float r = baseRange * share;
            if (hunterTorch && day < 0.99f) r = Mathf.Max(r, TorchSight);
            r *= 1f - 0.35f * Mathf.Clamp01(rain01);
            if (fog) r *= 0.6f;
            if (heroLit) r = Mathf.Max(r, LitHeroSight * (fog ? 0.6f : 1f));
            return r;
        }

        /// <summary>The hero is inside the hunter's cone and range (line of sight is checked separately).</summary>
        public static bool InCone(Vector3 eye, Vector3 forward, Vector3 target, float range, float fovDeg = FieldOfView)
        {
            Vector3 d = target - eye; d.y = 0f;
            float dist = d.magnitude;
            if (dist > range) return false;
            if (dist < 0.75f) return true;
            forward.y = 0f;
            return Vector3.Angle(forward, d) <= fovDeg * 0.5f;
        }

        /// <summary>Awareness gained per second at this distance (out of the given sight range).</summary>
        public static float AwarenessRate(float dist, float range, bool running)
        {
            float t = range > 0.01f ? Mathf.Clamp01(dist / range) : 1f;
            float seconds = Mathf.Lerp(SpotNear, SpotFar, t);
            return (running ? 1.5f : 1f) / seconds;
        }

        /// <summary>Unseen in cover unless a hunter is right there.</summary>
        public static bool HiddenByCover(bool inCover, float dist) => inCover && dist > CoverFoundAt;

        /// <summary>How far the hero's steps are heard.</summary>
        public static float NoiseRange(bool running, bool moving, float rain01)
        {
            float r = running ? RunHeard : moving ? WalkHeard : 0f;
            return r * (1f - 0.5f * Mathf.Clamp01(rain01));
        }

        /// <summary>The hero stands behind the hunter (for a knockout).</summary>
        public static bool Behind(Vector3 hunterPos, Vector3 hunterForward, Vector3 heroPos)
        {
            Vector3 d = heroPos - hunterPos; d.y = 0f; hunterForward.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(hunterForward, d) >= BehindAngle;
        }
    }
}
