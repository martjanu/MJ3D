using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Destroys meshes and materials made at runtime (<c>new Mesh()</c>, <c>new Material(...)</c>) together with the
    /// object that uses them. Unity frees neither when the GameObject goes; without this every dungeon floor, sandworm
    /// or web patch leaves its assets in memory until the next scene load.
    /// </summary>
    [DisallowMultipleComponent]
    public class RuntimeAssetOwner : MonoBehaviour
    {
        readonly List<Object> owned = new List<Object>();

        /// <summary>Hand a runtime-made asset to <paramref name="go"/>: it is destroyed when <paramref name="go"/> is.
        /// Returns the asset, so it can wrap the <c>new</c>.</summary>
        public static T Own<T>(GameObject go, T asset) where T : Object
        {
            if (go == null || asset == null) return asset;
            var o = go.GetComponent<RuntimeAssetOwner>();
            if (o == null) o = go.AddComponent<RuntimeAssetOwner>();
            o.owned.Add(asset);
            return asset;
        }

        void OnDestroy()
        {
            foreach (var a in owned) if (a != null) Destroy(a);
            owned.Clear();
        }
    }
}
