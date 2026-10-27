using System.Collections;
using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// A persistent object to run one coroutine on, for code that has no MonoBehaviour of its own — editor tools during
    /// a play test (a component from the editor-only assembly can't be added to a game object). Survives scene loads
    /// and removes itself when the routine ends.
    /// </summary>
    public class CoroutineHost : MonoBehaviour
    {
        public static Coroutine Run(IEnumerator routine, string name = "Coroutine Host")
        {
            var go = new GameObject(name);
            DontDestroyOnLoad(go);
            return go.AddComponent<CoroutineHost>().StartCoroutine(Wrap(routine, go));
        }

        static IEnumerator Wrap(IEnumerator routine, GameObject go)
        {
            yield return routine;
            if (go != null) Destroy(go);
        }
    }
}
