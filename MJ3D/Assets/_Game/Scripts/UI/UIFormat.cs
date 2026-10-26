using UnityEngine;

namespace Ashvale.UI
{
    /// <summary>Text the HUD writes every frame, made once instead of per call (no garbage per frame).</summary>
    public static class UIFormat
    {
        static readonly string[] percents = BuildPercents();

        static string[] BuildPercents()
        {
            var p = new string[101];
            for (int i = 0; i <= 100; i++) p[i] = i + "%";
            return p;
        }

        /// <summary>0..1 as "0%".."100%" (clamped).</summary>
        public static string Percent(float v) => percents[Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)];
    }
}
