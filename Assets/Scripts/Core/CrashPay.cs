namespace Chase
{
    /// <summary>
    /// What a police crash pays. A crash near the player (the player made it happen) pays in full and
    /// builds a combo; a crash far away pays a token coin and does not touch the combo. Plain C# with
    /// no Unity types, so the numbers are unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class CrashPay
    {
        public const int NearReward = 5;        // a crash near the player, times the combo
        public const int FarReward = 1;         // a crash the player had nothing to do with
        public const float NearDistance = 25f;  // "near" means within this distance of the player
        public const float ComboWindow = 3f;    // near crashes this close together multiply the reward
        public const int MaxCombo = 3;

        float lastNear = -99f;

        /// <summary>The current combo: 1 for a single crash, up to MaxCombo.</summary>
        public int Combo { get; private set; }

        /// <summary>Start of a run: no combo.</summary>
        public void Reset()
        {
            Combo = 0;
            lastNear = -99f;
        }

        /// <summary>Coins for a crash at <paramref name="distance"/> from the player, at run time <paramref name="time"/>.</summary>
        public int Crash(float distance, float time)
        {
            if (distance > NearDistance) return FarReward;
            Combo = time - lastNear < ComboWindow ? System.Math.Min(MaxCombo, Combo + 1) : 1;
            lastNear = time;
            return NearReward * Combo;
        }
    }
}
