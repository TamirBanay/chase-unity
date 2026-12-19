using System;

namespace Chase
{
    /// <summary>The powers the player can buy from the power bar, cheapest first.</summary>
    public enum PowerChoice { Boost, Smoke, Smash, SlowMo, Shadow }

    /// <summary>
    /// The power bar (0.2.7, from tester feedback): it fills while you run from the police, a little every second
    /// (faster at higher wanted levels) and in jumps for wrecks, head-ons, close calls, jumps, heists and escapes.
    /// The player spends it on the power they choose; stronger powers cost more:
    ///   BOOST 25 (nitro for BoostSeconds), SMOKE 30 (the smoke screen), SMASH 40 (a burst that wrecks anything,
    ///   roadblocks and SWAT too), SLOW-MO 60 (the police and traffic crawl for SlowMoSeconds),
    ///   SHADOW 80 (ShadowSeconds invisible: the police lose you and pass through you).
    /// A full bar plays a sound and flashes, so the player knows the big powers are on offer.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class PowerBar
    {
        public const float Max = 100f;
        public const float FillPerSecond = 2f;   // at one star: 25 (a boost) in about 12 s of running
        public const float FillPerStar = .5f;    // every star above the first adds this much per second

        // jumps for playing well
        public const float WreckBonus = 4f;      // a police car you made crash (or rammed while smashing)
        public const float HeadOnBonus = 8f;     // a head-on hit
        public const float CloseCallBonus = 4f;
        public const float JumpBonus = 6f;
        public const float HeistBonus = 15f;     // loot delivered
        public const float LostThemBonus = 12f;  // a star lost by escaping

        // what the powers do
        public const float BoostSeconds = 3f;
        public const float SlowMoSeconds = 4f;
        public const float SlowMoCopSpeed = .35f; // police and traffic move at this share of their speed in slow-mo
        public const float ShadowSeconds = 5f;

        /// <summary>The tutorial's power step fills the bar to this, enough for BOOST, SMOKE or SMASH.</summary>
        public const float TutorialGift = 45f;

        static readonly float[] Costs = { 25f, 30f, 40f, 60f, 80f };

        public const int Count = 5;

        public static float Cost(PowerChoice p) => Costs[(int)p];

        /// <summary>Fill per second at a wanted level.</summary>
        public static float Rate(int stars) => FillPerSecond + FillPerStar * Math.Max(0, stars - 1);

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

        /// <summary>Raises the bar to at least this level (the tutorial's gift).</summary>
        public void FillTo(float level) => Level = Math.Max(Level, Math.Min(Max, level));

        /// <returns>true if this filled the bar</returns>
        public bool Tick(float dt, int stars) => Add(dt * Rate(stars));

        public void Reset() => Level = 0f;
    }
}
