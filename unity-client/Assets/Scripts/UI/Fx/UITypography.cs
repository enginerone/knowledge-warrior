using System;
using TMPro;
using UnityEngine;

namespace KnowledgeWarrior.UI
{
    public enum TextSizeMode
    {
        Normal = 0,
        Large = 1
    }

    /// <summary>
    /// Single source of truth for mobile text sizing. The canvas reference resolution is 1080x1920,
    /// so text below roughly 24 reference pixels is hard to read on a phone held at arm's length.
    /// Every runtime UI builder passes its design size through <see cref="Size"/> or <see cref="Bind"/>
    /// so players can switch between Normal and Large text in Settings.
    /// </summary>
    public static class UITypography
    {
        private const string TextSizePrefKey = "kw_settings_text_size_mode";

        private static bool _initialized;
        private static TextSizeMode _currentMode = TextSizeMode.Large;

        public static event Action OnTextSizeChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _initialized = false;
            _currentMode = TextSizeMode.Large;
            OnTextSizeChanged = null;
        }

        public static TextSizeMode CurrentMode
        {
            get
            {
                EnsureInitialized();
                return _currentMode;
            }
        }

        /// <summary>Multiplier applied to every design font size based on the active mode.</summary>
        public static float Scale => CurrentMode == TextSizeMode.Normal ? 1.24f : 1.42f;

        /// <summary>Smallest allowed font size for any visible text in the active mode.</summary>
        public static float MinSize => CurrentMode == TextSizeMode.Normal ? 24f : 26f;

        /// <summary>Smallest allowed font size for auto-sized body text that must shrink to fit.</summary>
        public static float MinAutoSize => CurrentMode == TextSizeMode.Normal ? 22f : 24f;

        /// <summary>Returns the phone-readable size for a design font size.</summary>
        public static float Size(float designSize) => Mathf.Max(MinSize, Mathf.Round(designSize * Scale));

        /// <summary>Returns the lower bound used by auto-sizing text for the given maximum size.</summary>
        public static float AutoMin(float scaledMax) => Mathf.Max(MinAutoSize, Mathf.Round(scaledMax * 0.58f));

        public static void SetMode(TextSizeMode mode)
        {
            EnsureInitialized();
            if (_currentMode == mode) return;
            _currentMode = mode;
            PlayerPrefs.SetInt(TextSizePrefKey, (int)mode);
            PlayerPrefs.Save();
            OnTextSizeChanged?.Invoke();
        }

        public static void ResetToDefault()
        {
            SetMode(TextSizeMode.Large);
        }

        /// <summary>
        /// Applies the active typography scale to <paramref name="text"/> and attaches a
        /// <see cref="UITextScaler"/> so live Settings changes update it immediately.
        /// </summary>
        public static TMP_Text Bind(TMP_Text text, float designSize, bool autoSize = true, float customDesignMin = -1f)
        {
            if (text == null) return null;
            if (!text.TryGetComponent<UITextScaler>(out var scaler))
            {
                scaler = text.gameObject.AddComponent<UITextScaler>();
            }
            scaler.Configure(text, designSize, autoSize, customDesignMin);
            return text;
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            int saved = PlayerPrefs.GetInt(TextSizePrefKey, (int)TextSizeMode.Large);
            _currentMode = saved == (int)TextSizeMode.Normal ? TextSizeMode.Normal : TextSizeMode.Large;
        }
    }
}
