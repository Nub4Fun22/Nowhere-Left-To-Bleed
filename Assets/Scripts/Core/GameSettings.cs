using NLTB.Core.Enums;
using NLTB.Core.Events;
using UnityEngine;

namespace NLTB.Core
{
    /// <summary>
    /// Centralized runtime player settings accessible across all modules without scene-singleton coupling.
    /// Persists user preferences via PlayerPrefs and broadcasts changes over GameEventBus.
    /// </summary>
    public static class GameSettings
    {
        private const string GoreLevelPrefKey = "NLTB_GoreLevel";
        private const string SensitivityPrefKey = "NLTB_MouseSensitivity";
        private const string MasterVolumePrefKey = "NLTB_MasterVolume";
        private const string FieldOfViewPrefKey = "NLTB_FieldOfView";

        private static GoreLevel _goreLevel = GoreLevel.Brutal;
        private static float _mouseSensitivity = 1.0f;
        private static float _masterVolume = 1.0f;
        private static float _fieldOfView = 80f;
        private static bool _isDebugOverlayVisible;
        private static bool _isLoaded;

        public static GoreLevel GoreLevel
        {
            get
            {
                EnsureLoaded();
                return _goreLevel;
            }
        }

        public static bool IsBrutalGoreEnabled => GoreLevel == GoreLevel.Brutal;

        public static float MouseSensitivity
        {
            get
            {
                EnsureLoaded();
                return _mouseSensitivity;
            }
            set
            {
                EnsureLoaded();
                _mouseSensitivity = Mathf.Clamp(value, 0.1f, 10f);
                PlayerPrefs.SetFloat(SensitivityPrefKey, _mouseSensitivity);
            }
        }

        public static float MasterVolume
        {
            get
            {
                EnsureLoaded();
                return _masterVolume;
            }
            set
            {
                EnsureLoaded();
                _masterVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterVolumePrefKey, _masterVolume);
            }
        }

        public static float FieldOfView
        {
            get
            {
                EnsureLoaded();
                return _fieldOfView;
            }
            set
            {
                EnsureLoaded();
                _fieldOfView = Mathf.Clamp(value, 60f, 110f);
                PlayerPrefs.SetFloat(FieldOfViewPrefKey, _fieldOfView);
            }
        }

        public static bool IsDebugOverlayVisible => _isDebugOverlayVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            _isLoaded = false;
            _isDebugOverlayVisible = false;
        }

        /// <summary>
        /// Sets the active gore level and publishes <see cref="GoreLevelChangedEvent"/> when changed.
        /// </summary>
        public static void SetGoreLevel(GoreLevel newLevel)
        {
            EnsureLoaded();
            if (_goreLevel == newLevel)
            {
                return;
            }

            GoreLevel previous = _goreLevel;
            _goreLevel = newLevel;
            PlayerPrefs.SetInt(GoreLevelPrefKey, (int)_goreLevel);
            PlayerPrefs.Save();

            GameEventBus.Publish(new GoreLevelChangedEvent(previous, newLevel));
        }

        /// <summary>
        /// Toggles between Brutal and Standard gore modes.
        /// </summary>
        public static GoreLevel ToggleGoreLevel()
        {
            GoreLevel next = GoreLevel == GoreLevel.Brutal ? GoreLevel.Standard : GoreLevel.Brutal;
            SetGoreLevel(next);
            return next;
        }

        /// <summary>
        /// Sets F3 Judge Debug Overlay visibility and broadcasts <see cref="DebugOverlayToggledEvent"/>.
        /// </summary>
        public static void SetDebugOverlayVisible(bool isVisible)
        {
            if (_isDebugOverlayVisible == isVisible)
            {
                return;
            }

            _isDebugOverlayVisible = isVisible;
            GameEventBus.Publish(new DebugOverlayToggledEvent(_isDebugOverlayVisible));
        }

        /// <summary>
        /// Toggles the F3 Judge Debug Overlay visibility.
        /// </summary>
        public static bool ToggleDebugOverlay()
        {
            SetDebugOverlayVisible(!_isDebugOverlayVisible);
            return _isDebugOverlayVisible;
        }

        public static void SaveAll()
        {
            PlayerPrefs.Save();
        }

        private static void EnsureLoaded()
        {
            if (_isLoaded)
            {
                return;
            }

            int savedGore = PlayerPrefs.GetInt(GoreLevelPrefKey, (int)GoreLevel.Brutal);
            _goreLevel = savedGore == (int)GoreLevel.Standard ? GoreLevel.Standard : GoreLevel.Brutal;
            _mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPrefKey, 1.0f), 0.1f, 10f);
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, 1.0f));
            _fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FieldOfViewPrefKey, 80f), 60f, 110f);
            _isLoaded = true;
        }
    }
}
