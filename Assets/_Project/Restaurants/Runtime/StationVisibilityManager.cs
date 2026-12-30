using System.Collections.Generic;
using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Controls which station GameObjects are visible based on
    /// the current restaurant's unlock state in SaveData.
    /// Lives in the RestaurantRuntime scene.
    /// </summary>
    public sealed class StationVisibilityManager : MonoBehaviour
    {
        [System.Serializable]
        public sealed class StationVisibilityEntry
        {
            [Tooltip("Must match StationRuntimeState.StationTypeId exactly.")]
            public string StationTypeId = "";

            [Tooltip("Root GameObject of this station in the scene.")]
            public GameObject StationRoot;

            [Tooltip("Optional placeholder shown when station is locked.")]
            public GameObject LockedPlaceholder;
        }

        [SerializeField] private List<StationVisibilityEntry> stations = new();

        private void Start()
        {
            ApplyVisibility();
        }

        public void ApplyVisibility()
        {
            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave())
            {
                // Default — show all (editor/debug fallback)
                foreach (var entry in stations)
                {
                    if (entry.StationRoot != null)
                        entry.StationRoot.SetActive(true);
                    if (entry.LockedPlaceholder != null)
                        entry.LockedPlaceholder.SetActive(false);
                }
                return;
            }

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);

            if (restaurant == null) return;

            foreach (var entry in stations)
            {
                if (entry.StationRoot == null) continue;

                var stationState = restaurant.Stations?.Find(
                    s => s.StationTypeId == entry.StationTypeId);

                bool isUnlocked = stationState != null && stationState.IsUnlocked;

                entry.StationRoot.SetActive(isUnlocked);

                if (entry.LockedPlaceholder != null)
                    entry.LockedPlaceholder.SetActive(!isUnlocked);
            }
        }
    }
}