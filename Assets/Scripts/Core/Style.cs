using System;

namespace Chase
{
    /// <summary>
    /// The style multiplier. Daring moves (a close call, drifting right next to a cop, threading between
    /// two cops) raise it by one, up to Max. Without another move inside Window seconds it falls back to x1.
    /// Coins from pickups, crashes and close calls are multiplied. Plain C#, unit-tested.
    /// </summary>
    public class Style
    {
        public const int Max = 4;
        public const float Window = 3.5f;

        public int Multiplier { get; private set; } = 1;

        /// <summary>Seconds left before the multiplier drops back to x1.</summary>
        public float Left { get; private set; }

        public void Reset()
        {
            Multiplier = 1;
            Left = 0f;
        }

        public void Move()
        {
            Multiplier = Math.Min(Max, Multiplier + 1);
            Left = Window;
        }

        public void Tick(float dt)
        {
            if (Multiplier == 1) return;
            Left -= dt;
            if (Left <= 0f) Reset();
        }

        public int Apply(int coins) => coins * Multiplier;
    }
}
