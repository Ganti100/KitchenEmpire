namespace KitchenEmpire.Restaurants.Runtime
{
    public enum OrderState
    {
        WaitingForStation,  // Customer ordered, not yet being made
        InProgress,         // Station is making it
        ReadyForPickup,     // Done, waiting for player to deliver
        Delivered           // Complete
    }

    public sealed class OrderTicket
    {
        public readonly string TicketId;
        public readonly CustomerAgent Customer;
        public readonly Definitions.RecipeDefinition Recipe;

        public OrderState State { get; private set; } = OrderState.WaitingForStation;

        public OrderTicket(CustomerAgent customer, Definitions.RecipeDefinition recipe)
        {
            TicketId = System.Guid.NewGuid().ToString("N")[..8];
            Customer = customer;
            Recipe = recipe;
        }

        public void SetState(OrderState newState) => State = newState;
    }
}