using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The hero's scent trail for the trackers' dogs (a plain class, tested): a point every <see cref="Spacing"/> metres,
    /// the last <see cref="MaxPoints"/> kept, each fading after <see cref="Lifetime"/> seconds. Water breaks it: everything
    /// laid before he waded in is gone, so a dog on it comes to the bank and stops.
    /// </summary>
    public class HeroTrail
    {
        public const float Spacing = 2.5f, Lifetime = 240f;
        public const int MaxPoints = 120;

        struct Mark { public Vector3 at; public float time; }
        readonly List<Mark> marks = new List<Mark>();

        public int Count => marks.Count;
        public Vector3 this[int i] => marks[i].at;
        public Vector3 Newest => marks.Count > 0 ? marks[marks.Count - 1].at : Vector3.zero;

        /// <summary>The hero is here at <paramref name="time"/>: a new mark once he's a step further on.</summary>
        public void Walk(Vector3 at, float time)
        {
            if (marks.Count > 0 && (marks[marks.Count - 1].at - at).sqrMagnitude < Spacing * Spacing) return;
            marks.Add(new Mark { at = at, time = time });
            if (marks.Count > MaxPoints) marks.RemoveAt(0);
        }

        /// <summary>Old marks fade away.</summary>
        public void Fade(float now)
        {
            int n = 0;
            while (n < marks.Count && now - marks[n].time > Lifetime) n++;
            if (n > 0) marks.RemoveRange(0, n);
        }

        /// <summary>Waded into water: the trail so far is lost.</summary>
        public void Break() => marks.Clear();

        /// <summary>Where a dog standing at <paramref name="from"/> goes next: the mark after the nearest one within
        /// <paramref name="smell"/> metres (toward the hero), or -1 when it has no trail to follow.</summary>
        public int NextFor(Vector3 from, float smell)
        {
            int best = -1; float bd = smell * smell;
            for (int i = 0; i < marks.Count; i++)
            {
                Vector3 d = marks[i].at - from; d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq <= bd) { bd = sq; best = i; }
            }
            if (best < 0) return -1;
            return Mathf.Min(best + 1, marks.Count - 1);
        }
    }
}
