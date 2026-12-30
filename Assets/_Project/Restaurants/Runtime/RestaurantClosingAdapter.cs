using System.Collections.Generic;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    public sealed class RestaurantClosingAdapter : MonoBehaviour, IRestaurantClosingAdapter
    {
        [Header("Wiring")]
        [SerializeField] private CustomerSpawner spawner;

        private readonly HashSet<CustomerAgent> _active = new HashSet<CustomerAgent>();
        private bool _closing;

        public int ActiveCustomerCount => _active.Count;

        private void Awake()
        {
            if (!spawner) spawner = GetComponentInChildren<CustomerSpawner>(true);
            if (spawner) spawner.SetAdapter(this);
        }

        public void BeginClosing()
        {
            if (_closing) return;
            _closing = true;

            if (spawner) spawner.StopSpawning();

            var snapshot = new CustomerAgent[_active.Count];
            _active.CopyTo(snapshot);

            //foreach (var c in snapshot)
            //{
            //    if (c) c.ForceExit();
            //}
        }

        public bool CanAcceptNewCustomer() => !_closing;

        public bool TryRegister(CustomerAgent agent)
        {
            if (!agent) return false;
            if (_closing) return false;

            _active.Add(agent);
            agent.BindAdapter(this);
            return true;
        }

        public void Unregister(CustomerAgent agent)
        {
            if (!agent) return;
            _active.Remove(agent);
        }
    }
}