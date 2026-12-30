using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Attach to any station prefab (e.g. Cafe_Machine).
    /// Handles player click, recipe preparation timer, and ready state.
    /// Fully driven by StationDefinition — reusable across all restaurants.
    /// Reads SaveData for speed upgrades and capacity upgrades.
    /// </summary>
    public sealed class StationController : MonoBehaviour
    {
        [Header("Definition")]
        [SerializeField] private Definitions.StationDefinition stationDefinition;

        [Header("Save Data")]
        [Tooltip("Must match StationRuntimeState.StationTypeId exactly.")]
        [SerializeField] private string stationTypeId = "";

        [Header("World Space UI")]
        [SerializeField] private GameObject progressBarRoot;
        [SerializeField] private UnityEngine.UI.Image progressBarFill;
        [SerializeField] private GameObject readyIndicatorRoot;

        [Header("Input")]
        [SerializeField] private Camera _gameCamera;

        // ?? State ????????????????????????????????????????????????????

        private enum StationState { Idle, InProgress, Ready }
        private StationState _state = StationState.Idle;

        private readonly List<OrderTicket> _activeTickets = new();
        private Coroutine _prepRoutine;

        // Loaded from save data
        private int _currentCapacity = 1;
        private float _speedMultiplier = 1f;

        // ?? Unity ????????????????????????????????????????????????????

        private void Awake()
        {
            if (_gameCamera == null)
                _gameCamera = Camera.main;

            LoadStationState();
            HideAllUI();
        }

        private void LateUpdate()
        {
            if (_gameCamera == null) return;

            if (progressBarRoot != null && progressBarRoot.activeSelf)
                progressBarRoot.transform.rotation = _gameCamera.transform.rotation;

            if (readyIndicatorRoot != null && readyIndicatorRoot.activeSelf)
                readyIndicatorRoot.transform.rotation = _gameCamera.transform.rotation;
        }

        private void OnDestroy()
        {
            if (_prepRoutine != null) StopCoroutine(_prepRoutine);
        }

        // ?? Save Data ????????????????????????????????????????????????

        private void LoadStationState()
        {
            var saveService = Core.Bootstrap.GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);
            if (restaurant == null) return;

            var stationState = restaurant.Stations?.Find(
                s => s.StationTypeId == stationTypeId);
            if (stationState == null) return;

            // Apply capacity
            _currentCapacity = stationState.DualCapacityUnlocked ? 2 : 1;

            // Apply speed — each level reduces prep time by 10%, max 50%
            float reduction = stationState.SpeedUpgradeLevel * 0.1f;
            _speedMultiplier = 1f - Mathf.Clamp(reduction, 0f, 0.5f);

            Debug.Log($"[StationController] {stationTypeId} loaded. " +
                      $"Capacity: {_currentCapacity} " +
                      $"SpeedMultiplier: {_speedMultiplier:F2}");
        }

        // ?? Input ????????????????????????????????????????????????????

        /// <summary>Called by CustomerInteractionHandler when this station is clicked.</summary>
        public void HandleClick()
        {
            OnStationClicked();
        }

        private void OnStationClicked()
        {
            // Recalculate actual state from ticket list
            // to prevent stale state issues
            ReconcileState();

            switch (_state)
            {
                case StationState.Idle:
                    TryStartOrder();
                    break;

                case StationState.InProgress:
                    if (_activeTickets.Count < _currentCapacity)
                        TryStartOrder();
                    else
                        Debug.Log($"[StationController] Busy " +
                                  $"({_activeTickets.Count}/{_currentCapacity}).");
                    break;

                case StationState.Ready:
                    TryPickupOrder();
                    break;
            }
        }

        /// <summary>
        /// Reconciles _state with actual ticket list to prevent
        /// stale state after deliveries.
        /// </summary>
        private void ReconcileState()
        {
            if (_activeTickets.Count == 0)
            {
                _state = StationState.Idle;
                HideAllUI();
                return;
            }

            bool anyReady = _activeTickets.Exists(
                t => t.State == OrderState.ReadyForPickup);

            bool anyInProgress = _activeTickets.Exists(
                t => t.State == OrderState.InProgress);

            if (anyReady)
                _state = StationState.Ready;
            else if (anyInProgress)
                _state = StationState.InProgress;
            else
            {
                // All tickets in unexpected state — reset
                _activeTickets.Clear();
                _state = StationState.Idle;
                HideAllUI();
            }
        }

        // ?? Order Processing ?????????????????????????????????????????

        private void TryStartOrder()
        {
            if (stationDefinition == null)
            {
                Debug.LogWarning("[StationController] No StationDefinition assigned.");
                return;
            }

            if (OrderManager.Current == null)
            {
                Debug.LogWarning("[StationController] No OrderManager in scene.");
                return;
            }

            var ticket = OrderManager.Current.GetNextWaitingTicket(
                stationDefinition.StationTypeId);

            if (ticket == null)
            {
                Debug.Log("[StationController] No pending orders for this station.");
                return;
            }

            _activeTickets.Add(ticket);
            OrderManager.Current.AdvanceTicket(ticket, OrderState.InProgress);
            _prepRoutine = StartCoroutine(PrepareOrder(ticket));
        }

        private IEnumerator PrepareOrder(OrderTicket ticket)
        {
            // Only set state to InProgress if not already
            if (_state == StationState.Idle)
                _state = StationState.InProgress;

            // Apply speed upgrade multiplier
            float duration = ticket.Recipe.PrepTimeSeconds * _speedMultiplier;
            float elapsed = 0f;

            ShowProgressBar();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                // Apply any barista prep time reduction from player tap
                if (_prepTimeReduction > 0f)
                {
                    elapsed += _prepTimeReduction;
                    _prepTimeReduction = 0f;
                }

                UpdateProgressBar(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            HideProgressBar();
            _state = StationState.Ready;
            ShowReadyIndicator();

            OrderManager.Current?.AdvanceTicket(ticket, OrderState.ReadyForPickup);
            Debug.Log($"[StationController] {ticket.Recipe.DisplayName} ready!");
        }

        private void TryPickupOrder()
        {
            // Find first ready ticket
            var ticket = _activeTickets.Find(
                t => t.State == OrderState.ReadyForPickup);

            if (ticket == null)
            {
                Debug.Log("[StationController] No ready ticket to pick up.");
                return;
            }

            _activeTickets.Remove(ticket);

            // Reset state based on remaining tickets
            if (_activeTickets.Count == 0)
            {
                _state = StationState.Idle;
                HideAllUI();
            }
            else if (_activeTickets.Exists(t => t.State == OrderState.ReadyForPickup))
            {
                _state = StationState.Ready;
            }
            else
            {
                _state = StationState.InProgress;
                HideReadyIndicator();
            }

            Debug.Log($"[StationController] Picked up {ticket.Recipe.DisplayName}. " +
                      $"Click delivery point to deliver.");
        }

        /// <summary>
        /// Called by DeliveryPointInteractable after successful delivery.
        /// </summary>
        public void NotifyDeliveryComplete()
        {
            if (_activeTickets.Count == 0)
            {
                _state = StationState.Idle;
                HideAllUI();
            }
        }

        // ?? UI Helpers ???????????????????????????????????????????????

        private void ShowProgressBar()
        {
            if (progressBarRoot != null) progressBarRoot.SetActive(true);
            if (progressBarFill != null) progressBarFill.fillAmount = 0f;
        }

        private void UpdateProgressBar(float progress)
        {
            if (progressBarFill != null)
                progressBarFill.fillAmount = progress;
        }

        private void HideProgressBar()
        {
            if (progressBarRoot != null) progressBarRoot.SetActive(false);
        }

        private void ShowReadyIndicator()
        {
            if (readyIndicatorRoot != null) readyIndicatorRoot.SetActive(true);
        }

        private void HideReadyIndicator()
        {
            if (readyIndicatorRoot != null) readyIndicatorRoot.SetActive(false);
        }

        private void HideAllUI()
        {
            if (progressBarRoot != null) progressBarRoot.SetActive(false);
            if (readyIndicatorRoot != null) readyIndicatorRoot.SetActive(false);
        }

        // ?? Public Accessors ?????????????????????????????????????????????

        public bool IsIdle => _state == StationState.Idle;
        public bool IsReady => _state == StationState.Ready;
        public bool IsInProgress => _state == StationState.InProgress;
        public int ActiveOrderCount => _activeTickets.Count;
        public int Capacity => _currentCapacity;
        public string StationTypeId => stationTypeId;
        public Definitions.StationDefinition Definition => stationDefinition;

        public bool HasCapacityForOrder =>
            _state == StationState.Idle ||
            (_state == StationState.InProgress &&
             _activeTickets.Count < _currentCapacity);

        public bool HasReadyOrders =>
            _activeTickets.Exists(t => t.State == OrderState.ReadyForPickup);

        /// <summary>
        /// Called by barista to start the next pending order.
        /// Returns true if an order was started.
        /// </summary>
        public bool BaristaStartOrder()
        {
            ReconcileState();
            if (!HasCapacityForOrder) return false;

            var ticket = OrderManager.Current?.GetNextWaitingTicket(stationTypeId);
            if (ticket == null) return false;

            _activeTickets.Add(ticket);
            OrderManager.Current.AdvanceTicket(ticket, OrderState.InProgress);
            _prepRoutine = StartCoroutine(PrepareOrder(ticket));
            return true;
        }

        /// <summary>
        /// Called by barista to pick up a ready order.
        /// Returns the picked up ticket or null.
        /// </summary>
        public OrderTicket BaristaPickupOrder()
        {
            ReconcileState();
            var ticket = _activeTickets.Find(
                t => t.State == OrderState.ReadyForPickup);
            if (ticket == null) return null;

            _activeTickets.Remove(ticket);

            if (_activeTickets.Count == 0)
            {
                _state = StationState.Idle;
                HideAllUI();
            }
            else if (_activeTickets.Exists(t => t.State == OrderState.ReadyForPickup))
                _state = StationState.Ready;
            else
            {
                _state = StationState.InProgress;
                HideReadyIndicator();
            }

            return ticket;
        }

        /// <summary>
        /// Called by player tap while barista is active.
        /// Reduces current prep time by the given seconds.
        /// </summary>
        public void ReducePrepTime(float seconds)
        {
            // We store elapsed time in PrepareOrder coroutine —
            // inject via a shared field
            _prepTimeReduction += seconds;
        }

        // Shared field read by PrepareOrder coroutine
        private float _prepTimeReduction = 0f;
    }
}