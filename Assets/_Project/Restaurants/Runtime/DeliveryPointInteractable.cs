using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Place on the delivery counter area.
    /// Player clicks this after the station is ready to deliver to customer.
    /// Requires a BoxCollider on the same GameObject.
    /// </summary>
    public sealed class DeliveryPointInteractable : MonoBehaviour
    {
        [Header("Barista Settings")]
        [Tooltip("When true, barista can deliver automatically without player click.")]
        [SerializeField] private bool allowBaristaAutoDeliver = true;

        public bool AllowBaristaAutoDeliver => allowBaristaAutoDeliver;

        private void Start()
        {
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 0.1f, 1f);
                col.center = new Vector3(0f, 0.05f, 0f);
                Debug.Log("[DeliveryPoint] Auto-added BoxCollider.");
            }
        }

        // ?? Player Click ?????????????????????????????????????????????

        public void HandleClick()
        {
            if (OrderManager.Current == null)
            {
                Debug.Log("[DeliveryPoint] No OrderManager.");
                return;
            }

            var readyTickets = OrderManager.Current.GetReadyTickets();

            if (readyTickets.Count == 0)
            {
                Debug.Log("[DeliveryPoint] No orders ready for delivery.");
                return;
            }

            var ticket = readyTickets[0];
            var customer = ticket.Customer;

            Debug.Log($"[DeliveryPoint] Delivering {ticket.Recipe.DisplayName} " +
                      $"to {customer?.name}");

            // Advance ticket FIRST
            OrderManager.Current.AdvanceTicket(ticket, OrderState.Delivered);
            AwardCash(ticket.Recipe.Price);

            customer?.NotifyOneItemDelivered();
            customer?.NotifyDrinkDelivered();
        }

        // ?? Barista Auto-Deliver ??????????????????????????????????????

        /// <summary>
        /// Called by barista to automatically deliver a specific ticket.
        /// Returns true if delivery succeeded.
        /// </summary>
        public bool BaristaDeliver(OrderTicket ticket)
        {
            if (!allowBaristaAutoDeliver) return false;
            if (ticket == null) return false;
            if (OrderManager.Current == null) return false;

            var customer = ticket.Customer;

            OrderManager.Current.AdvanceTicket(ticket, OrderState.Delivered);
            AwardCash(ticket.Recipe.Price);

            customer?.NotifyOneItemDelivered();
            customer?.NotifyDrinkDelivered();

            Debug.Log($"[DeliveryPoint] Barista delivered " +
                      $"{ticket.Recipe.DisplayName}. +${ticket.Recipe.Price}");
            return true;
        }

        // ?? Cash ?????????????????????????????????????????????????????

        private void AwardCash(int amount)
        {
            var saveService = Core.Bootstrap.GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            try
            {
                var data = saveService.Load();
                data.CashDollars += amount;
                saveService.Save(data);
                Core.Events.GameEvents.RaiseDayAdvanced();
                Debug.Log($"[DeliveryPoint] +${amount} | Total: ${data.CashDollars}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[DeliveryPoint] Save error: {e.Message}");
            }
        }
    }
}