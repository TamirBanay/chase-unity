using System;

namespace Chase
{
    /// <summary>Where a police car touched the player's car.</summary>
    public enum BumpKind { HeadOn, Side, Rear }

    /// <summary>
    /// Fighting back: driving your nose into a police car wrecks it and pays coins, while a police car
    /// that hits you from the side or from behind costs coins (on top of the life it already cost).
    /// Testers found they could only dodge, never fight. Plain C# with no Unity types, so it is
    /// unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Bump
    {
        /// <summary>
        /// Half the width of the "nose" cone, in degrees: a police car whose centre is within this angle of
        /// straight ahead counts as hit head-on. 50 is a little wider than 45 so a hit on the front corner
        /// still counts, which feels fair on a phone.
        /// </summary>
        public const float HeadOnHalfAngle = 50f;

        /// <summary>Half the width of the "tail" cone, in degrees, for a hit from behind; everything between is the side.</summary>
        public const float RearHalfAngle = 50f;

        /// <summary>Coins for wrecking a police car head-on, before the crash combo and the style multiplier.</summary>
        public const int HeadOnReward = 10;

        /// <summary>Share of the player's speed kept after a head-on hit (the bump slows you a little).</summary>
        public const float HeadOnSpeedKept = .7f;

        /// <summary>Coins lost when a police car hits your side or tail.</summary>
        public const int SideRearPenalty = 10;

        /// <summary>
        /// Where the police car touched the player.
        /// </summary>
        /// <param name="dirX">player's forward direction, x</param>
        /// <param name="dirY">player's forward direction, y</param>
        /// <param name="toX">from the player's centre to the police car's centre, x</param>
        /// <param name="toY">from the player's centre to the police car's centre, y</param>
        public static BumpKind Classify(float dirX, float dirY, float toX, float toY)
        {
            float dirLen = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            float toLen = (float)Math.Sqrt(toX * toX + toY * toY);
            if (dirLen < 1e-5f || toLen < 1e-5f) return BumpKind.Side; // right on top of each other: no credit
            float cos = (dirX * toX + dirY * toY) / (dirLen * toLen);
            if (cos >= Math.Cos(HeadOnHalfAngle * Math.PI / 180.0)) return BumpKind.HeadOn;
            if (cos <= -Math.Cos(RearHalfAngle * Math.PI / 180.0)) return BumpKind.Rear;
            return BumpKind.Side;
        }

        /// <summary>Coins a side or rear hit takes, out of <paramref name="available"/> (never more than the player has).</summary>
        public static int Penalty(int available) => Math.Max(0, Math.Min(available, SideRearPenalty));
    }
}
