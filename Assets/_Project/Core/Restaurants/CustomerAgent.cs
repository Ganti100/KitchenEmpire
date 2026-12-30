using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace KitchenEmpire.Restaurants.Runtime
{
    public sealed class CustomerAgent : MonoBehaviour
    {
        public enum State
        {
            ToEnterShop,
            InQueue,
            WaitingToOrder,
            MovingToWander,
            WanderingForDrink,
            ToSeat,
            Idling,
            ReturningToDoor,
            Exiting
        }

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float arriveDistance = 0.15f;

        [Header("Couple Settings")]
        [Tooltip("When true, all customers walk through each other (no NavMesh avoidance). Uncheck to restore realistic collision later.")]
        [SerializeField] private bool couplePassThrough = true;

        [Header("Behavior")]
        [SerializeField] private Vector2 idleSecondsRange = new Vector2(3f, 8f);

        [Header("Wandering")]
        [SerializeField] private float wanderRadius = 1.2f;
        [SerializeField] private float wanderIntervalMin = 2f;
        [SerializeField] private float wanderIntervalMax = 4f;

        [Header("Order")]
        [SerializeField] private List<Definitions.RecipeDefinition> assignedRecipes = new();

        [Header("Order Icon")]
        [SerializeField] private CustomerOrderIcon orderIconPrefab;

        [Header("Character Visuals")]
        [SerializeField] private Transform characterMeshRoot;

        private NavMeshAgent _navAgent;
        private RestaurantClosingAdapter _adapter;
        private CustomerSpawner _spawner;
        private OrderTicket _ticket;
        private bool _queueSlotReleased;
        private float _nextBlockedLogTime;

        private Vector3 _enterShopPoint;
        private Vector3 _returnPoint;
        private Vector3 _queuePoint;
        private Vector3 _wanderCenter;
        private Vector3 _pickupPoint;
        private Vector3 _exitPoint;

        private Coroutine _routine;
        private bool _forceExit;
        private bool _drinkDelivered;
        private int _queueSlotIndex = -1;
        private int _seatIndex = -1;

        private CustomerOrderIcon _orderIcon;
        private Animator _animator;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private GameObject _spawnedCharacterMesh;

        private State _currentState;

        private CustomerGroup _group;
        private TableController _reservedTable;
        private bool _isCoupleMember;
        private Vector3 _coupleOffset;

        private int _totalTicketsOrdered = 0;
        private int _ticketsDelivered = 0;

        public State CurrentState
        {
            get => _currentState;
            private set
            {
                _currentState = value;
                UpdateAgentPriority();
            }
        }

        public OrderTicket Ticket => _ticket;
        public bool IsWaitingToOrder => CurrentState == State.WaitingToOrder;
        public int QueueSlotIndex => _queueSlotIndex;

        /// <summary>True if this customer reached the seat stage and found no seat (no tip).</summary>
        public bool LeftWithoutSeat { get; private set; }

        /// <summary>People in this customer's group (1 solo, 2 couple).</summary>
        public int GroupSize => _group != null ? _group.Size : 1;

        /// <summary>True when the drink-wait area has room for this customer's whole group.</summary>
        public bool CanPlaceOrder()
        {
            if (OrderManager.Current == null) return false;
            return OrderManager.Current.CanStartDrinkWait(GroupSize);
        }

        // -- Init -----------------------------------------------------

        private void Awake()
        {
            _navAgent = GetComponent<NavMeshAgent>();
        }

        private void InitNavAgent()
        {
            if (_navAgent == null) return;
            _navAgent.speed             = moveSpeed;
            _navAgent.angularSpeed      = 360f;
            _navAgent.acceleration      = 12f;
            _navAgent.stoppingDistance  = arriveDistance;
            _navAgent.autoBraking       = true;
            _navAgent.radius            = 0.3f;
            _navAgent.avoidancePriority = 50;

            // Pass-through toggle: disable avoidance so customers never block each other.
            // Uncheck couplePassThrough on the prefab to restore HighQuality avoidance later.
            _navAgent.obstacleAvoidanceType = couplePassThrough
                ? ObstacleAvoidanceType.NoObstacleAvoidance
                : ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }

        private void ShowOrderIcon()
        {
            if (orderIconPrefab == null) return;
            if (_orderIcon != null) return;

            _orderIcon = Instantiate(orderIconPrefab);

            string displayText = "";
            if (assignedRecipes != null)
            {
                var names = new List<string>();
                foreach (var r in assignedRecipes)
                    if (r != null) names.Add(r.DisplayName);
                displayText = string.Join("\n", names);
            }

            _orderIcon.Show(transform, displayText);
        }

        private void HideOrderIcon()
        {
            if (_orderIcon == null) return;
            _orderIcon.Hide();
            Destroy(_orderIcon.gameObject);
            _orderIcon = null;
        }

        public void BindAdapter(RestaurantClosingAdapter adapter) => _adapter = adapter;
        public void BindSpawner(CustomerSpawner spawner) => _spawner = spawner;

        public void Initialize(
            Vector3 entryPoint,
            Vector3 returnPoint,
            Vector3 exitPoint,
            Vector3 queuePoint,
            int queueSlotIndex,
            Vector3 wanderCenter,
            Vector3 pickupPoint,
            List<Definitions.RecipeDefinition> recipes)
        {
            InitNavAgent();

            _enterShopPoint = entryPoint;
            _returnPoint    = returnPoint;
            _exitPoint      = exitPoint;
            _queuePoint     = queuePoint;
            _queueSlotIndex = queueSlotIndex;
            _wanderCenter   = wanderCenter;
            _pickupPoint    = pickupPoint;
            assignedRecipes = recipes ?? new List<Definitions.RecipeDefinition>();

            Restart();
        }

        /// <summary>Assigns this agent to a customer group.</summary>
        public void SetGroup(CustomerGroup group, Vector3 coupleOffset = default)
        {
            _group          = group;
            _coupleOffset   = coupleOffset;
            _isCoupleMember = group?.Type == CustomerGroup.GroupType.Couple;
            // Avoidance already handled globally by InitNavAgent via couplePassThrough flag
        }

        /// <summary>Assigns a reserved table for couple seating.</summary>
        public void SetReservedTable(TableController table)
        {
            _reservedTable = table;
        }

        public TableController ReservedTable => _reservedTable;

        // -- Queue slot update ----------------------------------------

        public void UpdateQueuePosition(Vector3 newQueuePoint, int newSlotIndex)
        {
            _queuePoint     = newQueuePoint;
            _queueSlotIndex = newSlotIndex;

            if (_navAgent == null || !_navAgent.isOnNavMesh) return;
            if (CurrentState != State.InQueue &&
                CurrentState != State.WaitingToOrder) return;

            if (_reEnableAvoidanceRoutine != null)
                StopCoroutine(_reEnableAvoidanceRoutine);
            _reEnableAvoidanceRoutine =
                StartCoroutine(SmoothQueueShift(newQueuePoint));
        }

        private Coroutine _reEnableAvoidanceRoutine;

        private IEnumerator SmoothQueueShift(Vector3 target)
        {
            // Always NoObstacleAvoidance during shift (and after, per pass-through setting)
            _navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            _navAgent.isStopped = false;
            _navAgent.SetDestination(target);

            if (_animator != null)
                _animator.SetFloat(SpeedHash, moveSpeed);

            yield return null;

            float timeout = 5f;
            float elapsed = 0f;
            while (elapsed < timeout)
            {
                if (!_navAgent.pathPending &&
                    _navAgent.remainingDistance <= arriveDistance)
                    break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            _navAgent.isStopped = true;
            _navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

            if (_animator != null)
                _animator.SetFloat(SpeedHash, 0f);

            _reEnableAvoidanceRoutine = null;
        }

        private void UpdateAgentPriority()
        {
            if (_navAgent == null) return;

            int priority = CurrentState switch
            {
                State.ToEnterShop       => 20,
                State.InQueue           => 30,
                State.WaitingToOrder    => 30,
                State.MovingToWander    => 50,
                State.WanderingForDrink => 50,
                State.ToSeat            => 50,
                State.Idling            => 60,
                State.ReturningToDoor   => 80,
                State.Exiting           => 80,
                _                       => 50
            };

            _navAgent.avoidancePriority = priority;
        }

        public void SetCharacterMesh(GameObject characterPrefab)
        {
            if (characterPrefab == null) return;

            if (_spawnedCharacterMesh != null)
                Destroy(_spawnedCharacterMesh);

            _spawnedCharacterMesh = Instantiate(
                characterPrefab,
                transform.position,
                transform.rotation,
                transform);

            _spawnedCharacterMesh.transform.localPosition = Vector3.zero;
            _spawnedCharacterMesh.transform.localRotation = Quaternion.identity;
            _spawnedCharacterMesh.transform.localScale    = Vector3.one;

            _animator = _spawnedCharacterMesh.GetComponentInChildren<Animator>();

            Debug.Log($"[CustomerAgent] Character mesh set: {characterPrefab.name}");
        }

        // -- Player Interaction ---------------------------------------

        public void TakeOrder()
        {
            if (CurrentState != State.WaitingToOrder) return;
            if (OrderManager.Current == null) return;
            if (assignedRecipes == null || assignedRecipes.Count == 0) return;

            // Drink-wait area full: customer stays at the counter and keeps the line blocked
            if (!CanPlaceOrder())
            {
                if (Time.time >= _nextBlockedLogTime)
                {
                    _nextBlockedLogTime = Time.time + 2f;
                    Debug.Log($"[CustomerAgent] Order blocked: drink wait is full " +
                              $"({OrderManager.Current.DrinkWaiterCount}/" +
                              $"{OrderManager.Current.MaxDrinkWaiters}).", this);
                }
                return;
            }

            _totalTicketsOrdered = 0;
            _ticketsDelivered    = 0;

            foreach (var recipe in assignedRecipes)
            {
                if (recipe == null) continue;
                var ticket = OrderManager.Current.CreateTicket(this, recipe);
                if (_ticket == null) _ticket = ticket;
                _totalTicketsOrdered++;
            }

            OrderManager.Current.BeginDrinkWait(this);

            CurrentState = State.MovingToWander;
            ShowOrderIcon();
            _spawner?.ReleaseQueueSlot(this);
            _queueSlotReleased = true;

            // Take partner's order too if couple
            if (_group?.Type == CustomerGroup.GroupType.Couple)
            {
                var partner = _group.AgentA == this ? _group.AgentB : _group.AgentA;
                if (partner != null && partner.CurrentState == State.WaitingToOrder)
                    partner.TakeOrderAsPartner();
            }
        }

        public void TakeOrderAsPartner()
        {
            if (CurrentState != State.WaitingToOrder) return;
            if (OrderManager.Current == null) return;
            if (assignedRecipes == null || assignedRecipes.Count == 0) return;

            _totalTicketsOrdered = 0;
            _ticketsDelivered    = 0;

            foreach (var recipe in assignedRecipes)
            {
                if (recipe == null) continue;
                var ticket = OrderManager.Current.CreateTicket(this, recipe);
                if (_ticket == null) _ticket = ticket;
                _totalTicketsOrdered++;
            }

            OrderManager.Current.BeginDrinkWait(this);

            CurrentState = State.MovingToWander;
            ShowOrderIcon();
            _spawner?.ReleaseQueueSlot(this);
            _queueSlotReleased = true;
        }

        public void NotifyOneItemDelivered()
        {
            _ticketsDelivered++;
        }

        public void NotifyDrinkDelivered()
        {
            if (CurrentState != State.WanderingForDrink) return;

            // Wait until all my tickets are delivered
            if (_ticketsDelivered < _totalTicketsOrdered) return;

            if (_group != null && _group.Type == CustomerGroup.GroupType.Couple)
            {
                bool allReady = _group.NotifyDrinkReady(this);
                if (!allReady) return;

                // Tell partner to proceed too
                var partner = _group.AgentA == this ? _group.AgentB : _group.AgentA;
                if (partner != null &&
                    partner.CurrentState == State.WanderingForDrink)
                    partner.ProceedAfterDrink();

                ProceedAfterDrink();
            }
            else
            {
                ProceedAfterDrink();
            }
        }

        public void ProceedAfterDrink()
        {
            _drinkDelivered = true;
            HideOrderIcon();

            // Frees this customer's drink-wait spot
            if (OrderManager.Current != null)
                OrderManager.Current.EndDrinkWait(this);
        }

        // -- Lifecycle ------------------------------------------------

        private void Restart()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(RunLifecycle());
        }

        private IEnumerator RunLifecycle()
        {
            // 1. Walk from spawn to shop entrance
            CurrentState = State.ToEnterShop;
            yield return MoveTo(_enterShopPoint);
            if (_forceExit) { yield return RunExitImmediate(); yield break; }

            // 2. Walk to assigned queue point
            CurrentState = State.InQueue;
            yield return MoveTo(_queuePoint);
            if (_forceExit) { yield return RunExitImmediate(); yield break; }

            // 3. Wait at queue point for player to tap
            CurrentState = State.WaitingToOrder;
            while (CurrentState == State.WaitingToOrder)
            {
                if (_forceExit) { yield return RunExitImmediate(); yield break; }

                if (_navAgent != null && !_navAgent.isStopped &&
                    _navAgent.remainingDistance > arriveDistance)
                {
                    if (_animator != null)
                        _animator.SetFloat(SpeedHash, _navAgent.velocity.magnitude);
                    yield return null;
                    continue;
                }

                if (_navAgent != null) _navAgent.isStopped = true;
                if (_animator != null) _animator.SetFloat(SpeedHash, 0f);

                yield return null;
            }

            // 4. Walk to wander zone
            CurrentState = State.MovingToWander;
            yield return MoveTo(_wanderCenter);
            if (_forceExit) { yield return RunExitImmediate(); yield break; }

            // 5. Wander while waiting for drink
            CurrentState = State.WanderingForDrink;
            _drinkDelivered = false;
            yield return WanderUntilDrinkReady();
            if (_forceExit) { yield return RunExitImmediate(); yield break; }

            // 6. Find a seat: bar stool first, then a table. No seat means leave.
            bool seated = false;

            if (_isCoupleMember)
            {
                // The group decides once so both partners use the same table
                if (_group != null && !_group.SeatingDecided)
                {
                    _group.SeatingDecided = true;
                    _group.SeatingTable = TableManager.Current != null
                        ? TableManager.Current.ReserveTableForCouple(
                            _group.AgentA, _group.AgentB)
                        : null;
                }

                _reservedTable = _group != null ? _group.SeatingTable : null;

                if (_reservedTable != null)
                {
                    seated = true;
                    CurrentState = State.ToSeat;
                    bool isAgentA = _group.AgentA == this;
                    Vector3 coupleSeatPos = isAgentA
                        ? _reservedTable.GetSeatPositionA()
                        : _reservedTable.GetSeatPositionB();
                    yield return MoveTo(coupleSeatPos);
                    if (_forceExit) { yield return RunExitImmediate(); yield break; }
                }
            }
            else
            {
                Vector3 soloSeatPos = Vector3.zero;

                // Counter stools first
                _seatIndex = _spawner != null ? _spawner.ReserveSeat(this) : -1;

                if (_seatIndex >= 0)
                {
                    soloSeatPos = _spawner.GetSeatPosition(_seatIndex);
                }
                else if (TableManager.Current != null)
                {
                    // All stools taken: use a free seat at a table
                    _reservedTable = TableManager.Current.ReserveSeatForSolo(
                        this, out soloSeatPos);
                }

                if (_seatIndex >= 0 || _reservedTable != null)
                {
                    seated = true;
                    CurrentState = State.ToSeat;
                    yield return MoveTo(soloSeatPos);
                    if (_forceExit) { yield return RunExitImmediate(); yield break; }
                }
            }

            if (!seated)
            {
                Debug.Log("[CustomerAgent] No seat free. Customer leaves without sitting.", this);
                LeftWithoutSeat = true;
                yield return RunExitImmediate();
                yield break;
            }

            // 7. Idle at seat
            CurrentState = State.Idling;
            float idleTime = Random.Range(idleSecondsRange.x, idleSecondsRange.y);
            float t = 0f;
            while (t < idleTime)
            {
                if (_forceExit) { yield return RunExitImmediate(); yield break; }
                t += Time.deltaTime;
                yield return null;
            }

            // 8. Free resources and head to exit
            if (_spawner != null && _seatIndex >= 0)
            {
                _spawner.ReleaseSeat(this, _seatIndex);
                _seatIndex = -1;
            }

            if (_reservedTable != null)
            {
                _reservedTable.Release(this);
                _reservedTable = null;
            }

            CurrentState = State.ReturningToDoor;
            yield return MoveTo(_returnPoint);
            if (_forceExit) { yield return RunExitImmediate(); yield break; }

            CurrentState = State.Exiting;
            yield return MoveTo(_exitPoint);

            if (_adapter != null) _adapter.Unregister(this);
            Destroy(gameObject);
        }

        // -- Wandering ------------------------------------------------

        private IEnumerator WanderUntilDrinkReady()
        {
            while (!_drinkDelivered)
            {
                if (_forceExit) yield break;

                Vector3 randomOffset = new Vector3(
                    Random.Range(-wanderRadius, wanderRadius),
                    0f,
                    Random.Range(-wanderRadius, wanderRadius));

                Vector3 target = _wanderCenter + randomOffset;

                if (NavMesh.SamplePosition(target, out NavMeshHit hit,
                    wanderRadius, NavMesh.AllAreas))
                {
                    yield return MoveTo(hit.position);
                }

                float wait    = Random.Range(wanderIntervalMin, wanderIntervalMax);
                float elapsed = 0f;
                while (elapsed < wait)
                {
                    if (_forceExit) yield break;
                    if (_drinkDelivered) yield break;
                    elapsed += Time.deltaTime;
                    yield return null;

                    if (transform.position.y < 0f)
                    {
                        var pos = transform.position;
                        pos.y = 0.03f;
                        transform.position = pos;
                    }
                }
            }
        }

        // -- Force Exit -----------------------------------------------

        private void OnDisable()
        {
            if (!_queueSlotReleased)
                _spawner?.ReleaseQueueSlot(this);

            if (_seatIndex >= 0)
                _spawner?.ReleaseSeat(this, _seatIndex);

            if (_reservedTable != null)
            {
                _reservedTable.Release(this);
                _reservedTable = null;
            }

            if (_adapter != null)
                _adapter.Unregister(this);

            if (OrderManager.Current != null)
                OrderManager.Current.CancelTicketsForCustomer(this);
        }

        public void ForceExit()
        {
            _forceExit = true;
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            _routine = StartCoroutine(RunExitImmediate());
        }

        private IEnumerator RunExitImmediate()
        {
            if (!_queueSlotReleased)
            {
                _spawner?.ReleaseQueueSlot(this);
                _queueSlotReleased = true;
            }

            if (_seatIndex >= 0)
            {
                _spawner?.ReleaseSeat(this, _seatIndex);
                _seatIndex = -1;
            }

            if (_reservedTable != null)
            {
                _reservedTable.Release(this);
                _reservedTable = null;
            }

            if (OrderManager.Current != null)
                OrderManager.Current.CancelTicketsForCustomer(this);

            CurrentState = State.Exiting;
            yield return MoveTo(_exitPoint);

            if (_adapter != null) _adapter.Unregister(this);
            Destroy(gameObject);
        }

        // -- Navigation -----------------------------------------------

        private IEnumerator MoveTo(Vector3 target)
        {
            if (_navAgent == null || !_navAgent.isOnNavMesh)
            {
                Debug.LogWarning("[CustomerAgent] Not on NavMesh.", this);
                yield break;
            }

            _navAgent.isStopped = false;
            _navAgent.SetDestination(target);
            yield return null;

            while (true)
            {
                if (_navAgent.pathPending)
                {
                    yield return null;
                    continue;
                }

                if (_animator != null)
                    _animator.SetFloat(SpeedHash, _navAgent.velocity.magnitude,
                        0.1f, Time.deltaTime);

                if (_navAgent.remainingDistance <= arriveDistance) break;

                if (_navAgent.pathStatus == NavMeshPathStatus.PathInvalid)
                {
                    Debug.LogWarning($"[CustomerAgent] No path to {target}.", this);
                    break;
                }

                yield return null;

                if (transform.position.y < 0f)
                {
                    var pos = transform.position;
                    pos.y = 0.03f;
                    transform.position = pos;
                }
            }

            _navAgent.isStopped = true;

            if (_animator != null)
                _animator.SetFloat(SpeedHash, 0f);
        }
    }
}
