using UnityEngine;

namespace Ashvale
{
    /// <summary>Helpers for the shared character visuals (tinting without duplicating materials).</summary>
    public static class CharacterVisual
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static MaterialPropertyBlock block;

        /// <summary>Multiply the colormap by a tint on every renderer of the visual.</summary>
        public static void Tint(GameObject visual, Color tint)
        {
            if (visual == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("AF_")) continue;   // the anglerfish's own parts keep their colours
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, tint);
                block.SetColor(ColorId, tint);
                r.SetPropertyBlock(block);
            }
        }
    }
}
