using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Shared by the scene builders and passes. Opening or creating a scene goes through here so unsaved edits in the
    /// open scene are never thrown away: Unity asks to save them first, and Cancel stops the tool. Also the shape and
    /// material helpers every builder used to carry its own copy of (2026-10-27); each builder keeps a one-line wrapper
    /// for what is its own (layer rule, static flag, world tiling, its material folder).
    /// </summary>
    public static class BuilderUtil
    {
        /// <summary>A Unity shape: named, parented, placed (world or local), scaled, coloured; collider removed unless <paramref name="collide"/>.</summary>
        public static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material m,
                                       bool collide, Quaternion? rot = null, bool local = false)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name; g.transform.SetParent(parent, false);
            if (local) { g.transform.localPosition = pos; if (rot.HasValue) g.transform.localRotation = rot.Value; }
            else { g.transform.position = pos; if (rot.HasValue) g.transform.rotation = rot.Value; }
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        /// <summary>A URP Lit material asset at <paramref name="path"/> (made if missing), colour and smoothness set, marked dirty.</summary>
        public static Material LitMaterial(string path, Color c, float smooth)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Albedo + normal map from "&lt;texPath&gt;_Albedo.png" / "_Normal.png" (either may be missing).</summary>
        public static void ApplyTextures(Material m, string texPath)
        {
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath + "_Albedo.png");
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath + "_Normal.png");
            if (a != null) m.SetTexture("_BaseMap", a);
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        }

        /// <summary>A glow of this colour (lamps, embers), not baked into GI; null switches the glow off.</summary>
        public static Material SetEmission(Material m, Color? glow)
        {
            if (glow.HasValue)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else m.DisableKeyword("_EMISSION");
            return m;
        }

        /// <summary>Alpha-blended transparent surface.</summary>
        public static Material MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            return m;
        }

        /// <summary>Unsaved changes in the open scenes: ask to save them. Cancel aborts the calling tool.</summary>
        public static void KeepUnsavedWork()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new System.OperationCanceledException("Cancelled: the open scene has unsaved changes.");
        }

        public static Scene NewEmptyScene()
        {
            KeepUnsavedWork();
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        public static Scene OpenScene(string path)
        {
            KeepUnsavedWork();
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
    }
}
