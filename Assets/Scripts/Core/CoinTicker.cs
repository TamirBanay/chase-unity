using System;

namespace Chase
{
    /// <summary>
    /// The coin counter on the HUD counts up instead of jumping, so a deposit feels like money pouring in.
    /// 0.2.9 tester feedback: "when I deposit I want an addictive sound and something on screen that shows I really made it".
    /// The shown number climbs toward the real one over about CountSeconds whatever the amount (a big deposit counts
    /// faster, never slower), can wait a moment first (while the flying coins reach the counter), and drops at once when
    /// coins are spent or lost. Each whole step of a few coins is a "tick" the game turns into a coin-tick sound.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class CoinTicker
    {
        public const float CountSeconds = .8f;   // a count-up takes about this long
        public const float MinRate = 25f;        // coins a second at least, so small gains still move quickly
        public const float TickGap = .055f;      // never more than one tick sound in this many seconds

        float shown, hold, tickWait;
        float rate;

        /// <summary>The number to show on the counter now.</summary>
        public int Shown => (int)Math.Floor(shown + 1e-4f);

        /// <summary>True while the counter is still climbing toward the real number.</summary>
        public bool Counting { get; private set; }

        /// <summary>True while counting up or still waiting to start (see Hold).</summary>
        public bool Busy => Counting || hold > 0f;

        /// <summary>Shows 'value' straight away (a new run, a continue).</summary>
        public void Snap(int value)
        {
            shown = value;
            hold = tickWait = 0f;
            Counting = false;
        }

        /// <summary>Waits this many seconds before the next count-up starts (the coins are still flying to the counter).</summary>
        public void Hold(float seconds) => hold = Math.Max(hold, seconds);

        /// <summary>
        /// Moves the shown number toward 'target'. Returns how many coin-tick sounds to play this frame (0 or 1):
        /// ticks come only while counting up and at most one every TickGap seconds.
        /// </summary>
        public int Tick(float dt, int target)
        {
            if (target < shown) { shown = target; Counting = false; rate = 0f; return 0; } // spent or lost: drop at once
            if (target - shown < 1e-4f) { Counting = false; return 0; }

            if (hold > 0f) { hold -= dt; return 0; }

            if (!Counting) rate = Math.Max(MinRate, (target - shown) / CountSeconds);
            Counting = true;
            int before = Shown;
            shown = Math.Min(target, shown + rate * dt);
            if (target - shown < 1e-4f) { shown = target; Counting = false; }

            tickWait -= dt;
            if (Shown > before && tickWait <= 0f)
            {
                tickWait = TickGap;
                return 1;
            }
            return 0;
        }

        /// <summary>How far through the current count-up the counter is, 0 to 1 (1 when not counting). Ticks rise in pitch with it.</summary>
        public float Progress(int target)
        {
            if (!Counting || rate <= 0f) return 1f;
            float total = rate * CountSeconds;
            return total <= 0f ? 1f : Math.Max(0f, Math.Min(1f, 1f - (target - shown) / total));
        }
    }
}
