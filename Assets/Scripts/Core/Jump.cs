using System;

namespace Chase
{
    /// <summary>
    /// Ramps in front of some roadblocks: drive onto one straight and fast and the car jumps clear over the block.
    /// Too slow or at an angle, and you just roll over it into the roadblock. Plain C#, unit-tested.
    /// </summary>
    public static class Jump
    {
        public const float MinSpeed = 19f;     // slower than this, no jump (the starter car's top speed is 25)
        public const float MaxAngle = 25f;     // degrees between the car and the road; more than this, no jump
        public const float AirSeconds = .95f;  // time in the air
        public const float Height = 3.2f;      // highest point of the jump, metres
        public const int Reward = 15;          // coins for a jump, before the style multiplier

        /// <summary>True if the car takes off: fast enough and lined up with the ramp.</summary>
        public static bool Takes(float speed, float angleDegrees) => speed >= MinSpeed && Math.Abs(angleDegrees) <= MaxAngle;

        /// <summary>Height above the road at 't' (0 = take-off, 1 = landing): a parabola.</summary>
        public static float HeightAt(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return 4f * Height * t * (1f - t);
        }
    }
}
