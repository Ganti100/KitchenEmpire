using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using KitchenEmpire.Core.Bootstrap;

namespace KitchenEmpire.Core.SceneFlow
{
    public sealed class RuntimeSceneLoader
    {
        private readonly MonoBehaviour _coroutineHost;
        private readonly string _persistentUiSceneName;

        private readonly string _homeSceneName;
        private readonly string _restaurantScenePrefix;

        public RuntimeSceneLoader(
            MonoBehaviour coroutineHost,
            string persistentUiSceneName = "PersistentUI",
            string homeSceneName = "HomeRuntime",
            string restaurantScenePrefix = "RestaurantRuntime")
        {
            _coroutineHost = coroutineHost;
            _persistentUiSceneName = persistentUiSceneName;
            _homeSceneName = homeSceneName;
            _restaurantScenePrefix = restaurantScenePrefix;
        }

        public void LoadRuntimeScene(string runtimeSceneName) =>
            _coroutineHost.StartCoroutine(LoadRoutine(runtimeSceneName, forceReload: false));

        public void LoadRuntimeScene(string runtimeSceneName, bool forceReload) =>
            _coroutineHost.StartCoroutine(LoadRoutine(runtimeSceneName, forceReload));

        private IEnumerator LoadRoutine(string runtimeSceneName, bool forceReload)
        {
            // Ensure PersistentUI is loaded
            if (!IsSceneLoaded(_persistentUiSceneName))
            {
                var loadPersistent = SceneManager.LoadSceneAsync(_persistentUiSceneName, LoadSceneMode.Additive);
                while (loadPersistent != null && !loadPersistent.isDone) yield return null;
            }

            // Force reload if requested
            if (forceReload && IsSceneLoaded(runtimeSceneName))
            {
                // Switch active scene away from the one we’re unloading
                var persistent = SceneManager.GetSceneByName(_persistentUiSceneName);
                if (persistent.IsValid())
                    SceneManager.SetActiveScene(persistent);

                var unload = SceneManager.UnloadSceneAsync(runtimeSceneName);
                while (unload != null && !unload.isDone) yield return null;
            }

            // Load runtime scene if needed
            if (!IsSceneLoaded(runtimeSceneName))
            {
                var loadRuntime = SceneManager.LoadSceneAsync(runtimeSceneName, LoadSceneMode.Additive);
                while (loadRuntime != null && !loadRuntime.isDone) yield return null;
            }

            // Set runtime active
            var runtimeScene = SceneManager.GetSceneByName(runtimeSceneName);
            if (runtimeScene.IsValid())
                SceneManager.SetActiveScene(runtimeScene);

            // Mode + pause rules
            var modeService = GameContext.Current.GameModeService;

            if (runtimeSceneName == _homeSceneName)
            {
                modeService.SetMode(KitchenEmpire.Core.GameMode.GameMode.Home);
                GameContext.Current.PauseService.SetPaused(true); // Home must not progress time
            }
            else if (runtimeSceneName.StartsWith(_restaurantScenePrefix))
            {
                modeService.SetMode(KitchenEmpire.Core.GameMode.GameMode.RestaurantDay);
                GameContext.Current.PauseService.SetPaused(false);
            }
            else
            {
                modeService.SetMode(KitchenEmpire.Core.GameMode.GameMode.RestaurantDay);
                GameContext.Current.PauseService.SetPaused(false);
            }

            // Unload other scenes except PersistentUI + runtime
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.IsValid() || !s.isLoaded) continue;

                if (s.name == _persistentUiSceneName) continue;
                if (s.name == runtimeSceneName) continue;

                if (s.name == "AppBootstrap" || s.name == "MainMenu" || s.name == "ClaimFirstRestaurant")
                {
                    SceneManager.UnloadSceneAsync(s);
                    continue;
                }

                SceneManager.UnloadSceneAsync(s);
            }
        }

        private static bool IsSceneLoaded(string sceneName)
        {
            var s = SceneManager.GetSceneByName(sceneName);
            return s.IsValid() && s.isLoaded;
        }
    }
}
