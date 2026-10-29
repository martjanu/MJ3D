using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ashvale.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>The Extras gallery: watched scenes are remembered, and every gallery entry can be unlocked by a real cutscene.</summary>
    public class GalleryTests
    {
        static string Scripts => Path.Combine(Application.dataPath, "_Game", "Scripts");
        string file;

        [SetUp] public void SetUp() { file = Path.Combine(Path.GetTempPath(), "ashvale_seen_" + System.Guid.NewGuid().ToString("N") + ".json"); SeenCutscenes.UseFile(file); }
        [TearDown] public void TearDown() { SeenCutscenes.UseFile(null); try { File.Delete(file); } catch { } }

        [Test]
        public void SeenScenes_AreRemembered_AcrossReloads()
        {
            Assert.IsFalse(SeenCutscenes.Has("Orb"));
            SeenCutscenes.Mark("Orb"); SeenCutscenes.Mark("Orb"); SeenCutscenes.Mark("Love");
            SeenCutscenes.UseFile(file);   // forget the cache: read the file again
            Assert.IsTrue(SeenCutscenes.Has("Orb"));
            Assert.IsTrue(SeenCutscenes.Has("Love"));
            Assert.AreEqual(2, SeenCutscenes.Count);
        }

        [Test]
        public void EveryGalleryEntry_HasAKey_ThatARealCutsceneStartsWith()
        {
            var gallery = File.ReadAllText(Path.Combine(Scripts, "Cinematics", "CutsceneGallery.cs"));
            var titles = Regex.Matches(gallery, @"^\s+Add\(""([^""]+)""", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            Assert.Greater(titles.Count, 40);
            var missing = CutsceneGallery.TitlesWithoutKey(titles).ToList();
            Assert.IsEmpty(missing, "gallery entries with no SeenAs key: " + string.Join(", ", missing));

            var code = string.Join("\n", Directory.GetFiles(Scripts, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
            var names = Regex.Matches(code, @"(?:Launch<\w+>|Cutscene\.Begin)\(\s*(?:[^;]*?\?\s*)?""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            names.AddRange(Regex.Matches(code, @"Launch<Tremor>\([^;]*?""([^""]+)""\s*:\s*""([^""]+)""").Cast<Match>().SelectMany(m => new[] { m.Groups[1].Value, m.Groups[2].Value }));
            // the opponent intros (Ruler's Day) start with their bout's title (Launch<OpponentIntroCutscene>(spec.title))
            var duels = File.ReadAllText(Path.Combine(Scripts, "City", "Duels.cs"));
            names.AddRange(Regex.Matches(duels, @"\btitle\s*=\s*""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value));
            // the Wildwood's region scenes start with their region's name (Launch<RegionScene>(WildwoodStory.RegionName(region)))
            names.AddRange(new[] { Ashvale.Wildwood.WildwoodStory.Pines, Ashvale.Wildwood.WildwoodStory.Marsh, Ashvale.Wildwood.WildwoodStory.OldForest }.Select(Ashvale.Wildwood.WildwoodStory.RegionName));
            // Chapter VI has no scenes yet: its card marks its own key when it's shown in a game
            if (code.Contains("SeenCutscenes.Mark(Cinematics.CutsceneGallery.ChapterSixEndKey)")) names.Add(CutsceneGallery.ChapterSixEndKey);
            var unknown = CutsceneGallery.Keys.Distinct().Where(k => !names.Contains(k)).ToList();
            Assert.IsEmpty(unknown, "SeenAs keys no cutscene starts with: " + string.Join(", ", unknown));
        }
    }
}
