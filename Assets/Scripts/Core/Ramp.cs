using System;

namespace Chase
{
    /// <summary>
    /// A gentle start: for the first WarmupSeconds of a run the police are slower, fewer and arrive
    /// less often, then ease into the normal difficulty (Cfg and Core/Heat.cs) so later play is as
    /// hard as before. Testers found the police too fast to feel any early success.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Ramp
    {
        public const float WarmupSeconds = 45f;      // run time until the difficulty is back to normal
        public const float FirstCopAfter = 4f;       // seconds before the first police car (was 2.5)
        public const float CopSpeedAtStart = .8f;    // police top speed at the very start, as a share of normal
        public const int CopsAtStart = 2;            // police allowed at the very start (the normal rule allows Cfg.CopsAtStart = 5)
        public const float SpawnEveryAtStart = 3f;   // seconds between new police at the very start (normal: Cfg.SpawnEveryAtStart = 1.6)

        /// <summary>How far through the warm-up the run is, 0 to 1.</summary>
        public static float Progress(float runSeconds) =>
            WarmupSeconds <= 0f ? 1f : Math.Max(0f, Math.Min(1f, runSeconds / WarmupSeconds));

        /// <summary>Multiplier on police top speed.</summary>
        public static float CopSpeed(float progress) => Lerp(CopSpeedAtStart, 1f, progress);

        /// <summary>How many moving police are allowed, given what the normal rule allows.</summary>
        public static int MaxCops(int normal, float progress)
        {
            if (normal <= CopsAtStart) return normal;
            return Math.Min(normal, CopsAtStart + (int)Math.Floor((normal - CopsAtStart) * Clamp01(progress)));
        }

        /// <summary>Seconds until the next police car, given the normal gap. Never shorter than normal.</summary>
        public static float SpawnEvery(float normal, float progress) => Math.Max(normal, Lerp(SpawnEveryAtStart, normal, progress));

        static float Clamp01(float t) => Math.Max(0f, Math.Min(1f, t));
        static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}
