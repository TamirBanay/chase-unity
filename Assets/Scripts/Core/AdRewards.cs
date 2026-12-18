namespace Chase
{
    /// <summary>
    /// The rewarded ads the player can choose on the game-over screen. Pure C# (no UnityEngine) so it is unit-tested.
    /// Continue: up to MaxContinues per run (the last one is labelled so). Double coins: once per run, for a run that
    /// earned coins; it adds the run's coins again. All optional, so they stay after "Remove ads".
    /// </summary>
    public static class AdRewards
    {
        public const int MaxContinues = 2;

        public static bool CanContinue(int continuesUsed, bool adReady) => adReady && continuesUsed < MaxContinues;

        /// <summary>True when the continue on offer is the run's last one.</summary>
        public static bool IsLastContinue(int continuesUsed) => continuesUsed == MaxContinues - 1;

        public static bool CanDouble(bool doubled, int runCoins, bool adReady) => adReady && !doubled && runCoins > 0;

        /// <summary>Coins added by watching the double-coins ad: the run's coins once more.</summary>
        public static int DoubleBonus(int runCoins) => runCoins > 0 ? runCoins : 0;
    }
}
