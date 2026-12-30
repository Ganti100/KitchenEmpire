using UnityEngine;

namespace KitchenEmpire.Core.SceneFlow
{
    /// <summary>
    /// Simple always-on MonoBehaviour used to start coroutines for services/loaders.
    /// Place this on an object that never gets deactivated (e.g., PersistentUIRoot).
    /// </summary>
    public sealed class CoroutineRunner : MonoBehaviour
    {
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }
    }
}
