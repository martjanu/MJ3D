using System;
using System.IO;
using UnityEngine;

namespace Ashvale.Save
{
    /// <summary>
    /// The single save slot on disk: JSON in Application.persistentDataPath, written atomically
    /// (temp file, then replace, keeping the previous save as .bak). Reading falls back to the .bak
    /// if the main file is missing or broken.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "ashvale_save.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists(string path = null)
        {
            path = path ?? DefaultPath;
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var data = JsonUtility.FromJson<SaveData>(json);
            return data != null ? Migrate(data) : null;
        }

        /// <summary>Write atomically. Returns false (and logs) on failure; the old save stays intact.</summary>
        public static bool Write(SaveData data, string path = null)
        {
            path = path ?? DefaultPath;
            string tmp = path + ".tmp";
            try
            {
                data.version = SaveData.CurrentVersion;
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                File.WriteAllText(tmp, ToJson(data));
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] Could not write " + path + ": " + e.Message);
                return false;
            }
        }

        /// <summary>Read the save (or its backup). Null if there is none or both are unreadable.</summary>
        public static SaveData Read(string path = null)
        {
            path = path ?? DefaultPath;
            return TryRead(path) ?? TryRead(path + ".bak");
        }

        static SaveData TryRead(string path)
        {
            try { return File.Exists(path) ? FromJson(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning("[Save] Could not read " + path + ": " + e.Message); return null; }
        }

        /// <summary>Upgrade older save shapes to the current one (nothing to do yet at version 1).</summary>
        static SaveData Migrate(SaveData data)
        {
            if (data.version > SaveData.CurrentVersion)
                Debug.LogWarning("[Save] Save file is from a newer version (" + data.version + ").");
            return data;
        }
    }
}
