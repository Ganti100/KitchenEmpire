using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;
using KitchenEmpire.Core.SceneFlow;

namespace KitchenEmpire.UI.Screens
{
    public sealed class MainMenuScreenController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button loadGameButton;

        [Header("New Game Confirmation Dialog")]
        [SerializeField] private GameObject confirmDialogRoot; // Panel root
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [Header("Scene Names")]
        [SerializeField] private string restaurantRuntimeSceneName = "RestaurantRuntime";
        [SerializeField] private string claimFirstRestaurantSceneName = "ClaimFirstRestaurant";

        [Header("Persistent UI Scene")]
        [SerializeField] private string persistentUiSceneName = "PersistentUI";

        private ISaveService _save;
        private RuntimeSceneLoader _runtimeLoader;

        private void Awake()
        {
            _save = GameContext.Current.SaveService;
            _runtimeLoader = new RuntimeSceneLoader(this, persistentUiSceneName);

            if (confirmDialogRoot != null)
                confirmDialogRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Register listeners (and avoid duplicates)
            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
            if (loadGameButton != null) loadGameButton.onClick.AddListener(OnLoadGameClicked);

            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(OnConfirmYes);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(HideConfirm);
        }

        private void OnDisable()
        {
            // Unregister listeners
            if (newGameButton != null) newGameButton.onClick.RemoveListener(OnNewGameClicked);
            if (loadGameButton != null) loadGameButton.onClick.RemoveListener(OnLoadGameClicked);

            if (confirmYesButton != null) confirmYesButton.onClick.RemoveListener(OnConfirmYes);
            if (confirmNoButton != null) confirmNoButton.onClick.RemoveListener(HideConfirm);
        }

        private void Start()
        {
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            // Load disabled unless save exists.
            if (loadGameButton != null)
                loadGameButton.interactable = _save != null && _save.HasSave();
        }

        private void OnNewGameClicked()
        {
            if (_save == null) return;

            // Always confirm if a save exists (your requirement).
            if (_save.HasSave())
            {
                ShowConfirm();
                return;
            }

            CreateFreshSaveAndGoToClaim();
        }

        private void OnLoadGameClicked()
        {
            if (_save == null) return;

            if (!_save.HasSave())
            {
                RefreshButtons();
                return;
            }

            // IMPORTANT: Use RuntimeSceneLoader so PersistentUI does NOT get unloaded.
            _runtimeLoader.LoadRuntimeScene(restaurantRuntimeSceneName);
        }

        private void OnConfirmYes()
        {
            HideConfirm();
            CreateFreshSaveAndGoToClaim();
        }

        private void CreateFreshSaveAndGoToClaim()
        {
            _save.DeleteSave();

            var data = _save.CreateNew();
            _save.Save(data);

            // IMPORTANT: Load ClaimFirstRestaurant additively so PersistentUI stays loaded.
            StartCoroutine(LoadSceneAdditiveAndUnloadThisScene(claimFirstRestaurantSceneName));
        }

        private IEnumerator LoadSceneAdditiveAndUnloadThisScene(string sceneToLoad)
        {
            var op = SceneManager.LoadSceneAsync(sceneToLoad, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;

            var loadedScene = SceneManager.GetSceneByName(sceneToLoad);
            if (loadedScene.IsValid())
                SceneManager.SetActiveScene(loadedScene);

            // Unload THIS scene (MainMenu) after transition.
            var current = gameObject.scene;
            if (current.IsValid() && current.isLoaded)
                SceneManager.UnloadSceneAsync(current);
        }

        private void ShowConfirm()
        {
            if (confirmDialogRoot != null)
                confirmDialogRoot.SetActive(true);
        }

        private void HideConfirm()
        {
            if (confirmDialogRoot != null)
                confirmDialogRoot.SetActive(false);
        }
    }
}
