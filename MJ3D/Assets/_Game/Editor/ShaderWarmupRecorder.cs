using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The shader variants the boot card warms up (<see cref="UI.LoadingScreen"/>), in place of
    /// <c>Shader.WarmupAllShaders</c>, which trips "incompatible keyword space" asserts on every URP shader.
    /// The editor tracks each variant it renders. After play-testing (the more chapters, the better), "Save" writes
    /// what it saw to <c>Art/Resources/ShaderWarmup.shadervariants</c>. That file also keeps those variants in the
    /// build. A variant missing from it still works: it compiles the first time it is drawn, as before.
    /// </summary>
    public static class ShaderWarmupRecorder
    {
        public const string AssetPath = "Assets/_Game/Art/Resources/" + UI.LoadingScreen.WarmupCollection + ".shadervariants";
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static object Call(string method, params object[] args)
        {
            var m = typeof(ShaderUtil).GetMethod(method, Any);
            if (m == null) { Debug.LogError("[Shader warm-up] ShaderUtil." + method + " is missing in this Unity version."); return null; }
            return m.Invoke(null, args);
        }

        [MenuItem("Ashvale/Shader Warm-up/Save Tracked Variants")]
        public static void Save()
        {
            var shaders = Call("GetCurrentShaderVariantCollectionShaderCount");
            var variants = Call("GetCurrentShaderVariantCollectionVariantCount");
            // merge with what is already saved, so an editor session that only saw one chapter never drops the others
            var old = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(AssetPath);
            ShaderVariantCollection keep = null;
            if (old != null) keep = Object.Instantiate(old);
            Call("SaveCurrentShaderVariantCollection", AssetPath);
            AssetDatabase.ImportAsset(AssetPath);
            var saved = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(AssetPath);
            if (saved != null && keep != null)
            {
                var so = new SerializedObject(keep);
                var shadersProp = so.FindProperty("m_Shaders");
                for (int i = 0; i < shadersProp.arraySize; i++)
                {
                    var entry = shadersProp.GetArrayElementAtIndex(i);
                    var shader = entry.FindPropertyRelative("first").objectReferenceValue as Shader;
                    var list = entry.FindPropertyRelative("second.variants");
                    if (shader == null || list == null) continue;
                    for (int v = 0; v < list.arraySize; v++)
                    {
                        var item = list.GetArrayElementAtIndex(v);
                        var words = item.FindPropertyRelative("keywords").stringValue;
                        var pass = (UnityEngine.Rendering.PassType)item.FindPropertyRelative("passType").intValue;
                        try { saved.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, string.IsNullOrEmpty(words) ? new string[0] : words.Split(' '))); }
                        catch (System.ArgumentException) { }   // the shader changed since and lost that variant: drop it
                    }
                }
                Object.DestroyImmediate(keep);
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Shader warm-up] Tracked this session: " + shaders + " shaders, " + variants + " variants. Saved: " +
                      (saved != null ? saved.shaderCount + " shaders, " + saved.variantCount + " variants" : "nothing") + " → " + AssetPath);
        }

        [MenuItem("Ashvale/Shader Warm-up/Clear Tracked Variants")]
        public static void Clear()
        {
            Call("ClearCurrentShaderVariantCollection");
            Debug.Log("[Shader warm-up] The editor's tracked variants were cleared (the saved collection is unchanged).");
        }
    }
}
