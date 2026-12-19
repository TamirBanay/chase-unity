using System;
using System.Collections.Generic;
using System.Globalization;

namespace Chase
{
    /// <summary>
    /// What happened in one run, kept on the device to tune the game by numbers instead of by feel (0.2.8):
    /// coins per minute, seconds to the first power, which powers were bought, the most police at once, and what
    /// ended the run. Nothing leaves the phone: no analytics service (that would change the store's data-safety
    /// form and the privacy policy). GameManager logs each run and the average of the last Keep runs.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    [Serializable]
    public class RunStats
    {
        public float seconds;
        public int coins, heists, deposits, cells, peakCops;
        public float firstPowerAt = -1f;            // seconds into the run of the first power bought, -1 for none
        public int[] bought = new int[PowerBar.Count]; // powers bought, by PowerChoice
        public string car = "";                     // the car driven (see Core/CarPerks.cs)
        public string death = "";                   // what ended the run: side, rear, roadblock, swat, boss, spikes

        public void Coins(int n) { if (n > 0) coins += n; }
        public void Heist() => heists++;
        public void Deposit() => deposits++;
        public void Cell() => cells++;
        public void Cops(int n) { if (n > peakCops) peakCops = n; }

        public void Bought(PowerChoice p, float at)
        {
            bought[(int)p]++;
            if (firstPowerAt < 0f) firstPowerAt = at;
        }

        public void Died(string cause, float at) { death = cause ?? ""; seconds = at; }

        public float CoinsPerMinute => seconds > 0f ? coins * 60f / seconds : 0f;

        public int PowersBought { get { int n = 0; foreach (var b in bought) n += b; return n; } }

        public string Summary()
        {
            var c = CultureInfo.InvariantCulture;
            return string.Format(c, "{10}: {0:0}s, {1} coins ({2:0.0}/min), {3} heists, {4} deposits, {9} cells, first power {5}, bought {6}, peak police {7}, ended by {8}",
                seconds, coins, CoinsPerMinute, heists, deposits, firstPowerAt < 0f ? "none" : firstPowerAt.ToString("0", c) + "s",
                string.Join("/", Array.ConvertAll(bought, b => b.ToString(c))), peakCops, death == "" ? "?" : death, cells, car == "" ? "?" : car);
        }

        // ---- the log of recent runs ----

        public const int Keep = 20;

        /// <summary>Adds a finished run to the log, dropping the oldest past Keep.</summary>
        public static void Add(List<RunStats> log, RunStats run)
        {
            log.Add(run);
            while (log.Count > Keep) log.RemoveAt(0);
        }

        /// <summary>The averages over the log, for one line in the console.</summary>
        public static string Averages(List<RunStats> log)
        {
            if (log.Count == 0) return "no runs yet";
            var c = CultureInfo.InvariantCulture;
            float secs = 0f, cpm = 0f, first = 0f; int withPower = 0, cops = 0;
            var deaths = new Dictionary<string, int>();
            foreach (var r in log)
            {
                secs += r.seconds; cpm += r.CoinsPerMinute; cops += r.peakCops;
                if (r.firstPowerAt >= 0f) { first += r.firstPowerAt; withPower++; }
                string d = r.death == "" ? "?" : r.death;
                deaths[d] = deaths.TryGetValue(d, out int n) ? n + 1 : 1;
            }
            var parts = new List<string>();
            foreach (var kv in deaths) parts.Add(kv.Key + " " + kv.Value);
            return string.Format(c, "last {0} runs: {1:0}s, {2:0.0} coins/min, first power {3}, peak police {4:0.0}, ended by {5}",
                log.Count, secs / log.Count, cpm / log.Count,
                withPower == 0 ? "never" : (first / withPower).ToString("0", c) + "s in " + withPower + " runs",
                (float)cops / log.Count, string.Join(", ", parts));
        }
    }
}
