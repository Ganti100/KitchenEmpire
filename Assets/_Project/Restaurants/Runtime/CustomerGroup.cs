using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Links two CustomerAgents as a couple.
    /// Tracks shared state - both must receive their drinks
    /// before either can proceed to sit.
    /// </summary>
    public sealed class CustomerGroup
    {
        public enum GroupType { Solo, Couple }

        public readonly GroupType Type;
        public readonly CustomerAgent AgentA;
        public readonly CustomerAgent AgentB; // null for solo

        /// <summary>People in this group (1 for solo, 2 for couple).</summary>
        public int Size => Type == GroupType.Couple ? 2 : 1;

        /// <summary>
        /// Set once the group has tried to claim a table at the seat stage,
        /// so both partners share one decision.
        /// </summary>
        public bool SeatingDecided;
        public TableController SeatingTable;

        private bool _agentADrinkReady;
        private bool _agentBDrinkReady;

        // Solo constructor
        public CustomerGroup(CustomerAgent agent)
        {
            Type = GroupType.Solo;
            AgentA = agent;
            AgentB = null;
        }

        // Couple constructor
        public CustomerGroup(CustomerAgent agentA, CustomerAgent agentB)
        {
            Type = GroupType.Couple;
            AgentA = agentA;
            AgentB = agentB;
        }

        /// <summary>
        /// Called when an agent's drink is delivered.
        /// Returns true when ALL group members have their drinks.
        /// </summary>
        public bool NotifyDrinkReady(CustomerAgent agent)
        {
            if (agent == AgentA) _agentADrinkReady = true;
            if (agent == AgentB) _agentBDrinkReady = true;

            if (Type == GroupType.Solo)
                return _agentADrinkReady;

            return _agentADrinkReady && _agentBDrinkReady;
        }

        public bool AllDrinksReady =>
            Type == GroupType.Solo
                ? _agentADrinkReady
                : _agentADrinkReady && _agentBDrinkReady;

        public bool Contains(CustomerAgent agent) =>
            agent == AgentA || agent == AgentB;
    }
}