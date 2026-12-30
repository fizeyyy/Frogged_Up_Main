using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FroggedUp
{
    public enum HapticStrength { Light, Medium, Heavy }

    /// <summary>Short vibrations of the phone. The player can switch them off. Does nothing in the Editor.</summary>
    public static class Haptics
    {
        private const string Key = "vibration";
        /// <summary>Closer together they would melt into one long buzz.</summary>
        private const float MinimumGap = 0.08f;

        private static float lastTime = -1;
        private static HapticStrength lastStrength;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
        }

        public static void Play(HapticStrength strength)
        {
            float now = Time.unscaledTime;
            // Only something stronger may follow at once.
            if (now >= lastTime && now - lastTime < MinimumGap && strength <= lastStrength || !Enabled) return;
            lastTime = now;
            lastStrength = strength;
            Vibrate(strength);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static readonly long[] Milliseconds = { 12, 28, 60 };
        private static readonly int[] Amplitudes = { 70, 150, 255 };
        private static AndroidJavaObject vibrator;
        private static AndroidJavaClass effects;
        private static bool failed;

        private static void Vibrate(HapticStrength strength)
        {
            if (failed) return;
            try
            {
                if (vibrator == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    if (version.GetStatic<int>("SDK_INT") >= 26) effects = new AndroidJavaClass("android.os.VibrationEffect");
                }
                int index = (int)strength;
                if (effects == null)
                {
                    vibrator.Call("vibrate", Milliseconds[index]);
                    return;
                }
                using AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot", Milliseconds[index], Amplitudes[index]);
                vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException error)
            {
                failed = true;
                Debug.LogWarning($"This phone cannot vibrate: {error.Message}");
            }
        }

        /// <summary>Never called. Unity asks for the permission to vibrate only when it finds this in the code.</summary>
        [UnityEngine.Scripting.Preserve]
        private static void RequestPermission() => Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void FrogHapticsPlay(int strength);

        private static void Vibrate(HapticStrength strength) => FrogHapticsPlay((int)strength);
#else
        private static void Vibrate(HapticStrength strength) { }
#endif
    }
}
