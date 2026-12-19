using System;

namespace Chase
{
    /// <summary>What the charged ram did this frame.</summary>
    public enum ChargeEvent { None, Burst, Fizzle }

    /// <summary>
    /// The charged ram: hold both sides of the screen to brake and fill a meter, let go when it is full and the
    /// car bursts forward for a moment, wrecking anything it touches (roadblocks and the armoured SWAT van too).
    /// Letting go early wastes the charge. After a burst it needs a few seconds to recharge.
    /// Since 0.2.5 there is also a SMASH button that shows when a roadblock (or an armoured van) is in the car's
    /// path (see InPath): one tap starts a longer burst at once, so there is time to reach the block.
    /// The risk is the braking: while charging you are slow, and the police behind you catch up.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Charge
    {
        public const float FillSeconds = .45f;   // holding this long fills the meter (was 1.1: too slow to react to a roadblock)
        public const float BurstSeconds = .8f;   // how long the burst lasts
        public const float CooldownSeconds = 3f; // after a burst, before the next charge can start (was 5)
        public const float ButtonBurstSeconds = 2f; // a burst from the SMASH button: long enough to reach a roadblock it was offered for
        public const float SmashRange = 70f;     // a roadblock or armoured van this far ahead, or nearer, offers the SMASH button
        public const float SmashHalfAngle = 30f; // ...within this many degrees of straight ahead

        /// <summary>The meter, 0 to 1.</summary>
        public float Level { get; private set; }
        public bool Charging { get; private set; }
        public bool Full => Level >= 1f;
        public float BurstLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        /// <summary>The meter's level when the player last let go.</summary>
        public float Released { get; private set; }
        /// <summary>The whole recharge after the last burst (burst plus cooldown), for the meter.</summary>
        public float CooldownTotal { get; private set; } = BurstSeconds + CooldownSeconds;

        /// <summary>A burst can start now (not charging, bursting or recharging).</summary>
        public bool Ready => !Charging && BurstLeft <= 0f && CooldownLeft <= 0f;

        /// <summary>The SMASH button: a burst of ButtonBurstSeconds at once, no charging. Returns true if it started.</summary>
        public bool Trigger()
        {
            if (!Ready) return false;
            Level = 0f;
            BurstLeft = ButtonBurstSeconds;
            CooldownLeft = CooldownTotal = ButtonBurstSeconds + CooldownSeconds;
            return true;
        }

        /// <summary>
        /// Is something at (toX, toY) from the car, facing (dirX, dirY), in the car's path: within SmashRange and
        /// SmashHalfAngle of straight ahead?
        /// </summary>
        public static bool InPath(float dirX, float dirY, float toX, float toY)
        {
            float dirLen = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            float dist = (float)Math.Sqrt(toX * toX + toY * toY);
            if (dirLen < 1e-5f || dist < 1e-5f || dist > SmashRange) return false;
            return (dirX * toX + dirY * toY) / (dirLen * dist) >= Math.Cos(SmashHalfAngle * Math.PI / 180.0);
        }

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
            CooldownLeft = CooldownTotal = BurstSeconds + CooldownSeconds;
            return ChargeEvent.Burst;
        }

        public void Reset()
        {
            Level = BurstLeft = CooldownLeft = Released = 0f;
            Charging = false;
        }
    }
}
