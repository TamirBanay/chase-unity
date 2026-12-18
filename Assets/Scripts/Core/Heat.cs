using System;

namespace Chase
{
    /// <summary>
    /// The wanted level. Heat grows with time (one star every SecondsPerStar), faster while carrying
    /// heist loot, and a heist adds a whole star. Staying clear of the police for EscapeSeconds loses
    /// a star. Difficulty (how many police, how often they come) follows PressureSeconds.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Heat
    {
        public const float SecondsPerStar = 20f;
        public const int MaxStars = 5;
        public const float CarryingRate = 2f;     // heat grows this much faster while carrying loot
        public const float EscapeDistance = 40f;  // no moving police car within this distance...
        public const float EscapeSeconds = 8f;    // ...for this long loses a star (was 5: the heat dropped too easily)
        public const float EscapeDrain = 2f;      // the escape bar empties this much faster than it fills

        /// <summary>Heat in stars above the first: 0 is one star. Not capped, so pressure keeps rising at five stars.</summary>
        public float Value { get; private set; }

        /// <summary>Seconds clear of the police needed to lose a star (the sedan's ability shortens it).</summary>
        public float EscapeTime { get; set; } = EscapeSeconds;

        /// <summary>How far the current escape has got, 0 to 1.</summary>
        public float Escape { get; private set; }

        public int Stars => Math.Min(MaxStars, 1 + (int)Math.Floor(Value));

        /// <summary>The run time the difficulty should feel like (it equals the run time if the player never robs or escapes).</summary>
        public float PressureSeconds => Value * SecondsPerStar;

        public void Reset()
        {
            Value = 0f;
            Escape = 0f;
        }

        /// <summary>A heist: one more star straight away.</summary>
        public void AddStar() => Value += 1f;

        /// <param name="nearestCop">distance to the nearest moving police car</param>
        /// <param name="spotted">the helicopter's light is on the player</param>
        /// <param name="carrying">the player carries heist loot</param>
        /// <param name="growth">how fast heat climbs by itself, 1 = normal (the gentle start slows it, see Core/Ramp.cs)</param>
        /// <returns>true if the player lost a star this tick</returns>
        public bool Tick(float dt, float nearestCop, bool spotted, bool carrying, float growth = 1f)
        {
            Value += dt / SecondsPerStar * (carrying ? CarryingRate : 1f) * growth;

            bool clear = nearestCop > EscapeDistance && !spotted && Stars > 1;
            if (!clear)
            {
                Escape = Math.Max(0f, Escape - dt * EscapeDrain / EscapeTime);
                return false;
            }

            Escape += dt / EscapeTime;
            if (Escape < 1f) return false;

            // one star down from what the player sees, and the progress toward the next star starts over
            Escape = 0f;
            Value = Math.Max(0f, Math.Min((float)Math.Floor(Value), MaxStars - 1) - 1f);
            return true;
        }
    }
}
