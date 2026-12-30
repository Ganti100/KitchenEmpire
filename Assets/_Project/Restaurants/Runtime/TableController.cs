using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Manages one table in the restaurant.
    /// Tracks occupancy and provides seat positions.
    /// </summary>
    public sealed class TableController : MonoBehaviour
    {
        [Header("Identity")]
        [Tooltip("Must match TableRuntimeState.TableId exactly.")]
        [SerializeField] private string tableId = "";

        [Header("Seat Points")]
        [SerializeField] private Transform seatPointA;
        [SerializeField] private Transform seatPointB;

        // ?? Occupancy ????????????????????????????????????????????????
        private CustomerAgent _occupantA;
        private CustomerAgent _occupantB;

        public string TableId => tableId;
        public bool IsOccupied => _occupantA != null || _occupantB != null;
        public bool IsFull => _occupantA != null && _occupantB != null;
        public bool IsAvailable => !IsFull && gameObject.activeInHierarchy;

        // ?? Public API ???????????????????????????????????????????????

        /// <summary>
        /// Reserves both seats for a couple.
        /// Returns false unless the whole table is empty.
        /// </summary>
        public bool ReserveForCouple(
            CustomerAgent agentA, CustomerAgent agentB)
        {
            if (IsOccupied || !gameObject.activeInHierarchy) return false;

            _occupantA = agentA;
            _occupantB = agentB;
            return true;
        }

        /// <summary>
        /// Reserves one free seat for a solo customer.
        /// Returns false if the table is inactive or full.
        /// </summary>
        public bool TryReserveSolo(CustomerAgent agent, out Vector3 seatPosition)
        {
            seatPosition = Vector3.zero;
            if (agent == null || !gameObject.activeInHierarchy) return false;

            if (_occupantA == null)
            {
                _occupantA = agent;
                seatPosition = GetSeatPositionA();
                return true;
            }

            if (_occupantB == null)
            {
                _occupantB = agent;
                seatPosition = GetSeatPositionB();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Releases seats occupied by the given agent.
        /// </summary>
        public void Release(CustomerAgent agent)
        {
            if (_occupantA == agent) _occupantA = null;
            if (_occupantB == agent) _occupantB = null;
        }

        /// <summary>
        /// Releases all seats at this table.
        /// </summary>
        public void ReleaseAll()
        {
            _occupantA = null;
            _occupantB = null;
        }

        public Vector3 GetSeatPositionA() =>
            seatPointA != null ? seatPointA.position : transform.position;

        public Vector3 GetSeatPositionB() =>
            seatPointB != null ? seatPointB.position : transform.position;

        private void OnDisable()
        {
            ReleaseAll();
        }
    }
}