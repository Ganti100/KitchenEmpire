using System;
using System.Collections.Generic;

namespace KitchenEmpire.Core.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public int SaveVersion = 2;
        public int CurrentDayIndex = 1;
        public int CashDollars = 0;

        public string ActiveRestaurantInstanceId = "";
        public string NextDayRestaurantInstanceId = "";

        public List<RestaurantRuntimeState> Restaurants = new();
    }

    [Serializable]
    public sealed class RestaurantRuntimeState
    {
        public string RestaurantInstanceId = "";
        public string RestaurantDefinitionId = "";

        // Station states - one per station in this restaurant
        public List<StationRuntimeState> Stations = new();

        // Staff slots
        public List<StaffSlotState> Staff = new();

        // Decorations
        public List<DecorationState> Decorations = new();

        // Upgrades purchased mid-day, applied at next day start
        public List<PendingUpgrade> PendingUpgrades = new();

        public List<TableRuntimeState> Tables = new();

        // Customer Orders upgrade: couple groups only spawn once this is true
        public bool CouplesUnlocked = false;
    }

    [Serializable]
    public sealed class StationRuntimeState
    {
        public string StationTypeId = "";
        public bool IsUnlocked = false;

        // 0 = base speed, each level reduces prep time by 10%
        public int SpeedUpgradeLevel = 0;
        public const int MaxSpeedUpgradeLevel = 5;

        // false = single order, true = dual capacity
        public bool DualCapacityUnlocked = false;

        // Recipe IDs available at this station
        public List<string> UnlockedRecipeIds = new();
    }

    [Serializable]
    public sealed class StaffSlotState
    {
        public string StaffRoleId = "";
        public bool IsHired = false;
        public int UpgradeLevel = 0;
    }

    [Serializable]
    public sealed class DecorationState
    {
        public string DecorationId = "";
        public bool IsPlaced = false;
    }

    [Serializable]
    public sealed class PendingUpgrade
    {
        public PendingUpgradeType UpgradeType;
        public string TargetId = "";   // StationTypeId, RecipeId, etc.
        public string ExtraData = "";  // Any additional data as JSON string
        public int IntValue = 0;       // For numeric upgrades
    }

    public enum PendingUpgradeType
    {
        UnlockStation,
        UnlockRecipe,
        StationSpeedUpgrade,
        StationDualCapacity,
        HireStaff,
        StaffUpgrade,
        PlaceDecoration,
        UnlockTable,
        UnlockCouples        // Customer Orders: enables couple groups
    }

    [Serializable]
    public sealed class TableRuntimeState
    {
        public string TableId = "";
        public bool IsUnlocked = false;
    }
}