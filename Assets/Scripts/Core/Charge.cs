using System;

namespace Chase
{
    /// <summary>What the charged ram did this frame.</summary>
    public enum ChargeEvent { None, Burst, Fizzle }

    /// <summary>
    /// The charged ram: hold both sides of the screen to brake and fill a meter, let go when it is full and the
    /// car bursts forward for a moment, wrecking anything it touches (roadblocks and the armoured SWAT van too).
    /// Letting go early wastes the charge. After a burst it needs a few seconds to recharge.
    /// The risk is the braking: while charging you are slow, and the police behind you catch up.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Charge
    {
        public const float FillSeconds = 1.1f;  // holding this long fills the meter
        public const float BurstSeconds = .8f;  // how long the burst lasts
        public const float CooldownSeconds = 5f; // after a burst, before the next charge can start

        /// <summary>The meter, 0 to 1.</summary>
        public float Level { get; private set; }
        public bool Charging { get; private set; }
        public bool Full => Level >= 1f;
        public float BurstLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        /// <summary>The meter's level when the player last let go.</summary>
        public float Released { get; private set; }

        /// <param name="held">both sides of the screen are held</param>
        public ChargeEvent Tick(float dt, bool held)
        {
            BurstLeft = Math.Max(0f, BurstLeft - dt);
            CooldownLeft = Math.Max(0f, CooldownLeft - dt);
            if (held && BurstLeft <= 0f && CooldownLeft <= 0f)
            {
                Charging = true;
                Level = Math.Min(1f, Level + dt / FillSeconds);
                return ChargeEvent.None;
            }
            if (!Charging) return ChargeEvent.None;
            Charging = false;
            bool full = Full;
            Released = Level;
            Level = 0f;
            if (!full) return ChargeEvent.Fizzle;
            BurstLeft = BurstSeconds;
            CooldownLeft = BurstSeconds + CooldownSeconds;
            return ChargeEvent.Burst;
        }

        public void Reset()
        {
            Level = BurstLeft = CooldownLeft = Released = 0f;
            Charging = false;
        }
    }
}
