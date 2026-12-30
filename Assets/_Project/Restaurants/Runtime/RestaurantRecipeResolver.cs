using System.Collections.Generic;
using UnityEngine;
using KitchenEmpire.Core.Save;
using KitchenEmpire.Restaurants.Definitions;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Resolves which recipes are available for customer orders
    /// based on current restaurant save state.
    /// </summary>
    public sealed class RestaurantRecipeResolver : MonoBehaviour
    {
        [Header("All Recipe Assets")]
        [Tooltip("Every recipe asset in the game. Used for ID lookup.")]
        [SerializeField] private List<RecipeDefinition> allRecipes = new();

        [Header("Order Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float secondItemChance = 0.2f;

        private Dictionary<string, RecipeDefinition> _recipeById;

        private void Awake()
        {
            // Build lookup dictionary
            _recipeById = new Dictionary<string, RecipeDefinition>();
            foreach (var r in allRecipes)
            {
                if (r != null && !string.IsNullOrEmpty(r.RecipeId))
                    _recipeById[r.RecipeId] = r;
            }
        }

        /// <summary>
        /// Returns a list of recipes for a new customer order.
        /// Always 1 recipe, 20% chance of a second from different station.
        /// </summary>
        public List<RecipeDefinition> ResolveOrderForCustomer()
        {
            var result = new List<RecipeDefinition>();

            var saveService = Core.Bootstrap.GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave())
                return result;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return result; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);
            if (restaurant == null) return result;

            // Build list of available recipes per station
            var recipesByStation = BuildRecipesByStation(restaurant);

            if (recipesByStation.Count == 0) return result;

            // Pick a random station then a random recipe from it
            var stationIds = new List<string>(recipesByStation.Keys);
            string firstStation = stationIds[Random.Range(0, stationIds.Count)];
            var firstRecipes = recipesByStation[firstStation];

            if (firstRecipes.Count == 0) return result;

            var firstRecipe = firstRecipes[Random.Range(0, firstRecipes.Count)];
            result.Add(firstRecipe);

            // 20% chance of second item from different station
            if (stationIds.Count >= 2 && Random.value < secondItemChance)
            {
                // Get stations that aren't the first one
                var otherStations = new List<string>(stationIds);
                otherStations.Remove(firstStation);

                if (otherStations.Count > 0)
                {
                    string secondStation = otherStations[
                        Random.Range(0, otherStations.Count)];
                    var secondRecipes = recipesByStation[secondStation];

                    if (secondRecipes.Count > 0)
                    {
                        var secondRecipe = secondRecipes[
                            Random.Range(0, secondRecipes.Count)];
                        result.Add(secondRecipe);
                    }
                }
            }

            return result;
        }

        private Dictionary<string, List<RecipeDefinition>> BuildRecipesByStation(
            RestaurantRuntimeState restaurant)
        {
            var result = new Dictionary<string, List<RecipeDefinition>>();

            if (restaurant.Stations == null) return result;

            foreach (var station in restaurant.Stations)
            {
                if (!station.IsUnlocked) continue;
                if (station.UnlockedRecipeIds == null ||
                    station.UnlockedRecipeIds.Count == 0) continue;

                var recipes = new List<RecipeDefinition>();
                foreach (var recipeId in station.UnlockedRecipeIds)
                {
                    if (_recipeById.TryGetValue(recipeId, out var recipe))
                        recipes.Add(recipe);
                }

                if (recipes.Count > 0)
                    result[station.StationTypeId] = recipes;
            }

            return result;
        }
    }
}