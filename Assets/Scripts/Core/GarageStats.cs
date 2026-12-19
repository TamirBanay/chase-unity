using System;

namespace Chase
{
    /// <summary>One bar of the garage's stats card: the car's own value and what its upgrades add.</summary>
    public struct StatRow
    {
        public int Value, Bonus;          // shown as "Value" and a gold "+Bonus" (Value includes Bonus)
        public float BaseFill, Fill;      // 0..1 of the bar: the stock car, and with the upgrades
    }

    /// <summary>
    /// The garage's stats card (0.2.8, Tamir's idea from a weapon-stats screen): instead of a line of text, each
    /// car shows bars for its speed, handling and lives, with the part its upgrades add in gold and a "+N".
    /// The bars are scaled to the best value any car can reach fully upgraded (UIManager works that out from
    /// Cars), so cars compare at a glance. Plain C#, unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class GarageStats
    {
        /// <summary>
        /// A bar for one stat: 'stock' is the car without upgrades, 'now' with them, 'max' the best any car can
        /// reach fully upgraded (the full bar). Speed and handling show on a 0-100 scale; a count (lives) as itself.
        /// </summary>
        public static StatRow Row(float stock, float now, float max, bool count)
        {
            max = Math.Max(max, 1e-4f);
            int Show(float v) => count ? (int)Math.Round(v) : (int)Math.Round(100f * v / max);
            return new StatRow
            {
                Value = Show(now),
                Bonus = Show(now) - Show(stock),
                BaseFill = Math.Min(1f, stock / max),
                Fill = Math.Min(1f, now / max),
            };
        }
    }
}
