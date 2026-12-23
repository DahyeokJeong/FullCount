using UnityEngine;

namespace FullCount
{
    internal static class BatHaptics
    {
        internal static bool IsLocalBatter(GameMode mode, bool connected, bool localBatter, bool cpuBatting)
        {
            if (mode == GameMode.LanMultiplayer) return connected && localBatter;
            return mode == GameMode.LocalMultiplayer || (mode == GameMode.Single && !cpuBatting);
        }

        internal static void Contact(bool sweetSpot)
        {
            if (Application.isEditor || !Application.isFocused || !GameSettingsPanel.VibrationEnabled) return;
            if (!IsLocalBatter(GameModeSelection.Current, NetworkGameSession.IsActive,
                NetworkGameSession.LocalIsBatter, GameModeSelection.ComputerIsBatting)) return;
#if UNITY_ANDROID
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var motor = activity?.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (motor == null || !motor.Call<bool>("hasVibrator")) return;
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                long duration = sweetSpot ? 75L : 25L;
                if (version.GetStatic<int>("SDK_INT") < 26)
                {
                    motor.Call("vibrate", duration);
                    return;
                }
                int amplitude = motor.Call<bool>("hasAmplitudeControl") ? (sweetSpot ? 255 : 100) : -1;
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                using var pulse = effects.CallStatic<AndroidJavaObject>("createOneShot", duration, amplitude);
                motor.Call("vibrate", pulse);
            }
            catch (AndroidJavaException)
            {
                // Unity also includes VIBRATE in the manifest when this fallback is referenced.
                if (sweetSpot) Handheld.Vibrate();
            }
#elif UNITY_IOS
            FullCountBatImpact(sweetSpot ? 1 : 0);
#endif
        }

#if UNITY_IOS
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void FullCountBatImpact(int sweetSpot);
#endif
    }
}
