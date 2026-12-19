using System;

namespace Chase
{
    /// <summary>
    /// The smoke screen: an escape that takes timing. The SMOKE button is always on screen once the police are out;
    /// it is ready whenever it isn't recharging, and it pulses when CopsToSuggest or more police are within Range,
    /// the moment it helps most. (Until 0.2.4 it only appeared with 4 police close by, so testers rarely saw it.)
    /// Tapping it lays a trail of smoke behind the car for EmitSeconds. A police car that drives
    /// into the smoke loses you for ConfuseSeconds: it slows down and drives straight on, so smoke laid just
    /// before a junction, with a turn inside it, shakes the police off. Smoke on a straight road barely helps.
    /// It wrecks nothing and doesn't lower the wanted level by itself. Then it recharges for CooldownSeconds.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Smoke
    {
        public const int CopsToSuggest = 2;       // police within Range that make the button pulse (it showed only at 4 before)
        public const float Range = 30f;           // was 25
        public const float EmitSeconds = 3f;      // how long the car lays smoke
        public const float CooldownSeconds = 12f; // recharge after the smoke ends (was 20)
        public const float PuffSeconds = 5f;      // how long each puff of smoke lasts on the road
        public const float PuffRadius = 3.2f;     // a police car this close to a puff is in the smoke
        public const float ConfuseSeconds = 2f;   // how long a police car in the smoke loses you

        public float EmitLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        public bool Emitting => EmitLeft > 0f;

        /// <summary>The button can be tapped now (it isn't laying smoke or recharging).</summary>
        public bool Ready => CooldownLeft <= 0f;

        /// <summary>Should the button pulse, given how many police are within Range?</summary>
        public bool Suggested(int copsNear) => Ready && copsNear >= CopsToSuggest;

        /// <returns>true if the smoke started</returns>
        public bool Use()
        {
            if (!Ready) return false;
            EmitLeft = EmitSeconds;
            CooldownLeft = EmitSeconds + CooldownSeconds;
            return true;
        }

        public void Tick(float dt)
        {
            EmitLeft = Math.Max(0f, EmitLeft - dt);
            CooldownLeft = Math.Max(0f, CooldownLeft - dt);
        }

        public void Reset() { EmitLeft = 0f; CooldownLeft = 0f; }
    }
}
