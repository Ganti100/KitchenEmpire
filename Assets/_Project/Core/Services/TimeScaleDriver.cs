using UnityEngine;
using KitchenEmpire.Core.Bootstrap;

namespace KitchenEmpire.Core.Services
{
    /// <summary>
    /// Centralizes Time.timeScale control so pause is consistent everywhere.
    /// Put this in PersistentUI scene.
    /// </summary>
    public sealed class TimeScaleDriver : MonoBehaviour
    {
        private IPauseService _pause;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _pause = GameContext.Current.PauseService;
        }

        private void OnEnable()
        {
            if (_pause != null) _pause.PauseChanged += OnPauseChanged;
            Apply(_pause != null && _pause.IsPaused);
        }

        private void OnDisable()
        {
            if (_pause != null) _pause.PauseChanged -= OnPauseChanged;
        }

        private void OnPauseChanged(bool paused) => Apply(paused);

        private static void Apply(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
        }
    }
}
