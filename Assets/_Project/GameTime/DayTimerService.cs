using System;

namespace KitchenEmpire.GameTime
{
    public interface IDayTimerService
    {
        bool IsRunning { get; }
        bool IsClosing { get; }

        float DayDurationSeconds { get; }
        float RemainingSeconds { get; }

        event Action<float> RemainingChanged;   // remaining seconds
        event Action ClosingStarted;

        void ConfigureDuration(float seconds);
        void StartDay();
        void TriggerEndDay(); // manual end day or timer expiry
        void Tick(float unscaledDeltaTime, float timeScale); // called by a MonoBehaviour
    }

    public sealed class DayTimerService : IDayTimerService
    {
        public bool IsRunning { get; private set; }
        public bool IsClosing { get; private set; }

        public float DayDurationSeconds { get; private set; } = 120f;
        public float RemainingSeconds { get; private set; } = 120f;

        public event Action<float> RemainingChanged;
        public event Action ClosingStarted;

        public void ConfigureDuration(float seconds)
        {
            DayDurationSeconds = Math.Max(5f, seconds);
            RemainingSeconds = DayDurationSeconds;
            RemainingChanged?.Invoke(RemainingSeconds);
        }

        public void StartDay()
        {
            IsClosing = false;
            IsRunning = true;
            RemainingSeconds = DayDurationSeconds;
            RemainingChanged?.Invoke(RemainingSeconds);
        }

        public void TriggerEndDay()
        {
            if (IsClosing) return;

            IsRunning = false;
            IsClosing = true;
            ClosingStarted?.Invoke();
        }

        public void Tick(float unscaledDeltaTime, float timeScale)
        {
            if (!IsRunning || IsClosing) return;

            // When paused via timeScale=0, do nothing (your rule).
            if (timeScale <= 0f) return;

            RemainingSeconds -= unscaledDeltaTime * timeScale;
            if (RemainingSeconds < 0f) RemainingSeconds = 0f;

            RemainingChanged?.Invoke(RemainingSeconds);

            if (RemainingSeconds <= 0f)
            {
                TriggerEndDay();
            }
        }
    }
}
