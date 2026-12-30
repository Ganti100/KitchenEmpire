using System;
using KitchenEmpire.Core.GameMode;
using KitchenEmpire.Core.Services;
using KitchenEmpire.GameTime;

namespace KitchenEmpire.Core.Bootstrap
{
    public sealed class GameContext
    {
        public static GameContext Current { get; private set; }

        public static void SetCurrent(GameContext context)
        {
            Current = context ?? throw new ArgumentNullException(nameof(context));
        }

        public Save.ISaveService SaveService { get; }
        public IGameModeService GameModeService { get; }
        public IPauseService PauseService { get; }
        public IDayTimerService DayTimerService { get; }

        public GameContext(
            Save.ISaveService saveService,
            IGameModeService gameModeService,
            IPauseService pauseService,
            IDayTimerService dayTimerService)
        {
            SaveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            GameModeService = gameModeService ?? throw new ArgumentNullException(nameof(gameModeService));
            PauseService = pauseService ?? throw new ArgumentNullException(nameof(pauseService));
            DayTimerService = dayTimerService ?? throw new ArgumentNullException(nameof(dayTimerService));
        }
    }
}
