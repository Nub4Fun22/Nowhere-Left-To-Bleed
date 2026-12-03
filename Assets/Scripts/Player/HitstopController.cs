using NLTB.Core;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using UnityEngine;

namespace NLTB.Player
{
    /// <summary>
    /// Frame-accurate hitstop manager subscribing to <see cref="HitstopRequestedEvent"/> on <see cref="GameEventBus"/>.
    /// Runs in unscaled time, preserves fixedDeltaTime ratio for smooth physics, and always restores Time.timeScale safely.
    /// </summary>
    public sealed class HitstopController : MonoBehaviour
    {
        [Range(0.01f, 0.25f)]
        [SerializeField] private float maxHitstopDurationSeconds = 0.14f;

        private float _baseFixedDeltaTime = 0.02f;
        private float _remainingHitstopUnscaled;
        private bool _isHitstopActive;
        private bool _isGamePaused;

        private void Awake()
        {
            _baseFixedDeltaTime = Time.fixedDeltaTime > 0.0001f ? Time.fixedDeltaTime : 0.02f;
        }

        private void OnEnable()
        {
            GameEventBus.Subscribe<HitstopRequestedEvent>(OnHitstopRequested);
            GameEventBus.Subscribe<RunStateChangedEvent>(OnRunStateChanged);
        }

        private void OnDisable()
        {
            GameEventBus.Unsubscribe<HitstopRequestedEvent>(OnHitstopRequested);
            GameEventBus.Unsubscribe<RunStateChangedEvent>(OnRunStateChanged);
            RestoreTimeScale();
        }

        private void Update()
        {
            if (!_isHitstopActive)
            {
                return;
            }

            if (_isGamePaused)
            {
                _isHitstopActive = false;
                _remainingHitstopUnscaled = 0f;
                return;
            }

            _remainingHitstopUnscaled -= Time.unscaledDeltaTime;
            if (_remainingHitstopUnscaled <= 0f)
            {
                RestoreTimeScale();
            }
        }

        private void OnHitstopRequested(HitstopRequestedEvent evt)
        {
            if (_isGamePaused || evt.DurationSeconds <= 0.001f)
            {
                return;
            }

            float clampedDuration = Mathf.Min(evt.DurationSeconds, maxHitstopDurationSeconds);
            float targetScale = Mathf.Clamp(evt.TargetTimeScale, 0.01f, 1f);

            _remainingHitstopUnscaled = Mathf.Max(_remainingHitstopUnscaled, clampedDuration);
            _isHitstopActive = true;

            Time.timeScale = targetScale;
            Time.fixedDeltaTime = _baseFixedDeltaTime * targetScale;
        }

        private void OnRunStateChanged(RunStateChangedEvent evt)
        {
            _isGamePaused = evt.NewState == RunLifecycleState.Paused;
            if (_isGamePaused)
            {
                _isHitstopActive = false;
                _remainingHitstopUnscaled = 0f;
            }
        }

        private void RestoreTimeScale()
        {
            _isHitstopActive = false;
            _remainingHitstopUnscaled = 0f;

            if (!_isGamePaused)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = _baseFixedDeltaTime;
            }
        }
    }
}
