using UnityEngine;
using UnityEngine.UI;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Restaurants;
using KitchenEmpire.Core.SceneFlow;

namespace KitchenEmpire.UI.Screens
{
    public sealed class ClaimFirstRestaurantScreenController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button claimButton;

        [Header("Runtime Scene Name")]
        [SerializeField] private string firstRestaurantSceneName = "RestaurantRuntime";

        private RuntimeSceneLoader _runtimeLoader;

        private void Awake()
        {
            // We use a loader that keeps PersistentUI alive.
            _runtimeLoader = new RuntimeSceneLoader(this, persistentUiSceneName: "PersistentUI");

            claimButton.onClick.AddListener(OnClaimClicked);
        }

        private void OnClaimClicked()
        {
            var saveService = GameContext.Current.SaveService;

            // Load the existing new-game save (created on New Game)
            var data = saveService.Load();

            // Stamp in coffee shop restaurant
            FirstRestaurantFactory.ClaimFirstRestaurant(data);

            // Save it
            saveService.Save(data);

            // Load the runtime scene (with PersistentUI)
            _runtimeLoader.LoadRuntimeScene(firstRestaurantSceneName);
        }
    }
}
