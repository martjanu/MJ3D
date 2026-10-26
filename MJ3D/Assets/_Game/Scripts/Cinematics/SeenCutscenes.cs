using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Which cutscenes this player has ever watched (any save, any new game) — the Extras gallery shows only those.
    /// Kept beside the save in its own small file, so a new game or a deleted save doesn't lock them again.
    /// Keys are the names cutscenes start with (<see cref="Cutscene.Begin"/>).
    /// </summary>
    public static class SeenCutscenes
    {
        public const string FileName = "seen_cutscenes.json";

        [Serializable] class Data { public List<string> names = new List<string>(); }

        static HashSet<string> seen;
        static string pathOverride;

        static string FilePath => pathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        public static bool Has(string name) { Load(); return !string.IsNullOrEmpty(name) && seen.Contains(name); }
        public static int Count { get { Load(); return seen.Count; } }

        public static void Mark(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            Load();
            if (seen.Add(name)) Write();
        }

        /// <summary>Tests: read and write somewhere else (null = back to the real file).</summary>
        public static void UseFile(string path) { pathOverride = path; seen = null; }

        static void Load()
        {
            if (seen != null) return;
            seen = new HashSet<string>();
            try
            {
                if (!File.Exists(FilePath)) return;
                var d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (d != null && d.names != null) foreach (var n in d.names) if (!string.IsNullOrEmpty(n)) seen.Add(n);
            }
            catch (Exception e) { Debug.LogWarning("[Cutscenes] Could not read " + FilePath + ": " + e.Message); }
        }

        static void Write()
        {
            string tmp = FilePath + ".tmp";
            try
            {
                var d = new Data(); d.names.AddRange(seen); d.names.Sort(StringComparer.Ordinal);
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning("[Cutscenes] Could not write " + FilePath + ": " + e.Message); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { seen = null; pathOverride = null; }
    }
}
