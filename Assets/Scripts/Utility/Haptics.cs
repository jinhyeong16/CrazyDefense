#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace Game.Utility
{
    public static class Haptics
    {
        public const int StrengthMax = 100;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _HapticLight(float intensity);
#endif

        public static void Light(int milliseconds, int amplitude, int strength)
        {
            var ratio = global::System.Math.Max(0, global::System.Math.Min(StrengthMax, strength)) / (double)StrengthMax;
            if (ratio <= 0)
            {
                return;
            }
#if UNITY_EDITOR
            Log.LogInfo($"[Haptics] 짧은 진동 {milliseconds}ms 세기 {strength} 진폭 {ScaledAmplitude(amplitude, ratio)} 강도 {ratio:0.00}");
#elif UNITY_ANDROID
            Android(milliseconds, ScaledAmplitude(amplitude, ratio));
#elif UNITY_IOS
            _HapticLight((float)ratio);
#endif
        }

        private static int ScaledAmplitude(int amplitude, double ratio)
        {
            return global::System.Math.Max(1, global::System.Math.Min(255, (int)global::System.Math.Round(amplitude * ratio)));
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Android(int milliseconds, int amplitude)
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator == null)
                {
                    return;
                }
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") >= 26)
                    {
                        using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, amplitude))
                        {
                            vibrator.Call("vibrate", effect);
                        }
                        return;
                    }
                }
                vibrator.Call("vibrate", (long)milliseconds);
            }
        }
#endif
    }
}
