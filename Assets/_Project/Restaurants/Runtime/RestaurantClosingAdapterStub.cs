using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    public sealed class RestaurantClosingAdapterStub : MonoBehaviour, IRestaurantClosingAdapter
    {
        public int ActiveCustomerCount => 0;
        public void BeginClosing() { }
    }
}