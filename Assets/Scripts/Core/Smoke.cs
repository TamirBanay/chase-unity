using System;

namespace Chase
{
    /// <summary>
    /// The smoke screen: an escape that takes timing. When CopsNeeded or more police are within Range, a SMOKE
    /// button appears. Tapping it lays a trail of smoke behind the car for EmitSeconds. A police car that drives
    /// into the smoke loses you for ConfuseSeconds: it slows down and drives straight on, so smoke laid just
    /// before a junction, with a turn inside it, shakes the police off. Smoke on a straight road barely helps.
    /// It wrecks nothing and doesn't lower the wanted level by itself. Then it recharges for CooldownSeconds.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Smoke
    {
        public const int CopsNeeded = 4;          // police within Range needed before the button shows
        public const float Range = 25f;
        public const float EmitSeconds = 3f;      // how long the car lays smoke
        public const float CooldownSeconds = 20f; // recharge after the smoke ends
        public const float PuffSeconds = 5f;      // how long each puff of smoke lasts on the road
        public const float PuffRadius = 3.2f;     // a police car this close to a puff is in the smoke
        public const float ConfuseSeconds = 2f;   // how long a police car in the smoke loses you

        public float EmitLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        public bool Emitting => EmitLeft > 0f;

        /// <summary>Is the SMOKE button showing, given how many police are within Range?</summary>
        public bool Offered(int copsNear) => CooldownLeft <= 0f && copsNear >= CopsNeeded;

        /// <returns>true if the smoke started</returns>
        public bool Use(int copsNear)
        {
            if (!Offered(copsNear)) return false;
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
