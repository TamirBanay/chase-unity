using System;

namespace Chase
{
    /// <summary>
    /// A gentle start: for the first WarmupSeconds of the chase the police are slower, come one at a
    /// time and arrive less often, and the wanted level climbs more slowly, so a new player has time to
    /// learn to drive, rob and deposit before the pressure builds. Afterwards the normal difficulty
    /// (Cfg and Core/Heat.cs) takes over smoothly, so later play is as hard as before.
    /// 0.2.1 testers still met too many police too soon: the warm-up was 45 s and its cap grew with the
    /// heat, so a heist or two brought a crowd. Now the cap is a fixed staircase (1, 2, 3, 4 police)
    /// whatever the heat, and the warm-up's own time does not count toward the number of police.
    /// 0.2.2 went too far the other way: Tamir played two minutes and barely met a police car. Now the
    /// first police car comes after 3 s, two are allowed from the start, and the warm-up lasts 45 s.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Ramp
    {
        public const float WarmupSeconds = 45f;      // chase time until the difficulty is back to normal (was 120)
        public const float FirstCopAfter = 3f;       // seconds before the first police car (was 6)
        public const float CopSpeedAtStart = .85f;   // police top speed at the very start, as a share of normal (was .75)
        public const int CopsAtStart = 2;            // police allowed at the very start (was 1)
        public const int CopsAtEnd = 5;              // the staircase climbs toward this (the normal rule's Cfg.CopsAtStart)
        public const float SpawnEveryAtStart = 4f;   // seconds between new police at the very start (was 6; normal: Cfg.SpawnEveryAtStart = 1.6)
        public const float HeatRateAtStart = .7f;    // the wanted level climbs at this share of its normal speed at the very start

        /// <summary>How far through the warm-up the chase is, 0 to 1.</summary>
        public static float Progress(float chaseSeconds) =>
            WarmupSeconds <= 0f ? 1f : Math.Max(0f, Math.Min(1f, chaseSeconds / WarmupSeconds));

        /// <summary>Multiplier on police top speed.</summary>
        public static float CopSpeed(float progress) => Lerp(CopSpeedAtStart, 1f, progress);

        /// <summary>
        /// How many moving police are allowed, given what the normal rule allows. During the warm-up it is a
        /// staircase from CopsAtStart up to one below CopsAtEnd (2, 3, 4 with a step every 15 s), never more
        /// than the normal rule; once the warm-up is over it is the normal rule.
        /// </summary>
        public static int MaxCops(int normal, float progress)
        {
            if (progress >= 1f) return normal;
            int warm = CopsAtStart + (int)Math.Floor((CopsAtEnd - CopsAtStart) * Clamp01(progress));
            return Math.Min(normal, warm);
        }

        /// <summary>Seconds until the next police car, given the normal gap. Never shorter than normal.</summary>
        public static float SpawnEvery(float normal, float progress) => Math.Max(normal, Lerp(SpawnEveryAtStart, normal, progress));

        /// <summary>Multiplier on how fast the wanted level climbs by itself (heists still add a whole star).</summary>
        public static float HeatRate(float progress) => Lerp(HeatRateAtStart, 1f, progress);

        /// <summary>
        /// The pressure (in seconds, see Heat.PressureSeconds) that sets how many police there are and how often
        /// they come. The warm-up's own seconds don't count, so when the warm-up ends the normal rule starts
        /// from its first step instead of jumping straight to the crowd it would have reached by then.
        /// Heists still raise it.
        /// </summary>
        public static float Pressure(float pressureSeconds, float chaseSeconds) =>
            Math.Max(0f, pressureSeconds - WarmupShare * Math.Max(0f, Math.Min(chaseSeconds, WarmupSeconds)));

        /// <summary>How much of the warm-up's time is left out of the pressure (all of it left the middle game too quiet).</summary>
        public const float WarmupShare = .5f;

        static float Clamp01(float t) => Math.Max(0f, Math.Min(1f, t));
        static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}
