using System;

namespace Chase
{
    /// <summary>
    /// How a finger on the screen becomes a turn. From behind the car a full turn at the first touch felt twitchy, so the
    /// wheel turns in over a third of a second (a tap is a nudge, a hold is a corner), springs back faster, and a car left
    /// alone nearly along the street straightens itself out.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Steering
    {
        public const float TurnScale = .74f;      // of the car's own handling, at full wheel
        public const float FirstTouch = .22f;     // the wheel jumps this far at once, so a touch is felt
        public const float InPerSecond = 2.6f;    // then turns in to full in .3 s
        public const float BackPerSecond = 7f;    // and springs back in .14 s
        public const float AlignWithin = .38f;    // radians (22 degrees) from the street's direction
        public const float AlignRate = 2.6f;      // how firmly it straightens, per second

        /// <summary>-1 full left, 1 full right.</summary>
        public float Wheel { get; private set; }

        public void Reset() => Wheel = 0f;

        /// <param name="input">-1 left, 1 right, 0 none</param>
        public float Tick(float dt, float input)
        {
            if (input == 0f)
            {
                float back = BackPerSecond * dt;
                Wheel = Math.Abs(Wheel) <= back ? 0f : Wheel - Math.Sign(Wheel) * back;
                return Wheel;
            }
            float side = Math.Sign(input);
            float now = Wheel * side;                                  // positive: already turned that way
            if (now < FirstTouch) now = FirstTouch;                    // changing sides starts over from the middle
            else now = Math.Min(1f, now + InPerSecond * dt);
            return Wheel = now * side;
        }

        /// <summary>How much to add to the heading to ease the car along the street, when nobody is steering.</summary>
        public float Straighten(float dt, float heading)
        {
            if (Wheel != 0f) return 0f;
            const double Quarter = Math.PI / 2;
            float off = (float)(Math.Round(heading / Quarter) * Quarter - heading);
            return Math.Abs(off) > AlignWithin ? 0f : off * Math.Min(1f, AlignRate * dt);
        }
    }
}
