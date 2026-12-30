using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    public sealed class CustomerInteractionHandler : MonoBehaviour
    {
        [SerializeField] private Camera gameCamera;

        private void Awake()
        {
            if (gameCamera == null)
                gameCamera = Camera.main;

            Debug.Log($"[Interaction] Camera: " +
                      $"{(gameCamera != null ? gameCamera.name : "NULL")}");
        }

        private void Update()
        {
            bool inputDown = Input.GetMouseButtonDown(0);

#if UNITY_IOS || UNITY_ANDROID
            if (Input.touchCount > 0 &&
                Input.GetTouch(0).phase == TouchPhase.Began)
                inputDown = true;
#endif

            if (!inputDown) return;
            if (gameCamera == null) return;

            TryInteract(Input.mousePosition);
        }

        private void TryInteract(Vector3 screenPosition)
        {
            Ray ray = gameCamera.ScreenPointToRay(screenPosition);

            RaycastHit[] hits = Physics.RaycastAll(
                ray, 1000f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            if (hits.Length == 0) return;

            System.Array.Sort(hits, (a, b) =>
                a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                // ?? Customer ?????????????????????????????????????????
                var customer = hit.collider
                    .GetComponentInParent<CustomerAgent>();
                if (customer != null)
                {
                    Debug.Log($"[Interaction] Customer hit: {customer.name} " +
                              $"State: {customer.CurrentState}");

                    if (customer.IsWaitingToOrder)
                    {
                        // Cashier active — boost instead of direct take
                        var cashier = FindFirstObjectByType<CashierController>();
                        if (cashier != null && cashier.IsActive)
                            cashier.NotifyPlayerTapped();
                        else
                            customer.TakeOrder();
                        return;
                    }
                }

                // -- Station --------------------------------------------------
                var station = hit.collider
                    .GetComponentInParent<StationController>();
                if (station != null)
                {
                    var barista = FindFirstObjectByType<BaristaController>();
                    if (barista != null && barista.IsActive)
                    {
                        // Boost if order in progress, otherwise start normally
                        if (station.IsInProgress)
                            barista.NotifyStationTapped(station);
                        else
                            station.HandleClick();
                    }
                    else
                        station.HandleClick();
                    return;
                }

                // -- Delivery Point ----------------------------------------------
                var delivery = hit.collider
                    .GetComponentInParent<DeliveryPointInteractable>();
                if (delivery != null)
                {
                    delivery.HandleClick();
                    return;
                }
            }
        }
    }
}