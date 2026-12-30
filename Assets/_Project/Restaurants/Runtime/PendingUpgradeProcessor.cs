using System.Collections.Generic;
using UnityEngine;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Processes pending upgrades at the start of each new day.
    /// Called by RestaurantDayEntryPoint before BeginDay.
    /// </summary>
    public static class PendingUpgradeProcessor
    {
        public static void ProcessPendingUpgrades(
            RestaurantRuntimeState restaurant)
        {
            if (restaurant == null) return;
            if (restaurant.PendingUpgrades == null ||
                restaurant.PendingUpgrades.Count == 0) return;

            var processed = new List<PendingUpgrade>();

            foreach (var upgrade in restaurant.PendingUpgrades)
            {
                bool success = ApplyUpgrade(restaurant, upgrade);
                if (success)
                    processed.Add(upgrade);
                else
                    Debug.LogWarning($"[PendingUpgradeProcessor] " +
                                     $"Failed to apply upgrade: {upgrade.UpgradeType} " +
                                     $"target: {upgrade.TargetId}");
            }

            // Remove processed upgrades
            foreach (var p in processed)
                restaurant.PendingUpgrades.Remove(p);

            Debug.Log($"[PendingUpgradeProcessor] Applied {processed.Count} " +
                      $"pending upgrades.");
        }

        private static bool ApplyUpgrade(
            RestaurantRuntimeState restaurant, PendingUpgrade upgrade)
        {
            switch (upgrade.UpgradeType)
            {
                case PendingUpgradeType.UnlockStation:
                    return UnlockStation(restaurant, upgrade.TargetId);

                case PendingUpgradeType.UnlockRecipe:
                    return UnlockRecipe(
                        restaurant, upgrade.TargetId, upgrade.ExtraData);

                case PendingUpgradeType.StationSpeedUpgrade:
                    return UpgradeStationSpeed(restaurant, upgrade.TargetId);

                case PendingUpgradeType.StationDualCapacity:
                    return UnlockDualCapacity(restaurant, upgrade.TargetId);

                case PendingUpgradeType.HireStaff:
                    return HireStaff(restaurant, upgrade.TargetId);

                case PendingUpgradeType.StaffUpgrade:
                    return UpgradeStaff(restaurant, upgrade.TargetId);

                case PendingUpgradeType.PlaceDecoration:
                    return PlaceDecoration(restaurant, upgrade.TargetId);

                case PendingUpgradeType.UnlockTable:
                    return UnlockTable(restaurant, upgrade.TargetId, upgrade.ExtraData);

                case PendingUpgradeType.UnlockCouples:
                    restaurant.CouplesUnlocked = true;
                    Debug.Log("[PendingUpgradeProcessor] Couples unlocked.");
                    return true;

                default:
                    Debug.LogWarning($"[PendingUpgradeProcessor] " +
                                     $"Unknown upgrade type: {upgrade.UpgradeType}");
                    return false;
            }
        }

        // ?? Upgrade Handlers ?????????????????????????????????????????

        private static bool UnlockStation(
            RestaurantRuntimeState restaurant, string stationTypeId)
        {
            var station = FindStation(restaurant, stationTypeId);
            if (station == null)
            {
                Debug.LogWarning($"[PendingUpgradeProcessor] " +
                                 $"Station not found: {stationTypeId}");
                return false;
            }

            station.IsUnlocked = true;
            Debug.Log($"[PendingUpgradeProcessor] Station unlocked: {stationTypeId}");
            return true;
        }

        private static bool UnlockRecipe(
            RestaurantRuntimeState restaurant,
            string stationTypeId,
            string recipeId)
        {
            var station = FindStation(restaurant, stationTypeId);
            if (station == null) return false;

            if (!station.UnlockedRecipeIds.Contains(recipeId))
            {
                station.UnlockedRecipeIds.Add(recipeId);
                Debug.Log($"[PendingUpgradeProcessor] Recipe unlocked: " +
                          $"{recipeId} on {stationTypeId}");
            }
            return true;
        }

        private static bool UnlockTable(
            RestaurantRuntimeState restaurant, string tableId,
            string secondTableId = "")
        {
            UnlockSingleTable(restaurant, tableId);

            if (!string.IsNullOrEmpty(secondTableId))
                UnlockSingleTable(restaurant, secondTableId);

            return true;
        }

        private static void UnlockSingleTable(
            RestaurantRuntimeState restaurant, string tableId)
        {
            if (string.IsNullOrEmpty(tableId)) return;

            var table = restaurant.Tables?.Find(t => t.TableId == tableId);
            if (table != null)
            {
                table.IsUnlocked = true;
                Debug.Log($"[PendingUpgradeProcessor] Table unlocked: {tableId}");
            }
            else
            {
                restaurant.Tables?.Add(new TableRuntimeState
                {
                    TableId = tableId,
                    IsUnlocked = true
                });
            }
        }

        private static bool UpgradeStationSpeed(
            RestaurantRuntimeState restaurant, string stationTypeId)
        {
            var station = FindStation(restaurant, stationTypeId);
            if (station == null) return false;

            if (station.SpeedUpgradeLevel >= StationRuntimeState.MaxSpeedUpgradeLevel)
            {
                Debug.Log($"[PendingUpgradeProcessor] " +
                          $"Station {stationTypeId} already at max speed.");
                return false;
            }

            station.SpeedUpgradeLevel++;
            Debug.Log($"[PendingUpgradeProcessor] Speed upgraded: " +
                      $"{stationTypeId} level {station.SpeedUpgradeLevel}");
            return true;
        }

        private static bool UnlockDualCapacity(
            RestaurantRuntimeState restaurant, string stationTypeId)
        {
            var station = FindStation(restaurant, stationTypeId);
            if (station == null) return false;

            station.DualCapacityUnlocked = true;
            Debug.Log($"[PendingUpgradeProcessor] " +
                      $"Dual capacity unlocked: {stationTypeId}");
            return true;
        }

        private static bool HireStaff(
            RestaurantRuntimeState restaurant, string staffRoleId)
        {
            if (restaurant.Staff == null) return false;

            var slot = restaurant.Staff.Find(s => s.StaffRoleId == staffRoleId);
            if (slot == null)
            {
                restaurant.Staff.Add(new StaffSlotState
                {
                    StaffRoleId = staffRoleId,
                    IsHired = true,
                    UpgradeLevel = 0
                });
                Debug.Log($"[PendingUpgradeProcessor] Staff hired: {staffRoleId}");
                return true;
            }

            slot.IsHired = true;
            Debug.Log($"[PendingUpgradeProcessor] Staff hired: {staffRoleId}");
            return true;
        }

        private static bool UpgradeStaff(
            RestaurantRuntimeState restaurant, string staffRoleId)
        {
            var slot = FindStaff(restaurant, staffRoleId);
            if (slot == null) return false;

            slot.UpgradeLevel++;
            return true;
        }

        private static bool PlaceDecoration(
            RestaurantRuntimeState restaurant, string decorationId)
        {
            var dec = restaurant.Decorations.Find(
                d => d.DecorationId == decorationId);

            if (dec != null)
            {
                dec.IsPlaced = true;
                return true;
            }

            restaurant.Decorations.Add(new DecorationState
            {
                DecorationId = decorationId,
                IsPlaced = true
            });
            return true;
        }

        // ?? Helpers ??????????????????????????????????????????????????

        private static StationRuntimeState FindStation(
            RestaurantRuntimeState restaurant, string stationTypeId)
        {
            return restaurant.Stations?.Find(
                s => s.StationTypeId == stationTypeId);
        }

        private static StaffSlotState FindStaff(
            RestaurantRuntimeState restaurant, string staffRoleId)
        {
            return restaurant.Staff?.Find(
                s => s.StaffRoleId == staffRoleId);
        }
    }
}