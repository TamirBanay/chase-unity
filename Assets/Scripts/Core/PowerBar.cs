using System;

namespace Chase
{
    /// <summary>The powers the player can buy from the power bar, cheapest first.</summary>
    public enum PowerChoice { Boost, Smoke, Smash, Shadow }

    /// <summary>
    /// The power bar (0.2.7, from tester feedback): it fills only from what the player goes for while the police are out:
    /// CoinFill for each coin, more for robbing a heist (HeistFill) and most for depositing the loot (DepositFill).
    /// (The first version also filled every second and for wrecks, jumps and heists: far too fast.)
    /// The player spends it on the power they choose; stronger powers cost more:
    ///   BOOST 25 (nitro for BoostSeconds), SMOKE 30 (the smoke screen), SMASH 40 (a burst that wrecks anything,
    ///   roadblocks and SWAT too), SHADOW 80 (ShadowSeconds invisible: the police lose you and pass through you).
    /// A full bar plays a sound and flashes, so the player knows SHADOW is on offer.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class PowerBar
    {
        public const float Max = 100f;
        public const float CoinFill = 1.5f;      // per coin: BOOST takes 17 coins, SMASH 27, SHADOW 54 (3 filled far too fast)
        public const float HeistFill = 8f;       // robbing a heist (the gold beam): worth 5 or 6 coins
        public const float CellFill = 15f;       // a power cell picked up on the road: worth 10 coins
        public const float DepositFill = 15f;    // depositing the loot (the green beam): worth 10 coins

        // what the powers do
        public const float BoostSeconds = 3f;
        public const float ShadowSeconds = 5f;

        /// <summary>The tutorial's power step fills the bar to this, enough for BOOST, SMOKE or SMASH.</summary>
        public const float TutorialGift = 45f;

        static readonly float[] Costs = { 25f, 30f, 40f, 80f };

        public const int Count = 4;

        public static float Cost(PowerChoice p) => Costs[(int)p];

        public float Level { get; private set; }
        public bool Full => Level >= Max;
        public float Fraction => Level / Max;

        public bool CanBuy(PowerChoice p) => Level >= Cost(p);

        /// <summary>Spends the power's cost. Returns false (and spends nothing) if the bar is too low.</summary>
        public bool Buy(PowerChoice p)
        {
            if (!CanBuy(p)) return false;
            Level -= Cost(p);
            return true;
        }

        /// <returns>true if this filled the bar (it wasn't full before)</returns>
        public bool Add(float amount)
        {
            if (amount <= 0f) return false;
            bool was = Full;
            Level = Math.Min(Max, Level + amount);
            return !was && Full;
        }

        /// <summary>Coins picked up: CoinFill each.</summary>
        /// <returns>true if this filled the bar</returns>
        public bool AddCoins(int coins) => Add(coins * CoinFill);

        /// <summary>Raises the bar to at least this level (the tutorial's gift).</summary>
        public void FillTo(float level) => Level = Math.Max(Level, Math.Min(Max, level));

        public void Reset() => Level = 0f;
    }
}
