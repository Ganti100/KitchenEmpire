using System.Collections.Generic;
using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Scene-scoped singleton that manages all tables.
    /// Controls visibility based on save data and
    /// reserves tables for couples.
    /// </summary>
    public sealed class TableManager : MonoBehaviour
    {
        public static TableManager Current { get; private set; }

        [System.Serializable]
        public sealed class TableEntry
        {
            [Tooltip("Must match TableRuntimeState.TableId exactly.")]
            public string TableId = "";
            public TableController Table;
        }

        [SerializeField] private List<TableEntry> tables = new();

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            ApplyTableVisibility();
        }

        // ?? Visibility ???????????????????????????????????????????????

        public void ApplyTableVisibility()
        {
            var saveService = GameContext.Current?.SaveService;
            if (saveService == null || !saveService.HasSave())
            {
                SetAllTablesActive(false);
                return;
            }

            SaveData data;
            try { data = saveService.Load(); }
            catch { SetAllTablesActive(false); return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == data.ActiveRestaurantInstanceId);

            if (restaurant == null)
            {
                SetAllTablesActive(false);
                return;
            }

            foreach (var entry in tables)
            {
                if (entry.Table == null) continue;

                var tableState = restaurant.Tables?.Find(
                    t => t.TableId == entry.TableId);

                bool unlocked = tableState != null && tableState.IsUnlocked;
                entry.Table.gameObject.SetActive(unlocked);
            }

            // Rebuild NavMesh after visibility changes
            var navBuilder = FindFirstObjectByType<RuntimeNavMeshBuilder>();
            if (navBuilder != null)
                navBuilder.RebuildNavMesh();
        }

        private void SetAllTablesActive(bool active)
        {
            foreach (var entry in tables)
                if (entry.Table != null)
                    entry.Table.gameObject.SetActive(active);
        }

        // ?? Reservation ??????????????????????????????????????????????

        /// <summary>
        /// Finds an available table and reserves it for a couple.
        /// Returns null if no tables are available.
        /// </summary>
        public TableController ReserveTableForCouple(
            CustomerAgent agentA, CustomerAgent agentB)
        {
            foreach (var entry in tables)
            {
                if (entry.Table == null) continue;
                if (!entry.Table.IsAvailable) continue;

                if (entry.Table.ReserveForCouple(agentA, agentB))
                    return entry.Table;
            }
            return null;
        }

        /// <summary>
        /// Finds a free seat at a table for a solo customer.
        /// Prefers tables that already hold one solo customer so empty
        /// tables stay free for couples. Returns null if no seat is free.
        /// </summary>
        public TableController ReserveSeatForSolo(
            CustomerAgent agent, out Vector3 seatPosition)
        {
            seatPosition = Vector3.zero;

            foreach (var entry in tables)
            {
                if (entry.Table == null) continue;
                if (!entry.Table.IsOccupied || entry.Table.IsFull) continue;

                if (entry.Table.TryReserveSolo(agent, out seatPosition))
                    return entry.Table;
            }

            foreach (var entry in tables)
            {
                if (entry.Table == null) continue;

                if (entry.Table.TryReserveSolo(agent, out seatPosition))
                    return entry.Table;
            }

            seatPosition = Vector3.zero;
            return null;
        }

        /// <summary>Returns true if at least one table is available.</summary>
        public bool HasAvailableTable()
        {
            foreach (var entry in tables)
                if (entry.Table != null && entry.Table.IsAvailable)
                    return true;
            return false;
        }

        /// <summary>Returns count of available tables.</summary>
        public int AvailableTableCount()
        {
            int count = 0;
            foreach (var entry in tables)
                if (entry.Table != null && entry.Table.IsAvailable)
                    count++;
            return count;
        }
    }
}