using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Barista staff member. Starts station orders, picks up ready orders and
    /// delivers them to the delivery point. Carries up to maxCarryCount items.
    ///
    /// MOVEMENT: this version does NOT use a NavMeshAgent. The barista works behind
    /// the counter, and the counters are NavMesh obstacles, so the NavMesh has no
    /// surface there and a NavMeshAgent can never register. Instead the barista walks
    /// in straight lines between authored stand points inside the counter area.
    /// </summary>
    public sealed class BaristaController : StaffAgent
    {
        [System.Serializable]
        public struct StationStandPoint
        {
            [Tooltip("Must match StationController.StationTypeId, e.g. cafe_machine")]
            public string stationTypeId;
            [Tooltip("Where the barista stands to use this station (behind the counter).")]
            public Transform standPoint;
        }

        [Header("Barista Settings")]
        [SerializeField] private float scanIntervalSeconds = 0.5f;
        [SerializeField] private int maxCarryCount = 2;
        [SerializeField] private float moveSpeed = 2.5f;
        [SerializeField] private float turnSpeedDegrees = 540f;
        [SerializeField] private float arriveDistance = 0.05f;

        [Header("References")]
        [SerializeField] private DeliveryPointInteractable deliveryPoint;
        [SerializeField] private Transform deliveryPointTransform;
        [SerializeField] private Transform idlePoint;

        [Header("Stand Points (recommended)")]
        [Tooltip("One empty Transform per station, placed on the floor behind the counter. " +
                 "If a station has no entry, a fallback position is calculated.")]
        [SerializeField] private StationStandPoint[] stationStandPoints;
        [Tooltip("Where the barista stands to hand over drinks. Falls back to the delivery point.")]
        [SerializeField] private Transform deliveryStandPoint;

        [Tooltip("Fallback only: how far from a station (toward the idle point) the barista stops.")]
        [SerializeField] private float approachOffset = 0.8f;

        private readonly List<StationController> _stations = new();
        private readonly List<OrderTicket> _heldTickets = new();

        private Coroutine _workRoutine;
        private Animator _animator;
        private int _animParamHash;
        private AnimatorControllerParameterType _animParamType;
        private bool _hasAnimParam;
        private bool _warnedNoDelivery;

        private enum BaristaState { Idle, MovingToStation, MovingToDelivery, Delivering }
        private BaristaState _baristaState = BaristaState.Idle;

        // ---- Unity ---------------------------------------------------------

        private void Start()
        {
            CheckHiredState();
        }

        private void OnDisable()
        {
            StopWork();
        }

        // ---- Hired state ---------------------------------------------------

        private void CheckHiredState()
        {
            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);
            if (restaurant == null) return;

            var slot = restaurant.Staff?.Find(s => s.StaffRoleId == staffRoleId);
            if (slot != null && slot.IsHired)
                Activate();
        }

        // ---- StaffAgent overrides -----------------------------------------

        protected override void OnActivated()
        {
            // The barista no longer uses a NavMeshAgent. If one is still on this
            // object, switch it off so it stops logging "Failed to create agent".
            // (Best fix: delete the NavMeshAgent component from BaristaManager.)
            var strayAgent = GetComponent<NavMeshAgent>();
            if (strayAgent != null)
            {
                strayAgent.enabled = false;
                Debug.LogWarning("[BaristaController] A NavMeshAgent is still attached " +
                                 "to this object. It is no longer needed - remove it.");
            }

            _animator = GetComponentInChildren<Animator>();
            CacheAnimatorParam();

            if (GetComponentInChildren<Renderer>() == null)
            {
                Debug.LogWarning("[BaristaController] No renderer found under this object. " +
                                 "If the barista model does not move, the character is " +
                                 "not a child of this transform - send StaffAgent.cs.");
            }

            RefreshStationList();
            StartWork();
        }

        protected override void OnDeactivated()
        {
            StopWork();
            _stations.Clear();
            _heldTickets.Clear();
        }

        // ---- Station discovery --------------------------------------------

        private void RefreshStationList()
        {
            _stations.Clear();
            var all = FindObjectsByType<StationController>(FindObjectsSortMode.None);
            foreach (var s in all)
                _stations.Add(s);

            Debug.Log($"[BaristaController] Found {_stations.Count} stations.");
        }

        // ---- Work loop -----------------------------------------------------

        private void StartWork()
        {
            if (_workRoutine != null) StopCoroutine(_workRoutine);
            _workRoutine = StartCoroutine(WorkLoop());
        }

        private void StopWork()
        {
            if (_workRoutine != null)
            {
                StopCoroutine(_workRoutine);
                _workRoutine = null;
            }
            SetWalking(false);
        }

        private IEnumerator WorkLoop()
        {
            if (idlePoint == null)
                Debug.LogWarning("[BaristaController] idlePoint is not assigned.");
            else
                Debug.Log($"[BaristaController] Online. Idle point {idlePoint.position}, " +
                          $"standing at {transform.position}.");

            // Report (info only) how far the idle point is from the NavMesh. A value above
            // ~0.3 confirms it is inside the counter area, which is why NavMesh was unusable.
            if (idlePoint != null &&
                NavMesh.SamplePosition(idlePoint.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                Debug.Log($"[BaristaController] Idle point is {hit.distance:F2}m from the " +
                          "nearest NavMesh (info only - barista no longer uses NavMesh).");
            }

            if (idlePoint != null)
                yield return MoveTo(idlePoint.position);

            while (true)
            {
                yield return new WaitForSeconds(scanIntervalSeconds);

                // 1. Pick up anything that is ready.
                yield return TryPickupReadyOrders();

                // 2. If carrying items, deliver them.
                if (_heldTickets.Count > 0)
                {
                    yield return DeliverHeldItems();
                    continue;
                }

                // 3. Start orders on idle stations.
                yield return TryActivateStations();

                // 4. Go back to the idle spot.
                if (_baristaState == BaristaState.Idle && idlePoint != null &&
                    FlatDistance(transform.position, idlePoint.position) > arriveDistance)
                {
                    yield return MoveTo(idlePoint.position);
                }
            }
        }

        // ---- Station activation -------------------------------------------

        private IEnumerator TryActivateStations()
        {
            if (OrderManager.Current == null) yield break;

            foreach (var station in _stations)
            {
                if (station == null) continue;
                if (!station.HasCapacityForOrder) continue;

                var ticket = OrderManager.Current.GetNextWaitingTicket(station.StationTypeId);
                if (ticket == null) continue;

                _baristaState = BaristaState.MovingToStation;
                yield return MoveTo(GetStationStandPosition(station));

                station.BaristaStartOrder();
                _baristaState = BaristaState.Idle;
            }
        }

        // ---- Pickup --------------------------------------------------------

        private IEnumerator TryPickupReadyOrders()
        {
            foreach (var station in _stations)
            {
                if (station == null) continue;
                if (!station.HasReadyOrders) continue;
                if (_heldTickets.Count >= maxCarryCount) break;

                _baristaState = BaristaState.MovingToStation;
                yield return MoveTo(GetStationStandPosition(station));

                while (station.HasReadyOrders && _heldTickets.Count < maxCarryCount)
                {
                    var ticket = station.BaristaPickupOrder();
                    if (ticket == null) break;

                    _heldTickets.Add(ticket);
                    Debug.Log($"[BaristaController] Picked up {ticket.Recipe.DisplayName}. " +
                              $"Holding {_heldTickets.Count}.");
                }

                _baristaState = BaristaState.Idle;
            }
        }

        // ---- Delivery ------------------------------------------------------

        private IEnumerator DeliverHeldItems()
        {
            if (deliveryPoint == null || deliveryPointTransform == null)
            {
                if (!_warnedNoDelivery)
                {
                    Debug.LogWarning("[BaristaController] Delivery point is not assigned; " +
                                     "holding items until it is.");
                    _warnedNoDelivery = true;
                }
                yield break;
            }

            _baristaState = BaristaState.MovingToDelivery;
            Vector3 deliverPos = deliveryStandPoint != null
                ? deliveryStandPoint.position
                : GetFallbackStandPosition(deliveryPointTransform.position);
            yield return MoveTo(deliverPos);

            _baristaState = BaristaState.Delivering;

            var toDeliver = new List<OrderTicket>(_heldTickets);
            _heldTickets.Clear();

            foreach (var ticket in toDeliver)
            {
                bool delivered = deliveryPoint.BaristaDeliver(ticket);
                if (!delivered)
                {
                    Debug.LogWarning($"[BaristaController] Failed to deliver " +
                                     $"{ticket.Recipe.DisplayName}.");
                }
                yield return new WaitForSeconds(0.2f);
            }

            _baristaState = BaristaState.Idle;
        }

        // ---- Stand positions ----------------------------------------------

        private Vector3 GetStationStandPosition(StationController station)
        {
            if (stationStandPoints != null)
            {
                foreach (var entry in stationStandPoints)
                {
                    if (entry.standPoint != null && entry.stationTypeId == station.StationTypeId)
                        return entry.standPoint.position;
                }
            }
            return GetFallbackStandPosition(station.transform.position);
        }

        /// <summary>
        /// No authored stand point: stand at the target's X/Z, moved toward the idle point
        /// by approachOffset, at the idle point's height.
        /// </summary>
        private Vector3 GetFallbackStandPosition(Vector3 targetPos)
        {
            Vector3 home = idlePoint != null ? idlePoint.position : transform.position;
            Vector3 flatTarget = new Vector3(targetPos.x, home.y, targetPos.z);
            Vector3 toHome = home - flatTarget;
            toHome.y = 0f;

            if (toHome.magnitude <= approachOffset)
                return home;

            return flatTarget + toHome.normalized * approachOffset;
        }

        // ---- Movement (straight line, no NavMesh) -------------------------

        private IEnumerator MoveTo(Vector3 target)
        {
            // Keep the barista at its current height; only move on X/Z.
            target.y = transform.position.y;

            bool moved = false;
            while (FlatDistance(transform.position, target) > arriveDistance)
            {
                if (!moved)
                {
                    moved = true;
                    SetWalking(true);
                }

                Vector3 pos = transform.position;
                Vector3 next = Vector3.MoveTowards(pos, target, moveSpeed * Time.deltaTime);
                Vector3 dir = next - pos;
                dir.y = 0f;

                transform.position = next;
                if (dir.sqrMagnitude > 0.000001f)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(dir),
                        turnSpeedDegrees * Time.deltaTime);
                }

                yield return null;
            }

            transform.position = target;
            SetWalking(false);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ---- Animation (best effort) --------------------------------------

        private static readonly string[] WalkParamNames =
            { "Speed", "IsWalking", "Walking", "IsMoving", "Moving" };

        private void CacheAnimatorParam()
        {
            _hasAnimParam = false;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;

            foreach (var wanted in WalkParamNames)
            {
                foreach (var p in _animator.parameters)
                {
                    if (p.name != wanted) continue;
                    if (p.type != AnimatorControllerParameterType.Float &&
                        p.type != AnimatorControllerParameterType.Bool) continue;

                    _animParamHash = p.nameHash;
                    _animParamType = p.type;
                    _hasAnimParam = true;
                    return;
                }
            }
        }

        private void SetWalking(bool walking)
        {
            if (!_hasAnimParam || _animator == null) return;

            if (_animParamType == AnimatorControllerParameterType.Bool)
                _animator.SetBool(_animParamHash, walking);
            else
                _animator.SetFloat(_animParamHash, walking ? moveSpeed : 0f);
        }

        // ---- Player boost --------------------------------------------------

        /// <summary>
        /// Called when the player taps a station while the barista is active
        /// and an order is already in progress. Reduces prep time by 1 second.
        /// </summary>
        public void NotifyStationTapped(StationController station)
        {
            if (station == null) return;
            station.ReducePrepTime(1f);
            Debug.Log($"[BaristaController] Player boosted {station.StationTypeId} by 1 second.");
        }
    }
}
