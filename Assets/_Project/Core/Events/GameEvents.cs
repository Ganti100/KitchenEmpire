using System;

namespace KitchenEmpire.Core.Events
{
    public static class GameEvents
    {
        /// <summary>
        /// Fired after we persist changes for the next day (day index, cash, active restaurant selection).
        /// Used by persistent UI (TopBar) to refresh.
        /// </summary>
        public static event Action DayAdvanced;

        public static void RaiseDayAdvanced()
        {
            DayAdvanced?.Invoke();
        }
    }
}
