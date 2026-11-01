using UnityEditor;

namespace Ashvale.EditorTools
{
    /// <summary>The sky HDRIs under Resources/Sky (World.SkyDome, 2026-11-01) import as cubemaps from their lat-long layout.</summary>
    public class SkyImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/Sky/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureShape = TextureImporterShape.TextureCube;
            imp.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.sRGBTexture = false;
        }
    }
}
