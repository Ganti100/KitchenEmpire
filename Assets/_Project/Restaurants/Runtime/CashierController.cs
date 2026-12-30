using System.Collections;
using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Cashier staff member. Watches queue slot 0 and auto-takes
    /// the customer's order after a delay.
    /// Player tap while timer is running accelerates to 1s threshold.
    /// </summary>
    public sealed class CashierController : StaffAgent
    {
        [Header("Cashier Settings")]
        [Tooltip("Seconds before cashier auto-takes order.")]
        [SerializeField] private float autoTakeDelay = 1.5f;

        [Tooltip("If player taps customer, order taken at this threshold (seconds).")]
        [SerializeField] private float playerBoostThreshold = 1.0f;

        [Header("References")]
        [SerializeField] private CustomerSpawner customerSpawner;

        private Coroutine _watchRoutine;
        private CustomerAgent _currentTarget;
        private float _timerElapsed;
        private bool _playerTapped;

        // ?? Unity ????????????????????????????????????????????????????

        private void Start()
        {
            CheckHiredState();
        }

        private void OnDisable()
        {
            StopWatching();
        }

        // ?? Hired State ??????????????????????????????????????????????

        private void CheckHiredState()
        {
            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);
            if (restaurant == null) return;

            var slot = restaurant.Staff?.Find(
                s => s.StaffRoleId == staffRoleId);

            if (slot != null && slot.IsHired)
                Activate();
        }

        // ?? StaffAgent Overrides ?????????????????????????????????????

        protected override void OnActivated()
        {
            StartWatching();
        }

        protected override void OnDeactivated()
        {
            StopWatching();
        }

        // ?? Queue Watching ???????????????????????????????????????????

        private void StartWatching()
        {
            if (_watchRoutine != null) StopCoroutine(_watchRoutine);
            _watchRoutine = StartCoroutine(WatchQueueSlotZero());
        }

        private void StopWatching()
        {
            if (_watchRoutine != null)
            {
                StopCoroutine(_watchRoutine);
                _watchRoutine = null;
            }
            _currentTarget = null;
        }

        private IEnumerator WatchQueueSlotZero()
        {
            while (true)
            {
                // Find customer in slot 0 waiting to order
                var customer = GetCustomerAtSlotZero();

                if (customer == null || !customer.IsWaitingToOrder)
                {
                    // No customer - reset and keep watching
                    _currentTarget = null;
                    _timerElapsed = 0f;
                    _playerTapped = false;
                    yield return new WaitForSeconds(0.1f);
                    continue;
                }

                // New customer arrived at slot 0
                if (customer != _currentTarget)
                {
                    _currentTarget = customer;
                    _timerElapsed = 0f;
                    _playerTapped = false;
                }

                // Drink-wait area full: hold the order and keep the customer at the counter
                if (!customer.CanPlaceOrder())
                {
                    _timerElapsed = 0f;
                    _playerTapped = false;
                    yield return null;
                    continue;
                }

                // Tick timer
                _timerElapsed += Time.deltaTime;

                // Check if player tapped - boost to 1s threshold
                if (_playerTapped && _timerElapsed >= playerBoostThreshold)
                {
                    TakeOrder();
                    yield return null;
                    continue;
                }

                // Auto-take after full delay
                if (_timerElapsed >= autoTakeDelay)
                {
                    TakeOrder();
                    yield return null;
                    continue;
                }

                yield return null;
            }
        }

        private void TakeOrder()
        {
            if (_currentTarget == null) return;
            if (!_currentTarget.IsWaitingToOrder) return;

            // Drink-wait area full: do not take the order yet
            if (!_currentTarget.CanPlaceOrder())
            {
                _timerElapsed = 0f;
                _playerTapped = false;
                return;
            }

            _currentTarget.TakeOrder();

            // Reset state
            _currentTarget = null;
            _timerElapsed = 0f;
            _playerTapped = false;
        }

        private CustomerAgent GetCustomerAtSlotZero()
        {
            if (customerSpawner == null) return null;

            // Find any customer in WaitingToOrder state at slot 0
            var allAgents = FindObjectsByType<CustomerAgent>(
                FindObjectsSortMode.None);

            foreach (var agent in allAgents)
            {
                if (agent.QueueSlotIndex == 0 &&
                    agent.IsWaitingToOrder)
                    return agent;
            }

            return null;
        }

        /// <summary>
        /// Called by player tap on the customer at slot 0.
        /// Accelerates order taking to playerBoostThreshold.
        /// </summary>
        public void NotifyPlayerTapped()
        {
            if (_currentTarget == null) return;
            _playerTapped = true;

            // If already past threshold, take immediately
            if (_timerElapsed >= playerBoostThreshold)
                TakeOrder();
        }
    }
}