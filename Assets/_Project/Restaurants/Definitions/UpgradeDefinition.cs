using UnityEngine;

namespace KitchenEmpire.Restaurants.Definitions
{
    [CreateAssetMenu(
        fileName = "Upgrade_New",
        menuName = "KitchenEmpire/Definitions/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string UpgradeId = "";
        public string DisplayName = "";
        [TextArea] public string Description = "";

        [Header("Cost")]
        public int PurchaseCost = 100;

        [Header("Type")]
        public Core.Save.PendingUpgradeType UpgradeType;

        [Header("Target")]
        [Tooltip("StationTypeId, RecipeId, DecorationId etc.")]
        public string TargetId = "";

        [Tooltip("Secondary target data. For UnlockRecipe: the RecipeId to unlock. " +
                 "Leave empty if not needed.")]
        public string ExtraData = "";

        [Header("Unlock Reference")]
        [Tooltip("Station this upgrade belongs to (if applicable).")]
        public StationDefinition TargetStation;

        [Tooltip("Recipe this upgrade unlocks (if applicable).")]
        public RecipeDefinition TargetRecipe;

        [Header("Immediate Effect")]
        [Tooltip("If true, takes effect same day. Otherwise next day.")]
        public bool AppliesImmediately = false;

        [Header("Prerequisites")]
        [Tooltip("Upgrade IDs that must be purchased first.")]
        public string[] RequiredUpgradeIds = new string[0];
    }
}