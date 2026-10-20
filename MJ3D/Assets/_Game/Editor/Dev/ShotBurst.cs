using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>Dev tool for checking cutscenes from outside: a screenshot every few seconds while in play mode (Temp/Screenshots).</summary>
    public static class ShotBurst
    {
        static string prefix; static float interval, next; static int left, index;

        public static void Start(string name, float everySeconds, int count)
        {
            System.IO.Directory.CreateDirectory("Temp/Screenshots");
            prefix = name; interval = everySeconds; left = count; index = 0; next = 0f;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        /// <summary>Test helper: while the siege runs, every mound gets struck by the hero (turned, then killed).</summary>
        public static void AutoDefend(bool on)
        {
            EditorApplication.update -= Defend;
            if (on) EditorApplication.update += Defend;
        }

        static float nextDefend;
        static void Defend()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Defend; return; }
            if (Time.realtimeSinceStartup < nextDefend) return;
            nextDefend = Time.realtimeSinceStartup + 1.5f;
            var hero = Ashvale.Player.Hero.Current;
            if (hero == null) return;
            foreach (var m in Object.FindObjectsByType<Ashvale.Desert.SandMound>(FindObjectsSortMode.None))
                if (m != null && !m.Done) m.Damageable.ApplyDamage(Ashvale.Combat.DamageInfo.Simple(99999f, Ashvale.Combat.DamageType.Physical, hero.gameObject));
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || left <= 0) { EditorApplication.update -= Tick; return; }
            if (Time.realtimeSinceStartup < next) return;
            next = Time.realtimeSinceStartup + interval;
            ScreenCapture.CaptureScreenshot("Temp/Screenshots/" + prefix + "_" + index.ToString("00") + ".png");
            index++; left--;
        }
    }
}
