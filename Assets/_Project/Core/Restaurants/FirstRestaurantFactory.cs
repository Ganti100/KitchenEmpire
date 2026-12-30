using System;
using System.Collections.Generic;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Core.Restaurants
{
    public static class FirstRestaurantFactory
    {
        public const string CoffeeShopDefinitionId = "coffee_shop_01";

        // Station type IDs
        public const string CafeMachineTypeId = "cafe_machine";
        public const string SmoothieBlenderTypeId = "smoothie_blender";
        public const string SoftDrinkMachineTypeId = "soft_drink_machine";

        // Starting recipe IDs
        public const string RecipeBlackCoffee = "black_coffee";
        public const string RecipeBananaBerry = "banana_berry";
        public const string RecipeCaribbean = "caribbean_way";

        public const string Table01Id = "table_01";
        public const string Table02Id = "table_02";
        public const string Table03Id = "table_03";
        public const string Table04Id = "table_04";

        // All soft drink recipe IDs (unlocked from day 1)
        public static readonly string[] SoftDrinkRecipes =
        {
            "cola", "diet_cola", "lemon_lime", "root_beer",
            "power_drink", "cherry_cola", "ginger_beer",
            "dr_slice", "mr_sipp", "fresh"
        };

        public static void ClaimFirstRestaurant(SaveData save)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));

            if (save.Restaurants != null && save.Restaurants.Count > 0)
            {
                if (string.IsNullOrWhiteSpace(save.ActiveRestaurantInstanceId))
                    save.ActiveRestaurantInstanceId =
                        save.Restaurants[0].RestaurantInstanceId;
                return;
            }

            var instanceId = Guid.NewGuid().ToString("N");

            var state = new RestaurantRuntimeState
            {
                RestaurantInstanceId = instanceId,
                RestaurantDefinitionId = CoffeeShopDefinitionId,
                Stations = BuildDefaultStations(),
                Tables = BuildDefaultTables(),
                Staff = BuildDefaultStaff(),
                Decorations = new List<DecorationState>(),
                PendingUpgrades = new List<PendingUpgrade>()
            };

            save.Restaurants.Add(state);
            save.ActiveRestaurantInstanceId = instanceId;
            save.NextDayRestaurantInstanceId = instanceId;
        }

        private static List<StaffSlotState> BuildDefaultStaff()
        {
            return new List<StaffSlotState>
    {
        new StaffSlotState
        {
            StaffRoleId  = "coffee_shop_cashier",
            IsHired      = false,
            UpgradeLevel = 0
        },
        new StaffSlotState
        {
            StaffRoleId  = "coffee_shop_barista",
            IsHired      = false,
            UpgradeLevel = 0
        },
        new StaffSlotState
        {
            StaffRoleId  = "coffee_shop_manager",
            IsHired      = false,
            UpgradeLevel = 0
        }
    };
        }

        private static List<TableRuntimeState> BuildDefaultTables()
        {
            return new List<TableRuntimeState>
    {
        new TableRuntimeState { TableId = Table01Id, IsUnlocked = false },
        new TableRuntimeState { TableId = Table02Id, IsUnlocked = false },
        new TableRuntimeState { TableId = Table03Id, IsUnlocked = false },
        new TableRuntimeState { TableId = Table04Id, IsUnlocked = false },
    };
        }

        private static List<StationRuntimeState> BuildDefaultStations()
        {
            return new List<StationRuntimeState>
            {
                // Cafe Machine — unlocked, Black Coffee only
                new StationRuntimeState
                {
                    StationTypeId    = CafeMachineTypeId,
                    IsUnlocked       = true,
                    DualCapacityUnlocked = false,
                    UnlockedRecipeIds = new List<string> { RecipeBlackCoffee }
                },

                // Smoothie Blender — locked, dual capacity from start
                new StationRuntimeState
                {
                    StationTypeId    = SmoothieBlenderTypeId,
                    IsUnlocked       = false,
                    DualCapacityUnlocked = true,
                    UnlockedRecipeIds = new List<string> { RecipeBananaBerry, RecipeCaribbean }
                },

                // Soft Drink Machine — locked, all recipes from start
                new StationRuntimeState
                {
                    StationTypeId    = SoftDrinkMachineTypeId,
                    IsUnlocked       = false,
                    DualCapacityUnlocked = false,
                    UnlockedRecipeIds = new List<string>(SoftDrinkRecipes)
                }
            };
        }
    }
}