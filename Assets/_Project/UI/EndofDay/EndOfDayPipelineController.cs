using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Services;
using KitchenEmpire.GameTime;
using KitchenEmpire.Restaurants.Runtime;

namespace KitchenEmpire.UI.EndOfDay
{
    public sealed class EndOfDayPipelineController : MonoBehaviour
    {
        [Header("Overlay Roots (PersistentUI)")]
        [SerializeField] private GameObject closingBannerRoot;
        [SerializeField] private GameObject endOfDayOverlayRoot;

        [Header("Timing")]
        [SerializeField] private float transitionDelaySeconds = 0.2f;

        [Header("Scene Names")]
        [SerializeField] private string restaurantRuntimeSceneName = "RestaurantRuntime";

        private IDayTimerService _timer;
        private IPauseService _pause;

        private bool _running;

        private void Awake()
        {
            _timer = GameContext.Current.DayTimerService;
            _pause = GameContext.Current.PauseService;

            if (closingBannerRoot != null) closingBannerRoot.SetActive(false);
            if (endOfDayOverlayRoot != null) endOfDayOverlayRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (_timer != null)
                _timer.ClosingStarted += OnClosingStarted;
        }

        private void OnDisable()
        {
            if (_timer != null)
                _timer.ClosingStarted -= OnClosingStarted;
        }

        private void OnClosingStarted()
        {
            if (_running) return;
            _running = true;

            StartCoroutine(ClosingToEndOfDayRoutine());
        }

        private IEnumerator ClosingToEndOfDayRoutine()
        {
            // Do NOT pause here.
            // Customers must keep moving so the adapter can drain to zero.

            if (closingBannerRoot != null) closingBannerRoot.SetActive(true);
            if (endOfDayOverlayRoot != null) endOfDayOverlayRoot.SetActive(false);

            if (transitionDelaySeconds > 0f)
                yield return new WaitForSecondsRealtime(transitionDelaySeconds);

            var adapter = FindClosingAdapter();

            if (adapter != null)
            {
                adapter.BeginClosing();

                while (adapter.ActiveCustomerCount > 0)
                    yield return null;
            }

            if (closingBannerRoot != null) closingBannerRoot.SetActive(false);
            if (endOfDayOverlayRoot != null) endOfDayOverlayRoot.SetActive(true);

            // Pause only after the end-of-day overlay is visible.
            _pause?.SetPaused(true);

            _running = false;
        }

        private IRestaurantClosingAdapter FindClosingAdapter()
        {
            var runtime = SceneManager.GetSceneByName(restaurantRuntimeSceneName);
            var adapter = FindAdapterInScene(runtime);
            if (adapter != null) return adapter;

            return FindAdapterInScene(SceneManager.GetActiveScene());
        }

        private static IRestaurantClosingAdapter FindAdapterInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var adapter = roots[i].GetComponentInChildren<IRestaurantClosingAdapter>(includeInactive: true);
                if (adapter != null)
                    return adapter;
            }

            return null;
        }
    }
}