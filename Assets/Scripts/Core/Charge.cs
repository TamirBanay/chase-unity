using System;

namespace Chase
{
    /// <summary>
    /// The smash burst bought from the power bar (SMASH): how long it lasts, and whether a roadblock or armoured van
    /// is in the car's path (InPath), which makes the SMASH button pulse.
    /// (Until 0.2.7 this was also the charged ram, filled by holding both sides of the screen. Two fingers on the
    /// screen set it off by accident, so it was removed.)
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Charge
    {
        public const float ButtonBurstSeconds = 2f; // a SMASH burst: long enough to reach a roadblock it was offered for
        public const float SmashRange = 70f;     // a roadblock or armoured van this far ahead, or nearer, makes SMASH pulse
        public const float SmashHalfAngle = 30f; // ...within this many degrees of straight ahead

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
    }
}
