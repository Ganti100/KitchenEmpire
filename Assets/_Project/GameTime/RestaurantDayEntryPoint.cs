using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;
using KitchenEmpire.GameTime;

namespace KitchenEmpire.GameTime
{
    public sealed class RestaurantDayEntryPoint : MonoBehaviour
    {
        [SerializeField] private bool beginDayOnStart = true;

        private IDayTimerService _timer;

        private void Awake()
        {
            if (GameContext.Current == null) return;
            _timer = GameContext.Current.DayTimerService;
        }

        private void Start()
        {
            // Process any pending upgrades before day begins
            ProcessPendingUpgrades();

            if (beginDayOnStart)
                BeginDay();
        }

        public void BeginDay()
        {
            if (_timer == null) return;
            _timer.StartDay();
        }

        private void ProcessPendingUpgrades()
        {
            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            // Find active restaurant
            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);

            if (restaurant == null) return;

            // Apply pending upgrades
            Restaurants.Runtime.PendingUpgradeProcessor
                .ProcessPendingUpgrades(restaurant);

            // Save after processing
            saveService.Save(data);

            Debug.Log("[RestaurantDayEntryPoint] Pending upgrades processed.");
        }
    }
}