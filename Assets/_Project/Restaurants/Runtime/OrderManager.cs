using System;
using System.Collections.Generic;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Manages all active order tickets for the current restaurant day.
    /// Lives on CustomersRoot. One instance per scene.
    /// </summary>
    public sealed class OrderManager : MonoBehaviour
    {
        //  Singleton-lite (scene-scoped, not global) 
        public static OrderManager Current { get; private set; }

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Debug.LogWarning("[OrderManager] Duplicate instance destroyed.");
                Destroy(gameObject);
                return;
            }
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        //  Ticket Storage 
        private readonly List<OrderTicket> _tickets = new();

        // Drink-wait capacity: people who have ordered and are still waiting for a drink
        [Header("Capacity")]
        [Tooltip("Max people waiting for a drink at once. A couple counts as 2.")]
        [SerializeField] private int maxDrinkWaiters = 3;

        private readonly Dictionary<CustomerAgent, int> _drinkWaiters = new();

        //  Events 
        /// <summary>Fired when a new order ticket is created.</summary>
        public event Action<OrderTicket> TicketCreated;

        /// <summary>Fired when any ticket changes state.</summary>
        public event Action<OrderTicket> TicketStateChanged;

        /// <summary>Fired when a ticket is fully delivered and removed.</summary>
        public event Action<OrderTicket> TicketCompleted;

        // ?? Public API 

        // ---- Drink-wait capacity ----

        public int MaxDrinkWaiters => maxDrinkWaiters;

        /// <summary>People currently waiting for a drink.</summary>
        public int DrinkWaiterCount
        {
            get
            {
                int count = 0;
                List<CustomerAgent> dead = null;

                foreach (var kv in _drinkWaiters)
                {
                    if (kv.Key == null)
                    {
                        if (dead == null) dead = new List<CustomerAgent>();
                        dead.Add(kv.Key);
                        continue;
                    }
                    count += kv.Value;
                }

                if (dead != null)
                    foreach (var d in dead) _drinkWaiters.Remove(d);

                return count;
            }
        }

        /// <summary>True if this many more people can wait for a drink.</summary>
        public bool CanStartDrinkWait(int people)
        {
            return DrinkWaiterCount + Mathf.Max(1, people) <= maxDrinkWaiters;
        }

        /// <summary>Marks one customer as waiting for a drink.</summary>
        public void BeginDrinkWait(CustomerAgent customer)
        {
            if (customer == null) return;
            _drinkWaiters[customer] = 1;
        }

        /// <summary>Frees the customer's drink-wait spot (drink served or customer left).</summary>
        public void EndDrinkWait(CustomerAgent customer)
        {
            if (customer == null) return;
            _drinkWaiters.Remove(customer);
        }

        /// <summary>
        /// Called by CustomerAgent when the player taps them to take their order.
        /// </summary>
        public OrderTicket CreateTicket(CustomerAgent customer,
                                        Definitions.RecipeDefinition recipe)
        {
            if (customer == null || recipe == null)
            {
                Debug.LogWarning("[OrderManager] Cannot create ticket - null customer or recipe.");
                return null;
            }

            var ticket = new OrderTicket(customer, recipe);
            _tickets.Add(ticket);

            Debug.Log($"[OrderManager] Ticket created: {ticket.TicketId} " +
                      $"| {recipe.DisplayName} for customer {customer.name}");

            TicketCreated?.Invoke(ticket);
            return ticket;
        }

        /// <summary>
        /// Returns the next ticket waiting for a specific station type.
        /// Called by StationController when the player taps it.
        /// </summary>
        public OrderTicket GetNextWaitingTicket(string stationTypeId)
        {
            for (int i = 0; i < _tickets.Count; i++)
            {
                var t = _tickets[i];
                if (t.State == OrderState.WaitingForStation &&
                    t.Recipe.RequiredStationTypeId == stationTypeId)
                    return t;
            }
            return null;
        }

        /// <summary>
        /// Returns all tickets in ReadyForPickup state.
        /// Called by delivery point to find what can be delivered.
        /// </summary>
        public List<OrderTicket> GetReadyTickets()
        {
            var ready = new List<OrderTicket>();
            foreach (var t in _tickets)
                if (t.State == OrderState.ReadyForPickup)
                    ready.Add(t);
            return ready;
        }

        /// <summary>
        /// Advances a ticket to a new state and fires events.
        /// </summary>
        public void AdvanceTicket(OrderTicket ticket, OrderState newState)
        {
            if (ticket == null) return;
            if (!_tickets.Contains(ticket))
            {
                Debug.LogWarning($"[OrderManager] Ticket {ticket.TicketId} not found.");
                return;
            }

            ticket.SetState(newState);
            Debug.Log($"[OrderManager] Ticket {ticket.TicketId} ? {newState}");
            TicketStateChanged?.Invoke(ticket);

            if (newState == OrderState.Delivered)
            {
                TicketCompleted?.Invoke(ticket);
                _tickets.Remove(ticket);
            }
        }

        /// <summary>
        /// Removes all tickets belonging to a specific customer.
        /// Called when a customer exits unexpectedly.
        /// </summary>
        public void CancelTicketsForCustomer(CustomerAgent customer)
        {
            if (customer == null) return;

            EndDrinkWait(customer);

            for (int i = _tickets.Count - 1; i >= 0; i--)
            {
                if (_tickets[i].Customer == customer)
                {
                    Debug.Log($"[OrderManager] Cancelled ticket {_tickets[i].TicketId} " +
                              $"(customer left).");
                    TicketCompleted?.Invoke(_tickets[i]);
                    _tickets.RemoveAt(i);
                }
            }
        }

        /// <summary>Read-only view of all active tickets.</summary>
        public IReadOnlyList<OrderTicket> AllTickets => _tickets;
    }
}