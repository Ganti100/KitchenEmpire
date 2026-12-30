using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;
using KitchenEmpire.Core.Services;
using KitchenEmpire.Core.Restaurants;
using KitchenEmpire.Core.Events;
using KitchenEmpire.UI.HUD;

namespace KitchenEmpire.UI.EndOfDay
{
    public sealed class EndOfDayOverlayController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text summaryText;

        [Header("Next Day Selection UI")]
        [SerializeField] private TMP_Text nextDayRestaurantText;
        [SerializeField] private Button changeNextDayRestaurantButton;

        [Header("Primary Action")]
        [SerializeField] private Button continueButton;

        [Header("Overlay Roots (Optional)")]
        [SerializeField] private GameObject endOfDayOverlayRoot;
        [SerializeField] private GameObject closingBannerRoot;

        [Header("Empire Overlay Root (PersistentUI)")]
        [SerializeField] private GameObject empireOverlayRoot;

        [Header("Runtime Scene Names")]
        [SerializeField] private string restaurantRuntimeSceneName = "RestaurantRuntime";

        private ISaveService _save;
        private IPauseService _pause;

        private Coroutine _refreshAfterEmpireRoutine;
        private bool _continuing;

        private void Awake()
        {
            _save = GameContext.Current.SaveService;
            _pause = GameContext.Current.PauseService;

            if (endOfDayOverlayRoot == null) endOfDayOverlayRoot = gameObject;
        }

        private void OnEnable()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (changeNextDayRestaurantButton != null)
                changeNextDayRestaurantButton.onClick.AddListener(OnChangeNextDayRestaurant);

            RefreshText();
            _pause?.SetPaused(true);
        }

        private void OnDisable()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(OnContinue);
            if (changeNextDayRestaurantButton != null)
                changeNextDayRestaurantButton.onClick.RemoveListener(OnChangeNextDayRestaurant);

            if (_refreshAfterEmpireRoutine != null)
            {
                StopCoroutine(_refreshAfterEmpireRoutine);
                _refreshAfterEmpireRoutine = null;
            }
        }

        private void RefreshText()
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            if (titleText != null)
                titleText.text = $"End of Day {data.CurrentDayIndex}";

            if (summaryText != null)
                summaryText.text =
                    $"Cash: ${data.CashDollars}\n" +
                    $"Active Today: {RestaurantNameResolver.ResolveInstanceIdToDisplayName(data, data.ActiveRestaurantInstanceId)}\n\n" +
                    $"(Summary details coming next: revenue, staff costs, etc.)";

            if (nextDayRestaurantText != null)
            {
                var nextInstanceId = string.IsNullOrWhiteSpace(data.NextDayRestaurantInstanceId)
                    ? data.ActiveRestaurantInstanceId
                    : data.NextDayRestaurantInstanceId;

                nextDayRestaurantText.text = $"NEXT DAY RESTAURANT:\n" +
                    RestaurantNameResolver.ResolveInstanceIdToDisplayName(data, nextInstanceId);
            }
        }

        private void OnChangeNextDayRestaurant()
        {
            if (empireOverlayRoot == null)
            {
                Debug.LogWarning("[EndOfDayOverlayController] EmpireOverlayRoot not assigned.");
                return;
            }

            empireOverlayRoot.SetActive(true);

            if (_refreshAfterEmpireRoutine != null)
                StopCoroutine(_refreshAfterEmpireRoutine);

            _refreshAfterEmpireRoutine = StartCoroutine(RefreshAfterEmpireCloses());
        }

        private IEnumerator RefreshAfterEmpireCloses()
        {
            while (empireOverlayRoot != null && empireOverlayRoot.activeInHierarchy)
                yield return null;

            RefreshText();
            _refreshAfterEmpireRoutine = null;
        }

        private void OnContinue()
        {
            if (_continuing) return;
            _continuing = true;

            // IMPORTANT: Start coroutine on a persistent object, NOT on this one.
            // We cannot deactivate this GameObject while a coroutine is running on it.
            // We use PersistentUIController as the coroutine host since it is always active.
            var host = FindFirstObjectByType<PersistentUIController>();
            if (host != null)
                host.StartCoroutine(ContinueRoutine());
            else
                StartCoroutine(ContinueRoutine()); // fallback
        }

        private IEnumerator ContinueRoutine()
        {
            if (_save == null || !_save.HasSave())
            {
                _continuing = false;
                yield break;
            }

            SaveData data;
            try { data = _save.Load(); }
            catch
            {
                _continuing = false;
                yield break;
            }

            // 1. Advance day and save FIRST
            data.CurrentDayIndex += 1;
            if (!string.IsNullOrWhiteSpace(data.NextDayRestaurantInstanceId))
                data.ActiveRestaurantInstanceId = data.NextDayRestaurantInstanceId;
            _save.Save(data);

            // 2. Unpause so scene can reload correctly
            _pause?.SetPaused(false);
            Time.timeScale = 1f;

            // 3. Reload the restaurant scene BEFORE hiding overlay
            yield return ReloadRestaurantRuntimeScene();

            // 4. Wait one extra frame for scene to fully initialize
            yield return null;

            // 5. NOW hide the overlay (after reload is complete)
            if (closingBannerRoot != null) closingBannerRoot.SetActive(false);
            if (endOfDayOverlayRoot != null) endOfDayOverlayRoot.SetActive(false);

            // 6. Start the new day timer
            GameContext.Current?.DayTimerService?.StartDay();

            // 7. Notify top bar to refresh day/cash display
            GameEvents.RaiseDayAdvanced();

            _continuing = false;
        }

        private IEnumerator ReloadRestaurantRuntimeScene()
        {
            // Unload existing scene
            var existing = SceneManager.GetSceneByName(restaurantRuntimeSceneName);
            if (existing.IsValid() && existing.isLoaded)
            {
                // Move active scene to PersistentUI before unloading
                var persistent = SceneManager.GetSceneByName("PersistentUI");
                if (persistent.IsValid())
                    SceneManager.SetActiveScene(persistent);

                var unload = SceneManager.UnloadSceneAsync(existing);
                if (unload != null)
                    while (!unload.isDone) yield return null;
            }

            // Load fresh
            var load = SceneManager.LoadSceneAsync(
                restaurantRuntimeSceneName, LoadSceneMode.Additive);
            if (load != null)
                while (!load.isDone) yield return null;

            // Set as active scene
            var loaded = SceneManager.GetSceneByName(restaurantRuntimeSceneName);
            if (loaded.IsValid() && loaded.isLoaded)
                SceneManager.SetActiveScene(loaded);
        }
    }
}