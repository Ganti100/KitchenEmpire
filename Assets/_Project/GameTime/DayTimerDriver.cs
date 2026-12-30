using UnityEngine;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.GameTime;

namespace KitchenEmpire.GameTime
{
    /// <summary>
    /// Lives in PersistentUI. Updates DayTimerService each frame.
    /// </summary>
    public sealed class DayTimerDriver : MonoBehaviour
    {
        private IDayTimerService _timer;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _timer = GameContext.Current.DayTimerService;
        }

        private void Update()
        {
            if (_timer == null) return;

            // Respect pause via timeScale = 0.
            _timer.Tick(Time.unscaledDeltaTime, Time.timeScale);
        }
    }
}
