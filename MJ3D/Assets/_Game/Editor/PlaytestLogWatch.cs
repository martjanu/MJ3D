using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Editor-only play-test aid for long unattended runs (the Cutscene Gallery's "Play all"): while on, it keeps a
    /// timeline of every cutscene that starts and ends (with its length), every error, exception and warning and every
    /// "[Gallery]" message — each tagged with the cutscene playing and the scene — and every hero death.
    /// <see cref="Start"/> after entering Play mode, <see cref="Report"/> to read.
    /// </summary>
    public static class PlaytestLogWatch
    {
        static readonly List<string> lines = new List<string>();
        static bool on;
        static string playing;
        static float playingSince;
        static int deaths = -1;

        public static void Start()
        {
            lines.Clear(); playing = null; deaths = -1;
            if (!on) { EditorApplication.update += Tick; Application.logMessageReceived += OnLog; on = true; }
        }

        public static void Stop() { if (on) { EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog; on = false; } }

        public static string Report() => lines.Count == 0 ? "nothing" : string.Join("\n", lines);

        /// <summary>Only the errors, warnings, gallery messages and deaths (no timeline).</summary>
        public static string Problems()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in lines) if (!l.Contains("] START ") && !l.Contains("] END ")) sb.AppendLine(l);
            return sb.Length == 0 ? "none" : sb.ToString();
        }

        static string Stamp => "[" + Time.unscaledTime.ToString("F0") + " " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "]";

        static void OnLog(string message, string stack, LogType type)
        {
            if (message == null) return;
            bool gallery = message.StartsWith("[Gallery]");
            if (type == LogType.Log && !gallery) return;
            string first = message.Split('\n')[0];
            string where = "";
            if (type != LogType.Log && !string.IsNullOrEmpty(stack))
                foreach (var s in stack.Split('\n')) if (s.Contains("Assets/_Game/")) { where = "  @ " + s.Trim(); break; }
            lines.Add(Stamp + " " + (gallery ? "GALLERY" : type.ToString().ToUpperInvariant()) + " during '" + (playing ?? "-") + "': " + first + where);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            var c = Cinematics.Cutscene.Current;
            string now = c != null && Cinematics.Cutscene.Active ? c.gameObject.name : null;
            if (now != playing)
            {
                if (playing != null) lines.Add(Stamp + " END " + playing + " (" + (Time.unscaledTime - playingSince).ToString("F0") + " s)");
                if (now != null) { lines.Add(Stamp + " START " + now); playingSince = Time.unscaledTime; }
                playing = now;
            }
            var gs = World.GameSession.Current;
            if (gs != null)
            {
                int d = gs.Statistics.Deaths;
                if (deaths >= 0 && d > deaths) lines.Add(Stamp + " HERO DIED during '" + (playing ?? "-") + "'");
                deaths = d;
            }
        }
    }
}
