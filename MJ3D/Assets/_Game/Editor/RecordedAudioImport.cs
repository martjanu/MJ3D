using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Import settings for the recordings under Resources/Audio (see Ashvale.Audio.RecordedClips, 2026-10-27):
    /// sound effects mono and decompressed on load (short, played often, positioned); music and ambience streamed in stereo.
    /// </summary>
    public class RecordedAudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (p.Contains("/Resources/Audio/Sfx/"))
            {
                imp.forceToMono = true;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.6f;
            }
            else
            {
                imp.forceToMono = false;
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.7f;
            }
            imp.defaultSampleSettings = s;
        }
    }
}
