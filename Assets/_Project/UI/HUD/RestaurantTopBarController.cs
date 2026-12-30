using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Services;
using KitchenEmpire.Core.Save;
using KitchenEmpire.GameTime;
using KitchenEmpire.Core.Events;

namespace KitchenEmpire.UI.HUD
{
    public sealed class RestaurantTopBarController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button empireButton;
        [SerializeField] private Button endDayButton;

        [Header("Text")]
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text cashText;

        [Header("Overlay Roots (in PersistentUI)")]
        [SerializeField] private GameObject settingsOverlayRoot;
        [SerializeField] private GameObject empireOverlayRoot;

        [Header("Optional Closing Banner")]
        [SerializeField] private GameObject closingBannerRoot; // e.g., "Closing..." label/panel

        private ISaveService _save;
        private IPauseService _pause;
        private IDayTimerService _timer;

        private void Awake()
        {
            _save = GameContext.Current.SaveService;
            _pause = GameContext.Current.PauseService;
            _timer = GameContext.Current.DayTimerService;

            if (settingsOverlayRoot != null) settingsOverlayRoot.SetActive(false);
            if (empireOverlayRoot != null) empireOverlayRoot.SetActive(false);
            if (closingBannerRoot != null) closingBannerRoot.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.DayAdvanced += OnDayAdvanced;

            if (settingsButton != null) settingsButton.onClick.AddListener(ToggleSettings);
            if (empireButton != null) empireButton.onClick.AddListener(ToggleEmpire);
            if (endDayButton != null) endDayButton.onClick.AddListener(TriggerEndDay);

            if (_timer != null)
            {
                _timer.RemainingChanged += OnTimerChanged;
                _timer.ClosingStarted += OnClosingStarted;
            }

            RefreshFromSave();
            OnTimerChanged(_timer != null ? _timer.RemainingSeconds : 120f);
        }

        private void OnDisable()
        {
            GameEvents.DayAdvanced -= OnDayAdvanced;

            if (settingsButton != null) settingsButton.onClick.RemoveListener(ToggleSettings);
            if (empireButton != null) empireButton.onClick.RemoveListener(ToggleEmpire);
            if (endDayButton != null) endDayButton.onClick.RemoveListener(TriggerEndDay);

            if (_timer != null)
            {
                _timer.RemainingChanged -= OnTimerChanged;
                _timer.ClosingStarted -= OnClosingStarted;
            }
        }

        private void OnDayAdvanced()
        {
            RefreshFromSave();
        }

        private void RefreshFromSave()
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            if (dayText != null) dayText.text = $"Day {data.CurrentDayIndex}";
            if (cashText != null) cashText.text = $"${data.CashDollars}";
        }

        private void OnTimerChanged(float remainingSeconds)
        {
            if (timerText == null) return;

            int total = Mathf.CeilToInt(remainingSeconds);
            int minutes = total / 60;
            int seconds = total % 60;

            timerText.text = $"{minutes}:{seconds:00}";
        }

        private void OnClosingStarted()
        {
            if (closingBannerRoot != null) closingBannerRoot.SetActive(true);

            // Hide overlays when closing starts
            CloseSettings();
            CloseEmpire();
        }

        private void ToggleSettings()
        {
            bool willOpen = settingsOverlayRoot != null && !settingsOverlayRoot.activeSelf;
            if (willOpen)
            {
                CloseEmpire();
                OpenSettings();
            }
            else
            {
                CloseSettings();
            }
        }

        private void ToggleEmpire()
        {
            bool willOpen = empireOverlayRoot != null && !empireOverlayRoot.activeSelf;
            if (willOpen)
            {
                CloseSettings();
                OpenEmpire();
            }
            else
            {
                CloseEmpire();
            }
        }

        private void OpenSettings()
        {
            if (settingsOverlayRoot != null) settingsOverlayRoot.SetActive(true);
            _pause?.SetPaused(true);
        }

        private void CloseSettings()
        {
            if (settingsOverlayRoot != null) settingsOverlayRoot.SetActive(false);
            if (empireOverlayRoot == null || !empireOverlayRoot.activeSelf)
                _pause?.SetPaused(false);
        }

        private void OpenEmpire()
        {
            if (empireOverlayRoot != null) empireOverlayRoot.SetActive(true);
            _pause?.SetPaused(true);
        }

        private void CloseEmpire()
        {
            if (empireOverlayRoot != null) empireOverlayRoot.SetActive(false);
            if (settingsOverlayRoot == null || !settingsOverlayRoot.activeSelf)
                _pause?.SetPaused(false);
        }

        private void TriggerEndDay()
        {
            _timer?.TriggerEndDay();
        }
    }
}
