using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using KitchenEmpire.Core.Save;
using KitchenEmpire.Core.GameMode;
using KitchenEmpire.Core.Services;
using KitchenEmpire.GameTime;

namespace KitchenEmpire.Core.Bootstrap
{
    public sealed class AppBootstrapper : MonoBehaviour
    {
        [SerializeField] private string persistentUiSceneName = "PersistentUI";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            // Create services (singletons owned by GameContext)
            ISaveService saveService = new SaveService();
            IGameModeService gameModeService = new GameModeService();     // should default to Menu
            IPauseService pauseService = new PauseService();              // Time.timeScale driver uses this
            IDayTimerService dayTimerService = new DayTimerService();     // Restaurant day timer
            dayTimerService.ConfigureDuration(120f);                      // default 2 minutes (adjustable later)

            // Create context
            var context = new GameContext(saveService, gameModeService, pauseService, dayTimerService);
            GameContext.SetCurrent(context);

            // Ensure we begin in Menu mode so no top bars show in MainMenu/Claim screens.
            GameContext.Current.GameModeService.SetMode(KitchenEmpire.Core.GameMode.GameMode.Menu);

            // Load PersistentUI first so EventSystem exists immediately
            StartCoroutine(BootstrapRoutine());
        }

        private IEnumerator BootstrapRoutine()
        {
            // Load PersistentUI additively (once)
            if (!IsSceneLoaded(persistentUiSceneName))
            {
                var op = SceneManager.LoadSceneAsync(persistentUiSceneName, LoadSceneMode.Additive);
                while (op != null && !op.isDone) yield return null;
            }

            // Load MainMenu additively so PersistentUI is NOT unloaded
            if (!IsSceneLoaded(mainMenuSceneName))
            {
                var menuOp = SceneManager.LoadSceneAsync(mainMenuSceneName, LoadSceneMode.Additive);
                while (menuOp != null && !menuOp.isDone) yield return null;
            }

            // Make MainMenu the active scene
            var menuScene = SceneManager.GetSceneByName(mainMenuSceneName);
            if (menuScene.IsValid())
                SceneManager.SetActiveScene(menuScene);

            // Unload AppBootstrap scene now that we're bootstrapped
            var bootstrapScene = SceneManager.GetSceneByName("AppBootstrap");
            if (bootstrapScene.IsValid() && bootstrapScene.isLoaded)
                SceneManager.UnloadSceneAsync(bootstrapScene);
        }

        private static bool IsSceneLoaded(string sceneName)
        {
            var s = SceneManager.GetSceneByName(sceneName);
            return s.IsValid() && s.isLoaded;
        }
    }
}
