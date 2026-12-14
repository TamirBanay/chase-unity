#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Chase
{
    public enum Haptic { Light = 0, Medium = 1, Heavy = 2, Fail = 3, Success = 4 }

    /// <summary>Phone vibration through the iPhone's Taptic Engine (Plugins/iOS/ChaseHaptics.mm). Does nothing elsewhere.</summary>
    public static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ChaseHaptic(int kind);
        public static void Play(Haptic h) => ChaseHaptic((int)h);
#else
        public static void Play(Haptic h) { }
#endif
    }
}
