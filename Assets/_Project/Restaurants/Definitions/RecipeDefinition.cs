using UnityEngine;

namespace KitchenEmpire.Restaurants.Definitions
{
    [CreateAssetMenu(
        fileName = "Recipe_New",
        menuName = "KitchenEmpire/Definitions/Recipe")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string RecipeId = "";
        public string DisplayName = "New Recipe";

        [Header("Economics")]
        public int Price = 2;

        [Header("Preparation")]
        [Tooltip("Seconds to prepare at the station.")]
        public float PrepTimeSeconds = 3f;

        [Header("Station Requirement")]
        [Tooltip("Which station type can make this recipe.")]
        public string RequiredStationTypeId = "";

        [Header("Visuals")]
        [Tooltip("Icon shown above customer head and on ticket.")]
        public Sprite Icon;
    }
}