using System.Collections.Generic;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Definitions
{
    [CreateAssetMenu(
        fileName = "CustomerVariantList",
        menuName = "KitchenEmpire/Definitions/Customer Variant List")]
    public sealed class CustomerVariantList : ScriptableObject
    {
        [Tooltip("All character prefabs that can spawn as customers.")]
        public List<GameObject> CharacterPrefabs = new();
    }
}