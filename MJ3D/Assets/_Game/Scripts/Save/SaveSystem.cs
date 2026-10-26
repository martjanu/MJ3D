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

        public static string DefaultPath
        {
            get
            {
                if (!legacyChecked) { legacyChecked = true; CopyLegacySave(LegacyFolder, Application.persistentDataPath); }
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        static bool legacyChecked;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => legacyChecked = false;

        /// <summary>Where saves lived before the game had its studio and product name ("DefaultCompany/MJ3D", next to
        /// "MJStudio/Ashvale" under LocalLow). Null when it can't be worked out.</summary>
        static string LegacyFolder
        {
            get
            {
                var root = Directory.GetParent(Application.persistentDataPath)?.Parent;
                return root != null ? Path.Combine(root.FullName, "DefaultCompany", "MJ3D") : null;
            }
        }

        /// <summary>First start under a new folder: copy the old save (and its .bak) across. Copies only — the old
        /// files stay where they were — and only when the new folder has no save of its own. True if it copied.</summary>
        public static bool CopyLegacySave(string fromFolder, string toFolder)
        {
            try
            {
                if (string.IsNullOrEmpty(fromFolder) || string.IsNullOrEmpty(toFolder)) return false;
                if (string.Equals(Path.GetFullPath(fromFolder).TrimEnd('/', '\\'), Path.GetFullPath(toFolder).TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase)) return false;
                string from = Path.Combine(fromFolder, FileName), to = Path.Combine(toFolder, FileName);
                if (Exists(to) || !Exists(from)) return false;
                Directory.CreateDirectory(toFolder);
                if (File.Exists(from)) File.Copy(from, to);
                if (File.Exists(from + ".bak")) File.Copy(from + ".bak", to + ".bak");
                Debug.Log("[Save] Copied the save from " + fromFolder + " to " + toFolder + ".");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Could not copy the old save from " + fromFolder + ": " + e.Message);
                return false;
            }
        }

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
