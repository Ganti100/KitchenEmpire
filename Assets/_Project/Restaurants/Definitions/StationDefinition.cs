using System.Collections.Generic;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Definitions
{
    [CreateAssetMenu(
        fileName = "Station_New",
        menuName = "KitchenEmpire/Definitions/Station")]
    public sealed class StationDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string StationTypeId = "";
        public string DisplayName = "New Station";

        [Header("Capacity")]
        [Tooltip("How many orders can be processed simultaneously. Start with 1.")]
        public int MaxConcurrentOrders = 1;

        [Header("Recipes")]
        [Tooltip("Recipes this station can produce.")]
        public List<RecipeDefinition> AvailableRecipes = new();
    }
}