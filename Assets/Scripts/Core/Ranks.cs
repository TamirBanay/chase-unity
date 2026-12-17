using System;

namespace Chase
{
    /// <summary>
    /// Player rank from experience (XP). XP comes from every run: seconds survived, crashes, heists and escapes.
    /// Ranks unlock cars in the garage and pay a coin bonus. Plain C#, unit-tested.
    /// </summary>
    public static class Ranks
    {
        public const int XpPerCrash = 5, XpPerHeist = 30, XpPerEscape = 15, XpPerBoss = 60;
        public const int RewardPerRank = 50; // coins on reaching a rank: this times the new rank

        static readonly string[] Names = { "ROOKIE", "WHEELMAN", "GETAWAY PRO", "ROAD OUTLAW", "MOST WANTED", "LEGEND" };

        /// <summary>Total XP needed to reach a rank: 0, 100, 300, 600, 1000, 1500, ...</summary>
        public static int XpFor(int rank) => 50 * (rank - 1) * rank;

        public static int RankOf(int xp)
        {
            int rank = 1;
            while (xp >= XpFor(rank + 1)) rank++;
            return rank;
        }

        public static string NameOf(int rank) => Names[Math.Min(rank, Names.Length) - 1];

        /// <summary>The rank a garage car needs before it can be bought.</summary>
        public static int CarRank(string carId) => carId switch
        {
            "sport" => 2,
            "van" => 3,
            "turbo" => 5,
            _ => 1,
        };

        /// <summary>XP for one run.</summary>
        public static int RunXp(int seconds, int crashes, int heists, int escapes, int bosses) =>
            Math.Max(0, seconds) + crashes * XpPerCrash + heists * XpPerHeist + escapes * XpPerEscape + bosses * XpPerBoss;

        /// <summary>Coins paid for climbing from one rank to another (every rank in between counts).</summary>
        public static int RankUpReward(int from, int to)
        {
            int coins = 0;
            for (int r = from + 1; r <= to; r++) coins += RewardPerRank * r;
            return coins;
        }
    }
}
