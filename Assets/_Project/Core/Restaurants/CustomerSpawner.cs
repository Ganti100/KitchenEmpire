using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    public sealed class CustomerSpawner : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] private CustomerAgent customerPrefab;

        [Header("Spawn Settings")]
        [SerializeField] private float spawnIntervalSeconds = 4f;
        [SerializeField] private int maxSoloCustomers = 4;
        [Tooltip("Max couple groups at once. Only used after the Customer Orders upgrade.")]
        [SerializeField] private int maxCoupleGroupsWhenUnlocked = 2;

        [Header("Couple Settings")]
        [SerializeField] private float coupleSpawnChance = 0.3f;
        [SerializeField] private float coupleSideBySideOffset = 0.6f;

        [Header("Recipe Resolver")]
        [SerializeField] private RestaurantRecipeResolver recipeResolver;

        [Header("Flow Markers")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform enterShopPoint;
        [SerializeField] private Transform queuePoint0;
        [SerializeField] private Transform queuePoint1;
        [SerializeField] private Transform queuePoint2;
        [SerializeField] private Transform queuePoint3;
        [SerializeField] private Transform wanderZoneCenter;
        [SerializeField] private Transform pickupPoint;
        [SerializeField] private List<Transform> idleSeats = new();
        [SerializeField] private Transform exitPoint;

        [Header("Door Points")]
        [SerializeField] private Transform enterDoorPoint;
        [SerializeField] private Transform exitDoorPoint;

        [Header("Character Variants")]
        [SerializeField] private Definitions.CustomerVariantList customerVariants;

        private RestaurantClosingAdapter _adapter;
        private Coroutine _loop;
        private bool _spawningEnabled = true;
        private bool _couplesUnlocked;

        private readonly CustomerGroup[] _queueGroups = new CustomerGroup[4];
        private readonly CustomerAgent[] _queueOccupants = new CustomerAgent[4];
        private readonly List<CustomerGroup> _activeGroups = new();

        private CustomerAgent[] _runtimeSeatOccupants;

        public void SetAdapter(RestaurantClosingAdapter adapter) => _adapter = adapter;

        // ?? Unity ????????????????????????????????????????????????????

        private void OnEnable() => _loop = StartCoroutine(SpawnLoop());

        private void OnDisable()
        {
            if (_loop != null) StopCoroutine(_loop);
            _loop = null;
        }

        public void StopSpawning() => _spawningEnabled = false;

        // ?? Spawn Loop ???????????????????????????????????????????????

        private IEnumerator SpawnLoop()
        {
            float timeout = 15f;
            float elapsed = 0f;

            while (elapsed < timeout)
            {
                if (NavMesh.SamplePosition(
                    spawnPoint.position, out _, 2f, NavMesh.AllAreas))
                    break;
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (elapsed >= timeout)
            {
                Debug.LogError("[CustomerSpawner] NavMesh timeout.");
                yield break;
            }

            LoadCouplesUnlocked();

            while (true)
            {
                yield return new WaitForSeconds(spawnIntervalSeconds);

                if (!_spawningEnabled) continue;
                if (_adapter == null) continue;
                if (!_adapter.CanAcceptNewCustomer()) continue;
                if (!HasFreeQueueSlot()) continue;

                TrySpawn();
            }
        }

        // ?? Spawn Decision ???????????????????????????????????????????

        private void LoadCouplesUnlocked()
        {
            _couplesUnlocked = false;

            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave()) return;

            SaveData data;
            try { data = saveService.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);
            if (restaurant != null)
                _couplesUnlocked = restaurant.CouplesUnlocked;
        }

        private void TrySpawn()
        {
            // Couples only spawn after the Customer Orders upgrade. Seating is
            // decided later, so no table is needed at spawn time.
            bool coupleAllowed = _couplesUnlocked &&
                                   maxCoupleGroupsWhenUnlocked > 0 &&
                                   CountActiveByType(
                                       CustomerGroup.GroupType.Couple)
                                   < maxCoupleGroupsWhenUnlocked;
            bool soloAllowed = CountActiveByType(
                                       CustomerGroup.GroupType.Solo)
                                   < maxSoloCustomers;

            if (!soloAllowed && !coupleAllowed) return;

            bool spawnCouple = coupleAllowed &&
                               (!soloAllowed ||
                                Random.value < coupleSpawnChance);

            if (spawnCouple) SpawnCouple();
            else if (soloAllowed) SpawnSolo();
        }

        // ?? Spawn Solo ???????????????????????????????????????????????

        private void SpawnSolo()
        {
            int queueSlot = ReserveBackQueueSlot();
            if (queueSlot < 0) return;

            var agent = CreateAgent(spawnPoint.position, Vector3.zero);
            if (agent == null)
            {
                _queueOccupants[queueSlot] = null;
                return;
            }

            if (!_adapter.TryRegister(agent))
            {
                _queueOccupants[queueSlot] = null;
                Destroy(agent.gameObject);
                return;
            }

            var group = new CustomerGroup(agent);

            // Set group BEFORE initialize
            agent.SetGroup(group, Vector3.zero);
            agent.BindSpawner(this);

            _queueOccupants[queueSlot] = agent;
            _queueGroups[queueSlot] = group;
            _activeGroups.Add(group);

            InitializeAgent(agent, queueSlot, Vector3.zero, GetDefaultRecipes());
        }

        // ?? Spawn Couple ?????????????????????????????????????????????

        private void SpawnCouple()
        {
            int queueSlot = ReserveBackQueueSlot();
            if (queueSlot < 0) return;

            // Diagonal offset for isometric 45-degree camera
            // Z offset for walking side by side toward the shop
            Vector3 offsetA = new Vector3(0f, 0f, coupleSideBySideOffset * 0.5f);
            Vector3 offsetB = new Vector3(0f, 0f, -coupleSideBySideOffset * 0.5f);

            var agentA = CreateAgent(spawnPoint.position, offsetA);
            var agentB = CreateAgent(spawnPoint.position, offsetB);

            if (agentA == null || agentB == null)
            {
                _queueOccupants[queueSlot] = null;
                if (agentA != null) Destroy(agentA.gameObject);
                if (agentB != null) Destroy(agentB.gameObject);
                return;
            }

            if (!_adapter.TryRegister(agentA) || !_adapter.TryRegister(agentB))
            {
                _queueOccupants[queueSlot] = null;
                Destroy(agentA.gameObject);
                Destroy(agentB.gameObject);
                return;
            }

            // Build group. The table is claimed later, at the seat stage.
            var group = new CustomerGroup(agentA, agentB);

            // Set group BEFORE initialize so lifecycle sees correct state
            agentA.SetGroup(group, offsetA);
            agentB.SetGroup(group, offsetB);

            agentA.BindSpawner(this);
            agentB.BindSpawner(this);

            _queueOccupants[queueSlot] = agentA;
            _queueGroups[queueSlot] = group;
            _activeGroups.Add(group);

            InitializeAgent(agentA, queueSlot, offsetA, GetDefaultRecipes());
            InitializeAgent(agentB, queueSlot, offsetB, GetDefaultRecipes());
        }

        // ?? Agent Creation ???????????????????????????????????????????

        private CustomerAgent CreateAgent(Vector3 spawnPos, Vector3 offset)
        {
            Vector3 targetPos = spawnPos + offset;

            if (!NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 3f,
                NavMesh.AllAreas))
            {
                if (!NavMesh.SamplePosition(spawnPos, out hit, 3f,
                    NavMesh.AllAreas))
                    return null;
            }

            var prefabNav = customerPrefab.GetComponent<NavMeshAgent>();
            if (prefabNav != null) prefabNav.enabled = false;

            var agent = Instantiate(
                customerPrefab, hit.position, spawnPoint.rotation);

            if (prefabNav != null) prefabNav.enabled = true;

            var nav = agent.GetComponent<NavMeshAgent>();
            if (nav != null)
            {
                nav.enabled = true;
                if (!nav.isOnNavMesh) nav.Warp(hit.position);
                if (!nav.isOnNavMesh)
                {
                    Destroy(agent.gameObject);
                    return null;
                }
            }

            var mesh = GetRandomCharacterPrefab();
            if (mesh != null) agent.SetCharacterMesh(mesh);

            return agent;
        }

        private void InitializeAgent(
            CustomerAgent agent,
            int queueSlot,
            Vector3 walkOffset,
            List<Definitions.RecipeDefinition> recipes)
        {
            // Queue point has NO offset - both stand at same point
            Vector3 queuePos = GetQueuePointTransform(queueSlot).position;

            agent.Initialize(
                entryPoint: (enterDoorPoint != null
                                 ? enterDoorPoint.position
                                 : enterShopPoint.position) + walkOffset,
                returnPoint: enterShopPoint.position + walkOffset,
                exitPoint: (exitDoorPoint != null
                                 ? exitDoorPoint.position
                                 : exitPoint.position) + walkOffset,
                queuePoint: queuePos, // NO offset - both at same queue point
                queueSlotIndex: queueSlot,
                wanderCenter: wanderZoneCenter != null
                                ? wanderZoneCenter.position
                                : enterShopPoint.position,
                pickupPoint: pickupPoint.position,
                recipes: recipes
            );
        }

        private List<Definitions.RecipeDefinition> GetDefaultRecipes() =>
            recipeResolver != null
                ? recipeResolver.ResolveOrderForCustomer()
                : new List<Definitions.RecipeDefinition>();

        // ?? Queue Management ?????????????????????????????????????????

        public void ReleaseQueueSlot(CustomerAgent agent)
        {
            if (agent == null) return;

            int releasedSlot = -1;
            for (int i = 0; i < _queueOccupants.Length; i++)
            {
                if (_queueOccupants[i] == agent)
                {
                    releasedSlot = i;
                    var group = _queueGroups[i];
                    _queueOccupants[i] = null;
                    _queueGroups[i] = null;

                    if (group != null) _activeGroups.Remove(group);
                    break;
                }
            }

            if (releasedSlot < 0) return;
            ShiftQueueForward(releasedSlot);
        }

        private void ShiftQueueForward(int fromSlot)
        {
            for (int i = fromSlot; i < _queueOccupants.Length; i++)
            {
                if (_queueOccupants[i] != null) continue;

                for (int j = i + 1; j < _queueOccupants.Length; j++)
                {
                    if (_queueOccupants[j] == null) continue;

                    var agent = _queueOccupants[j];
                    var group = _queueGroups[j];

                    if (agent == null || !agent.gameObject.activeInHierarchy)
                    {
                        _queueOccupants[j] = null;
                        _queueGroups[j] = null;
                        continue;
                    }

                    _queueOccupants[i] = agent;
                    _queueGroups[i] = group;
                    _queueOccupants[j] = null;
                    _queueGroups[j] = null;

                    // Move primary agent
                    Vector3 newPos = GetQueuePointTransform(i).position;
                    agent.UpdateQueuePosition(newPos, i);

                    // Move couple partner if exists
                    if (group?.Type == CustomerGroup.GroupType.Couple)
                    {
                        var partner = group.AgentA == agent
                            ? group.AgentB
                            : group.AgentA;
                        partner?.UpdateQueuePosition(newPos, i);
                    }
                    break;
                }
            }
        }

        private bool HasFreeQueueSlot()
        {
            for (int i = 0; i < _queueOccupants.Length; i++)
                if (_queueOccupants[i] == null) return true;
            return false;
        }

        private int ReserveBackQueueSlot()
        {
            int lastOccupied = -1;
            for (int i = 0; i < _queueOccupants.Length; i++)
                if (_queueOccupants[i] != null) lastOccupied = i;

            int next = lastOccupied + 1;
            return next >= _queueOccupants.Length ? -1 : next;
        }

        private int CountActiveByType(CustomerGroup.GroupType type)
        {
            int count = 0;
            foreach (var g in _activeGroups)
                if (g != null && g.Type == type) count++;
            return count;
        }

        // ?? Seat Management ??????????????????????????????????????????

        public int ReserveSeat(CustomerAgent agent)
        {
            if (idleSeats == null || idleSeats.Count == 0) return -1;
            EnsureSeatStorage();

            for (int i = 0; i < idleSeats.Count; i++)
            {
                if (_runtimeSeatOccupants[i] == null)
                {
                    _runtimeSeatOccupants[i] = agent;
                    return i;
                }
            }
            return -1;
        }

        public void ReleaseSeat(CustomerAgent agent, int seatIndex)
        {
            EnsureSeatStorage();
            if (seatIndex < 0 || seatIndex >= idleSeats.Count) return;
            if (_runtimeSeatOccupants[seatIndex] == agent)
                _runtimeSeatOccupants[seatIndex] = null;
        }

        public Vector3 GetSeatPosition(int seatIndex)
        {
            if (idleSeats == null || seatIndex < 0 ||
                seatIndex >= idleSeats.Count)
            {
                Debug.LogWarning($"[CustomerSpawner] Invalid seat index {seatIndex}. " +
                                 $"IdleSeats count: {idleSeats?.Count ?? 0}");
                return Vector3.zero;
            }
            return idleSeats[seatIndex].position;
        }

        // ?? Helpers ??????????????????????????????????????????????????

        private GameObject GetRandomCharacterPrefab()
        {
            if (customerVariants?.CharacterPrefabs == null ||
                customerVariants.CharacterPrefabs.Count == 0) return null;
            return customerVariants.CharacterPrefabs[
                Random.Range(0, customerVariants.CharacterPrefabs.Count)];
        }

        public Vector3 GetPickupPointPosition() => pickupPoint.position;
        public Vector3 GetEnterShopPointPosition() => enterShopPoint.position;
        public Vector3 GetExitPointPosition() => exitPoint.position;

        private Transform GetQueuePointTransform(int slot) => slot switch
        {
            0 => queuePoint0,
            1 => queuePoint1,
            2 => queuePoint2,
            3 => queuePoint3,
            _ => queuePoint3
        };

        private void EnsureSeatStorage()
        {
            if (_runtimeSeatOccupants == null ||
                _runtimeSeatOccupants.Length != idleSeats.Count)
                _runtimeSeatOccupants = new CustomerAgent[idleSeats.Count];
        }
    }
}