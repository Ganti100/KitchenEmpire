using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.GameMode;

namespace KitchenEmpire.UI.HUD
{
    public sealed class PersistentUIController : MonoBehaviour
    {
        [Header("Top Bars")]
        [SerializeField] private GameObject restaurantTopBarRoot;
        [SerializeField] private GameObject homeTopBarRoot;

        private IGameModeService _gameMode;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _gameMode = GameContext.Current.GameModeService;
        }

        private void OnEnable()
        {
            if (_gameMode != null)
                _gameMode.ModeChanged += OnModeChanged;

            // IMPORTANT: default to Menu (no top bars) if anything is missing
            ApplyMode(_gameMode != null ? _gameMode.CurrentMode : GameMode.Menu);
        }

        private void OnDisable()
        {
            if (_gameMode != null)
                _gameMode.ModeChanged -= OnModeChanged;
        }

        private void OnModeChanged(GameMode mode) => ApplyMode(mode);

        private void ApplyMode(GameMode mode)
        {
            bool showRestaurant = mode == GameMode.RestaurantDay;
            bool showHome = mode == GameMode.Home;

            if (restaurantTopBarRoot != null)
                restaurantTopBarRoot.SetActive(showRestaurant);

            if (homeTopBarRoot != null)
                homeTopBarRoot.SetActive(showHome);
        }
    }
}
