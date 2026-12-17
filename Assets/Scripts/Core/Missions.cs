using System;

namespace Chase
{
    public enum MissionKind { Crash, Survive, Coins, NearMiss, PowerUps, Heist }

    /// <summary>
    /// Three missions a day, the same for everyone on that date, from easy to hard.
    /// Progress adds up over all of the day's runs (except "survive", which must be done in one run).
    /// </summary>
    public static class Missions
    {
        public const int Count = 3;
        static readonly int[][] Targets =
        {
            new[] { 8, 15, 30 },    // crash police
            new[] { 45, 80, 120 },  // survive seconds
            new[] { 40, 90, 160 },  // coins
            new[] { 4, 10, 20 },    // close calls
            new[] { 3, 6, 10 },     // power-ups
            new[] { 1, 2, 4 },      // heists delivered
        };
        public static readonly int[] Rewards = { 40, 75, 120 };

        static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        /// <summary>Picks today's missions if the saved ones are from another day.</summary>
        public static void EnsureToday(SaveData s)
        {
            if (s.missionDay == Today && s.missionKinds.Count == Count) return;
            s.missionDay = Today;
            s.missionKinds.Clear(); s.missionTargets.Clear(); s.missionProgress.Clear(); s.missionDone.Clear();
            var rng = new Random(DateTime.Now.Year * 1000 + DateTime.Now.DayOfYear);
            int kinds = Targets.Length;
            while (s.missionKinds.Count < Count)
            {
                int k = rng.Next(kinds);
                if (s.missionKinds.Contains(k)) continue;
                int tier = s.missionKinds.Count;
                s.missionKinds.Add(k);
                s.missionTargets.Add(Targets[k][tier]);
                s.missionProgress.Add(0);
                s.missionDone.Add(false);
            }
            s.Save();
        }

        /// <summary>
        /// Records progress. Returns the coins earned by missions completed just now (0 if none).
        /// For Survive, 'amount' is this run's time and the best one counts.
        /// </summary>
        public static int Report(SaveData s, MissionKind kind, int amount)
        {
            int earned = 0;
            for (int i = 0; i < s.missionKinds.Count; i++)
            {
                if (s.missionKinds[i] != (int)kind || s.missionDone[i]) continue;
                s.missionProgress[i] = kind == MissionKind.Survive ? Math.Max(s.missionProgress[i], amount)
                                                                   : s.missionProgress[i] + amount;
                if (s.missionProgress[i] < s.missionTargets[i]) continue;
                s.missionProgress[i] = s.missionTargets[i];
                s.missionDone[i] = true;
                earned += Rewards[i];
            }
            if (earned > 0)
            {
                s.coins += earned;
                s.Save();
            }
            return earned;
        }

        public static string Describe(SaveData s, int i)
        {
            string key = ((MissionKind)s.missionKinds[i]) switch
            {
                MissionKind.Crash => "m_crash",
                MissionKind.Survive => "m_survive",
                MissionKind.Coins => "m_coins",
                MissionKind.NearMiss => "m_near",
                MissionKind.Heist => "m_heist",
                _ => "m_power",
            };
            return Loc.T(key, s.missionTargets[i]);
        }
    }
}
