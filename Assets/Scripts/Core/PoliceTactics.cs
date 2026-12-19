using System;

namespace Chase
{
    /// <summary>How a police car hunts you (0.2.8, "the police are no real threat").</summary>
    public enum CopRole { Chaser, Interceptor, Flanker }

    /// <summary>
    /// Smarter police. Until 0.2.8 every police car drove junction by junction toward where you are, so they all
    /// ended up behind you, and you only ever had to outrun them. Now some of them play a part:
    ///   Chaser: as before, toward you.
    ///   Interceptor: toward the junction InterceptCells ahead of you on the road you're on, to cut you off there.
    ///   Flanker: toward the junction beside that one, on the parallel street, so it comes at your side.
    /// Side and rear hits are what cost lives (a head-on wrecks them), so cutting in from the side is the threat.
    /// Close by, on the same road, every police car still goes straight for you (PoliceCar.Tick).
    /// Grid maths on plain floats, with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class PoliceTactics
    {
        public const int InterceptCells = 2;      // the junction this many blocks ahead of you
        public const int InterceptFromStars = 1;  // interceptors from this wanted level
        public const int FlankFromStars = 2;      // flankers from this wanted level
        public const float RetargetDistance = 6f; // reached its junction: go for you from there

        /// <summary>
        /// The role of the n-th police car of the run (0-based) at a wanted level: from one star every third car
        /// is an interceptor, and from two stars every fourth (that isn't an interceptor) is a flanker.
        /// Bikes, SWAT and the boss keep chasing (GameManager decides).
        /// </summary>
        public static CopRole RoleFor(int n, int stars)
        {
            if (stars >= InterceptFromStars && n % 3 == 2) return CopRole.Interceptor;
            if (stars >= FlankFromStars && n % 4 == 3) return CopRole.Flanker;
            return CopRole.Chaser;
        }

        /// <summary>
        /// The junction an interceptor heads for: snap you to the grid and step InterceptCells along the way
        /// you're driving (its main axis). A flanker takes the junction one block to the side, on the side the
        /// police car is on, so it doesn't have to cross your road to get there.
        /// </summary>
        public static void Goal(CopRole role, float px, float py, float dirX, float dirY, float copX, float copY, float cell,
                                out float gx, out float gy)
        {
            float sx = (float)Math.Round(px / cell) * cell, sy = (float)Math.Round(py / cell) * cell;
            if (role == CopRole.Chaser) { gx = px; gy = py; return; }
            bool alongX = Math.Abs(dirX) >= Math.Abs(dirY);
            float stepX = alongX ? Math.Sign(dirX) : 0f, stepY = alongX ? 0f : Math.Sign(dirY);
            gx = sx + stepX * InterceptCells * cell;
            gy = sy + stepY * InterceptCells * cell;
            if (role != CopRole.Flanker) return;
            // one block to the side the police car is on (perpendicular to your way)
            if (alongX) gy += (copY >= py ? 1f : -1f) * cell;
            else gx += (copX >= px ? 1f : -1f) * cell;
        }

        /// <summary>Has the goal fallen behind you (you've already passed the junction)? Then pick a new one.</summary>
        public static bool Behind(float gx, float gy, float px, float py, float dirX, float dirY) =>
            (gx - px) * dirX + (gy - py) * dirY < 0f;
    }
}
