using System;

namespace Chase
{
    public enum DailyRule { FiveStars, NoPowerUps, HeistRush, GlassCar, NightShift, Storm, WreckThem }
    public enum DailyGoal { Survive, Heists, Crashes }

    /// <summary>
    /// One challenge a day, the same for every player on that date: a special rule and a goal.
    /// The first win of the day pays Reward coins. Plain C#, unit-tested.
    /// </summary>
    public static class Daily
    {
        public const int Reward = 150;

        public struct Challenge
        {
            public DailyRule Rule;
            public DailyGoal Goal;
            public int Target;
        }

        static readonly Challenge[] All =
        {
            new Challenge { Rule = DailyRule.FiveStars,  Goal = DailyGoal.Survive, Target = 45 },
            new Challenge { Rule = DailyRule.NoPowerUps, Goal = DailyGoal.Survive, Target = 90 },
            new Challenge { Rule = DailyRule.HeistRush,  Goal = DailyGoal.Heists,  Target = 3 },
            new Challenge { Rule = DailyRule.GlassCar,   Goal = DailyGoal.Survive, Target = 60 },
            new Challenge { Rule = DailyRule.NightShift, Goal = DailyGoal.Survive, Target = 90 },
            new Challenge { Rule = DailyRule.Storm,      Goal = DailyGoal.Crashes, Target = 15 },
            new Challenge { Rule = DailyRule.WreckThem,  Goal = DailyGoal.Crashes, Target = 25 },
        };

        public static int Count => All.Length;

        /// <summary>The challenge for a date. Consecutive days never repeat.</summary>
        public static Challenge For(DateTime date) => All[(int)((date.Date - new DateTime(2026, 1, 1)).TotalDays % All.Length + All.Length) % All.Length];

        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd");

        /// <summary>How far a run got toward the goal.</summary>
        public static int Progress(Challenge c, int seconds, int heists, int crashes) => c.Goal switch
        {
            DailyGoal.Survive => seconds,
            DailyGoal.Heists => heists,
            _ => crashes,
        };
    }
}
