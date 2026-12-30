using System;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Core.Restaurants
{
    /// <summary>
    /// MVP resolver for restaurant display names.
    /// Today: hardcoded mapping based on DefinitionId.
    /// Later: replace with ScriptableObject definitions / registry.
    /// </summary>
    public static class RestaurantNameResolver
    {
        public static string GetDisplayNameForDefinition(string definitionId)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
                return "Unknown Restaurant";

            // MVP known definitions:
            if (definitionId == FirstRestaurantFactory.CoffeeShopDefinitionId)
                return "Coffee Shop";

            // Fallback
            return definitionId;
        }

        public static string ResolveInstanceIdToDisplayName(SaveData save, string restaurantInstanceId)
        {
            if (save == null) return "Unknown Restaurant";
            if (string.IsNullOrWhiteSpace(restaurantInstanceId)) return "Unknown Restaurant";

            var list = save.Restaurants;
            if (list == null) return restaurantInstanceId;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].RestaurantInstanceId == restaurantInstanceId)
                    return GetDisplayNameForDefinition(list[i].RestaurantDefinitionId);
            }

            // If we didn't find it in the list, fall back to raw id.
            return restaurantInstanceId;
        }
    }
}
