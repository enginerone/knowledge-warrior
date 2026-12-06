using System;
using UnityEngine;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Manages accessible visual preferences, providing an Okabe-Ito colour-blind-safe
    /// palette option for answer evaluation and combat feedback.
    /// </summary>
    public static class UIAccessibility
    {
        private const string ColorBlindPrefKey = "kw_settings_colorblind_mode";

        private static bool _initialized;
        private static bool _colorBlindSafeMode;

        public static event Action OnAccessibilityChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _initialized = false;
            _colorBlindSafeMode = false;
            OnAccessibilityChanged = null;
        }

        public static bool ColorBlindSafeMode
        {
            get
            {
                EnsureInitialized();
                return _colorBlindSafeMode;
            }
        }

        public static Color CorrectColor => ColorBlindSafeMode
            ? new Color(0.08f, 0.72f, 1.00f, 1f)
            : new Color(0.17f, 0.80f, 0.60f, 1f);

        public static Color WrongColor => ColorBlindSafeMode
            ? new Color(1.00f, 0.46f, 0.12f, 1f)
            : new Color(1.00f, 0.36f, 0.48f, 1f);

        public static Color FeedbackCorrectColor => ColorBlindSafeMode
            ? new Color(0.32f, 0.84f, 1.00f, 1f)
            : new Color(0.30f, 0.95f, 0.70f, 1f);

        public static Color FeedbackWrongColor => ColorBlindSafeMode
            ? new Color(1.00f, 0.60f, 0.24f, 1f)
            : new Color(1.00f, 0.42f, 0.52f, 1f);

        public static void SetColorBlindSafeMode(bool enabled)
        {
            EnsureInitialized();
            if (_colorBlindSafeMode == enabled) return;
            _colorBlindSafeMode = enabled;
            PlayerPrefs.SetInt(ColorBlindPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnAccessibilityChanged?.Invoke();
        }

        public static void ToggleColorBlindSafeMode()
        {
            SetColorBlindSafeMode(!ColorBlindSafeMode);
        }

        public static void ResetToDefault()
        {
            SetColorBlindSafeMode(false);
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _colorBlindSafeMode = PlayerPrefs.GetInt(ColorBlindPrefKey, 0) == 1;
        }
    }
}
