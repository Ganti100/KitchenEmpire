using System;

namespace KitchenEmpire.Core.GameMode
{
    public interface IGameModeService
    {
        GameMode CurrentMode { get; }
        event Action<GameMode> ModeChanged;
        void SetMode(GameMode mode);
    }

    public sealed class GameModeService : IGameModeService
    {
        public GameMode CurrentMode { get; private set; } = GameMode.Menu;

        public event Action<GameMode> ModeChanged;

        public void SetMode(GameMode mode)
        {
            if (CurrentMode == mode) return;

            CurrentMode = mode;
            ModeChanged?.Invoke(mode);
        }
    }
}
