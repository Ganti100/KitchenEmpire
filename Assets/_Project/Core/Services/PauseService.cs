using System;

namespace KitchenEmpire.Core.Services
{
    public interface IPauseService
    {
        bool IsPaused { get; }
        event Action<bool> PauseChanged;

        void SetPaused(bool paused);
    }

    public sealed class PauseService : IPauseService
    {
        public bool IsPaused { get; private set; }
        public event Action<bool> PauseChanged;

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;

            IsPaused = paused;
            PauseChanged?.Invoke(IsPaused);
        }
    }
}
