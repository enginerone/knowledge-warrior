using System;
using UnityEngine;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Tactile vibration helper for mobile devices. Uses Android VibrationEffect waveforms when
    /// running on an Android phone and exposes a persistent Settings toggle.
    /// </summary>
    public static class HapticFeedbackManager
    {
        private const string HapticsPrefKey = "kw_settings_haptics_enabled";

        private static bool _initialized;
        private static bool _hapticsEnabled = true;

        public static event Action OnHapticsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _initialized = false;
            _hapticsEnabled = true;
            OnHapticsChanged = null;
        }

        public static bool HapticsEnabled
        {
            get
            {
                EnsureInitialized();
                return _hapticsEnabled;
            }
        }

        public static void SetHapticsEnabled(bool enabled)
        {
            EnsureInitialized();
            if (_hapticsEnabled == enabled) return;
            _hapticsEnabled = enabled;
            PlayerPrefs.SetInt(HapticsPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnHapticsChanged?.Invoke();
        }

        public static void ToggleHaptics()
        {
            SetHapticsEnabled(!HapticsEnabled);
        }

        public static void ResetToDefault()
        {
            SetHapticsEnabled(true);
        }

        public static void PlayLightTap()
        {
            if (!HapticsEnabled) return;
            VibrateOneShot(16L, 85);
        }

        public static void PlayCorrectAnswer()
        {
            if (!HapticsEnabled) return;
            VibrateWaveform(new[] { 0L, 26L, 40L, 44L }, new[] { 0, 145, 0, 225 });
        }

        public static void PlayWrongAnswer()
        {
            if (!HapticsEnabled) return;
            VibrateWaveform(new[] { 0L, 65L, 45L, 85L }, new[] { 0, 215, 0, 180 });
        }

        private static void VibrateOneShot(long durationMs, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                int sdkInt = version.GetStatic<int>("SDK_INT");
                if (sdkInt >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, amplitude);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", durationMs);
                }
            }
            catch
            {
                // Ignore vibration failures on devices without haptic hardware.
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
#if UNITY_ANDROID || UNITY_IOS
            // Ensures Unity's Android manifest generator automatically includes VIBRATE permission.
            if (Time.frameCount < 0) Handheld.Vibrate();
#endif
        }

        private static void VibrateWaveform(long[] timings, int[] amplitudes)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                int sdkInt = version.GetStatic<int>("SDK_INT");
                if (sdkInt >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    long totalMs = 0L;
                    for (int i = 0; i < timings.Length; i++) totalMs += timings[i];
                    vibrator.Call("vibrate", Math.Max(30L, totalMs));
                }
            }
            catch
            {
                // Ignore vibration failures on devices without haptic hardware.
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
#if UNITY_ANDROID || UNITY_IOS
            if (Time.frameCount < 0) Handheld.Vibrate();
#endif
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _hapticsEnabled = PlayerPrefs.GetInt(HapticsPrefKey, 1) == 1;
        }
    }
}
