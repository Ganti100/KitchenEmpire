using System;
using System.Collections.Generic;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    public interface IRestaurantClosingAdapter
    {
        void BeginClosing();
        int ActiveCustomerCount { get; }
    }
}